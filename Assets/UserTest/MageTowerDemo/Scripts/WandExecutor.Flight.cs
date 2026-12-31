using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 弹体初始化与轨迹推进
    /// </summary>
    internal sealed partial class WandExecutor
    {
        private const float DeployTime = .12f; // 在首次伤害判定前完成展开

        #region 弹体初始化与生命周期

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
            s.height = s.startHeight = source.parentHeight ?? FlightLevel(kind,0,source.fromTower);
            s.p = s.pivot = source.point;
            s.dir = s.axis = source.forward;
            s.inbound = s.returned = s.hasHit = s.nearby = s.consumed = s.rewinding = false;
            s.split = fragment;
            s.hit.Clear();
            s.cooldown.Clear();
            s.host = null;
            s.hostId = 0;
            if (exclude > 0) s.hit.Add(exclude);
            s.pierce = group.pierce + (kind == Rune.Shadow ? 3 : kind == Rune.Blade ? 2 : 0);
            s.bounces = group.bounce + (kind == Rune.Snake ? 6 : 0);
            bool spread = kind is Rune.Mine or Rune.Crystal && group.count > 1;
            s.deploying = !source.fromTower && (spread || kind == Rune.Parasite);
            s.destination = s.pivot + s.axis * (spread ? 3 : range);
            if (spread && source.fromTower) s.p = s.destination;
            if (kind == Rune.Parasite)
            {
                s.host = source.host && source.host.id == source.hostId && source.host.hp > 0
                    ? source.host : game.army.Nearest(s.p);
                if (s.host)
                {
                    s.hostId = s.host.id;
                    if (source.fromTower) s.p = s.host.position;
                }
            }
            s.reverse = s.shatter = false;
            s.previous = s.p;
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
            float oldAge = s.age, oldHeight = s.height;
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
                s.height = FlightHeight(s);
            }
            float travel = Vector3.Distance(old,s.p);
            if (s.group.growth)
            {
                float growth = Mathf.Min(3,1 + (s.distance + travel) * .12f);
                s.scale = Mathf.Min(5,s.baseScale * growth);
                s.config.Damage = s.baseDamage * growth;
            }
            // 先截取实际飞行段 避免在碰撞终点以外触发
            bool ended = !Persistent(kind) && kind != Rune.Meteor && Sweep(s,old,s.p,oldHeight);
            TriggerAlongPath(s,oldAge,oldHeight,travel);
            if (!s.rewinding) Record(s);
            if (s.group.trigger == Rune.Near && !s.nearby && Crowded(s.p))
            {
                s.nearby = true;
                Trigger(s, Rune.Near);
            }
            if (ended || (Persistent(kind) && Field(s,dt))) return true;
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
        /// 按实际经过的时间和距离采样 保留触发瞬间的位置与高度
        /// </summary>
        private void TriggerAlongPath(Shot s, float oldAge, float oldHeight, float planned)
        {
            float travel = Vector3.Distance(s.previous,s.p);
            float distance = s.distance;
            s.distance += travel;
            if (s.group.trigger == Rune.Timer && !s.rewinding)
            {
                float fraction = planned > .0001f ? Mathf.Clamp01(travel / planned) : 1;
                float endAge = Mathf.Lerp(oldAge,s.age,fraction);
                while (s.timer <= endAge)
                {
                    TriggerAt(s,oldHeight,Mathf.InverseLerp(oldAge,endAge,s.timer));
                    s.timer += .25f;
                }
            }
            if (s.group.trigger != Rune.Distance || travel <= .0001f) return;
            while (s.nextDistance <= s.distance)
            {
                TriggerAt(s,oldHeight,(s.nextDistance - distance) / travel);
                s.nextDistance += 3;
            }
        }

        /// <summary>
        /// 仅修改子组快照 不覆盖母弹当前的飞行状态
        /// </summary>
        private void TriggerAt(Shot s, float oldHeight, float fraction)
        {
            var source = ChildSource(s);
            source.point = Vector3.Lerp(s.previous,s.p,fraction);
            source.parentHeight = Mathf.Lerp(oldHeight,s.height,fraction);
            ReleaseChild(s.cast,s.group,source);
        }

        #endregion

        #region 运动与表现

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
                s.turnHeight = s.height;
                s.turnRange = Vector3.Distance(s.p,s.pivot);
                s.hit.Clear();
                s.cooldown.Clear();
                s.config.Lifetime = Mathf.Max(s.config.Lifetime,s.age + Mathf.Max(3,s.turnRange / Mathf.Max(speed,10) + .1f));
            }
            if (s.inbound)
            {
                Vector3 home = s.pivot - s.p;
                if (home.sqrMagnitude > .0001f) s.dir = home.normalized;
                s.p = Vector3.MoveTowards(s.p,s.pivot,Mathf.Max(speed,10) * dt);
                s.returned = s.p == s.pivot;
                return;
            }
            if (s.deploying)
            {
                Vector3 goal = kind == Rune.Parasite ? s.host.position : s.destination;
                s.p = Vector3.Lerp(s.pivot,goal,s.age / DeployTime);
                if (s.age >= DeployTime) s.deploying = false;
                return;
            }
            if (kind == Rune.Parasite) { s.p = s.host.position; return; }
            if (game.elapsed < attractUntil)
            {
                s.p = Vector3.MoveTowards(s.p,attractPoint,Mathf.Max(10,speed) * dt);
                return;
            }
            if (g.hover && s.age >= .45f) return;
            if (g.orbit || g.spiral)
            {
                float r = g.spiral ? s.age * speed * .57f : Mathf.Min(3.7f,s.age * 10);
                s.p = s.pivot + Quaternion.Euler(0,s.age * (g.spiral ? 235 : 137) * g.speed,0) * s.axis * r;
                return;
            }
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
        /// 塔顶发射与各类弹体的常规飞行高度
        /// </summary>
        private static float FlightLevel(Rune kind, float age, bool fromTower = false)
        {
            return kind switch
            {
                Rune.Eye or Rune.Parasite => 1.95f + .14f * Mathf.Sin(age * 6),
                Rune.Mine or Rune.Crystal or Rune.Tornado => .1f,
                _ => fromTower ? 4.13f : .68f
            };
        }

        /// <summary>
        /// 模型和子法术共用同一飞行高度 平面坐标仍用于索敌和碰撞
        /// </summary>
        private static float FlightHeight(Shot s)
        {
            if (s.inbound)
            {
                if (s.returned) return s.startHeight;
                return Mathf.Lerp(s.startHeight,s.turnHeight,Vector3.Distance(s.p,s.pivot) / s.turnRange);
            }
            Rune kind = s.group.kind;
            float height = Mathf.MoveTowards(s.startHeight,FlightLevel(kind,s.age),s.age * 13);
            if (kind == Rune.Meteor) height += Mathf.Sin(Mathf.PI * Mathf.Clamp01(s.age / s.config.Lifetime)) * 3;
            return height;
        }

        /// <summary>
        /// 让模型朝向运动方向并表现飞行高度
        /// </summary>
        private void Place(Shot s)
        {
            Rune kind = s.group.kind;
            Vector3 look = s.dir;
            Quaternion rot = look.sqrMagnitude > .0001f ? Quaternion.LookRotation(look) : Quaternion.identity;
            if (kind is Rune.Well or Rune.Devour or Rune.Sun or Rune.Tornado or Rune.Boomerang)
                rot *= Quaternion.Euler(0,s.age * 240,0);
            if (kind == Rune.Boulder) rot *= Quaternion.Euler(s.distance * 78,0,0);
            if (kind == Rune.Eye) rot = Quaternion.identity;
            s.body.transform.localScale = Vector3.one * s.scale;
            s.body.transform.SetPositionAndRotation(s.p + Vector3.up * s.height,rot);
        }

        #endregion
    }
}
