using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 结算时按实际入账的熟练度逐级播放进度
    /// </summary>
    public sealed class FlightMasteryResult : MonoBehaviour
    {
        private const float FillBudget = 1.65f; // 多级连升时限制总填充时间
        private const float FullHold = .09f; // 跨级前短暂停在满条

        [SerializeField] private RectTransform card; // 暂停与结算共用的面板
        [SerializeField] private Image preview; // 出战机型
        [SerializeField] private TMP_Text aircraft; // 战机名称
        [SerializeField] private TMP_Text gain; // 本局实际增加量
        [SerializeField] private TMP_Text level; // 熟练度等级
        [SerializeField] private TMP_Text progress; // 当前等级进度
        [SerializeField] private RectTransform fill; // 固定左端的进度条
        [SerializeField, Min(.1f)] private float duration = .75f; // 单级缓动时长
        [SerializeField, Min(0)] private float delay = .25f; // 等待结算弹窗展开

        private float originalHeight; // 暂停面板原始高度

        /// <summary>
        /// 仅在结算时为熟练度区块留出空间
        /// </summary>
        private void OnEnable()
        {
            originalHeight = card.sizeDelta.y;
            float extra = ((RectTransform)transform).rect.height + 44;
            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, originalHeight + extra);
        }

        /// <summary>
        /// 提前离开结算时一并停止动画并恢复暂停布局
        /// </summary>
        private void OnDisable()
        {
            StopAllCoroutines();
            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, originalHeight);
        }

        /// <summary>
        /// 只展示结算前后的差值 不参与存档和奖励计算
        /// </summary>
        internal void Show(FlightAircraft craft, int before, int after)
        {
            preview.sprite = craft.Preview;
            aircraft.text = craft.Title;
            gain.text = $"本局熟练度 +{after - before}";
            Display(before);
            if (after > before)
                StartCoroutine(Animate(before, after));
        }

        /// <summary>
        /// 逐段缓出至等级边界 当前级填满后再切换等级
        /// </summary>
        private IEnumerator Animate(int from, int target)
        {
            yield return new WaitForSecondsRealtime(delay);
            int segments = (target - 1) / FlightCareer.PerLevel - from / FlightCareer.PerLevel + 1;
            float seconds = Mathf.Min(duration, FillBudget / segments);
            while (from < target)
            {
                int boundary = FlightCareer.LevelAt(from) * FlightCareer.PerLevel;
                int end = Mathf.Min(boundary, target);
                int start = from % FlightCareer.PerLevel;
                float elapsed = 0;
                while (elapsed < seconds)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float remaining = Mathf.Clamp01(1 - elapsed / seconds);
                    DrawBar(start + (end - from) * (1 - remaining * remaining));
                    yield return null;
                }
                if (end == boundary)
                    yield return new WaitForSecondsRealtime(FullHold);
                from = end;
                Display(from);
            }
        }

        /// <summary>
        /// 满级保持满条并使用飞行日志的王牌称号
        /// </summary>
        private void Display(int total)
        {
            level.SetText("LV.{0}", FlightCareer.LevelAt(total));
            if (total >= FlightCareer.MasteryCap)
            {
                progress.text = "王牌";
                fill.anchorMax = Vector2.one;
                return;
            }
            DrawBar(total % FlightCareer.PerLevel);
        }

        /// <summary>
        /// 数字和条宽共用同一缓动进度
        /// </summary>
        private void DrawBar(float value)
        {
            progress.SetText("{0}/{1}", Mathf.Floor(value), FlightCareer.PerLevel);
            fill.anchorMax = new Vector2(value / FlightCareer.PerLevel, 1);
        }
    }
}
