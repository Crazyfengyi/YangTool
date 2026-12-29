using System.Collections.Generic;
using UnityEngine;
using W = YangTools.Demos.RiftTrack.OrbitWheel;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 保存毒雾和引力场的范围及持续时间
    /// </summary>
    internal struct OrbitField
    {
        internal Vector2 Center; // 作用位置
        internal float Life, Radius, Poison; // 剩余秒数与效果参数
    }

    /// <summary>
    /// 结算新增的轮盘命中效果和区域效果
    /// </summary>
    internal sealed partial class OrbitRun
    {
        internal readonly List<OrbitField> Fields = new List<OrbitField>(); // 当前持续区域
        private readonly List<Raider> chained = new List<Raider>(); // 本次连锁已选目标

        /// <summary>
        /// 卡片和战斗共用的轮盘基础数值
        /// </summary>
        internal static float EffectAt(int id, int rank)
        {
            if (rank == 0) return 0;
            switch (id)
            {
                case W.Chain: return rank + 1;
                case W.Burn: return 20 + 10 * rank;
                case W.Poison: return .5f + .5f * rank;
                case W.Gravity: return 45 + 15 * rank;
                case W.Execute: return 5 + 5 * rank;
                case W.Drain: return 1.5f + 1.5f * rank;
                case W.Critical: return 15 + 10 * rank;
                case W.Mark: return 100 + 50 * rank;
                default: return 0;
            }
        }

        /// <summary>
        /// 计算护盾每秒恢复量
        /// </summary>
        internal float RegenAt(int rank) => Rules.recoveryRate + 3 * rank;

        /// <summary>
        /// 护盾充能等待时间不低于零
        /// </summary>
        internal float DelayAt(int rank) => Mathf.Max(0, Rules.recoveryDelay - .4f * rank);

        /// <summary>
        /// 未解锁时不消耗随机序列
        /// </summary>
        private bool Roll(float chance) => chance > 0 && random.NextDouble() < chance;

        /// <summary>
        /// 先结算弹丸直击再派发对应的唯一增益
        /// </summary>
        private void SpecialHit(Round shot, Raider target)
        {
            bool evolved = shot.Rank == W.MaxRank; // 是否已进化
            float value = EffectAt(shot.Id, shot.Rank) * shot.Scale; // 本次过环锁定的效果
            bool critical = shot.Id == W.Critical && Roll(value * .01f); // 暴击只判定一次
            float dealt = Damage(target, shot.Power * (critical ? evolved ? 3 : 2 : 1)); // 实际扣血
            Burst(target.Position, critical ? 38 : 15, shot.Id);
            switch (shot.Id)
            {
                case W.Chain:
                    Lightning(target, Mathf.RoundToInt(value), shot.Power, evolved);
                    break;
                case W.Burn:
                    Ignite(target, shot.Power * value * .01f, evolved);
                    break;
                case W.Poison:
                    target.PoisonRate = Mathf.Max(target.PoisonRate, value * .01f);
                    target.PoisonTime = 3;
                    target.Fog = evolved;
                    break;
                case W.Gravity:
                    Fields.Add(new OrbitField { Center = target.Position, Radius = value, Life = evolved ? 2 : .45f });
                    break;
                case W.Execute:
                    if (target.Boss || target.Hp > target.MaxHp * value * .01f) return;
                    target.Hp = 0;
                    if (evolved) Splash(target.Position, 85, shot.Power * 2, W.Execute);
                    break;
                case W.Drain:
                    if (Health <= 0) return;
                    float heal = Health + dealt * value * .01f; // 包含溢出的治疗
                    if (evolved && heal > MaxHealth) Shield = Mathf.Min(MaxShield, Shield + heal - MaxHealth);
                    Health = Mathf.Min(MaxHealth, heal);
                    Burst(Player, 20, W.Drain);
                    break;
                case W.Mark:
                    if (++target.Marks >= 5) Detonate(target, shot.Power * value * .01f, evolved);
                    break;
            }
        }

        /// <summary>
        /// 每跳选取范围内最近且尚未命中的敌人
        /// </summary>
        private void Lightning(Raider from, int jumps, float power, bool evolved)
        {
            chained.Clear();
            chained.Add(from);
            for (int i = 0; i < jumps; i++)
            {
                Raider next = null; // 最近目标
                float distance = 165 * 165; // 最大连锁距离平方
                foreach (Raider e in Enemies)
                {
                    float d = (e.Position - from.Position).sqrMagnitude; // 当前距离平方
                    if (d > distance || e.Hp <= 0 || chained.Contains(e)) continue;
                    next = e;
                    distance = d;
                }
                if (next == null) break;
                chained.Add(next);
                Damage(next, power * .7f);
                Impacts.Add(new Impact { Bolt = true, Origin = from.Position, Point = next.Position, Id = W.Chain, Life = .22f, Radius = 18 });
                from = next;
            }
            if (evolved) Splash(from.Position, 82, power, W.Chain);
        }

        /// <summary>
        /// 进化时消耗附近已有的标记且不递归传播
        /// </summary>
        private void Detonate(Raider target, float power, bool evolved)
        {
            target.Marks = 0;
            Splash(target.Position, 72, power, W.Mark);
            if (!evolved) return;
            foreach (Raider e in Enemies)
            {
                if (e.Marks == 0 || (e.Position - target.Position).sqrMagnitude > 140 * 140) continue;
                e.Marks = 0;
                Splash(e.Position, 72, power, W.Mark);
            }
        }

        /// <summary>
        /// 范围伤害不再次触发弹丸命中效果
        /// </summary>
        private void Splash(Vector2 center, float radius, float power, int id)
        {
            foreach (Raider e in Enemies)
                if ((e.Position - center).sqrMagnitude <= radius * radius) Damage(e, power);
            Burst(center, radius, id);
        }

        /// <summary>
        /// 重新点燃时保留有效期内较高的伤害
        /// </summary>
        private static void Ignite(Raider target, float power, bool spread)
        {
            target.BurnPower = Mathf.Max(target.BurnPower, power);
            target.BurnTime = 3;
            target.Spread = spread;
        }

        /// <summary>
        /// 以实际剩余时长结算持续伤害
        /// </summary>
        private void TickDamage(Raider e, float dt)
        {
            if (e.BurnTime > 0)
            {
                Damage(e, e.BurnPower * Mathf.Min(dt, e.BurnTime), false);
                e.BurnTime -= dt;
                if (e.BurnTime <= 0 && e.Hp > 0) { e.BurnPower = 0; e.Spread = false; }
            }
            if (e.PoisonTime > 0)
            {
                Damage(e, e.MaxHp * e.PoisonRate * Mathf.Min(dt, e.PoisonTime), false);
                e.PoisonTime -= dt;
                if (e.PoisonTime <= 0 && e.Hp > 0) { e.PoisonRate = 0; e.Fog = false; }
            }
        }

        /// <summary>
        /// 在回收目标前结算死亡传染和遗留毒雾
        /// </summary>
        private void DeathEffects(Raider dead)
        {
            if (dead.Fog)
                Fields.Add(new OrbitField { Center = dead.Position, Radius = 85, Life = 3, Poison = dead.PoisonRate });
            if (!dead.Spread) return;
            Burst(dead.Position, 95, W.Burn);
            foreach (Raider e in Enemies)
                if (e.Hp > 0 && (e.Position - dead.Position).sqrMagnitude <= 95 * 95)
                    Ignite(e, dead.BurnPower, true);
        }

        /// <summary>
        /// 区域独立计时并在战斗暂停时冻结
        /// </summary>
        private void TickFields(float dt)
        {
            for (int i = Fields.Count - 1; i >= 0; i--)
            {
                OrbitField field = Fields[i]; // 区域快照
                float elapsed = Mathf.Min(field.Life, dt); // 当前有效步长
                foreach (Raider e in Enemies)
                {
                    if (e.Hp <= 0 || (e.Position - field.Center).sqrMagnitude > field.Radius * field.Radius) continue;
                    if (field.Poison > 0) Damage(e, e.MaxHp * field.Poison * elapsed, false);
                    else e.Position = Vector2.MoveTowards(e.Position, field.Center, elapsed * (e.Boss ? 50 : 185));
                }
                field.Life -= dt;
                if (field.Life <= 0) Fields.RemoveAt(i);
                else Fields[i] = field;
            }
        }

        /// <summary>
        /// 仅在敌人从内向外跨越轮盘时触发防御
        /// </summary>
        private bool CheckGuard(Raider e)
        {
            bool outside = e.Position.sqrMagnitude > W.Radius * W.Radius; // 本帧是否在轮盘外
            if (outside && !e.Outside && Wheel.Levels[W.Guard] > 0)
            {
                Damage(e, ShotDamage);
                Burst(e.Position, 28, 1);
            }
            e.Outside = outside;
            return e.Hp <= 0;
        }
    }
}
