using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 机库缩略图 升级卡与图鉴条目共用的信息绑定
    /// </summary>
    public sealed class FlightTile : MonoBehaviour
    {
        private static readonly Color DimmedBackground = new Color32(153, 176, 196, 255); // 未获得技能底色
        private static readonly Color DimmedIcon = new Color32(137, 152, 167, 255); // 未获得技能图标色
        private static readonly Color DimmedTag = new Color32(45, 69, 91, 255); // 未获得技能状态色

        [SerializeField] private Image background; // 底板
        [SerializeField] private Image icon; // 插图
        [SerializeField] private TMP_Text title; // 主标题
        [SerializeField] private TMP_Text description; // 说明
        [SerializeField] private TMP_Text tag; // 等级与类型
        [SerializeField] private Button button; // 选择按钮

        /// <summary>
        /// 向面板转发卡片索引
        /// </summary>
        internal void Bind(int index, System.Action<int> click)
        {
            button.onClick.AddListener(() => click(index));
        }

        /// <summary>
        /// 设置机型缩略图状态
        /// </summary>
        internal void Aircraft(FlightAircraft craft, bool owned, bool selected, bool equipped)
        {
            icon.sprite = craft.Preview;
            background.color = selected ? new Color32(255, 215, 91, 255) : new Color32(231, 250, 255, 255);
            title.text = equipped ? "出战中" : owned ? "已拥有" : craft.Cost.ToString();
            icon.color = owned ? Color.white : new Color(.63f,.76f,.85f);
        }

        /// <summary>
        /// 显示技能与进化卡的图标和说明
        /// </summary>
        internal void Ability(FlightAbility skill, string detail, string badge, Color tint)
        {
            icon.sprite = skill.Icon;
            title.text = skill.Title;
            description.text = detail;
            tag.text = badge;
            tag.color = tint;
        }

        /// <summary>
        /// 翻页复用图鉴条目时同步恢复亮度 保留未获得技能的文字对比度
        /// </summary>
        internal void Guide(FlightAbility skill, string detail, string badge, Color tint, bool dimmed)
        {
            Ability(skill, detail, badge, dimmed ? DimmedTag : tint);
            background.color = dimmed ? DimmedBackground : Color.white;
            icon.color = dimmed ? DimmedIcon : Color.white;
        }
    }
}
