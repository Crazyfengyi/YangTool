using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 按组放置固定炸药桶 依次点燃相邻桶
    /// </summary>
    [System.Serializable]
    internal sealed class PowderChain
    {
        private const float Fuse = .32f; // 点燃后等待时间
        private Transform[] barrels = System.Array.Empty<Transform>(); // 复用的桶
        private float[] remaining = System.Array.Empty<float>(); // 引线剩余时间
        private Transform source; // 桶预制体
        internal int Count { get; private set; }
        internal int Detonated { get; private set; }

        /// <summary>
        /// 保留桶预制体供切换关卡时扩容
        /// </summary>
        internal PowderChain(Transform prefab)
        {
            source = prefab;
        }

        /// <summary>
        /// 复用已有桶并同步关卡点位
        /// </summary>
        internal void Configure(Vector2[] points)
        {
            Reset(false);
            Count = points.Length;
            if (Count > barrels.Length)
            {
                int first = barrels.Length;
                System.Array.Resize(ref barrels, Count);
                System.Array.Resize(ref remaining, Count);
                for (int i = first; i < Count; i++) barrels[i] = Object.Instantiate(source);
            }
            for (int i = 0; i < Count; i++)
                barrels[i].position = new Vector3(points[i].x, 0, points[i].y);
        }

        /// <summary>
        /// 开局恢复桶体并清空计数
        /// </summary>
        internal void Reset(bool active)
        {
            Stop();
            Detonated = 0;
            for (int i = 0; i < barrels.Length; i++) barrels[i].gameObject.SetActive(active && i < Count);
        }

        /// <summary>
        /// 结算时取消所有未爆引线
        /// </summary>
        internal void Stop()
        {
            System.Array.Clear(remaining, 0, remaining.Length);
            foreach (Transform barrel in barrels) barrel.localScale = Vector3.one;
        }

        /// <summary>
        /// 每个桶只接受第一次点火 防止相邻爆点互相重置倒计时
        /// </summary>
        internal void Ignite(Vector3 point, float radius)
        {
            for (int i = 0; i < Count; i++)
            {
                if (remaining[i] > 0 || !barrels[i].gameObject.activeSelf) continue;
                if (Vector3.Distance(point, barrels[i].position + Vector3.up * .5f) <= radius) remaining[i] = Fuse;
            }
        }

        /// <summary>
        /// 引线倒计时期间快速脉动 先回收再触发下一圈冲击
        /// </summary>
        internal bool Tick(int i, float dt, out Vector3 point)
        {
            point = barrels[i].position + Vector3.up * .5f;
            if (remaining[i] <= 0) return false;
            remaining[i] -= dt;
            barrels[i].localScale = Vector3.one * (1.17f + .16f * Mathf.Sin(remaining[i] * 66));
            if (remaining[i] > 0) return false;
            barrels[i].gameObject.SetActive(false);
            Detonated++;
            return true;
        }
    }
}
