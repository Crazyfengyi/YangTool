using BehaviorDesigner.Runtime;
using DataStruct;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 将 ThroughWorld 角色属性与受击入口适配到 Battle 技能系统
/// </summary>
public sealed class ThroughWorldBattleAdapter : MonoBehaviour, ISkillStatProvider, IDamageable, ISkillComboCastExecutor
{
    [SerializeField, LabelText("角色")] private RoleBase role; // 显式指定的角色对象
    [SerializeField, LabelText("Battle施法器")] private SkillCaster caster; // 统一施法会话入口
    [SerializeField, LabelText("Battle技能执行树")] private ThroughWorldBattleTreeExecutor treeExecutor;
    [SerializeField, LabelText("连招演示技能表")] private TextAsset comboDemoTable;
    [SerializeField, LabelText("正式普攻时间线")] private UnityEngine.Timeline.TimelineAsset[] normalAttackTimelines;
    private cfg.skill.TbSkill comboTable;

    /// <summary>
    /// 按角色属性读取 Battle 公式支持的攻击和防御
    /// </summary>
    public float GetSkillStat(StatType type)
    {
        if (role == null) return 0;
        CharacterStats battleStats = GetComponent<CharacterStats>();
        if (type == StatType.Attack || type == StatType.Defense)
        {
            float value = role.roleAttributeControl != null && role.roleAttributeControl.attributesDic != null
                ? role.GetRoleAttributeValue(type == StatType.Attack ? RoleAttribute.Atk : RoleAttribute.Def) : 0;
            if (battleStats == null) return value;
            battleStats.SetBaseValue(type, value);
            return battleStats.GetValue(type);
        }
        return battleStats != null ? battleStats.GetValue(type) : 0;
    }

    /// <summary>
    /// 接收 Battle 已完成防御和暴击计算的伤害 不再次调用旧减防
    /// </summary>
    public bool TakeDamage(float amount, SkillContext context)
    {
        if (role == null || !role.IsCanBeHit() || amount <= 0) return false;
        var info = new DamageInfo
        {
            damage = amount,
            atkPos = context != null ? context.OriginPoint : transform.position,
            behitPos = role.FirstCollider != null ? role.ClosestColliderPos(context != null ? context.OriginPoint : transform.position) : role.transform.position
        };
        role.BeHit(ref info);
        role.ShowBeHitEffect(info.beHitEffectInfo);
        return true;
    }

    /// <summary>
    /// 根据技能编号读取技能表并提交整合技能。
    /// </summary>
    public bool TryCast(int skillId, GameObject target, out SkillCastSession session, Behavior scheduler = null)
    {
        session = null;
        if (GameTableManager.Instance == null || GameTableManager.Instance.Tables == null)
            return Reject(skillId, "技能表未初始化");
        return TryCast(skillId, GameTableManager.Instance.Tables.TbSkill.GetOrDefault(skillId), target, out session, scheduler);
    }

