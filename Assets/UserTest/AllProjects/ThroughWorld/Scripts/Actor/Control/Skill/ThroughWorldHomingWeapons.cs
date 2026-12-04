using System.Collections;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;
using YangTools.Demos;

/// <summary>
/// 通过独立施法通道控制追踪弹和持续激光
/// </summary>
public sealed class ThroughWorldHomingWeapons : MonoBehaviour
{
    [SerializeField, LabelText("角色")] private RoleBase role;
    [SerializeField, LabelText("导弹施法适配器")] private ThroughWorldBattleAdapter missileAdapter;
    [SerializeField, LabelText("激光施法适配器")] private ThroughWorldBattleAdapter laserAdapter;
    [SerializeField, LabelText("导弹施法器")] private SkillCaster missileCaster;
    [SerializeField, LabelText("激光施法器")] private SkillCaster laserCaster;
    [SerializeField, LabelText("导弹预制体")] private HomingMissileDemoShot missilePrefab;
    [SerializeField, LabelText("命中特效")] private ParticleSystem arrivalPrefab;
    [SerializeField, LabelText("激光预制体")] private HomingMissileDemoLaser laserPrefab;
    [SerializeField, LabelText("伤害效果")] private DamageSkillEffect damageEffect;
    [SerializeField, LabelText("测试目标")] private GameObject demoTarget;
    [SerializeField, LabelText("测试技能表")] private TextAsset demoTableJson;
    [SerializeField, LabelText("导弹技能表编号")] private int missileSkillId = 1020;
    [SerializeField, LabelText("激光技能表编号")] private int laserSkillId = 1021;
    [SerializeField, LabelText("每轮导弹数"), Min(1)] private int missileCount = 8;
    [SerializeField, LabelText("发射间隔"), Min(0)] private float missileInterval = 0.08f;
    [SerializeField, LabelText("散开宽度"), Min(0)] private float fanWidth = 11f;
    [SerializeField, LabelText("飞行阶段时长")] private Vector3 phaseTimes = new Vector3(0.55f, 1.15f, 0.75f);
    [SerializeField, LabelText("摆动幅度"), Min(0)] private float wanderStrength = 3.2f;
    [SerializeField, LabelText("曲线激光")] private bool curvedLaser = true;
    [SerializeField, LabelText("激光伤害间隔"), Min(0.01f)] private float laserInterval = 0.5f;
    private cfg.skill.TbSkill demoTable; // 独立测试场景技能表
    private LaserExecution activeLaser; // 当前激光执行器

