using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 铺设连接五座塔的收集路线
    /// </summary>
    public sealed partial class BlackHoleLevel
    {
        /// <summary>
        /// 优先保留出生路线与对称的甜甜圈阵列
        /// </summary>
        private void BuildRoutes()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 7; i++)
                {
                    float x = side * (.47f + i * .47f);
                    Scatter(blueberry, x, -10.34f + .33f * i);
                    Scatter(strawberry, x, -11.18f + .33f * i);
                }
                for (int i = 0; i < 6; i++)
                    Scatter(i % 2 == 0 ? sky : pink, side * .98f, -9.05f + i * .93f);
            }
            Diamond(4.65f, 7, pink);
            Diamond(5.95f, 9, sky);
            Circle(-5.5f, 7, 2.72f, 17, orange, orange);
            Circle(-5.5f, -7, 3.55f, 24, rubyJelly, lemonJelly);
            for (int i = -3; i <= 3; i++)
            {
                float offset = i * 1.04f;
                Scatter(strawberry, 5.5f + offset, 10.42f);
                Scatter(blueberry, 5.5f + offset, 11.19f);
                Scatter(blueberry, 8.86f, 7 + offset);
                Scatter(strawberry, 2.14f, 7 + offset);
            }
            for (int i = 0; i < 17; i++)
            {
                float theta = i * .83f;
                float r = 2.12f - i * .087f;
                Scatter(swirl, 5.5f + Mathf.Cos(theta) * r, -10.24f + Mathf.Sin(theta) * r);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -4; i <= 4; i++)
                {
                    Scatter(i % 2 == 0 ? orange : pineapple, side * 7.85f, i * 1.07f);
                    Scatter(i % 2 == 0 ? strawberry : blueberry, side * .68f, 8.75f + i * .78f);
                }
            }
        }

        /// <summary>
        /// 在相邻的四个顶点之间均分菱形边线
        /// </summary>
        private void Diamond(float radius, int steps, SwallowableItem food)
        {
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Scatter(food, x * radius * t, z * radius * (1f - t));
            }
        }

        /// <summary>
        /// 沿圆形路线交替摆放两种食物
        /// </summary>
        private void Circle(float x, float z, float radius, int count, SwallowableItem a, SwallowableItem b)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                Scatter(i % 2 == 0 ? a : b, x + radius * Mathf.Cos(angle), z + radius * Mathf.Sin(angle));
            }
        }

        /// <summary>
        /// 避让底层支撑和先布置的路线 防止开局挤飞
        /// </summary>
        private void Scatter(SwallowableItem food, float x, float z)
        {
            if (items.Count >= limit) return;
            Vector2 point = new Vector2(x, z);
            float y = HalfHeight(food);
            foreach (Tower tower in towers)
            {
                // 随机路线还需避开上层悬出的果片
                int end = classic ? tower.Upper : tower.End;
                if (Overlaps(point, food.Radius, tower.Start, end, y * 2)) return;
            }
            if (Overlaps(point, food.Radius, routeStart, items.Count)) return;
            Place(food, x, y, z);
        }

        /// <summary>
        /// 沿用各层码放时的半高 判断地面散件上方的净空
        /// </summary>
        private float HalfHeight(SwallowableItem food)
        {
            if (food == blueberry) return .194f;
            if (food == strawberry) return .273f;
            if (food == orange) return .12f;
            if (food == pineapple) return .16f;
            if (food == kiwi) return .145f;
            if (food == swirl) return .17f;
            if (food == pink || food == sky) return .135f;
            return food == melon ? .79f : .305f;
        }

        /// <summary>
        /// 根据物品的水平半径检查间隙
        /// </summary>
        private bool Overlaps(Vector2 point, float radius, int first, int end, float height = float.PositiveInfinity)
        {
            for (int i = first; i < end; i++)
            {
                Vector3 p = items[i].Origin;
                if (p.y > height && p.y - HalfHeight(sources[i]) >= height) continue;
                float limit = radius + items[i].Radius + .012f;
                if ((new Vector2(p.x, p.z) - point).sqrMagnitude < limit * limit) return true;
            }
            return false;
        }

        /// <summary>
        /// 出发区的浆果弧线可在到达第一座塔前吃够三十颗
        /// </summary>
        private void Starter()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 10; i++)
                {
                    float x = side * (.55f + i * .59f);
                    float z = -10.52f + Mathf.Sin(i * .35f) * .6f;
                    Scatter(blueberry, x, z);
                    Scatter(strawberry, x, z - .7f);
                }
                for (int i = 0; i < 8; i++)
                {
                    float x = side * (.64f + i * 1.04f);
                    Scatter(i % 2 == 0 ? sky : pink, x, -8.92f);
                    Scatter(i % 2 == 0 ? pink : sky, x, -12.12f);
                }
                for (int i = 0; i < 6; i++) Scatter(blueberry, side * .25f, -9.72f + .46f * i);
            }
        }

        /// <summary>
        /// 使用归一化曲线采样并沿途交替放置食物
        /// </summary>
        private void Trace(PathSpec path)
        {
            for (int i = 0; i < path.density; i++)
            {
                float t = (float)i / path.density;
                float a = t * Mathf.PI * 2;
                float x = Mathf.Cos(a);
                float z = Mathf.Sin(a);
                switch (path.shape)
                {
                    case PathShape.Diamond:
                        float scale = 1 / (Mathf.Abs(x) + Mathf.Abs(z));
                        x *= scale;
                        z *= scale;
                        break;
                    case PathShape.Spiral:
                        x = Mathf.Cos(3 * a) * t;
                        z = Mathf.Sin(3 * a) * t;
                        break;
                    case PathShape.DoubleRing:
                        x = .48f * Mathf.Cos(a * 2) + (t < .5f ? -.52f : .52f);
                        z = Mathf.Sin(a * 2);
                        break;
                    case PathShape.Wave:
                        x = Mathf.Sin(2 * a);
                        z = 2 * t - 1;
                        break;
                    case PathShape.Curve:
                        x = t * 2 - 1;
                        z = 1 - x * x;
                        break;
                    case PathShape.Line:
                        x = z = t * 2 - 1;
                        break;
                    case PathShape.Heart:
                        x = z * z * z;
                        z = (13 * Mathf.Cos(a) - 5 * Mathf.Cos(2 * a) - 2 * Mathf.Cos(3 * a) - Mathf.Cos(4 * a)) / 17;
                        break;
                }
                Vector2 p = path.center + Vector2.Scale(path.span, new Vector2(x, z));
                // 出生区只保留预设浆果带 避免随机散件悬在初始洞口
                if (p.y < -9.45f && Mathf.Abs(p.x) < 1.15f) continue;
                SwallowableItem food = path.flavor switch
                {
                    Flavor.Berry => i % 2 == 0 ? blueberry : strawberry,
                    Flavor.Citrus => i % 2 == 0 ? pineapple : orange,
                    Flavor.Candy => i % 3 == 0 ? swirl : i % 2 == 0 ? rubyJelly : grapeJelly,
                    _ => i % 2 == 0 ? sky : pink
                };
                if (Inside(p.x, p.y, food.Radius)) Scatter(food, p.x, p.y);
            }
        }
    }
}
