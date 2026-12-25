using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 进化后显示战术和公共冷却 首领战时与经验条并排
    /// </summary>
    [System.Serializable]
    internal sealed class FlightTacticHud
    {
        private static readonly string[] Names = { "巡航编队", "防御编队", "强袭编队", "紧急编队" }; // 模式名称
        private static readonly Color32[] Colors =
        {
            new(236, 248, 255, 255), new(98, 214, 255, 255), new(255, 153, 96, 255), new(255, 217, 78, 255)
        }; // 战术主题色

        [SerializeField] private RectTransform panel; // 状态栏
        [SerializeField] private TMP_Text label; // 当前战术
        [SerializeField] private Image icon; // 进化徽章
        [SerializeField] private Image fill; // 剩余时间

        private int lastMode = -1; // 已显示的状态
        private int lastTime; // 已显示的十分之一秒
        private bool inline; // 是否为首领战并排布局
        private Vector2 trackEdge; // 普通战斗经验槽右端

        /// <summary>
        /// 只在布局切换时调整经验槽宽度 不影响填充比例与升级动画
        /// </summary>
        private void SetLayout(RectTransform track, bool compact)
        {
            if (inline == compact)
                return;
            inline = compact;
            if (compact)
            {
                trackEdge = track.offsetMax;
                track.offsetMax = trackEdge - Vector2.right * 320;
            }
            else
                track.offsetMax = trackEdge;
            panel.localScale = Vector3.one * (compact ? .88f : 1);
            panel.anchoredPosition = compact ? new Vector2(300, 0) : new Vector2(0, -82);
        }

        /// <summary>
        /// 使用战斗时钟显示剩余秒数 暂停时冻结
        /// </summary>
        internal void Refresh(FlightSkillController run, bool boss, RectTransform track)
        {
            bool visible = run.Skills.Evolved(4);
            SetLayout(track, boss && visible);
            if (panel.gameObject.activeSelf != visible)
                panel.gameObject.SetActive(visible);
            if (!visible)
                return;

            FlightTactics tactics = run.Tactics;
            int mode = (int)tactics.Mode;
            int time = Mathf.CeilToInt(tactics.Remaining * 10);
            bool cooling = mode == 0 && time > 0;
            int state = cooling ? Names.Length : mode;
            if (time > 0 || lastTime != time)
                fill.rectTransform.anchorMax = new Vector2(time > 0 ? tactics.Remaining / tactics.Duration : 1, 1);
            if (lastMode == state && lastTime == time)
                return;

            lastMode = state;
            lastTime = time;
            Color32 tint = cooling ? new Color32(184, 202, 218, 255) : Colors[mode];
            fill.color = label.color = tint;
            icon.color = cooling ? new Color32(154, 154, 154, 255) : Color.white;
            string title = cooling ? "公共冷却" : Names[mode];
            label.text = time > 0 ? $"{title}  {time / 10}.{time % 10}秒" : title;
        }
    }
}
