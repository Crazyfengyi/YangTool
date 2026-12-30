using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 使用塔中心局部坐标搭建五种可拆解的食物结构
    /// </summary>
    public sealed partial class BlackHoleLevel
    {
        /// <summary>
        /// 在相对塔心的位置放置一件食物
        /// </summary>
        private void Stack(Tower tower, SwallowableItem food, float x, float y, float z)
        {
            Place(food, tower.Center.x + x, y, tower.Center.y + z);
        }

        /// <summary>
        /// 铺设方阵或绕中心旋转四十五度的菱形阵列
        /// </summary>
        private void Grid(Tower tower, SwallowableItem food, int width, float pitch, float y, bool diamond = false)
        {
            float half = (width - 1) * .5f;
            for (int row = 0; row < width; row++)
            for (int col = 0; col < width; col++)
            {
                float x = (col - half) * pitch;
                float z = (row - half) * pitch;
                if (diamond) Stack(tower, food, (x - z) * .707107f, y, (x + z) * .707107f);
                else Stack(tower, food, x, y, z);
            }
        }

        /// <summary>
        /// 在切片夹层沿圆周码放水果
        /// </summary>
        private void Ring(Tower tower, SwallowableItem food, int count, float radius, float y)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                Stack(tower, food, radius * Mathf.Cos(angle), y, radius * Mathf.Sin(angle));
            }
        }

        /// <summary>
        /// 围绕中央金字塔砌出带垛口的双向城墙和西瓜角楼
        /// </summary>
        private void Turret(Tower tower)
        {
            float x = -Mathf.Sign(tower.Center.x);
            float z = -Mathf.Sign(tower.Center.y);
            for (int layer = 0; layer < 5; layer++)
            {
                float y = .145f + layer * .29f;
                Stack(tower, kiwi, 0, y, 0);
                for (int i = 1; i <= 2; i++)
                {
                    Stack(tower, kiwi, x * i * 1.07f, y, 0);
                    Stack(tower, kiwi, 0, y, z * i * 1.07f);
                }
                if (layer == 0) tower.Upper = items.Count;
            }
            for (int i = 1; i <= 2; i++)
            {
                Stack(tower, i == 1 ? lemonJelly : rubyJelly, x * i * 1.07f, 1.755f, 0);
                Stack(tower, i == 1 ? lemonJelly : rubyJelly, 0, 1.755f, z * i * 1.07f);
            }
            for (int i = 0; i < 6; i++) Stack(tower, pineapple, 0, 1.61f + .32f * i, 0);
            Stack(tower, melon, 0, 4.16f, 0);
        }

        /// <summary>
        /// 中心菱形金字塔用草莓冠围住西瓜
        /// </summary>
        private void Pyramid(Tower tower)
        {
            Grid(tower, kiwi, 5, 1.065f, .145f, true);
            tower.Upper = items.Count;
            Grid(tower, pineapple, 4, 1.145f, .45f, true);
            Grid(tower, pineapple, 4, 1.145f, .77f, true);
            Grid(tower, orange, 3, .95f, 1.05f, true);
            Grid(tower, orange, 3, .95f, 1.29f, true);
            Ring(tower, strawberry, 11, 1.09f, 1.685f);
            Stack(tower, sky, 0, 1.545f, 0);
            Stack(tower, pink, 0, 1.815f, 0);
            Stack(tower, melon, 0, 2.74f, 0);
        }

        /// <summary>
        /// 左上圆柱塔以切片与浆果相间组成多层夹心
        /// </summary>
        private void Cylinder(Tower tower)
        {
            Ring(tower, kiwi, 8, 1.39f, .145f);
            Stack(tower, kiwi, 0, .145f, 0);
            tower.Upper = items.Count;
            Ring(tower, pineapple, 7, 1.39f, .45f);
            Stack(tower, pineapple, 0, .45f, 0);
            Ring(tower, strawberry, 14, 1.39f, .885f);
            Stack(tower, rubyJelly, 0, .915f, 0);
            Ring(tower, orange, 9, 1.39f, 1.276f);
            Stack(tower, orange, 0, 1.34f, 0);
            Ring(tower, kiwi, 8, 1.39f, 1.541f);
            Stack(tower, kiwi, 0, 1.605f, 0);
            Ring(tower, blueberry, 18, 1.39f, 1.88f);
            Stack(tower, swirl, 0, 1.92f, 0);
            Ring(tower, pineapple, 7, 1.39f, 2.234f);
            Stack(tower, pineapple, 0, 2.25f, 0);
            Ring(tower, strawberry, 13, 1.27f, 2.67f);
            Stack(tower, lemonJelly, 0, 2.715f, 0);
            Stack(tower, melon, 0, 3.81f, 0);
        }

        /// <summary>
        /// 右上绿色方堡带有橙片台阶和四个果冻角塔
        /// </summary>
        private void Fortress(Tower tower)
        {
            Grid(tower, kiwi, 5, 1.06f, .145f);
            tower.Upper = items.Count;
            Grid(tower, kiwi, 5, 1.06f, .435f);
            Grid(tower, orange, 4, .96f, .70f);
            Grid(tower, orange, 4, .96f, .94f);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Stack(tower, grapeJelly, x * 2.12f, .885f, z * 2.12f);
                Stack(tower, strawberry, x * 2.12f, 1.465f, z * 2.12f);
            }
            Grid(tower, lemonJelly, 3, .84f, 1.365f);
            Ring(tower, blueberry, 14, 1.15f, 1.864f);
            Stack(tower, melon, 0, 2.46f, 0);
        }

        /// <summary>
        /// 左下双色爱心叠三层并保留顶部凹口
        /// </summary>
        private void Heart(Tower tower)
        {
            string[] rows = { ".PP.PP.", "PBBPBBP", "PBBBBBP", ".PBBBP.", "..PBP..", "...P..." };
            for (int layer = 0; layer < 3; layer++)
            {
                for (int row = 0; row < rows.Length; row++)
                for (int col = 0; col < rows[row].Length; col++)
                {
                    char token = rows[row][col];
                    if (token == '.') continue;
                    bool isPink = (token == 'P') != (layer == 1);
                    Stack(tower, isPink ? pink : sky, (col - 3) * .902f, .135f + layer * .27f, (2.5f - row) * .902f);
                }
                if (layer == 0) tower.Upper = items.Count;
            }
            Stack(tower, melon, 0, 1.6f, .451f);
        }

        /// <summary>
        /// 右下糖果墙用两排交错色果冻和卷心糖组成阶梯
        /// </summary>
        private void CandyWall(Tower tower)
        {
            SwallowableItem[] colors = { rubyJelly, lemonJelly, grapeJelly };
            for (int layer = 0; layer < 4; layer++)
            {
                int width = layer < 2 ? 3 : 5 - layer;
                for (int col = -width; col <= width; col++)
                for (int row = 0; row < 2; row++)
                {
                    int index = (col + 3 + layer + row) % colors.Length;
                    Stack(tower, colors[index], col * .79f, .305f + layer * .61f, row * .8f - .4f);
                    if (layer > 0 && Mathf.Abs(col) == width)
                    {
                        // 第二 三层同宽 两颗卷心糖叠在第三层外沿
                        float top = layer == 1 ? 3 * .61f + .51f : (layer + 1) * .61f + .17f;
                        Stack(tower, swirl, col * .79f, top, row * .8f - .4f);
                    }
                }
                if (layer == 0) tower.Upper = items.Count;
            }
            Stack(tower, orange, 0, 2.56f, 0);
            Stack(tower, melon, 0, 3.47f, 0);
        }
    }
}
