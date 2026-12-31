using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 扫掠命中 场地法术与派生弹体
    /// </summary>
    internal sealed partial class WandExecutor
    {
        /// <summary>
        /// 使用同一施法预算创建内置子弹
        /// </summary>
        private void EmitChild(Shot s, Rune kind, int count)
        {
            var child = new CastGroup
            {
                kind = kind, count = count, ring = count > 1,
                power = s.group.power * game.catalog[s.group.kind].damage / Mathf.Max(1,game.catalog[kind].damage)
            };
            if (s.group.trigger is Rune.Hit or Rune.Kill)
            {
                child.trigger = s.group.trigger;
                child.triggerSlot = s.group.triggerSlot;
                child.child = s.group.child;
            }
            Fire(s.cast, child, ChildSource(s));
        }

        /// <summary>
        /// 逐个处理线段上的敌人
        /// </summary>
        private bool Sweep(Shot s, Vector3 old, Vector3 end, float oldHeight)
        {
            var g = s.group;
            float endHeight = s.height;
            Vector3 direction = end - old;
            float distance = direction.magnitude;
            if (distance > .0001f) direction /= distance;
            while (FindHit(s,old,direction,distance,out var enemy,out float along))
            {
                s.p = old + direction * along;
                s.height = distance > .0001f ? Mathf.Lerp(oldHeight,endHeight,along / distance) : endHeight;
                s.hit.Add(enemy.id);
                if (g.ghost) s.cooldown[enemy.id] = game.elapsed + .35f;
                elements.Impact(g.kind,s.p,enemy,s.config.Damage,s.scale,KillCallback(s));
                OnContact(s,enemy);
                if (g.kind == Rune.Boulder && enemy.hp <= 0)
                {
                    s.baseScale = Mathf.Min(4,s.baseScale + .18f);
                    s.scale = Mathf.Max(s.scale,s.baseScale);
                }
                if (s.bounces > 0 && !s.inbound)
                {
                    var nextEnemy = game.army.Nearest(s.p,s.hit,12);
                    if (nextEnemy)
                    {
                        s.bounces--;
                        Vector3 delta = nextEnemy.position - s.p;
                        if (delta.sqrMagnitude > .001f) s.dir = delta.normalized;
                        return false;
                    }
                }
                if (g.ghost || g.returning || g.kind is Rune.Boomerang or Rune.Boulder or Rune.Bat) continue;
                if (s.pierce-- <= 0) return true;
            }
            s.p = end;
            s.height = endHeight;
            return false;
        }

        /// <summary>
        /// 直接命中与范围伤害共用触发逻辑 每个本体只有首次命中能分裂
        /// </summary>
        private void OnContact(Shot s, Revenant enemy)
        {
            Trigger(s,Rune.Hit,enemy);
            if (s.hasHit) return;
            s.hasHit = true;
            if (s.split) return;
            for (int i = 0; i < s.group.split * 2; i++)
            {
                float angle = (i % 2 == 0 ? -1 : 1) * (24 + i / 2 * 12);
                var emitter = ChildSource(s);
                emitter.forward = Quaternion.Euler(0,angle,0) * s.dir;
                emitter.power *= .58f;
                Launch(s.cast,s.group,emitter,5,true,enemy.id);
            }
        }

        /// <summary>
        /// 选择当前扫掠范围内最早接触且可再次命中的敌人
        /// </summary>
        private bool FindHit(Shot s, Vector3 start, Vector3 dir, float distance, out Revenant result, out float along)
        {
            along = float.MaxValue;
            result = null;
            float width = (s.group.kind == Rune.Blade ? 1 : s.group.kind == Rune.Boulder ? .69f : .26f) * s.scale;
            foreach (var e in game.army.live)
            {
                if (e.hp <= 0) continue;
                Vector3 d = e.position - start;
                float projection = Mathf.Clamp(Vector3.Dot(d,dir),0,distance);
                float radius = width + e.radius;
                if (projection >= along || (d - dir * projection).sqrMagnitude > radius * radius) continue;
                if (s.hit.Contains(e.id) && (!s.group.ghost || !s.cooldown.TryGetValue(e.id,out float until) || until > game.elapsed)) continue;
                along = projection;
                result = e;
            }
            return result != null;
        }

        /// <summary>
        /// 聚集三个存活敌人时即可触发
        /// </summary>
        private bool Crowded(Vector3 p)
        {
            int count = 0;
            foreach (var e in game.army.live)
                if (e.hp > 0 && (e.position - p).sqrMagnitude < 9 && ++count >= 3) return true;
            return false;
        }

        /// <summary>
        /// 持续法术不因一次普通碰撞而消失
        /// </summary>
        private static bool Persistent(Rune kind) => kind is Rune.Well or Rune.Devour or Rune.Sun or Rune.Tornado
            or Rune.Mine or Rune.Crystal or Rune.Eye or Rune.Parasite;

        /// <summary>
        /// 持续法术的索敌 牵引和攻击
        /// </summary>
        private bool Field(Shot s, float dt)
        {
            Rune kind = s.group.kind;
            bool pulse = !s.rewinding && s.age >= s.pulse;
            if (pulse) s.pulse += kind == Rune.Eye ? .52f : .4f;
            switch (kind)
            {
                case Rune.Crystal:
                case Rune.Devour:
                    return false;
                case Rune.Mine:
                    return s.age > .16f && game.army.Nearest(s.p,null,1.85f * s.scale);
                case Rune.Eye:
                    if (pulse && s.group.trigger != Rune.Timer) EmitChild(s,Rune.Bolt,1);
                    return false;
                case Rune.Parasite:
                    if (pulse && s.host && s.host.id == s.hostId && s.host.hp > 0)
                    {
                        s.host.ApplyDamage(s.config.Damage,KillCallback(s));
                        OnContact(s,s.host);
                    }
                    return false;
            }
            float radius = (kind == Rune.Well ? 4.4f : kind == Rune.Sun ? 2 : 2.65f) * s.scale;
            var onKill = pulse && kind != Rune.Well ? KillCallback(s) : null;
            if (pulse) game.fx.Show(0,s.p,game.catalog[kind].color,radius,.24f);
            foreach (var e in game.army.live)
            {
                if (e.hp <= 0 || (e.position - s.p).sqrMagnitude > radius * radius) continue;
                if (kind == Rune.Well || kind == Rune.Tornado)
                {
                    Vector3 goal = s.p;
                    if (kind == Rune.Tornado)
                        goal += Quaternion.Euler(0,e.id * 37 + s.age * 260,0) * Vector3.forward * .64f;
                    e.position = Vector3.MoveTowards(e.position,goal,dt * (e.type == 6 ? 1 : 8));
                }
                if (kind == Rune.Well || !pulse) continue;
                if (kind == Rune.Sun) elements.Ignite(e,s.config.Damage,onKill);
                else e.ApplyDamage(s.config.Damage,onKill);
                OnContact(s,e);
            }
            return false;
        }

        /// <summary>
        /// 落地和坍缩时先结算范围伤害再执行消亡子组
        /// </summary>
        private void Finish(Shot s)
        {
            Rune kind = s.group.kind;
            if (kind == Rune.Meteor)
            {
                var enemy = game.army.Nearest(s.p,null,3.5f * s.scale);
                elements.Impact(kind,s.p,enemy,s.config.Damage,s.scale,KillCallback(s));
                if (enemy) OnContact(s,enemy);
                return;
            }
            if (kind is not (Rune.Mine or Rune.Well or Rune.Devour or Rune.Crystal)) return;
            float radius = (kind == Rune.Mine ? 2.8f : 3.6f) * s.scale;
            game.fx.Show(0,s.p,game.catalog[kind].color,radius,.32f);
            game.fx.Show(1,s.p,game.catalog[kind].color,radius,.24f);
            if (kind == Rune.Crystal) EmitChild(s,Rune.Ice,8);
            var onKill = KillCallback(s);
            foreach (var e in game.army.live)
            {
                if (e.hp <= 0 || (e.position - s.p).sqrMagnitude > radius * radius) continue;
                e.ApplyDamage(s.config.Damage + s.stored,onKill);
                OnContact(s,e);
            }
        }
    }
}
