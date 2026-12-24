using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 根据转向加速度推进单鸟并驱动飞行姿态
    /// </summary>
    public sealed class BirdAgent : MonoBehaviour
    {
        [SerializeField] private Transform leftWing; // 左翼根部
        [SerializeField] private Transform rightWing; // 右翼根部
        [SerializeField, Range(1f, 6f)] private float flapRate = 3.2f; // 基础扇翅频率
        [SerializeField, Range(5f, 65f)] private float flapAngle = 38f; // 最大扇翅角度

        private float phase; // 个体相位
        private float frequency; // 个体频率
        private float roll; // 侧倾角度
        private float radius; // 感知范围
        internal Vector3 Velocity { get; private set; }
        internal Vector3 Avoidance { get; set; }
        internal float Variation { get; private set; }

        /// <summary>
        /// 设置初始速度并错开每只鸟的振翅周期
        /// </summary>
        internal void Initialize(Vector3 velocity, float variation, float offset)
        {
            Velocity = velocity;
            Variation = variation;
            phase = offset;
            frequency = flapRate * (1f + variation * .12f) * Mathf.PI * 2f;
            transform.rotation = Quaternion.LookRotation(velocity);
        }

        /// <summary>
        /// 限制加速度和角速度并根据实际转弯方向侧倾
        /// </summary>
        internal void Fly(Vector3 acceleration, BirdSteering rules, float dt)
        {
            radius = rules.Perception;
            Vector3 previous = Velocity.normalized;
            Vector3 desired = Velocity + Vector3.ClampMagnitude(acceleration, rules.Acceleration) * dt;
            float speed = Mathf.Clamp(desired.magnitude, rules.MinSpeed, rules.MaxSpeed);
            Vector3 forward = Vector3.RotateTowards(previous, desired.normalized,
                rules.TurnRate * Mathf.Deg2Rad * dt, 0f);
            Velocity = forward * speed;
            float turn = Vector3.Cross(previous, forward).y / dt;
            roll = Mathf.Lerp(roll, Mathf.Clamp(-turn * 29f, -48f, 48f), 1f - Mathf.Exp(-6f * dt));
            Quaternion rotation = Quaternion.LookRotation(forward) * Quaternion.AngleAxis(roll, Vector3.forward);
            transform.SetPositionAndRotation(transform.position + Velocity * dt, rotation);

            phase = Mathf.Repeat(phase + frequency * dt, 2f * Mathf.PI);
            float angle = Mathf.Sin(phase) * flapAngle + 6f;
            leftWing.localRotation = Quaternion.AngleAxis(-angle, Vector3.forward);
            rightWing.localRotation = Quaternion.AngleAxis(angle, Vector3.forward);
        }

        /// <summary>
        /// 标出选中小鸟的感知范围和当前避障方向
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, radius);
            Gizmos.color = Color.red;
            Gizmos.DrawRay(transform.position, Avoidance * 4f);
        }
    }
}
