using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 驱动带有真实开口的地面并维护成长进度
    /// </summary>
    public sealed class BlackHoleController : MonoBehaviour
    {
        private const int Sides = 64; // 洞沿分段数
        private static readonly int Hole = Shader.PropertyToID("_Hole"); // 洞口参数
        private static readonly int Pulse = Shader.PropertyToID("_Pulse"); // 升级光晕
        private static readonly int FieldSize = Shader.PropertyToID("_HalfSize"); // 可活动场地半尺寸

        [SerializeField] private Rigidbody body; // 地面运动刚体
        [SerializeField] private MeshCollider surface; // 中空地面
        [SerializeField] private Mesh[] bakedFloors = new Mesh[4]; // 各阶段预烘焙的三角形碰撞网格
        [SerializeField] private float moveSpeed = 4.8f; // 最大移动速度
        [SerializeField] private int[] thresholds = { 0, 6, 18, 30 }; // 成长节点
        [SerializeField] private float[] diameters = { .75f, 1.10f, 1.5f, 2.2f }; // 各阶段洞口直径
        private MaterialPropertyBlock visuals; // 独立显示参数
        private Mesh[] floors; // 缓存各级地面
        private Vector3 origin; // 初始位置
        private int total; // 累计吞噬数量
        private int stage; // 当前成长阶段
        private float pulse; // 成长反馈强度

        internal float Radius => diameters[stage] * .5f;
        internal Vector3 Center => body.position;

        /// <summary>
        /// 缓存带中央开孔的地面网格
        /// </summary>
        private void Awake()
        {
            visuals = new MaterialPropertyBlock();
            origin = body.position;
            if (thresholds.Length == 0 || thresholds.Length != diameters.Length)
            {
                Debug.LogError("黑洞成长阈值与直径需要成对配置", this);
                thresholds = new[] { 0 };
                diameters = new[] { .75f };
            }
            floors = new Mesh[diameters.Length];
            for (int i = 0; i < floors.Length; i++)
            {
                float radius = diameters[i] * .5f;
                Mesh baked = i < bakedFloors.Length ? bakedFloors[i] : null;
                // 首个顶点位于内圈正向 X 轴 调整直径后按新尺寸生成
                if (baked && baked.vertexCount == Sides * 3 && Mathf.Approximately(baked.vertices[0].x, radius))
                {
                    floors[i] = baked;
                    continue;
                }
                floors[i] = CreateSurface(radius);
                Physics.BakeMesh(floors[i].GetEntityId(), false, surface.cookingOptions);
            }
        }

        /// <summary>
        /// 使用环形三角面提供地面支撑并让内侧窄边向下倾斜
        /// </summary>
        private static Mesh CreateSurface(float radius)
        {
            Vector3[] points = new Vector3[Sides * 3];
            int[] triangles = new int[Sides * 12];
            for (int i = 0; i < Sides; i++)
            {
                float angle = i * Mathf.PI * 2f / Sides;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                points[3 * i] = direction * radius - Vector3.up * .042f;
                points[3 * i + 1] = direction * (radius + .025f);
                points[3 * i + 2] = direction * 34f;
                for (int ring = 0; ring < 2; ring++)
                {
                    int a = 3 * i + ring;
                    int b = (a + 3) % points.Length;
                    int t = 12 * i + ring * 6;
                    triangles[t] = a;
                    triangles[t + 1] = b;
                    triangles[t + 2] = a + 1;
                    triangles[t + 3] = a + 1;
                    triangles[t + 4] = b;
                    triangles[t + 5] = b + 1;
                }
            }
            Mesh mesh = new Mesh { name = "Open Ground", vertices = points, triangles = triangles };
#if UNITY_EDITOR
            UnityEditor.PhysicsEditorMeshExtensions.SetPreBakeCollisionMesh(mesh, false, true);
#endif
            return mesh;
        }

        /// <summary>
        /// 重置黑洞大小与位置
        /// </summary>
        internal void ResetHole()
        {
            total = stage = 0;
            pulse = 0;
            body.position = origin;
            surface.sharedMesh = floors[0];
        }

        /// <summary>
        /// 按摇杆力度持续移动并根据当前洞口大小限制活动范围
        /// </summary>
        internal void Step(Vector3 input)
        {
            Vector3 target = body.position + input * (moveSpeed * Time.fixedDeltaTime);
            float xLimit = BlackHoleLevel.HalfWidth - Radius;
            float zLimit = BlackHoleLevel.HalfLength - Radius;
            target.x = Mathf.Clamp(target.x, -xLimit, xLimit);
            target.z = Mathf.Clamp(target.z, -zLimit, zLimit);
            body.MovePosition(target);
        }

        /// <summary>
        /// 累加物品并在达到阈值时切换物理开口
        /// </summary>
        internal void Grow()
        {
            total++;
            if (stage + 1 >= floors.Length || total < thresholds[stage + 1]) return;
            surface.sharedMesh = floors[++stage];
            pulse = 1f;
        }

        /// <summary>
        /// 在独立材质参数中记录地面配色
        /// </summary>
        internal void SetTheme(OrchardStage map)
        {
            visuals.SetColor("_Grass", map.grass);
            visuals.SetFloat("_Garden", (int)map.style);
        }

        /// <summary>
        /// 在完整地面上同时关闭开口的碰撞与草坪裁剪
        /// </summary>
        internal void SetOpening(bool open, Renderer meadow, Renderer shadows)
        {
            surface.enabled = open;
            if (open) return;
            visuals ??= new MaterialPropertyBlock();
            visuals.SetVector(Hole, new Vector4(0, 0, -10, 0));
            visuals.SetVector(FieldSize, new Vector4(BlackHoleLevel.HalfWidth, BlackHoleLevel.HalfLength, 0, 0));
            meadow.SetPropertyBlock(visuals);
            shadows.SetPropertyBlock(visuals);
        }

        /// <summary>
        /// 同步地面开口与阴影裁剪范围
        /// </summary>
        internal void Draw(Renderer meadow, Renderer shadows)
        {
            float progress = stage + 1 == floors.Length ? 1f :
                Mathf.InverseLerp(thresholds[stage], thresholds[stage + 1], total);
            pulse = Mathf.Max(0, pulse - Time.deltaTime * 2.6f);
            visuals ??= new MaterialPropertyBlock();
            visuals.SetVector(Hole, new Vector4(Center.x, Center.z, Radius, progress));
            visuals.SetFloat(Pulse, pulse);
            visuals.SetVector(FieldSize, new Vector4(BlackHoleLevel.HalfWidth, BlackHoleLevel.HalfLength, 0, 0));
            meadow.SetPropertyBlock(visuals);
            shadows.SetPropertyBlock(visuals);
        }

        /// <summary>
        /// 释放运行时地面
        /// </summary>
        private void OnDestroy()
        {
            if (floors == null) return;
            for (int i = 0; i < floors.Length; i++)
                if (i >= bakedFloors.Length || floors[i] != bakedFloors[i]) Destroy(floors[i]);
        }
    }
}
