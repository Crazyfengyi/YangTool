using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 本地机库与历史战绩
    /// </summary>
    internal sealed class FlightProfile
    {
        private const string Prefix = "YangTools.LowPolyFlight."; // 存档前缀
        private readonly string key; // 当前存档空间
        private readonly System.Func<System.DateTime> timeSource; // 每日任务日期来源
        internal FlightCareer Career { get; }
        private int unlocked; // 已解锁机型掩码

        internal int Coins { get; private set; }
        internal int Selected { get; private set; }
        internal int BestScore { get; private set; }
        internal int BestTime { get; private set; }
        internal FlightFuel Fuel { get; }

        /// <summary>
        /// 读取本地数据并保留旧版生存记录
        /// </summary>
        internal FlightProfile(string prefix = Prefix, FlightFuelSettings settings = null, System.Func<System.DateTime> clock = null)
        {
            key = prefix;
            timeSource = clock ?? TimeTool.GetTime;
            Career = new FlightCareer();
            if (PlayerPrefs.HasKey(key + "Career"))
                JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key + "Career"), Career);
            RefreshDay();
            unlocked = PlayerPrefs.GetInt(key + "Fleet", 1) | 1;
            Coins = PlayerPrefs.GetInt(key + "Coins");
            Selected = PlayerPrefs.GetInt(key + "Pilot");
            if (Selected < 0 || Selected >= 6 || !Owns(Selected))
                Selected = 0;
            BestScore = PlayerPrefs.GetInt(key + "BestScore");
            BestTime = PlayerPrefs.GetInt(key + "BestSeconds");
            Fuel = new FlightFuel(settings ?? new FlightFuelSettings(), key, clock ?? TimeTool.GetTime);
            RefreshFuel();
        }

        /// <summary>
        /// 仅在燃油到账或每日广告重置时保存恢复进度
        /// </summary>
        internal void RefreshFuel()
        {
            if (!Fuel.Refresh())
                return;
            Fuel.Write(key);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 开局前重新核对自然恢复并立即扣油
        /// </summary>
        internal bool TryTakeoff()
        {
            RefreshFuel();
            if (!Fuel.Spend())
                return false;
            Save();
            return true;
        }

        /// <summary>
        /// 从配置读取实际价格并一次保存金币和燃油
        /// </summary>
        internal bool BuyFuel(bool large)
        {
            RefreshFuel();
            FlightFuelSettings rules = Fuel.Rules;
            int price = large ? rules.LargePrice : rules.SmallPrice;
            if (Coins < price || !Fuel.Add(large ? rules.LargeAmount : rules.SmallAmount))
                return false;
            Coins -= price;
            Save();
            return true;
        }

        /// <summary>
        /// 收到有效广告回调后按到账日期检查并消耗额度
        /// </summary>
        internal bool RewardFuel()
        {
            RefreshFuel();
            if (!Fuel.Add(Fuel.Rules.AdAmount, true))
                return false;
            Save();
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 大厅调试可增加一格 补满或清空
        /// </summary>
        internal void AdjustFuel(bool full = false, bool empty = false)
        {
            Fuel.Refresh();
            if (empty)
                Fuel.Empty();
            else
                Fuel.Add(full ? Fuel.Rules.Capacity - Fuel.Amount : 1);
            Save();
        }
#endif

        /// <summary>
        /// 查询机型所有权
        /// </summary>
        internal bool Owns(int id) => (unlocked & (1 << id)) != 0;

        /// <summary>
        /// 已解锁时仅切换机型
        /// </summary>
        internal bool Select(int id, FlightCatalog catalog)
        {
            if (!Owns(id))
            {
                int price = catalog.Aircraft[id].Cost;
                if (Coins < price)
                    return false;
                Coins -= price;
                unlocked |= 1 << id;
            }
            Selected = id;
            Save();
            return true;
        }

        /// <summary>
        /// 结算本局金币并按对局类型决定是否更新历史纪录
        /// </summary>
        internal int Complete(float time, int score, bool updateRecords = true, FlightEquipment gear = null)
        {
            int amount = Mathf.FloorToInt(time * 2 + score / 50f);
            if (updateRecords && gear != null)
            {
                Career.Refresh(timeSource());
                amount += Career.Record(Selected, (int)time, gear);
            }
            amount = Credit(amount);
            if (updateRecords)
            {
                BestTime = Mathf.Max(BestTime, (int)time);
                BestScore = Mathf.Max(BestScore, score);
            }
            Save();
            return amount;
        }

        /// <summary>
        /// 打开飞行日志及跨天时保存任务日期
        /// </summary>
        internal bool RefreshDay()
        {
            if (!Career.Refresh(timeSource()))
                return false;
            PlayerPrefs.SetString(key + "Career", JsonUtility.ToJson(Career));
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>
        /// 每日奖励与领取标志一起保存
        /// </summary>
        internal int ClaimDaily()
        {
            RefreshDay();
            return Earn(Career.Rewards(true));
        }

        /// <summary>
        /// 宝箱和额外金币立即到账
        /// </summary>
        internal int Earn(int amount)
        {
            int earned = Credit(amount);
            Save();
            return earned;
        }

        /// <summary>
        /// 限制余额并返回实际到账数量
        /// </summary>
        private int Credit(int amount)
        {
            int credited = (int)System.Math.Min(System.Math.Max(0, amount), (long)int.MaxValue - Coins);
            Coins += credited;
            return credited;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 即时保存手动补充的机库金币
        /// </summary>
        internal int AddCoins(int amount)
        {
            int credited = Credit(amount);
            if (credited > 0)
                Save();
            return credited;
        }
#endif

        /// <summary>
        /// 将本次变更一起落盘
        /// </summary>
        private void Save()
        {
            PlayerPrefs.SetString(key + "Career", JsonUtility.ToJson(Career));
            Fuel.Write(key);
            PlayerPrefs.SetInt(key + "Fleet", unlocked);
            PlayerPrefs.SetInt(key + "Coins", Coins);
            PlayerPrefs.SetInt(key + "Pilot", Selected);
            PlayerPrefs.SetInt(key + "BestSeconds", BestTime);
            PlayerPrefs.SetInt(key + "BestScore", BestScore);
            PlayerPrefs.Save();
        }
    }
}
