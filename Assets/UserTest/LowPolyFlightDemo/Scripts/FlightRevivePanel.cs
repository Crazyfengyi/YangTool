using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 阵亡时等待玩家选择并在原地复活后展示保护效果
    /// </summary>
    public sealed class FlightRevivePanel : MonoBehaviour
    {
        [SerializeField] private FlightPopup popup; // 复活窗口
        [SerializeField] private Image aircraft; // 出战飞机
        [SerializeField] private TMP_Text stats; // 当前得分与等级
        [SerializeField] private TMP_Text duration; // 本局生存时间
        [SerializeField] private TMP_Text remaining; // 复活次数
        [SerializeField] private TMP_Text detail; // 保护效果说明
        [SerializeField] private TMP_Text notice; // 未领取奖励提示
        [SerializeField] private Button watch; // 观看激励广告
        [SerializeField] private TMP_Text caption; // 播放状态
        [SerializeField] private Button decline; // 放弃并结算
        [SerializeField] private RectTransform fx; // 机身上方特效
        [SerializeField] private Image pulse; // 绿色光环
        [SerializeField] private Image toastBack; // 飘字底色
        [SerializeField] private Image shieldBack; // 无敌时间底色
        [SerializeField] private TMP_Text toast; // 复活飘字
        [SerializeField] private TMP_Text protection; // 无敌倒计时

        private FlightGame game; // 当前对局
        private float checkAt; // 下次检查广告可用性
        private float age; // 已恢复飞行时间
        private int lastSecond; // 最近显示的保护秒数

        internal bool Protecting { get; private set; }

        /// <summary>
        /// 注册复活和放弃操作
        /// </summary>
        internal void Setup(FlightGame owner)
        {
            game = owner;
            watch.onClick.AddListener(RequestRevive);
            decline.onClick.AddListener(Decline);
        }

        /// <summary>
        /// 展示本局快照 不提前发放任何结算奖励
        /// </summary>
        internal void Open(int score, int seconds)
        {
            FlightSkillController run = game.Run;
            FlightCombatAds rules = game.Data.CombatAds;
            aircraft.sprite = run.Aircraft.Preview;
            stats.text = $"得分  {score}      等级  {run.Skills.Level}";
            duration.text = $"生存时间  {FlightGame.FormatTime(seconds)}";
            remaining.text = $"剩余复活次数   {run.RevivesLeft}/{rules.Revives}";
            remaining.color = run.RevivesLeft == 1 ? new Color32(221, 100, 17, 255) : new Color32(12, 121, 98, 255);
            detail.text = $"恢复全部耐久并获得 {rules.Immunity:0.##} 秒无敌\n清除当前所有导弹";
            notice.text = "";
            popup.Open();
            Refresh();
        }

        /// <summary>
        /// 暂停时仍可等待广告服务恢复
        /// </summary>
        private void Update()
        {
            if (game != null && popup.IsOpen && !popup.IsClosing && Time.unscaledTime >= checkAt)
                Refresh();
        }

        /// <summary>
        /// 广告不可用时保留主动结算入口
        /// </summary>
        private void Refresh()
        {
            checkAt = Time.unscaledTime + .5f;
            FlightRewardAdService ads = game.Ads;
            watch.interactable = !ads.Busy && ads.IsAvailable;
            watch.image.color = watch.interactable ? new Color32(0, 167, 119, 255) : new Color32(106, 127, 143, 255);
            decline.interactable = !ads.Busy;
            caption.text = ads.Busy ? "广告播放中" : ads.IsAvailable ? "观看广告复活" : "广告暂不可用";
        }

        /// <summary>
        /// 仅原对局仍在等待复活时接受观看结果
        /// </summary>
        private void RequestRevive()
        {
            if (!game.Reviving || popup.IsClosing || game.Ads.Busy || !game.Ads.IsAvailable)
                return;
            FlightSkillController run = game.Run;
            notice.text = "";
            game.Ads.Show(FlightRewardPlacement.FlightRevive, result =>
            {
                if (!game.Reviving || game.Run != run || !popup.IsOpen || popup.IsClosing)
                    return;
                if (result.Success)
                    popup.Close(game.ContinueAfterRevive);
                else
                {
                    notice.text = result.ErrorMessage;
                    Refresh();
                }
            });
            Refresh();
        }

        /// <summary>
        /// 放弃时等待弹窗退场后完成结算
        /// </summary>
        private void Decline()
        {
            if (game.Reviving && !game.Ads.Busy && !popup.IsClosing)
                popup.Close(game.Finish);
        }

        /// <summary>
        /// 保护时间从实际恢复飞行开始计算
        /// </summary>
        internal void BeginProtection()
        {
            age = 0;
            lastSecond = -1;
            Protecting = true;
            Step(0, game.Run.Immunity, Vector2.zero);
        }

        /// <summary>
        /// 按战斗时间扩散光环并向上淡出提示
        /// </summary>
        internal void Step(float dt, float immunity, Vector2 position)
        {
            age += dt;
            fx.anchoredPosition = position;
            float t = Mathf.Clamp01(age / .85f);
            pulse.rectTransform.localScale = Vector3.one * Mathf.Lerp(.32f, 1.5f, t * (2 - t));
            pulse.canvasRenderer.SetAlpha(1 - t);
            toast.rectTransform.anchoredPosition = Vector2.up * (172 + 94 * age);
            toast.alpha = Mathf.Clamp01((1.3f - age) * 3);
            toastBack.rectTransform.anchoredPosition = toast.rectTransform.anchoredPosition;
            toastBack.canvasRenderer.SetAlpha(toast.alpha);
            int seconds = Mathf.CeilToInt(immunity);
            if (seconds != lastSecond)
            {
                lastSecond = seconds;
                shieldBack.enabled = seconds > 0;
                protection.text = seconds > 0 ? $"无敌  {seconds} 秒" : "";
            }
            if (seconds == 0 && age >= 1.3f)
                EndProtection();
        }

        /// <summary>
        /// 暂停或选卡时临时隐藏保护效果
        /// </summary>
        internal void SetFlying(bool flying) => fx.gameObject.SetActive(flying && Protecting);

        /// <summary>
        /// 本次保护结束或离开战斗时清除特效
        /// </summary>
        internal void EndProtection()
        {
            Protecting = false;
            SetFlying(false);
        }
    }
}
