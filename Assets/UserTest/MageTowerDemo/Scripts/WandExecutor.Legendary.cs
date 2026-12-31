using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 全场法术 时间轨迹与弹体间的作用
    /// </summary>
    internal sealed partial class WandExecutor
    {
        /// <summary>
        /// 时间停止冷却从解冻后开始 防止短法杖永久停滞
        /// </summary>
        private void WorldSpell(Rune kind, Emitter source)
        {
            Vector3 point = source.point;
            switch (kind)
            {
                case Rune.Stop:
                    if (game.elapsed < freezeReady) return;
                    freezeUntil = game.elapsed + 2;
                    freezeReady = freezeUntil + 1;
                    break;
                case Rune.Gravity:
                    var target = source.fromTower ? game.army.Nearest(point) : null;
                    attractPoint = target ? target.position : point;
                    attractUntil = game.elapsed + 2;
                    point = attractPoint;
                    break;
                case Rune.Rewind:
                    foreach (var s in shots)
                        if (!s.rewinding && s.historyCount > 1) s.reverse = true;
                    break;
            }
            game.fx.Show(0,point + Vector3.up * (source.parentHeight ?? 0),game.catalog[kind].color,6,.55f);
        }

        /// <summary>
        /// 等间隔保留轨迹 满额时折半采样以保留起点
        /// </summary>
        private static void Record(Shot s)
        {
            if (s.historyCount > 0 && s.age - s.times[^1] < .025f) return;
            if (s.historyCount == HistorySize)
            {
                for (int i = 1; i < HistorySize / 2; i++)
                {
                    s.path[i] = s.path[i * 2];
                    s.times[i] = s.times[i * 2];
                }
                s.times.RemoveRange(HistorySize / 2,HistorySize / 2);
                s.historyCount /= 2;
            }
            s.path[s.historyCount++] = s.p + Vector3.up * s.height;
            s.times.Add(s.age);
        }

        /// <summary>
        /// 从轨迹末端按原速度倒放
        /// </summary>
        private static void Rewind(Shot s, float dt)
        {
            s.age = Mathf.Max(0,s.age - dt);
            while (s.historyCount > 2 && s.times[s.historyCount-2] >= s.age) s.historyCount--;
            int i = s.historyCount - 1;
            float f = Mathf.InverseLerp(s.times[i-1],s.times[i],s.age);
            Vector3 destination = Vector3.Lerp(s.path[i-1],s.path[i],f);
            s.height = destination.y;
            destination.y = 0;
            if ((destination - s.p).sqrMagnitude > .0001f) s.dir = (destination - s.p).normalized;
            s.p = destination;
        }

        /// <summary>
        /// 用上一帧经过的线段检测冰晶与吞噬范围
        /// </summary>
        private void Interact()
        {
            foreach (var field in shots)
            {
                bool crystal = field.group.kind == Rune.Crystal;
                if ((!crystal && field.group.kind != Rune.Devour) || field.age < .12f || field.consumed) continue;
                float radius = field.scale * (crystal ? .6f : 2.35f);
                foreach (var other in shots)
                {
                    if (other == field || other.consumed || other.group.kind is Rune.Devour or Rune.Crystal) continue;
                    Vector3 path = other.p - other.previous;
                    float t = Mathf.Clamp01(Vector3.Dot(field.p-other.previous,path) / Mathf.Max(.0001f,path.sqrMagnitude));
                    if ((other.previous + t * path - field.p).sqrMagnitude > radius * radius) continue;
                    if (crystal)
                    {
                        field.shatter = true;
                        break;
                    }
                    other.consumed = true;
                    field.stored += other.config.Damage;
                    field.scale = Mathf.Min(3,field.baseScale + Mathf.Sqrt(field.stored) * .025f);
                    game.fx.Show(1,other.p,game.catalog[Rune.Devour].color,.6f,.16f);
                }
            }
        }
    }
}