    /// <summary>
    /// 接收技能输入并推进激光
    /// </summary>
    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.digit1Key.wasPressedThisFrame) CastMissiles();
        if (keyboard != null && keyboard.digit2Key.wasPressedThisFrame) BeginLaser();
        if (activeLaser != null)
        {
            if (keyboard == null || !keyboard.digit2Key.isPressed) activeLaser.Release();
            activeLaser.Tick();
        }
    }

    /// <summary>
    /// 获取本次技能的表配置
    /// </summary>
    private cfg.skill.Skill FindSkill(int id)
    {
        if (demoTableJson != null)
        {
            demoTable ??= new cfg.skill.TbSkill(SimpleJSON.JSON.Parse(demoTableJson.text));
            return demoTable.GetOrDefault(id);
        }
        var manager = GameTableManager.Instance;
        return manager != null && manager.Tables != null ? manager.Tables.TbSkill.GetOrDefault(id) : null;
    }

    /// <summary>
    /// 获取角色当前目标或显式指定的演示目标
    /// </summary>
    private GameObject GetTarget()
    {
        GameObject candidate = demoTarget ? demoTarget : role ? role.Target : null;
        if (!candidate || !candidate.activeInHierarchy) return null;
        var damageable = candidate.GetComponentInParent<IDamageable>();
        var targetRole = candidate.GetComponentInParent<RoleBase>();
        return damageable != null && (targetRole == null || targetRole.IsCanBeHit()) ? candidate : null;
    }

    /// <summary>
    /// 申请一轮追踪弹施放
    /// </summary>
    public void CastMissiles()
    {
        var target = GetTarget();
        var table = FindSkill(missileSkillId);
        if (!target || table == null || !missileAdapter || !missileCaster || !missilePrefab || !damageEffect)
        {
            Debug.LogWarning("追踪弹技能缺少有效目标或配置", this);
            return;
        }
        missileAdapter.TryCastWithExecutor(missileSkillId, table, target,
            new MissileExecution(this), out _);
    }

    /// <summary>
    /// 开始持续激光施放
    /// </summary>
    public void BeginLaser()
    {
        if (activeLaser != null) return;
        var target = GetTarget();
        var table = FindSkill(laserSkillId);
        if (!target || table == null || !laserAdapter || !laserCaster || !laserPrefab || !damageEffect)
        {
            Debug.LogWarning("激光技能缺少有效目标或配置", this);
            return;
        }
        var execution = new LaserExecution(this, table.AtkRang);
        if (laserAdapter.TryCastWithExecutor(laserSkillId, table, target, execution, out _) &&
            execution.Status == SkillExecutionStatus.Running) activeLaser = execution;
    }

    /// <summary>
    /// 在对象停用时打断持续施法
    /// </summary>
    private void OnDisable()
    {
        CancelWeapons();
    }

    /// <summary>
    /// 打断尚未完成的施法，已发射的导弹继续飞行
    /// </summary>
    public void CancelWeapons()
    {
        if (missileCaster) missileCaster.CancelCast();
        if (laserCaster) laserCaster.CancelCast();
        activeLaser = null;
    }

    /// <summary>
    /// 重置两个技能通道的冷却
    /// </summary>
    public void ResetCooldowns()
    {
        if (missileCaster) missileCaster.ResetCooldowns();
        if (laserCaster) laserCaster.ResetCooldowns();
    }

    /// <summary>
    /// 判断已经锁定的目标是否仍可受击
    /// </summary>
    private static bool TargetValid(GameObject target)
    {
        if (!target || !target.activeInHierarchy) return false;
        var targetRole = target.GetComponentInParent<RoleBase>();
        return target.GetComponentInParent<IDamageable>() != null && (targetRole == null || targetRole.IsCanBeHit());
    }

    /// <summary>
    /// 逐枚发射并在实际到达目标时结算伤害
    /// </summary>
    private sealed class MissileExecution : ISkillCastExecutor
    {
        private readonly ThroughWorldHomingWeapons owner;
        private Coroutine routine;
        public SkillExecutionStatus Status { get; private set; } = SkillExecutionStatus.Running;
        /// <summary>
        /// 保存导弹发射配置的所有者。
        /// </summary>
        public MissileExecution(ThroughWorldHomingWeapons owner) { this.owner = owner; }
        /// <summary>
        /// 检查导弹资源是否可用。
        /// </summary>
        public bool CanBegin() => owner && owner.missilePrefab && owner.damageEffect;
        /// <summary>
        /// 开始本次导弹施法。
        /// </summary>
        public bool Begin(SkillContext context)
        {
            if (!CanBegin() || !TargetValid(context.Target)) return false;
            routine = owner.StartCoroutine(Launch(context));
            return true;
        }
        /// <summary>
        /// 按间隔发射导弹并在抵达后结算。
        /// </summary>
        private IEnumerator Launch(SkillContext context)
        {
            int count = Mathf.Max(1, owner.missileCount);
            for (int i = 0; i < count; i++)
            {
                if (!TargetValid(context.Target)) { Status = SkillExecutionStatus.Failed; yield break; }
                var origin = context.Caster.GetOriginPosition();
                var direction = context.Target.transform.position - origin;
                var shot = Instantiate(owner.missilePrefab, origin, Quaternion.LookRotation(direction.sqrMagnitude > 0.001f ? direction : owner.transform.forward));
                float fan = count == 1 ? 0 : ((float)i / (count - 1) - 0.5f) * owner.fanWidth;
                Vector3 phases = new Vector3(Mathf.Max(0.05f, owner.phaseTimes.x), Mathf.Max(0.05f, owner.phaseTimes.y), Mathf.Max(0.05f, owner.phaseTimes.z));
                shot.Launch(context.Target.transform, fan, Random.Range(1f, 2000f), phases, owner.wanderStrength,
                    position => { if (!owner || !TargetValid(context.Target)) return; owner.damageEffect.Execute(context); if (owner.arrivalPrefab) { var fx = Instantiate(owner.arrivalPrefab, position, Quaternion.identity); Destroy(fx.gameObject, fx.main.duration + fx.main.startLifetime.constantMax); } },
                    () => TargetValid(context.Target));
                if (i + 1 < count && owner.missileInterval > 0) yield return new WaitForSeconds(owner.missileInterval);
            }
            routine = null;
            Status = SkillExecutionStatus.Succeeded;
        }
        /// <summary>
        /// 停止尚未发射的导弹。
        /// </summary>
        public void Stop() { if (owner && routine != null) owner.StopCoroutine(routine); routine = null; }
    }

    /// <summary>
    /// 管理光束 生命周期和间隔伤害
    /// </summary>
    private sealed class LaserExecution : ISkillCastExecutor
    {
        private readonly ThroughWorldHomingWeapons owner;
        private readonly float range;
        private SkillContext context;
        private HomingMissileDemoLaser beam;
        private float nextDamage;
        public SkillExecutionStatus Status { get; private set; } = SkillExecutionStatus.Running;
        /// <summary>
        /// 保存光束所有者与本次射程。
        /// </summary>
        public LaserExecution(ThroughWorldHomingWeapons owner, float range) { this.owner = owner; this.range = range; }
        /// <summary>
        /// 检查光束资源是否可用。
        /// </summary>
        public bool CanBegin() => owner && owner.laserPrefab && owner.damageEffect;
        /// <summary>
        /// 创建光束并执行首次检测。
        /// </summary>
        public bool Begin(SkillContext value)
        {
            if (!CanBegin() || !TargetValid(value.Target)) return false;
            context = value;
            beam = Instantiate(owner.laserPrefab);
            Tick();
            return true;
        }
        /// <summary>
        /// 更新光束表现并按间隔结算伤害。
        /// </summary>
        public void Tick()
        {
            if (Status != SkillExecutionStatus.Running || context == null) return;
            if (!owner || !context.Caster || !TargetValid(context.Target) ||
                Vector3.Distance(context.Caster.GetOriginPosition(), context.Target.transform.position) > range)
            { Status = SkillExecutionStatus.Failed; return; }
            beam.DrawBeam(context.Caster.GetOriginPosition(), context.Target.transform.position, owner.curvedLaser);
            if (Time.time >= nextDamage)
            {
                owner.damageEffect.Execute(context);
                nextDamage = Time.time + Mathf.Max(0.01f, owner.laserInterval);
            }
        }
        /// <summary>
        /// 结束持续施法并允许记录冷却。
        /// </summary>
        public void Release() { if (Status == SkillExecutionStatus.Running) Status = SkillExecutionStatus.Succeeded; }
        /// <summary>
        /// 清理本次光束及上下文。
        /// </summary>
        public void Stop()
        {
            if (beam) { beam.StopBeam(); Destroy(beam.gameObject, 2f); }
            if (owner && owner.activeLaser == this) owner.activeLaser = null;
            context = null;
        }
    }
}
