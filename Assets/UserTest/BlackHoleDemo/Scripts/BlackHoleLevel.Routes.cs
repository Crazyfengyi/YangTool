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
            Vector2 point = new Vector2(x, z);
            foreach (Tower tower in towers)
                if (Overlaps(point, food.Radius, tower.Start, tower.Upper)) return;
            if (Overlaps(point, food.Radius, routeStart, items.Count)) return;
            float y = food == blueberry ? .194f : food == strawberry ? .273f :
                food == orange ? .12f : food == pineapple ? .16f : food == swirl ? .17f :
                food == pink || food == sky ? .135f : .305f;
            Place(food, x, y, z);
        }

        /// <summary>
        /// 根据物品的水平半径检查间隙
        /// </summary>
        private bool Overlaps(Vector2 point, float radius, int first, int end)
        {
            for (int i = first; i < end; i++)
            {
                Vector3 p = items[i].Position;
                float limit = radius + items[i].Radius + .012f;
                if ((new Vector2(p.x, p.z) - point).sqrMagnitude < limit * limit) return true;
            }
            return false;
        }
    }
}
