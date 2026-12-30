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
        private Transform aircraft; // 轰炸模式的跟随目标
        private bool menu; // 是否展示关卡
        private float shake; // 爆炸震动幅度
        private Vector3 offset; // 上一帧震动位移

        /// <summary>
        /// 校正斜视镜头的纵向缩短并保留原始推杆力度
        /// </summary>
        internal Vector3 Project(Vector2 input)
        {
            Vector3 direction = new Vector3(input.x, 0, input.y / transform.up.z);
            return direction.normalized * input.magnitude;
        }

        /// <summary>
        /// 切换跟随目标并清除上局的镜头偏移
        /// </summary>
        internal void Focus(Transform plane, bool selecting)
        {
            aircraft = plane;
            menu = selecting;
            shake = 0;
            offset = Vector3.zero;
            Follow(1f);
        }

        /// <summary>
        /// 按命中件数产生短暂震动
        /// </summary>
        internal void Shake(int hits)
        {
            shake = Mathf.Min(.14f, .042f + hits * .007f);
        }

        /// <summary>
        /// 在物理与输入结束后移动相机
        /// </summary>
        private void LateUpdate()
        {
            transform.position -= offset;
            Follow(1f - Mathf.Exp(-response * Time.deltaTime));
            shake = Mathf.MoveTowards(shake, 0, .68f * Time.deltaTime);
            offset = shake * (transform.right * Mathf.Sin(Time.time * 107) + transform.up * Mathf.Cos(Time.time * 86));
            transform.position += offset;
        }

        /// <summary>
        /// 兼顾塔体和空中机身的投影并减少边缘空地
        /// </summary>
        private void Follow(float t)
        {
            Vector3 p = aircraft ? aircraft.position : hole.Center;
            float zoom = Mathf.InverseLerp(.375f, 1.1f, hole.Radius);
            float size = Mathf.Max(6.6f, 5.28f / view.aspect) + zoom * .5f;
            if (aircraft) size = Mathf.Max(7.85f, 6.2f / view.aspect);
            if (menu) size = Mathf.Max(19.55f, 9.7f / view.aspect);
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, size, t);
            float portrait = Mathf.Clamp01((1f - view.aspect) * 2.3f);
            float halfDepth = size / transform.up.z;
            float xLimit = Mathf.Max(1.4f, BlackHoleLevel.HalfWidth - size * view.aspect * .73f);
            float zLimit = Mathf.Max(5.5f, BlackHoleLevel.HalfLength - halfDepth * .54f);
            float focusZ = Mathf.Clamp(p.z + Mathf.Lerp(1.6f, 3.1f, portrait), -zLimit + portrait * 1.25f, zLimit);
            Vector3 focus = new Vector3(Mathf.Clamp(p.x, -xLimit, xLimit), 0, focusZ);
            if (aircraft)
            {
                float rise = p.y * transform.up.y / transform.up.z;
                float lower = p.z + rise - halfDepth * .54f;
                float upper = p.z + halfDepth * .57f;
                focus.z = Mathf.Clamp(Mathf.Clamp(p.z + 1.95f, -zLimit, zLimit), lower, upper);
            }
            if (menu) focus = new Vector3(.34f * Mathf.Sin(Time.unscaledTime * .54f), 0, 0.1f + .18f * Mathf.Cos(Time.unscaledTime * .45f));
            transform.position = Vector3.Lerp(transform.position, focus - transform.forward * 20, t);
        }
    }
}
