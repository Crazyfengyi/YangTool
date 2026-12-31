using System.Collections.Generic;
using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 处理弹体命中和一次性元素反应
    /// </summary>
    internal sealed class ElementController
    {
        private readonly MageTowerGameController game; // 所属战场
        private readonly HashSet<int> jumps = new(); // 雷击去重

        /// <summary>
        /// 传入战场
        /// </summary>
        internal ElementController(MageTowerGameController owner) => game = owner;

        /// <summary>
        /// 结算一次碰撞 范围伤害不再派生同类碰撞
        /// </summary>
        internal void Impact(Rune rune, Vector3 p, Revenant target, float damage, float scale, System.Action<Vector3> onKill)
        {
            Color color = game.catalog[rune].color;
            if (rune == Rune.Fire || rune == Rune.Meteor)
            {
                float radius = (rune == Rune.Fire ? 2.15f : 3.5f) * scale;
                game.fx.Show(0, p, color, radius, .32f);
                game.fx.Show(1, p, color, radius, .28f);
                foreach (var e in game.army.live)
                {
                    if (e.hp <= 0 || (e.position - p).sqrMagnitude > radius * radius) continue;
                    Ignite(e, damage, onKill);
                }
                return;
            }
            if (!target) return;
            target.ApplyDamage(damage, onKill);
            game.fx.Show(1, p + Vector3.up * .52f, color, .7f, .17f);
            switch (rune)
            {
                case Rune.Ice:
                    target.chill = 2;
                    if (++target.cold >= 3)
                    {
                        target.frozen = target.type == 6 ? .45f : 1.6f;
                        target.cold = 0;
                        game.fx.Show(0, p, color, 1.2f, .24f);
                    }
                    break;
                case Rune.Storm:
                    jumps.Clear();
                    jumps.Add(target.id);
                    int count = target.chill > 0 ? 4 + game.mastery : 2;
                    for (int i = 0; i < count; i++)
                    {
                        var next = game.army.Nearest(p, jumps, 5.5f);
                        if (!next) break;
                        Vector3 delta = next.position - p;
                        game.fx.Show(5, p + Vector3.up * .8f, color, delta.magnitude, .2f, delta);
                        next.ApplyDamage(damage * .8f, onKill);
                        p = next.position;
                        jumps.Add(next.id);
                    }
                    break;
                case Rune.Poison:
                    game.fx.Show(4, p, color, 2.3f * scale, 3, damage: damage, onKill: onKill);
                    target.poisonKill = onKill;
                    target.poison = 2;
                    target.poisonDamage = damage * .24f;
                    break;
                case Rune.Blade when target.burn > 0:
                    game.fx.Show(0, p, game.catalog[Rune.Fire].color, 3, .24f);
                    foreach (var e in game.army.live)
                    {
                        if (e == target || (e.position - p).sqrMagnitude > 9) continue;
                        e.burn = 2;
                        e.fireKill = onKill;
                        e.fireDamage = damage * .16f * (1 + game.mastery * .25f);
                    }
                    break;
            }
        }

        /// <summary>
        /// 火球 陨石与太阳共用点燃规则
        /// </summary>
        internal void Ignite(Revenant e, float damage, System.Action<Vector3> onKill)
        {
            if (e.frozen > 0)
            {
                e.chill = e.frozen = e.cold = 0;
                Burst(e.position, damage, Color.cyan, onKill);
            }
            if (e.poison > 0)
            {
                Burst(e.position, e.poisonDamage * Mathf.Ceil(e.poison * 2), Color.green, onKill);
                e.poison = 0;
            }
            e.burn = 2;
            e.fireDamage = damage * .16f;
            e.fireKill = onKill;
            e.ApplyDamage(damage, onKill);
        }

        /// <summary>
        /// 反应伤害仅作用一次
        /// </summary>
        private void Burst(Vector3 point, float amount, Color color, System.Action<Vector3> onKill)
        {
            game.fx.Show(0, point, color, 3.5f, .44f);
            foreach (var e in game.army.live)
                if ((e.position - point).sqrMagnitude < 12.25f)
                    e.ApplyDamage(amount * (1 + game.mastery * .4f), onKill);
        }
    }
}
