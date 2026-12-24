using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 根据画幅和洞口大小平滑跟随
    /// </summary>
    public sealed class BlackHoleCamera : MonoBehaviour
    {
        [SerializeField] private Camera view; // 关卡相机
        [SerializeField] private BlackHoleController hole; // 黑洞
        [SerializeField] private float response = 5.5f; // 跟随速度

        /// <summary>
        /// 将指针的相对位移换算为地面距离
        /// </summary>
        internal Vector3 Project(Vector2 delta)
        {
            float unit = view.orthographicSize * 2f / view.pixelHeight;
            return new Vector3(delta.x, 0, delta.y / transform.up.z) * unit;
        }

        /// <summary>
        /// 设置初始构图
        /// </summary>
        private void Start()
        {
            Follow(1f);
        }

        /// <summary>
        /// 在物理与输入结束后移动相机
        /// </summary>
        private void LateUpdate()
        {
            Follow(1f - Mathf.Exp(-response * Time.deltaTime));
        }

        /// <summary>
        /// 让黑洞前方保留更多可见路线
        /// </summary>
        private void Follow(float t)
        {
            Vector3 p = hole.Center;
            float zoom = Mathf.InverseLerp(.375f, 1.1f, hole.Radius);
            float size = Mathf.Max(6.6f, 5.28f / view.aspect) + zoom * .5f;
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, size, t);
            float portrait = Mathf.Clamp01((1f - view.aspect) * 2.3f);
            float maxZ = Mathf.Lerp(4.5f, 1.85f, portrait);
            float focusZ = Mathf.Clamp(p.z * .58f + 2.28f + portrait * 1.85f, -3f, maxZ);
            Vector3 focus = new Vector3(p.x * .36f, 0, focusZ);
            transform.position = Vector3.Lerp(transform.position, focus - transform.forward * 20, t);
        }
    }
}
