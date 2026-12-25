using UnityEngine;
using static YangTools.Demos.FlightThreat;

namespace YangTools.Demos
{
    /// <summary>
    /// 首领作战时间轴与可破坏目标
    /// </summary>
    internal sealed class FlightBoss
    {
        private const float DashSpeed = 34f; // 冲锋速度
        private const float AmbushDuration = 1.8f; // 幽灵战机绕行时间
        internal const float LaserLength = 34f; // 预警与实际扫射共用
        private static readonly float[] Heights = { 0, .02f, -.02f, .02f, -.03f }; // 相对基准站位的屏高差
        private static readonly float[] PatrolRates = { .48f, .85f, .5f, .82f, .38f }; // 各机型横移频率
        private static readonly string[] Names = { "钢铁巨鲸", "赤焰猎鹰", "风暴母舰", "幽灵战机", "天空堡垒" }; // 首领顺序
        private static readonly int[] Life = { 180, 260, 420, 480, 800 }; // 基础耐久
        private static readonly int[] Points = { 3000, 5000, 8000, 10000, 15000 }; // 击毁分
        private static readonly int[] Experience = { 100, 150, 200, 250, 350 }; // 击毁经验
        private static readonly int[] Impact = { 8, 10, 20, 12, 15, 35, 4 }; // 反向撞击伤害
        private static readonly string[] Warnings = { "导弹齐射", "两翼包夹", "区域轰炸", "直线冲锋", "护卫出击", "激光扫射", "隐身突袭" }; // 攻击提示
        private static readonly int[][] Patterns =
        {
            new[] { 0, 1, 2 }, new[] { 3, 0, 3, 1 }, new[] { 4, 0, 2, 1 },
            new[] { 6, 0, 6, 3 }, new[] { 0, 4, 1 }, new[] { 5, 2, 1 }, new[] { 5, 0, 2, 4 }
        }; // 各阶段招式
        private readonly FlightSquadron squad; // 敌弹池
        private readonly FlightSortieSettings rules; // 时间与容量配置
        private int ordinal; // 本局出场序号
        private float due; // 下一次出场
        private float cooldown; // 下次预告
        private int move; // 招式索引
        private int repeats; // 连续冲锋剩余次数
        private float dash; // 冲锋时长
        private Vector3 returnOrigin; // 离开特殊动作时的世界位置
        private float patrolPhase; // 横向巡航相位
        private float recovery; // 回位剩余进度
        private float safeUntil; // 复活保护结束时刻
        private float exposed; // 护卫失守易伤时间
        private float contact; // 接触间隔
        private bool insideHazard; // 同一次穿越只消耗一层护盾
        private int assaultQuarters; // 强袭每四点基础伤害额外结算一点
        private float remainder; // 护卫减伤保留小数伤害
        private int volleys; // 旋转弹幕剩余轮数
        private float volleyTime; // 下一轮间隔
        internal readonly int[] Parts = new int[6]; // 两舱 两炮 双引擎
        internal readonly Vector3[] Bombs = new Vector3[3]; // 轰炸点
        internal Vector3 Position { get; private set; }
        internal Vector3 Direction { get; private set; }
        internal Vector3 DecoyAxis => Vector3.Cross(Vector3.up, Direction);
        internal Vector3 FireStart { get; private set; }
        internal Vector3 FireEnd { get; private set; }
        internal float FireLife { get; private set; }
        internal float Laser { get; private set; }
        internal float Blast { get; private set; }
        internal float Flash { get; private set; }
        internal float Age { get; private set; }
        internal float RestUntil { get; private set; }
        internal float Windup { get; private set; }
        internal int Action { get; private set; }
        internal int Type { get; private set; }
        internal int Tier { get; private set; }
        internal int Health { get; private set; }
        internal int MaxHealth { get; private set; }
        internal int Award { get; set; }
        internal bool Active { get; private set; }
        internal bool Incoming { get; private set; }
        internal bool Retreating { get; private set; }
        internal bool Hidden => Windup > 0 && Action == 6;
        internal bool Targetable => Active && !Hidden && Health > 0;
        internal bool Charging => dash > 0;
        internal float ChargeLength { get; private set; }
        internal float Arrival => Mathf.Max(due, safeUntil);
        internal bool Resting => !Active && !Incoming;
        internal bool Rage => Active && Health <= MaxHealth * .3f;
        internal int Xp => Experience[Type];
        internal string Title => Names[Type];
        internal int SecondsLeft => Mathf.CeilToInt(rules.BossDuration - Age);
        internal string Alert => Incoming ? "首领来袭" : Windup > 0 ? Warnings[Action] :
            exposed > 0 ? "核心易伤" : Rage ? "狂暴" : "";
        internal float Size => Type == 1 || Type == 3 ? .76f : Type == 4 ? 1.12f : 1;

