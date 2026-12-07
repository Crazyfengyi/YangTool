using System;
using System.Collections.Generic;
using UnityEngine;

namespace YangTools.DamageNumbers
{
    /// <summary>
    /// 管理命中与连击并计算当前画面的跳字数据
    /// </summary>
    internal sealed class DamageNumberTimeline
    {
        internal const double Stop = 0.075; // 暴击顿帧秒数
        internal const double ChainGap = 0.36; // 连击间隔上限
        private const double ReferenceHistory = 2.6; // 连续顿帧时保留的最短历史窗口
        private static readonly float[] SlotX = { -90, 80, -30, 120 }; // 交错槽位横坐标
        private static readonly float[] SlotY = { 0, 40, 80, 20 }; // 交错槽位纵坐标

        /// <summary>
        /// 当前连击的累计状态
        /// </summary>
        internal sealed class Chain
        {
            internal Hit Last; // 最后一次命中
            internal double Sum; // 已累计伤害
            internal double Before; // 最后一击之前的累计值
            internal int Count; // 连击次数
            internal double ExpectedEnd; // 已排定的连击结束时间
        }

        /// <summary>
        /// 带出生时间和锚点的一次命中
        /// </summary>
        internal struct Hit
        {
            internal int Index; // 确定性的命中编号
            internal double Time; // 命中原始时间
            internal double WarpedTime; // 排除顿帧后的时间
            internal double Amount; // 已结算伤害
            internal bool Critical; // 是否暴击
            internal bool Tick; // 是否连击分段
            internal Vector2 Anchor; // 矩形内的归一化坐标
            internal Chain Chain; // 所属的连击
            internal float Jx; // 横向随机偏移
            internal float Jy; // 纵向随机偏移
            internal string Text; // 缓存的数值文本
            internal DamageNumberFormat Format; // 文本所用格式
        }

        /// <summary>
        /// 一条待绘制的跳字指令
        /// </summary>
        internal struct Number
        {
            internal Hit Hit; // 数字来源
            internal Vector2 Offset; // 相对于命中点的位移
            internal float Size; // 参考字号
            internal float Scale; // 动画缩放
            internal float Alpha; // 透明度
            internal float Rotation; // Z 轴角度
            internal bool Critical; // 当前档位是否展示暴击样式
            internal bool Secondary; // 是否为 L7 淡显数字
        }

        /// <summary>
        /// 连击总数的滚动和结束表现
        /// </summary>
        internal struct Total
        {
            internal Hit Hit; // 最近一击
            internal int Count; // 当前连击次数
            internal double Value; // 当前滚动数值
            internal float Size; // 参考字号
            internal float Scale; // 动画缩放
            internal float Alpha; // 透明度
            internal float Rise; // 收尾上浮距离
            internal float Gold; // 金色渐变进度
            internal bool Slam; // 是否进入砸落高光阶段
        }

        private readonly List<Hit> hits = new(); // 活跃命中
        private readonly Dictionary<int, Chain> chains = new(); // 每个目标最近的连击
        private readonly List<int> expiredTargets = new(); // 待移除的目标
        private readonly List<int> scores = new(); // L7 排序索引
        private readonly Comparison<int> compareScores; // 缓存排序委托
        private readonly List<Number> numbers = new(); // 跳字输出缓冲
        private readonly List<Total> totals = new(); // 连击总数输出缓冲
        private double endedStops; // 已结束的顿帧时长
        private double stopStart; // 当前顿帧起点
        private double stopEnd; // 当前顿帧终点
        private int serial; // 下一个自动命中编号

        internal List<Number> Numbers => numbers;
        internal List<Total> Totals => totals;

        /// <summary>
        /// 创建独立时间轴
        /// </summary>
        internal DamageNumberTimeline()
        {
            compareScores = CompareScores;
        }

        #region 时间轴

        /// <summary>
        /// 从命中编号生成稳定随机值
        /// </summary>
        internal static double Hash(int index, int seed)
        {
            unchecked
            {
                uint value = (uint)(index * 374761393 + seed * 668265263); // 哈希种子
                value = (value ^ (value >> 13)) * 1274126177u;
                return (value ^ (value >> 16)) / 4294967296d;
            }
        }

