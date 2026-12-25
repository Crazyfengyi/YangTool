using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 展示带颜色标签的战机优缺点
    /// </summary>
    public sealed class FlightNote : MonoBehaviour
    {
        [SerializeField] private Image badge; // 分类底色
        [SerializeField] private TMP_Text label; // 分类文字
        [SerializeField] private TMP_Text description; // 左对齐说明

        /// <summary>
        /// 更新类别和说明
        /// </summary>
        internal void Show(bool positive, string content)
        {
            badge.color = positive ? new Color32(15, 145, 110, 255) : new Color32(212, 71, 81, 255);
            label.text = positive ? "优点" : "缺点";
            description.text = content;
        }
    }
}
