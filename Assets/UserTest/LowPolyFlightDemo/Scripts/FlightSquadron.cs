using UnityEngine;
using System.Collections.Generic;
using static YangTools.Demos.FlightSkill;

namespace YangTools.Demos
{
    /// <summary>
    /// 调度来袭预警和导弹池并处理碰撞与碎片特效
    /// </summary>
    public sealed class FlightSquadron : MonoBehaviour
    {
        [SerializeField] private FlightCompanion formation; // 友方编队
        [SerializeField] private FlightCountermeasure defense; // 主动反制
        [SerializeField] private FlightGun gun; // 双翼机枪
        [SerializeField] private FlightMissile missile; // 导弹预制体
        [SerializeField] private Transform burst; // 爆炸预制体
        [SerializeField] private FlightCamera view; // 镜头
        [SerializeField] private RectTransform warning; // 屏幕边缘预警
        [SerializeField, Range(1, 24)] private int capacity = 20; // 预热池上限
        [SerializeField, Min(0)] private float firstLaunch = 3f; // 首发时刻
        [SerializeField, Min(.1f)] private float interval = 4f; // 初期间隔
        [SerializeField, Min(.1f)] private float finalInterval = .5f; // 后期间隔
        [SerializeField, Min(1)] private float rampTime = 300f; // 常规难度提升时长
        [SerializeField, Min(0)] private float notice = 1f; // 提前预警时间

        [SerializeField, Min(.1f)] private float dodgeRange = 4.5f; // 擦身判定距离
        [SerializeField, Min(.01f)] private float separation = .3f; // 离开最近点的确认距离

        internal event System.Action<FlightScoreKind, Vector3, FlightThreat> Scored; // 每次得分的原因与世界位置

        private FlightMissile[] shots; // 导弹池
        private Transform[] effects; // 碎片池
        private FlightWaves waves; // 来袭调度
        private FlightMissileArt art; // 共享弹体模型
        private FlightIndicators indicators; // 耐久与蓄力预告
        private Transform player; // 涡轮尾流原点
        private FlightEquipment equipment; // 当前飞行装备
        private Mesh interceptor; // 母舰攻击机
        private bool[] sparks; // 受击火花标记
        private int level; // 无尽等级
        private int limit; // 当前在场上限
        private int effectIndex; // 下次复用的特效

        internal string Alert => waves.Alert;
        internal FlightBoss Boss { get; private set; }
        internal FlightSupplies Supplies { get; private set; }
        private FlightSortieSettings rules; // 当前战斗设置

        #region 导弹与碰撞

        /// <summary>
        /// 每次起飞时分配独立的首领和道具时间轴
        /// </summary>
        internal void BeginSortie(FlightCatalog data)
        {
            rules = data.Sortie;
            interceptor = data.Drones[0];
            Boss = new FlightBoss(this, rules);
            Supplies = new FlightSupplies(rules);
        }

        /// <summary>
        /// 战舰预警替换普通方向预警
        /// </summary>
        internal void SuppressWarnings() => waves.Clear();

        /// <summary>
        /// 首领退出后清除附属弹并恢复普通调度
        /// </summary>
        internal void ResumeWaves(float time)
        {
            waves.SkipUntil(time);
            foreach (FlightMissile shot in shots)
                shot.gameObject.SetActive(false);
        }

        /// <summary>
        /// 战舰武器从已有敌弹池发射
        /// </summary>
        internal void BossLaunch(Vector3 position, Vector3 aim, FlightThreat type, float spread)
        {
            FlightMissile shot = Available(out _);
            if (shot == null)
                return;
            shot.Launch(position, aim, type, level, spread);
            if (type == FlightThreat.Snake)
                shot.DeployDrone(interceptor);
            shot.Armed = false;
        }

        /// <summary>
        /// 近处有追踪弹时优先自卫
        /// </summary>
        internal bool AimBoss(Vector3 origin, float range) => Boss.Targetable &&
            Vector3.Distance(origin, Boss.Position) <= range && Visible(Boss.Position);

