using System.Collections.Generic;
using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 共享网格特效池 包含经验水晶与持续毒池
    /// </summary>
    internal sealed class CombatEffects
    {
        /// <summary>
        /// 单个视觉效果的复用数据
        /// </summary>
        private sealed class Item
        {
            internal MeshFilter mesh; // 外观
            internal MeshRenderer skin; // 颜色
            internal int kind; // 效果编号
            internal float life, total, radius, tick, damage; // 生命周期与持续效果
            internal Vector3 point; // 世界位置
            internal System.Action<Vector3> onKill; // 毒池的击杀归属
        }

        private readonly List<Item> active = new(); // 场上效果
        private readonly Stack<Item> pool = new(); // 空闲池
        private readonly MaterialPropertyBlock block = new(); // 颜色参数
        private readonly MageTowerGameController game; // 对局

        /// <summary>
        /// 绑定场景
        /// </summary>
        internal CombatEffects(MageTowerGameController owner) => game = owner;

        /// <summary>
        /// 播放扩散环 碎片 拾取物 预警 毒池或连锁光束
        /// </summary>
        internal void Show(int kind, Vector3 point, Color color, float radius, float life, Vector3 direction = default,
            float damage = 0, System.Action<Vector3> onKill = null)
        {
            if (active.Count >= 360 && kind <= 1) return;
            Item v;
            if (pool.Count > 0) v = pool.Pop();
            else
            {
                var mesh = Object.Instantiate(game.pulse, game.transform);
                v = new Item { mesh = mesh, skin = mesh.GetComponent<MeshRenderer>() };
            }
            v.kind = kind;
            v.mesh.sharedMesh = game.catalog.effects[kind];
            block.SetColor("_Tint", color);
            v.skin.SetPropertyBlock(block);
            v.radius = radius;
            v.point = point;
            v.damage = damage;
            v.onKill = onKill;
            v.tick = 0;
            v.total = v.life = life;
            var t = v.mesh.transform;
            t.SetPositionAndRotation(point, direction.sqrMagnitude > .001f ? Quaternion.LookRotation(direction) : Quaternion.identity);
            t.localScale = kind == 5 ? new Vector3(.06f,.06f,radius) : Vector3.one * (kind <= 1 ? .05f : radius);
            v.mesh.gameObject.SetActive(true);
            active.Add(v);
        }

        /// <summary>
        /// 推进特效并结算经验与毒池
        /// </summary>
        internal void Step(float dt)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var v = active[i];
                v.life -= dt;
                float f = 1 - v.life / v.total;
                Transform t = v.mesh.transform;
                if (v.kind <= 1)
                    t.localScale = Vector3.one * (v.radius * Mathf.Sqrt(f));
                if (v.kind == 2)
                {
                    Vector3 target = game.Center + Vector3.up;
                    t.position = Vector3.Lerp(v.point, target, f * f) + Vector3.up * Mathf.Sin(f * Mathf.PI);
                    t.Rotate(0, dt * 250, 0);
                    if (v.life <= 0) game.xp++;
                }
                if (v.kind == 4 && (v.tick -= dt) <= 0)
                {
                    v.tick = .55f;
                    foreach (var enemy in game.army.live)
                    {
                        if ((enemy.position - v.point).sqrMagnitude > v.radius * v.radius || enemy.hp <= 0) continue;
                        enemy.poison = 2;
                        enemy.poisonDamage = v.damage * .24f;
                        enemy.poisonKill = v.onKill;
                        enemy.ApplyDamage(v.damage * .38f, v.onKill);
                    }
                }
                if (v.life <= 0) Recycle(i);
            }
        }

        /// <summary>
        /// 交换末项移除效果
        /// </summary>
        private void Recycle(int i)
        {
            var v = active[i];
            v.mesh.gameObject.SetActive(false);
            v.onKill = null;
            pool.Push(v);
            active[i] = active[^1];
            active.RemoveAt(active.Count - 1);
        }

        /// <summary>
        /// 清理上局视觉效果
        /// </summary>
        internal void Clear()
        {
            while (active.Count > 0) Recycle(active.Count - 1);
        }
    }
}
