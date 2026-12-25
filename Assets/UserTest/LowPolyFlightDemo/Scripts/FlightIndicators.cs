using System.Collections.Generic;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 复用特效预制体 以一张动态网格合批绘制全部耐久条与蓄力指示
    /// </summary>
    internal sealed class FlightIndicators
    {
        private static readonly Color32 Border = new(30, 46, 72, 0); // 外框
        private static readonly Color32 Gold = new(255, 213, 75, 0); // 精英
        private static readonly Color32 Armor = new(255, 131, 59, 0); // 重装
        private static readonly Color32 Charge = new(255, 65, 61, 0); // 危险轨迹
        private static readonly Color32 Split = new(255, 247, 142, 0); // 分裂扇形

        private readonly Mesh mesh = new Mesh { name = "Flight indicators" }; // 提示网格
        private readonly List<Vector3> vertices = new(1024); // 世界坐标
        private readonly List<Color32> colors = new(1024); // 不受光照影响的顶点色
        private readonly List<int> indices = new(1536); // 三角形索引
        private readonly List<Vector3> normals = new(1024); // 平面法向

        /// <summary>
        /// 借用原有顶点色材质 不增加每弹独立的画布
        /// </summary>
        internal FlightIndicators(MeshFilter prefab, Transform parent)
        {
            mesh.MarkDynamic();
            MeshFilter layer = Object.Instantiate(prefab, parent);
            layer.sharedMesh = mesh;
            layer.gameObject.SetActive(true);
        }

        /// <summary>
        /// 按世界方向绘制不随机身旋转的耐久条
        /// </summary>
        internal void Draw(FlightMissile[] shots)
        {
            vertices.Clear();
            colors.Clear();
            indices.Clear();
            normals.Clear();
            foreach (FlightMissile shot in shots)
            {
                if (!shot.Active)
                    continue;
                Vector3 pos = shot.transform.position;
                bool elite = shot.Type == FlightThreat.Elite;
                if (shot.Charging)
                {
                    if (elite)
                        Path(pos, shot.transform.forward, 14, Charge);
                    else
                        for (int i = -1; i <= 1; i++)
                            Path(pos, Quaternion.Euler(0, i * 32, 0) * shot.transform.forward, 4, Split);
                }
                if (!elite && shot.Type != FlightThreat.Heavy)
                    continue;
                Vector3 center = pos + Vector3.up * 1.2f + Vector3.forward * (elite ? 2.15f : 1.75f);
                float width = elite ? 3.9f : 2.65f;
                float step = width / shot.MaxHealth;
                Quad(center, Vector3.right * (width + .12f), Vector3.forward * .29f, Border);
                for (int i = 0; i < shot.Health; i++)
                {
                    Vector3 start = center + Vector3.up * .04f + Vector3.right * (step * (i + .5f) - width / 2);
                    Quad(start, Vector3.right * (step - .04f), Vector3.forward * .17f, elite ? Gold : Armor);
                }
            }
            if (vertices.Count == 0 && mesh.vertexCount == 0)
                return;
            mesh.Clear();
            if (vertices.Count == 0)
                return;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        /// <summary>
        /// 用虚线标出冲刺方向或即将释放的扇形弹道
        /// </summary>
        private void Path(Vector3 origin, Vector3 forward, int count, Color32 color)
        {
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            for (int i = 0; i < count; i++)
                Quad(origin + forward * (2 + i * .96f) + Vector3.up * .5f, right * .1f, forward * .57f, color);
        }

        /// <summary>
        /// 写入一段带颜色的矩形
        /// </summary>
        private void Quad(Vector3 center, Vector3 x, Vector3 y, Color32 color)
        {
            int index = vertices.Count;
            x *= .5f;
            y *= .5f;
            vertices.Add(center - x - y);
            vertices.Add(center - x + y);
            vertices.Add(center + x + y);
            vertices.Add(center + x - y);
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                normals.Add(Vector3.up);
            }
            indices.Add(index);
            indices.Add(index + 1);
            indices.Add(index + 2);
            indices.Add(index);
            indices.Add(index + 2);
            indices.Add(index + 3);
        }

        /// <summary>
        /// 释放动态网格
        /// </summary>
        internal void Release() => Object.Destroy(mesh);
    }
}
