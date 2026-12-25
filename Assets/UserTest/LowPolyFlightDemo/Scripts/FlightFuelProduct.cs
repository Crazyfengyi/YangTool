using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 燃油补给商品卡 共用价格 奖励和角标布局
    /// </summary>
    public sealed class FlightFuelProduct : MonoBehaviour
    {
        [SerializeField] private Image icon; // 主图标
        [SerializeField] private Image left; // 礼包左侧油桶
        [SerializeField] private Image right; // 礼包右侧油桶
        [SerializeField] private Sprite video; // 视频图标
        [SerializeField] private TMP_Text title; // 商品名
        [SerializeField] private TMP_Text amount; // 补给量
        [SerializeField] private TMP_Text limit; // 每日限额
        [SerializeField] private Image badge; // 提示标签
        [SerializeField] private TMP_Text badgeText; // 优惠文案
        [SerializeField] private Button buy; // 购买
        [SerializeField] private Image currency; // 金币
        [SerializeField] private TMP_Text price; // 按钮文字

        internal Vector3 Origin => icon.transform.position;

        /// <summary>
        /// 根据实际每格单价计算优惠比例
        /// </summary>
        internal void Setup(int index, FlightFuelSettings rules, UnityEngine.Events.UnityAction clicked)
        {
            bool ad = index == 2;
            bool large = index == 1;
            title.text = ad ? "广告燃油补给" : large ? "大型燃油补给" : "小型燃油补给";
            int count = ad ? rules.AdAmount : large ? rules.LargeAmount : rules.SmallAmount;
            amount.text = $"燃油 +{count}";
            left.gameObject.SetActive(large);
            right.gameObject.SetActive(large);
            if (large)
                icon.rectTransform.anchoredPosition += Vector2.down * 16;
            int saving = Mathf.RoundToInt(100 * (1 - rules.LargePrice * (float)rules.SmallAmount / rules.SmallPrice / rules.LargeAmount));
            badge.gameObject.SetActive(ad || large && saving > 0);
            if (!badge.gameObject.activeSelf)
                ((RectTransform)buy.transform).anchoredPosition += Vector2.up * 25;
            badgeText.text = ad ? "免费" : $"省{saving}%";
            limit.gameObject.SetActive(ad);
            currency.gameObject.SetActive(!ad);
            buy.onClick.AddListener(clicked);
            if (ad)
            {
                icon.sprite = video;
                badge.color = new Color32(199, 248, 223, 255);
                badgeText.color = new Color32(0, 117, 84, 255);
                price.color = Color.white;
                price.margin = new Vector4(8, 0, 8, 6);
            }
            else
            {
                price.text = (large ? rules.LargePrice : rules.SmallPrice).ToString();
                title.rectTransform.anchoredPosition += Vector2.down * 22;
                amount.rectTransform.anchoredPosition += Vector2.down * 22;
            }
        }

        /// <summary>
        /// 广告播放时锁定购买并展示剩余次数和不可用原因
        /// </summary>
        internal void Refresh(bool busy, FlightFuel fuel, bool available)
        {
            buy.interactable = !busy;
            if (!limit.gameObject.activeSelf)
                return;
            limit.text = $"今日剩余 {fuel.AdsLeft}/{fuel.Rules.DailyAds}";
            buy.interactable = !busy && fuel.AdsLeft > 0 && available;
            buy.image.color = buy.interactable ? new Color32(0, 170, 122, 255) : new Color32(101, 120, 139, 255);
            price.text = busy ? "播放中" : fuel.AdsLeft == 0 ? "今日已领完" : available ? "观看广告" : "广告暂不可用";
        }
    }
}
