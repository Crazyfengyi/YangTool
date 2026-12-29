param(
    [Parameter(Mandatory = $true)][string]$OdinDirectory,
    [Parameter(Mandatory = $true)][string]$UnityDataDirectory,
    [Parameter(Mandatory = $true)][string]$BackupDirectory
)

$ErrorActionPreference = 'Stop'
$cecil = Join-Path $UnityDataDirectory 'il2cpp/build/deploy'
Add-Type -Path (Join-Path $cecil 'Mono.Cecil.dll')
Add-Type -Path (Join-Path $cecil 'Mono.Cecil.Rocks.dll')

$name = 'Sirenix.OdinInspector.Editor.dll'
$source = Join-Path $OdinDirectory "Assemblies/$name"
if (Test-Path -LiteralPath $BackupDirectory) { throw 'Backup directory must be new' }
$backup = New-Item -ItemType Directory -Path $BackupDirectory
$staging = New-Item -ItemType Directory -Path (Join-Path $backup.FullName 'patched')
$original = Join-Path $backup.FullName $name
Copy-Item -LiteralPath $source -Destination $original
$pdb = [IO.Path]::ChangeExtension($source, '.pdb')
if (Test-Path -LiteralPath $pdb) { Copy-Item -LiteralPath $pdb -Destination $backup.FullName }

$resolver = [Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory((Resolve-Path (Join-Path $OdinDirectory 'Assemblies')).Path)
$resolver.AddSearchDirectory((Join-Path $UnityDataDirectory 'Managed/UnityEngine'))
$resolver.AddSearchDirectory((Join-Path $UnityDataDirectory 'Managed'))
$reader = [Mono.Cecil.ReaderParameters]::new()
$reader.AssemblyResolver = $resolver
$reader.ReadSymbols = Test-Path -LiteralPath $pdb
$odin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($original, $reader)
try {
    $module = $odin.MainModule
    $drawerUtilities = $module.GetType('Sirenix.OdinInspector.Editor.DrawerUtilities')
    $method = @($drawerUtilities.Methods | Where-Object { $_.Name -eq 'ProcessDrawerType' -and $_.HasBody })
    if ($method.Count -ne 1) { throw 'Unexpected Odin drawer registration method' }
    $body = $method[0].Body
    [Mono.Cecil.Rocks.MethodBodyRocks]::SimplifyMacros($body)

    $register = @($body.Instructions | Where-Object {
        $_.OpCode.Name -eq 'call' -and $_.Operand.Name -eq 'InsertSortedIntoAllDrawerTypes' -and
        $_.Previous.OpCode.Name -eq 'ldloc' -and $_.Next.OpCode.Name -eq 'ldloc' -and
        $_.Next.Next.OpCode.Name -eq 'ldc.i4' -and $_.Next.Next.Operand -eq 1 -and
        $_.Next.Next.Next.OpCode.Name -eq 'add'
    })
    if ($register.Count -ne 1) { throw 'Unexpected Unity drawer registration loop' }
    $loadRegisteredDrawer = $register[0].Previous
    $nextDrawer = $register[0].Next
    $openArguments = @{
        AbstractTypeUnityPropertyDrawer_TArg2 = 'Sirenix.OdinInspector.Editor.AbstractTypeUnityPropertyDrawer`3'
        UnityPropertyAttributeDrawer_TArg1 = 'Sirenix.OdinInspector.Editor.UnityPropertyAttributeDrawer`3'
        UnityDecoratorAttributeDrawer_TArg1 = 'Sirenix.OdinInspector.Editor.Drawers.UnityDecoratorAttributeDrawer`3'
    }
    $starts = foreach ($field in $openArguments.Keys) {
        $argument = @($body.Instructions | Where-Object { $_.OpCode.Name -eq 'ldsfld' -and $_.Operand.Name -eq $field })
        if ($argument.Count -ne 1) { throw "Unexpected generic argument $field" }
        $value = $argument[0]
        $afterArgument = $body.Instructions | Select-Object -Skip ($body.Instructions.IndexOf($value) + 1) -First 7
        $calls = @($afterArgument | Where-Object { $_.OpCode.Name -eq 'callvirt' -and $_.Operand.Name -eq 'MakeGenericType' })
        if ($calls.Count -ne 1) { throw "Unexpected generic construction for $field" }
        $call = $calls[0]
        if ($value.Next.OpCode.Name -ne 'stelem.ref' -or $call.OpCode.Name -ne 'callvirt' -or
            $call.Operand.Name -ne 'MakeGenericType' -or $call.Next.OpCode.Name -ne 'stloc' -or
            $call.Next.Operand -ne $loadRegisteredDrawer.Operand -or $call.Next.Next.OpCode.Name -ne 'br' -or
            $call.Next.Next.Operand -ne $loadRegisteredDrawer) { throw "Unexpected wrapper construction for $field" }
        $start = $value.Previous
        while ($start -and $start.OpCode.Name -ne 'ldtoken') { $start = $start.Previous }
        if (-not $start -or $start.Operand.FullName -ne $openArguments[$field]) {
            throw "Unexpected wrapper type for $field"
        }
        $start
    }

    $type = @($module.GetTypeReferences() | Where-Object FullName -eq 'System.Type')[0]
    $getType = [Mono.Cecil.MethodReference]::new('GetType', $type, $type)
    $getType.Parameters.Add([Mono.Cecil.ParameterDefinition]::new($module.TypeSystem.String))
    $il = $body.GetILProcessor()
    foreach ($start in $starts) {
        # 保留分支目标 在 CoreCLR 上仅跳过无法构造的开放泛型包装
        $loadWrapper = $il.Create([Mono.Cecil.Cil.OpCodes]::Ldtoken, [Mono.Cecil.TypeReference]$start.Operand)
        $call = $il.Create([Mono.Cecil.Cil.OpCodes]::Call, $getType)
        $branch = $il.Create([Mono.Cecil.Cil.OpCodes]::Brtrue, $nextDrawer)
        $start.OpCode = [Mono.Cecil.Cil.OpCodes]::Ldstr
        $start.Operand = 'System.Object, System.Private.CoreLib'
        $il.InsertAfter($start, $call)
        $il.InsertAfter($call, $branch)
        $il.InsertAfter($branch, $loadWrapper)
    }
    [Mono.Cecil.Rocks.MethodBodyRocks]::OptimizeMacros($body)
    # 保持调试符号与修补后的方法偏移一致
    $writer = [Mono.Cecil.WriterParameters]::new()
    $writer.WriteSymbols = $module.HasSymbols
    $odin.Write((Join-Path $staging.FullName $name), $writer)
    Write-Output "Patched assembly staged in $($staging.FullName)"
}
finally {
    $odin.Dispose()
    $resolver.Dispose()
}
