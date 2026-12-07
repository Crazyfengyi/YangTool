using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.DamageNumbers.Demo
{
    /// <summary>
    /// 在画布上绘制透视场地 木桩及受击反馈
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DamageNumberArena : MaskableGraphic
    {
        private static readonly Color NightTop = new Color32(18, 26, 46, 255); // 夜色上端
        private static readonly Color NightHorizon = new Color32(27, 36, 64, 255); // 夜色地平线
        private static readonly Color WarmTop = new Color32(42, 20, 32, 255); // 暖色上端
        private static readonly Color WarmHorizon = new Color32(58, 28, 34, 255); // 暖色地平线
        private static readonly Color Grid = new Color(0.47f, 0.63f, 1, 0.1f); // 透视网格颜色
        private static readonly Color Straw = new Color32(242, 207, 122, 255); // 草垛高光
        private static readonly Color StrawEdge = new Color32(148, 101, 37, 255); // 草垛暗部
        private static readonly Color Rope = new Color32(107, 61, 28, 255); // 绑绳颜色
        private static readonly Color TargetWhite = new Color32(244, 239, 228, 255); // 靶心白圈
        private static readonly Color TargetRed = new Color32(224, 51, 42, 255); // 靶心红圈

        [SerializeField] private RectTransform numberLayer; // 同步晃动的跳字区域
        private IReadOnlyList<Impact> impacts; // 本轮活跃命中
        private bool warm; // 对照场地暖色背景
        private int level; // 画面层级
        private float unit; // 竞技场缩放比例
        private double time; // 真实演示时间
        private double impactClock; // 局部表现时间
        private bool stopped; // 暴击顿帧状态
        private Vector2 shake; // 震屏幅度
        private float squash; // 靶标压缩比例
        private float flash; // 靶标闪白强度

        /// <summary>
        /// 保存演示中的命中时间和表现信息
        /// </summary>
        internal struct Impact
        {
            internal double Time; // 命中时间
            internal double ImpactTime; // 扣除顿帧后的命中时间
            internal int Index; // 挥砍方向种子
            internal bool Critical; // 是否暴击
            internal bool Tick; // 是否为连击段
        }

        #region 竞技场场景

        /// <summary>
        /// 更新场地和跳字图层的同步震动
        /// </summary>
        internal void Draw(IReadOnlyList<Impact> events, double now, double warped, int currentLevel,
            float scale, bool isWarm, bool isStopped)
        {
            impacts = events;
            time = now;
            impactClock = warped;
            level = currentLevel;
            unit = scale;
            warm = isWarm;
            stopped = isStopped;
            shake = Vector2.zero;
            squash = flash = 0;
            for (int i = 0; i < impacts.Count; i++)
            {
                Impact hit = impacts[i]; // 当前命中
                float age = Age(hit); // 局部效果年龄
                if (age < 0)
                    continue;
                if (level == 3 && hit.Critical && age < 0.12f)
                    flash = Mathf.Max(flash, 0.3f * (1 - age / 0.12f));
                if (level < 4)
                    continue;

                if (hit.Critical && age < 0.32f)
                {
                    float rest = 1 - age / 0.32f; // 震动衰减比例
                    float intensity = rest * rest * 16 * unit; // 剩余震动幅度
                    shake += new Vector2(Mathf.Sin(age * 95 + hit.Index), -0.7f * Mathf.Cos(age * 77 + hit.Index * 2)) * intensity;
                }

                if (age < 0.09f)
                    flash = Mathf.Max(flash, (hit.Critical ? 1 : 0.45f) * (1 - age / 0.09f));
                squash = Mathf.Max(squash, (hit.Critical ? 1 : 0.5f) * Mathf.Exp(-age * 14));
            }

            numberLayer.anchoredPosition = shake;
            SetVerticesDirty();
        }

        /// <summary>
        /// 绘制背景 木桩 挥砍和火花
        /// </summary>
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (unit <= 0 || impacts == null)
                return;

            Rect rect = rectTransform.rect; // 当前场地范围
            Vector2 center = new Vector2(rect.center.x, rect.yMin + rect.height * 0.46f) + shake; // 靶心位置
            DrawBackdrop(mesh, rect);
            DrawDummy(mesh, center);

            for (int i = 0; i < impacts.Count; i++)
            {
                Impact hit = impacts[i]; // 当前命中
                float age = Age(hit); // 当前命中的特效年龄
                if (age >= 0 && age < 0.22f)
                    DrawSlash(mesh, center, hit, age / 0.22f);
                if (level >= 4 && age >= 0 && age < 0.45f)
                    DrawSparks(mesh, center, hit, age);
            }
        }

        /// <summary>
        /// 绘制夜色或暖色竞技场和透视网格
        /// </summary>
        private void DrawBackdrop(VertexHelper mesh, Rect rect)
        {
            float left = rect.xMin - 30 + shake.x; // 加长背景 避免震动露边
            float right = rect.xMax + 30 + shake.x; // 背景右缘
            float top = rect.yMax + 30 + shake.y; // 背景顶部
            float bottom = rect.yMin - 30 + shake.y; // 背景底部
            float middle = Mathf.Lerp(top, bottom, 0.62f); // 渐变分界
            float horizon = Mathf.Lerp(top, bottom, 0.63f); // 网格地平线
            float center = (left + right) * 0.5f; // 透视消失点
            Color upper = warm ? WarmTop : NightTop; // 天空顶部色
            Color lower = warm ? WarmHorizon : NightHorizon; // 天空底部色
            Color ground = new Color32(13, 18, 32, 255); // 地平线附近地面
            Band(mesh, left, right, middle, top, lower, upper);
            Band(mesh, left, right, horizon, middle, ground, lower);
            Band(mesh, left, right, bottom, horizon, new Color32(7, 9, 15, 255), ground);

            for (int i = -12; i <= 12; i++)
                Line(mesh, new Vector2(center + i * 40, horizon), new Vector2(center + i * 260, bottom), 1.35f, Grid);

            for (int i = 1; i < 9; i++)
            {
                float y = Mathf.Lerp(horizon, bottom, Mathf.Pow(i / 9f, 1.8f)); // 网格横线高度
                Line(mesh, new Vector2(left, y), new Vector2(right, y), 1.35f, Grid);
            }

            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Lerp(left, right, 0.12f + i * 0.19f); // 光柱中心
                float alpha = 0.05f + 0.03f * Mathf.Sin((float)time * 0.6f + i * 1.7f); // 光柱亮度
                Band(mesh, x - 30, x + 30, horizon, top, Color.clear, new Color(1, 0.78f, 0.47f, alpha));
            }

            Color clearBlack = new Color(0, 0, 0, 0); // 暗角透明内缘
            Color darkEdge = new Color(0, 0, 0, 0.38f); // 暗角深色外缘
            Band(mesh, left, right, bottom, Mathf.Lerp(bottom, top, 0.23f), darkEdge, clearBlack);
            DrawVignette(mesh, new Vector2(center, (top + bottom) / 2),
                (right - left) / 2, (top - bottom) / 2);
            if (stopped)
                Band(mesh, left, right, bottom, top, new Color(1, 0.48f, 0.16f, 0.12f), new Color(1, 0.48f, 0.16f, 0.12f));
        }

        /// <summary>
        /// 绘制木制稻草靶和闪白
        /// </summary>
        private void DrawDummy(VertexHelper mesh, Vector2 center)
        {
            float sx = unit * 0.9f * (1 + 0.14f * squash); // 木桩横向缩放
            float sy = unit * 0.9f * (1 - 0.1f * squash); // 木桩纵向缩放
            float rotation = -Mathf.Sin((float)time * 1.3f) * 0.01f - 0.08f * squash; // 木桩偏转
            Vector2 Right(float x) => new Vector2(Mathf.Cos(rotation), Mathf.Sin(rotation)) * (x * sx);
            Vector2 Up(float y) => new Vector2(-Mathf.Sin(rotation), Mathf.Cos(rotation)) * (y * sy);
            Vector2 At(float x, float y) => center + Right(x) + Up(y);

            Ellipse(mesh, At(0, -250), Right(150), Up(26), new Color(0, 0, 0, 0.45f), new Color(0, 0, 0, 0.30f));
            Color wood = new Color32(124, 77, 34, 255); // 木色
            Color woodDark = new Color32(75, 42, 18, 255); // 木纹阴影
            Quad(mesh, At(-20, -250), At(20, -250), At(20, 40), At(-20, 40), woodDark, wood, wood, woodDark);
            Quad(mesh, At(-190, 52), At(190, 70), At(190, 100), At(-190, 82), woodDark, woodDark, wood, wood);
            Ellipse(mesh, At(0, -10), Right(112), Up(140), Straw, StrawEdge);
            Color seam = new Color(0.35f, 0.21f, 0.06f, 0.55f); // 草垛缝线颜色
            for (int i = -3; i <= 3; i++)
            {
                float y = Mathf.Abs(i) * 8; // 缝线两端收束量
                Line(mesh, At(i * 30, 120 - y), At(i * 36, -10), 2.5f * unit, seam);
                Line(mesh, At(i * 36, -10), At(i * 30, -140 + y), 2.5f * unit, seam);
            }

            Arc(mesh, At(0, 70), Right(92), Up(14), 0, -Mathf.PI, 8 * unit, Rope);
            Arc(mesh, At(0, -95), Right(89), Up(14), 0, -Mathf.PI, 8 * unit, Rope);
            Ellipse(mesh, At(0, 178), Right(62), Up(62), Straw, StrawEdge);
            Color face = new Color32(58, 34, 8, 255); // 木桩五官
            Ellipse(mesh, At(-20, 184), Right(7), Up(7), face, face, 16);
            Ellipse(mesh, At(20, 184), Right(7), Up(7), face, face, 16);
            Line(mesh, At(-14, 152), At(14, 152), 5 * unit, face);
            Ellipse(mesh, center, Right(64), Up(64), TargetWhite, TargetWhite);
            Ellipse(mesh, center, Right(50), Up(50), TargetRed, TargetRed);
            Ellipse(mesh, center, Right(34), Up(34), TargetWhite, TargetWhite);
            Ellipse(mesh, center, Right(18), Up(18), TargetRed, TargetRed);
            if (flash <= 0)
                return;

            Color white = new Color(1, 1, 1, Mathf.Clamp01(flash)); // 受击白色叠层
            Ellipse(mesh, At(0, -10), Right(116), Up(144), white, white);
            Ellipse(mesh, At(0, 178), Right(64), Up(64), white, white);
        }

        /// <summary>
        /// 绘制带宽边辉光的弧形挥砍
        /// </summary>
        private void DrawSlash(VertexHelper mesh, Vector2 center, Impact hit, float progress)
        {
            bool critical = hit.Critical && level >= 3; // 是否使用金色挥砍
            int direction = (hit.Index & 1) == 0 ? -1 : 1; // 左右交替的出手方向
            float start = direction > 0 ? 2.4f : 0.75f; // 弧线初始角
            float sweep = -1.6f * direction; // 弧线扫过的角度
            float head = start + sweep * Mathf.Min(1, progress * 1.6f); // 弧线头部
            float tail = start + sweep * Mathf.Max(0, progress * 1.6f - 0.7f); // 弧线尾部
            float radius = (hit.Tick ? 150 : 190) * unit; // 挥砍半径
            float width = (critical ? 22 : 12) * unit * (1 - progress * 0.6f); // 挥砍粗细
            float alpha = 1 - progress; // 挥砍可见度
            Color core = critical ? new Color(1, 0.81f, 0.35f, alpha) : new Color(0.81f, 0.90f, 1, alpha); // 挥砍亮芯
            Color glow = critical ? new Color(1, 0.48f, 0.10f, alpha * 0.22f) : new Color(0.48f, 0.72f, 1, alpha * 0.25f); // 挥砍外光
            Vector2 origin = center + Vector2.up * (10 * unit); // 挥砍圆心
            Arc(mesh, origin, Vector2.right * radius, Vector2.up * radius, tail, head, width + 16 * unit, glow);
            Arc(mesh, origin, Vector2.right * radius, Vector2.up * radius, tail, head, width, core);
        }

        /// <summary>
        /// 绘制确定性散射的火花
        /// </summary>
        private void DrawSparks(VertexHelper mesh, Vector2 center, Impact hit, float age)
        {
            int count = hit.Critical ? 16 : hit.Tick ? 3 : 7; // 火花数量
            float life = 1 - age / 0.45f; // 剩余寿命
            Color spark = hit.Critical ? new Color(1, 0.75f, 0.27f, life) : new Color(0.82f, 0.90f, 1, life); // 火花颜色
            for (int i = 0; i < count; i++)
            {
                int seed = hit.Index * 31 + i; // 单个火花的稳定编号
                float angle = (Hash(seed, 5) * 2 - 1) * Mathf.PI * 0.9f - Mathf.PI * 0.5f + ((hit.Index & 1) == 1 ? 0.4f : -0.4f); // 飞散方向
                float speed = (220 + 520 * Hash(seed, 9)) * (hit.Critical ? 1.35f : 0.8f) * unit; // 初速度
                Vector2 direction = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle)); // 火花前进方向
                Vector2 point = center + direction * (speed * age) - Vector2.up * (900 * unit * age * age); // 火花位置
                Line(mesh, point, point - direction * (26 * unit * life), (hit.Critical ? 5 : 3) * unit * life + 1, spark);
            }
        }

        /// <summary>
        /// 按当前层级选择真实时间或顿帧时间
        /// </summary>
        private float Age(Impact hit)
        {
            return (float)(level >= 4 ? impactClock - hit.ImpactTime : time - hit.Time);
        }

        /// <summary>
        /// 生成与演示命中相同的确定性随机值
        /// </summary>
        internal static float Hash(int index, int seed)
        {
            unchecked
            {
                uint value = (uint)(index * 374761393 + seed * 668265263); // 初始散列值
                value = (value ^ (value >> 13)) * 1274126177u;
                return (float)((value ^ (value >> 16)) / 4294967296d);
            }
        }

        #endregion

        #region 网格几何

        /// <summary>
        /// 写入向场地边缘渐暗的环形顶点
        /// </summary>
        private static void DrawVignette(VertexHelper mesh, Vector2 center, float width, float height)
        {
            const int segments = 48; // 暗角细分数
            Color inside = new Color(0, 0, 0, 0); // 暗角内缘
            Color outside = new Color(0, 0, 0, 0.62f); // 暗角外缘
            for (int i = 0; i < segments; i++)
            {
                float a = i * (2 * Mathf.PI / segments); // 当前边的起始角
                float b = (i + 1) * (2 * Mathf.PI / segments); // 当前边的结束角
                Vector2 first = new Vector2(Mathf.Cos(a) * width, Mathf.Sin(a) * height); // 起始边方向
                Vector2 last = new Vector2(Mathf.Cos(b) * width, Mathf.Sin(b) * height); // 结束边方向
                Quad(mesh, center + first * 0.40f, center + first * 1.52f,
                    center + last * 1.52f, center + last * 0.40f, inside, outside, outside, inside);
            }
        }

        /// <summary>
        /// 将带上下颜色的区域写入网格
        /// </summary>
        private static void Band(VertexHelper mesh, float left, float right, float bottom, float top, Color low, Color high)
        {
            Quad(mesh, new Vector2(left, bottom), new Vector2(right, bottom),
                new Vector2(right, top), new Vector2(left, top), low, low, high, high);
        }

        /// <summary>
        /// 写入一个有颜色的四边形
        /// </summary>
        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color ca, Color cb, Color cc, Color cd)
        {
            int index = mesh.currentVertCount; // 四边形首顶点
            mesh.AddVert(a, ca, Vector2.zero);
            mesh.AddVert(b, cb, Vector2.zero);
            mesh.AddVert(c, cc, Vector2.zero);
            mesh.AddVert(d, cd, Vector2.zero);
            mesh.AddTriangle(index, index + 2, index + 1);
            mesh.AddTriangle(index, index + 3, index + 2);
        }

        /// <summary>
        /// 写入有线宽的线段
        /// </summary>
        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 normal = Vector2.Perpendicular(b - a).normalized * (width / 2); // 线段的半宽向量
            Quad(mesh, a - normal, b - normal, b + normal, a + normal, tint, tint, tint, tint);
        }

        /// <summary>
        /// 写入分段弧线
        /// </summary>
        private static void Arc(VertexHelper mesh, Vector2 center, Vector2 x, Vector2 y,
            float start, float end, float width, Color tint)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(end - start) * 16)); // 弧线细分数
            Vector2 previous = center + Mathf.Cos(start) * x + Mathf.Sin(start) * y; // 弧线首点
            for (int i = 1; i <= count; i++)
            {
                float angle = Mathf.Lerp(start, end, i / (float)count); // 当前采样角
                Vector2 point = center + Mathf.Cos(angle) * x + Mathf.Sin(angle) * y; // 当前采样点
                Line(mesh, previous, point, width, tint);
                previous = point;
            }
        }

        /// <summary>
        /// 写入中心向边缘渐变的实心椭圆
        /// </summary>
        private static void Ellipse(VertexHelper mesh, Vector2 center, Vector2 x, Vector2 y,
            Color middle, Color edge, int segments = 52)
        {
            int start = mesh.currentVertCount; // 椭圆中心索引
            mesh.AddVert(center, middle, Vector2.zero);
            for (int i = 0; i < segments; i++)
            {
                float angle = Mathf.PI * 2 * i / segments; // 当前圆周角
                mesh.AddVert(center + Mathf.Cos(angle) * x + Mathf.Sin(angle) * y, edge, Vector2.zero);
                mesh.AddTriangle(start, start + 1 + (i + 1) % segments, start + 1 + i);
            }
        }

        #endregion
    }
}
