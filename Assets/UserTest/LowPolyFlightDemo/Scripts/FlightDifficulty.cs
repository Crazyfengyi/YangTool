using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 敌方弹种与概率表列顺序一致 子弹仅由母弹释放
    /// </summary>
    internal enum FlightThreat
    {
        Normal, // 普通
        Fast, // 极速
        Heavy, // 重装
        Snake, // 灵蛇
        Carrier, // 分裂母弹
        Elite, // 精英
        Fragment // 分裂小弹
    }

    /// <summary>
    /// 单枚导弹的基础属性和奖励
    /// </summary>
    internal readonly struct FlightWarhead
    {
        internal readonly float Speed; // 飞行速度
        internal readonly float Turn; // 最大转速
        internal readonly int Life; // 初始耐久
        internal readonly float Radius; // 碰撞半径
        internal readonly int Kill; // 击毁分
        internal readonly int Dodge; // 躲避分
        internal readonly int Xp; // 击毁经验

        /// <summary>
        /// 记录一个弹种的基础配置
        /// </summary>
        internal FlightWarhead(float speed, float turn, int life, float radius, int kill, int dodge, int xp)
        {
            Speed = speed;
            Turn = turn;
            Life = life;
            Radius = radius;
            Kill = kill;
            Dodge = dodge;
            Xp = xp;
        }
    }

    /// <summary>
    /// 按本局战斗秒数计算来袭密度 弹种分布和无尽强化
    /// </summary>
    internal static class FlightDifficulty
    {
        private static readonly FlightWarhead[] Types =
        {
            new(16, 85, 1, .49f, 100, 200, 10), // 普通弹沿用原有调参入口
            new(24, 65, 1, .4f, 150, 300, 12), // 极速
            new(14, 75, 5, .7f, 250, 250, 18), // 重装
            new(18, 145, 2, .48f, 200, 350, 15), // 灵蛇
            new(16, 80, 2, .62f, 200, 300, 15), // 分裂
            new(20, 120, 10, .8f, 500, 600, 30), // 精英
            new(19, 72, 1, .32f, 30, 50, 2) // 小弹
        };

        private static readonly int[] Seconds = { 0, 30, 60, 90, 120, 180, 240, 300 }; // 阶段起点
        private static readonly int[] Limits = { 4, 6, 8, 10, 12, 15, 18, 20 }; // 在场总数
        private static readonly float[] Intervals = { 4, 2.75f, 1.5f, 1.2f, 1, .8f, .65f, .5f }; // 发射间隔
        private static readonly int[,] Weights =
        {
            { 100, 0, 0, 0, 0, 0 }, // 起飞
            { 80, 20, 0, 0, 0, 0 }, // 30 秒
            { 65, 25, 10, 0, 0, 0 }, // 60 秒
            { 50, 25, 15, 10, 0, 0 }, // 90 秒
            { 40, 20, 20, 15, 5, 0 }, // 120 秒
            { 30, 20, 20, 15, 10, 5 }, // 180 秒
            { 22, 20, 23, 18, 12, 5 }, // 240 秒
            { 15, 20, 25, 20, 15, 5 } // 300 秒
        };

        /// <summary>
        /// 查询基础属性
        /// </summary>
        internal static FlightWarhead Stats(FlightThreat type) => Types[(int)type];

        /// <summary>
        /// 查找最近经过的阶段
        /// </summary>
        private static int Stage(float time)
        {
            int stage = Seconds.Length - 1;
            while (stage > 0 && time < Seconds[stage])
                stage--;
            return stage;
        }

        /// <summary>
        /// 分裂小弹和特殊波次共用在场上限
        /// </summary>
        internal static int Limit(float time) => Limits[Stage(time)];

        /// <summary>
        /// 平滑过渡相邻阶段的发射间隔
        /// </summary>
        internal static float Interval(float time, float initial, float final)
        {
            int stage = Stage(time);
            if (stage == Seconds.Length - 1)
                return final;
            float t = Mathf.InverseLerp(Seconds[stage], Seconds[stage + 1], time);
            float seconds = Mathf.Lerp(Intervals[stage], Intervals[stage + 1], t);
            return Mathf.Lerp(final, initial, Mathf.InverseLerp(.5f, 4, seconds));
        }

        /// <summary>
        /// 按阶段权重抽取常规来袭类型
        /// </summary>
        internal static FlightThreat Roll(float time)
        {
            int stage = Stage(time);
            int roll = Random.Range(0, 100);
            for (int i = 0; i < 6; i++)
            {
                roll -= Weights[stage, i];
                if (roll < 0)
                    return (FlightThreat)i;
            }
            return FlightThreat.Normal;
        }

        /// <summary>
        /// 五分钟后每满三十秒升一级
        /// </summary>
        internal static int Endless(float time) => Mathf.Max(0, Mathf.FloorToInt((time - 300) / 30));

        /// <summary>
        /// 耐久成长在生成时取整 普通弹始终一击可破
        /// </summary>
        internal static int Life(FlightThreat type, int level)
        {
            int life = Stats(type).Life;
            if (type == FlightThreat.Heavy || type == FlightThreat.Elite)
                life += (life * Mathf.Min(level, 10) + 5) / 10;
            return life;
        }
    }
}
