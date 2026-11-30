param(
    [Parameter(Mandatory = $true)][string]$EditorDll,
    [Parameter(Mandatory = $true)][string]$UnityDataDirectory,
    [Parameter(Mandatory = $true)][string]$BackupDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $UnityDataDirectory 'il2cpp/build/deploy/Mono.Cecil.dll')

if (Test-Path -LiteralPath $BackupDirectory) { throw 'Backup directory must be new' }
$backup = New-Item -ItemType Directory -Path $BackupDirectory
$staging = New-Item -ItemType Directory -Path (Join-Path $backup.FullName 'patched')
$name = Split-Path -Leaf $EditorDll
$original = Join-Path $backup.FullName $name
Copy-Item -LiteralPath $EditorDll -Destination $original

$unity = [Mono.Cecil.AssemblyDefinition]::ReadAssembly(
    (Join-Path $UnityDataDirectory 'Managed/UnityEngine/UnityEditor.CoreModule.dll'))
$behavior = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($original)
try {
    $target = @($unity.MainModule.GetType('UnityEditor.EditorUtility').Methods | Where-Object {
        $_.Name -eq 'EntityIdToObject' -and $_.IsStatic -and $_.Parameters.Count -eq 1 -and
        $_.Parameters[0].ParameterType.FullName -eq 'UnityEngine.EntityId' -and
        $_.ReturnType.FullName -eq 'UnityEngine.Object'
    })
    $callback = @($behavior.MainModule.GetType('BehaviorDesigner.Editor.ExternalBehaviorInspector').Methods | Where-Object {
        $_.Name -eq 'ClickAction' -and $_.IsStatic -and $_.HasBody -and
        $_.ReturnType.FullName -eq 'System.Boolean' -and $_.Parameters.Count -eq 2 -and
        $_.Parameters[0].ParameterType.FullName -eq 'System.Int32' -and
        $_.Parameters[1].ParameterType.FullName -eq 'System.Int32' -and
        $_.CustomAttributes.AttributeType.FullName -contains 'UnityEditor.Callbacks.OnOpenAssetAttribute'
    })
    if ($target.Count -ne 1 -or $callback.Count -ne 1) { throw 'Unexpected Unity or Behavior Designer API' }
    $lookup = @($callback[0].Body.Instructions | Where-Object {
        $_.OpCode.Name -eq 'call' -and $_.Previous.OpCode.Name -eq 'ldarg.0' -and
        $_.Operand.FullName -eq 'UnityEngine.Object UnityEditor.EditorUtility::InstanceIDToObject(System.Int32)'
    })
    if ($lookup.Count -ne 1) { throw 'Expected exactly one legacy asset lookup' }

    # Unity 6.6 passes the full EntityId to OnOpenAsset.
    $callback[0].Parameters[0].ParameterType = $behavior.MainModule.ImportReference($target[0].Parameters[0].ParameterType)
    $lookup[0].Operand = $behavior.MainModule.ImportReference($target[0])
    $behavior.Write((Join-Path $staging.FullName $name))
    Write-Output "Patched assembly staged in $($staging.FullName)"
}
finally {
    $behavior.Dispose()
    $unity.Dispose()
}