    /// <summary>
    /// 通过技能表为连招提交整合施法，并确认步骤引用与映射一致。
    /// </summary>
    public bool TryCastCombo(SkillComboStep step, SkillCastRequest request, out SkillCastSession session)
    {
        session = null;
        if (step == null || request == null || (request.Target == null && request.Direction.sqrMagnitude < 0.0001f))
            return Reject(step != null ? step.SkillTableId : 0, "连招目标或配置缺失");
        if (role is PlayerController player && step.SkillTableId >= 1010 && step.SkillTableId <= 1012 && !player.CanUseGroundNormalAttack)
            return Reject(step.SkillTableId, "空中无法普攻");
        cfg.skill.Skill table;
        string tableSource = comboDemoTable != null ? $"演示表 {comboDemoTable.name}" : "GameTableManager 正式表";
        try
        {
            if (comboDemoTable != null)
            {
                if (comboTable == null) comboTable = new cfg.skill.TbSkill(SimpleJSON.JSON.Parse(comboDemoTable.text));
                table = comboTable.GetOrDefault(step.SkillTableId);
            }
            else
            {
                var manager = GameTableManager.Instance;
                if (manager == null || manager.Tables == null)
                    return Reject(step.SkillTableId, $"{tableSource} 未初始化 请从 Init 启动并等待配置加载完成");
                table = manager.Tables.TbSkill.GetOrDefault(step.SkillTableId);
            }
        }
        catch (System.Exception exception)
        {
            return Reject(step.SkillTableId, $"读取连招技能表失败：{exception.Message}");
        }
        if (table == null)
            return Reject(step.SkillTableId, $"{tableSource} 缺少表行 请检查当前加载的 skill_tbskill 资源版本");
        if (string.IsNullOrWhiteSpace(table.ResName))
            return Reject(step.SkillTableId, $"{tableSource} 的 ResName 为空");
        var mapping = Resources.Load<ThroughWorldBattleSkill>(table.ResName);
        if (mapping == null || mapping.skill != step.Skill)
            return Reject(step.SkillTableId, "连招技能定义与表中映射不一致");
        return TryCast(mapping, table, request.Target, out session, null, null, request);
    }

    /// <summary>
    /// 根据已读取的表行加载技能映射并提交施法。
    /// </summary>
    public bool TryCast(int skillId, cfg.skill.Skill table, GameObject target, out SkillCastSession session, Behavior scheduler = null)
    {
        session = null;
        if (table == null || table.Id != skillId) return Reject(skillId, "技能表行缺失或编号不符");
        if (string.IsNullOrWhiteSpace(table.ResName)) return Reject(skillId, "映射资源地址为空");
        var mapping = Resources.Load<ThroughWorldBattleSkill>(table.ResName);
        if (mapping == null) return Reject(skillId, $"无法加载技能映射 {table.ResName}");
        return TryCast(mapping, table, target, out session, scheduler);
    }

    /// <summary>
    /// 根据技能表和独立执行器提交施法
    /// </summary>
    public bool TryCastWithExecutor(int skillId, cfg.skill.Skill table, GameObject target,
        ISkillCastExecutor executor, out SkillCastSession session)
    {
        session = null;
        if (table == null || table.Id != skillId || string.IsNullOrWhiteSpace(table.ResName))
            return Reject(skillId, "技能表行或映射地址无效");
        var mapping = Resources.Load<ThroughWorldBattleSkill>(table.ResName);
        if (mapping == null || executor == null) return Reject(skillId, "技能映射或执行器缺失");
        return TryCast(mapping, table, target, out session, null, executor);
    }

    /// <summary>
    /// 根据技能表与映射提交一次独立 Battle 施法会话
    /// </summary>
    public bool TryCast(ThroughWorldBattleSkill mapping, GameObject target, out SkillCastSession session, Behavior scheduler = null)
    {
        session = null;
        if (mapping == null || GameTableManager.Instance == null || GameTableManager.Instance.Tables == null)
            return Reject(mapping, "技能映射或技能表未初始化");

        var table = GameTableManager.Instance.Tables.TbSkill.GetOrDefault(mapping.skillId);
        return TryCast(mapping, table, target, out session, scheduler);
    }

