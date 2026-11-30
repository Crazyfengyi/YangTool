param(
    [Parameter(Mandatory = $true)][string]$OdinDirectory,
    [Parameter(Mandatory = $true)][string]$UnityDataDirectory,
    [Parameter(Mandatory = $true)][string]$BackupDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $UnityDataDirectory 'il2cpp/build/deploy/Mono.Cecil.dll')

$source = Join-Path $OdinDirectory 'Assemblies/Sirenix.Reflection.Editor.dll'
if (Test-Path -LiteralPath $BackupDirectory) { throw 'Backup directory must be new' }
$backup = New-Item -ItemType Directory -Path $BackupDirectory
$staging = New-Item -ItemType Directory -Path (Join-Path $backup.FullName 'patched')
$original = Join-Path $backup.FullName 'Sirenix.Reflection.Editor.dll'
Copy-Item -LiteralPath $source -Destination $original

$unity = [Mono.Cecil.AssemblyDefinition]::ReadAssembly(
    (Join-Path $UnityDataDirectory 'Managed/UnityEngine/UnityEngine.UIElementsModule.dll'))
$odin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($original)
try {
    $target = @($unity.MainModule.GetType('UnityEngine.UIElements.IMGUIContainer').Methods | Where-Object {
        $_.Name -eq 'GetCurrentIMGUIContainer' -and $_.IsStatic -and $_.Parameters.Count -eq 0 -and
        $_.ReturnType.FullName -eq 'UnityEngine.UIElements.IMGUIContainer'
    })
    if ($target.Count -ne 1) { throw 'Unexpected Unity IMGUIContainer API' }

    $wrapper = $odin.MainModule.GetType('Sirenix.Reflection.Editor.UIElementsUtility_Internals')
    $method = @($wrapper.Methods | Where-Object { $_.Name -eq 'GetCurrentIMGUIContainer' -and $_.HasBody })
    if ($method.Count -ne 1) { throw 'Unexpected Odin IMGUI wrapper' }
    $call = @($method[0].Body.Instructions | Where-Object {
        $_.OpCode.Name -eq 'call' -and $_.Operand -is [Mono.Cecil.MethodReference] -and
        $_.Operand.Name -eq 'GetCurrentIMGUIContainer' -and
        $_.Operand.DeclaringType.FullName -in @(
            'UnityEngine.UIElements.UIElementsUtility',
            'UnityEngine.UIElements.UIElementsIMGUIUtility'
        )
    })
    if ($call.Count -ne 1) { throw 'Expected one legacy Odin IMGUI lookup' }

    # Only this lookup moved in Unity 6.6. The two callback fields stay on UIElementsIMGUIUtility.
    $call[0].Operand = $odin.MainModule.ImportReference($target[0])
    $odin.Write((Join-Path $staging.FullName 'Sirenix.Reflection.Editor.dll'))
    Write-Output "Patched assembly staged in $($staging.FullName)"
}
finally {
    $odin.Dispose()
    $unity.Dispose()
}
