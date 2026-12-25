using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 使用出战机型作为基准展示战机参数和玩法建议
    /// </summary>
    public sealed class FlightHangar : MonoBehaviour
    {
        [SerializeField] private TMP_Text title; // 战机名
        [SerializeField] private Image roleBadge; // 角色底色
        [SerializeField] private TMP_Text role; // 战机类型
        [SerializeField] private TMP_Text strategy; // 操作要点
        [SerializeField] private FlightMetric metric; // 属性预制体
        [SerializeField] private RectTransform columns; // 属性容器
        [SerializeField] private FlightNote note; // 说明预制体
        [SerializeField] private RectTransform notes; // 优缺点容器
        [SerializeField] private Image firstIcon; // 第一流派图标
        [SerializeField] private TMP_Text firstName; // 第一流派名
        [SerializeField] private Image secondIcon; // 第二流派图标
        [SerializeField] private TMP_Text secondName; // 第二流派名
        [SerializeField] private TMP_Text stars; // 难度星级

        private readonly FlightMetric[] metrics = new FlightMetric[5]; // 基础属性
        private FlightNote positive; // 优点
        private FlightNote negative; // 缺点

        /// <summary>
        /// 首次进入机库时生成固定数量的条目
        /// </summary>
        private void Awake()
        {
            for (int i = 0; i < metrics.Length; i++)
            {
                metrics[i] = Instantiate(metric, columns);
                ((RectTransform)metrics[i].transform).anchoredPosition = Vector2.right * (i - 2) * 182;
            }
            positive = Instantiate(note, notes);
            negative = Instantiate(note, notes);
            ((RectTransform)positive.transform).anchoredPosition = Vector2.up * 46;
            ((RectTransform)negative.transform).anchoredPosition = Vector2.down * 46;
        }

        /// <summary>
        /// 比较基础属性并更新当前预览的机型说明
        /// </summary>
        internal void Show(FlightCatalog data, FlightAircraft craft, FlightAircraft equipped)
        {
            title.text = craft.Title;
            role.text = craft.Role;
            roleBadge.color = craft.RoleColor;
            strategy.text = craft.Strategy;
            bool compare = craft != equipped;
            metrics[0].Show("速度", craft.CruisingSpeed(0, 0), equipped.CruisingSpeed(0, 0), compare);
            metrics[1].Show("转向", craft.TurnSpeed, equipped.TurnSpeed, compare, "°");
            metrics[2].Show("耐久", craft.BaseHealth, equipped.BaseHealth, compare);
            metrics[3].Show("弹道", craft.Lanes, equipped.Lanes, compare, "列");
            metrics[4].Show("射速/秒", craft.FireRate, equipped.FireRate, compare, format: "0.0");
            positive.Show(true, craft.Advantage);
            negative.Show(false, craft.Weakness);
            ShowBranch(data, craft.FirstBranch, firstIcon, firstName);
            ShowBranch(data, craft.SecondBranch, secondIcon, secondName);
            stars.text = new string('★', craft.Difficulty) + "<color=#869DB1>" + new string('☆', 5 - craft.Difficulty) + "</color>";
        }

        /// <summary>
        /// 沿用技能图鉴流派的图标与主题色
        /// </summary>
        private static void ShowBranch(FlightCatalog data, int index, Image icon, TMP_Text label)
        {
            icon.sprite = data.Evolutions[index].Icon;
            label.text = data.Branches[index];
            label.color = data.Colors[index];
        }
    }
}
