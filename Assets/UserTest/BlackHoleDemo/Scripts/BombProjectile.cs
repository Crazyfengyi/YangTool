using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 保留释放时的水平落点并沿下落轨迹检测最先接触的物品
    /// </summary>
    public sealed class BombProjectile : MonoBehaviour
    {
        private const float Radius = .21f; // 炸弹碰撞半径
        private Vector3 origin; // 释放位置
        private float elapsed; // 已下落时间

        /// <summary>
        /// 在机腹下方投放
        /// </summary>
        internal void Drop(Vector3 position)
        {
            origin = position;
            elapsed = 0;
            transform.SetPositionAndRotation(position, Quaternion.identity);
            gameObject.SetActive(true);
        }

        /// <summary>
        /// 扫过整个物理步避免穿过较薄的水果切片
        /// </summary>
        internal bool Step(float duration, out Vector3 impact)
        {
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 next = origin;
            next.y *= 1 - t * t;
            Vector3 current = transform.position;
            if (Physics.SphereCast(current, Radius, Vector3.down, out RaycastHit hit,
                current.y - next.y, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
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
