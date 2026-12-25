using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 在水平面转向并独立控制机身侧倾与翼尖气流
    /// </summary>
    public sealed class FlightPlane : MonoBehaviour
    {
        [SerializeField] private Transform model; // 机身
        [SerializeField] private Transform propeller; // 螺旋桨
        [SerializeField] private TrailRenderer left; // 左翼尾迹
        [SerializeField] private TrailRenderer right; // 右翼尾迹
        [SerializeField, Min(.1f)] private float radius = 1.32f; // 机身碰撞半径

        [SerializeField] private MeshFilter airframe; // 可换装机身
        private Vector3 port; // 左翼尾迹初始位置
        private Vector3 starboard; // 右翼尾迹初始位置
        private float heading; // 航向
        private float trailTime; // 基础尾迹时长
        private float bank; // 侧倾角

        internal float Radius => radius;

        /// <summary>
        /// 缓存尾迹在水平机翼上的位置
        /// </summary>
        private void Awake()
        {
            port = left.transform.localPosition;
            trailTime = left.time;
            starboard = right.transform.localPosition;
        }

        /// <summary>
        /// 切换机体外观并隐藏不适用的螺旋桨
        /// </summary>
        internal void Equip(FlightAircraft craft, int id)
        {
            airframe.sharedMesh = craft.Body;
            propeller.gameObject.SetActive(id == 0);
        }

        /// <summary>
        /// 在机库预览并向开局姿态过渡
        /// </summary>
        internal void Display(float angle, float blend, bool inHangar)
        {
            gameObject.SetActive(true);
            model.gameObject.SetActive(true);
            left.emitting = right.emitting = false;
            // 三角翼旋转时翼尖会扫过较大区域，为下方参数面板留出空间。
            float center = inHangar ? 12.65f : 3.85f;
            float scale = inHangar ? 1.42f : propeller.gameObject.activeSelf ? 2.42f : 2.02f;
            Vector3 pos = new Vector3(0, 0, center + .2f * Mathf.Sin(Time.unscaledTime * 2));
            transform.position = Vector3.Lerp(pos, Vector3.zero, blend);
            transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(angle, -24, blend), 0);
            transform.localScale = Vector3.one * Mathf.Lerp(scale, 1, blend);
            model.localRotation = Quaternion.Euler(-30 * (1 - blend), 0, -12 * (1 - blend));
            propeller.Rotate(0, 0, 580 * Time.unscaledDeltaTime);
        }

        /// <summary>
        /// 重置飞行状态与世界空间尾迹
        /// </summary>
        internal void ResetFlight()
        {
            transform.localScale = Vector3.one;
            left.emitting = right.emitting = true;
            heading = -24f;
            bank = 0;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, heading, 0));
            model.localRotation = Quaternion.identity;
            left.transform.localPosition = port;
            right.transform.localPosition = starboard;
            gameObject.SetActive(true);
            model.gameObject.SetActive(true);
            left.Clear();
            right.Clear();
        }

        /// <summary>
        /// 朝输入方向转弯 松开后保留航向
        /// </summary>
        internal void Fly(Vector2 input, FlightSkillController run, float dt)
        {
            float rate = run.Turning;
            float previous = heading;
            if (input.sqrMagnitude > .01f)
            {
                float desired = Mathf.Atan2(input.x, input.y) * Mathf.Rad2Deg;
                heading = Mathf.MoveTowardsAngle(heading, desired, rate * dt);
            }

            float turn = Mathf.DeltaAngle(previous, heading) / Mathf.Max(.001f, rate * dt);
            bank = Mathf.Lerp(bank, -turn * 39f, 1f - Mathf.Exp(-8f * dt));
            transform.rotation = Quaternion.Euler(0, heading, 0);
            transform.position += transform.forward * (run.Speed * dt);
            model.localRotation = Quaternion.Euler(0, 0, bank);
            left.transform.localPosition = model.localRotation * port;
            right.transform.localPosition = model.localRotation * starboard;
            propeller.Rotate(0, 0, 1490f * dt, Space.Self);
            left.widthMultiplier = right.widthMultiplier = (.105f + Mathf.Abs(bank) * .004f) * (1 + run.Gear.Thrust * .9f);
            left.time = right.time = trailTime * (1 + run.Gear.Thrust);
            bool visible = run.Immunity <= 0 || Mathf.Repeat(run.Immunity, .2f) < .14f;
            if (model.gameObject.activeSelf != visible)
                model.gameObject.SetActive(visible);
        }
    }
}
