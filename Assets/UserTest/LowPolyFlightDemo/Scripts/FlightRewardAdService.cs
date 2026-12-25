using System;
using ShopSystem;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 广告位名称与平台上报标识保持一致
    /// </summary>
    internal enum FlightRewardPlacement { FlightFuel, FlightRevive, FlightSkillRefresh }

    /// <summary>
    /// 全场景共用一个激励广告请求 仅接受本次请求的首次有效回调
    /// </summary>
    internal sealed class FlightRewardAdService : IShopAdService
    {
        private readonly FlightCatalog catalog; // 分场景超时与奖励配置
#if UNITY_EDITOR
        private FlightPopup simulation; // 编辑器模拟窗口
        private TMPro.TMP_Text hint; // 当前广告奖励说明
#endif
        private Action<ShopAdResult> pending; // 待完成的请求
        private int request; // 请求序号
        private double deadline; // 不受暂停影响的截止时间

        internal bool Busy => pending != null;

        public bool IsAvailable
        {
            get
            {
#if UNITY_EDITOR
                return simulation != null;
#elif UNITY_DOUYIN_GAME
                var manager = GameMain.PlatformMgr.Instance;
                return manager != null && !manager.skipLookAd && manager.Platform is GameMain.PlatformDy
                    && manager.platformType == GameMain.PlatformType.DouYin && manager.PlatformData != null
                    && manager.PlatformData.TryGetValue(manager.platformType, out var config) && config != null
                    && !string.IsNullOrWhiteSpace(config.appId) && !string.IsNullOrWhiteSpace(config.adsId);
#else
                // 默认和微信平台当前直接回调成功 不允许用作领奖依据
                return false;
#endif
            }
        }

        /// <summary>
        /// 读取补给和战斗的独立配置
        /// </summary>
        internal FlightRewardAdService(FlightCatalog data) => catalog = data;

#if UNITY_EDITOR
        /// <summary>
        /// 复用补给站上层的模拟窗口
        /// </summary>
        internal void BindSimulation(FlightPopup popup, TMPro.TMP_Text label)
        {
            simulation = popup;
            hint = label;
        }
#endif

        /// <summary>
        /// 商店接口默认请求燃油补给
        /// </summary>
        public void ShowRewardedAd(Action<ShopAdResult> completed)
            => Show(FlightRewardPlacement.FlightFuel, completed);

        /// <summary>
        /// 按广告位展示激励广告并传递完整观看结果
        /// </summary>
        internal void Show(FlightRewardPlacement placement, Action<ShopAdResult> completed)
        {
            if (Busy || !IsAvailable)
            {
                completed?.Invoke(new ShopAdResult(false, "广告暂不可用"));
                return;
            }

            pending = completed;
            int id = ++request;
            int timeout = placement == FlightRewardPlacement.FlightFuel ? catalog.Fuel.AdTimeout : catalog.CombatAds.AdTimeout;
            deadline = Time.realtimeSinceStartupAsDouble + timeout;
#if UNITY_EDITOR
            hint.text = placement switch
            {
                FlightRewardPlacement.FlightRevive => "完整观看后满耐久复活",
                FlightRewardPlacement.FlightSkillRefresh => "完整观看后刷新技能选择",
                _ => $"完整观看后获得 {catalog.Fuel.AdAmount} 格燃油"
            };
            simulation.Open();
#elif UNITY_DOUYIN_GAME
            try
            {
                Debug.Log($"[抖音 TTSDK] {placement} 激励广告请求 {id}");
                GameMain.PlatformMgr.Instance.LookAd(success =>
                {
                    Debug.Log($"[抖音 TTSDK] {placement} 广告回调 {id} 完整观看 {success}");
                    Complete(id, success, "广告未看完");
                }, placement.ToString());
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[抖音 TTSDK] {placement} 广告播放失败 {id} {exception.Message}");
                Complete(id, false, "广告播放失败");
            }
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// 模拟完整观看 主动关闭或加载失败
        /// </summary>
        internal void Simulate(string error)
        {
            if (!Busy || simulation.IsClosing)
                return;
            int id = request;
            simulation.Close(() => Complete(id, error == null, error));
        }
#endif

        /// <summary>
        /// 广告超时后解除锁定并忽略迟到的结果
        /// </summary>
        internal void CheckTimeout()
        {
            if (Busy && Time.realtimeSinceStartupAsDouble >= deadline)
                Complete(request, false, "广告播放超时");
        }

        /// <summary>
        /// 清除待处理回调后再通知商店 避免同步或重复回调多发
        /// </summary>
        private void Complete(int id, bool success, string error)
        {
            if (!Busy || request != id)
                return;
            if (Time.realtimeSinceStartupAsDouble >= deadline)
            {
                success = false;
                error = "广告播放超时";
#if UNITY_EDITOR
                simulation.HideImmediate();
#endif
            }
            var callback = pending;
            pending = null;
            callback(new ShopAdResult(success, success ? null : error));
        }

        /// <summary>
        /// 离开场景时取消未完成的请求
        /// </summary>
        internal void Cancel() => pending = null;
    }
}
