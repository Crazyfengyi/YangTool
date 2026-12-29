# 从提交 6b428555 的配套 DLL 和 PDB 重建时，先运行 Patch-OdinCoreCLRDrawers.ps1。
# 将其输出的两个文件放入工作副本的 Assemblies 目录，再用本脚本生成 Unity 7 版本。
param(
    [Parameter(Mandatory = $true)][string]$OdinDirectory,
    [Parameter(Mandatory = $true)][string]$UnityDataDirectory,
    [Parameter(Mandatory = $true)][string]$BackupDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $UnityDataDirectory 'il2cpp/build/deploy/Mono.Cecil.dll')

if (Test-Path -LiteralPath $BackupDirectory) { throw 'Backup directory must be new' }
$backup = New-Item -ItemType Directory -Path $BackupDirectory
$staging = New-Item -ItemType Directory -Path (Join-Path $backup.FullName 'patched')
$name = 'Sirenix.OdinInspector.Editor.dll'
$original = Join-Path $backup.FullName $name
Copy-Item -LiteralPath (Join-Path $OdinDirectory "Assemblies/$name") -Destination $original
$pdb = Join-Path $OdinDirectory 'Assemblies/Sirenix.OdinInspector.Editor.pdb'
if (Test-Path -LiteralPath $pdb) { Copy-Item -LiteralPath $pdb -Destination $backup.FullName }

$engine = Join-Path $UnityDataDirectory 'Managed/UnityEngine'
$elements = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $engine 'UnityEngine.UIElementsModule.dll'))
$controls = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $engine 'UnityEngine.UIElementsControlsModule.dll'))
$resolver = [Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory((Join-Path $OdinDirectory 'Assemblies'))
$resolver.AddSearchDirectory((Join-Path $UnityDataDirectory 'Managed'))
$resolver.AddSearchDirectory($engine)
$reader = [Mono.Cecil.ReaderParameters]::new()
$reader.AssemblyResolver = $resolver
$reader.ReadSymbols = Test-Path -LiteralPath $pdb
$odin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($original, $reader)
try {
    # Unity 7 将 Label 移至控件模块 其他 UIElements 类型仍由原模块提供
    $type = 'UnityEngine.UIElements.Label'
    $label = $controls.MainModule.GetType($type)
    if ($elements.MainModule.GetType($type) -or !$label.IsPublic) { throw 'Unexpected Unity Label module' }
    $references = @($odin.MainModule.GetTypeReferences() | Where-Object {
        $_.FullName -eq $type -and $_.Scope.Name -eq $elements.Name.Name
    })
    if ($references.Count -ne 1) { throw 'Expected one legacy Odin Label reference' }
    $references[0].Scope = $odin.MainModule.ImportReference($label).Scope
    $writer = [Mono.Cecil.WriterParameters]::new()
    $writer.DeterministicMvid = $true
    $writer.WriteSymbols = $odin.MainModule.HasSymbols
    $odin.Write((Join-Path $staging.FullName $name), $writer)
    Write-Output "Patched assembly staged in $($staging.FullName)"
}
finally {
    $odin.Dispose()
    $resolver.Dispose()
    $controls.Dispose()
    $elements.Dispose()
}
