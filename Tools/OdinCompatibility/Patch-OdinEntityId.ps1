param(
    [Parameter(Mandatory = $true)][string]$OdinDirectory,
    [Parameter(Mandatory = $true)][string]$UnityDataDirectory,
    [Parameter(Mandatory = $true)][string]$BackupDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $UnityDataDirectory 'il2cpp/build/deploy/Mono.Cecil.dll')

# Resolve the exact API signatures from this Unity installation.
$core = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $UnityDataDirectory 'Managed/UnityEngine/UnityEngine.CoreModule.dll'))
$editor = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $UnityDataDirectory 'Managed/UnityEngine/UnityEditor.CoreModule.dll'))

function Get-Method($assembly, $type, $name, $parameterCount) {
    $found = @($assembly.MainModule.GetType($type).Methods | Where-Object {
        $_.Name -eq $name -and $_.Parameters.Count -eq $parameterCount
    })
    if ($found.Count -ne 1) { throw "Unexpected Unity API signature: $type::$name" }
    return $found[0]
}

function Get-Calls($method, $type, $name) {
    $method.Body.Instructions | Where-Object {
        $_.Operand -is [Mono.Cecil.MethodReference] -and
        $_.Operand.DeclaringType.FullName -eq $type -and $_.Operand.Name -eq $name
    }
}

function Get-StoredLocal($method, $store) {
    if ($store.Operand -is [Mono.Cecil.Cil.VariableDefinition] -and $store.OpCode.Name -in 'stloc','stloc.s') {
        return $store.Operand
    }
    if ($store.OpCode.Name -match '^stloc\.([0-3])$') { return $method.Body.Variables[[int]$Matches[1]] }
    throw "Unexpected ID local in $($method.FullName)"
}

function Expand-Branches($method) {
    foreach ($instruction in $method.Body.Instructions) {
        if ($instruction.OpCode.OperandType -ne [Mono.Cecil.Cil.OperandType]::ShortInlineBrTarget) { continue }
        $name = $instruction.OpCode.Code.ToString() -replace '_S$',''
        $instruction.OpCode = [Mono.Cecil.Cil.OpCodes].GetField($name).GetValue($null)
    }
}

function Update-AssetIterator($module, $type, $engineEnumerator, $iteratorId, $rawId) {
    $enumerate = $type.Methods | Where-Object Name -eq 'EnumerateAllAssets'
    $engineCall = @(Get-Calls $enumerate 'UnityEditor.AssetDatabase' 'EnumerateAllAssets')
    if ($engineCall.Count -ne 1) { throw 'Unexpected Odin asset enumeration layout' }
    $engineCall[0].Operand = $module.ImportReference($engineEnumerator)
    $enumerate.ReturnType = $module.ImportReference($engineEnumerator.ReturnType)
    $iterator = $enumerate.ReturnType.GenericArguments[0]

    foreach ($method in $type.Methods | Where-Object Name -In @('FindAssets', 'FindAssetInstanceIDs')) {
        $locals = @($method.Body.Variables | Where-Object { $_.VariableType.FullName -match '^System.Collections.Generic.IEnumerator`1<UnityEditor.HierarchyProperty>$' })
        $current = @($method.Body.Instructions | Where-Object {
            $_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -eq 'get_Current' -and
            $_.Operand.DeclaringType.FullName -match '^System.Collections.Generic.IEnumerator`1<UnityEditor.HierarchyProperty>$'
        })
        if ($locals.Count -ne 1 -or $current.Count -ne 1) { throw "Unexpected asset iterator in $($method.FullName)" }
        $locals[0].VariableType = $enumerate.ReturnType
        $current[0].Operand.DeclaringType.GenericArguments[0] = $iterator

        if ($method.Name -eq 'FindAssetInstanceIDs') {
            $oldId = @(Get-Calls $method 'UnityEditor.HierarchyProperty' 'get_instanceID')
            if ($oldId.Count -ne 1) { throw 'Unexpected legacy asset ID lookup' }
            $oldId[0].Operand = $module.ImportReference($iteratorId)
            $il = $method.Body.GetILProcessor()
            $convert = $il.Create([Mono.Cecil.Cil.OpCodes]::Call, $module.ImportReference($rawId))
            $il.InsertAfter($oldId[0], $convert)
            $il.InsertAfter($convert, $il.Create([Mono.Cecil.Cil.OpCodes]::Conv_I4))
            Expand-Branches $method
        }
    }
}

$getId = Get-Method $core 'UnityEngine.Object' 'GetEntityId' 0
$none = Get-Method $core 'UnityEngine.EntityId' 'get_None' 0
$raw = Get-Method $core 'UnityEngine.EntityId' 'ToULong' 1
$resolve = Get-Method $editor 'UnityEditor.EditorUtility' 'EntityIdToObject' 1
$sessionRead = Get-Method $editor 'UnityEditor.SessionState' 'GetEntityId' 2
$sessionWrite = Get-Method $editor 'UnityEditor.SessionState' 'SetEntityId' 2
$hierarchyId = Get-Method $editor 'UnityEditor.HierarchyIterator' 'get_entityId' 0
$enumerateAssets = Get-Method $editor 'UnityEditor.AssetDatabase' 'EnumerateAllAssets' 1

$plan = @{
    'Sirenix.OdinInspector.Editor' = @{
        'Sirenix.OdinInspector.Editor.PropertyValueEntry`2' = @('UpdateValues', 'object')
        'Sirenix.OdinInspector.Editor.Internal.GUITextureDrawingUtil' = @('get_Material', 'session')
        'Sirenix.OdinInspector.Editor.Internal.SessionSingletonSO`1' = @('get_Instance', 'session')
    }
    'Sirenix.Utilities.Editor' = @{
        'Sirenix.OdinInspector.Editor.SdfIcons' = @('EnsureMaterialIsValid', 'session')
        'Sirenix.Utilities.Editor.LazyEditorIcon' = @('RenderIcon', 'session')
    }
    'Sirenix.Reflection.Editor' = @{
        'Sirenix.Reflection.Editor.AssetDatabase_Internals' = @('FindAssets', 'hierarchy')
    }
}

