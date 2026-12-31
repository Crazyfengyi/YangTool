using System.Collections.Generic;
using NoitaStyleSpells;
using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 顺序施法和弹体生命周期 所有子分支共享根施法的生成额度
    /// </summary>
    internal sealed partial class WandExecutor
    {
        private const int Limit = 400; // 场上弹体与待执行事件各自上限
        private const int HistorySize = 192; // 每发弹体最多保留的轨迹点

        /// <summary>
        /// 同组共享的预算与施法快照
        /// </summary>
        private sealed class Cast
        {
            internal int left = 128; // 本组剩余额度
            internal WandProgram program; // 发射时队列
            internal float power; // 发射时全局伤害
            internal int round; // 根组所在轮次
        }

        /// <summary>
        /// 施法位置 方向与本分支独立倍率
        /// </summary>
        private struct Emitter
        {
            internal Vector3 point, forward; // 释放位置与备用方向
            internal float? parentHeight; // 触发瞬间母弹的模型高度
            internal bool fromTower, locked; // 塔顶发射与固定朝向
            internal float power; // 逻辑节点累乘倍率
            internal Revenant host; // 命中后的寄生候选
            internal int hostId; // 防止池化后误认目标
        }

        /// <summary>
        /// 延迟重复事件
        /// </summary>
        private struct Repeat
        {
            internal Cast cast; // 所属根组
            internal CastGroup group; // 重复组
            internal Emitter source; // 延迟释放参数
            internal float when; // 触发时刻
        }

        /// <summary>
        /// 复用弹体的独立飞行记录
        /// </summary>
        private sealed class Shot
        {
            internal readonly ProjectileRuntimeConfig config = new(); // 运行时数值
            internal readonly HashSet<int> hit = new(); // 已伤害敌人
            internal Cast cast; // 所属施法
            internal CastGroup group; // 所属操作数
            internal Bullet body; // 池化表现
            internal Vector3 p, dir, destination; // 位置与轨迹
            internal float age, timer, scale; // 存活时间与体积
            internal float startHeight, height; // 发射高度与当前弹道高度
            internal float turnHeight, turnRange; // 折返点的高度与返程长度
            internal int pierce; // 剩余穿透
            internal Vector3 previous, axis, pivot; // 上帧位置 轴线与公转中心
            internal float distance, nextDistance, pulse, stored, baseDamage, baseScale; // 轨迹与持续伤害
            internal bool reverse, shatter; // 下一步倒放或破碎
            internal int bounces, historyCount; // 剩余弹射与轨迹长度
            internal bool inbound, returned, hasHit, nearby, split, consumed, rewinding; // 生命周期标记
            internal float factor; // 分支伤害倍率
            internal Revenant host; // 寄生对象
            internal int hostId; // 寄生目标复用编号
            internal bool deploying; // 派生的布置法术正在从触发点展开
            internal readonly Vector3[] path = new Vector3[HistorySize]; // 历史路径
            internal readonly List<float> times = new(HistorySize); // 采样时间
            internal readonly Dictionary<int, float> cooldown = new(); // 幽灵弹体对每个敌人的再次命中时间
        }

        private readonly MageTowerGameController game; // 场景依赖
        private readonly ElementController elements; // 元素效果
        private readonly List<Shot> shots = new(400); // 活跃弹体
        private readonly Stack<Shot> pool = new(); // 复用状态
        private readonly List<Repeat> pending = new(); // 待处理事件
        private readonly MaterialPropertyBlock props = new(); // 弹体颜色参数
        private float remaining, interval; // 当前间隔与总秒数
        private int next, round; // 下一组下标与已完成轮数
        private float freezeUntil, freezeReady, attractUntil; // 传奇效果截止时间
        private Vector3 attractPoint; // 汇聚点
        internal readonly float[] light = new float[12]; // 亮槽截止时刻
        internal WandProgram program; // 已确认的队列
        internal float Progress => interval > 0 ? 1 - Mathf.Clamp01(remaining / interval) : 1;
        internal int Active => shots.Count;
        internal int ChargeStep { get; private set; } // 本轮蓄力提示 0 表示未蓄力
        internal float FrozenSeconds => Mathf.Max(0,freezeUntil - game.elapsed);

        #region 施法调度

        /// <summary>
        /// 初始化法杖
        /// </summary>
        internal WandExecutor(MageTowerGameController owner)
        {
            game = owner;
            elements = new ElementController(owner);
        }

        /// <summary>
        /// 切换队列时保留已发射弹体的旧程序
        /// </summary>
        internal void Equip(WandProgram value)
        {
            if (value == null || !value.Valid || value.groups.Count == 0) return;
            program = value;
            next = round = 0;
            ChargeStep = 0;
            remaining = interval = 0;
            System.Array.Clear(light, 0, light.Length);
        }

        /// <summary>
        /// 依次推进冷却 生成事件与上一帧的弹体
        /// </summary>
        internal void Step(float dt)
        {
            remaining -= dt;
            if (program != null && remaining <= 0 && game.army.Nearest(game.Center))
            {
                bool overload = next == program.overload;
                interval = 0;
                do
                {
                    var group = program.groups[next++];
                    var cast = new Cast { program = program, power = game.power, round = round };
                    Fire(cast, group, new Emitter { point = game.Center, forward = Vector3.forward, fromTower = true, power = 1 });
                    interval = Mathf.Max(interval, group.delay);
                }
                while (overload && next < program.groups.Count);
                if (next >= program.groups.Count)
                {
                    next = 0;
                    round++;
                    interval += program.recharge;
                }
                remaining = interval;
            }
            // 延迟派生的弹体与即时派生一样在下一帧开始移动
            int flying = shots.Count;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var r = pending[i];
                if (game.elapsed < r.when) continue;
                pending.RemoveAt(i);
                Fire(r.cast, r.group, r.source);
            }
            if (game.elapsed < freezeUntil) return;
            Interact();
            for (int i = flying - 1; i >= 0; i--)
            {
                var s = shots[i];
                if (!s.consumed)
                {
                    if (!Advance(s, dt)) continue;
                    Finish(s);
                    Trigger(s, Rune.Death);
                }
                Recycle(i);
                if (game.elapsed < freezeUntil) break;
            }
        }

        /// <summary>
        /// 点亮本节点直接消耗的符文
        /// </summary>
        private void Highlight(Cast cast, int mask)
        {
            if (cast.program != program) return;
            for (int i = 0; i < light.Length; i++)
                if ((mask & (1 << i)) != 0) light[i] = game.elapsed + .25f;
        }

        /// <summary>
        /// 在给定位置执行编译后的组
        /// </summary>
        private void Fire(Cast cast, CastGroup group, Emitter source)
        {
            if (cast.left <= 0) return;
            Highlight(cast, group.mask);
            if (group.first != null)
            {
                Branch(cast, group, source);
                return;
            }
            if (!WandCompiler.IsProjectile(group.kind))
            {
                WorldSpell(group.kind, source);
                return;
            }
            var target = game.army.Nearest(source.point);
            Vector3 delta = target ? target.position - source.point : source.forward * 5;
            Vector3 forward = source.locked || delta.sqrMagnitude < .02f ? source.forward : delta.normalized;
            for (int i = 0; i < group.count && cast.left > 0 && shots.Count < Limit; i++)
            {
                float angle = group.ring || group.orbit || group.kind == Rune.Eye
                    ? i * 360f / group.count : (i - (group.count - 1) * .5f) * 12;
                source.forward = Quaternion.Euler(0,angle,0) * forward;
                Launch(cast, group, source, Mathf.Max(.5f,delta.magnitude));
            }
        }

        /// <summary>
        /// 交替和蓄力按发射时的轮次计算 多枚子弹不会重复推进轮数
        /// </summary>
        private void Branch(Cast cast, CastGroup group, Emitter source)
        {
            var child = group.first;
            switch (group.kind)
            {
                case Rune.Dual:
                    Fire(cast, child, source);
                    Fire(cast, group.second, source);
                    return;
                case Rune.Repeat:
                    Schedule(cast, child, source, .18f);
                    break;
                case Rune.Delay:
                    Schedule(cast, child, source, 1);
                    return;
                case Rune.RandomPair:
                    if (Random.value < .5f) child = group.second;
                    break;
                case Rune.Alternate:
                    if (cast.round % 2 == 1) child = group.second;
                    break;
                case Rune.Chance:
                    if (Random.value >= .5f) return;
                    break;
                case Rune.Charge:
                    if (cast.program == program) ChargeStep = cast.round % 3 + 1;
                    if (cast.round % 3 != 2) return;
                    source.power *= 5;
                    break;
                case Rune.Mirror:
                    var enemy = game.army.Nearest(source.point);
                    if (!source.locked && enemy && (enemy.position - source.point).sqrMagnitude > .01f)
                        source.forward = (enemy.position - source.point).normalized;
                    source.locked = true;
                    Fire(cast, child, source);
                    source.forward = -source.forward;
                    break;
                case Rune.Recursive:
                    Fire(cast, child, source);
                    if (source.power > .08f && Random.value < .65f)
                    {
                        source.power *= .7f;
                        Schedule(cast, group, source, .14f);
                    }
                    return;
            }
            Fire(cast, child, source);
        }

        /// <summary>
        /// 复用根组预算并限制待发数量
        /// </summary>
        private void Schedule(Cast cast, CastGroup group, Emitter source, float delay)
        {
            if (cast.left <= 0 || pending.Count >= Limit) return;
            pending.Add(new Repeat { cast = cast, group = group, source = source, when = game.elapsed + delay });
        }

        /// <summary>
        /// 在扫掠命中点保存母弹位置与高度 避免读取上一帧模型位置或已回收的母弹
        /// </summary>
        private static Emitter ChildSource(Shot s, Revenant enemy = null)
        {
            return new Emitter
            {
                point = s.p, parentHeight = s.height, forward = s.dir, power = s.factor,
                host = enemy, hostId = enemy ? enemy.id : 0
            };
        }

        /// <summary>
        /// 发射派生法术并记录命中对象
        /// </summary>
        private void Trigger(Shot s, Rune trigger, Revenant enemy = null)
        {
            if (s.group.trigger != trigger) return;
            ReleaseChild(s.cast,s.group,ChildSource(s,enemy));
        }

        /// <summary>
        /// 从触发位置释放下一层法术并复用本组额度
        /// </summary>
        private void ReleaseChild(Cast cast, CastGroup group, Emitter source)
        {
            Highlight(cast, 1 << group.triggerSlot);
            Fire(cast,group.child,source);
        }

        /// <summary>
        /// 每次施伤单独取样 穿透多次命中与持续伤害各自保留当时的起点
        /// </summary>
        private System.Action KillCallback(Shot s) => s.group.trigger == Rune.Kill
            ? BindKill(s.cast,s.group,ChildSource(s)) : null;

        /// <summary>
        /// 回调只保存施法快照 不引用可能被回收复用的弹体
        /// </summary>
        private System.Action BindKill(Cast cast, CastGroup group, Emitter source)
        {
            return () => ReleaseChild(cast,group,source);
        }

        #endregion

        #region 弹体复用

        /// <summary>
        /// 回收单枚弹体
        /// </summary>
        private void Recycle(int i)
        {
            var s = shots[i];
            game.factory.Despawn(s.body);
            s.host = null;
            s.cast = null;
            s.group = null;
            pool.Push(s);
            shots[i] = shots[^1];
            shots.RemoveAt(shots.Count - 1);
        }

        /// <summary>
        /// 重开时静默清空所有分支
        /// </summary>
        internal void Clear()
        {
            pending.Clear();
            freezeUntil = freezeReady = attractUntil = 0;
            while (shots.Count > 0) Recycle(shots.Count - 1);
        }

        #endregion
    }
}
