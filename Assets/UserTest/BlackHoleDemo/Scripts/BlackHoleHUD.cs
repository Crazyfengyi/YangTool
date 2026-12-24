using TMPro;
using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 刷新收集目标与回合界面
    /// </summary>
    public sealed class BlackHoleHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text donuts; // 甜甜圈剩余数量
        [SerializeField] private TMP_Text melons; // 西瓜剩余数量
        [SerializeField] private TMP_Text seconds; // 时间文本
        [SerializeField] private GameObject guide; // 拖动提示
        [SerializeField] private GameObject result; // 结算框
        [SerializeField] private TMP_Text headline; // 结算标题
        [SerializeField] private TMP_Text score; // 收集详情
        [SerializeField] private RectTransform again; // 重玩区域
        private int displayed = -1; // 已显示的秒数

        /// <summary>
        /// 恢复开局界面
        /// </summary>
        internal void ResetView()
        {
            result.SetActive(false);
            guide.SetActive(true);
        }

        /// <summary>
        /// 首次拖动后隐藏引导
        /// </summary>
        internal void Begin()
        {
            guide.SetActive(false);
        }

        /// <summary>
        /// 避免从目标卡与计时区域开始拖动
        /// </summary>
        internal bool OverHud(Vector2 position)
        {
            return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)donuts.transform.parent, position)
                || RectTransformUtility.RectangleContainsScreenPoint((RectTransform)melons.transform.parent, position)
                || RectTransformUtility.RectangleContainsScreenPoint((RectTransform)seconds.transform.parent, position);
        }

        /// <summary>
        /// 检测结算按钮
        /// </summary>
        internal bool OverRetry(Vector2 position)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(again, position);
        }

        /// <summary>
        /// 同步目标剩余数量
        /// </summary>
        internal void Targets(int rings, int fruit)
        {
            donuts.SetText("{0}", rings);
            melons.SetText("{0}", fruit);
        }

        /// <summary>
        /// 每秒刷新文字并在最后十秒提示
        /// </summary>
        internal void Clock(float time)
        {
            int value = Mathf.CeilToInt(time);
            if (displayed != value)
            {
                displayed = value;
                seconds.text = $"{value / 60:00}:{value % 60:00}";
                seconds.color = value <= 10 ? new Color(1f, .32f, .23f) : Color.white;
            }
            float beat = time > 0 && time <= 10 ? Mathf.Pow(time % 1, 4) * .09f : 0;
            seconds.transform.localScale = Vector3.one * (1 + beat);
        }

        /// <summary>
        /// 显示本局结果与收集进度
        /// </summary>
        internal void Finish(bool won, int rings, int ringGoal, int fruit, int fruitGoal)
        {
            headline.text = won ? "收集完成" : "时间到";
            score.text = $"甜甜圈  {rings}/{ringGoal}    西瓜  {fruit}/{fruitGoal}";
            result.SetActive(true);
        }
    }
}
