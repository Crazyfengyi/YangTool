using System.Collections.Generic;
using NoitaStyleSpells;
using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 顺序施法和弹体生命周期 所有子分支共享根施法的生成额度
    /// </summary>
    internal sealed class WandExecutor
    {
        /// <summary>
        /// 同组共享的预算与施法快照
        /// </summary>
        private sealed class Cast
        {
            internal int left = 128; // 本组剩余额度
            internal WandProgram program; // 发射时队列
            internal float power; // 发射时全局伤害
        }

        /// <summary>
        /// 延迟重复事件
        /// </summary>
        private struct Repeat
        {
            internal Cast cast; // 所属根组
            internal CastGroup group; // 重复组
            internal Vector3 point, forward; // 锁定的释放点与朝向
            internal bool fromTower; // 重复根组跟随塔身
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
            internal float height; // 初始高度差
            internal int pierce; // 剩余穿透
        }

        private readonly MageTowerGameController game; // 场景依赖
        private readonly ElementController elements; // 元素效果
        private readonly List<Shot> shots = new(400); // 活跃弹体
        private readonly Stack<Shot> pool = new(); // 复用状态
        private readonly List<Repeat> pending = new(); // 待处理事件
        private readonly MaterialPropertyBlock props = new(); // 弹体颜色参数
        private float remaining, interval; // 当前间隔与总秒数
        private int next; // 下一组下标
        internal readonly float[] light = new float[12]; // 亮槽截止时刻
        internal WandProgram program; // 已确认的队列
        internal float Progress => interval > 0 ? 1 - Mathf.Clamp01(remaining / interval) : 1;
        internal int Active => shots.Count;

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
            next = 0;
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
                var group = program.groups[next++];
                Fire(new Cast { program = program, power = game.power }, group, game.Center, Vector3.forward, true);
                interval = group.delay;
                if (next >= program.groups.Count)
                {
                    next = 0;
                    interval += game.catalog.recharge * game.charge;
                }
                remaining = interval;
            }
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var r = pending[i];
                if (game.elapsed < r.when) continue;
                pending.RemoveAt(i);
                Fire(r.cast, r.group, r.fromTower ? game.Center : r.point, r.forward, r.fromTower);
            }
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                if (!Advance(s, dt)) continue;
                Trigger(s, Rune.Death);
                Recycle(i);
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
        private void Fire(Cast cast, CastGroup group, Vector3 p, Vector3 fallback, bool fromTower = false)
        {
            if (cast.left <= 0 || shots.Count >= 400) return;
            Highlight(cast, group.mask);
            if (group.first != null)
            {
                Fire(cast, group.first, p, fallback, fromTower);
                if (group.second != null) Fire(cast, group.second, p, fallback, fromTower);
                else pending.Add(new Repeat { when = game.elapsed + .18f, point = p, forward = fallback, cast = cast, group = group.first, fromTower = fromTower });
                return;
            }
            var target = game.army.Nearest(p);
            Vector3 delta = target ? target.position - p : fallback * 5;
            Vector3 forward = delta.sqrMagnitude > .02f ? delta.normalized : fallback;
            for (int i = 0; i < group.count && cast.left > 0 && shots.Count < 400; i++)
            {
                cast.left--;
                float angle = group.ring ? i * 360f / group.count : (i - (group.count - 1) * .5f) * 12;
                Launch(cast, group, p, Quaternion.Euler(0,angle,0) * forward, Mathf.Max(.5f,delta.magnitude), fromTower);
            }
        }

        #endregion

        #region 弹道与生命周期

        /// <summary>
        /// 复用现有工厂的弹体 外部统一推进以支持扫掠与暂停
        /// </summary>
        private void Launch(Cast cast, CastGroup group, Vector3 point, Vector3 dir, float range, bool fromTower)
        {
            var s = pool.Count > 0 ? pool.Pop() : new Shot();
            var data = game.catalog[group.kind];
            s.group = group;
            s.cast = cast;
            s.config.Damage = data.damage * group.power * cast.power;
            s.config.Speed = Mathf.Min(70, data.speed * group.speed);
            s.config.Lifetime = group.kind == Rune.Meteor ? Mathf.Max(.25f, range / s.config.Speed) : 1.65f;
            s.scale = Mathf.Min(group.scale, 3);
            s.age = 0;
            s.height = fromTower ? game.mobile ? 4 : 3.45f : 0;
            s.timer = .25f;
            s.p = point;
            s.dir = dir;
            s.destination = point + dir * range;
            s.pierce = group.pierce + (group.kind == Rune.Shadow ? 3 : group.kind == Rune.Blade ? 2 : 0);
            s.hit.Clear();
            s.body = game.factory.Get(game.bullet);
            s.body.GetComponent<MeshFilter>().sharedMesh = game.catalog.missiles[(int)group.kind - 1];
            props.SetColor("_Tint", data.color);
            s.body.GetComponent<MeshRenderer>().SetPropertyBlock(props);
            s.body.transform.localScale = Vector3.one * s.scale;
            Place(s);
            shots.Add(s);
        }

        /// <summary>
        /// 模型从塔顶降低至碰撞平面 陨石额外抛高
        /// </summary>
        private void Place(Shot s)
        {
            float height = .68f + Mathf.Max(0, s.height - s.age * 13);
            if (s.group.kind == Rune.Meteor) height += Mathf.Sin(Mathf.PI * Mathf.Clamp01(s.age / s.config.Lifetime)) * 3;
            s.body.transform.SetPositionAndRotation(s.p + Vector3.up * height, Quaternion.LookRotation(s.dir));
        }

        /// <summary>
        /// 扫过本帧运动线段并按距离依次命中
        /// </summary>
        private bool Advance(Shot s, float dt)
        {
            s.age += dt;
            if (s.group.seeking)
            {
                var target = game.army.Nearest(s.p, s.hit);
                if (target)
                {
                    s.destination = target.position;
                    Vector3 dir = s.destination - s.p;
                    if (dir.sqrMagnitude > .001f) s.dir = Vector3.RotateTowards(s.dir, dir.normalized, dt * 8, 0);
                }
            }
            Vector3 old = s.p;
            float distance = s.config.Speed * dt;
            bool meteor = s.group.kind == Rune.Meteor;
            s.p = meteor ? Vector3.MoveTowards(old, s.destination, distance) : old + s.dir * distance;
            if (s.age >= s.timer)
            {
                s.timer += .25f;
                Trigger(s, Rune.Timer);
            }
            if (meteor)
            {
                if (s.age >= s.config.Lifetime)
                {
                    s.p = s.destination;
                    var target = game.army.Nearest(s.p, null, 3.5f * s.scale);
                    elements.Impact(s.group.kind, s.p, target, s.config.Damage, s.scale);
                    if (target) Trigger(s, Rune.Hit);
                    return true;
                }
            }
            else
            {
                Vector3 end = s.p;
                while (FindHit(s, old, distance, out var enemy, out float along))
                {
                    s.p = old + s.dir * along;
                    s.hit.Add(enemy.id);
                    elements.Impact(s.group.kind, s.p, enemy, s.config.Damage, s.scale);
                    Trigger(s, Rune.Hit);
                    if (s.pierce-- <= 0) return true;
                }
                s.p = end;
            }
            Place(s);
            return s.age >= s.config.Lifetime;
        }

        /// <summary>
        /// 取距离线段最近的首个有效目标
        /// </summary>
        private bool FindHit(Shot s, Vector3 start, float distance, out Revenant result, out float along)
        {
            along = float.MaxValue;
            result = null;
            float width = (s.group.kind == Rune.Blade ? 1 : .26f) * s.scale;
            foreach (var e in game.army.live)
            {
                if (e.hp <= 0) continue;
                Vector3 d = e.position - start;
                float projection = Mathf.Clamp(Vector3.Dot(d, s.dir), 0, distance);
                float radius = width + e.radius;
                if (projection >= along || (d - s.dir * projection).sqrMagnitude > radius * radius || s.hit.Contains(e.id)) continue;
                along = projection;
                result = e;
            }
            return result != null;
        }

        /// <summary>
        /// 仅匹配对应的生命周期节点
        /// </summary>
        private void Trigger(Shot s, Rune trigger)
        {
            if (s.group.trigger != trigger) return;
            Highlight(s.cast, 1 << s.group.triggerSlot);
            Fire(s.cast, s.group.child, s.p, s.dir);
        }

        /// <summary>
        /// 回收单枚弹体
        /// </summary>
        private void Recycle(int i)
        {
            var s = shots[i];
            game.factory.Despawn(s.body);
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
            while (shots.Count > 0) Recycle(shots.Count - 1);
        }

        #endregion
    }
}
