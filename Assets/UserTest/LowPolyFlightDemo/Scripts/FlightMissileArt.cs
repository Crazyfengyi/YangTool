using System.Collections.Generic;
using UnityEngine;
using static YangTools.Demos.FlightThreat;

namespace YangTools.Demos
{
    /// <summary>
    /// 按弹种预建共享低多边形弹体与闪白网格 沿用预制体的喷口和顶点色材质
    /// </summary>
    internal sealed class FlightMissileArt
    {
        private static readonly Color32[] Paint =
        {
            new(32, 78, 158, 255), new(245, 48, 60, 255), new(249, 120, 26, 255),
            new(146, 67, 244, 255), new(19, 174, 97, 255), new(39, 35, 64, 255), new(81, 201, 63, 255)
        };
        private static readonly Color32 Gold = new(255, 193, 40, 255); // 金色装甲
        private static readonly Color32 Dark = new(35, 47, 81, 255); // 喷口与腰带
        private static readonly Color32 Pale = new(239, 251, 255, 255); // 识别条
        private readonly Mesh[] models = new Mesh[Paint.Length]; // 各型网格
        private readonly Mesh[] white = new Mesh[Paint.Length]; // 白色闪光
        private Mesh blueJet; // 电磁干扰尾焰
        private readonly List<Vector3> vertices = new(); // 三角面顶点
        private readonly List<Color32> colors = new(); // 逐面色
        private readonly List<int> indices = new(); // 面索引

        /// <summary>
        /// 普通弹一击即毁 无需生成替换模型
        /// </summary>
        internal FlightMissileArt()
        {
            for (int i = 1; i < Paint.Length; i++)
            {
                FlightThreat type = (FlightThreat)i;
                vertices.Clear();
                indices.Clear();
                colors.Clear();
                Build(type, Paint[i]);
                Mesh mesh = new Mesh { name = type.ToString() };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(indices, 0);
                mesh.SetColors(colors);
                mesh.RecalculateNormals();
                models[i] = mesh;
                white[i] = Object.Instantiate(mesh);
                for (int j = 0; j < colors.Count; j++)
                    colors[j] = Pale;
                white[i].SetColors(colors);
            }
        }

        /// <summary>
        /// 返回弹种网格
        /// </summary>
        internal Mesh Model(FlightThreat type) => models[(int)type];

        /// <summary>
        /// 从原始尾焰预制一份蓝色网格供导弹池共用
        /// </summary>
        internal Mesh BlueJet(Mesh original)
        {
            if (blueJet != null)
                return blueJet;
            blueJet = Object.Instantiate(original);
            blueJet.name = "Ion exhaust";
            Color32[] tint = blueJet.colors32;
            for (int i = 0; i < tint.Length; i++)
                tint[i] = tint[i].g > 155 ? new Color32(94, 249, 255, 0) : new Color32(12, 88, 255, 0);
            blueJet.colors32 = tint;
            return blueJet;
        }

        /// <summary>
        /// 返回受击网格
        /// </summary>
        internal Mesh White(FlightThreat type) => white[(int)type];

        /// <summary>
        /// 按弹种调整包括尾焰在内的整体尺寸
        /// </summary>
        internal static float Scale(FlightThreat type) => type switch
        {
            Heavy => 1.18f,
            Elite => 1.42f,
            Carrier => 1.12f,
            Fragment => .61f,
            _ => 1
        };

        /// <summary>
        /// 按头锥 装甲段和尾翼组合弹体
        /// </summary>
        private void Build(FlightThreat type, Color32 paint)
        {
            float width = type switch { Fast => .24f, Heavy => .53f, Elite => .48f, Carrier => .42f, _ => .33f };
            Color32 trim = type == Elite || type == Heavy ? Gold : Pale;
            Tube(0, -1.12f, -.87f, .23f, width, Dark);
            Tube(0, -.87f, -.65f, width, width, trim);
            Tube(0, -.65f, .31f, width, width, paint);
            Tube(0, .31f, .49f, width, width, type == Heavy ? Dark : trim);
            Tube(0, .49f, type == Fast ? 1.65f : 1.18f, width, .02f, type == Elite ? Gold : paint);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float span = type == Fast ? .56f : type == Elite ? 1.12f : .83f;
                Fin(sign, -.99f, span, paint);
                if (type == Snake || type == Elite)
                    Fin(sign, -.39f, span * .82f, type == Elite ? Gold : paint);
                if (type == Heavy)
                    Tube(.46f * sign, -.73f, .29f, .13f, .16f, paint);
                if (type != Carrier)
                    continue;
                float x = sign * .42f;
                Tube(x, -.56f, .44f, .16f, .18f, paint);
                Tube(x, .44f, .87f, .18f, 0, Gold);
            }
        }

        /// <summary>
        /// 生成有棱线的后掠翼
        /// </summary>
        private void Fin(int side, float tail, float span, Color32 tint)
        {
            Vector3 a = new Vector3(.12f * side, 0, tail);
            Vector3 b = new Vector3(span * side, 0, tail - .16f);
            Vector3 c = new Vector3(.16f * side, 0, tail + .82f);
            Vector3 d = (a + b + c) / 3 + Vector3.up * .19f;
            Face(a, b, d, tint);
            Face(b, c, d, tint);
            Face(c, a, d, tint);
        }

        /// <summary>
        /// 生成沿弹体前向的八棱台
        /// </summary>
        private void Tube(float x, float z, float end, float r, float tip, Color32 color)
        {
            Vector3 start = new Vector3(x, 0, z);
            Vector3 finish = new Vector3(x, 0, end);
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = Quaternion.Euler(0, 0, i * 45) * Vector3.right;
                Vector3 b = Quaternion.Euler(0, 0, (i + 1) * 45) * Vector3.right;
                Face(start + a * r, start + b * r, finish + a * tip, color);
                if (tip > 0)
                    Face(start + b * r, finish + b * tip, finish + a * tip, color);
            }
        }

        /// <summary>
        /// 独立顶点保证相邻三角面保留硬边
        /// </summary>
        private void Face(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            for (int i = 0; i < 3; i++)
            {
                indices.Add(indices.Count);
                colors.Add(color);
            }
        }

        /// <summary>
        /// 离开场景时释放运行时网格
        /// </summary>
        internal void Release()
        {
            Object.Destroy(blueJet);
            for (int i = 1; i < models.Length; i++)
            {
                Object.Destroy(models[i]);
                Object.Destroy(white[i]);
            }
        }
    }
}
