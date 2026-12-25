using System;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 飞行燃油及商店配置
    /// </summary>
    [Serializable]
    public sealed class FlightFuelSettings
    {
        [Min(0)] public int Initial = 10; // 首次赠送
        [Min(1)] public int Capacity = 10; // 自然恢复上限
        [Min(1)] public int Cost = 1; // 每次出发消耗
        [Min(1)] public int RecoverySeconds = 900; // 每格恢复秒数
        [Min(1)] public int SmallAmount = 1; // 小型补给格数
        [Min(1)] public int SmallPrice = 150; // 小型补给价格
        [Min(1)] public int LargeAmount = 5; // 大型补给格数
        [Min(1)] public int LargePrice = 600; // 大型补给价格
        [Min(1)] public int AdAmount = 3; // 单次广告奖励
        [Min(0)] public int DailyAds = 5; // 每日广告领取次数
        [Range(0, 23)] public int ResetHour; // 本地时间重置小时
        [Min(1)] public int AdTimeout = 120; // 广告回调超时秒数
    }

    /// <summary>
    /// 使用实际时间计算离线恢复和每日广告额度
    /// </summary>
    internal sealed class FlightFuel
    {
        internal readonly FlightFuelSettings Rules; // 燃油配置
        private readonly Func<DateTime> clock; // 本地或校准时间
        private long now; // 已接受的最新时间
        private long next; // 下一格到账时间
        private int day; // 最近一次重置的日期
        private int ads; // 已领取广告次数

        internal int Amount { get; private set; }
        internal bool Ready => Amount >= Rules.Cost;
        internal int AdsLeft => Mathf.Max(0, Rules.DailyAds - ads);
        internal bool Full => Amount >= Rules.Capacity;
        internal int SecondsLeft => Full ? 0 : (int)Math.Max(0, next - now);
        internal string Balance => $"{Amount}/{Rules.Capacity}";
        internal string Countdown => Full ? "已满" : FlightGame.FormatTime(SecondsLeft);
        internal string RecoveryText => Full ? "燃油已满" : $"{Countdown} 后恢复 1 格";

        /// <summary>
        /// 沿用当前机库的存档空间并兼容尚未领取初始燃油的旧存档
        /// </summary>
        internal FlightFuel(FlightFuelSettings settings, string key, Func<DateTime> getTime)
        {
            Rules = settings;
            clock = getTime;
            Amount = Mathf.Max(0, PlayerPrefs.GetInt(key + "Fuel", Rules.Initial));
            long.TryParse(PlayerPrefs.GetString(key + "FuelNext"), out next);
            long.TryParse(PlayerPrefs.GetString(key + "FuelClock"), out now);
            ads = PlayerPrefs.GetInt(key + "FuelAds");
            day = PlayerPrefs.GetInt(key + "FuelDay");
        }

        /// <summary>
        /// 时间只向前推进 一次补足离线期间到期的格数并保留未满一格的进度
        /// </summary>
        internal bool Refresh()
        {
            DateTime local = clock();
            long stamp = new DateTimeOffset(local).ToUnixTimeSeconds();
            bool changed = false;
            if (stamp >= now)
            {
                now = stamp;
                int today = (int)(local.AddHours(-Rules.ResetHour).Ticks / TimeSpan.TicksPerDay);
                if (today > day)
                {
                    day = today;
                    ads = 0;
                    changed = true;
                }
            }

            if (Full)
            {
                changed |= next != 0;
                next = 0;
            }
            else if (next == 0)
            {
                next = now + Rules.RecoverySeconds;
                changed = true;
            }
            else if (next <= now)
            {
                long steps = (now - next) / Rules.RecoverySeconds + 1;
                Amount += (int)Math.Min(steps, Rules.Capacity - Amount);
                next = Full ? 0 : next + steps * Rules.RecoverySeconds;
                changed = true;
            }
            return changed;
        }

        /// <summary>
        /// 只有从满油降至未满时才开始新的恢复周期
        /// </summary>
        internal bool Spend()
        {
            if (!Ready)
                return false;
            Amount -= Rules.Cost;
            if (!Full && next == 0)
                next = now + Rules.RecoverySeconds;
            return true;
        }

        /// <summary>
        /// 购买和广告奖励可以超过自然上限 仅在全部到账后扣减广告次数
        /// </summary>
        internal bool Add(int amount, bool rewarded = false)
        {
            if (amount <= 0 || amount > int.MaxValue - Amount || rewarded && AdsLeft <= 0)
                return false;
            Amount += amount;
            if (Full)
                next = 0;
            if (rewarded)
                ads++;
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 调试清空燃油并从当前时间重新计时
        /// </summary>
        internal void Empty()
        {
            Amount = 0;
            next = now + Rules.RecoverySeconds;
        }
#endif

        /// <summary>
        /// 和机库余额一起提交到本地存档
        /// </summary>
        internal void Write(string key)
        {
            PlayerPrefs.SetInt(key + "Fuel", Amount);
            PlayerPrefs.SetString(key + "FuelNext", next.ToString());
            PlayerPrefs.SetString(key + "FuelClock", now.ToString());
            PlayerPrefs.SetInt(key + "FuelDay", day);
            PlayerPrefs.SetInt(key + "FuelAds", ads);
        }
    }
}
