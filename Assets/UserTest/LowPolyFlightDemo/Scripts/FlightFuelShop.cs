using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 补给后的返回位置
    /// </summary>
    internal enum FlightFuelSource { Browse, Takeoff, Retry }

    /// <summary>
    /// 大厅燃油栏与起飞和重新挑战共用的补给窗口
    /// </summary>
    public sealed class FlightFuelShop : MonoBehaviour
    {
        [SerializeField] private Button entry; // 大厅燃油栏
        [SerializeField] private TMP_Text meter; // 大厅余量
        [SerializeField] private TMP_Text clock; // 大厅倒计时
        [SerializeField] private FlightPopup popup; // 补给窗口
        [SerializeField] private Button close; // 关闭
        [SerializeField] private RectTransform can; // 到账图标终点
        [SerializeField] private TMP_Text balance; // 燃油余额
        [SerializeField] private TMP_Text money; // 金币余额
        [SerializeField] private TMP_Text countdown; // 恢复时间
        [SerializeField] private TMP_Text alert; // 燃油不足
        [SerializeField] private RectTransform list; // 商品位置
        [SerializeField] private FlightFuelProduct product; // 商品模板
        [SerializeField] private Button exit; // 返回或确认
        [SerializeField] private TMP_Text caption; // 继续操作文案
        [SerializeField] private TMP_Text cost; // 出发消耗
        [SerializeField] private TMP_Text feedback; // 操作提示
        [SerializeField] private Image flying; // 飞向余额的油桶
        [SerializeField] private TMP_Text gain; // 数字飘字
#if UNITY_EDITOR
        [SerializeField] private FlightPopup simulation; // 编辑器模拟广告
        [SerializeField] private TMP_Text simulationHint; // 模拟广告奖励说明
        [SerializeField] private Button success; // 模拟完整观看
        [SerializeField] private Button cancel; // 模拟取消
        [SerializeField] private Button failure; // 模拟失败
#endif

        private readonly FlightFuelProduct[] products = new FlightFuelProduct[3]; // 三档补给
        private FlightGame game; // 战斗入口
        private FlightRewardAdService ads; // 全局共用的激励请求
        private FlightFuelSource source; // 补给来源
        private float refreshAt; // 下一次界面校时
        private float nextClick; // 连点保护
        private float feedbackUntil; // 临时提示结束时间
        private float flightTime; // 到账动画剩余时间
        private int previous; // 增长前余额
        private Vector3 origin; // 飞行动画起点
        private Vector2 gainPosition; // 飘字起点

        internal bool IsOpen => popup.IsOpen;

        #region 展示与恢复

        /// <summary>
        /// 绑定商品和操作并预热三行补给
        /// </summary>
        internal void Setup(FlightGame owner)
        {
            game = owner;
            FlightFuelSettings rules = game.Profile.Fuel.Rules;
            ads = game.Ads;
            entry.onClick.AddListener(() => Open(FlightFuelSource.Browse));
            close.onClick.AddListener(() => Close(false));
            exit.onClick.AddListener(() => Close(true));
            cost.text = $"-{rules.Cost}";
            gainPosition = gain.rectTransform.anchoredPosition;
            for (int i = 0; i < products.Length; i++)
            {
                int index = i;
                products[i] = Instantiate(product, list);
                ((RectTransform)products[i].transform).anchoredPosition = Vector2.down * i * 259;
                products[i].Setup(i, rules, () => Buy(index));
            }
#if UNITY_EDITOR
            ads.BindSimulation(simulation, simulationHint);
            success.onClick.AddListener(() => ads.Simulate(null));
            cancel.onClick.AddListener(() => ads.Simulate("广告未看完"));
            failure.onClick.AddListener(() => ads.Simulate("广告播放失败"));
#endif
        }

        /// <summary>
        /// 打开时先补算离线恢复 并保留原来的大厅或结算页
        /// </summary>
        internal void Open(FlightFuelSource from)
        {
            if (IsOpen || from == FlightFuelSource.Browse && !game.AtHome && !game.AtResult)
                return;
            source = from;
            Notify("");
            flightTime = 0;
            flying.gameObject.SetActive(false);
            gain.gameObject.SetActive(false);
            popup.Open();
            Refresh();
        }

        /// <summary>
        /// 仅在确认出发且燃油充足时交回原有开局入口
        /// </summary>
        private void Close(bool confirm)
        {
            if (!IsOpen || popup.IsClosing || ads.Busy)
                return;
            bool launch = confirm && source != FlightFuelSource.Browse && game.Profile.Fuel.Ready;
            popup.Close(launch ? game.Launch : null);
        }

        /// <summary>
        /// 按实际时间更新 补给站覆盖结算时仍能恢复燃油
        /// </summary>
        private void Update()
        {
            if (game == null || game.Profile == null || ads == null)
                return;
            bool visible = game.AtHome && !IsOpen;
            if (entry.gameObject.activeSelf != visible)
            {
                entry.gameObject.SetActive(visible);
                refreshAt = 0;
            }
            if (!visible && !game.AtResult && !IsOpen)
                return;
            if (Time.unscaledTime >= refreshAt)
                Refresh();
            if (IsOpen && feedback.text.Length > 0 && Time.unscaledTime >= feedbackUntil)
                Notify("");
            if (IsOpen && flightTime > 0)
                Animate();
        }

        /// <summary>
        /// 应用回到前台时立即检查跨天和离线恢复
        /// </summary>
        private void OnApplicationPause(bool paused)
        {
            if (game != null && game.Profile != null)
                game.Profile.RefreshFuel();
            refreshAt = 0;
        }

        /// <summary>
        /// 同步余量 倒计时 广告限额和确认按钮
        /// </summary>
        internal void Refresh()
        {
            refreshAt = Time.unscaledTime + .5f;
            game.Profile.RefreshFuel();
            FlightFuel fuel = game.Profile.Fuel;
            meter.text = fuel.Balance;
            meter.color = fuel.Ready ? Color.white : new Color32(255, 112, 95, 255);
            clock.text = fuel.Countdown;
            if (game.AtResult)
                game.RefreshResultFuel();
            if (!IsOpen)
                return;

            if (flightTime <= 0)
                balance.text = fuel.Balance;
            balance.color = fuel.Ready ? new Color32(21, 59, 95, 255) : new Color32(221, 48, 49, 255);
            money.text = game.Profile.Coins.ToString();
            countdown.text = fuel.RecoveryText;
            alert.text = fuel.Ready ? "" : "燃油不足，请补充燃油";
            bool retry = game.AtResult;
            bool launch = source != FlightFuelSource.Browse && fuel.Ready;
            caption.text = launch ? (retry ? "重新挑战" : "立即起飞") : (retry ? "返回结算" : "返回大厅");
            caption.rectTransform.anchoredPosition = launch ? Vector2.left * 59 : Vector2.zero;
            cost.transform.parent.gameObject.SetActive(launch);
            exit.interactable = close.interactable = !ads.Busy;
            foreach (FlightFuelProduct item in products)
                item.Refresh(ads.Busy, fuel, ads.IsAvailable);
        }

        #endregion

        #region 购买与反馈

        /// <summary>
        /// 临时提示与燃油不足提示共用同一行
        /// </summary>
        private void Notify(string message)
        {
            feedback.text = message;
            alert.enabled = string.IsNullOrEmpty(message);
            feedbackUntil = Time.unscaledTime + 2;
        }

        /// <summary>
        /// 首次点击即时购买 广告只在完整观看后发放
        /// </summary>
        private void Buy(int index)
        {
            if (!IsOpen || popup.IsClosing || ads.Busy || Time.unscaledTime < nextClick)
                return;
            nextClick = Time.unscaledTime + .3f;
            Refresh();
            FlightFuel fuel = game.Profile.Fuel;
            if (index == 2)
            {
                if (fuel.AdsLeft <= 0 || !ads.IsAvailable)
                    return;
                if (fuel.Amount > int.MaxValue - fuel.Rules.AdAmount)
                {
                    Notify("燃油已达上限");
                    return;
                }
                Notify("");
                ads.ShowRewardedAd(OnReward);
                Refresh();
                return;
            }
            bool large = index == 1;
            int price = large ? fuel.Rules.LargePrice : fuel.Rules.SmallPrice;
            if (game.Profile.BuyFuel(large))
                ShowGain(index, large ? fuel.Rules.LargeAmount : fuel.Rules.SmallAmount);
            else
                Notify(game.Profile.Coins < price ? "金币不足" : "燃油已达上限");
        }

        /// <summary>
        /// 按广告完成时的剩余次数结算
        /// </summary>
        private void OnReward(ShopSystem.ShopAdResult result)
        {
            if (!IsOpen || popup.IsClosing)
                return;
            if (!result.Success)
                Notify(result.ErrorMessage);
            else if (game.Profile.RewardFuel())
                ShowGain(2, game.Profile.Fuel.Rules.AdAmount);
            else
                Notify("今日已领完");
            Refresh();
        }

        /// <summary>
        /// 余额已保存后播放到账反馈
        /// </summary>
        private void ShowGain(int index, int amount)
        {
            game.RefreshBalance();
            Notify("");
            previous = game.Profile.Fuel.Amount - amount;
            origin = products[index].Origin;
            flightTime = .8f;
            flying.gameObject.SetActive(true);
            gain.gameObject.SetActive(true);
            gain.text = $"燃油 +{amount}";
            Refresh();
            Animate();
        }

        /// <summary>
        /// 油桶沿弧线飞入资源栏 数字随到达进度增长
        /// </summary>
        private void Animate()
        {
            flightTime = Mathf.Max(0, flightTime - Time.unscaledDeltaTime);
            float t = 1 - flightTime / .8f;
            float travel = Mathf.SmoothStep(0, 1, t * 1.8f);
            flying.transform.position = Vector3.Lerp(origin, can.position, travel)
                - can.right * (Mathf.Sin(travel * Mathf.PI) * 70 * can.lossyScale.x);
            flying.transform.localScale = Vector3.one * (1 - travel * .45f);
            flying.gameObject.SetActive(travel < 1);
            gain.rectTransform.anchoredPosition = gainPosition + Vector2.up * (t * 45);
            gain.alpha = Mathf.Clamp01((1 - t) * 4);
            FlightFuel fuel = game.Profile.Fuel;
            int value = previous + Mathf.RoundToInt((fuel.Amount - previous) * Mathf.SmoothStep(0, 1, (t - .25f) * 2));
            balance.text = $"{value}/{fuel.Rules.Capacity}";
            if (flightTime == 0)
                gain.gameObject.SetActive(false);
        }

        #endregion
    }
}
