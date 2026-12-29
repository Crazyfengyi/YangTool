param(
    [Parameter(Mandatory = $true)][string]$OdinDirectory,
    [Parameter(Mandatory = $true)][string]$UnityDataDirectory,
    [Parameter(Mandatory = $true)][string]$BackupDirectory,
    [switch]$SerializationEditor
)

$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $UnityDataDirectory 'il2cpp/build/deploy/Mono.Cecil.dll')

if (Test-Path -LiteralPath $BackupDirectory) { throw 'Backup directory must be new' }
$backup = New-Item -ItemType Directory -Path $BackupDirectory
$staging = New-Item -ItemType Directory -Path (Join-Path $backup.FullName 'patched')
$variants = @('.', 'NoEditor', 'NoEmitAndNoEditor')
$assemblyName = 'Sirenix.Utilities.dll'
$typeName = 'Sirenix.Utilities.UnityExtensions'
if ($SerializationEditor) {
    # 撤销记录使用序列化程序集中的独立实现，仅修补编辑器版本。
    $variants = @('.')
    $assemblyName = 'Sirenix.Serialization.dll'
    $typeName = 'Sirenix.Serialization.Utilities.UnityExtensions'
}

$unity = [Mono.Cecil.AssemblyDefinition]::ReadAssembly(
    (Join-Path $UnityDataDirectory 'Managed/UnityEngine/UnityEngine.CoreModule.dll'))
try {
    $unityObject = $unity.MainModule.GetType('UnityEngine.Object')
    if ($unityObject.Fields.Name -contains 'm_CachedPtr') { throw 'This Unity version does not need the patch' }
    $equality = @($unityObject.Methods | Where-Object {
        $_.Name -eq 'op_Equality' -and $_.IsPublic -and $_.IsStatic -and
        $_.ReturnType.FullName -eq 'System.Boolean' -and
        $_.Parameters.Count -eq 2 -and
        ($_.Parameters.ParameterType.FullName -join ',') -eq 'UnityEngine.Object,UnityEngine.Object'
    })
    if ($equality.Count -ne 1) { throw 'Unexpected Unity object equality API' }

    foreach ($variant in $variants) {
        $source = Join-Path $OdinDirectory "Assemblies/$variant/$assemblyName"
        $backupFolder = Join-Path $backup.FullName $variant
        $stagingFolder = Join-Path $staging.FullName $variant
        if ($variant -ne '.') {
            New-Item -ItemType Directory -Path $backupFolder, $stagingFolder | Out-Null
        }
        $original = Join-Path $backupFolder $assemblyName
        Copy-Item -LiteralPath $source -Destination $original

        $reader = [Mono.Cecil.ReaderParameters]::new()
        $pdb = [IO.Path]::ChangeExtension($source, '.pdb')
        if ($SerializationEditor -and (Test-Path -LiteralPath $pdb)) {
            Copy-Item -LiteralPath $pdb -Destination $backupFolder
            $reader.ReadSymbols = $true
        }
        $odin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($original, $reader)
        try {
            $type = $odin.MainModule.GetType($typeName)
            $method = @($type.Methods | Where-Object {
                $_.Name -eq 'SafeIsUnityNull' -and $_.HasBody -and $_.IsStatic -and
                $_.ReturnType.FullName -eq 'System.Boolean' -and $_.Parameters.Count -eq 1 -and
                $_.Parameters[0].ParameterType.FullName -eq 'UnityEngine.Object'
            })
            if ($method.Count -ne 1) { throw "Unexpected Odin null check in $variant" }
            $failure = @($method[0].Body.Instructions | Where-Object {
                $_.OpCode.Name -eq 'ldstr' -and $_.Operand -like "Could not find the field 'm_CachedPtr'*"
            })
            if ($failure.Count -ne 1) { throw "Expected the original null check in $variant" }

            $message = $failure[0]
            $exception = $message.Next
            $throw = $exception.Next
            if ($message.Previous.OpCode.Name -ne 'brtrue.s' -or $message.Previous.Operand -ne $throw.Next -or
                $exception.OpCode.Name -ne 'newobj' -or
                $exception.Operand.DeclaringType.FullName -ne 'System.NotSupportedException' -or
                $throw.OpCode.Name -ne 'throw') { throw "Unexpected Odin fallback in $variant" }

            # 保留旧版 Unity 的指针判空 仅替换找不到字段时的异常分支
            $message.OpCode = [Mono.Cecil.Cil.OpCodes]::Ldarg_0
            $message.Operand = $null
            $exception.OpCode = [Mono.Cecil.Cil.OpCodes]::Ldnull
            $exception.Operand = $null
            $throw.OpCode = [Mono.Cecil.Cil.OpCodes]::Call
            $throw.Operand = $odin.MainModule.ImportReference($equality[0])
            $il = $method[0].Body.GetILProcessor()
            $il.InsertAfter($throw, $il.Create([Mono.Cecil.Cil.OpCodes]::Ret))
            # Cecil 会重新排列方法编号 更新模块标识以便 Unity 重建 TypeCache
            $writer = [Mono.Cecil.WriterParameters]::new()
            $writer.DeterministicMvid = $true
            $writer.WriteSymbols = $odin.MainModule.HasSymbols
            $odin.Write((Join-Path $stagingFolder $assemblyName), $writer)
        }
        finally {
            $odin.Dispose()
        }
    }
    Write-Output "Patched assemblies staged in $($staging.FullName)"
}
finally {
    $unity.Dispose()
}