        /// <summary>
        /// 预热对象池
        /// </summary>
        private void Awake()
        {
            waves = new FlightWaves(this, warning, notice, interval, finalInterval);
            art = new FlightMissileArt();
            indicators = new FlightIndicators(defense.EffectPrefab, transform);
            shots = new FlightMissile[capacity];
            effects = new Transform[capacity * 2];
            sparks = new bool[effects.Length];
            for (int i = 0; i < capacity; i++)
            {
                shots[i] = Instantiate(missile, transform);
                shots[i].Prepare(art);
            }
            for (int i = 0; i < effects.Length; i++)
                effects[i] = Instantiate(burst, transform);
        }

        /// <summary>
        /// 清理上局导弹和特效
        /// </summary>
        internal void ResetWave()
        {
            StopWave();
            foreach (Transform effect in effects)
                effect.gameObject.SetActive(false);
            level = 0;
            limit = FlightDifficulty.Limit(0);
            waves.Reset(firstLaunch);
        }

        /// <summary>
        /// 结束飞行时停止预警并回收弹体
        /// </summary>
        internal void StopWave()
        {
            Boss = null;
            player = null;
            equipment = null;
            Supplies = null;
            waves.Clear();
            gun.Clear();
            formation.Clear();
            defense.Clear();
            foreach (FlightMissile shot in shots)
                shot.gameObject.SetActive(false);
        }

        /// <summary>
        /// 复活时直接回收敌弹 不触发击毁计分或重置友方编队
        /// </summary>
        internal void ClearThreats(float safeUntil)
        {
            waves.DelayAfterRevive(safeUntil);
            Boss.Interrupt(safeUntil);
            foreach (FlightMissile shot in shots)
                shot.gameObject.SetActive(false);
        }

        /// <summary>
        /// 先处理子弹拦截与导弹互撞再结算飞机受击
        /// </summary>
        internal bool Tick(FlightPlane plane, float elapsed, float dt, FlightSkillController run)
        {
            player = plane.transform;
            equipment = run.Gear;
            Vector3 target = plane.transform.position;
            float difficulty = elapsed * 300 / rampTime;
            level = FlightDifficulty.Endless(difficulty);
            limit = Boss.Active || Boss.Incoming ? rules.BossMissiles : FlightDifficulty.Limit(difficulty);
            bool hit = Boss.Tick(elapsed, dt, plane.transform, view);
            if (Boss.Resting && elapsed >= Boss.RestUntil)
                waves.Tick(elapsed, difficulty, target, run);
            Supplies.Tick(elapsed, plane.transform, view, run, Boss.Active, dt);
            FlightProgression skills = run.Skills;
            FlightMissile near = Nearest(target);
            if (skills.Evolved(4))
                run.Tactics.Tick(dt, Surrounded(target), Boss);
            run.Advance(dt, near != null && Vector3.Distance(near.transform.position, target) <= 5);
            gun.Fire(plane.transform, run, dt);
            foreach (FlightMissile shot in shots)
            {
                if (!shot.Active)
                    continue;
                shot.Chase(defense.Aim(shot.transform.position, target), dt, 1 - skills[Jam] * .01f, run.EnemySpeed);
                if (shot.Active)
                    gun.Intercept(shot, this, skills[Blast]);
            }
            defense.Step(this, plane.transform, run, dt);
            formation.Step(this, gun, plane.transform, run, dt);

            if (Boss.Targetable)
                gun.AttackBoss(Boss);
            for (int i = 0; i < shots.Length; i++)
            {
                FlightMissile a = shots[i];
                if (!a.Active)
                    continue;

                Vector3 position = a.transform.position;
                if (Boss.Targetable && Boss.Redirect(a))
                {
                    a.gameObject.SetActive(false);
                    Reward(FlightScoreKind.Redirect, position, a.Type);
                    continue;
                }
                for (int j = i + 1; j < shots.Length; j++)
                {
                    FlightMissile b = shots[j];
                    if (!b.Active || Vector3.Distance(position, b.transform.position) > a.Radius + b.Radius)
                        continue;

                    Reward(FlightScoreKind.Collision, (position + b.transform.position) * .5f, a.Type);
                    a.gameObject.SetActive(false);
                    b.gameObject.SetActive(false);
                    break;
                }

                if (a.Active && Vector3.Distance(position, target) <= plane.Radius + a.Radius)
                {
                    a.gameObject.SetActive(false);
                    Explode(position);
                    hit = true;
                }
            }
            // 所有碰撞优先结算 避免已回收的导弹再触发擦身奖励
            foreach (FlightMissile shot in shots)
            {
                if (shot.Active && shot.TryDodge(target, dodgeRange, separation, !run.Protected && !hit, out Vector3 point))
                {
                    Scored?.Invoke(FlightScoreKind.Dodge, point, shot.Type);
                    defense.LeaveDecoy(plane.transform, skills[Decoy]);
                }
            }
            // 碰撞完成后才允许存活的母弹分裂 避免子弹在同一步重复移动
            foreach (FlightMissile shot in shots)
                if (shot.Active && shot.Splitting)
                    SplitCarrier(shot, target);
            if (run.Tactics.Attacking && Boss.Health <= 0)
                run.Tactics.BossDefeated();
            return hit;
        }

