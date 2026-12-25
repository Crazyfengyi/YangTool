using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 为飞行界面的按钮提供不受暂停影响的按压反馈
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class FlightButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerExitHandler, ISubmitHandler
    {
        [SerializeField, Range(.7f, 1f)] private float pressedScale = .93f; // 按下时的缩放比例
        [SerializeField, Min(.01f)] private float pressTime = .08f; // 按下时长
        [SerializeField, Min(.01f)] private float releaseTime = .16f; // 回弹时长

        private Button button; // 同节点按钮
        private Graphic surface; // 按钮射线检测图形
        private Vector4 padding; // 原始点击边距
        private Vector3 restScale; // 初始缩放
        private float factor = 1f; // 当前缩放比例
        private int? pointer; // 正在按压的指针
        private Tween motion; // 当前缩放动画

        /// <summary>
        /// 缓存按钮初始布局并保留原有点击事件
        /// </summary>
        private void Awake()
        {
            button = GetComponent<Button>();
            restScale = transform.localScale;
            surface = button.targetGraphic;
            if (surface != null)
                padding = surface.raycastPadding;
        }

        /// <summary>
        /// 仅响应可用按钮上的首次主指针按压
        /// </summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (pointer.HasValue || eventData.button != PointerEventData.InputButton.Left || !button.IsInteractable() || !button.isActiveAndEnabled)
                return;

            pointer = eventData.pointerId;
            motion?.Kill();
            motion = ScaleTo(pressedScale, pressTime, Ease.OutQuad);
        }

        /// <summary>
        /// 松开时回弹并保留快速轻触的按压反馈
        /// </summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (pointer == eventData.pointerId && eventData.button == PointerEventData.InputButton.Left)
                Release(true);
        }

        /// <summary>
        /// 拖出按钮时取消按压
        /// </summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            if (pointer == eventData.pointerId)
                Release(false);
        }

        /// <summary>
        /// 键盘和手柄确认时播放完整反馈
        /// </summary>
        public void OnSubmit(BaseEventData eventData)
        {
            if (!pointer.HasValue && isActiveAndEnabled && button.isActiveAndEnabled && button.IsInteractable())
                Release(true);
        }

        /// <summary>
        /// 只替换当前按钮自身的动画
        /// </summary>
        private void Release(bool tap)
        {
            pointer = null;
            motion?.Kill();
            var sequence = DOTween.Sequence().SetUpdate(true).SetRecyclable(false);
            if (tap && factor > pressedScale)
                sequence.Append(ScaleTo(pressedScale, pressTime * .5f, Ease.OutQuad));
            sequence.Append(ScaleTo(1f, releaseTime, Ease.OutBack));
            motion = sequence;
        }

        /// <summary>
        /// 使用真实时间驱动按钮比例
        /// </summary>
        private Tween ScaleTo(float target, float seconds, Ease ease)
        {
            return DOTween.To(() => factor, ApplyScale, target, seconds)
                .SetEase(ease).SetUpdate(true).SetRecyclable(false);
        }

        /// <summary>
        /// 按原始矩形补偿缩放以防边缘按压时误判为移出
        /// </summary>
        private void ApplyScale(float value)
        {
            factor = value;
            transform.localScale = restScale * value;
            if (surface == null)
                return;

            Rect rect = surface.rectTransform.rect;
            Vector4 bounds = new Vector4(rect.xMin, rect.yMin, -rect.xMax, -rect.yMax);
            surface.raycastPadding = (padding + bounds) / value - bounds;
        }

        /// <summary>
        /// 隐藏或复用按钮时清除未完成的手势
        /// </summary>
        private void OnDisable()
        {
            pointer = null;
            motion?.Kill();
            motion = null;
            ApplyScale(1f);
        }

        /// <summary>
        /// 切出应用时清除可能丢失的抬起事件
        /// </summary>
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && pointer.HasValue)
                Release(false);
        }
    }
}
