using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 缓存三种带碰撞体的果肉切块 大规模连爆时限制活跃刚体数量
    /// </summary>
    [System.Serializable]
    internal sealed class FruitDebris
    {
        private const int Capacity = 15; // 各种切块的并发上限
        private Rigidbody[] bodies = new Rigidbody[Capacity * 3]; // 切块刚体
        private float[] remaining = new float[Capacity * 3]; // 剩余显示时长

        /// <summary>
        /// 提前创建并排除后续炸弹的射线检测
        /// </summary>
        internal FruitDebris(params Rigidbody[] prefabs)
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                Rigidbody body = Object.Instantiate(prefabs[i / Capacity]);
                body.gameObject.layer = 2;
                body.gameObject.SetActive(false);
                bodies[i] = body;
            }
        }

        /// <summary>
        /// 使用空闲切块沿果实周围旋转抛飞
        /// </summary>
        internal void Scatter(SwallowableItem item)
        {
            if (item.Slice < 0) return;
            int start = item.Slice * Capacity;
            int count = item.Slice == 0 ? 6 : 3;
            float angle = Random.Range(0, 360f);
            int sent = 0;
            for (int i = start; i < start + Capacity && sent < count; i++)
            {
                if (remaining[i] > 0) continue;
                Rigidbody body = bodies[i];
                Quaternion turn = Quaternion.Euler(0, angle + 360f * sent++ / count, 0);
                Vector3 dir = turn * Vector3.forward;
                Vector3 p = item.Position + dir * (item.Radius * .6f);
                p.y = Mathf.Max(p.y, .27f);
                body.transform.SetPositionAndRotation(p, turn);
                body.gameObject.SetActive(true);
                body.linearVelocity = dir * Random.Range(2f, 4.2f) + Vector3.up * Random.Range(2.8f, 5f);
                body.angularVelocity = Random.onUnitSphere * 12;
                remaining[i] = Random.Range(1.1f, 1.6f);
            }
        }

        /// <summary>
        /// 回收已落地的切块
        /// </summary>
        internal void Tick()
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                if (remaining[i] <= 0) continue;
                remaining[i] -= Time.deltaTime;
                if (remaining[i] <= 0) bodies[i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 重开或切换模式时立即移除残留物
        /// </summary>
        internal void Clear()
        {
            System.Array.Clear(remaining, 0, remaining.Length);
            foreach (Rigidbody body in bodies) body.gameObject.SetActive(false);
        }
    }
}
