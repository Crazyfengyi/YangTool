param([string]$UnityDataDirectory = 'D:/Unity/7000.0.0a22/Editor/Data')
$ErrorActionPreference = 'Stop'
# 旧版 DOTween 不应将动态程序集传给 Type.GetType 解析
Add-Type -Path (Join-Path $UnityDataDirectory 'il2cpp/build/deploy/Mono.Cecil.dll')
$dll = Join-Path $PSScriptRoot '../Assets/YangTools/Plugins/Demigiant_DOTween/DOTween/DOTween.dll'
$assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($dll)
$method = ($assembly.MainModule.Types | Where-Object FullName -eq 'DG.Tweening.Core.Utils').Methods | Where-Object Name -eq 'GetLooseScriptType'
if (@($method.Body.Instructions | Where-Object { $_.Operand -and $_.Operand.ToString() -match 'get_IsDynamic' }).Count) {
    $assembly.Dispose()
    Write-Output 'DOTween dynamic assembly guard already applied'
    return
}
$start = @($method.Body.Instructions | Where-Object { $_.OpCode.Code -eq 'Ldstr' -and $_.Operand -eq '{0}, {1}' })[1]
$next = @($method.Body.Instructions | Where-Object Offset -eq 0x6b)[0]
$field = ($assembly.MainModule.Types | Where-Object FullName -eq 'DG.Tweening.Core.Utils').Fields | Where-Object Name -eq '_loadedAssemblies'
if (!$start -or !$next -or !$field) { throw 'Unexpected DOTween IL layout' }
$assemblyType = ($method.Body.Instructions | Where-Object { $_.Operand -and $_.Operand.ToString() -match 'Assembly::GetName' } | Select-Object -First 1).Operand.DeclaringType
$isDynamic = [Mono.Cecil.MethodReference]::new('get_IsDynamic', $assembly.MainModule.TypeSystem.Boolean, $assemblyType)
$isDynamic.HasThis = $true
$il = $method.Body.GetILProcessor()
$start.OpCode = [Mono.Cecil.Cil.OpCodes]::Nop
$start.Operand = $null
$cursor = $start
$guard = @(
    [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldsfld, $field),
    [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldloc_2),
    [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldelem_Ref),
    [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Callvirt, $isDynamic),
    [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Brtrue, $next),
    [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldstr, '{0}, {1}')
)
foreach ($instruction in $guard) { $il.InsertAfter($cursor, $instruction); $cursor = $instruction }
# 新增指令后使用长跳转 避免短跳转偏移溢出
foreach ($instruction in $method.Body.Instructions) {
    switch ($instruction.OpCode.Code.ToString()) {
        'Br_S' { $instruction.OpCode = [Mono.Cecil.Cil.OpCodes]::Br }
        'Brtrue_S' { $instruction.OpCode = [Mono.Cecil.Cil.OpCodes]::Brtrue }
        'Brfalse_S' { $instruction.OpCode = [Mono.Cecil.Cil.OpCodes]::Brfalse }
        'Blt_S' { $instruction.OpCode = [Mono.Cecil.Cil.OpCodes]::Blt }
    }
}
$backup = Join-Path $PSScriptRoot '../Library/DOTween.before-dynamic-guard.dll'
if (!(Test-Path $backup)) { Copy-Item -LiteralPath $dll -Destination $backup }
$temp = "$dll.patched"
$assembly.Write($temp)
$assembly.Dispose()
Move-Item -LiteralPath $temp -Destination $dll -Force
Write-Output 'Patched DOTween dynamic assembly lookup'