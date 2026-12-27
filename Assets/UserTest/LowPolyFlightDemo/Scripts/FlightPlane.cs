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
        private static readonly int Opacity = Shader.PropertyToID("_Opacity"); // 尾迹透明度
        private static readonly int Plume = Shader.PropertyToID("_Plume"); // 尾气亮芯强度
        private MaterialPropertyBlock trailProperties; // 两翼共用的绘制参数
        private MaterialPropertyBlock exhaustProperties; // 独立于导弹尾迹的尾气参数
        private Mesh quad; // 内置尾气绘制平面
        private Vector3 wing; // 机身空间右翼后缘
        private Vector3 outlet; // 机身空间右侧气流起点
        private float plumeWidth; // 尾气最大宽度
        private float plumeLength; // 尾气最大长度
        private float convergence; // 两侧气流向内收束的距离
        private float heading; // 航向
        private float trailTime; // 基础尾迹时长
        private float bank; // 侧倾角

        internal float Radius => radius;

        /// <summary>
        /// 复用尾迹材质并隔离主机的绘制参数
        /// </summary>
        private void Awake()
        {
            trailTime = left.time;
            trailProperties = new MaterialPropertyBlock();
            exhaustProperties = new MaterialPropertyBlock();
            quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        }

        /// <summary>
        /// 按各机身网格的翼尖后缘和发动机位置校准气流
        /// </summary>
        internal void Equip(FlightAircraft craft, int id)
        {
            airframe.sharedMesh = craft.Body;
            propeller.gameObject.SetActive(id == 0);
            wing = id switch
            {
                0 => new Vector3(3.67f, .12f, -.09f), // 小红翼
                1 => new Vector3(3.71f, .04f, -1.88f), // 蓝色闪电
                2 => new Vector3(3.92f, 0, -.18f), // 重装巨熊
                3 => new Vector3(3.73f, 0, -1.83f), // 暗夜幽灵
                4 => new Vector3(3.71f, .04f, -.94f), // 烈焰雄鹰
                5 => new Vector3(3.95f, 0, -.81f), // 天空指挥官
                _ => new Vector3(3.16f, -.1f, -.12f)
            };

            // 螺旋桨气流沿机身收束  双发机从翼下排气  其余机型共用机尾双喷口
            if (id == 0)
                SetExhaust(new Vector3(1.03f, -.08f, -.28f), .76f, 5.8f, .55f, .28f);
            else if (id == 2)
                SetExhaust(new Vector3(1.95f, .13f, -.65f), .88f, 4.8f, 0, .68f);
            else
                SetExhaust(new Vector3(.36f, -.04f, -3f), .68f, 5.2f, 0, 1);
        }

        /// <summary>
        /// 缓存当前推进结构的尾气形状和亮芯强度
        /// </summary>
        private void SetExhaust(Vector3 origin, float width, float length, float inward, float core)
        {
            outlet = origin;
            plumeWidth = width;
            plumeLength = length;
            convergence = inward;
            exhaustProperties.SetFloat(Plume, core);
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
            UpdateTrails(0);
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
            propeller.Rotate(0, 0, 1490f * dt, Space.Self);
            float dodge = .24f * Mathf.SmoothStep(0, 1, run.DodgeTimeLeft / .2f);
            UpdateTrails(Mathf.Max(dodge, run.Gear.Thrust));
            bool visible = run.Immunity <= 0 || Mathf.Repeat(run.Immunity, .2f) < .14f;
            if (model.gameObject.activeSelf != visible)
                model.gameObject.SetActive(visible);
        }

        /// <summary>
        /// 翼尖随侧倾旋转  仅移动发射点以保留已飞过的弧线
        /// </summary>
        private void UpdateTrails(float power)
        {
            Quaternion tilt = model.localRotation;
            left.transform.localPosition = tilt * new Vector3(-wing.x, wing.y, wing.z);
            right.transform.localPosition = tilt * wing;
            float turn = Mathf.Abs(bank) / 39f;
            left.widthMultiplier = right.widthMultiplier = .09f + .045f * turn + .09f * power;
            left.time = right.time = trailTime * (.46f + .36f * power);
            trailProperties.SetFloat(Opacity, Mathf.Min(1, .56f + .12f * turn + .42f * power));
            left.SetPropertyBlock(trailProperties);
            right.SetPropertyBlock(trailProperties);
        }

        /// <summary>
        /// 在机身局部平面上绘制两股尾气  以战斗时钟驱动轻微脉动
        /// </summary>
        internal void DrawExhaust(float thrust, float remaining)
        {
            if (thrust <= 0 || !gameObject.activeInHierarchy)
                return;

            float length = plumeLength * thrust * (1 + .045f * Mathf.Sin(remaining * 38));
            float width = plumeWidth * Mathf.Lerp(.55f, 1, thrust);
            exhaustProperties.SetFloat(Opacity, thrust);
            RenderParams draw = new(left.sharedMaterial) { matProps = exhaustProperties, layer = gameObject.layer };
            Matrix4x4 pose = model.localToWorldMatrix;
            for (int side = -1; side <= 1; side += 2)
            {
                float inward = side * convergence * thrust;
                Vector3 center = new(side * outlet.x - inward * .5f, outlet.y, outlet.z - length * .5f);
                Matrix4x4 local = Matrix4x4.TRS(center, Quaternion.Euler(90, 0, 0), new Vector3(width, length, 1));
                // 平面上边固定在出口  只将下边移向机身中线
                local.m01 = inward;
                Graphics.RenderMesh(draw, quad, 0, pose * local);
            }
        }
    }
}
