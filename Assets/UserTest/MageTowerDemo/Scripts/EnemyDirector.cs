using System.Collections.Generic;
using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 亡灵波次与攻击调度
    /// </summary>
    internal sealed class EnemyDirector
    {
        internal readonly List<Revenant> live = new(200); // 场上敌人
        private readonly Stack<Revenant> pool = new(); // 可复用敌人
        private readonly MageTowerGameController game; // 当前对局
        private float spawn, elite, nextBoss; // 刷新间隔与下次首领出场时间
        private int serial; // 每次复用分配新编号
        internal Revenant boss; // 首领

        /// <summary>
        /// 初始化怪潮
        /// </summary>
        internal EnemyDirector(MageTowerGameController owner) => game = owner;

        /// <summary>
        /// 从外围或指定位置生成敌人
        /// </summary>
        internal void Spawn(int type, Vector3? at = null)
        {
            if (live.Count >= 200 && (type != 6 || game.TestMode)) return;
            var e = pool.Count > 0 ? pool.Pop() : Object.Instantiate(game.enemy, game.transform);
            float a = Random.value * Mathf.PI * 2;
            Vector3 offset = new Vector3(Mathf.Cos(a) * 9.6f, 0, Mathf.Sin(a) * 16);
            e.Spawn(game, type, ++serial, at ?? game.Center + offset);
            live.Add(e);
            if (type == 6) boss = e;
        }

        /// <summary>
        /// 搜索有效目标并跳过本次已命中的敌人
        /// </summary>
        internal Revenant Nearest(Vector3 point, HashSet<int> excluded = null, float range = 24)
        {
            float best = range * range;
            Revenant result = null;
            foreach (var e in live)
            {
                float d = (point - e.position).sqrMagnitude;
                if (e.hp <= 0 || d >= best || (excluded != null && excluded.Contains(e.id))) continue;
                best = d;
                result = e;
            }
            return result;
        }

        /// <summary>
        /// 按分钟增加敌人种类与生成速度
        /// </summary>
        internal void Step(float dt)
        {
            int stage = Mathf.Min(4, (int)(game.elapsed / 60));
            if (!boss && game.elapsed >= nextBoss)
            {
                Spawn(6, game.Center + Vector3.forward * 10);
                if (boss) nextBoss = game.elapsed + game.catalog.duration;
            }
            if ((game.TestMode || !boss) && (spawn -= dt) <= 0)
            {
                spawn += 1 / Mathf.Max(.1f, game.catalog.rates[stage]);
                Spawn(Random.Range(0, stage == 0 ? 1 : stage == 1 ? 2 : stage == 2 ? 4 : 5));
                if (stage >= 3 && (elite -= spawn) <= 0)
                {
                    elite = 14;
                    Spawn(5);
                }
            }
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var e = live[i];
                e.Tick(dt);
                if (e.hp <= 0)
                {
                    game.kills++;
                    game.fx.Show(1, e.position, new Color(1,.53f,.23f), 1, .32f);
                    if (!game.TestMode)
                        game.fx.Show(2, e.position + Vector3.up * .4f, new Color(.22f,1,.8f), .16f, .7f);
                    if (e == boss)
                    {
                        boss = null;
                        game.won = !game.TestMode;
                    }
                    Recycle(i);
                    continue;
                }
                if (e.frozen <= 0) Move(e, dt);
            }
        }

        /// <summary>
        /// 靠近塔身并按敌人类型发动攻击
        /// </summary>
        private void Move(Revenant e, float dt)
        {
            Vector3 delta = game.Center - e.position;
            Vector3 dir = delta.normalized;
            float distance = delta.magnitude;
            bool ranged = e.type == 3;
            float stop = ranged ? 6 : e.type == 6 ? 3.2f : 1 + e.radius;
            e.cooldown -= dt;
            if (e.warning > 0)
            {
                e.warning -= dt;
                if (e.warning <= 0) Resolve(e);
            }
            else if (e.dash > 0)
            {
                e.position += e.aim * (dt * 8);
                e.dash -= dt;
                if (distance < 1.45f)
                {
                    game.Hurt(7);
                    e.dash = 0;
                }
            }
            else if (e.cooldown <= 0 && (distance <= stop + .15f || (e.type == 4 && distance < 5) || e.type == 6))
            {
                e.cooldown = e.type == 6 ? 3.2f : ranged ? 3.8f : 1.6f;
                if (!ranged && e.type != 4 && e.type != 6) game.Hurt(e.type >= 2 ? 6 : 3);
                else
                {
                    e.aim = game.Center;
                    e.warning = e.type == 6 ? 1.1f : .67f;
                    int shape = e.type == 6 && e.attack % 3 == 2 ? 6 : 3;
                    game.fx.Show(shape, shape == 6 ? e.position : e.aim, new Color(1,.12f,.16f),
                        shape == 6 ? 12 : e.type == 6 ? 3 : 1.2f, e.warning, dir);
                }
            }
            else if (distance > stop)
            {
                float speed = game.catalog.speeds[e.type] * (e.chill > 0 ? .53f : 1);
                e.position += dir * (speed * dt);
            }
            // 交错检测邻居 让密集敌群保留可辨识的间距
            for (int i = (Time.frameCount + e.id) % 3; i < live.Count; i += 3)
            {
                var other = live[i];
                if (other == e || e.type == 6) continue;
                Vector3 d = e.position - other.position;
                float r = e.radius + other.radius;
                if (d.sqrMagnitude < r * r) e.position += d.normalized * ((r - d.magnitude) * Mathf.Min(.7f, dt * 16));
            }
            float stride = Mathf.Sin(game.elapsed * 9 + e.id);
            e.transform.SetPositionAndRotation(e.position + Vector3.up * (.055f * Mathf.Abs(stride)),
                Quaternion.Euler(0, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, stride * 5));
        }

        /// <summary>
        /// 预警结束后按锁定范围结算
        /// </summary>
        private void Resolve(Revenant e)
        {
            Vector3 dir = (e.aim - e.position).normalized;
            if (e.type == 4)
            {
                e.dash = .63f;
                e.aim = dir;
                return;
            }
            if (e.type == 6)
            {
                int mode = e.attack++ % 3;
                if (mode == 1)
                {
                    for (int i = 0; i < 7; i++) Spawn(i % 3, e.position + Quaternion.Euler(0,i * 51,0) * Vector3.forward * 2);
                    return;
                }
                if (mode == 2)
                {
                    Vector3 delta = game.Center - e.position;
                    game.fx.Show(6, e.position, Color.yellow, 12, .25f, dir);
                    if (delta.magnitude <= 12 && Vector3.Angle(delta, dir) < 36) game.Hurt(14);
                    return;
                }
            }
            else game.fx.Show(5, e.position + Vector3.up, Color.red, Vector3.Distance(e.aim, e.position), .12f, dir);
            float radius = e.type == 6 ? 3 : 1.2f;
            game.fx.Show(0, e.aim, new Color(1,.25f,.13f), radius, .27f);
            if (Vector3.Distance(game.Center, e.aim) < radius) game.Hurt(e.type == 6 ? 16 : 3);
        }

        /// <summary>
        /// 回收死亡或重置的敌人
        /// </summary>
        private void Recycle(int i)
        {
            var e = live[i];
            e.gameObject.SetActive(false);
            pool.Push(e);
            live[i] = live[^1];
            live.RemoveAt(live.Count - 1);
        }

        /// <summary>
        /// 清空场上单位
        /// </summary>
        internal void Clear()
        {
            while (live.Count > 0) Recycle(live.Count - 1);
            spawn = elite = 0;
            nextBoss = game.catalog.duration;
            boss = null;
        }
    }
}