        /// <summary>
        /// 与原有导弹调度共享对象池
        /// </summary>
        internal FlightBoss(FlightSquadron owner, FlightSortieSettings settings)
        {
            squad = owner;
            rules = settings;
            due = rules.BossInterval;
        }

        #region 时间轴

        /// <summary>
        /// 首领预告与战斗独占来袭时间段
        /// </summary>
        internal bool Tick(float time, float dt, Transform plane, FlightCamera view)
        {
            Retreating = !Active && Health > 0 && time < RestUntil - 2;
            if (!Active && !Incoming && time >= due - 5)
            {
                Incoming = true;
                Type = ordinal < Names.Length ? ordinal : Random.Range(0, Names.Length);
                Tier = Mathf.Max(0, ordinal - 4);
                squad.SuppressWarnings();
            }
            if (Incoming && time >= due && time >= safeUntil)
            {
                ordinal++;
                due = time + rules.BossInterval;
                Enter(view, time);
            }
            if (!Active)
                return false;
            Age += dt;
            Flash -= dt;
            exposed -= dt;
            contact -= dt;
            if (Age >= rules.BossDuration)
            {
                Leave(time);
                return false;
            }
            bool maneuver = Charging || Hidden || Laser > 0;
            Move(plane.position, view, dt);
            if (maneuver)
            {
                returnOrigin = Position;
                recovery = 1;
            }
            if (time < safeUntil)
                return false;
            bool inside = Hazards(plane.position, dt);
            bool hit = inside && !insideHazard;
            insideHazard = inside;
            if (volleys > 0 && (volleyTime -= dt) <= 0)
            {
                volleys--;
                volleyTime = .45f;
                for (int i = 0; i < 3; i++)
                    Launch(plane.position, i * 120 + 24 * (2 - volleys), Normal);
            }
            if (Windup > 0)
            {
                Windup = Mathf.Max(0, Windup - dt);
                if (Windup == 0)
                    Attack(plane.position);
            }
            else if (!Charging && Laser <= 0 && (cooldown -= dt) <= 0)
                Warn(plane);
            if (Targetable && contact <= 0 && PartAt(plane.position, .7f) >= -1)
            {
                hit = true;
                contact = 1;
            }
            return hit;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 直接替换当前首领 不推进正常出场序号或发放被替换首领的奖励
        /// </summary>
        internal bool Summon(int type, FlightCamera view, float time)
        {
            if ((uint)type >= Names.Length || Award > 0)
                return false;
            squad.ResumeWaves(time);
            Type = type;
            Tier = 0;
            Retreating = false;
            RestUntil = 0;
            Enter(view, time);
            return true;
        }
#endif

        /// <summary>
        /// 初始化当前机型与独立部件
        /// </summary>
        private void Enter(FlightCamera view, float time)
        {
            Incoming = false;
            Active = true;
            Age = exposed = Flash = remainder = 0;
            assaultQuarters = move = repeats = 0;
            Health = MaxHealth = Mathf.RoundToInt(Life[Type] * (1 + Tier * .22f));
            for (int i = 0; i < Parts.Length; i++)
                Parts[i] = Type == 4 ? 45 : i < 2 && Type == 0 ? 24 : i < 2 && Type == 2 ? 32 : 0;
            Position = view.Center + Vector3.forward * (view.HalfSize.y * .58f);
            Interrupt(Mathf.Max(time, safeUntil));
            recovery = patrolPhase = 0;
            cooldown = 1.2f;
        }

        /// <summary>
        /// 复活时取消危险区域 保留阶段与耐久
        /// </summary>
        internal void Interrupt(float until)
        {
            safeUntil = until;
            volleys = 0;
            insideHazard = false;
            Windup = dash = Laser = Blast = FireLife = 0;
            returnOrigin = Position;
            recovery = 1;
            cooldown = .7f;
            contact = .8f;
        }

        /// <summary>
        /// 结束后跳过被覆盖的普通事件
        /// </summary>
        private void Leave(float time)
        {
            Active = false;
            RestUntil = time + 5;
            due = Mathf.Max(due, RestUntil + 5);
            squad.ResumeWaves(RestUntil);
        }

        /// <summary>
        /// 同一步内多种攻击只结算一次击毁
        /// </summary>
        internal bool Resolve(float time)
        {
            if (!Active || Health > 0)
                return false;
            squad.Explode(Position);
            for (int i = 0; i < 6; i++)
                squad.Explode(Part(i));
            Award = Points[Type];
            Leave(time);
            return true;
        }

        #endregion

        #region 机动与攻击

        /// <summary>
        /// 冲锋和扫射保持预告时锁定的世界坐标 隐身突袭期间才绕至侧后方
        /// </summary>
        private void Move(Vector3 target, FlightCamera view, float dt)
        {
            if (Charging)
            {
                Position += Direction * (DashSpeed * Mathf.Min(dt, dash));
                dash = Mathf.Max(0, dash - dt);
                FireEnd = Position;
                if (!Charging)
                    FireLife = 2;
                return;
            }
            if (Laser > 0 || Windup > 0 && (Action == 3 || Action == 5))
                return;
            if (Hidden)
            {
                float arc = Mathf.SmoothStep(-110, 0, 1 - Windup / AmbushDuration);
                Position = target - Quaternion.Euler(0, arc, 0) * Direction * 10;
                return;
            }

            float rate = Type == 4 && Parts[4] + Parts[5] == 0 ? 12f / 21 : 1;
            patrolPhase += dt * PatrolRates[Type] * rate;
            Vector3 goal = Patrol(view);
            if (recovery > 0)
            {
                recovery = Mathf.Max(0, recovery - dt / view.ReturnTime);
                Position = Vector3.Lerp(goal, returnOrigin, Mathf.SmoothStep(0, 1, recovery));
                return;
            }
            Vector3 entry = view.Center + Vector3.forward * (view.HalfSize.y * .58f);
            Position = Vector3.Lerp(entry, goal, Mathf.SmoothStep(0, 1, Age / .8f));
        }

        /// <summary>
        /// 五种首领围绕镜头中上方巡航 母舰预留护卫轨道 堡垒失去双引擎后减慢横移
        /// </summary>
        private Vector3 Patrol(FlightCamera view)
        {
            float travel = Type == 2 ? .48f : Type == 4 ? .7f : 1;
            float width = Type == 2 ? 6.3f : (Type == 1 ? 6.8f : 6) * Size;
            float top = Type == 2 ? 7.2f : 5.2f * Size;
            float x = Mathf.Sin(patrolPhase) * travel;
            return view.PatrolPoint(x, Mathf.Sin(Age), Heights[Type], width, top);
        }

        /// <summary>
        /// 按阶段锁定预警位置与冲锋路线
        /// </summary>
        private void Warn(Transform plane)
        {
            int phase = Type == 4 ? (Rage ? 6 : Health <= MaxHealth * .7f ? 5 : 4) : Type;
            int[] pattern = Patterns[phase];
            if (repeats > 0)
            {
                repeats--;
                Action = 3;
            }
            else
            {
                Action = pattern[move++ % pattern.Length];
                if (Action == 3 && Type == 1 && Health <= MaxHealth / 2)
                    repeats = 1;
            }
            if (Action == 5 && Parts[2] + Parts[3] == 0)
                Action = 2;
            if (Action == 1 && Parts[0] + Parts[1] == 0)
                Action = 0;
            Direction = (plane.position - Position).normalized;
            if (Action == 6)
                Direction = (plane.forward - plane.right * .65f).normalized;
            if (Direction.sqrMagnitude < .01f)
                Direction = Vector3.back;
            if (Action == 3)
                ChargeLength = Mathf.Max(DashSpeed * .78f, Vector3.Distance(Position, plane.position) + 6);
            Windup = Action == 3 ? 1.2f : Action == 2 ? 1.5f : Action == 6 ? AmbushDuration : .85f;
            for (int i = 0; i < Bombs.Length; i++)
                Bombs[i] = plane.position + plane.forward * (8 + i * 4);
        }

        /// <summary>
        /// 发射扇形弹或启动已预告的区域攻击
        /// </summary>
        private void Attack(Vector3 target)
        {
            cooldown = (Rage ? 1.65f : 2.2f) / Mathf.Min(2.2f, 1 + Tier * .1f);
            switch (Action)
            {
                case 0:
                    for (int i = -2; i <= 2; i++)
                    {
                        if ((Type == 0 || Type == 4) && Mathf.Abs(i) == 2 && Parts[i < 0 ? 0 : 1] == 0)
                            continue;
                        Launch(target, i * 18, Normal);
                    }
                    break;
                case 1:
                    for (int i = 0; i < 2; i++)
                        if (Parts[i] > 0 || Type == 1)
                            squad.BossLaunch(Part(i), target, Heavy, i == 0 ? -48 : 48);
                    break;
                case 2:
                    Blast = .32f;
                    foreach (Vector3 point in Bombs)
                        squad.Explode(point);
                    break;
                case 3:
                    dash = ChargeLength / DashSpeed;
                    FireStart = FireEnd = Position;
                    cooldown = repeats > 0 ? .4f : 1.6f;
                    break;
                case 4:
                    volleys = 2;
                    volleyTime = .35f;
                    Launch(target, -55, Snake);
                    Launch(target, 55, Snake);
                    break;
                case 5:
                    Laser = 1.6f;
                    break;
                case 6:
                    Launch(target, 0, Fast);
                    Launch(target, 28, Fast);
                    break;
            }
        }

        /// <summary>
        /// 出膛时分开弹道 避免友弹立即互撞
        /// </summary>
        private void Launch(Vector3 target, float angle, FlightThreat type)
        {
            Vector3 aim = (target - Position).normalized;
            if (aim.sqrMagnitude < .1f)
                aim = Direction;
            Vector3 ray = Quaternion.Euler(0, angle, 0) * aim;
            Vector3 start = Position + ray * 4.7f;
            squad.BossLaunch(start, start + ray * 10, type, 0);
        }

        /// <summary>
        /// 计算扫射与火焰路径碰撞
        /// </summary>
        private static bool OnLine(Vector3 point, Vector3 a, Vector3 b, float width)
        {
            Vector3 line = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(point - a, line) / Mathf.Max(.001f, line.sqrMagnitude));
            return (point - a - line * t).sqrMagnitude <= width * width;
        }

