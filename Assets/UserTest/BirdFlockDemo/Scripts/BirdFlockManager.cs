using System.Collections.Generic;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 生成鸟群并使用三维网格统一模拟各个个体
    /// </summary>
    public sealed class BirdFlockManager : MonoBehaviour
    {
        private const float StartPhase = -.92f; // 从河流上方起飞

        [SerializeField] private BirdAgent birdPrefab; // 单鸟预制体
        [SerializeField, Min(1)] private int count = 100; // 初始数量
        [SerializeField] private Vector3 size = new Vector3(60f, 20f, 60f); // 飞行区域
        [SerializeField] private CapsuleCollider[] obstacles = System.Array.Empty<CapsuleCollider>(); // 静态直立岩柱
        [SerializeField] private BirdSteering rules = new BirdSteering(); // 群体行为参数

        private BirdAgent[] birds; // 单鸟实例
        private Vector3[] positions; // 本步开始时的位置
        private BirdSteering.Neighbors[] neighbors; // 邻域统计
        private Dictionary<Vector3Int, int> grid; // 每个网格的链表头
        private int[] next; // 同格下一只鸟
        private Bounds[] pillars; // 岩柱包围盒
        private Bounds flight; // 留出树冠和边界缓冲的飞行空间
        private Vector3 goal; // 移动引导点
        private float phase = StartPhase; // 巡游轨迹参数

        internal Vector3 Center { get; private set; }
        internal float Spread { get; private set; }

        /// <summary>
        /// 缓存障碍信息并在巡游起点周围分散生成鸟群
        /// </summary>
        private void Start()
        {
            if (birdPrefab == null || System.Array.Exists(obstacles, item => item == null))
            {
                Debug.LogError("鸟群缺少单鸟预制体或岩柱引用", this);
                enabled = false;
                return;
            }

            pillars = new Bounds[obstacles.Length];
            for (int i = 0; i < pillars.Length; i++)
                pillars[i] = obstacles[i].bounds;

            flight = new Bounds(transform.position + Vector3.up, Vector3.Scale(size, new Vector3(.86f, .64f, .86f)));
            birds = new BirdAgent[count];
            Center = Route(phase);
            Vector3 direction = (Route(phase + .02f) - Center).normalized;
            goal = Center + direction * 6f;
            var random = new System.Random(42); // 固定起始分布便于复现
            float radius = Mathf.Pow(count, 1f / 3f) * 1.35f;
            Spread = radius * .7f;
            for (int i = 0; i < count; i++)
            {
                float y = (i + .5f) * 2f / count - 1f;
                float angle = i * 2.39996f;
                float ring = Mathf.Sqrt(1f - y * y);
                Vector3 offset = new Vector3(Mathf.Cos(angle) * ring, y * .52f, Mathf.Sin(angle) * ring);
                Vector3 point = Center + offset * (radius * Mathf.Pow(.04f + .96f * (float)random.NextDouble(), 1f / 3f));
                float variation = (float)random.NextDouble() * 2f - 1f;
                float speed = Mathf.Lerp(rules.MinSpeed, rules.MaxSpeed, .5f + variation * .3f);
                birds[i] = Instantiate(birdPrefab, point, Quaternion.identity, transform);
                birds[i].Initialize(direction * speed, variation, angle);
            }
        }

        /// <summary>
        /// 使用双环轨迹让鸟群反复穿过中央岩柱
        /// </summary>
        private Vector3 Route(float t)
        {
            Vector3 point = new Vector3(.35f * Mathf.Sin(t), .095f * Mathf.Sin(3f * t),
                .23f * Mathf.Sin(2f * t));
            return transform.position + Vector3.Scale(size, point);
        }

        /// <summary>
        /// 分步推进以限制低帧率下的预测误差
        /// </summary>
        private void Update()
        {
            float remaining = Mathf.Min(Time.deltaTime, .1f);
            while (remaining > 0f)
            {
                float dt = Mathf.Min(remaining, 1f / 40f);
                Simulate(dt);
                remaining -= dt;
            }
        }

        /// <summary>
        /// 以近似恒定的弧长移动目标并同步更新鸟群中心
        /// </summary>
        private void Simulate(float dt)
        {
            float length = Vector3.Distance(Route(phase), Route(phase + .01f));
            float pace = Mathf.Lerp(rules.MinSpeed, rules.MaxSpeed, .22f);
            phase = Mathf.Repeat(phase + .01f * pace * dt / Mathf.Max(.01f, length), 2f * Mathf.PI);
            Vector3 anchor = Route(phase);
            goal = anchor + (Route(phase + .04f) - anchor).normalized * 6f;
            CollectNeighbors();

            Vector3 sum = Vector3.zero;
            float variance = 0f;
            for (int i = 0; i < birds.Length; i++)
            {
                BirdAgent bird = birds[i];
                Vector3 force = rules.Calculate(bird, positions[i], neighbors[i], goal, flight, pillars, Time.time);
                bird.Fly(force, rules, dt);
                sum += bird.transform.position;
                variance += (positions[i] - Center).sqrMagnitude;
            }
            Center = sum / birds.Length;
            Spread = Mathf.Sqrt(variance / birds.Length);
        }

        /// <summary>
        /// 仅查询相邻二十七格并在插入前计算每一对邻居
        /// </summary>
        private void CollectNeighbors()
        {
            // 编辑器热重载会丢弃字典和非序列化的邻域统计
            if (grid == null)
            {
                grid = new Dictionary<Vector3Int, int>(birds.Length);
                neighbors = new BirdSteering.Neighbors[birds.Length];
                positions = new Vector3[birds.Length];
                next = new int[birds.Length];
            }
            grid.Clear();
            System.Array.Clear(neighbors, 0, neighbors.Length);
            for (int i = 0; i < birds.Length; i++)
            {
                Vector3 p = positions[i] = birds[i].transform.position;
                Vector3Int cell = Vector3Int.FloorToInt(p / rules.Perception);
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                {
                    if (!grid.TryGetValue(cell + new Vector3Int(x, y, z), out int first))
                        continue;

                    for (int j = first; j >= 0; j = next[j])
                        rules.Pair(positions[j] - p, birds[j].Velocity - birds[i].Velocity,
                            ref neighbors[i], ref neighbors[j]);
                }
                next[i] = grid.TryGetValue(cell, out int head) ? head : -1;
                grid[cell] = i;
            }
        }

        /// <summary>
        /// 标记飞行边界和当前巡游目标
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, size);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(Application.isPlaying ? goal : Route(StartPhase), .65f);
        }
    }
}
