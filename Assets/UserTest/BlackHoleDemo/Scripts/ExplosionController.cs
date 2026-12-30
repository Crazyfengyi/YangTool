using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 结算单次爆炸并用一张动态网格绘制火光 烟尘和回弹碎片
    /// </summary>
    public sealed class ExplosionController : MonoBehaviour
    {
        private const int Shards = 56; // 每次爆炸最多展示的碎片
        private const int Clouds = 12; // 烟尘团数
        private const int Quads = Shards + Clouds * 2 + 2; // 烟尘和火星共用放射方向
        internal const float Lifetime = 1.16f; // 回收时间
        [SerializeField] private MeshFilter display; // 特效网格
        [SerializeField, Min(.1f)] private float destroyRadius = 1.6f; // 核心摧毁范围
        [SerializeField, Min(.1f)] private float shockRadius = 3.2f; // 冲击半径
        private Vector3[] vertices = new Vector3[Quads * 4]; // 共用顶点
        private Vector3[] uv = new Vector3[Quads * 4]; // 图形类型和坐标
        private Color[] colors = new Color[Quads * 4]; // 顶点颜色
        private Particle[] pieces = new Particle[Shards]; // 可重复使用的碎片
        private Mesh mesh; // 当前批次
        private Transform view; // 镜头方向
        private int count; // 碎片数量
        private int cursor; // 下一个顶点
        private float strength; // 本次爆炸倍率
        private bool pulse; // 仅绘制升级光圈
        private float age; // 播放进度

        internal float Radius => destroyRadius;

        /// <summary>
        /// 碎片在爆点局部空间的轨迹
        /// </summary>
        [System.Serializable]
        private struct Particle
        {
            internal Vector3 Position; // 相对位置
            internal Vector3 Velocity; // 当前速度
            internal Color Tint; // 水果主色
            internal float Scale; // 尺寸
        }

        /// <summary>
        /// 为每个池内实例建立一次固定拓扑
        /// </summary>
        private void Awake()
        {
            int[] indices = new int[Quads * 6];
            for (int i = 0; i < Quads; i++)
            {
                int k = i * 6;
                int v = i * 4;
                indices[k] = indices[k + 3] = v;
                indices[k + 1] = v + 1;
                indices[k + 2] = indices[k + 4] = v + 2;
                indices[k + 5] = v + 3;
            }
            mesh = new Mesh { name = "Fruit Burst" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.triangles = indices;
            display.sharedMesh = mesh;
        }

        /// <summary>
        /// 先解锁整座塔再分别处理核心和外围物品
        /// </summary>
        internal int Detonate(Vector3 point, BlackHoleLevel level, Transform cameraTransform, float power, FruitDebris debris)
        {
            transform.position = point;
            gameObject.SetActive(true);
            view = cameraTransform;
            age = 0;
            count = 0;
            pulse = false;
            strength = power;
            float core = destroyRadius * power;
            float range = Mathf.Max(core, shockRadius * Mathf.Sqrt(power));
            level.ReleaseInBlast(point, range);
            int hits = 0;
            for (int i = 0; i < level.Items.Count; i++)
            {
                SwallowableItem item = level.Items[i];
                if (!item.InPlay) continue;
                float limit = range + item.Radius + .4f;
                if ((item.Position - point).sqrMagnitude > limit * limit) continue;
                float distance = item.DistanceTo(point);
                if (distance <= core)
                {
                    Scatter(item);
                    debris.Scatter(item);
                    level.DestroyFood(i);
                    hits++;
                }
                else if (distance < range)
                    item.Kick(point, Mathf.Lerp(1, .16f, Mathf.InverseLerp(core, range, distance)));
            }
            Draw(0);
            return hits;
        }

        /// <summary>
        /// 从被破坏的物品位置抛出同色碎片
        /// </summary>
        private void Scatter(SwallowableItem item)
        {
            Vector3 offset = item.Position - transform.position;
            for (int i = 0; i < 5 && count < Shards; i++)
            {
                Vector3 away = offset + Random.insideUnitSphere;
                away.y = 0;
                pieces[count++] = new Particle
                {
                    Position = offset,
                    Velocity = away.normalized * Random.Range(1.3f, 4.6f) + Vector3.up * Random.Range(2.6f, 6.5f),
                    Tint = item.FragmentColor,
                    Scale = Mathf.Min(.21f, item.Radius * Random.Range(.22f, .58f))
                };
            }
        }

        /// <summary>
        /// 只播放升级冲击环 避免额外结算伤害
        /// </summary>
        internal void Pulse(Vector3 point)
        {
            transform.position = point;
            pulse = true;
            age = 0;
            gameObject.SetActive(true);
            Draw(0);
        }

        /// <summary>
        /// 在火光消退后继续播放碎片落地
        /// </summary>
        private void Update()
        {
            age += Time.deltaTime;
            if (age >= (pulse ? .55f : Lifetime)) gameObject.SetActive(false);
            else Draw(Time.deltaTime);
        }

        /// <summary>
        /// 合并冲击环 火球和随时间扩散的烟团
        /// </summary>
        private void Draw(float dt)
        {
            cursor = 0;
            float flash = Mathf.Clamp01(1 - age / .39f);
            float wave = Mathf.Clamp01(1 - age / .5f);
            if (pulse)
            {
                float radius = 5.6f * (1 - wave * wave);
                Quad(Vector3.up * .08f, Vector3.right * radius, Vector3.forward * radius, new Color(.27f, 1, 1, wave), 1);
                Upload();
                return;
            }
            float size = shockRadius * Mathf.Sqrt(strength) * (1 - wave * wave);
            Quad(Vector3.up * .035f, Vector3.right * size, Vector3.forward * size, new Color(1, .81f, .21f, wave), 1);
            float core = (.44f + Mathf.Sin(flash * Mathf.PI)) * flash * 1.45f * strength;
            Quad(Vector3.up * .42f, view.right * core, view.up * core, new Color(1, .94f, .56f, flash), 0);
            for (int i = 0; i < Clouds; i++)
            {
                float a = i * 2.4f;
                Vector3 center = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (.22f + age * (1.2f + i % 3 * .44f));
                center.y = .17f + (1.1f + i % 4 * .47f) * age;
                float r = (.38f + i % 3 * .11f) * (.65f + age);
                Color fire = Color.Lerp(new Color(1, .18f, .008f), new Color(1, .77f, .06f), (i % 3) * .45f);
                Color smoke = Color.Lerp(fire, new Color(.24f, .17f, .21f), Mathf.SmoothStep(0, 1, age * 3.2f));
                smoke.a = Mathf.Pow(Mathf.Clamp01(1 - age), 2);
                Quad(center, view.right * r, view.up * r, smoke, 0);
                Vector3 ray = view.right * Mathf.Cos(a) + view.up * Mathf.Sin(a);
                Vector3 across = view.up * Mathf.Cos(a) - view.right * Mathf.Sin(a);
                Vector3 spark = Vector3.up * .45f + ray * (.55f + age * (4.5f + i % 4));
                Quad(spark, ray * (.56f * flash), across * (.069f * flash), new Color(1, .87f, .21f, flash), 0);
            }
            for (int i = 0; i < count; i++) DrawShard(ref pieces[i], i, dt);
            Upload();
        }

        /// <summary>
        /// 同步合批网格并清除上次遗留的顶点
        /// </summary>
        private void Upload()
        {
            System.Array.Clear(vertices, cursor, vertices.Length - cursor);
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.SetUVs(0, uv);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 16);
        }

        /// <summary>
        /// 模拟碎片自转和落地后衰减的弹跳
        /// </summary>
        private void DrawShard(ref Particle piece, int index, float dt)
        {
            piece.Velocity.y -= 19f * dt;
            piece.Position += piece.Velocity * dt;
            float ground = .035f - transform.position.y;
            if (piece.Position.y < ground)
            {
                piece.Position.y = ground;
                piece.Velocity *= .55f;
                piece.Velocity.y *= -.66f;
            }
            float a = index + age * (8 + index % 13);
            float size = piece.Scale * Mathf.Clamp01((Lifetime - age) * 3);
            Vector3 x = view.right * Mathf.Cos(a) + view.up * Mathf.Sin(a);
            Vector3 y = view.up * Mathf.Cos(a) - view.right * Mathf.Sin(a);
            Quad(piece.Position, x * size, y * (size * .68f), piece.Tint, 2);
        }

        /// <summary>
        /// 写入单个四边形及着色器使用的形状编号
        /// </summary>
        private void Quad(Vector3 center, Vector3 x, Vector3 y, Color color, float type)
        {
            for (int i = 0; i < 4; i++)
            {
                float u = i == 1 || i == 2 ? 1 : -1;
                float v = i < 2 ? -1 : 1;
                vertices[cursor] = center + x * u + y * v;
                uv[cursor] = new Vector3(u, v, type);
                colors[cursor++] = color;
            }
        }

        /// <summary>
        /// 退出场景时释放动态网格
        /// </summary>
        private void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }
    }
}
