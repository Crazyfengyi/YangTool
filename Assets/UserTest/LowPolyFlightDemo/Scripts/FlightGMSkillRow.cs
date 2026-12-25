using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 调试面板中可按等级授予的单项技能
    /// </summary>
    public sealed class FlightGMSkillRow : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private Image icon; // 技能图标
        [SerializeField] private TMP_Text title; // 名称
        [SerializeField] private TMP_Text rank; // 当前等级
        [SerializeField] private Button add; // 提升一级
        [SerializeField] private Button max; // 直接升满

        private FlightAbility skill; // 当前展示的技能

        /// <summary>
        /// 注册一次并随流派切换复用当前行
        /// </summary>
        internal void Setup(FlightGMPanel panel)
        {
            add.onClick.AddListener(() => panel.Grant(skill, false));
            max.onClick.AddListener(() => panel.Grant(skill, true));
        }

        /// <summary>
        /// 刷新技能进度并返回是否仍有可提升等级
        /// </summary>
        internal bool Show(FlightAbility ability, int level)
        {
            gameObject.SetActive(true);
            skill = ability;
            icon.sprite = skill.Icon;
            title.text = skill.Title;
            bool available = level < skill.Values.Length;
            rank.text = available ? $"{level}/{skill.Values.Length}" : "<color=#008961>已满级</color>";
            add.interactable = max.interactable = available;
            return available;
        }
#endif
    }
}
