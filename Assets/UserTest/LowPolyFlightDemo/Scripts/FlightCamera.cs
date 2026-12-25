using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 保持俯视方向并让镜头略微滞后于飞机
    /// </summary>
    public sealed class FlightCamera : MonoBehaviour
    {
        [SerializeField] private Camera view; // 正交相机
        [SerializeField] private Transform plane; // 跟随目标
        [SerializeField] private FlightScenery scenery; // 背景
        [SerializeField] private float response = 7f; // 跟随速度

        private float shake; // 震动时长
        private Vector3 center; // 地图中心
        private Vector3 offset; // 镜头偏移

        internal bool Preview { get; set; }
        internal Vector3 Center => center;
        internal Vector2 HalfSize => new Vector2(view.orthographicSize * view.aspect,
            view.orthographicSize / transform.up.z);

        /// <summary>
        /// 缓存场景中的镜头偏移
        /// </summary>
        private void Awake()
        {
            offset = transform.position;
        }

        /// <summary>
        /// 固定机库镜头并让云海缓慢移动
        /// </summary>
        internal void Display(float blend)
        {
            Preview = true;
            center = Vector3.zero;
            view.orthographicSize = Mathf.Max(27f, 15f / view.aspect);
            transform.position = offset;
            scenery.Scroll(center, HalfSize, (1 - blend) * Mathf.Sin(Time.unscaledTime * .07f) * 11f);
        }

        /// <summary>
        /// 恢复镜头位置
        /// </summary>
        internal void ResetView()
        {
            Preview = false;
            center = plane.position;
            shake = 0;
            Follow(0);
        }

        /// <summary>
        /// 触发短暂的受击震动
        /// </summary>
        internal void Shake()
        {
            shake = .24f;
        }

        /// <summary>
        /// 在飞机移动后更新背景和镜头
        /// </summary>
        private void LateUpdate()
        {
            if (!Preview && Time.deltaTime > 0)
                Follow(Time.deltaTime);
        }

        /// <summary>
        /// 保证窄屏仍有足够的横向视野
        /// </summary>
        private void Follow(float dt)
        {
            view.orthographicSize = Mathf.Max(27f, 15f / view.aspect);
            center = Vector3.Lerp(center, plane.position, 1f - Mathf.Exp(-response * dt));
            shake = Mathf.Max(0, shake - dt);
            Vector3 jitter = new Vector3(Mathf.Sin(shake * 101), 0, Mathf.Cos(shake * 83)) * shake * 1.6f;
            transform.position = center + offset + jitter;
            scenery.Scroll(center, HalfSize);
        }
    }
}
