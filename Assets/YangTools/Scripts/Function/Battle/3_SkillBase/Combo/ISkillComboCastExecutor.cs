/// <summary>
/// 为连招步骤提交外部技能施法会话。
/// </summary>
public interface ISkillComboCastExecutor
{
    /// <summary>
    /// 使用本次步骤和瞄准请求开始施法。
    /// </summary>
    bool TryCastCombo(SkillComboStep step, SkillCastRequest request, out SkillCastSession session);
}
