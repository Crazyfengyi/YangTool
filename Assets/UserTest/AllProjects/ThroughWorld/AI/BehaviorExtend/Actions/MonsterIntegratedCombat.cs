using System.Collections.Generic;
using BehaviorDesigner.Runtime.Tasks;
using DataStruct;
using Pathfinding;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 驱动普通怪物的巡逻 视野 追击和整合技能
/// </summary>
[TaskCategory("ThroughWorld/怪物")]
[TaskDescription("巡逻并在发现敌人后使用表驱动技能")]
public sealed class MonsterIntegratedCombat : Action
{
    private static readonly int SpeedParameter = Animator.StringToHash("Speed"); // 移动动画参数
    [LabelText("巡逻半径"), Min(0)] public float patrolRadius = 4f; // 初始点附近巡逻距离
    [LabelText("最短待机时间"), Min(0)] public float idleMin = 1f; // 巡逻停留下限
    [LabelText("最长待机时间"), Min(0)] public float idleMax = 3f; // 巡逻停留上限
    [LabelText("视野角度"), Range(0, 360)] public float viewAngle = 120f; // 首次发现目标的水平角度
    [LabelText("遮挡层")] public LayerMask obstacleLayers = Physics.DefaultRaycastLayers; // 阻挡视线的物理层
    [LabelText("安全距离"), Min(0)] public float safeDistance = 4f; // 无技能时与目标保持的距离
    [LabelText("技能公共冷却"), Min(0)] public float commonCooldown = 2f; // 成功施法后的公共间隔
    private readonly Collider[] candidates = new Collider[64]; // 重用索敌缓冲
    private readonly RaycastHit[] hits = new RaycastHit[64]; // 重用遮挡检测缓冲
    private readonly List<RunTimeSkillData> available = new List<RunTimeSkillData>(); // 可选技能缓冲
    private readonly Dictionary<int, ThroughWorldBattleSkill> mappings = new Dictionary<int, ThroughWorldBattleSkill>(); // 已解析的技能映射
    private Monster monster; // 当前怪物
    private AIPath path; // 当前寻路组件
    private SkillCaster caster; // Battle 施法器
    private SkillResource resource; // 技能资源
    private ThroughWorldBattleAdapter adapter; // 施法入口
    private SkillCastSession session; // 当前施法会话
    private RunTimeSkillData selected; // 当前锁定的技能
    private float cooldownUntil; // 公共冷却结束时间
    private float nextMove; // 下次规划路径的时间
    private float idleUntil; // 本次巡逻等待结束时间
    private float moveDeadline; // 本次路径超时时间
    private float nextCastAttempt; // 失败后再次提交的时间
    private bool returning; // 丢失目标后返回出生点
    private bool patrolling; // 正在前往巡逻点
    private Animator movementAnimator; // 提供移动参数的动画器