if (Test-Path -LiteralPath $BackupDirectory) { throw 'Backup directory must be new' }
$backup = New-Item -ItemType Directory -Path $BackupDirectory
$patched = New-Item -ItemType Directory -Path (Join-Path $backup.FullName 'patched')
$assemblyDirectory = Join-Path $OdinDirectory 'Assemblies'
$resolver = [Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($assemblyDirectory)
$resolver.AddSearchDirectory((Join-Path $UnityDataDirectory 'Managed'))
$resolver.AddSearchDirectory((Join-Path $UnityDataDirectory 'Managed/UnityEngine'))
$resolver.AddSearchDirectory((Join-Path $UnityDataDirectory 'MonoBleedingEdge/lib/mono/4.7.1-api'))
$reader = [Mono.Cecil.ReaderParameters]::new()
$reader.AssemblyResolver = $resolver
$reader.ReadSymbols = $true
$reader.ThrowIfSymbolsAreNotMatching = $false

try {
    foreach ($dll in $plan.Keys) {
        $filename = "$dll.dll"
        $source = Join-Path $assemblyDirectory $filename
        Copy-Item -LiteralPath $source -Destination $backup.FullName
        $pdb = Join-Path $assemblyDirectory "$dll.pdb"
        if (Test-Path -LiteralPath $pdb) { Copy-Item -LiteralPath $pdb -Destination $backup.FullName }
        $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $backup.FullName $filename), $reader)
        try {
            $module = $assembly.MainModule
            $changes = 0
            foreach ($typeName in $plan[$dll].Keys) {
                $name, $kind = $plan[$dll][$typeName]
                $methods = @($module.GetType($typeName).Methods | Where-Object { $_.Name -eq $name -and $_.HasBody })
                $expected = if ($kind -eq 'hierarchy') { 2 } else { 1 }
                if ($methods.Count -ne $expected) { throw "Unsupported Odin build: $typeName::$name" }
                if ($kind -eq 'hierarchy') { Update-AssetIterator $module ($module.GetType($typeName)) $enumerateAssets $hierarchyId $raw }

                foreach ($method in $methods) {
                    $lookup = @(Get-Calls $method 'UnityEditor.EditorUtility' 'InstanceIDToObject')
                    if ($lookup.Count -ne 1) { throw "Expected one original integer lookup in $($method.FullName)" }

                    if ($kind -eq 'session') {
                        $producer = @(Get-Calls $method 'UnityEditor.SessionState' 'GetInt')
                        $writers = @(Get-Calls $method 'UnityEditor.SessionState' 'SetInt')
                        if ($producer.Count -ne 1 -or $writers.Count -lt 1 -or $producer[0].Previous.OpCode.Name -ne 'ldc.i4.0') {
                            throw "Unexpected SessionState layout in $($method.FullName)"
                        }
                        $producer[0].Previous.OpCode = [Mono.Cecil.Cil.OpCodes]::Call
                        $producer[0].Previous.Operand = $module.ImportReference($none)
                        foreach ($writer in $writers) {
                            if ($writer.Previous.Operand.FullName -ne 'System.Int32 UnityEngine.Object::GetInstanceID()') {
                                throw "Unexpected SessionState ID writer in $($method.FullName)"
                            }
                            $writer.Previous.Operand = $module.ImportReference($getId)
                            $writer.Operand = $module.ImportReference($sessionWrite)
                        }
                        $replacement = $sessionRead
                    }
                    elseif ($kind -eq 'hierarchy') {
                        $producer = @(Get-Calls $method 'UnityEditor.HierarchyProperty' 'get_instanceID')
                        $replacement = $hierarchyId
                    }
                    else {
                        $producer = @(Get-Calls $method 'UnityEngine.Object' 'GetInstanceID')
                        $replacement = $getId
                    }

                    if ($producer.Count -ne 1) { throw "Expected one original ID producer in $($method.FullName)" }
                    $local = Get-StoredLocal $method $producer[0].Next
                    if ($local.VariableType.FullName -ne 'System.Int32') { throw "Unexpected ID type in $($method.FullName)" }
                    $local.VariableType = $module.ImportReference($getId.ReturnType)
                    $producer[0].Operand = $module.ImportReference($replacement)
                    $lookup[0].Operand = $module.ImportReference($resolve)

                    if ($kind -ne 'object') {
                        $branch = $producer[0].Next.Next.Next
                        if ($branch.OpCode.Name -notin 'brtrue','brtrue.s','brfalse','brfalse.s') {
                            throw "Unexpected ID condition in $($method.FullName)"
                        }
                        # Preserve the existing zero test with the full 64-bit ID.
                        $il = $method.Body.GetILProcessor()
                        $il.InsertBefore($branch, $il.Create([Mono.Cecil.Cil.OpCodes]::Call, $module.ImportReference($raw)))
                        Expand-Branches $method
                    }
                    $changes++
                }
            }
            $writer = [Mono.Cecil.WriterParameters]::new()
            $writer.WriteSymbols = $module.HasSymbols
            $assembly.Write((Join-Path $patched.FullName $filename), $writer)
            Write-Output "$filename : $changes ID paths patched"
        }
        finally { $assembly.Dispose() }
    }

    Write-Output "Patched assemblies staged in $($patched.FullName). Replace the originals together while Unity is closed."
}
finally {
    $resolver.Dispose()
    $editor.Dispose()
    $core.Dispose()
}
