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
        private int unlocked; // 已解锁机型掩码

        internal int Coins { get; private set; }
        internal int Selected { get; private set; }
        internal int BestScore { get; private set; }
        internal int BestTime { get; private set; }

        /// <summary>
        /// 读取本地数据并保留旧版生存记录
        /// </summary>
        internal FlightProfile(string prefix = Prefix)
        {
            key = prefix;
            unlocked = PlayerPrefs.GetInt(key + "Fleet", 1) | 1;
            Coins = PlayerPrefs.GetInt(key + "Coins");
            Selected = PlayerPrefs.GetInt(key + "Pilot");
            if (Selected < 0 || Selected >= 6 || !Owns(Selected))
                Selected = 0;
            BestScore = PlayerPrefs.GetInt(key + "BestScore");
            BestTime = PlayerPrefs.GetInt(key + "BestSeconds");
        }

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
        /// 完成一局并返回本次金币
        /// </summary>
        internal int Complete(float time, int score)
        {
            int amount = Mathf.FloorToInt(time * 2 + score / 50f);
            amount = Credit(amount);
            BestTime = Mathf.Max(BestTime, (int)time);
            BestScore = Mathf.Max(BestScore, score);
            Save();
            return amount;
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
            PlayerPrefs.SetInt(key + "Fleet", unlocked);
            PlayerPrefs.SetInt(key + "Coins", Coins);
            PlayerPrefs.SetInt(key + "Pilot", Selected);
            PlayerPrefs.SetInt(key + "BestSeconds", BestTime);
            PlayerPrefs.SetInt(key + "BestScore", BestScore);
            PlayerPrefs.Save();
        }
    }
}
