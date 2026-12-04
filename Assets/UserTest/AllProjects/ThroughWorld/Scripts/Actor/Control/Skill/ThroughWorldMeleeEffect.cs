using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 使用技能表伤害对角色前方扇形范围进行命中检测
/// </summary>
[CreateAssetMenu(menuName = "ThroughWorld/近战伤害效果")]
public sealed class ThroughWorldMeleeEffect : SkillEffect
{
    [SerializeField, LabelText("攻击夹角"), Range(0f, 360f)] private float angle = 120f; // 扇形夹角
    [SerializeField, LabelText("目标层级")] private LayerMask targetMask = ~0; // 候选目标层级

    /// <summary>
    /// 对范围内可攻击阵营的角色结算一次伤害
    /// </summary>
    public override void Execute(SkillContext context)
    {
        if (context?.Caster == null || !context.TableDamage.HasValue) return;
        RoleBase attacker = context.Caster.GetComponent<RoleBase>();
        if (attacker == null) return;
        float radius = Mathf.Max(0f, context.RangeOverride ?? context.Skill.Range);
        if (radius <= 0f) return;
        Vector3 origin = attacker.transform.position;
        Vector3 forward = attacker is PlayerController player && player.modelRoot != null
            ? player.modelRoot.transform.forward : attacker.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) return;
        var damaged = new HashSet<GameObject>();
        foreach (Collider hit in Physics.OverlapSphere(origin, radius, targetMask, QueryTriggerInteraction.Collide))
        {
            RoleBase target = hit.GetComponentInParent<RoleBase>();
            if (target == null || target == attacker || !target.isActiveAndEnabled || !target.IsCanBeHit() ||
                !attacker.canAtkCamp.HasFlag(target.campType) || damaged.Contains(target.gameObject)) continue;
            Vector3 offset = hit.ClosestPoint(origin) - origin;
            offset.y = 0f;
            if (offset.sqrMagnitude > 0.0001f && Vector3.Angle(forward, offset) > angle * 0.5f) continue;
            damaged.Add(target.gameObject);
            IDamageable damageable = target.GetComponent<IDamageable>();
            if (damageable == null) continue;
            SkillTableDamage table = context.TableDamage.Value;
            SkillDamageResult result = SkillDamageTool.Calculate(context, target.gameObject, table.BaseDamage, table.AttackScale, SkillPowerType.Attack);
            if (damageable.TakeDamage(result.Amount, context)) context.ReportHit(target.gameObject, hit.ClosestPoint(origin));
        }
    }
}
