using System.Collections.Generic;
using UnityEngine;

namespace YangTools.Ultrahand.Demo
{
    /// <summary>
    /// 保存接点图并将连接映射到 Unity 刚体与关节
    /// </summary>
    public sealed class UltrahandAssembly : MonoBehaviour
    {
        internal enum Mode { Joint, Merge, Breakable }

        private const int PartLimit = 21; // 单个装配体的零件上限
        private const float BreakForce = 240f; // 断裂拉力
        private const float BreakTorque = 180f; // 断裂扭矩

        [SerializeField] private UltrahandPart[] partPrefabs; // 按按键顺序排列的零件
        [SerializeField] private Transform liveRoot; // 运行中装配体所属节点
        private readonly List<UltrahandPart> parts = new(); // 场地零件
        private readonly List<Link> links = new(); // 逻辑接点
        private readonly List<Rigidbody> bodies = new(); // 当前物理刚体
        private readonly List<UltrahandPart> group = new(); // 连通查询缓存
        private int iterations = 4; // 位置求解次数

        internal Mode CurrentMode { get; private set; }
        internal int LinkCount => links.Count;
        internal int Revision { get; private set; }

        /// <summary>
        /// 保存零件局部接点和当前关节
        /// </summary>
        private sealed class Link
        {
            internal UltrahandPart A; // 起点零件
            internal UltrahandPart B; // 终点零件
            internal Vector3 LocalAnchor; // 起点零件局部锚点
            internal bool Axle; // 是否保留轮轴转动
            internal Joint Joint; // 当前物理约束
        }

        /// <summary>
        /// 保存重建前的运动状态
        /// </summary>
        private readonly struct Motion
        {
            internal readonly Vector3 Velocity; // 该位置点速度
            internal readonly Vector3 Angular; // 原刚体角速度

            internal Motion(UltrahandPart part)
            {
                Velocity = part.Body.GetPointVelocity(part.Shape.bounds.center);
                Angular = part.Body.angularVelocity;
            }
        }

        /// <summary>
        /// 生成指定类型的独立零件
        /// </summary>
        internal UltrahandPart Spawn(UltrahandPart.Kind kind, Vector3 position, Quaternion rotation)
        {
            UltrahandPart part = Instantiate(partPrefabs[(int)kind], position, rotation, liveRoot);
            part.name = partPrefabs[(int)kind].name;
            parts.Add(part);
            group.Clear();
            group.Add(part);
            CreateBody(group, null);
            return part;
        }

        /// <summary>
        /// 广度遍历零件的连通分量
        /// </summary>
        internal void Collect(UltrahandPart start, List<UltrahandPart> result, bool fixedOnly = false)
        {
            result.Clear();
            if (!start)
                return;

            result.Add(start);
            for (int i = 0; i < result.Count; i++)
            {
                foreach (Link link in links)
                {
                    if (fixedOnly && link.Axle)
                        continue;

                    UltrahandPart other = link.A == result[i] ? link.B : link.B == result[i] ? link.A : null;
                    if (other && !result.Contains(other))
                        result.Add(other);
                }
            }
        }

        /// <summary>
        /// 检查另一侧可以加入当前装配体
        /// </summary>
        internal bool CanConnect(List<UltrahandPart> held, UltrahandPart a, UltrahandPart b)
        {
            if (!b || a == b || held.Contains(b) || held.Count >= PartLimit)
                return false;

            if (!HasFreeAxle(a) || !HasFreeAxle(b))
                return false;

            Collect(b, group);
            return held.Count + group.Count <= PartLimit;
        }

        /// <summary>
        /// 每个动力轮只允许一个机械连接
        /// </summary>
        private bool HasFreeAxle(UltrahandPart part)
        {
            if (part.Type != UltrahandPart.Kind.Wheel)
                return true;

            foreach (Link link in links)
                if (link.A == part || link.B == part)
                    return false;

            return true;
        }

        /// <summary>
        /// 写入接点并重建需要合并的刚体
        /// </summary>
        internal bool Connect(UltrahandPart a, UltrahandPart b, Vector3 anchor)
        {
            List<UltrahandPart> connected = new();
            Collect(a, connected);
            if (!CanConnect(connected, a, b))
                return false;

            if (b.Type == UltrahandPart.Kind.Wheel)
                (a, b) = (b, a);

            bool axle = a.Type == UltrahandPart.Kind.Wheel;
            Link link = new()
            {
                A = a,
                B = b,
                Axle = axle,
                LocalAnchor = a.transform.InverseTransformPoint(axle ? a.transform.position : anchor)
            };
            links.Add(link);
            if (CurrentMode == Mode.Merge && !axle)
                RebuildBodies();
            else
                RealizeLink(link);
            Revision++;
            return true;
        }

        /// <summary>
        /// 拆除当前零件直接相连的接点
        /// </summary>
        internal int Detach(UltrahandPart part)
        {
            int removed = links.RemoveAll(link => link.A == part || link.B == part);
            if (removed == 0)
                return 0;

            RebuildBodies();
            Revision++;
            return removed;
        }

        /// <summary>
        /// 保留零件和接点并切换物理方案
        /// </summary>
        internal void SetMode(Mode mode)
        {
            if (CurrentMode == mode)
                return;

            RemoveBrokenLinks();
            CurrentMode = mode;
            RebuildBodies();
            Revision++;
        }

