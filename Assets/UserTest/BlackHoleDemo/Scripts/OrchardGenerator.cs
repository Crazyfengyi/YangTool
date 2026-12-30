using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace BlackHoleDemo
{
    /// <summary>
    /// 使用独立随机流在预留投弹走廊之间布置塔群
    /// </summary>
    internal static class OrchardGenerator
    {
        /// <summary>
        /// 固定种子时位置与选材都保持一致
        /// </summary>
        internal static OrchardStage Build(OrchardCampaign book, int seed)
        {
            Random random = new Random(seed);
            OrchardStage theme = book.stages[random.Next(book.stages.Length)];
            int count = random.Next(book.minimumTowers, Mathf.Max(book.minimumTowers, book.maximumTowers) + 1);
            int groups = Mathf.Clamp(count - 1, book.minimumChains, Mathf.Max(book.minimumChains, book.maximumChains));
            OrchardStage map = new OrchardStage
            {
                title = theme.title, style = theme.style, grass = theme.grass, duration = book.randomDuration,
                towers = new TowerSpec[count], chains = new ChainSpec[groups], paths = new PathSpec[6]
            };
            List<Vector2> slots = new List<Vector2>();
            for (int row = 0; row < 3; row++)
            for (int col = -1; col <= 1; col++)
                slots.Add(new Vector2(col * 6, -4.9f + 6.6f * row));
            for (int i = 0; i < count; i++)
            {
                Vector2 p = Take(slots, random);
                p.x += (float)random.NextDouble() * .24f - .12f;
                TowerShape shape = (TowerShape)random.Next(10);
                if (shape == TowerShape.Pyramid && Mathf.Abs(p.x) > 4) shape = TowerShape.Steps;
                if (shape == TowerShape.Heart && Mathf.Abs(p.x) > 4) shape = TowerShape.Donut;
                map.towers[i] = new TowerSpec(shape, p, random.Next(2, 5), (Flavor)random.Next(4));
            }
            slots.Clear();
            for (int row = 0; row < 4; row++)
            for (int col = -1; col <= 1; col++)
                if (row != 0 || col != 0) slots.Add(new Vector2(col * 6, -8.2f + row * 6.6f));
            for (int i = 0; i < groups; i++)
            {
                Vector2 p = Take(slots, random);
                map.chains[i] = new ChainSpec { points = new[] { p - Vector2.right * 1.18f, p + Vector2.right * 1.18f } };
            }
            for (int i = 0; i < map.paths.Length; i++)
            {
                map.paths[i] = new PathSpec
                {
                    shape = (PathShape)random.Next(6), density = random.Next(42, 76),
                    center = new Vector2(random.Next(-3, 4), -6 + i * 3.5f),
                    span = new Vector2(random.Next(5, 9), random.Next(2, 6)), flavor = (Flavor)random.Next(4)
                };
            }
            return map;
        }

        /// <summary>
        /// 不重复抽取候选位置
        /// </summary>
        private static Vector2 Take(List<Vector2> slots, Random random)
        {
            int index = random.Next(slots.Count);
            Vector2 point = slots[index];
            slots.RemoveAt(index);
            return point;
        }
    }
}
