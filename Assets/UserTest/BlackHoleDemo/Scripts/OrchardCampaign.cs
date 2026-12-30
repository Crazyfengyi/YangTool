using System;
using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 主线地图和无限挑战的生成参数
    /// </summary>
    [CreateAssetMenu(menuName = "炸个大西瓜/关卡目录")]
    public sealed class OrchardCampaign : ScriptableObject
    {
        [SerializeField] internal OrchardStage[] stages; // 顺序即主线解锁顺序
        [SerializeField, Range(4, 8)] internal int minimumTowers = 4; // 随机最少塔数
        [SerializeField, Range(4, 8)] internal int maximumTowers = 8; // 随机最多塔数
        [SerializeField, Range(3, 6)] internal int minimumChains = 3; // 最少连爆组数
        [SerializeField, Range(3, 6)] internal int maximumChains = 6; // 最多连爆组数
        [SerializeField, Range(1, 24)] internal int attempts = 8; // 随机尝试次数
        [SerializeField, Range(600, 1000)] internal int itemLimit = 820; // 随机物品上限
        [SerializeField, Min(1)] internal int randomDuration = 60; // 无限挑战秒数
    }

    /// <summary>
    /// 单张地图的展示与两种玩法参数
    /// </summary>
    [Serializable]
    internal sealed class OrchardStage
    {
        public string title; // 关卡名称
        public Color grass; // 主题底色
        public GroundStyle style; // 装饰主题
        [Min(1)] public int duration = 60; // 回合秒数
        [Min(1)] public int donuts = 6; // 甜甜圈目标
        [Min(1)] public int melons = 1; // 黑洞西瓜目标
        public FlightObjective flight; // 飞机目标
        [Min(1)] public int destroy = 200; // 指定件数
        public TowerSpec[] towers; // 塔体布局
        public PathSpec[] paths; // 水果带
        public ChainSpec[] chains; // 各组炸药桶
        public bool classic; // 使用经典路线与城堡角楼
    }

    /// <summary>
    /// 场地装饰
    /// </summary>
    internal enum GroundStyle { Orchard, Mint, Tropical, Lavender, Melon, Classic }

    /// <summary>
    /// 塔体模板
    /// </summary>
    internal enum TowerShape { Pyramid, Cylinder, Fortress, Heart, CandyWall, Basket, Donut, Tropic, Jelly, Steps }

    /// <summary>
    /// 配料组合
    /// </summary>
    internal enum Flavor { Berry, Citrus, Candy, Donuts }

    /// <summary>
    /// 单座塔的摆放和夹层
    /// </summary>
    [Serializable]
    internal struct TowerSpec
    {
        public TowerShape shape; // 造型
        public Vector2 center; // 塔中心
        [Range(1, 5)] public int layers; // 可变层数
        public Flavor flavor; // 配料

        /// <summary>
        /// 创建塔体配置
        /// </summary>
        internal TowerSpec(TowerShape shape, Vector2 center, int layers, Flavor flavor)
        {
            this.shape = shape;
            this.center = center;
            this.layers = layers;
            this.flavor = flavor;
        }
    }

    /// <summary>
    /// 路线几何类型
    /// </summary>
    internal enum PathShape { Ring, Spiral, Wave, Diamond, DoubleRing, Curve, Heart, Line }

    /// <summary>
    /// 通过中心和两轴跨度描述一条可重复采样的路线
    /// </summary>
    [Serializable]
    internal struct PathSpec
    {
        public PathShape shape; // 曲线类型
        public Vector2 center; // 中心
        public Vector2 span; // 横纵半径
        [Range(4, 240)] public int density; // 候选点数
        public Flavor flavor; // 路线配色
    }

    /// <summary>
    /// 相邻桶组成的点火路线
    /// </summary>
    [Serializable]
    internal sealed class ChainSpec
    {
        public Vector2[] points; // 桶位
    }
}
