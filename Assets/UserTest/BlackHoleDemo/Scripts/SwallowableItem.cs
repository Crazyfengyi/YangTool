using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 标记可吞噬物品的收集类别
    /// </summary>
    public enum FoodKind { Fruit, Donut, Melon }

    /// <summary>
    /// 管理单件食物的物理状态和回合重置
    /// </summary>
    public sealed class SwallowableItem : MonoBehaviour
    {
        [SerializeField] private Rigidbody body; // 物品刚体
        [SerializeField] private Collider shape; // 物品碰撞体
        [SerializeField] private FoodKind kind; // 收集类型
        [SerializeField] private float radius; // 水平半径
        private Vector3 origin; // 初始位置
        private Quaternion orientation; // 初始角度

        internal FoodKind Kind => kind;
        internal float Radius => radius;
        internal Vector3 Position => body.position;
        internal Vector3 Origin => origin;
        internal bool InPlay => gameObject.activeSelf;
        internal int Slice { get; private set; }
        internal Color FragmentColor { get; private set; }

        /// <summary>
        /// 记录关卡初始姿态
        /// </summary>
        internal void Prepare(Color color, int slice, Vector3 position, Quaternion rotation)
        {
            Slice = slice;
            FragmentColor = color;
            origin = position;
            orientation = rotation;
        }

        /// <summary>
        /// 恢复初始位置并清除上回合的动量
        /// </summary>
        internal void ResetItem(bool stacked)
        {
            gameObject.SetActive(true);
            body.isKinematic = false;
            body.detectCollisions = true;
            // 本帧切回运动学模式时刚体位置不会自动同步到显示节点
            transform.SetPositionAndRotation(origin, orientation);
            body.position = origin;
            body.rotation = orientation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            if (stacked) body.isKinematic = true;
            else body.Sleep();
        }

        /// <summary>
        /// 塔底失去支撑时恢复各层刚体模拟
        /// </summary>
        internal void Release()
        {
            body.isKinematic = false;
            body.WakeUp();
        }

        /// <summary>
        /// 以碰撞体表面计算冲击距离
        /// </summary>
        internal float DistanceTo(Vector3 point)
        {
            return Vector3.Distance(shape.ClosestPoint(point), point);
        }

        /// <summary>
        /// 从场地移除已摧毁的物品并保留重玩时复用的实例
        /// </summary>
        internal void Shatter()
        {
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 按距离衰减水平冲击与上抛速度
        /// </summary>
        internal void Kick(Vector3 point, float strength)
        {
            Vector3 away = body.position - point;
            away.y = 0;
            body.AddForce((away.normalized * 4.6f + Vector3.up * 5.4f) * strength, ForceMode.VelocityChange);
            body.AddTorque(Random.insideUnitSphere * (12f * strength), ForceMode.VelocityChange);
        }

        /// <summary>
        /// 唤醒洞沿附近的物品并在完全落下时回收
        /// </summary>
        internal bool Step(Vector3 center, float opening)
        {
            if (body.isKinematic) return false;
            Vector3 p = body.position;
            float distance = new Vector2(p.x - center.x, p.z - center.z).magnitude;
            if (distance < opening + radius + .09f && body.IsSleeping()) body.WakeUp();

            // 已经跌过洞沿的物品解除接触 避免移动中的后沿将其弹回
            if (p.y < 0f && body.detectCollisions && p.y < -shape.bounds.extents.y * .45f)
            {
                // 防止高速碰撞使大件穿过细薄的地面
                if (radius > opening || distance > opening + radius)
                {
                    p.y = shape.bounds.extents.y;
                    body.position = p;
                    body.linearVelocity = Vector3.zero;
                    return false;
                }
                body.detectCollisions = false;
            }
            if (p.y > -radius - .06f) return false;

            gameObject.SetActive(false);
            return true;
        }

        /// <summary>
        /// 结算时冻结剩余物品
        /// </summary>
        internal void Freeze()
        {
            body.isKinematic = true;
        }
    }
}