        /// <summary>
        /// 记录一次命中并延续该目标当前连击
        /// </summary>
        internal void Add(double time, Vector2 anchor, double amount, bool critical, bool tick,
            int target, double expectedEnd, int? index)
        {
            if (double.IsNaN(amount) || double.IsInfinity(amount) || amount < 0)
                return;

            if (!chains.TryGetValue(target, out Chain chain) || time - chain.Last.Time > ChainGap + 1e-9)
            {
                chain = new Chain();
                chains[target] = chain;
            }

            int id = index ?? serial++; // 当前命中编号
            var hit = new Hit
            {
                Index = id, Time = time, WarpedTime = Warp(time), Anchor = anchor,
                Amount = amount, Critical = critical, Tick = tick, Chain = chain,
                Jx = (float)(2 * Hash(id, 12) - 1), Jy = (float)(2 * Hash(id, 14) - 1)
            }; // 命中快照

            chain.Before = chain.Sum;
            chain.Sum = Math.Min(double.MaxValue, chain.Sum + amount);
            chain.Count++;
            chain.ExpectedEnd = Math.Max(chain.ExpectedEnd, Math.Max(time, expectedEnd));
            // 末次命中单独保存坐标和时间 避免与连击互相引用
            chain.Last = hit;
            chain.Last.Chain = null;
            hits.Add(hit);

            if (!critical || amount == 0)
                return;

            if (time >= stopEnd)
            {
                endedStops += stopEnd - stopStart;
                stopStart = time;
            }

            stopEnd = time + Stop;
        }

        /// <summary>
        /// 计算扣除顿帧后的局部播放时间
        /// </summary>
        internal double Warp(double time)
        {
            return time - endedStops - Math.Max(0, Math.Min(time, stopEnd) - stopStart);
        }

        /// <summary>
        /// 查询当前是否处于暴击顿帧
        /// </summary>
        internal bool IsStopped(double time, int level)
        {
            return level >= 4 && time >= stopStart && time < stopEnd;
        }

        /// <summary>
        /// 生成当前帧的数字和各目标的连击总数
        /// </summary>
        internal void Evaluate(double time, int level, DamageNumberStyle style, DamageNumberFormat format)
        {
            numbers.Clear();
            totals.Clear();
            double warped = Warp(time); // 扣除顿帧后的时间
            int expired = 0; // 可丢弃的历史命中数
            float maxLife = Mathf.Max(style.PlainLife, Mathf.Max(style.NormalLife, style.CriticalLife)); // 可切换档位中的最长寿命
            double history = Math.Max(ReferenceHistory, maxLife + Stop); // 限制连续顿帧期间的历史保留时间
            while (expired < hits.Count && time - hits[expired].Time > maxLife &&
                   (warped - hits[expired].WarpedTime > maxLife || time - hits[expired].Time > history))
                expired++;

            if (expired > 0)
                hits.RemoveRange(0, expired);

            for (int i = 0; i < hits.Count; i++)
            {
                Hit hit = hits[i]; // 当前候选命中
                bool critical = hit.Critical && level >= 3; // 暴击显示开关
                float age = (float)(level >= 4 ? warped - hit.WarpedTime : time - hit.Time); // 数字年龄
                float life = level == 0 ? style.PlainLife : critical ? style.CriticalLife :
                    hit.Tick && level >= 5 ? 0.5f : style.NormalLife; // 当前寿命
                if (age < 0 || age > life || (level >= 5 && hit.Tick && age > 0.5f) ||
                    (level == 7 && !critical && hit.Chain.Count >= 3))
                    continue;

                if (hit.Text == null || hit.Format != format)
                {
                    hit.Text = DamageNumberFormatter.Format(hit.Amount, format);
                    hit.Format = format;
                    hits[i] = hit;
                }

                numbers.Add(LayoutNumber(hit, age, life, level, critical, style));
            }

            if (level == 7 && numbers.Count > style.PrimaryLimit)
                DemoteExtraNumbers(style.PrimaryLimit);

            expiredTargets.Clear();
            foreach (var pair in chains)
            {
                Chain chain = pair.Value; // 当前目标连击
                double after = time - Math.Max(chain.Last.Time, chain.ExpectedEnd); // 收尾经过时间
                if (after > 1.7)
                    expiredTargets.Add(pair.Key);
                else if (level >= 5 && (chain.Count >= 3 || chain.ExpectedEnd > time + 1e-9))
                    totals.Add(LayoutTotal(chain, warped, after));
            }

            foreach (int target in expiredTargets)
                chains.Remove(target);
        }

        #endregion

        #region 布局与动画

