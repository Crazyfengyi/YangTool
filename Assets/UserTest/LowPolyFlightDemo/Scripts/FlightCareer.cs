using System;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 六机独立熟练度与按结算日期累计的每日飞行任务
    /// </summary>
    [Serializable]
    internal sealed class FlightCareer
    {
        private static readonly int[] Goals = { 180, 30, 5, 1 }; // 每日目标
        private static readonly int[] Payouts = { 100, 120, 80, 200 }; // 任务金币
        private static readonly string[] Titles = { "累计飞行秒数", "击毁追踪导弹", "拾取战场道具", "击败空中首领" }; // 任务名称
        [SerializeField] private int[] mastery = new int[6]; // 各机飞行经验
        [SerializeField] private int[] daily = new int[4]; // 今日进度
        [SerializeField] private int day; // 最近日期
        [SerializeField] private int claimed; // 已领任务掩码

        /// <summary>
        /// 本地零点重置并忽略日期回拨
        /// </summary>
        internal bool Refresh(DateTime time)
        {
            int current = (int)(time.Ticks / TimeSpan.TicksPerDay);
            if (day >= current)
                return false;
            day = current;
            claimed = 0;
            Array.Clear(daily, 0, daily.Length);
            return true;
        }

        /// <summary>
        /// 结算时同步任务和机型经验 每升一级自动获得一百金币
        /// </summary>
        internal int Record(int aircraft, int seconds, FlightEquipment gear)
        {
            int prior = mastery[aircraft] / 300;
            mastery[aircraft] = Mathf.Min(2700, mastery[aircraft] + seconds + gear.Kills * 2 + gear.Bosses * 60);
            daily[0] += seconds;
            daily[1] += gear.Kills;
            daily[2] += gear.Pickups;
            daily[3] += gear.Bosses;
            return (mastery[aircraft] / 300 - prior) * 100;
        }

        /// <summary>
        /// 查询或一次领取今日所有已达成奖励
        /// </summary>
        internal int Rewards(bool collect = false)
        {
            int value = 0;
            for (int i = 0; i < daily.Length; i++)
            {
                if ((claimed & 1 << i) != 0 || daily[i] < Goals[i])
                    continue;
                value += Payouts[i];
                if (collect)
                    claimed |= 1 << i;
            }
            return value;
        }

        /// <summary>
        /// 分列生成任务文本 让进度位数和领取状态不影响其他列的位置
        /// </summary>
        internal (string Titles, string Progress, string Rewards) Tasks()
        {
            string[] titles = new string[daily.Length];
            string[] progress = new string[daily.Length];
            string[] rewards = new string[daily.Length];
            for (int i = 0; i < daily.Length; i++)
            {
                bool complete = daily[i] >= Goals[i];
                titles[i] = TaskCell(Titles[i], complete);
                progress[i] = TaskCell($"{Mathf.Min(daily[i], Goals[i])}/{Goals[i]}", complete);
                string state = (claimed & 1 << i) != 0 ? "已领取" : $"+{Payouts[i]} 金币";
                rewards[i] = TaskCell(state, complete);
            }
            return (string.Join("\n", titles), string.Join("\n", progress), string.Join("\n", rewards));
        }

        /// <summary>
        /// 已达成的任务三列使用相同的高亮色
        /// </summary>
        private static string TaskCell(string text, bool complete)
            => complete ? $"<color=#098158>{text}</color>" : text;

        /// <summary>
        /// 展示等级与距离下一级的累计进度
        /// </summary>
        internal (string Level, string Progress) Rank(int id)
        {
            int xp = mastery[id];
            return xp >= 2700 ? ("LV.10", "王牌") : ($"LV.{1 + xp / 300}", $"{xp % 300}/300");
        }
    }
}
