using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 保持俯视方向并让镜头略微滞后于飞机
    /// </summary>
    public sealed class FlightCamera : MonoBehaviour
    {
        private const float MaxFollowStep = 1f / 120f; // 镜头阻尼计算的最大时间步长

        [SerializeField] private Camera view; // 正交相机
        [SerializeField] private Transform plane; // 跟随目标
        [SerializeField] private FlightScenery scenery; // 背景
        [SerializeField, Min(.01f)] private float smoothTime = .18f; // 跟随平滑时间
        [SerializeField, Min(0f)] private float maxLag = 2.8f; // 最大滞后距离
        [SerializeField, Min(.01f)] private float maxFollowSpeed = 35f; // 最大追赶速度

        [Header("首领战构图（从屏幕底部计算）")]
        [SerializeField, Range(.18f, .45f)] private float playerHeight = .20f; // 主机高度
        [SerializeField, Range(.55f, .75f)] private float bossHeight = .705f; // 钢铁巨鲸基准高度
        [SerializeField, Range(0, .3f)] private float patrolWidth = .25f; // 左右各自占屏幕宽度比例
        [SerializeField, Range(0, .05f)] private float patrolFloat = .03f; // 巡航起伏
        [SerializeField, Range(.1f, 5f)] private float approachTime = 1.2f; // 预警末段镜头过渡
        [SerializeField, Min(.1f)] private float summonTime = .8f; // 直接召唤时过渡
        [SerializeField, Min(.1f)] private float exitTime = 1f; // 恢复普通跟随
        [SerializeField, Min(.1f)] private float returnTime = 1.2f; // 特殊招式后回位

        private float framing; // 线性过渡进度
        private float framingSpeed; // 每秒进度变化量

        private float shake; // 震动时长
        private Vector3 center; // 地图中心
        private Vector3 velocity; // 跟随速度
        private Vector3 lastTarget; // 上一帧飞机位置
        private Vector3 offset; // 镜头偏移

        internal bool Preview { get; set; }
        internal float Thrust { get; set; }
        internal Vector3 Center { get; private set; }
        internal float ReturnTime => returnTime;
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
            framing = framingSpeed = 0;
            Center = center = Vector3.zero;
            velocity = Vector3.zero;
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
            Thrust = 0;
            framing = framingSpeed = 0;
            center = plane.position;
            lastTarget = center;
            velocity = Vector3.zero;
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
        /// 根据首领时间轴选择过渡速度 预警期间提前移动 直接召唤时从当前构图衔接
        /// </summary>
        internal void FrameBattle(FlightBoss boss, float time)
        {
            if (boss != null && boss.Active)
                framingSpeed = 1 / summonTime;
            else if (boss != null && boss.Incoming && boss.Arrival - time <= approachTime)
                framingSpeed = 1 / approachTime;
            else
                framingSpeed = -1 / exitTime;
        }

        /// <summary>
        /// 按屏幕比例换算巡航点 为首领血条和两侧翼尖保留空间
        /// </summary>
        internal Vector3 PatrolPoint(float x, float bob, float heightOffset, float halfWidth, float top)
        {
            Vector2 half = HalfSize;
            float travel = Mathf.Clamp(half.x * 2 * patrolWidth, 0, Mathf.Max(0, half.x - halfWidth - 1));
            // 按竖屏设计高度换算血条上移留出的空间
            float ceiling = .77f + FlightGame.BossHudLift / 1920f - top / (2 * half.y);
            float height = bossHeight + heightOffset;
            // 上方空间不足时压缩起伏幅度 保留连续浮动
            float low = Mathf.Min(height - patrolFloat, ceiling - Mathf.Min(.012f, patrolFloat));
            float high = Mathf.Min(height + patrolFloat, ceiling);
            float y = Mathf.Lerp(low, high, .5f + .5f * bob);
            return Center + new Vector3(x * travel, 0, (y - .5f) * 2 * half.y);
        }

        /// <summary>
        /// 在飞机移动后更新背景和镜头
        /// </summary>
        private void LateUpdate()
        {
            if (!Preview && Time.timeScale > 0 && Time.deltaTime > 0)
                Follow(Time.deltaTime);
        }

        /// <summary>
        /// 在滞后边界抵消继续拉开距离的相对速度 保留转弯的切向惯性
        /// </summary>
        private void SmoothFollow(float dt)
        {
            Vector3 target = plane.position;
            // 沿本帧飞行路径分步跟随 降低帧率对滞后距离的影响
            int steps = Mathf.CeilToInt(dt / MaxFollowStep);
            float step = dt / steps;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 point = Vector3.Lerp(lastTarget, target, (float)i / steps);
                center = Vector3.SmoothDamp(center, point, ref velocity, smoothTime, maxFollowSpeed, step);
            }

            Vector3 gap = target - center;
            if (gap.sqrMagnitude > maxLag * maxLag)
            {
                Vector3 direction = gap.normalized;
                center = target - direction * maxLag;
                Vector3 targetVelocity = (target - lastTarget) / dt;
                float outward = Vector3.Dot(targetVelocity - velocity, direction);
                if (outward > 0)
                    velocity += direction * outward;
            }
            lastTarget = target;
        }

        /// <summary>
        /// 在平滑中心上独立叠加受击震动 保持背景与导弹共用同一中心
        /// </summary>
        private void Follow(float dt)
        {
            view.orthographicSize = Mathf.Max(27f, 15f / view.aspect) * (1 + .05f * Thrust);
            if (dt > 0)
                SmoothFollow(dt);
            shake = Mathf.Max(0, shake - dt);
            Vector3 jitter = new Vector3(Mathf.Sin(shake * 101), 0, Mathf.Cos(shake * 83)) * shake * 1.6f;
            // 构图偏移独立于阻尼中心 避免被最大滞后距离截断或随飞机掉头
            framing = Mathf.Clamp01(framing + framingSpeed * dt);
            float shift = HalfSize.y * (1 - 2 * playerHeight) * Mathf.SmoothStep(0, 1, framing);
            Center = center + Vector3.forward * shift;
            transform.position = Center + offset + jitter;
            scenery.Scroll(Center, HalfSize);
        }
    }
}