        /// <summary>
        /// 将候选数字转换为位移和样式
        /// </summary>
        private static Number LayoutNumber(Hit hit, float age, float life, int level, bool critical,
            DamageNumberStyle style)
        {
            float k = age / life; // 归一化寿命
            float rise = EaseOut(k); // 缓动位移比例
            var number = new Number
            {
                Hit = hit, Offset = new Vector2(0, 60), Alpha = 1,
                Scale = 1, Size = style.PlainSize, Critical = critical
            }; // 默认样式
            if (level == 0)
                return number;

            number.Offset = new Vector2(hit.Jx * 70, 60 + style.Rise * rise);
            number.Alpha = 1 - Smooth((k - 0.55f) / 0.45f);
            if (level == 1)
                return number;

            int slot = hit.Index & 3; // 四档交错槽位
            number.Offset = new Vector2(hit.Jx * 110 + SlotX[slot], 40 + SlotY[slot] + hit.Jy * 70 + style.PopRise * rise);
            number.Scale = Back(age / 0.2f, 2.6f);
            number.Size = style.PopSize;
            if (level == 2)
                return number;

            float magnitude = Mathf.Clamp((float)(Math.Log10(Math.Max(10, hit.Amount)) - 1) / 3, 0, 1.6f); // 伤害数量级
            number.Size = (40 + 26 * magnitude) * (style.PlainSize / 44) * (hit.Tick && level >= 5 ? 0.62f : 1);
            if (critical)
            {
                number.Size *= 1.75f;
                float sign = hit.Jx >= 0 ? 1 : -1; // 暴击倾斜和抛出方向
                number.Rotation = -sign * 0.12f * Mathf.Rad2Deg;
                number.Scale = Back(age / 0.24f, 3.4f);
                float jitter = Mathf.Max(0, 1 - age / 0.15f) * 7; // 瞬时抖动幅度
                number.Offset += new Vector2(Mathf.Sin(age * 160) * jitter, -Mathf.Cos(age * 130) * jitter);
                if (level >= 4)
                {
                    float travel = Mathf.Min(age, 0.62f); // 抛物线运动时间
                    float vx = sign * (160 + 120 * Mathf.Abs(hit.Jx)); // 横向初速度
                    number.Offset = new Vector2(vx * travel, 70 + 620 * travel - 625 * travel * travel);
                }
            }

            if (level >= 5 && hit.Tick)
                number.Alpha *= 0.75f;
            return number;
        }

        /// <summary>
        /// 计算滚动累计和连击收尾
        /// </summary>
        private static Total LayoutTotal(Chain chain, double warped, double after)
        {
            float sinceLast = Mathf.Max(0, (float)(warped - chain.Last.WarpedTime)); // 距离末次命中的局部时间
            double shown = chain.Before + (chain.Sum - chain.Before) * EaseOut(sinceLast / 0.14f); // 当前滚动值
            float magnitude = Mathf.Clamp((float)(Math.Log10(Math.Max(10, shown)) - 1) / 4, 0, 1.8f); // 总数的数量级
            var total = new Total
            {
                Hit = chain.Last, Count = chain.Count, Value = shown, Size = 70 + 34 * magnitude,
                Scale = 1 + 0.32f * Mathf.Exp(-sinceLast * 13), Alpha = 1
            }; // 连击总数常态
            if (after <= 0.25)
                return total;

            float slam = (float)after - 0.25f; // 收尾经过时间
            total.Slam = slam < 0.25f;
            total.Scale = 1 + 0.55f * Mathf.Exp(-slam * 7) * Mathf.Sin(Mathf.Min(slam * 22, Mathf.PI)) + 0.18f * Smooth(slam / 0.2f);
            total.Gold = Smooth(slam / 0.15f);
            total.Rise = 60 * Smooth(((float)after - 1.1f) / 0.6f);
            total.Alpha = 1 - Smooth(((float)after - 1.2f) / 0.5f);
            return total;
        }

        /// <summary>
        /// 标记超出预算的次要数字
        /// </summary>
        private void DemoteExtraNumbers(int limit)
        {
            scores.Clear();
            for (int i = 0; i < numbers.Count; i++)
                scores.Add(i);

            scores.Sort(compareScores);
            for (int i = limit; i < scores.Count; i++)
            {
                int index = scores[i]; // 当前次要数字位置
                Number number = numbers[index]; // 待降级的数字
                number.Alpha *= 0.18f;
                number.Secondary = true;
                numbers[index] = number;
            }
        }

        /// <summary>
        /// 优先保留暴击并比较伤害和出生时间
        /// </summary>
        private int CompareScores(int left, int right)
        {
            Number a = numbers[left]; // 左侧候选
            Number b = numbers[right]; // 右侧候选
            int critical = b.Critical.CompareTo(a.Critical); // 暴击优先级
            if (critical != 0)
                return critical;

            return (b.Hit.Amount * 0.001 + b.Hit.Time * 10).CompareTo(a.Hit.Amount * 0.001 + a.Hit.Time * 10);
        }

        /// <summary>
        /// 清除活跃数字和顿帧状态
        /// </summary>
        internal void Clear()
        {
            hits.Clear();
            chains.Clear();
            numbers.Clear();
            totals.Clear();
            endedStops = stopStart = stopEnd = 0;
        }

        /// <summary>
        /// 计算三次缓出
        /// </summary>
        private static float EaseOut(float value)
        {
            float rest = 1 - Mathf.Clamp01(value); // 剩余时间比例
            return 1 - rest * rest * rest;
        }

        /// <summary>
        /// 计算平滑插值
        /// </summary>
        private static float Smooth(float value)
        {
            float t = Mathf.Clamp01(value); // 插值比例
            return t * t * (3 - 2 * t);
        }

        /// <summary>
        /// 计算带超调的回弹曲线
        /// </summary>
        private static float Back(float value, float overshoot)
        {
            float t = Mathf.Clamp01(value) - 1; // 从终点量起的时间比例
            return 1 + (overshoot + 1) * t * t * t + overshoot * t * t;
        }

        #endregion
    }
}