    /// <summary>
    /// 使用已加载的技能表行提交施法 测试场景可独立加载表文件
    /// </summary>
    public bool TryCast(ThroughWorldBattleSkill mapping, cfg.skill.Skill table, GameObject target, out SkillCastSession session, Behavior scheduler = null, ISkillCastExecutor customExecutor = null, SkillCastRequest aimRequest = null)
    {
        session = null;
        if (role == null || caster == null || mapping == null || mapping.skill == null)
            return Reject(mapping, "角色、施法器或技能定义缺失");
        if (table == null || table.Atk == null)
            return Reject(table != null ? table.Id : mapping.skillId, "技能表行缺失或未配置伤害");
        if (table.ResourceCost < 0f || float.IsNaN(table.ResourceCost ?? 0f) || float.IsInfinity(table.ResourceCost ?? 0f))
            return Reject(table.Id, "资源消耗必须为非负有限数值");

        UnityEngine.Timeline.TimelineAsset timeline = mapping.timeline;
        bool directionalCombo = aimRequest != null && aimRequest.Target == null && aimRequest.Direction.sqrMagnitude > 0.0001f
            && table.Id >= 1010 && table.Id <= 1012;
        if (directionalCombo)
        {
            int index = table.Id - 1010;
            if (normalAttackTimelines == null || index >= normalAttackTimelines.Length || normalAttackTimelines[index] == null)
                return Reject(table.Id, "正式普攻时间线缺失");
            timeline = normalAttackTimelines[index];
        }
        ISkillCastExecutor executor = customExecutor;
        if (executor == null) switch (table.TimelineORbehavior)
        {
            case 0:
                var player = caster.GetComponent<SkillTimelinePlayer>();
                if (timeline == null || player == null || !player.CanPlay(timeline))
                    return Reject(table.Id, "Timeline 资源或执行器不可用");
                break;
            case 1:
                if (mapping.behaviorTree == null || treeExecutor == null)
                    return Reject(table.Id, "缺少技能执行树资源或组件");
                if (treeExecutor.ConflictsWith(role, scheduler, mapping.behaviorTree))
                    return Reject(table.Id, "技能执行树与调度树或旧技能树冲突");
                executor = treeExecutor.Create(mapping.behaviorTree);
                if (!executor.CanBegin())
                    return Reject(table.Id, "技能执行树不可用，请检查组件、根节点及专用执行树设置");
                break;
            default:
                return Reject(table.Id, $"不支持的 TimelineORbehavior 值 {table.TimelineORbehavior}");
        }
        caster.AddSkill(mapping.skill);
        Vector3 origin = caster.GetOriginPosition();
        Vector3 direction = aimRequest != null ? aimRequest.Direction : target != null ? target.transform.position - origin : transform.forward;
        Vector3 point = aimRequest != null ? aimRequest.Point : target != null ? target.transform.position : origin;
        return caster.TryCast(new SkillCastRequest
        {
            Skill = mapping.skill,
            TableSkillId = table.Id,
            Timeline = executor == null && table.TimelineORbehavior == 0 ? timeline : null,
            TargetTypeOverride = directionalCombo ? SkillTargetType.Direction : (SkillTargetType?)null,
            Executor = executor,
            TableDamage = new SkillTableDamage(table.Atk.Num, table.Atk.Percent),
            RangeOverride = table.AtkRang,
            CooldownOverride = table.Cd,
            SkillTableId = table.Id,
            SkillTable = table,
            Target = target,
            Point = point,
            Direction = direction.sqrMagnitude > 0 ? direction.normalized : transform.forward
        }, out session);
    }

    /// <summary>
    /// 记录被拒绝的技能编号和配置原因。
    /// </summary>
    private bool Reject(ThroughWorldBattleSkill mapping, string reason)
    {
        return Reject(mapping != null ? mapping.skillId : 0, reason);
    }

    /// <summary>
    /// 根据技能编号记录施法请求被拒绝的原因。
    /// </summary>
    private bool Reject(int skillId, string reason)
    {
        Debug.LogWarning($"ThroughWorld Battle 技能 {skillId}：{reason}", this);
        return false;
    }

    /// <summary>
    /// 打断当前 Battle 施法
    /// </summary>
    public void CancelCast()
    {
        if (caster != null) caster.CancelCast();
    }

    /// <summary>
    /// 只打断调度节点提交的指定会话。
    /// </summary>
    public void CancelCast(SkillCastSession session)
    {
        if (caster != null) caster.CancelCast(session);
    }
}
