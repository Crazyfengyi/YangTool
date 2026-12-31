using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 弹体初始化与轨迹推进
    /// </summary>
    internal sealed partial class WandExecutor
    {
        /// <summary>
        /// 重置池化状态并按弹体类别设置初始朝向和寿命
        /// </summary>
        private void Launch(Cast cast, CastGroup group, Emitter source, float range, bool fragment = false, int exclude = 0)
        {
            if (cast.left <= 0 || shots.Count >= Limit) return;
            cast.left--;
            var s = pool.Count > 0 ? pool.Pop() : new Shot();
            Rune kind = group.kind;
            var data = game.catalog[kind];
            s.group = group;
            s.cast = cast;
            s.factor = source.power;
            s.config.Damage = s.baseDamage = data.damage * group.power * cast.power * s.factor;
            s.config.Speed = Mathf.Clamp(data.speed * group.speed, .1f, 70);
            s.config.Lifetime = kind switch
            {
                Rune.Meteor => Mathf.Max(.25f, range / s.config.Speed),
                Rune.Well or Rune.Devour => 3,
                Rune.Mine or Rune.Crystal => 6,
                Rune.Eye or Rune.Sun or Rune.Parasite => 4,
                Rune.Tornado or Rune.Snake or Rune.Boulder => 3,
                _ => 1.65f
            };
            if (group.orbit || group.hover) s.config.Lifetime = Mathf.Max(3, s.config.Lifetime);
            s.config.Lifetime = Mathf.Min(18, s.config.Lifetime * group.lifetime);
            s.scale = s.baseScale = Mathf.Min(group.scale, 3) * (fragment ? .62f : 1);
            s.age = s.distance = s.stored = 0;
            s.nextDistance = 3;
            s.pulse = .15f;
            s.timer = .25f;
            s.height = source.fromTower ? game.mobile ? 4 : 3.45f : 0;
            s.p = s.pivot = source.point;
            s.dir = s.axis = source.forward;
            s.fromTower = source.fromTower;
            s.inbound = s.returned = s.hasHit = s.nearby = s.consumed = s.rewinding = false;
            s.split = fragment;
            s.hit.Clear();
            s.cooldown.Clear();
            if (exclude > 0) s.hit.Add(exclude);
            s.pierce = group.pierce + (kind == Rune.Shadow ? 3 : kind == Rune.Blade ? 2 : 0);
            s.bounces = group.bounce + (kind == Rune.Snake ? 6 : 0);
            s.onKill = group.trigger == Rune.Kill ? KillCallback(cast, group, source.power) : null;
            if (kind is Rune.Mine or Rune.Crystal && group.count > 1)
                s.p += s.axis * 3;
            if (kind == Rune.Parasite)
            {
                s.host = source.host && source.host.id == source.hostId && source.host.hp > 0
                    ? source.host : game.army.Nearest(s.p);
                if (s.host)
                {
                    s.hostId = s.host.id;
                    s.p = s.host.position;
                }
            }
            s.reverse = s.shatter = false;
            s.previous = s.p;
            s.destination = source.point + s.axis * range;
            s.historyCount = 0;
            s.times.Clear();
            Record(s);
            s.body = game.factory.Get(game.bullet);
            s.body.GetComponent<MeshFilter>().sharedMesh = game.catalog.Missile(kind);
            props.SetColor("_Tint", data.color);
            s.body.GetComponent<MeshRenderer>().SetPropertyBlock(props);
            Place(s);
            shots.Add(s);
        }

        /// <summary>
        /// 轨迹与世界空间命中共用同一条线段
        /// </summary>
        private bool Advance(Shot s, float dt)
        {
            Vector3 old = s.p;
            s.previous = old;
            if (s.shatter) return true;
            if (s.reverse)
            {
                s.reverse = false;
                s.rewinding = true;
                s.hit.Clear();
                s.cooldown.Clear();
            }
            Rune kind = s.group.kind;
            if (s.rewinding) Rewind(s, dt);
            else
            {
                s.age += dt;
                if (kind == Rune.Parasite && (!s.host || s.host.id != s.hostId || s.host.hp <= 0)) return true;
                Move(s, dt);
                Record(s);
            }
            Vector3 end = s.p;
            float travel = Vector3.Distance(old,end);
            s.distance += travel;
            if (s.group.growth)
            {
                float growth = Mathf.Min(3,1 + s.distance * .12f);
                s.scale = Mathf.Min(5,s.baseScale * growth);
                s.config.Damage = s.baseDamage * growth;
            }
            if (!s.rewinding && s.age >= s.timer)
            {
                s.timer += .25f;
                Trigger(s, Rune.Timer);
            }
            if (s.group.trigger == Rune.Distance && travel > .0001f)
            {
                while (s.distance >= s.nextDistance)
                {
                    s.p = Vector3.Lerp(old,end,1 - (s.distance - s.nextDistance) / travel);
                    s.nextDistance += 3;
                    Trigger(s, Rune.Distance);
                }
                s.p = end;
            }
            if (s.group.trigger == Rune.Near && !s.nearby && Crowded(s.p))
            {
                s.nearby = true;
                Trigger(s, Rune.Near);
            }
            if (Persistent(kind))
            {
                if (Field(s, dt)) return true;
            }
            else if (kind != Rune.Meteor && Sweep(s, old, end)) return true;
            Place(s);
            if (s.returned)
            {
                if (kind == Rune.Bat && s.hasHit)
                {
                    game.hp = Mathf.Min(game.maxHp,game.hp + 4);
                    game.fx.Show(0,game.Center,Color.green,1.8f,.28f);
                }
                Trigger(s, Rune.Returned);
                return true;
            }
            if (s.rewinding) return s.age <= 0;
            return s.age >= s.config.Lifetime;
        }

        /// <summary>
        /// 调整公转 螺旋 波浪 定点和返程运动
        /// </summary>
        private void Move(Shot s, float dt)
        {
            Rune kind = s.group.kind;
            var g = s.group;
            float speed = s.config.Speed;
            float step = speed * dt;
            bool homes = g.returning || kind is Rune.Boomerang or Rune.Bat;
            if (homes && !s.inbound && (s.age >= s.config.Lifetime * .5f || s.distance >= 9 || kind == Rune.Bat && s.hasHit))
            {
                s.inbound = true;
                s.hit.Clear();
                s.cooldown.Clear();
                s.config.Lifetime = Mathf.Max(s.config.Lifetime,s.age + 3);
            }
            if (s.inbound)
            {
                s.p = Vector3.MoveTowards(s.p,game.Center,Mathf.Max(speed,10) * dt);
                s.returned = (s.p - game.Center).sqrMagnitude < .01f;
                return;
            }
            if (game.elapsed < attractUntil)
            {
                s.p = Vector3.MoveTowards(s.p,attractPoint,Mathf.Max(10,speed) * dt);
                return;
            }
            if (g.hover && s.age >= .45f) return;
            if (g.orbit || g.spiral)
            {
                if (g.orbit && s.fromTower) s.pivot = game.Center;
                float r = g.spiral ? s.age * speed * .57f : Mathf.Min(3.7f,s.age * 10);
                s.p = s.pivot + Quaternion.Euler(0,s.age * (g.spiral ? 235 : 137) * g.speed,0) * s.axis * r;
                return;
            }
            if (kind == Rune.Parasite) { s.p = s.host.position; return; }
            if (kind is Rune.Mine or Rune.Crystal) return;
            if (kind == Rune.Eye)
            {
                var prey = game.army.Nearest(s.p);
                if (prey) s.destination = prey.position + s.axis * 2.2f;
                s.p = Vector3.MoveTowards(s.p,s.destination,step);
                return;
            }
            if (g.seeking || kind is Rune.Snake or Rune.Bat)
            {
                var target = game.army.Nearest(s.p,s.hit);
                if (target)
                {
                    s.destination = target.position;
                    Vector3 dir = s.destination - s.p;
                    if (dir.sqrMagnitude > .001f) s.dir = Vector3.RotateTowards(s.dir,dir.normalized,dt * 8,0);
                }
            }
            if (kind is Rune.Meteor or Rune.Well or Rune.Devour)
                s.p = Vector3.MoveTowards(s.p,s.destination,step);
            else s.p += s.dir * step;
            if (g.wave)
            {
                float sway = Mathf.Sin(s.age * 10) - Mathf.Sin((s.age-dt) * 10);
                s.p += Vector3.Cross(Vector3.up,s.dir) * (sway * .9f);
            }
        }

        /// <summary>
        /// 让模型朝向运动方向并表现飞行高度
        /// </summary>
        private void Place(Shot s)
        {
            Rune kind = s.group.kind;
            float height = .68f + Mathf.Max(0,s.height - s.age * 13);
            if (kind == Rune.Meteor) height += Mathf.Sin(Mathf.PI * Mathf.Clamp01(s.age / s.config.Lifetime)) * 3;
            if (kind is Rune.Eye or Rune.Parasite) height = 1.95f + .14f * Mathf.Sin(s.age * 6);
            if (kind is Rune.Mine or Rune.Crystal or Rune.Tornado) height = .1f;
            Vector3 look = s.inbound ? game.Center - s.p : s.dir;
            Quaternion rot = look.sqrMagnitude > .0001f ? Quaternion.LookRotation(look) : Quaternion.identity;
            if (kind is Rune.Well or Rune.Devour or Rune.Sun or Rune.Tornado or Rune.Boomerang)
                rot *= Quaternion.Euler(0,s.age * 240,0);
            if (kind == Rune.Boulder) rot *= Quaternion.Euler(s.distance * 78,0,0);
            if (kind == Rune.Eye) rot = Quaternion.identity;
            s.body.transform.localScale = Vector3.one * s.scale;
            s.body.transform.SetPositionAndRotation(s.p + Vector3.up * height,rot);
        }
    }
}