    /// <summary>
    /// 缓存与当前怪物同对象的战斗组件
    /// </summary>
    public override void OnAwake()
    {
        monster = GetComponent<Monster>();
        caster = GetComponent<SkillCaster>();
        resource = GetComponent<SkillResource>();
        adapter = GetComponent<ThroughWorldBattleAdapter>();
        Animator animator = monster != null ? monster.Animator : null;
        if (animator == null || animator.runtimeAnimatorController == null) return;
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash != SpeedParameter || parameter.type != AnimatorControllerParameterType.Float) continue;
            movementAnimator = animator;
            break;
        }
    }

    /// <summary>
    /// 更新目标 移动和技能状态
    /// </summary>
    public override TaskStatus OnUpdate()
    {
        if (monster == null || caster == null || adapter == null || !monster.IsCanAtk()) return TaskStatus.Running;
        path = monster.AIPath;
        if (path == null || !path.isActiveAndEnabled || AstarPath.active == null) return TaskStatus.Running;
        if (returning)
        {
            ReturnHome();
            return TaskStatus.Running;
        }
        GameObject target = monster.Target;
        if (target != null && !ValidLockedTarget(target))
        {
            monster.SetIntegratedTarget(null);
            if (session != null && !session.IsCompleted) adapter.CancelCast(session);
            session = null;
            selected = null;
            returning = true;
            nextMove = 0;
            ReturnHome();
            return TaskStatus.Running;
        }
        if (target == null)
        {
            target = FindVisibleTarget();
            if (target == null) { Patrol(); return TaskStatus.Running; }
            monster.SetIntegratedTarget(target);
            patrolling = false;
        }
        if (session != null)
        {
            StopMoving();
            if (!session.IsCompleted) { Face(target.transform.position - monster.transform.position); return TaskStatus.Running; }
            if (!session.WasInterrupted) cooldownUntil = Time.time + Mathf.Max(0, commonCooldown);
            session = null;
            selected = null;
        }
        if (caster.IsCasting) { StopMoving(); return TaskStatus.Running; }
        if (Time.time < cooldownUntil) { Retreat(target); return TaskStatus.Running; }
        if (Time.time < nextCastAttempt) { StopMoving(); return TaskStatus.Running; }
        if (selected == null || !CanSelect(selected)) selected = SelectSkill();
        if (selected == null) { Retreat(target); return TaskStatus.Running; }
        float range = Mathf.Max(0.1f, selected.skill.AtkRang);
        Vector3 delta = target.transform.position - monster.transform.position;
        delta.y = 0;
        if (delta.sqrMagnitude > Mathf.Max(0.1f, range - 0.15f) * Mathf.Max(0.1f, range - 0.15f))
        {
            MoveTo(target.transform.position);
            return TaskStatus.Running;
        }
        StopMoving();
        Face(delta);
        if (!adapter.TryCast(selected.skill.Id, target, out session, Owner))
        {
            selected = null;
            nextCastAttempt = Time.time + 1f;
        }
        else if (selected.skill.Id == 1001)
        {
            monster.PlayIntegratedSkillAction(selected.skill.Id);
        }
        return TaskStatus.Running;
    }

    /// <summary>
    /// 节点结束时清理本次移动与施法
    /// </summary>
    public override void OnEnd()
    {
        if (adapter != null && session != null && !session.IsCompleted) adapter.CancelCast(session);
        session = null;
        if (monster != null) monster.SetIntegratedTarget(null);
        if (monster != null) monster.StopIntegratedSkillAction();
        StopMoving();
    }

    /// <summary>
    /// 按距离和存活状态维持已有目标
    /// </summary>
    private bool ValidLockedTarget(GameObject target)
    {
        if (!target || !target.activeInHierarchy) return false;
        RoleBase role = target.GetComponentInParent<RoleBase>();
        if (role == null || !role.IsCanBeHit()) return false;
        Vector3 delta = target.transform.position - monster.transform.position;
        delta.y = 0;
        float range = Mathf.Max(0, monster.GetRoleAttributeValue(RoleAttribute.GuardRang));
        return delta.sqrMagnitude <= range * range;
    }

    /// <summary>
    /// 选择视野内最近且未被遮挡的玩家
    /// </summary>
    private GameObject FindVisibleTarget()
    {
        float range = Mathf.Max(0, monster.GetRoleAttributeValue(RoleAttribute.GuardRang));
        int count = Physics.OverlapSphereNonAlloc(monster.transform.position, range, candidates, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float best = float.PositiveInfinity;
        RoleBase result = null;
        Transform facing = BehaviorSetting.Root(monster) != null ? BehaviorSetting.Root(monster) : monster.transform;
        for (int i = 0; i < count; i++)
        {
            RoleBase role = candidates[i] != null ? candidates[i].GetComponentInParent<RoleBase>() : null;
            if (role == null || role == monster || !monster.canAtkCamp.HasFlag(role.campType) || !role.IsCanBeHit()) continue;
            Vector3 delta = role.transform.position - monster.transform.position;
            delta.y = 0;
            if (delta.sqrMagnitude > range * range || delta.sqrMagnitude >= best || Vector3.Angle(facing.forward, delta) > viewAngle * 0.5f) continue;
            Vector3 origin = monster.transform.position + Vector3.up;
            Vector3 end = role.transform.position + Vector3.up;
            Vector3 ray = end - origin;
            int hitCount = Physics.RaycastNonAlloc(origin, ray.normalized, hits, ray.magnitude, obstacleLayers, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int j = 0; j < hitCount; j++)
            {
                if (hits[j].collider == null || hits[j].collider.transform.IsChildOf(monster.transform) || hits[j].collider.transform.IsChildOf(role.transform)) continue;
                blocked = true;
                break;
            }
            if (blocked) continue;
            best = delta.sqrMagnitude;
            result = role;
        }
        return result != null ? result.gameObject : null;
    }

    /// <summary>
    /// 根据表编号冷却和资源判定技能是否可选
    /// </summary>
    private bool CanSelect(RunTimeSkillData data)
    {
        if (data?.skill == null || data.weight <= 0 || caster.GetCooldownRemaining(data.skill.Id) > 0) return false;
        float cost = data.skill.ResourceCost ?? 0;
        if (cost < 0 || (cost > 0 && (resource == null || !resource.HasEnough(cost)))) return false;
        if (string.IsNullOrWhiteSpace(data.skill.ResName)) return false;
        if (!mappings.TryGetValue(data.skill.Id, out ThroughWorldBattleSkill mapping))
        {
            mapping = Resources.Load<ThroughWorldBattleSkill>(data.skill.ResName);
            mappings[data.skill.Id] = mapping;
        }
        return mapping != null && mapping.skill != null && data.skill.TimelineORbehavior == 0 && mapping.timeline != null;
    }

    /// <summary>
    /// 按配置权重选择可用技能
    /// </summary>
    private RunTimeSkillData SelectSkill()
    {
        available.Clear();
        int total = 0;
        if (monster.SkillsList == null) return null;
        foreach (RunTimeSkillData data in monster.SkillsList)
            if (CanSelect(data)) { available.Add(data); total += data.weight; }
        if (total <= 0) return null;
        int roll = Random.Range(0, total);
        foreach (RunTimeSkillData data in available) { roll -= data.weight; if (roll < 0) return data; }
        return null;
    }

    /// <summary>
    /// 随机巡逻并在到达后等待
    /// </summary>
    private void Patrol()
    {
        if (patrolling)
        {
            if (Time.time < moveDeadline && (path.pathPending || !path.reachedDestination)) { Animate(); return; }
            StopMoving();
            patrolling = false;
            idleUntil = Time.time + Random.Range(Mathf.Max(0, idleMin), Mathf.Max(idleMin, idleMax));
        }
        if (Time.time < idleUntil || patrolRadius <= 0) return;
        Vector2 offset = Random.insideUnitCircle * patrolRadius;
        MoveTo(monster.StartPos + new Vector3(offset.x, 0, offset.y), true);
        moveDeadline = Time.time + 5f;
        patrolling = true;
    }

    /// <summary>
    /// 返回出生点后重新进入巡逻
    /// </summary>
    private void ReturnHome()
    {
        Vector3 delta = monster.StartPos - monster.transform.position;
        delta.y = 0;
        if (delta.sqrMagnitude <= 0.25f)
        {
            StopMoving();
            returning = false;
            patrolling = false;
            idleUntil = Time.time + Mathf.Max(0, idleMin);
            return;
        }
        MoveTo(monster.StartPos);
    }

    /// <summary>
    /// 在安全距离内后撤并持续面向目标
    /// </summary>
    private void Retreat(GameObject target)
    {
        Vector3 away = monster.transform.position - target.transform.position;
        away.y = 0;
        if (away.sqrMagnitude >= safeDistance * safeDistance) { StopMoving(); Face(-away); return; }
        if (away.sqrMagnitude < 0.0001f) away = -monster.transform.forward;
        MoveTo(target.transform.position + away.normalized * safeDistance);
    }

    /// <summary>
    /// 限频提交路径并同步移动朝向
    /// </summary>
    private void MoveTo(Vector3 destination, bool force = false)
    {
        if (force || Time.time >= nextMove)
        {
            path.destination = destination;
            path.isStopped = false;
            path.SearchPath();
            nextMove = Time.time + 0.5f;
        }
        Animate();
    }

    /// <summary>
    /// 更新移动动画及模型朝向
    /// </summary>
    private void Animate()
    {
        if (path == null) return;
        Face(path.velocity);
        if (movementAnimator != null) movementAnimator.SetFloat(SpeedParameter, path.velocity.magnitude);
    }

    /// <summary>
    /// 使模型朝向给定水平向量
    /// </summary>
    private void Face(Vector3 direction)
    {
        BehaviorSetting.Face(BehaviorSetting.Root(monster), direction, 10f);
    }

    /// <summary>
    /// 停止寻路并恢复待机动画
    /// </summary>
    private void StopMoving()
    {
        if (path != null) path.isStopped = true;
        if (movementAnimator != null) movementAnimator.SetFloat(SpeedParameter, 0);
    }
}
