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
        /// 校正斜视镜头的纵向缩短并保留原始推杆力度
        /// </summary>
        internal Vector3 Project(Vector2 input)
        {
            Vector3 direction = new Vector3(input.x, 0, input.y / transform.up.z);
            return direction.normalized * input.magnitude;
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
            float halfDepth = size / transform.up.z;
            float xLimit = Mathf.Max(1.4f, BlackHoleLevel.HalfWidth - size * view.aspect * .73f);
            float zLimit = Mathf.Max(5.5f, BlackHoleLevel.HalfLength - halfDepth * .54f);
            float focusZ = Mathf.Clamp(p.z + Mathf.Lerp(1.6f, 3.1f, portrait), -zLimit + portrait * 1.25f, zLimit);
            Vector3 focus = new Vector3(Mathf.Clamp(p.x, -xLimit, xLimit), 0, focusZ);
            transform.position = Vector3.Lerp(transform.position, focus - transform.forward * 20, t);
        }
    }
}
