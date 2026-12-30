using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 预览 进入关卡与结算跳转
    /// </summary>
    public sealed partial class BlackHoleGameController
    {
#if UNITY_EDITOR
        /// <summary>
        /// 编辑模式直接写入存档 运行时同步回到首页刷新关卡和解锁状态
        /// </summary>
        internal void SetDebugProgress(bool unlockAll)
        {
            if (!campaign || campaign.stages == null || campaign.stages.Length == 0)
            {
                Debug.LogWarning("请先为 Round 配置关卡目录", this);
                return;
            }
            bool active = Application.IsPlaying(gameObject) && progress != null;
            OrchardProgress save = active ? progress : new OrchardProgress(campaign.stages.Length);
            save.SetDebugProgress(unlockAll);
            if (active) LoadPage();
            Debug.Log(unlockAll ? "黑洞和飞机已解锁全部关卡与无限挑战" : "黑洞和飞机的通关进度已重置", this);
        }
#endif

        /// <summary>
        /// 仅在更换地图时重建布局 开始与重试直接复用当前物品
        /// </summary>
        private void LoadPage(bool play = false)
        {
            if (progress.Infinite)
            {
                seed = unchecked(seed * 1664525 + 1013904223 + System.Environment.TickCount);
                currentStage = level.Generate(campaign, seed);
            }
            else
            {
                currentStage = campaign.stages[progress.Index];
                level.Build(currentStage);
            }
            duration = currentStage.duration;
            donutGoal = currentStage.donuts;
            melonGoal = currentStage.melons;
            flightObjective = currentStage.flight;
            destroyGoal = currentStage.destroy;
            hole.SetTheme(currentStage);
            ResetRound(play ? progress.Mode : GameMode.Menu);
        }

        /// <summary>
        /// 模式与关卡选择只能在首页触发
        /// </summary>
        private void Browse(MenuAction action)
        {
            switch (action)
            {
                case MenuAction.Play:
                    if (progress.Unlocked) ResetRound(progress.Mode);
                    return;
                case MenuAction.Eat:
                case MenuAction.Fly:
                    GameMode next = action == MenuAction.Eat ? GameMode.Hole : GameMode.Bomber;
                    if (next == progress.Mode) return;
                    progress.SelectMode(next);
                    break;
                case MenuAction.Previous:
                case MenuAction.Next:
                    int count = campaign.stages.Length;
                    int change = action == MenuAction.Previous ? -1 : 1;
                    progress.Select(progress.Infinite && change > 0 ? 0 : (progress.Index + change + count) % count);
                    break;
                case MenuAction.Shuffle:
                    if (!progress.CanShuffle) return;
                    progress.Select(campaign.stages.Length);
                    break;
                default: return;
            }
            LoadPage();
        }

        /// <summary>
        /// 进入下一关或立即换一张随机地图
        /// </summary>
        private void Advance()
        {
            if (!progress.Infinite) progress.Select(progress.Index + 1);
            LoadPage(true);
        }
    }
}
