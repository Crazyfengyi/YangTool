using UnityEngine;

namespace YangTools.Ultrahand.Demo
{
    /// <summary>
    /// 保存零件形状和局部动力配置
    /// </summary>
    public sealed class UltrahandPart : MonoBehaviour
    {
        internal enum Kind { Plank, Board, Log, Crate, Wheel, Fan, Rocket, Balloon, Boulder, Pilot }

        private const float RocketBurnTime = 3.5f; // 火箭累计点火时长
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"); // URP 颜色
        private static readonly int LegacyColor = Shader.PropertyToID("_Color"); // 内置管线颜色

        [SerializeField] private Kind kind; // 零件类型
        [SerializeField] private Collider shape; // 参与吸附和碰撞的形状
        [SerializeField] private Renderer shell; // 提示选中状态的外壳
        [SerializeField, Min(0.1f)] private float mass = 1f; // 零件质量
        [SerializeField, Min(0f)] private float force; // 推力或升力
        [SerializeField] private Transform rotor; // 风扇叶片
        private MaterialPropertyBlock colors; // 高亮属性覆盖
        private float fuel = RocketBurnTime; // 剩余点火时长

        internal Kind Type => kind;
        internal Collider Shape => shape;
        internal Rigidbody Body { get; set; }
        internal float Mass => mass;
        internal bool Powered { get; set; }
        internal bool CanPower => kind is Kind.Wheel or Kind.Fan or Kind.Balloon ||
                                  kind == Kind.Rocket && fuel > 0f;

        /// <summary>
        /// 对当前所属刚体的安装位置施力
        /// </summary>
        internal void ApplyPower(float dt)
        {
            if (!Powered || !Body)
                return;

            Vector3 direction;
            switch (kind)
            {
                case Kind.Fan:
                    direction = transform.forward;
                    if (rotor)
                        rotor.Rotate(0f, 0f, 900f * dt, Space.Self);
                    break;
                case Kind.Balloon:
                    direction = Vector3.up;
                    break;
                case Kind.Rocket:
                    dt = Mathf.Min(dt, fuel);
                    fuel -= dt;
                    Powered = fuel > 0f;
                    if (dt <= 0f)
                        return;
                    Body.AddForceAtPosition(transform.up * (force * dt / Time.fixedDeltaTime), transform.position);
                    return;
                default:
                    return;
            }

            Body.AddForceAtPosition(direction * force, transform.position);
        }

        /// <summary>
        /// 通过属性块显示抓取和粘接反馈
        /// </summary>
        internal void SetHighlight(Color? color)
        {
            if (!color.HasValue)
            {
                shell.SetPropertyBlock(null);
                return;
            }

            colors ??= new MaterialPropertyBlock();
            colors.SetColor(BaseColor, color.Value);
            colors.SetColor(LegacyColor, color.Value);
            shell.SetPropertyBlock(colors);
        }
    }
}
