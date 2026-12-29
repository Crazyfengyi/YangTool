using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using static YangTools.Demos.RiftTrack.OrbitMath;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 记录单个追击目标的本局状态
    /// </summary>
    internal sealed class Raider
    {
        internal Vector2 Position, Velocity; // 平面运动
        internal float Hp, MaxHp, Radius, Speed; // 基础属性
        internal float Hit, Cooldown, Slow, Chill, Freeze, Weak; // 受击和效果计时
        internal int Kind; // 普通 快速 重甲 首领
        internal float BurnTime, BurnPower, PoisonTime, PoisonRate; // 持续伤害
        internal int Marks; // 爆破标记计数
        internal bool Spread, Fog, Outside; // 死亡传染与上次所在区域
        internal bool Boss => Kind == 3;
    }

    /// <summary>
    /// 管理战斗时钟与四种模式的开始升级和结束
    /// </summary>
    internal sealed partial class OrbitRun
    {
        internal readonly OrbitWheel Wheel = new OrbitWheel(); // 本局轮盘
        internal readonly List<Raider> Enemies = new List<Raider>(); // 存活敌人
        internal readonly OrbitRules Rules; // 初始参数
        internal Phase State { get; private set; }
        internal OrbitMode Mode { get; private set; }
        internal Vector2 Player, Aim; // 小车与炮口方向
        internal float Angle, Time, Health, MaxHealth, Shield, MaxShield, Hurt, Muzzle; // 显示状态
        internal int Kills, Level, Experience, Wave; // 局内进度
        internal int Needed => Rules.firstLevelKills + (Level - 1) / 2;
        internal float ExperienceProgress => (Experience + xpRemainder * .01f) / Needed;
        internal bool Won { get; private set; }
        internal Raider Boss { get; private set; }
        internal System.Action<int> Sound; // 音效通知
        private readonly ObjectPool<Raider> enemies = new ObjectPool<Raider>(() => new Raider()); // 敌人对象池
        private readonly System.Random random = new System.Random(); // 候选与出怪随机源
        private int remaining, spawned; // 本波待生成数和累计生成数
        private int xpRemainder; // 百分之一点经验的余数
        private float fire, spawn, lastDamage; // 战斗冷却与受伤时间
        internal float ShotDamage => DamageAt(Wheel.Levels[OrbitWheel.Damage]);
        internal float MoveSpeed => SpeedAt(Wheel.Levels[OrbitWheel.Speed]);
        internal float ShotInterval => IntervalAt(Wheel.Levels[OrbitWheel.FireRate]);
        private bool bossSpawned; // 防止重复生成

        /// <summary>
        /// 按火力等级计算基础弹伤害
        /// </summary>
        internal float DamageAt(int rank) => (Rules.damage + 2 * rank) * (1 + Wheel.MasteryBonus);

        /// <summary>
        /// 按移速等级计算每秒绕行角度
        /// </summary>
        internal float SpeedAt(int rank) => Rules.degreesPerSecond * (1 + rank * OrbitWheel.SpeedPercent * .01f);

        /// <summary>
        /// 按射速等级计算两次射击之间的秒数
        /// </summary>
        internal float IntervalAt(int rank) => Rules.fireInterval / (1 + rank * OrbitWheel.FireRatePercent * .01f);

        /// <summary>
        /// 初始化大厅预览所需的空状态
        /// </summary>
        internal OrbitRun(OrbitRules rules)
        {
            Rules = rules;
            Wheel.Reset();
        }

        /// <summary>
        /// 重置所有运行中数据后进入指定模式
        /// </summary>
        internal void Start(OrbitMode mode)
        {
            foreach (var enemy in Enemies) enemies.Release(enemy);
            Enemies.Clear();
            ClearShots();
            Wheel.Reset();
            Mode = mode;
            State = Phase.Battle;
            Won = bossSpawned = false;
            Boss = null;
            Time = fire = spawn = Hurt = Muzzle = 0;
            lastDamage = -100;
            Kills = Experience = Wave = spawned = remaining = 0;
            xpRemainder = 0;
            Level = 1;
            Health = MaxHealth = Rules.health;
            Shield = MaxShield = Rules.shield;
            Angle = Mathf.PI / 2;
            Player = Unit(Angle) * Track;
            Aim = Vector2.down;
            if (mode == OrbitMode.Waves) NextWave();
        }

        /// <summary>
        /// 返回模式选择
        /// </summary>
        internal void Home() => State = Phase.Lobby;

        /// <summary>
        /// 在战斗和手动暂停之间切换
        /// </summary>
        internal void Pause()
        {
            if (State == Phase.Battle) State = Phase.Pause;
            else if (State == Phase.Pause) State = Phase.Battle;
        }

        /// <summary>
        /// 结算同一时刻的伤害后优先判定阵亡和胜负
        /// </summary>
        internal void Tick(float dt)
        {
            if (State != Phase.Battle) return;
            Time += dt;
            Hurt = Mathf.Max(0, Hurt - dt);
            Muzzle = Mathf.Max(0, Muzzle - dt);
            for (int i = 0; i < Wheel.SectorCount; i++)
                Wheel.Flash[i] = Mathf.Max(0, Wheel.Flash[i] - dt);
            Angle = Mathf.Repeat(Angle - dt * MoveSpeed * Mathf.Deg2Rad, 2 * Mathf.PI);
            Player = Unit(Angle) * Track;
            if (Time - lastDamage >= DelayAt(Wheel.Levels[OrbitWheel.Recharge]))
                Shield = Mathf.Min(MaxShield, Shield + dt * RegenAt(Wheel.Levels[OrbitWheel.Regen]));

            SpawnStep(dt);
            TickFields(dt);
            MoveEnemies(dt);
            FireStep(dt);
            MoveShots(dt);
            RemoveDead();
            bool victory = Mode == OrbitMode.Survival && Time >= Rules.duration
                || Mode == OrbitMode.Hunt && bossSpawned && Boss == null;
            if (Mode == OrbitMode.Waves && remaining == 0 && Enemies.Count == 0)
            {
                if (Wave == Rules.waveCount) victory = true;
                else NextWave();
            }
            if (Health <= 0 || victory)
            {
                Won = Health > 0;
                State = Phase.Result;
                Sound?.Invoke(Won ? 3 : 4);
            }
            else CheckLevel();
        }

        /// <summary>
        /// 保留溢出经验并逐次选卡
        /// </summary>
        private void CheckLevel()
        {
            if (Experience < Needed) return;
            Experience -= Needed;
            Level++;
            Wheel.Deal(random);
            State = Phase.Choice;
            Sound?.Invoke(2);
        }

        /// <summary>
        /// 结算本局强化并检查是否有下一次升级
        /// </summary>
        internal void Choose(int index)
        {
            if (State != Phase.Choice || index < 0 || index > 2) return;
            int id = Wheel.Cards[index]; // 所选增益
            float distance = Entry(Player, Aim, OrbitWheel.Radius); // 当前弹道到轮盘的距离
            float interval = ShotInterval; // 保持射击冷却的剩余比例
            Wheel.Install(id, float.IsInfinity(distance) ? Player : Player + Aim * distance);
            if (id == OrbitWheel.Health) { MaxHealth += OrbitWheel.HealthGain; Health += OrbitWheel.HealthGain; }
            else if (id == OrbitWheel.Shield) { MaxShield += OrbitWheel.ShieldGain; Shield += OrbitWheel.ShieldGain; }
            else if (id == OrbitWheel.FireRate) fire *= ShotInterval / interval;
            Sound?.Invoke(id < OrbitWheel.EffectCount && Wheel.Levels[id] == OrbitWheel.MaxRank ? 3 : 1);
            State = Phase.Battle;
            CheckLevel();
        }

        #region 出怪与追击

        /// <summary>
        /// 按波次增加敌人数量
        /// </summary>
        private void NextWave()
        {
            Wave++;
            remaining = 4 + 2 * Wave;
            spawn = Wave == 1 ? 0 : 1.5f;
        }

        /// <summary>
        /// 控制连续刷怪和首领出现时机
        /// </summary>
        private void SpawnStep(float dt)
        {
            if (Mode == OrbitMode.Hunt && Time >= Rules.duration)
            {
                if (!bossSpawned) Spawn(3, 1);
                return;
            }
            bool waves = Mode == OrbitMode.Waves;
            if (waves && remaining == 0 || Enemies.Count >= 120) return;
            spawn -= dt;
            if (spawn > 0) return;
            float difficulty = waves ? (Wave - 1f) / Mathf.Max(1, Rules.waveCount - 1) : Time / Rules.duration;
            spawn = Mathf.Max(.18f, Rules.spawnInterval / (1 + difficulty * 2.7f));
            if (spawned > 0 && spawned % 8 < 3) spawn *= .33f;
            else if (spawned % 8 == 3) spawn *= 2.2f;
            int kind = spawned > 6 && spawned % 7 == 0 ? 2 : spawned > 3 && spawned % 4 == 0 ? 1 : 0;
            if (waves && Wave == Rules.waveCount && remaining == 1 && !bossSpawned) kind = 3;
            if (waves) remaining--;
            Spawn(kind, difficulty);
        }

        /// <summary>
        /// 在黑洞边缘分散生成追兵并重置复用对象
        /// </summary>
        private void Spawn(int kind, float difficulty)
        {
            Raider e = enemies.Get();
            e.Kind = kind;
            e.Radius = e.Boss ? 30 : kind == 2 ? 16 : kind == 1 ? 10 : 12;
            e.Hp = e.MaxHp = e.Boss ? Rules.bossHealth * (Mode == OrbitMode.Hunt ? 1.7f : 1) :
                Rules.enemyHealth * (1 + difficulty * 1.2f + difficulty * difficulty * .95f) * (kind == 2 ? 1.75f : kind == 1 ? .65f : 1);
            e.Speed = (e.Boss ? 49 : kind == 1 ? 122 : kind == 2 ? 68 : 83) + Mathf.Min(60, difficulty * 18);
            e.Position = Unit((float)random.NextDouble() * 6.283185f) * 32;
            e.Velocity = Vector2.zero;
            e.Hit = e.Cooldown = e.Slow = e.Chill = e.Freeze = e.Weak = 0;
            e.Marks = 0;
            e.BurnTime = e.BurnPower = e.PoisonTime = e.PoisonRate = 0;
            e.Spread = e.Fog = e.Outside = false;
            Enemies.Add(e);
            spawned++;
            if (e.Boss) { bossSpawned = true; Boss = e; }
        }

        /// <summary>
        /// 追兵靠近外轨时加速追赶并按各自间隔攻击
        /// </summary>
        private void MoveEnemies(float dt)
        {
            foreach (Raider e in Enemies)
            {
                e.Hit -= dt;
                e.Slow -= dt;
                e.Freeze -= dt;
                e.Weak -= dt;
                e.Cooldown -= dt;
                TickDamage(e, dt);
                if (e.Hp <= 0) continue;
                Vector2 delta = Player - e.Position;
                float distance = delta.magnitude;
                float speed = e.Speed + Mathf.SmoothStep(0, 96, (e.Position.magnitude - 80) / 142);
                if (e.Slow > 0) speed *= 1 - e.Chill;
                if (e.Freeze > 0) speed = 0;
                e.Velocity = delta.normalized * speed;
                if (distance > e.Radius + 9) e.Position += e.Velocity * dt;
                if (CheckGuard(e)) continue;
                if (distance > e.Radius + 17 || e.Cooldown > 0 || e.Freeze > 0) continue;
                float amount = e.Boss ? 22 : e.Kind == 2 ? 16 : 10;
                amount *= 1 - .06f * Wheel.Levels[OrbitWheel.Armor];
                e.Cooldown = e.Boss ? 1.3f : 1.05f;
                Health = Mathf.Max(0, Health - Mathf.Max(0, amount - Shield));
                Shield = Mathf.Max(0, Shield - amount);
                lastDamage = Time;
                Hurt = .26f;
                Sound?.Invoke(4);
            }
        }

        /// <summary>
        /// 在全部弹道处理完毕后统一回收并奖励击杀
        /// </summary>
        private void RemoveDead()
        {
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                Raider e = Enemies[i];
                if (e.Hp > 0) continue;
                if (Boss == e) Boss = null;
                DeathEffects(e);
                Burst(e.Position, e.Boss ? 75 : 26, 4);
                Enemies.RemoveAt(i);
                foreach (var shot in Shots) shot.Hits.Remove(e);
                enemies.Release(e);
                Kills++;
                xpRemainder += 100 + 15 * Wheel.Levels[OrbitWheel.Learning];
                Experience += xpRemainder / 100;
                xpRemainder %= 100;
            }
        }

        #endregion
    }
}