        /// <summary>
        /// 同一模拟步内有三枚在场敌弹进入主机十米范围
        /// </summary>
        private bool Surrounded(Vector3 center)
        {
            int nearby = 0;
            foreach (FlightMissile shot in shots)
                if (shot.Active && (shot.transform.position - center).sqrMagnitude <= 100 && ++nearby == 3)
                    return true;
            return false;
        }

        /// <summary>
        /// 电磁僚机只影响范围内的在场敌弹 保留弹体与原有碰撞规则
        /// </summary>
        internal bool DisruptMissiles(Vector3 origin, float radius)
        {
            bool hit = false;
            foreach (FlightMissile shot in shots)
            {
                if (!shot.Active || (shot.transform.position - origin).sqrMagnitude > radius * radius)
                    continue;
                shot.Disrupt();
                hit = true;
            }
            return hit;
        }

        /// <summary>
        /// 电磁补给只移除屏内普通弹
        /// </summary>
        internal void ClearNormal(Vector3 origin)
        {
            defense.Wave(origin, view.HalfSize.magnitude);
            foreach (FlightMissile shot in shots)
                if (shot.Active && shot.Type == FlightThreat.Normal && Visible(shot.transform.position))
                {
                    Explode(shot.transform.position);
                    shot.gameObject.SetActive(false);
                }
        }

        /// <summary>
        /// 在击毁或互撞的位置播放爆炸并发出一次得分通知
        /// </summary>
        private void Reward(FlightScoreKind kind, Vector3 point, FlightThreat type)
        {
            Explode(point);
            Scored?.Invoke(kind, point, type);
        }

        /// <summary>
        /// 判断弹体中心是否进入当前镜头
        /// </summary>
        internal bool Visible(Vector3 point)
        {
            Vector3 delta = point - view.Center;
            Vector2 half = view.HalfSize;
            return Mathf.Abs(delta.x) <= half.x && Mathf.Abs(delta.z) <= half.y;
        }

        /// <summary>
        /// 自动武器可以限制搜索半径并优先选择画面内目标
        /// </summary>
        internal FlightMissile Nearest(Vector3 origin, HashSet<FlightMissile> exclude = null,
            float range = float.PositiveInfinity, bool preferVisible = false, Vector3? priority = null)
        {
            FlightMissile result = null;
            float best = float.PositiveInfinity;
            bool onScreen = false;
            foreach (FlightMissile shot in shots)
            {
                if (!shot.Active || exclude != null && exclude.Contains(shot))
                    continue;
                float distance = (shot.transform.position - origin).sqrMagnitude;
                if (distance > range * range)
                    continue;
                if (priority.HasValue)
                    distance = (shot.transform.position - priority.Value).sqrMagnitude;
                bool visible = preferVisible && Visible(shot.transform.position);
                if (onScreen && !visible || visible == onScreen && distance >= best)
                    continue;
                best = distance;
                result = shot;
                onScreen = visible;
            }
            return result;
        }

        /// <summary>
        /// 仅在耐久归零时结算一次击毁 范围伤害不递归引爆
        /// </summary>
        internal void Strike(FlightMissile enemy, int damage, float radius = 0, bool detonate = false)
        {
            if (!enemy.Active)
                return;
            Vector3 point = enemy.transform.position;
            bool destroyed = enemy.Damage(damage);
            if (destroyed)
            {
                enemy.gameObject.SetActive(false);
                Reward(FlightScoreKind.Intercept, point, enemy.Type);
            }
            else
            {
                Explode(point, true);
            }
            if (radius <= 0 || !destroyed && !detonate)
                return;
            defense.Wave(point, radius);
            foreach (FlightMissile shot in shots)
                if (shot != enemy && shot.Active && (shot.transform.position - point).sqrMagnitude <= radius * radius)
                    Strike(shot, 2);
        }

