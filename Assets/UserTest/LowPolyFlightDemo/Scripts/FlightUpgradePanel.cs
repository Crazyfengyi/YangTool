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
        [SerializeField] private TMP_Text feedback; // 广告失败提示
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
        private readonly FlightTile[] rows = new FlightTile[7]; // 最多六项基础技能和一项进化
        private FlightGame game; // 主控制
        private int page; // 图鉴页码
        private bool pausedBook; // 是否查看已获技能
        private float opened; // 界面打开时间
        private float checkAt; // 广告状态复查时间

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
            shuffle.onClick.AddListener(RequestRefresh);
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
        internal void Offer() => Offer(false);

        /// <summary>
        /// 仅在本次激励发放后替换已展示的候选
        /// </summary>
        private void Offer(bool refresh)
        {
            FlightProgression skills = game.Run.Skills;
            if (!skills.Ready || choicePopup.IsClosing || refresh && !skills.CanRefresh)
                return;
            skills.Draw(refresh);
            deck.localScale = Vector3.one;
            choicePopup.Open();
            opened = Time.unscaledTime;
            level.text = $"等级提升   LV.{skills.Level + 1}";
            feedback.text = "";
            UpdateRefresh();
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
        /// 广告完成时核对原对局与本次升级 防止回调作用到下一组选择
        /// </summary>
        private void RequestRefresh()
        {
            if (!game.Picking || !choicePopup.IsOpen || choicePopup.IsClosing || game.Ads.Busy)
                return;
            FlightProgression skills = game.Run.Skills;
            if (!skills.CanRefresh || !game.Ads.IsAvailable)
                return;
            int current = skills.Level;
            feedback.text = "";
            game.Ads.Show(FlightRewardPlacement.FlightSkillRefresh, result =>
            {
                if (!game.Picking || game.Run.Skills != skills || skills.Level != current || !choicePopup.IsOpen || choicePopup.IsClosing)
                    return;
                if (result.Success)
                    Offer(true);
                else
                {
                    feedback.text = result.ErrorMessage;
                    UpdateRefresh();
                }
            });
            UpdateRefresh();
        }

        /// <summary>
        /// 没有新候选时禁用刷新 保留当前卡片供玩家选择
        /// </summary>
        private void UpdateRefresh()
        {
            checkAt = Time.unscaledTime + .5f;
            FlightProgression skills = game.Run.Skills;
            var ads = game.Ads;
            shuffle.interactable = !ads.Busy && skills.CanRefresh && ads.IsAvailable;
            shuffle.image.color = shuffle.interactable ? new Color32(0, 167, 119, 255) : new Color32(106, 127, 143, 255);
            remaining.text = ads.Busy ? "广告播放中" :
                skills.RefreshesLeft == 0 ? "刷新已用完" :
                !skills.CanRefresh ? "暂无可刷新技能" :
                !ads.IsAvailable ? "广告暂不可用" :
                $"广告刷新  {skills.RefreshesLeft}/{game.Data.CombatAds.Refreshes}";
        }

        /// <summary>
        /// 阻止连续点击穿透到下一次升级
        /// </summary>
        private void Choose(int index)
        {
            if (game.Ads.Busy || Time.unscaledTime - opened < .18f || !choicePopup.IsOpen)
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
            int total = evolved ? count : count + 1;
            float scale = Mathf.Min(1, 7f / total);
            for (int i = 0; i < rows.Length; i++)
            {
                var rect = (RectTransform)rows[i].transform;
                rect.localScale = Vector3.one * scale;
                int indexInPage = i == evolutionIndex && !evolved ? count : i;
                rect.anchoredPosition = Vector2.up * ((total - 1) * .5f - indexInPage) * (180 * scale);
                rows[i].gameObject.SetActive(i < count || i == evolutionIndex);
            }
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
            if (!choicePopup.IsOpen || game == null || game.Run == null)
                return;
            if (Time.unscaledTime >= checkAt)
                UpdateRefresh();
            if (game.Run.Skills.RefreshesUsed > 0)
                deck.localScale = Vector3.one * Mathf.SmoothStep(.8f, 1, (Time.unscaledTime - opened) / .2f);
        }
    }
}