        internal Vector3 Sweep => Quaternion.Euler(0, Laser > 0 ? 40 - Laser * 50 : -40, 0) * Direction;

        /// <summary>
        /// 每个模拟步最多提交一次危险命中
        /// </summary>
        private bool Hazards(Vector3 target, float dt)
        {
            Blast = Mathf.Max(0, Blast - dt);
            FireLife = Mathf.Max(0, FireLife - dt);
            Laser = Mathf.Max(0, Laser - dt);
            if (Blast > 0)
                foreach (Vector3 p in Bombs)
                    if (Vector3.Distance(target, p) <= 3)
                        return true;
            if (Laser > 0)
                for (int i = 2; i < 4; i++)
                    if (Parts[i] > 0 && OnLine(target, Part(i), Part(i) + Sweep * LaserLength, 1))
                        return true;
            return (Charging || FireLife > 0) && OnLine(target, FireStart, FireEnd, 1.12f);
        }

        #endregion

        #region 命中与反伤

        /// <summary>
        /// 左右发射舱 护卫 激光炮与引擎中心
        /// </summary>
        internal Vector3 Part(int index)
        {
            float sign = index % 2 == 0 ? -1 : 1;
            float x = index < 2 ? 4 : index < 4 ? 2.25f : 1.8f;
            float z = index < 2 ? -.3f : index < 4 ? -2.6f : 2.8f;
            if (Type == 2 && index < 2)
                return Position + Quaternion.Euler(0, Age * 60, 0) * Vector3.right * (sign * 5);
            return Position + new Vector3(sign * x, 0, z) * Size;
        }

