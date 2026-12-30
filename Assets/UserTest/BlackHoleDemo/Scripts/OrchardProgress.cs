using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 连续通关数决定下一关及无限挑战的解锁状态
    /// </summary>
    internal sealed class OrchardProgress
    {
        private const string Root = "BlackHoleDemo.Campaign.1."; // 独立存档前缀
        private int size; // 主线关数
        private string prefix; // 当前存档
        internal GameMode Mode { get; private set; }
        internal int Index { get; private set; }
        internal int Cleared { get; private set; }
        internal bool Infinite => Index == size;
        internal bool Unlocked => Index <= Cleared;
        internal bool CanShuffle => Cleared == size;
        private string Slot => prefix + Mode + ".";

        /// <summary>
        /// 恢复最后选择的模式和该模式的独立进度
        /// </summary>
        internal OrchardProgress(int count, string profile = "")
        {
            size = count;
            prefix = Root + profile;
            Load(PlayerPrefs.GetInt(prefix + "Mode", 0) == (int)GameMode.Bomber ? GameMode.Bomber : GameMode.Hole);
        }

        /// <summary>
        /// 读取当前模式的记录
        /// </summary>
        private void Load(GameMode mode)
        {
            Mode = mode;
            Cleared = Mathf.Clamp(PlayerPrefs.GetInt(Slot + "Cleared"), 0, size);
            Index = Mathf.Clamp(PlayerPrefs.GetInt(Slot + "Page"), 0, CanShuffle ? size : size - 1);
        }

        /// <summary>
        /// 切换到另一玩法上次停留的地图
        /// </summary>
        internal void SelectMode(GameMode mode)
        {
            Load(mode);
            PlayerPrefs.SetInt(prefix + "Mode", (int)mode);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 记录预览页 允许浏览锁定关卡
        /// </summary>
        internal void Select(int index)
        {
            Index = Mathf.Clamp(index, 0, CanShuffle ? size : size - 1);
            PlayerPrefs.SetInt(Slot + "Page", Index);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 仅首次完成当前最远关卡时推进存档
        /// </summary>
        internal void Complete()
        {
            if (Infinite || Index != Cleared) return;
            Cleared++;
            PlayerPrefs.SetInt(Slot + "Cleared", Cleared);
            PlayerPrefs.Save();
        }

#if UNITY_EDITOR
        /// <summary>
        /// 同步调整两种玩法的主线和无限挑战权限 重置时保留上次选择的玩法
        /// </summary>
        internal void SetDebugProgress(bool unlockAll)
        {
            foreach (GameMode mode in new[] { GameMode.Hole, GameMode.Bomber })
            {
                string slot = prefix + mode + ".";
                PlayerPrefs.SetInt(slot + "Cleared", unlockAll ? size : 0);
                if (!unlockAll) PlayerPrefs.SetInt(slot + "Page", 0);
            }
            PlayerPrefs.Save();
            Load(Mode);
        }
#endif
    }
}
