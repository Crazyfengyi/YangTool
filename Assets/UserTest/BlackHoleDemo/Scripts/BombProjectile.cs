using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 锁定释放时的投弹方向并沿下落轨迹检测最先接触的物品
    /// </summary>
    public sealed class BombProjectile : MonoBehaviour
    {
        private const float Radius = .21f; // 炸弹碰撞半径
        private Vector3 origin; // 释放位置
        private Vector3 spread; // 水平位移
        private float duration; // 落地时间
        private Vector3 initialScale; // 初始比例
        internal float Power { get; private set; }
        internal bool Cluster { get; private set; }
        private float elapsed; // 已下落时间

        /// <summary>
        /// 在机腹下方投放
        /// </summary>
        internal void Drop(Vector3 position, Vector3 offset, float power, float time, bool cluster)
        {
            if (initialScale == Vector3.zero) initialScale = transform.localScale;
            transform.localScale = initialScale * power;
            Power = power;
            Cluster = cluster;
            duration = time;
            spread = offset;
            origin = position;
            elapsed = 0;
            transform.SetPositionAndRotation(position, Quaternion.identity);
            gameObject.SetActive(true);
        }

        /// <summary>
        /// 扫过整个物理步避免穿过较薄的水果切片
        /// </summary>
        internal bool Step(out Vector3 impact)
        {
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 next = origin + spread * t;
            next.y *= 1 - t * t;
            if (origin.y < 5 && spread.sqrMagnitude > 0) next.y += 4.2f * t * (1 - t);
            Vector3 current = transform.position;
            Vector3 delta = next - current;
            if (delta.y < 0 && Physics.SphereCast(current, Radius * Power, delta.normalized, out RaycastHit hit,
                delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                impact = hit.point;
                return true;
            }
            transform.position = next;
            transform.Rotate(0, 540 * Time.fixedDeltaTime, 0);
            impact = next;
            return t >= 1;
        }
    }
}