        /// <summary>
        /// 优先判定可破坏部件 其次为核心 负二表示未命中
        /// </summary>
        private int PartAt(Vector3 point, float radius)
        {
            for (int i = 0; i < Parts.Length; i++)
                if (Parts[i] > 0 && Vector3.Distance(Part(i), point) <= 1.2f * Size + radius)
                    return i;
            Vector3 delta = point - Position;
            float x = delta.x / (2.7f * Size + radius);
            float z = delta.z / (3.3f * Size + radius);
            return x * x + z * z <= 1 ? -1 : -2;
        }

        /// <summary>
        /// 母舰护卫提供减伤 堡垒末阶段核心暴露
        /// </summary>
        internal bool Hit(Vector3 point, float radius, int damage, bool assault = false)
        {
            if (!Targetable)
                return false;
            int part = PartAt(point, radius);
            if (part == -2)
                return false;
            if (assault)
            {
                // 跨命中累积小数 避免单发机枪的百分比加成被取整丢弃
                assaultQuarters += damage;
                damage += assaultQuarters / 4;
                assaultQuarters %= 4;
            }
            if (part >= 0)
            {
                Parts[part] = Mathf.Max(0, Parts[part] - damage);
                if (Parts[part] == 0)
                {
                    squad.Explode(Part(part));
                    if (Type == 2 && Parts[0] + Parts[1] == 0)
                        exposed = 6;
                }
            }
            else
            {
                float scale = Type == 2 && Parts[0] + Parts[1] > 0 ? .55f :
                    exposed > 0 || Type == 4 && Rage ? 1.5f : 1;
                remainder += damage * scale;
                damage = Mathf.FloorToInt(remainder);
                remainder -= damage;
            }
            Health = Mathf.Max(0, Health - damage);
            Flash = .07f;
            squad.Explode(point, true);
            return true;
        }

        /// <summary>
        /// 首领弹完全脱离机翼后才能反向撞击
        /// </summary>
        internal bool Redirect(FlightMissile shot)
        {
            Vector3 point = shot.transform.position;
            if (!shot.Armed)
            {
                shot.Armed = (point - Position).sqrMagnitude > 49;
                return false;
            }
            return Hit(point, shot.Radius, Impact[(int)shot.Type]);
        }

        #endregion
    }
}
