using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using static YangTools.Demos.RiftTrack.OrbitMath;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 保存弹道判定结果和本段已命中的目标
    /// </summary>
    internal sealed class Round
    {
        internal Vector2 Position, Direction; // 位置与单位方向
        internal bool Crossed, Returning; // 首次过环和回程标志
        internal int Id, Rank, Pierce; // 效果等级与剩余穿透数
        internal float Distance, Power, Scale; // 已飞距离和弹丸伤害及增益系数
        internal readonly List<Raider> Hits = new List<Raider>(8); // 防止同一次穿透重复命中
    }

    /// <summary>
    /// 短时冲击波与延迟爆炸数据
    /// </summary>
    internal struct Impact
    {
        internal Vector2 Point; // 中心
        internal Vector2 Origin; // 闪电起点
        internal bool Bolt; // 是否显示弹射连线
        internal int Id; // 效果编号
        internal float Life, Radius, RepeatPower; // 显示时间及连爆伤害
    }

    /// <summary>
    /// 按飞行距离结算命中与穿环顺序
    /// </summary>
    internal sealed partial class OrbitRun
    {
        internal readonly List<Round> Shots = new List<Round>(); // 活跃子弹
        internal readonly List<Impact> Impacts = new List<Impact>(); // 冲击波
        private readonly ObjectPool<Round> ammo = new ObjectPool<Round>(() => new Round()); // 弹丸复用
        private const float BulletSpeed = 785; // 每秒弹速

        /// <summary>
        /// 计算子弹移动速度
        /// </summary>
        internal static float VelocityAt(int rank) => BulletSpeed * (1 + .2f * rank);

        /// <summary>
        /// 清理上一局飞行中和延迟生效的效果
        /// </summary>
        private void ClearShots()
        {
            foreach (var shot in Shots) ammo.Release(shot);
            Shots.Clear();
            Impacts.Clear();
            Fields.Clear();
            chained.Clear();
        }

        /// <summary>
        /// 查找距离最近的存活怪物
        /// </summary>
        private Raider Closest(Vector2 from)
        {
            float best = float.PositiveInfinity;
            Raider result = null;
            foreach (var enemy in Enemies)
            {
                float distance = (enemy.Position - from).sqrMagnitude;
                if (enemy.Hp <= 0 || distance >= best) continue;
                best = distance;
                result = enemy;
            }
            return result;
        }

        /// <summary>
        /// 使用与预瞄线一致的方向发射
        /// </summary>
        private void FireStep(float dt)
        {
            fire -= dt;
            Raider target = Closest(Player);
            if (target == null)
            {
                Aim = -Player.normalized;
                fire = Mathf.Max(0, fire);
                return;
            }
            Vector2 delta = target.Position - Player;
            Aim = delta.sqrMagnitude > .001f ? delta.normalized : -Player.normalized;
            if (fire > 0) return;
            Launch(Player, Aim, ShotDamage);
            if (Roll(.12f * Wheel.Levels[OrbitWheel.DoubleShot]))
                Launch(Player, Aim, ShotDamage);
            fire += ShotInterval;
            Muzzle = .07f;
            Sound?.Invoke(0);
        }

        /// <summary>
        /// 初始化池中弹丸并清除上一次的穿环结果
        /// </summary>
        private Round Launch(Vector2 point, Vector2 direction, float power)
        {
            Round shot = ammo.Get();
            shot.Position = point;
            shot.Direction = direction;
            shot.Power = power;
            shot.Scale = 1;
            shot.Distance = 0;
            shot.Crossed = shot.Returning = false;
            shot.Rank = shot.Pierce = 0;
            shot.Id = -1;
            shot.Hits.Clear();
            Shots.Add(shot);
            return shot;
        }

        /// <summary>
        /// 回旋弹到达射程后重置单程命中列表
        /// </summary>
        private void MoveShots(float dt)
        {
            for (int i = Impacts.Count - 1; i >= 0; i--)
            {
                Impact fx = Impacts[i];
                fx.Life -= dt;
                if (fx.Life > 0) { Impacts[i] = fx; continue; }
                Impacts.RemoveAt(i);
                if (fx.RepeatPower > 0) Explode(fx.Point, fx.Radius, fx.RepeatPower, false);
            }
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                Round shot = Shots[i];
                if (shot.Id == 0 && shot.Rank == 5)
                {
                    var target = Closest(shot.Position);
                    if (target != null)
                        shot.Direction = Vector2.Lerp(shot.Direction, (target.Position - shot.Position).normalized, dt * 11).normalized;
                }
                bool alive = Advance(shot, VelocityAt(Wheel.Levels[OrbitWheel.Velocity]) * dt);
                if (alive && shot.Id == 3 && shot.Rank == 5 && !shot.Returning && shot.Distance >= 550)
                {
                    shot.Returning = true;
                    shot.Hits.Clear();
                    shot.Direction *= -1;
                    shot.Distance = 0;
                    shot.Pierce = 6;
                }
                if (alive && shot.Distance < (shot.Returning ? 550 : 680) && shot.Position.sqrMagnitude < 420 * 420) continue;
                Shots.RemoveAt(i);
                ammo.Release(shot);
            }
        }

        /// <summary>
        /// 逐段消耗位移以处理同一步内的过环与多次穿透
        /// </summary>
        private bool Advance(Round shot, float length)
        {
            while (length > 0)
            {
                float first = shot.Crossed ? float.PositiveInfinity : Entry(shot.Position, shot.Direction, OrbitWheel.Radius);
                bool ring = first <= length;
                first = Mathf.Min(first, length);
                Raider hit = null;
                foreach (Raider enemy in Enemies)
                {
                    if (enemy.Hp <= 0 || shot.Hits.Contains(enemy)) continue;
                    float distance = Entry(shot.Position - enemy.Position, shot.Direction, enemy.Radius + 3);
                    if (distance >= first) continue;
                    first = distance;
                    hit = enemy;
                }
                shot.Position += shot.Direction * first;
                length -= first;
                shot.Distance += first;
                if (hit != null)
                {
                    ApplyHit(shot, hit);
                    if (shot.Pierce-- <= 0) return false;
                    shot.Hits.Add(hit);
                }
                else if (ring) Cross(shot);
                else break;
            }
            return true;
        }

        #region 增益与伤害

        /// <summary>
        /// 只在首次穿环锁定槽位并让子弹继承已判定状态
        /// </summary>
        private void Cross(Round shot)
        {
            shot.Crossed = true;
            int slot = Wheel.Index(shot.Position);
            if (slot < 0) return;
            shot.Id = Wheel.Slots[slot];
            Wheel.Empower(shot, slot);
            Wheel.Flash[slot] = .14f;
            shot.Rank = Wheel.Levels[shot.Id];
            int rank = shot.Rank;
            if (shot.Id == 2) shot.Power *= 1 + (OrbitWheel.HeavyMultiplier(rank) - 1) * shot.Scale;
            if (shot.Id == 3) shot.Pierce = Mathf.RoundToInt(OrbitWheel.PierceCount(rank) * shot.Scale);
            if (shot.Id != 0) return;
            float angle = Mathf.Atan2(shot.Direction.y, shot.Direction.x);
            shot.Power *= .8f;
            int count = Mathf.RoundToInt(OrbitWheel.SplitCount(rank) * shot.Scale); // 强化后的分裂数量
            for (int i = 0; i < count; i++)
            {
                float offset = (1 + i / 2) * (i % 2 == 0 ? 1 : -1) * .14f;
                Round child = Launch(shot.Position, Unit(angle + offset), shot.Power * .76f);
                child.Crossed = true;
                child.Id = 0;
                child.Rank = rank;
            }
        }

        /// <summary>
        /// 计算增伤并分别应用控制和范围效果
        /// </summary>
        private void ApplyHit(Round shot, Raider target)
        {
            int rank = shot.Rank;
            bool evolved = rank == 5;
            if (shot.Id >= OrbitWheel.Chain)
            {
                SpecialHit(shot, target);
                return;
            }
            if (shot.Id == 4)
            {
                Explode(shot.Position, OrbitWheel.BlastRadius(rank) * shot.Scale, shot.Power * 1.3f, evolved);
                return;
            }
            Damage(target, shot.Power);
            if (shot.Id == 2 && evolved) target.Weak = 2.5f;
            if (shot.Id == 1) { target.Slow = 1.6f; target.Chill = Mathf.Min(.95f, OrbitWheel.SlowRatio(rank) * shot.Scale); }
            if (shot.Id == 5 || shot.Id == 1 && evolved)
            {
                foreach (Raider enemy in Enemies)
                {
                    if (enemy != target && (!evolved || (enemy.Position - shot.Position).sqrMagnitude > 80 * 80)) continue;
                    if (shot.Id == 1) enemy.Freeze = enemy.Boss ? .16f : .7f;
                    else enemy.Position += shot.Direction * OrbitWheel.PushDistance(rank) * shot.Scale * (enemy.Boss ? .25f : 1);
                }
            }
            Burst(shot.Position, evolved && (shot.Id == 1 || shot.Id == 5) ? 80 : 14, shot.Id);
        }

        /// <summary>
        /// 对存活敌人造成一次伤害
        /// </summary>
        private float Damage(Raider target, float power, bool flash = true)
        {
            if (target.Hp <= 0) return 0;
            if (target.Boss) power *= 1 + Wheel.Levels[OrbitWheel.Hunter] * .25f;
            if (target.Position.sqrMagnitude > OrbitWheel.Radius * OrbitWheel.Radius)
                power *= 1 + Wheel.Levels[OrbitWheel.CloseCombat] * .2f;
            float actual = Mathf.Min(target.Hp, power * (target.Weak > 0 ? 1.35f : 1)); // 排除溢出伤害
            target.Hp -= actual;
            if (flash) target.Hit = .08f;
            return actual;
        }

        /// <summary>
        /// 在首次爆炸处调度一次额外爆炸
        /// </summary>
        private void Explode(Vector2 center, float radius, float power, bool repeat)
        {
            foreach (Raider e in Enemies)
                if ((e.Position - center).sqrMagnitude <= radius * radius) Damage(e, power);
            Burst(center, radius, 4, repeat ? power * .7f : 0);
        }

        /// <summary>
        /// 记录冲击动画和可选的后续伤害
        /// </summary>
        private void Burst(Vector2 point, float radius, int id, float repeat = 0)
        {
            Impacts.Add(new Impact { Point = point, Radius = radius, Life = .22f, Id = id, RepeatPower = repeat });
        }

        #endregion
    }
}