        /// <summary>
        /// 同步活动刚体和后续零件的位置求解次数
        /// </summary>
        internal void SetIterations(int value)
        {
            iterations = Mathf.Clamp(value, 1, 16);
            foreach (Rigidbody body in bodies)
                body.solverIterations = iterations;
        }

        /// <summary>
        /// 对一个装配体统一切换可用动力
        /// </summary>
        internal bool TogglePower(UltrahandPart part)
        {
            Collect(part, group);
            bool hasPower = false;
            bool turnOn = false;
            foreach (UltrahandPart item in group)
            {
                hasPower |= item.CanPower;
                turnOn |= item.CanPower && !item.Powered;
            }

            foreach (UltrahandPart item in group)
                item.Powered = turnOn && item.CanPower;
            return hasPower;
        }

        /// <summary>
        /// 清理断裂接点并向物理引擎提交动力
        /// </summary>
        private void FixedUpdate()
        {
            RemoveBrokenLinks();
            foreach (UltrahandPart part in parts)
                part.ApplyPower(Time.fixedDeltaTime);

            foreach (Link link in links)
            {
                if (link.Joint is HingeJoint hinge)
                    hinge.useMotor = link.A.Powered || link.B.Type == UltrahandPart.Kind.Wheel && link.B.Powered;
            }
        }

        /// <summary>
        /// 清除物理引擎已销毁的断裂关节
        /// </summary>
        private void RemoveBrokenLinks()
        {
            if (CurrentMode == Mode.Breakable && links.RemoveAll(link => !link.Joint) > 0)
                Revision++;
        }

        /// <summary>
        /// 清空本次试玩创建的零件
        /// </summary>
        internal void Clear()
        {
            foreach (Rigidbody body in bodies)
            {
                body.gameObject.SetActive(false);
                Destroy(body.gameObject);
            }

            bodies.Clear();
            parts.Clear();
            links.Clear();
            Revision++;
        }

        #region 物理映射

        /// <summary>
        /// 保存运动状态后重建零件的刚体归属
        /// </summary>
        private void RebuildBodies()
        {
            Dictionary<UltrahandPart, Motion> motions = new(parts.Count);
            Rigidbody[] previousBodies = bodies.ToArray();
            bodies.Clear();

            foreach (UltrahandPart part in parts)
            {
                motions.Add(part, new Motion(part));
                part.transform.SetParent(liveRoot, true);
                part.Body = null;
            }

            foreach (Rigidbody old in previousBodies)
            {
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }

            foreach (UltrahandPart part in parts)
            {
                if (part.Body)
                    continue;

                if (CurrentMode == Mode.Merge)
                    Collect(part, group, true);
                else
                {
                    group.Clear();
                    group.Add(part);
                }

                CreateBody(group, motions);
            }

            foreach (Link link in links)
                RealizeLink(link);
            Physics.SyncTransforms();
        }

        /// <summary>
        /// 建立单零件或复合碰撞体的刚体
        /// </summary>
        private void CreateBody(List<UltrahandPart> members, Dictionary<UltrahandPart, Motion> motions)
        {
            Transform first = members[0].transform;
            GameObject root = new("Body / " + first.name);
            root.transform.SetParent(liveRoot, false);
            root.transform.SetPositionAndRotation(first.position, first.rotation);

            float mass = 0f;
            Vector3 center = Vector3.zero;
            Vector3 velocity = Vector3.zero;
            Vector3 angular = Vector3.zero;
            foreach (UltrahandPart part in members)
            {
                Vector3 localCenter = part.Shape switch
                {
                    BoxCollider box => box.center,
                    SphereCollider sphere => sphere.center,
                    CapsuleCollider capsule => capsule.center,
                    _ => Vector3.zero
                };
                mass += part.Mass;
                center += part.transform.TransformPoint(localCenter) * part.Mass;
                if (motions != null)
                {
                    Motion motion = motions[part];
                    velocity += motion.Velocity * part.Mass;
                    angular += motion.Angular * part.Mass;
                }

                part.transform.SetParent(root.transform, true);
            }

            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = mass;
            body.centerOfMass = root.transform.InverseTransformPoint(center / mass);
            body.ResetInertiaTensor();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.solverIterations = iterations;
            body.maxAngularVelocity = 20f;
            body.linearVelocity = velocity / mass;
            body.angularVelocity = angular / mass;
            bodies.Add(body);
            foreach (UltrahandPart item in members)
                item.Body = body;
        }

        /// <summary>
        /// 将一个逻辑接点映射为固定关节或动力轮轴
        /// </summary>
        private void RealizeLink(Link link)
        {
            Rigidbody a = link.A.Body;
            Rigidbody b = link.B.Body;
            link.Joint = null;
            if (a == b)
                return;

            if (link.Axle)
            {
                HingeJoint hinge = a.gameObject.AddComponent<HingeJoint>();
                hinge.axis = a.transform.InverseTransformDirection(link.A.transform.right);
                hinge.motor = new JointMotor { force = 45f, targetVelocity = 450f };
                link.Joint = hinge;
            }
            else
                link.Joint = a.gameObject.AddComponent<FixedJoint>();

            Vector3 anchor = link.A.transform.TransformPoint(link.LocalAnchor);
            Joint joint = link.Joint;
            joint.connectedBody = b;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = a.transform.InverseTransformPoint(anchor);
            joint.connectedAnchor = b.transform.InverseTransformPoint(anchor);
            joint.enableCollision = false;
            if (CurrentMode == Mode.Breakable)
            {
                joint.breakForce = BreakForce;
                joint.breakTorque = BreakTorque;
            }
        }

        #endregion
    }
}
