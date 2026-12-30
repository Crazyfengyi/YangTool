using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 主题关卡的水果篮 甜甜圈柱 热带果盘 果冻塔与阶梯塔
    /// </summary>
    public sealed partial class BlackHoleLevel
    {
        /// <summary>
        /// 保留经典塔体的支撑面与层高
        /// </summary>
        private void Construct(Tower tower, TowerSpec spec)
        {
            switch (spec.shape)
            {
                case TowerShape.Pyramid: Pyramid(tower); return;
                case TowerShape.Cylinder: Cylinder(tower); return;
                case TowerShape.Fortress: Fortress(tower); return;
                case TowerShape.Heart: Heart(tower); return;
                case TowerShape.CandyWall: CandyWall(tower); return;
                case TowerShape.Steps: Steps(tower, spec); return;
            }
            float height = 0;
            int layers = spec.shape == TowerShape.Tropic ? spec.layers * 2 : spec.layers;
            for (int i = 0; i < layers; i++)
            {
                bool odd = (i + (int)spec.flavor) % 2 != 0;
                if (spec.shape == TowerShape.Donut)
                {
                    Ring(tower, odd ? pink : sky, 11, 1.70f, height + .135f);
                    Ring(tower, odd ? sky : pink, 5, .78f, height + .135f);
                    height += .27f;
                }
                else if (spec.shape == TowerShape.Jelly)
                {
                    for (int x = -2; x <= 2; x++)
                    for (int z = -2; z <= 2; z++)
                    {
                        if (Mathf.Abs(x) + Mathf.Abs(z) > 3) continue;
                        int color = (x + z + i + (int)spec.flavor + 6) % 3;
                        Stack(tower, color == 0 ? rubyJelly : color == 1 ? lemonJelly : grapeJelly,
                            x * .81f, height + .305f, z * .81f);
                    }
                    height += .61f;
                }
                else
                {
                    bool tropical = spec.shape == TowerShape.Tropic;
                    bool thin = tropical && i % 3 == 1;
                    SwallowableItem slice = thin ? orange : odd ? kiwi : pineapple;
                    float half = thin ? .12f : odd ? .145f : .16f;
                    Ring(tower, slice, 8, 1.52f, height + half);
                    Stack(tower, slice, 0, height + half, 0);
                    height += half * 2;
                }
                if (i == 0) tower.Upper = items.Count;
            }
            if (spec.shape == TowerShape.Tropic || spec.shape == TowerShape.Basket)
                Ring(tower, strawberry, 16, 1.52f, height + .275f);
            if (spec.shape == TowerShape.Jelly) Ring(tower, swirl, 11, 1.32f, height + .17f);
            Stack(tower, melon, 0, height + .79f, 0);
        }

        /// <summary>
        /// 交错收窄的果片方台
        /// </summary>
        private void Steps(Tower tower, TowerSpec spec)
        {
            float y = 0;
            for (int i = 0; i < spec.layers; i++)
            {
                bool lime = (i + (int)spec.flavor) % 2 == 0;
                float half = lime ? .145f : .16f;
                Grid(tower, lime ? kiwi : pineapple, Mathf.Max(1, 4 - i), 1.16f, y + half);
                if (i == 0) tower.Upper = items.Count;
                y += half * 2;
            }
            Stack(tower, melon, 0, y + .79f, 0);
        }
    }
}
