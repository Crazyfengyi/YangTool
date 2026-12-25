using TMPro;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 展示单项战机属性和相对出战机型的差值
    /// </summary>
    public sealed class FlightMetric : MonoBehaviour
    {
        [SerializeField] private TMP_Text caption; // 属性名称
        [SerializeField] private TMP_Text value; // 预览数值
        [SerializeField] private TMP_Text delta; // 相对差值

        /// <summary>
        /// 以统一精度显示数值和带符号的差值
        /// </summary>
        internal void Show(string title, float current, float baseline, bool compare, string unit = "", string format = "0.#")
        {
            caption.text = title;
            value.text = current.ToString(format) + unit;
            float change = current - baseline;
            delta.color = change > 0 ? new Color32(7, 137, 98, 255)
                : change < 0 ? new Color32(207, 65, 68, 255) : new Color32(117, 143, 162, 255);
            delta.text = !compare ? "" : Mathf.Approximately(change, 0) ? "—" : change.ToString("+0.#;-0.#") + unit;
        }
    }
}
