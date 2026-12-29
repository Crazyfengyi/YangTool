using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 每次按下时定位摇杆底座并在本次拖动期间保持固定
    /// </summary>
    public sealed class BlackHoleJoystick : MonoBehaviour
    {
        [SerializeField] private RectTransform pad; // 摇杆底座
        [SerializeField] private RectTransform handle; // 摇杆头
        [SerializeField, Min(1)] private float radius = 80f; // 画布内的最大行程
        [SerializeField, Range(0, .9f)] private float deadZone = .08f; // 中心静止区占行程的比例

        /// <summary>
        /// 将屏幕坐标换算到摇杆所在的画布空间
        /// </summary>
        private Vector2 LocalPoint(Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform, screenPoint, null, out Vector2 point);
            return point;
        }

        /// <summary>
        /// 在本次按下的位置建立新原点
        /// </summary>
        internal void Show(Vector2 screenPoint)
        {
            pad.anchoredPosition = LocalPoint(screenPoint);
            handle.anchoredPosition = Vector2.zero;
            pad.gameObject.SetActive(true);
        }

        /// <summary>
        /// 限制摇杆行程并将静止区外的推杆距离映射为连续力度
        /// </summary>
        internal Vector2 Read(Vector2 screenPoint)
        {
            Vector2 point = LocalPoint(screenPoint);
            Vector2 offset = Vector2.ClampMagnitude(point - pad.anchoredPosition, radius);
            handle.anchoredPosition = offset;
            float power = Mathf.InverseLerp(radius * deadZone, radius, offset.magnitude);
            return offset.normalized * power;
        }

        /// <summary>
        /// 收起摇杆并让摇杆头回中
        /// </summary>
        internal void Hide()
        {
            handle.anchoredPosition = Vector2.zero;
            pad.gameObject.SetActive(false);
        }
    }
}
