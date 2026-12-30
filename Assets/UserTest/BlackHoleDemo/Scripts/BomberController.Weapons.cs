using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 管理火力成长与每种武器的投放方式
    /// </summary>
    public sealed partial class BomberController
    {
        /// <summary>
        /// 每次升级同时检查本局累计摧毁数和当前武器使用时间
        /// </summary>
        [System.Serializable]
        private struct UpgradeRule
        {
            [Min(1)] public int hits; // 本局累计摧毁数量
            [Min(0)] public float seconds; // 标准回合中本档最短使用时间

            /// <summary>
            /// 设置默认摧毁门槛和使用秒数
            /// </summary>
            public UpgradeRule(int hits, float seconds)
            {
                this.hits = hits;
                this.seconds = seconds;
            }
        }

        internal int Stage => stage;
        internal int NextGoal => stage < upgrades.Length ? Mathf.Max(1, upgrades[stage].hits) : 0;
        internal int UpgradeSeconds => NextGoal == 0 ? 0 :
            Mathf.Max(0, Mathf.CeilToInt(upgrades[stage].seconds * durationScale - stageTime));
        internal int Detonated => chain.Detonated;

        /// <summary>
        /// 按当前武器的使用时间逐档升级 连爆超出的摧毁量保留到后续等级
        /// </summary>
        internal bool Promote(int hits)
        {
            if (NextGoal == 0) return false;
            stageTime += Time.fixedDeltaTime;
            if (hits < NextGoal || UpgradeSeconds > 0) return false;
            stage++;
            stageTime = 0;
            ApplyWeapon();
            blasts[nextBlast].Pulse(sight.position);
            nextBlast = (nextBlast + 1) % blasts.Length;
            return true;
        }

        /// <summary>
        /// 按等级展开挂架并加长翼尖尾流
        /// </summary>
        private void ApplyWeapon()
        {
            for (int i = 0; i < racks.Length; i++) racks[i].gameObject.SetActive(stage > i / 2 * 2);
            left.time = right.time = .22f + stage * .085f;
            left.widthMultiplier = right.widthMultiplier = .05f + stage * .022f;
            float radius = stage == 5 ? 2.25f : stage >= 2 ? 1.7f : stage == 1 ? 1.36f : 1;
            float size = blastPrefab.Radius * 2.45f * radius;
            sight.localScale = new Vector3(size, size, 1);
        }

        /// <summary>
        /// 从单发到双排和三路散射 再进化为集束 环形和巨型炸弹
        /// </summary>
        private void Fire(Vector3 origin)
        {
            Vector3 side = transform.right;
            switch (stage)
            {
                case 0:
                    Launch(origin, Vector3.zero, 1, fallTime);
                    break;
                case 1:
                case 2:
                    float gap = stage == 1 ? 1.02f : 1.88f;
                    for (int i = -1; i <= 1; i += 2)
                        Launch(origin + side * (i * .58f), side * (i * (gap - .58f)), 1, fallTime);
                    if (stage == 2) Launch(origin, Vector3.zero, 1, fallTime);
                    break;
                case 3:
                    Launch(origin, Vector3.zero, 1.12f, fallTime, true);
                    break;
                case 4:
                    Launch(origin, Vector3.zero, 1, fallTime);
                    Spread(origin, 2.52f, .91f, fallTime, RingCount);
                    break;
                default:
                    Launch(origin, Vector3.zero, 2.25f, fallTime);
                    break;
            }
        }

        /// <summary>
        /// 沿圆周等角度发射子弹
        /// </summary>
        private void Spread(Vector3 origin, float distance, float power, float duration, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = 2 * Mathf.PI * i / count;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * distance;
                Launch(origin, offset, power, duration);
            }
        }

        /// <summary>
        /// 在发射时锁定本枚弹药的轨迹与威力
        /// </summary>
        private void Launch(Vector3 origin, Vector3 offset, float power, float duration, bool cluster = false)
        {
            bombs[nextBomb].Drop(origin, offset, power, duration, cluster);
            nextBomb = (nextBomb + 1) % bombs.Length;
        }

        /// <summary>
        /// 汇总同一物理步的命中位置并延迟点燃附近的桶
        /// </summary>
        private int Blast(Vector3 point, float power, BlackHoleLevel level, BlackHoleCamera follow, ref Vector3 center)
        {
            chain.Ignite(point, blastPrefab.Radius * power + .84f);
            int hits = blasts[nextBlast].Detonate(point, level, follow.transform, power, debris);
            nextBlast = (nextBlast + 1) % blasts.Length;
            center += point * hits;
            return hits;
        }
    }
}
