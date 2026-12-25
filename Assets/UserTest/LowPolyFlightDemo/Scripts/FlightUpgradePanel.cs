using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 升级三选一与分流派技能图鉴
    /// </summary>
    public sealed class FlightUpgradePanel : MonoBehaviour
    {
        [SerializeField] private FlightPopup choicePopup; // 升级页
        [SerializeField] private TMP_Text level; // 等级提示
        [SerializeField] private RectTransform deck; // 卡组位置
        [SerializeField] private FlightTile card; // 卡片
        [SerializeField] private Button shuffle; // 刷新
        [SerializeField] private TMP_Text remaining; // 剩余次数
        [SerializeField] private FlightPopup bookPopup; // 图鉴
        [SerializeField] private TMP_Text pageTitle; // 当前流派
        [SerializeField] private Button previous; // 上一页
        [SerializeField] private Button next; // 下一页
        [SerializeField] private Button close; // 关闭图鉴
        [SerializeField] private RectTransform list; // 技能列表
        [SerializeField] private FlightTile row; // 图鉴行
        [SerializeField] private FlightTile banner; // 进化横幅
        [SerializeField] private FlightPopup evolutionPopup; // 横幅动效

        private readonly FlightTile[] cards = new FlightTile[3]; // 三选一
        private readonly FlightTile[] rows = new FlightTile[7]; // 技能与进化
        private FlightGame game; // 主控制
        private int page; // 图鉴页码
        private bool pausedBook; // 是否查看已获技能
        private float opened; // 界面打开时间

        internal FlightPopup Evolution => evolutionPopup;
        internal bool BookOpen => bookPopup.IsOpen;

        /// <summary>
        /// 预热重复条目并注册操作
        /// </summary>
        internal void Setup(FlightGame owner)
        {
            game = owner;
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = Instantiate(card, deck);
                cards[i].Bind(i, Choose);
            }
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = Instantiate(row, list);
                ((RectTransform)rows[i].transform).anchoredPosition = Vector2.up * (3 - i) * 180;
            }
            shuffle.onClick.AddListener(() => Offer(true));
            next.onClick.AddListener(() => Page(page + 1));
            previous.onClick.AddListener(() => Page(page + 5));
            close.onClick.AddListener(() => bookPopup.Close());
            Hide();
        }

        /// <summary>
        /// 离开战斗时隐藏所有弹层
        /// </summary>
        internal void Hide()
        {
            choicePopup.HideImmediate();
            bookPopup.HideImmediate();
            evolutionPopup.HideImmediate();
        }

        /// <summary>
        /// 展示当前三张不同技能卡
        /// </summary>
        internal void Offer(bool refresh)
        {
            FlightProgression skills = game.Run.Skills;
            if (!skills.Ready || choicePopup.IsClosing || refresh && skills.Refreshed)
                return;
            skills.Draw(refresh);
            deck.localScale = Vector3.one;
            choicePopup.Open();
            opened = Time.unscaledTime;
            level.text = $"等级提升   LV.{skills.Level + 1}";
            shuffle.interactable = !refresh;
            remaining.text = refresh ? "刷新已用完" : "刷新选择   1/1";
            for (int i = 0; i < cards.Length; i++)
            {
                FlightTile tile = cards[i];
                tile.gameObject.SetActive(i < skills.Choices.Count);
                if (!tile.gameObject.activeSelf)
                    continue;
                FlightAbility skill = skills.Choices[i];
                int rank = skills.Rank(skill.Id) + 1;
                int branch = skill.Branch;
                string state = skills.Evolved(branch) ? "已进化" : $"进化 {skills.Counts[branch]}/{game.Data.EvolutionCost}";
                string badge = $"{game.Data.Branches[branch]}   LV.{rank}\n{state}";
                tile.Ability(skill, skill.Describe(rank, game.Run.Aircraft), badge, game.Data.Colors[branch]);
                float x = (i - (skills.Choices.Count - 1) * .5f) * 331;
                ((RectTransform)tile.transform).anchoredPosition = Vector2.right * x;
            }
        }

        /// <summary>
        /// 阻止连续点击穿透到下一次升级
        /// </summary>
        private void Choose(int index)
        {
            if (Time.unscaledTime - opened < .18f || !choicePopup.IsOpen)
                return;
            choicePopup.Close(() => game.Choose(index));
        }

        /// <summary>
        /// 播放进化提示
        /// </summary>
        internal void Announce(int branch)
        {
            FlightAbility evolution = game.Data.Evolutions[branch];
            banner.Ability(evolution, evolution.Description, "终极进化", game.Data.Colors[branch]);
            evolutionPopup.Open();
        }

        /// <summary>
        /// 暂停时展示当前技能或在大厅查询全部技能
        /// </summary>
        internal void OpenBook(bool owned)
        {
            pausedBook = owned;
            bookPopup.Open();
            Page(0);
        }

        /// <summary>
        /// 战斗图鉴优先展示已获得的技能和已解锁的进化
        /// </summary>
        private void Page(int index)
        {
            page = index % 6;
            FlightCatalog data = game.Data;
            pageTitle.text = $"{data.Branches[page]}   {page + 1}/6";
            bool evolved = pausedBook && game.Run.Skills.Evolved(page);
            int ownedCount = pausedBook ? ShowSkills(0, true) : 0;
            int evolutionIndex = evolved ? ownedCount : rows.Length - 1;
            int count = ShowSkills(evolved ? ownedCount + 1 : ownedCount, false);

            FlightAbility ultimate = data.Evolutions[page];
            string progress = pausedBook ? evolved ? "已进化" : $"进度 {game.Run.Skills.Counts[page]}/{data.EvolutionCost}" : $"同系选{data.EvolutionCost}次";
            rows[evolutionIndex].Guide(ultimate, ultimate.Description, progress, data.Colors[page], pausedBook && !evolved);
            for (int i = 0; i < rows.Length; i++)
                rows[i].gameObject.SetActive(i < count || i == evolutionIndex);
        }

        /// <summary>
        /// 按配置顺序填充同一获取状态的技能并返回下一行位置
        /// </summary>
        private int ShowSkills(int start, bool acquired)
        {
            FlightCatalog data = game.Data;
            FlightAircraft craft = pausedBook ? game.Run.Aircraft : data.Aircraft[game.Profile.Selected];
            foreach (FlightAbility ability in data.Skills)
            {
                if (ability.Branch != page)
                    continue;
                int rank = pausedBook ? game.Run.Skills.Rank(ability.Id) : 0;
                if ((rank > 0) != acquired)
                    continue;
                string text = ability.Describe(pausedBook ? Mathf.Max(1, rank) : 0, craft);
                string badge = pausedBook ? rank > 0 ? $"LV.{rank}" : "未获得" : $"上限 {ability.Values.Length}";
                if (!pausedBook && (ability.Id == FlightSkill.Split || ability.Id == FlightSkill.Salvo))
                    text += "  需自动追踪弹";
                rows[start++].Guide(ability, text, badge, data.Colors[page], pausedBook && rank == 0);
            }
            return start;
        }

        /// <summary>
        /// 仅在刷新时单独弹出卡组 避免与整页入场动画叠加
        /// </summary>
        private void Update()
        {
            if (choicePopup.IsOpen && game.Run.Skills.Refreshed)
                deck.localScale = Vector3.one * Mathf.SmoothStep(.8f, 1, (Time.unscaledTime - opened) / .2f);
        }
    }
}
