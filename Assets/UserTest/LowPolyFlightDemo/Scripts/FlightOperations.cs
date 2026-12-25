using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 战场操作与任务日志 共用原有弹窗和技能卡
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed class FlightOperations : MonoBehaviour
    {
        [SerializeField] private GameObject hud; // 战斗层
        [SerializeField] private Button turbo; // 主动加速
        [SerializeField] private Image mask; // 冷却遮罩
        [SerializeField] private Image face; // 充能亮度
        [SerializeField] private Image bolt; // 涡轮就绪标志
        [SerializeField] private Image wave; // 就绪光圈
        [SerializeField] private TMP_Text timer; // 倒计时
        [SerializeField] private TMP_Text count; // 储能次数
        [SerializeField] private TMP_Text status; // 限时强化
        [SerializeField] private TMP_Text alert; // 首领预告
        [SerializeField] private GameObject gauge; // 首领面板
        [SerializeField] private TMP_Text title; // 首领名称
        [SerializeField] private TMP_Text hp; // 耐久
        [SerializeField] private Image fill; // 血条
        [SerializeField, Min(.01f)] private float healthEaseDuration = .26f; // 首领掉血缓动时长
        [SerializeField] private Image[] drops; // 补给图标
        [SerializeField] private Sprite[] symbols; // 八种道具
        [SerializeField] private FlightPopup loot; // 击毁奖励
        [SerializeField] private TMP_Text bonus; // 击毁分数
        [SerializeField] private FlightTile card; // 奖励卡模板
        [SerializeField] private RectTransform deck; // 奖励卡组
        [SerializeField] private Button log; // 大厅入口
        [SerializeField] private FlightPopup journal; // 飞行日志
        [SerializeField] private TMP_Text tasks; // 每日任务描述
        [SerializeField] private TMP_Text taskProgress; // 每日任务进度
        [SerializeField] private TMP_Text taskRewards; // 奖励金币或领取状态
        [SerializeField] private TMP_Text left; // 左列战机
        [SerializeField] private TMP_Text leftLevel; // 左列等级
        [SerializeField] private TMP_Text leftProgress; // 左列熟练度
        [SerializeField] private TMP_Text right; // 右列战机
        [SerializeField] private TMP_Text rightLevel; // 右列等级
        [SerializeField] private TMP_Text rightProgress; // 右列熟练度
        [SerializeField] private Button claim; // 一键领取
        [SerializeField] private TMP_Text claimText; // 金币数量
        [SerializeField] private Button close; // 返回大厅

        private readonly FlightPrize[] prizes = new FlightPrize[3]; // 当前奖励
        private readonly FlightTile[] cards = new FlightTile[3]; // 三选一
        private FlightGame game; // 对局
        private FlightSquadron squad; // 战场
        private FlightScorePopups projection; // 坐标投影
        private int previous; // 上次充能
        private float flash; // 恢复特效
        private float refresh; // 状态更新
        private float dayCheck; // 跨天刷新
        private int lastHealth = -1; // 上次显示的首领耐久
        private int lastSeconds; // 上次显示的撤退倒计时
        private float healthFrom; // 本次扣血前的可见比例
        private float healthTarget; // 首领实际剩余耐久比例
        private float healthRemaining; // 剩余缓动时间
        internal bool JournalOpen => journal.IsOpen;

        /// <summary>
        /// 绑定出战功能并预热卡片
        /// </summary>
        internal void Setup(FlightGame owner, FlightSquadron source, FlightScorePopups popups)
        {
            game = owner;
            squad = source;
            projection = popups;
            ((RectTransform)gauge.transform).anchoredPosition += Vector2.up * FlightGame.BossHudLift;
            turbo.onClick.AddListener(Boost);
            log.onClick.AddListener(OpenJournal);
            close.onClick.AddListener(() => journal.Close());
            claim.onClick.AddListener(Claim);
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = Instantiate(card, deck);
                cards[i].Bind(i, Select);
                ((RectTransform)cards[i].transform).anchoredPosition = Vector2.right * (i - 1) * 330;
            }
        }

        /// <summary>
        /// 独立触控按钮不会将输入传递给摇杆
        /// </summary>
        private void Boost()
        {
            if (game.Flying)
                game.Run.Boost();
        }

        /// <summary>
        /// 在镜头完成跟随后投影补给图标
        /// </summary>
        private void LateUpdate()
        {
            if (game == null || game.Profile == null)
                return;
            log.gameObject.SetActive(game.AtHome && !game.Shopping);
            if (JournalOpen && Time.unscaledTime >= dayCheck)
            {
                dayCheck = Time.unscaledTime + 1;
                if (game.Profile.RefreshDay())
                    ShowCareer();
            }
            if (hud.activeSelf != game.Flying)
            {
                hud.SetActive(game.Flying);
                refresh = 0;
            }
            FlightBoss boss = squad.Boss;
            // GM 直接替换首领时会复用同一对象，登场时清除上一条血量的动画。
            if (boss == null || !boss.Active || boss.Age == 0)
                lastHealth = -1;
            if (!game.Flying)
                return;
            if (boss.Active)
                UpdateBossHealth(boss);
            FlightEquipment gear = game.Run.Gear;
            bool ready = !gear.Boosting && gear.Charges > 0;
            turbo.interactable = ready;
            bolt.enabled = ready;
            if (gear.Charges > previous)
                flash = .5f;
            previous = gear.Charges;
            flash = Mathf.Max(0, flash - Time.deltaTime);
            wave.canvasRenderer.SetAlpha(flash * 2);
            wave.rectTransform.localScale = Vector3.one * (1.5f - flash);
            face.rectTransform.localScale = Vector3.one * (1 + (ready ? .035f * Mathf.Sin(Time.time * 5) : 0) + flash * .22f);
            face.color = gear.Boosting ? Color.cyan : ready ? new Color32(25, 149, 248, 255) : new Color32(65, 103, 144, 255);
            mask.fillAmount = gear.Boosting ? gear.BoostLeft / game.Data.Sortie.TurboDuration : ready ? 0 : gear.Next / gear.Cooldown;
            for (int i = 0; i < drops.Length; i++)
            {
                FlightSupplies.Drop item = squad.Supplies.Items[i];
                Image image = drops[i];
                image.gameObject.SetActive(item.Visible && squad.Visible(item.Position));
                if (!image.gameObject.activeSelf)
                    continue;
                image.sprite = symbols[(int)item.Kind];
                image.rectTransform.anchoredPosition = projection.Project(item.Position) + Vector2.up * (6 + Mathf.Sin(item.Left * 4) * 5);
            }
            if (Time.time >= refresh)
            {
                refresh = Time.time + .1f;
                UpdateStatus(gear, boss);
            }
        }

        /// <summary>
        /// 每秒十次刷新限时增益与首领提示
        /// </summary>
        private void UpdateStatus(FlightEquipment gear, FlightBoss boss)
        {
            timer.text = gear.Boosting ? "加速" : gear.Charges == 0 ? $"{gear.Next:0.0}" : "";
            count.text = gear.Capacity == 1 ? "涡轮" : $"涡轮 {gear.Charges}/2";
            status.text = (gear.Barrier ? "护盾  " : "") + Buff("火力", gear.FireTime) + Buff("减速", gear.SlowTime) + Buff("双倍", gear.DoubleTime);
            gauge.SetActive(boss.Active);
            alert.text = boss.Incoming ? $"{boss.Title} 即将来袭" : boss.Retreating ? $"{boss.Title} 已撤退" : "";
            if (!boss.Active)
                return;
            title.text = $"{boss.Title}  LV.{boss.Tier + 1}    {boss.Alert}";
        }

        /// <summary>
        /// 耐久数字即时更新，连续受击时从当前显示宽度继续缓动，登场与回血直接对齐。
        /// </summary>
        private void UpdateBossHealth(FlightBoss boss)
        {
            bool changed = lastHealth != boss.Health;
            if (changed)
            {
                healthFrom = fill.rectTransform.anchorMax.x;
                healthTarget = (float)boss.Health / boss.MaxHealth;
                healthRemaining = boss.Health < lastHealth ? healthEaseDuration : 0;
                fill.color = boss.Rage ? new Color32(255, 72, 60, 255) : new Color32(255, 164, 62, 255);
            }
            if (changed || lastSeconds != boss.SecondsLeft)
            {
                lastHealth = boss.Health;
                lastSeconds = boss.SecondsLeft;
                hp.text = $"{lastHealth}/{boss.MaxHealth}    {lastSeconds}秒";
            }
            if (!changed && healthRemaining <= 0)
                return;

            healthRemaining = Mathf.Max(0, healthRemaining - Time.deltaTime);
            float remaining = healthRemaining / healthEaseDuration;
            // 纯色血条没有 Sprite，移动右锚点保持左端固定。
            fill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(healthTarget, healthFrom, remaining * remaining), 1);
        }

        /// <summary>
        /// 格式化剩余整秒
        /// </summary>
        private static string Buff(string label, float seconds) => seconds > 0 ? $"{label} {Mathf.CeilToInt(seconds)}秒  " : "";

        /// <summary>
        /// 切换奖励时复用三张卡片
        /// </summary>
        internal void OpenReward()
        {
            FlightBoss boss = squad.Boss;
            bonus.text = $"{boss.Title}   +{boss.Award} 分    +{boss.Xp} 经验";
            FlightLoot.Draw(prizes, game.Run, game.Data);
            for (int i = 0; i < cards.Length; i++)
            {
                int id = (int)prizes[i];
                var skill = new FlightAbility { Title = FlightLoot.Titles[id], Icon = game.Data.Skills[(int)FlightLoot.Icons[id]].Icon };
                bool immediate = prizes[i] == FlightPrize.Cash || prizes[i] == FlightPrize.Repair;
                cards[i].Ability(skill, FlightLoot.Details[id], immediate ? "立即生效" : "本局强化", new Color32(15, 130, 98, 255));
            }
            loot.Open();
        }

        /// <summary>
        /// 退场结束后只提交一次奖励
        /// </summary>
        private void Select(int index)
        {
            if (loot.IsOpen && !loot.IsClosing)
                loot.Close(() => game.TakeReward(prizes[index]));
        }

        /// <summary>
        /// 打开任务与六机熟练度记录
        /// </summary>
        private void OpenJournal()
        {
            if (!game.AtHome || game.Shopping)
                return;
            game.Profile.RefreshDay();
            ShowCareer();
            journal.Open();
        }

        /// <summary>
        /// 刷新任务和等级
        /// </summary>
        private void ShowCareer()
        {
            FlightCareer data = game.Profile.Career;
            (tasks.text, taskProgress.text, taskRewards.text) = data.Tasks();
            int amount = data.Rewards();
            claim.interactable = amount > 0;
            claimText.text = amount > 0 ? $"领取  {amount} 金币" : "暂无可领奖励";
            ShowMastery(0, left, leftLevel, leftProgress);
            ShowMastery(1, right, rightLevel, rightProgress);
        }

        /// <summary>
        /// 按战机顺序交错填充两组熟练度 保持机名和数值各自对齐
        /// </summary>
        private void ShowMastery(int first, TMP_Text names, TMP_Text levels, TMP_Text progress)
        {
            string[] titles = new string[3];
            string[] ranks = new string[3];
            string[] values = new string[3];
            for (int row = 0; row < titles.Length; row++)
            {
                int id = first + row * 2;
                titles[row] = game.Data.Aircraft[id].Title;
                (ranks[row], values[row]) = game.Profile.Career.Rank(id);
            }
            names.text = string.Join("\n", titles);
            levels.text = string.Join("\n", ranks);
            progress.text = string.Join("\n", values);
        }

        /// <summary>
        /// 同步大厅金币
        /// </summary>
        private void Claim()
        {
            if (!JournalOpen || journal.IsClosing)
                return;
            game.Profile.ClaimDaily();
            game.RefreshBalance();
            ShowCareer();
        }
    }
}
