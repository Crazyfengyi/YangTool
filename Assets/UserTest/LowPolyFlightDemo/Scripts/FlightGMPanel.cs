using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 大厅金币 燃油与单局战斗调试
    /// </summary>
    public sealed class FlightGMPanel : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private Button entry; // 调试入口
        [SerializeField] private TMP_Text entryText; // 锁血提示
        [SerializeField] private FlightPopup popup; // 弹窗动效
        [SerializeField] private RectTransform body; // 面板区域
        [SerializeField] private Button close; // 右上角关闭
        [SerializeField] private Button exit; // 底部返回
        [SerializeField] private TMP_Text exitText; // 返回文案
        [SerializeField] private TMP_Text balance; // 当前余额
        [SerializeField] private TMP_Text gain; // 实际到账
        [SerializeField] private Button small; // 增加一百
        [SerializeField] private Button medium; // 增加一千
        [SerializeField] private Button large; // 增加一万
        [SerializeField] private GameObject fuelPanel; // 大厅燃油调试
        [SerializeField] private TMP_Text fuelValue; // 当前燃油
        [SerializeField] private TMP_Text fuelTime; // 下次恢复
        [SerializeField] private Button fuelAdd; // 增加一格
        [SerializeField] private Button fuelFull; // 补满
        [SerializeField] private Button fuelEmpty; // 清空
        [SerializeField] private GameObject battle; // 局内专属操作
        [SerializeField] private TMP_Text health; // 当前耐久
        [SerializeField] private Button healthLock; // 锁血开关
        [SerializeField] private TMP_Text lockText; // 开关状态
        [SerializeField] private Button[] bossButtons; // 按首领出场顺序绑定
        [SerializeField] private Button[] tabs; // 流派切换
        [SerializeField] private TMP_Text[] labels; // 流派名称
        [SerializeField] private TMP_Text progress; // 进化进度
        [SerializeField] private RectTransform list; // 技能列表
        [SerializeField] private FlightGMSkillRow row; // 技能条目
        [SerializeField] private Button fill; // 整系升满
        [SerializeField] private TMP_Text notice; // 本次操作提示
        [SerializeField] private TMP_Text policy; // 测试局提醒

        private readonly FlightGMSkillRow[] rows = new FlightGMSkillRow[6]; // 各流派共用的技能行
        private FlightGame game; // 所属对局
        private bool raised; // 首领战时入口随暂停按钮上移
        private int page; // 当前流派
        private float updateFuelAt; // 下一次倒计时刷新

        #region 面板交互

        /// <summary>
        /// 绑定入口并预热各流派共用的技能行
        /// </summary>
        internal void Setup(FlightGame owner)
        {
            game = owner;
            entry.onClick.AddListener(Open);
            close.onClick.AddListener(Close);
            exit.onClick.AddListener(Close);
            small.onClick.AddListener(() => Credit(100));
            medium.onClick.AddListener(() => Credit(1000));
            large.onClick.AddListener(() => Credit(10000));
            fuelAdd.onClick.AddListener(() => AdjustFuel(false, false));
            fuelFull.onClick.AddListener(() => AdjustFuel(true, false));
            fuelEmpty.onClick.AddListener(() => AdjustFuel(false, true));
            healthLock.onClick.AddListener(ToggleLock);
            fill.onClick.AddListener(() => Grant(null, true));
            for (int i = 0; i < bossButtons.Length; i++)
            {
                int type = i;
                bossButtons[i].onClick.AddListener(() => Summon(type));
            }
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].onClick.AddListener(() => Select(index));
                labels[i].text = game.Data.Branches[i];
            }
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = Instantiate(row, list);
                ((RectTransform)rows[i].transform).anchoredPosition = Vector2.down * i * 116;
                rows[i].Setup(this);
            }
        }

        /// <summary>
        /// 随大厅与战斗状态更新入口可见性和位置
        /// </summary>
        private void LateUpdate()
        {
            if (fuelPanel.activeInHierarchy && Time.unscaledTime >= updateFuelAt)
                RefreshFuel();
            bool visible = game.CanOpenGM;
            bool boss = game.Flying && game.ShowingBossHud;
            if (entry.gameObject.activeSelf == visible && raised == boss)
                return;
            raised = boss;
            entry.gameObject.SetActive(visible);
            if (!visible)
                return;
            bool locked = game.Run != null && game.Run.HealthLocked;
            entryText.text = locked ? "GM 锁血中" : "GM";
            entry.image.color = locked ? new Color32(0, 145, 111, 255) : new Color32(16, 58, 94, 220);
            RectTransform rect = (RectTransform)entry.transform;
            rect.sizeDelta = new Vector2(locked ? 202 : 132, 68);
            rect.anchoredPosition = new Vector2(-50, game.Run == null ? -208 : -199 + (raised ? FlightGame.BossHudLift : 0));
        }

        /// <summary>
        /// 大厅显示金币和燃油 战斗中显示金币和局内操作
        /// </summary>
        private void Open()
        {
            if (popup.IsOpen || !game.OpenGM())
                return;
            bool playing = game.Run != null;
            body.sizeDelta = new Vector2(960, playing ? 1840 : 826);
            battle.SetActive(playing);
            fuelPanel.SetActive(!playing);
            if (!playing)
                RefreshFuel();
            exitText.text = playing ? "继续飞行" : "返回大厅";
            balance.text = $"当前金币   {game.Profile.Coins}";
            gain.text = "";
            if (playing)
                Select(page);
            popup.Open();
        }

        /// <summary>
        /// 调整大厅燃油并同步倒计时
        /// </summary>
        private void AdjustFuel(bool full, bool empty)
        {
            game.Profile.AdjustFuel(full, empty);
            RefreshFuel();
        }

        /// <summary>
        /// 显示调试后的油量和恢复进度
        /// </summary>
        private void RefreshFuel()
        {
            game.Profile.RefreshFuel();
            var fuel = game.Profile.Fuel;
            fuelValue.text = $"当前燃油   {fuel.Balance}";
            fuelTime.text = $"下次恢复   {fuel.Countdown}";
            updateFuelAt = Time.unscaledTime + .5f;
        }

        /// <summary>
        /// 遮罩退场后恢复原界面
        /// </summary>
        private void Close()
        {
            gain.DOKill();
            popup.Close(game.CloseGM);
        }

        /// <summary>
        /// 按实际保存金额显示即时反馈
        /// </summary>
        private void Credit(int amount)
        {
            int credited = game.AddGMCoins(amount);
            balance.text = $"当前金币   {game.Profile.Coins}";
            gain.DOKill();
            gain.text = credited > 0 ? $"+{credited}" : "已达上限";
            gain.alpha = 1;
            gain.DOFade(0, .35f).SetDelay(.7f).SetUpdate(true);
        }

        /// <summary>
        /// 场景退出时清理尚未播放完的到账反馈
        /// </summary>
        private void OnDisable() => gain.DOKill();

        #endregion

        #region 战斗调试

        /// <summary>
        /// 选中首领后关闭调试面板 自动恢复飞行
        /// </summary>
        private void Summon(int type)
        {
            if (popup.IsOpen && !popup.IsClosing && game.SummonBoss(type))
                Close();
        }

        /// <summary>
        /// 切换单局锁血
        /// </summary>
        private void ToggleLock()
        {
            game.Run.ToggleHealthLock();
            Refresh();
            notice.text = game.Run.HealthLocked ? "锁血中   护盾和受击效果正常" : "已恢复正常扣血";
        }

        /// <summary>
        /// 切换流派时保留技能目录顺序
        /// </summary>
        private void Select(int index)
        {
            page = index;
            for (int i = 0; i < tabs.Length; i++)
            {
                Color theme = game.Data.Colors[i];
                tabs[i].image.color = i == page ? theme : Color.Lerp(theme, Color.white, .86f);
                labels[i].color = i == page ? Color.white : Color.Lerp(theme, Color.black, .36f);
            }
            notice.text = "";
            Refresh();
        }

        /// <summary>
        /// 统一刷新耐久和流派等级并隐藏多余行
        /// </summary>
        private void Refresh()
        {
            FlightSkillController run = game.Run;
            FlightProgression skills = run.Skills;
            FlightCatalog data = game.Data;
            health.text = $"耐久   {run.Health}/{run.MaxHealth}";
            lockText.text = run.HealthLocked ? "锁血已开启" : "开启锁血";
            healthLock.image.color = run.HealthLocked ? new Color32(0, 154, 112, 255) : new Color32(39, 101, 151, 255);
            string state = skills.Evolved(page) ? $"已进化   {data.Evolutions[page].Title}" :
                $"进化进度   {skills.Counts[page]}/{data.EvolutionCost}";
            progress.text = $"{data.Branches[page]}流派     {state}";
            policy.text = run.TestRun ? "测试对局   金币正常结算，不计入纪录" : "锁血、召唤首领或添加技能后，金币正常结算，不计入纪录";
            int count = 0;
            bool available = false;
            foreach (FlightAbility skill in data.Skills)
                if (skill.Branch == page)
                    available |= rows[count++].Show(skill, skills.Rank(skill.Id));
            for (int i = count; i < rows.Length; i++)
                rows[i].gameObject.SetActive(false);
            float scale = Mathf.Min(1, 6f / count);
            for (int i = 0; i < count; i++)
            {
                var rect = (RectTransform)rows[i].transform;
                rect.localScale = Vector3.one * scale;
                rect.anchoredPosition = Vector2.down * i * 116 * scale;
            }
            fill.interactable = available;
        }

        /// <summary>
        /// 授予指定技能或整个流派并汇总前置能力和进化提示
        /// </summary>
        internal void Grant(FlightAbility skill, bool maximize)
        {
            FlightSkillController run = game.Run;
            FlightCatalog data = game.Data;
            bool evolved = run.Skills.Evolved(page);
            bool prerequisite = skill != null && run.Skills.NeedsHunter(skill.Id);
            if (prerequisite)
                run.GrantSkill(data.Skills[(int)FlightSkill.Hunter], false);

            int granted = 0;
            if (skill != null)
                granted = run.GrantSkill(skill, maximize);
            else
                foreach (FlightAbility ability in data.Skills)
                    if (ability.Branch == page)
                        granted += run.GrantSkill(ability, true);

            Refresh();
            string message = skill == null ? "本流派已满级" : $"{skill.Title} +{granted}";
            if (prerequisite)
                message += "   已补充自动追踪弹";
            if (!evolved && run.Skills.Evolved(page))
                message += "   进化成功";
            notice.text = message;
        }

        #endregion
#endif
    }
}
