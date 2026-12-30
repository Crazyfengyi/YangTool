using System.Collections.Generic;
using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 按配置生成预览与正式回合共享的出生布局
    /// </summary>
    public sealed partial class BlackHoleLevel
    {
        private readonly Dictionary<SwallowableItem, Stack<SwallowableItem>> pool = new(); // 按原型分类的空闲物品
        private List<SwallowableItem> sources = new(); // 当前实例的原型
        private bool classic; // 经典地图使用固定路线
        private int limit; // 当前布局数量上限
        internal Vector2[] Barrels { get; private set; }
        internal int CastleCount { get; private set; }
        internal int DonutCount { get; private set; }
        internal int MelonCount { get; private set; }

        /// <summary>
        /// 从对应栈中取出可重新摆放的实例
        /// </summary>
        private SwallowableItem Rent(SwallowableItem prefab)
        {
            sources.Add(prefab);
            if (pool.TryGetValue(prefab, out var idle) && idle.Count > 0) return idle.Pop();
            return Instantiate(prefab, transform);
        }

        /// <summary>
        /// 清空物理状态的同时保留实例供下一张地图使用
        /// </summary>
        private void Recycle()
        {
            for (int i = 0; i < items.Count; i++)
            {
                items[i].Shatter();
                if (!pool.TryGetValue(sources[i], out var stack))
                    pool[sources[i]] = stack = new Stack<SwallowableItem>();
                stack.Push(items[i]);
            }
            items.Clear();
            sources.Clear();
            towers.Clear();
        }

        /// <summary>
        /// 检查随机布局并按确定顺序尝试备用种子
        /// </summary>
        internal OrchardStage Generate(OrchardCampaign book, int seed)
        {
            for (int i = 0; i < book.attempts; i++)
            {
                OrchardStage map = OrchardGenerator.Build(book, unchecked(seed + i * 104729));
                Build(map, book.itemLimit);
                if (!Legal(map)) continue;
                map.donuts = Mathf.Clamp(Mathf.RoundToInt(DonutCount * .14f), 6, 16);
                map.melons = (MelonCount + 1) / 2;
                return map;
            }
            OrchardStage fallback = book.stages[2];
            Build(fallback, book.itemLimit);
            return fallback;
        }

        /// <summary>
        /// 塔底圆形投影须位于场内 并避开其他塔底和桶
        /// </summary>
        internal bool Legal(OrchardStage map)
        {
            if (items.Count > limit || MelonCount != map.towers.Length || DonutCount < 6) return false;
            int berries = 0;
            for (int i = routeStart; i < castleStart; i++)
                if (items[i].Origin.z < -9 && (sources[i] == blueberry || sources[i] == strawberry)) berries++;
            if (berries < 30) return false;
            for (int t = 0; t < towers.Count; t++)
            {
                Tower tower = towers[t];
                for (int i = tower.Start; i < tower.End; i++)
                {
                    Vector3 p = items[i].Origin;
                    float r = items[i].Radius;
                    if (!Inside(p.x, p.z, r)) return false;
                    if (p.y < 1.5f && Reserved(items[i], false)) return false;
                    if (i >= tower.Upper) continue;
                    for (int j = 0; j < t; j++)
                        if (Overlaps(new Vector2(p.x, p.z), r, towers[j].Start, towers[j].Upper)) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 按完整半径预留场地边界
        /// </summary>
        private static bool Inside(float x, float z, float r)
        {
            return Mathf.Abs(x) + r < HalfWidth && Mathf.Abs(z) + r < HalfLength;
        }

        /// <summary>
        /// 先记录塔体和散件的初始点位 再统一复位刚体
        /// </summary>
        internal void Build(OrchardStage map, int maximum = 1200)
        {
            Recycle();
            limit = maximum;
            classic = map.classic;
            var points = new List<Vector2>();
            foreach (ChainSpec group in map.chains) points.AddRange(group.points);
            Barrels = points.ToArray();
            foreach (TowerSpec spec in map.towers)
                BuildTower(spec.center.x, spec.center.y, tower => Construct(tower, spec));
            routeStart = items.Count;
            if (classic) BuildRoutes();
            else Starter();
            foreach (PathSpec path in map.paths) Trace(path);
            castleStart = items.Count;
            CastleCount = 0;
            if (classic)
            {
                for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    // 墙端与菱形金字塔底部之间留出碰撞间距
                    BuildTower(x * 3.28f, z * 3.28f, Turret);
                    CastleCount++;
                }
            }
            DonutCount = MelonCount = 0;
            for (int i = 0; i < castleStart; i++)
            {
                if (items[i].Kind == FoodKind.Donut) DonutCount++;
                if (items[i].Kind == FoodKind.Melon) MelonCount++;
            }
            CreateShadows();
        }
    }
}
