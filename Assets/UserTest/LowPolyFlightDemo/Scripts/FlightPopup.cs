using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 以独立于战斗的时间播放弹窗开关动效
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FlightPopup : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group; // 弹窗内容
        [SerializeField] private Image backdrop; // 可选的全屏遮罩
        [SerializeField, Min(.05f)] private float duration = .28f; // 入场时长
        [SerializeField, Min(.05f)] private float closeDuration = .18f; // 退场时长
        [SerializeField, Range(.5f, 1f)] private float startScale = .86f; // 起始缩放
        [SerializeField] private float rise = 32f; // 上移距离

        private Sequence motion; // 当前补间
        private float deadline; // 动画失去驱动时的最晚完成时间
        private System.Action closed; // 退场后待执行的操作
        private RectTransform content; // 动画作用的矩形
        private Vector2 position; // 原始布局位置
        private Vector3 scale; // 原始缩放
        private float opacity; // 原始透明度
        private float shade; // 遮罩目标透明度
        private bool raycasts; // 初始射线状态
        private bool interactable; // 初始交互状态

        private GameObject Root => backdrop != null ? backdrop.gameObject : gameObject;
        internal bool IsOpen => Root.activeSelf;
        internal bool IsClosing { get; private set; }
        internal float CloseDuration => closeDuration;

        /// <summary>
        /// 激活包括遮罩在内的完整弹层
        /// </summary>
        internal void Open()
        {
            if (IsClosing)
                HideImmediate();
            Root.SetActive(true);
        }

        /// <summary>
        /// 状态重置时取消动画和待执行的回调
        /// </summary>
        internal void HideImmediate()
        {
            Root.SetActive(false);
        }

        /// <summary>
        /// 从当前画面开始退场并在收起遮罩后执行一次后续操作
        /// </summary>
        internal void Close(System.Action onClosed = null)
        {
            if (IsClosing || !isActiveAndEnabled)
                return;

            IsClosing = true;
            motion?.Kill();
            closed = onClosed;
            deadline = Time.unscaledTime + closeDuration + .1f;
            group.blocksRaycasts = false;
            group.interactable = false;
            motion = DOTween.Sequence().SetUpdate(true).SetRecyclable(false)
                .Join(group.DOFade(0, closeDuration).SetEase(Ease.InOutSine))
                .Join(content.DOAnchorPos(position - Vector2.up * rise, closeDuration).SetEase(Ease.InQuad))
                .Join(content.DOScale(scale * startScale, closeDuration).SetEase(Ease.InQuad));
            if (backdrop != null)
                motion.Join(backdrop.DOFade(0, closeDuration).SetEase(Ease.InQuad));
            motion.OnComplete(FinishClose);
        }

        /// <summary>
        /// 先收起遮罩再执行一次回调以允许连续升级立即打开下一页
        /// </summary>
        private void FinishClose()
        {
            motion = null;
            var callback = closed;
            HideImmediate();
            callback?.Invoke();
        }

        /// <summary>
        /// 每次打开沿用当前布局并让遮罩独立淡入
        /// </summary>
        private void OnEnable()
        {
            content = (RectTransform)transform;
            position = content.anchoredPosition;
            scale = content.localScale;
            opacity = group.alpha;
            raycasts = group.blocksRaycasts;
            interactable = group.interactable;
            group.blocksRaycasts = false;
            group.alpha = 0;
            content.localScale = scale * startScale;
            content.anchoredPosition = position - Vector2.up * rise;
            deadline = Time.unscaledTime + duration + .1f;

            motion = DOTween.Sequence().SetUpdate(true).SetRecyclable(false)
                .Join(group.DOFade(opacity, duration * .65f).SetEase(Ease.OutQuad))
                .Join(content.DOAnchorPos(position, duration).SetEase(Ease.OutCubic))
                .Join(content.DOScale(scale, duration).SetEase(Ease.OutBack, 1.6f))
                .InsertCallback(duration * .65f, RestoreInput);

            if (backdrop != null)
            {
                shade = backdrop.color.a;
                SetShade(0);
                motion.Insert(0, backdrop.DOFade(shade, duration * .7f).SetEase(Ease.OutQuad));
            }
            motion.OnComplete(FinishOpen);
        }

        /// <summary>
        /// 使用独立于补间驱动的时钟避免不可见弹窗阻塞暂停中的战斗
        /// </summary>
        private void Update()
        {
            if (motion == null || Time.unscaledTime < deadline)
                return;

            motion.Kill();
            if (IsClosing)
                FinishClose();
            else
                FinishOpen();
        }

        /// <summary>
        /// 入场结束时恢复完整布局和射线检测
        /// </summary>
        private void FinishOpen()
        {
            motion = null;
            RestoreLayout();
        }

        /// <summary>
        /// 内容可见后恢复交互
        /// </summary>
        private void RestoreInput()
        {
            group.blocksRaycasts = raycasts;
        }

        /// <summary>
        /// 保留界面原有的遮罩颜色
        /// </summary>
        private void SetShade(float alpha)
        {
            Color color = backdrop.color;
            color.a = alpha;
            backdrop.color = color;
        }

        /// <summary>
        /// 中途关闭也要恢复初始状态以免下次打开时累积偏移
        /// </summary>
        private void OnDisable()
        {
            motion?.Kill();
            motion = null;
            closed = null;
            IsClosing = false;
            RestoreLayout();
        }

        /// <summary>
        /// 还原本次打开前缓存的内容和遮罩状态
        /// </summary>
        private void RestoreLayout()
        {
            content.localScale = scale;
            content.anchoredPosition = position;
            group.alpha = opacity;
            group.interactable = interactable;
            RestoreInput();
            if (backdrop != null)
                SetShade(shade);
        }
    }
}
