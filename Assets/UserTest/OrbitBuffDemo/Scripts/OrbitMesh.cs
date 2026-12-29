using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static YangTools.Demos.RiftTrack.OrbitMath;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 合并同材质的低多边形切面并复用顶点缓冲
    /// </summary>
    internal sealed class OrbitMesh
    {
        internal readonly Mesh Mesh = new Mesh { name = "Orbit facets", indexFormat = IndexFormat.UInt32 }; // 运行时网格
        private readonly List<Vector3> vertices = new List<Vector3>(8192); // 顶点
        private readonly List<Color32> colors = new List<Color32>(8192); // 切面颜色
        private readonly List<int> indices = new List<int>(12288); // 索引
        private static readonly Dictionary<int, Color32> Palette = new Dictionary<int, Color32>(); // 线性颜色缓存
        internal float Depth; // 当前绘制层

        /// <summary>
        /// 清空本次提交前的临时几何数据
        /// </summary>
        internal void Begin()
        {
            vertices.Clear();
            colors.Clear();
            indices.Clear();
            Depth = 0;
        }

        /// <summary>
        /// 将美术色板转换到项目颜色空间
        /// </summary>
        internal static Color32 Tint(int rgb)
        {
            if (Palette.TryGetValue(rgb, out Color32 value)) return value;
            Color32 c = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            value = QualitySettings.activeColorSpace == ColorSpace.Linear ? (Color32)((Color)c).linear : c;
            Palette.Add(rgb, value);
            return value;
        }

        /// <summary>
        /// 三角形使用统一颜色保留清晰的棱面
        /// </summary>
        internal void Tri(Vector2 a, Vector2 b, Vector2 c, int rgb)
        {
            Face(a, b, c, rgb, 0, 0, 0);
        }

        /// <summary>
        /// 将顶面高度投向屏幕上方以保留正面的轮廓
        /// </summary>
        internal void Face(Vector2 a, Vector2 b, Vector2 c, int rgb, float ha, float hb, float hc)
        {
            int n = vertices.Count;
            vertices.Add(new Vector3(a.x, a.y + ha * .36f, -Depth - ha));
            vertices.Add(new Vector3(b.x, b.y + hb * .36f, -Depth - hb));
            vertices.Add(new Vector3(c.x, c.y + hc * .36f, -Depth - hc));
            Color32 color = Tint(rgb);
            colors.Add(color); colors.Add(color); colors.Add(color);
            indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
        }

        /// <summary>
        /// 绘制同一平面的四边形
        /// </summary>
        internal void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, int rgb)
        {
            Tri(a, b, c, rgb);
            Tri(a, c, d, rgb);
        }

        /// <summary>
        /// 用封闭棱柱组成车身和岩石
        /// </summary>
        internal void Prism(Vector2 p, float radius, float h, int count, int top, int side, int light, float angle = 0)
        {
            Vector2 a = Unit(angle) * radius;
            for (int i = 1; i <= count; i++)
            {
                Vector2 b = Unit(angle + i * Mathf.PI * 2 / count) * radius;
                int tint = (a + b).x < 0 ? light : side;
                Face(p + a, p + b, p + b * .73f, tint, 0, 0, h);
                Face(p + a, p + b * .73f, p + a * .73f, tint, 0, h, h);
                Face(p, p + a * .73f, p + b * .73f, top, h, h, h);
                a = b;
            }
        }

        /// <summary>
        /// 沿方向生成矩形
        /// </summary>
        internal void Box(Vector2 p, Vector2 along, float length, float width, int rgb)
        {
            Vector2 x = along * (length * .5f);
            Vector2 y = Vector2.Perpendicular(along) * (width * .5f);
            Quad(p - x - y, p + x - y, p + x + y, p - x + y, rgb);
        }

        /// <summary>
        /// 画圆形或多边形
        /// </summary>
        internal void Disc(Vector2 p, float radius, int rgb, int sides = 16)
        {
            Vector2 a = Vector2.right * radius;
            for (int i = 1; i <= sides; i++)
            {
                Vector2 b = Unit(i * Mathf.PI * 2 / sides) * radius;
                Tri(p, p + a, p + b, rgb);
                a = b;
            }
        }

        /// <summary>
        /// 以中心半径和宽度绘制环形区段
        /// </summary>
        internal void Arc(Vector2 p, float radius, float width, int rgb, float start = 0, float span = Mathf.PI * 2, int count = 80)
        {
            float inner = Mathf.Max(0, radius - width * .5f);
            float outer = radius + width * .5f;
            Vector2 a = Unit(start);
            for (int i = 1; i <= count; i++)
            {
                Vector2 b = Unit(start + span * i / count);
                Quad(p + a * inner, p + a * outer, p + b * outer, p + b * inner, rgb);
                a = b;
            }
        }

        /// <summary>
        /// 一次性更新几何体和可见范围
        /// </summary>
        internal void Commit()
        {
            Mesh.Clear();
            Mesh.SetVertices(vertices);
            Mesh.SetColors(colors);
            Mesh.SetTriangles(indices, 0, false);
            Mesh.bounds = new Bounds(Vector3.zero, new Vector3(5000, 5000, 500));
        }
    }
}
