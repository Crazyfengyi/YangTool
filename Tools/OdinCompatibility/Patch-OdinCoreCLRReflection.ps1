param(
    [Parameter(Mandatory = $true)][string]$OdinDirectory,
    [Parameter(Mandatory = $true)][string]$UnityDataDirectory,
    [Parameter(Mandatory = $true)][string]$BackupDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $UnityDataDirectory 'il2cpp/build/deploy/Mono.Cecil.dll')
$name = 'Sirenix.Reflection.Editor.dll'
if (Test-Path -LiteralPath $BackupDirectory) { throw 'Backup directory must be new' }
$backup = New-Item -ItemType Directory -Path $BackupDirectory
$staging = New-Item -ItemType Directory -Path (Join-Path $backup.FullName 'patched')
$original = Join-Path $backup.FullName $name
Copy-Item -LiteralPath (Join-Path $OdinDirectory "Assemblies/$name") -Destination $original

$odin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($original)
try {
    $module = $odin.MainModule
    $namespace = 'System.Runtime.CompilerServices'
    $attributeName = 'IgnoresAccessChecksToAttribute'
    $wrappers = $module.GetType('Sirenix.Reflection.Editor.GUILayoutUtility_Internals')
    if (-not $wrappers -or $module.GetType("$namespace.$attributeName")) {
        throw 'Unexpected Odin reflection wrapper or patch already applied'
    }

    # 兼容范围仅限此 Odin 封装程序集已直接引用的 Unity 模块
    $targets = @('UnityEngine.IMGUIModule', 'UnityEngine.UIElementsModule', 'UnityEngine.CoreModule',
        'UnityEditor.CoreModule', 'UnityEditor')
    foreach ($target in $targets) {
        if ($target -notin $module.AssemblyReferences.Name) { throw "Missing expected dependency $target" }
    }

    $baseType = [Mono.Cecil.TypeReference]::new('System', 'Attribute', $module, $module.TypeSystem.Object.Scope)
    $attribute = [Mono.Cecil.TypeDefinition]::new($namespace, $attributeName,
        [Mono.Cecil.TypeAttributes]'NotPublic, Sealed, BeforeFieldInit', $baseType)
    $ctor = [Mono.Cecil.MethodDefinition]::new('.ctor',
        [Mono.Cecil.MethodAttributes]'Public, HideBySig, SpecialName, RTSpecialName', $module.TypeSystem.Void)
    $ctor.Parameters.Add([Mono.Cecil.ParameterDefinition]::new('assemblyName',
        [Mono.Cecil.ParameterAttributes]::None, $module.TypeSystem.String))
    $baseCtor = [Mono.Cecil.MethodReference]::new('.ctor', $module.TypeSystem.Void, $baseType)
    $baseCtor.HasThis = $true
    $il = $ctor.Body.GetILProcessor()
    $il.Emit([Mono.Cecil.Cil.OpCodes]::Ldarg_0)
    $il.Emit([Mono.Cecil.Cil.OpCodes]::Call, $baseCtor)
    $il.Emit([Mono.Cecil.Cil.OpCodes]::Ret)
    $attribute.Methods.Add($ctor)
    $module.Types.Add($attribute)

    foreach ($target in $targets) {
        $permission = [Mono.Cecil.CustomAttribute]::new($ctor)
        $permission.ConstructorArguments.Add([Mono.Cecil.CustomAttributeArgument]::new($module.TypeSystem.String, $target))
        $odin.CustomAttributes.Add($permission)
    }
    $odin.Write((Join-Path $staging.FullName $name))
    Write-Output "Patched assembly staged in $($staging.FullName)"
}
finally {
    $odin.Dispose()
}
