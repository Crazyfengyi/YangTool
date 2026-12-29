using UnityEngine;
using static YangTools.Demos.RiftTrack.OrbitMath;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 构造固定种子的沙漠地貌与双轨道
    /// </summary>
    internal static class OrbitDunes
    {
        private static readonly int[] Sand = { 0xf4c685, 0xf2bd7e, 0xefb878, 0xeeb476, 0xf7c88c, 0xf2bf83 }; // 沙面
        private static readonly int[] Cliff = { 0xbc6745, 0xb55c40, 0xc8754d, 0xd37a50, 0xca7046 }; // 外围赤岩

        /// <summary>
        /// 地貌仅在场景初始化时生成一次
        /// </summary>
        internal static void Build(OrbitMesh m)
        {
            var rng = new System.Random(1245);
            Vector2 center = Vector2.zero;
            m.Begin();
            m.Box(center, Vector2.right, 5000, 5000, 0xb4573e);
            const int sides = 54;
            var previous = new Vector2[sides];
            var next = new Vector2[sides];
            for (int row = 1; row <= 10; row++)
            {
                for (int i = 0; i < sides; i++)
                {
                    float r = row <= 4 ? row * 70 + rng.Next(-23, 16) : row == 5 ? 304 : 333 + 114 * (row - 6) + rng.Next(-19, 20);
                    next[i] = Unit(i * Mathf.PI * 2 / sides + .04f * (row % 2)) * r;
                }
                int[] palette = row < 6 ? Sand : Cliff;
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    m.Tri(previous[i], next[i], next[j], palette[rng.Next(palette.Length)]);
                    m.Tri(previous[i], previous[j], next[j], palette[rng.Next(palette.Length)]);
                }
                (previous, next) = (next, previous);
            }
            for (int i = 0; i < 430; i++)
            {
                Vector2 p = new Vector2(rng.Next(-510, 510), rng.Next(-750, 750));
                float r = p.magnitude;
                if (r < 56 || r > 257 && r < 326) continue;
                if (r < 265)
                {
                    m.Box(p, Unit(-.28f), rng.Next(2, 12), rng.Next(1, 4), i % 2 == 0 ? 0xe4a76c : 0xffda9c);
                    continue;
                }
                int size = rng.Next(4, 28);
                m.Disc(p + Vector2.down * size * .38f, size * 1.12f, 0x9f493b, 6);
                if (i % 12 == 0) Cactus(m, p);
                else m.Prism(p, size, size * .78f, 6, 0xf29359, 0x883e36, 0xc95d3e, i);
            }
            m.Depth = 40;
            m.Arc(new Vector2(0, -7), Track, 42, 0x9e533f, count: 128);
            m.Arc(center, Track, 39, 0x483744, count: 128);
            m.Arc(center, Track, 32, 0x75545a, count: 128);
            for (int i = 0; i < 108; i++)
            {
                Vector2 d = Unit(i * Mathf.PI / 54);
                m.Box(d * Track, d, 35, 9, 0x392e3a);
                m.Box(d * Track, d, 33, 6, i % 3 == 0 ? 0x936654 : 0x9c705b);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                m.Arc(center, Track + i * 12, 6, 0x293446, count: 128);
                m.Arc(center, Track + i * 12, 3, 0xc0c8c8, count: 128);
            }
            for (int i = 0; i < 12; i++)
            {
                Vector2 d = Unit(i * Step / 2);
                m.Box(d * Track, d, 36, 11, 0x343345);
                m.Box(d * Track, d, 22, 6, 0xf9b64c);
                m.Box(d * 258, d, 9, 3, 0xd5965e);
            }
            m.Commit();
        }

        /// <summary>
        /// 仙人掌用斜向投影和切面形成剪影
        /// </summary>
        private static void Cactus(OrbitMesh m, Vector2 p)
        {
            m.Disc(p, 12, 0x914537, 6);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 offset = new Vector2(i * 9, i == 0 ? 8 : 3);
                m.Prism(p + offset, i == 0 ? 9 : 6, i == 0 ? 56 : 30 + i * 8, 6, 0xb8d37f, 0x27655a, 0x4b9169);
            }
        }
    }
}
