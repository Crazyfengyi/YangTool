using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 限制导弹转向速度 保持可闪避的追踪轨迹
    /// </summary>
    public sealed class FlightMissile : MonoBehaviour
    {
        private const float DisruptDuration = 2f; // 普通敌弹失去制导的秒数

        [SerializeField] private TrailRenderer smoke; // 尾烟
        [SerializeField] private Transform flame; // 尾焰
        [SerializeField, Min(1)] private float speed = 16f; // 飞行速度
        [SerializeField, Min(1)] private float turnRate = 85f; // 转向速度
        [SerializeField, Min(.1f)] private float lifetime = 10f; // 燃料时长
        [SerializeField, Min(.1f)] private float radius = .49f; // 碰撞半径

        private MeshFilter body; // 同节点弹体
        private MeshFilter jet; // 尾焰网格
        private Mesh normalJet; // 原始尾焰
        private Mesh blueJet; // 共享干扰尾焰
        private Mesh normal; // 预制体原有模型
        private Mesh model; // 本次发射的外观
        private FlightMissileArt art; // 对象池共享模型
        private float velocity; // 当前巡航速度
        private float steering; // 当前转速
        private float age; // 飞行时长
        private float charge; // 分裂或冲刺蓄力
        private float boost; // 保持直线的冲刺时长
        private float nextBoost; // 下次蓄力时刻
        private float flash; // 受击闪光
        private float fuel; // 剩余燃料
        private float heading; // 当前航向
        private float previousDistance; // 上一步与飞机的距离
        private float closestDistance; // 本次接近的最短距离
        private Vector3 closestPoint; // 擦身时导弹所在位置
        private bool dodgeAwarded; // 本枚导弹已发放躲避奖励
        private bool ignorePass; // 无敌期间的接近不参与结算

        internal FlightThreat Type { get; private set; }
        internal int Health { get; private set; }
        internal int MaxHealth { get; private set; }
        internal int Serial { get; private set; }
        internal float Radius { get; private set; }
        internal bool Charging => charge > 0;
        internal bool Splitting => Type == FlightThreat.Carrier && charge == 0;
        internal bool Boosting => boost > 0;
        internal bool Active => gameObject.activeSelf;
        internal bool Armed { get; set; }
        internal float Disruption { get; private set; }

        /// <summary>
        /// 复用蛇形追踪弹的寻敌和回收逻辑呈现攻击机
        /// </summary>
        internal void DeployDrone(Mesh drone) => body.sharedMesh = model = drone;

        /// <summary>
        /// 预热时保留普通弹的预制体外观
        /// </summary>
        internal void Prepare(FlightMissileArt shared)
        {
            art = shared;
            body = GetComponent<MeshFilter>();
            normal = body.sharedMesh;
            jet = flame.GetComponent<MeshFilter>();
            normalJet = jet.sharedMesh;
            blueJet = art.BlueJet(normalJet);
        }

        /// <summary>
        /// 电磁干扰期间锁定航向与油门 精英弹持续时间减半
        /// </summary>
        internal void Disrupt()
        {
            Disruption = Type == FlightThreat.Elite ? DisruptDuration * .5f : DisruptDuration;
            jet.sharedMesh = blueJet;
        }

        /// <summary>
        /// 扣除耐久并返回本次是否击毁
        /// </summary>
        internal bool Damage(int amount)
        {
            Health = Mathf.Max(0, Health - amount);
            flash = .09f;
            if (Health > 0)
                body.sharedMesh = art.White(Type);
            return Health == 0;
        }

        /// <summary>
        /// 从预警方向进入并清除上次发射的轨迹
        /// </summary>
        internal void Launch(Vector3 origin, Vector3 target, FlightThreat type, int level, float spread = 0, Vector3 direction = default)
        {
            Type = type;
            Disruption = 0;
            jet.sharedMesh = normalJet;
            Armed = true;
            Serial++;
            FlightWarhead stats = FlightDifficulty.Stats(type);
            bool basic = type == FlightThreat.Normal;
            int steps = Mathf.Min(level, 8);
            velocity = (basic ? speed : stats.Speed) * (1 + steps * .03f);
            steering = (basic ? turnRate : stats.Turn) * (1 + steps * .02f);
            Radius = basic ? radius : stats.Radius;
            Health = MaxHealth = FlightDifficulty.Life(type, level);
            model = basic ? normal : art.Model(type);
            body.sharedMesh = model;
            transform.localScale = Vector3.one * FlightMissileArt.Scale(type);
            charge = -1;
            nextBoost = 4;
            age = boost = flash = 0;
            fuel = type == FlightThreat.Fragment ? 4 : lifetime;
            previousDistance = Vector3.Distance(origin, target);
            closestDistance = float.PositiveInfinity;
            dodgeAwarded = false;
            ignorePass = false;
            Vector3 aim = direction == Vector3.zero ? target - origin : direction;
            Quaternion rotation = aim.sqrMagnitude < .001f ? Quaternion.identity : Quaternion.LookRotation(aim);
            transform.SetPositionAndRotation(origin, rotation * Quaternion.Euler(0, spread, 0));
            heading = transform.eulerAngles.y;
            gameObject.SetActive(true);
            smoke.Clear();
        }

        /// <summary>
        /// 记录擦身位置并在导弹确实远离后发放一次奖励
        /// </summary>
        internal bool TryDodge(Vector3 target, float range, float separation, bool eligible, out Vector3 point)
        {
            point = default;
            if (dodgeAwarded)
                return false;

            float distance = Vector3.Distance(transform.position, target);
            bool approaching = distance < previousDistance;
            previousDistance = distance;
            if (!eligible && (distance <= range || closestDistance <= range))
            {
                ignorePass = true;
                closestDistance = float.PositiveInfinity;
            }

            if (ignorePass)
            {
                ignorePass = distance <= range;
                return false;
            }

            if (approaching && distance <= range && distance < closestDistance)
            {
                closestDistance = distance;
                closestPoint = transform.position;
            }

            if (distance < closestDistance + separation)
                return false;

            dodgeAwarded = true;
            point = closestPoint;
            return true;
        }

        /// <summary>
        /// 干扰使用战斗时间 减速只影响导弹自身的运动和燃料
        /// </summary>
        internal void Chase(Vector3 target, float dt, float agility, float speedScale)
        {
            float flightTime = dt * speedScale;
            fuel -= flightTime;
            if (fuel <= 0)
            {
                gameObject.SetActive(false);
                return;
            }

            if (Disruption > 0)
            {
                Disruption = Mathf.Max(0, Disruption - dt);
                if (Disruption <= .00001f)
                {
                    Disruption = 0;
                    jet.sharedMesh = normalJet;
                }
            }
            else
                Guide(target, flightTime, agility);

            flash -= flightTime;
            float throttle = Charging ? .18f : Boosting ? 1.8f : 1;
            transform.position += transform.forward * (velocity * throttle * flightTime);
            flame.localScale = new Vector3(1, 1, throttle * (1 + .2f * Mathf.Sin(fuel * 42f)));
            bool blink = flash > 0 || Charging && Mathf.Repeat(charge, .18f) < .075f;
            Mesh current = blink ? art.White(Type) : model;
            if (body.sharedMesh != current)
                body.sharedMesh = current;
        }

        /// <summary>
        /// 按当前目标恢复有限转向并继续蓄力与冲刺
        /// </summary>
        private void Guide(Vector3 target, float dt, float agility)
        {
            age += dt;
            boost = Mathf.Max(0, boost - dt);
            Vector3 offset = target - transform.position;
            if (!Boosting && !(Type == FlightThreat.Fragment && age < .42f))
            {
                float desired = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
                heading = Mathf.MoveTowardsAngle(heading, desired, steering * agility * dt);
                transform.rotation = Quaternion.Euler(0, heading, 0);
            }
            if (Charging)
            {
                charge = Mathf.Max(0, charge - dt);
                if (!Charging && Type == FlightThreat.Elite)
                    boost = .75f;
            }
            else if (Type == FlightThreat.Carrier && charge < 0 && offset.sqrMagnitude <= 64)
                charge = .6f;
            else if (Type == FlightThreat.Elite && age >= nextBoost)
            {
                nextBoost += 4;
                charge = .8f;
            }
        }
    }
}