        /// <summary>
        /// 防御脉冲无视耐久且不结算击毁奖励
        /// </summary>
        internal void PulseAt(Vector3 origin, float radius, bool screen)
        {
            defense.Wave(origin, screen ? view.HalfSize.magnitude : radius);
            foreach (FlightMissile shot in shots)
            {
                if (!shot.Active)
                    continue;
                Vector3 point = shot.transform.position;
                if (screen ? Visible(point) : Vector3.Distance(point, origin) <= radius)
                {
                    Explode(point);
                    shot.gameObject.SetActive(false);
                }
            }
        }

        #endregion

        #region 来袭与分裂

        /// <summary>
        /// 获取空闲弹体并检查当前阶段的总量
        /// </summary>
        private FlightMissile Available(out int elites)
        {
            int active = 0;
            elites = 0;
            FlightMissile free = null;
            foreach (FlightMissile shot in shots)
            {
                if (!shot.Active)
                {
                    free = shot;
                    continue;
                }
                active++;
                if (shot.Type == FlightThreat.Elite)
                    elites++;
            }
            return active < limit ? free : null;
        }

        /// <summary>
        /// 从预警位置发射 精英策反几率减半 第三枚精英降为重装
        /// </summary>
        internal bool TryLaunch(Vector2 edge, FlightThreat type, Vector3 target, FlightSkillController run)
        {
            FlightMissile shot = Available(out int elites);
            if (shot == null)
                return false;
            if (type == FlightThreat.Elite && elites >= 2)
                type = FlightThreat.Heavy;
            Vector2 offset = edge * (view.HalfSize + Vector2.one * 2f);
            Vector3 origin = view.Center + new Vector3(offset.x, 0, offset.y);
            float chance = run.Skills[Convert] * (type == FlightThreat.Elite ? .005f : .01f);
            if (chance > 0 && Random.value < chance)
                defense.Launch(origin, Quaternion.LookRotation(target - origin), Nearest(origin, preferVisible: true));
            else
                shot.Launch(origin, target, type, level);
            return true;
        }

        /// <summary>
        /// 母弹释放槽位后依次生成中间和两侧的小弹 防止出生即互撞
        /// </summary>
        private void SplitCarrier(FlightMissile parent, Vector3 target)
        {
            Vector3 center = parent.transform.position;
            Vector3 forward = parent.transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            parent.gameObject.SetActive(false);
            Explode(center, true);
            for (int i = 0; i < 3; i++)
            {
                FlightMissile child = Available(out _);
                if (child == null)
                    break;
                int side = i == 0 ? 0 : i == 1 ? -1 : 1;
                Vector3 start = center + right * (.9f * side);
                child.Launch(start, target, FlightThreat.Fragment, level, side * 32, forward);
            }
        }

        #endregion

        /// <summary>
        /// 展开一组低多边形爆炸碎片
        /// </summary>
        internal void Explode(Vector3 position, bool spark = false)
        {
            Transform effect = effects[effectIndex];
            sparks[effectIndex] = spark;
            effectIndex = (effectIndex + 1) % effects.Length;
            effect.SetPositionAndRotation(position, Quaternion.Euler(0, Random.Range(0, 360), 0));
            effect.localScale = Vector3.one * .1f;
            effect.gameObject.SetActive(true);
        }

        /// <summary>
        /// 受击火花更短更小 结算时允许最后一次爆炸播完
        /// </summary>
        private void Update()
        {
            for (int i = 0; i < effects.Length; i++)
            {
                Transform effect = effects[i];
                if (!effect.gameObject.activeSelf)
                    continue;
                float durationScale = sparks[i] ? .39f : 1;
                float scale = effect.localScale.x + Time.deltaTime * 2.4f;
                effect.localScale = new Vector3(scale, Mathf.Max(.01f, durationScale - scale), scale);
                if (scale >= durationScale)
                    effect.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 在模拟结束后按当前存活状态合批刷新耐久与冲刺预告
        /// </summary>
        private void LateUpdate()
        {
            indicators?.Draw(shots, Boss, Supplies, player, equipment, formation);
        }

        /// <summary>
        /// 回收共享的运行时网格
        /// </summary>
        private void OnDestroy()
        {
            art?.Release();
            indicators?.Release();
        }
    }
}
