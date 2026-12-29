#if UNITY_EDITOR
using DG.Tweening;
#endif
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace YangTools.Demos
{
    /// <summary>
    /// 管理飞行生存计时 耐久 暂停与结算
    /// </summary>
    public sealed class FlightGame : MonoBehaviour
    {
        internal const float BossHudLift = 44f; // 首领战顶部信息区上移量（设计像素）

        [SerializeField] private FlightCatalog catalog; // 战机与技能目录
        [SerializeField] private FlightLobby lobby; // 大厅
        [SerializeField] private FlightUpgradePanel upgrade; // 升级与图鉴
        [SerializeField] private FlightFuelShop fuelShopPrefab; // 燃油补给站
        [SerializeField] private FlightRevivePanel revivePrefab; // 广告复活窗口与保护效果
        [SerializeField] private FlightOperations operationsPrefab; // 涡轮 首领与飞行日志
        [SerializeField] private TMP_Text takeoffCost; // 大厅起飞消耗
        [SerializeField] private TMP_Text retryCost; // 重新挑战消耗
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private FlightGMPanel gmPanel; // 开发版调试面板预制体
#endif
        [SerializeField] private Button homeButton; // 返回首页
        [SerializeField] private Button skillsButton; // 查看技能
        [SerializeField] private GameObject progress; // 经验区域
        [SerializeField] private RectTransform xpFill; // 经验进度
        [SerializeField, Min(.01f)] private float xpFillDuration = .26f; // 经验条增长时长
        [SerializeField] private TMP_Text level; // 等级
        [SerializeField] private FlightTacticHud tacticHud = new(); // 战术编队状态
        [SerializeField] private TMP_Text buff; // 战斗提示
        [SerializeField] private GameObject feverEdge; // 狂热边缘
        [SerializeField] private GameObject evolutionFx; // 进化特效
        [SerializeField] private FlightPlane plane; // 玩家飞机
        [SerializeField] private FlightCamera view; // 跟随相机
        [SerializeField] private FlightSquadron squadron; // 导弹调度
        [SerializeField] private FloatingJoystick stick; // 浮动摇杆
        [SerializeField] private TMP_Text clock; // 计时器
        [SerializeField] private TMP_Text scoreLabel; // 本局得分
        [SerializeField] private FlightScorePopups popups; // 得分飘字
        [SerializeField, Min(1)] private int pointsPerDodge = 200; // 首次躲避得分
        [SerializeField, Min(1)] private int pointsPerCollision = 200; // 每次导弹互撞得分
        [SerializeField, Min(1)] private int pointsPerMissile = 100; // 每枚击毁得分
        [SerializeField] private RectTransform hearts; // 耐久图标容器
        [SerializeField] private Image heart; // 首个耐久图标
        [SerializeField] private Button pause; // 暂停按钮
        [SerializeField] private FlightPopup actionPopup; // 结算与暂停面板
        [SerializeField] private TMP_Text title; // 面板标题
        [SerializeField] private TMP_Text result; // 本次与最佳成绩
        [SerializeField] private FlightMasteryResult masteryResult; // 本局战机熟练度
        [SerializeField] private Button resultFuel; // 结算补给入口
        [SerializeField] private TMP_Text resultFuelValue; // 结算燃油余量
        [SerializeField] private TMP_Text resultFuelTime; // 下次恢复时间
        [SerializeField] private Button action; // 继续或重开按钮
        [SerializeField] private TMP_Text caption; // 按钮文字
        [SerializeField, Min(0f)] private float invincibleTime = 2f; // 受击保护时间

        /// <summary>
        /// 同一时刻只允许一种界面接收操作
        /// </summary>
        private enum Stage { Lobby, Takeoff, Flying, Picking, Loot, Evolution, Paused, Reviving, Result, Debugging }
        private FlightOperations operations; // 当前战场界面

        private Stage stage; // 当前阶段
        private FlightFuelShop fuelShop; // 共享补给窗口
        private FlightRevivePanel revivePanel; // 复活窗口
        private float elapsed; // 生存时长
        private float transition; // 过渡时长
        private float previousScale; // 原时间倍率
        private int score; // 本局累计得分
        private int seconds; // 已显示的秒数
        private int lastHealth; // 上一次绘制的耐久
        private int lastLevel; // 上一次绘制的等级
        private int lastExperience; // 上一次绘制的经验
        private float xpFrom; // 本次增长的起始比例
        private float xpTarget; // 实际经验对应的目标比例
        private float xpRemaining; // 剩余缓动时间
        private int lastFever; // 上一次绘制的狂热时长
        private int lastCombo; // 上一次绘制的连击
        private string lastAlert; // 当前特殊袭击提示
        private bool tactical; // 进化后为战术栏留出提示位置
        private bool bossHud; // 首领占用顶部信息区
        private Vector2 buffPosition; // 常规战斗提示位置

        internal FlightProfile Profile { get; private set; }
        internal FlightRewardAdService Ads { get; private set; }
        internal bool Reviving => stage == Stage.Reviving;
        internal bool Picking => stage == Stage.Picking;
        internal FlightSkillController Run { get; private set; }
        internal FlightCatalog Data => catalog;
        internal FlightPlane Plane => plane;
        internal bool AtHome => stage == Stage.Lobby && lobby.AtHome && !upgrade.BookOpen && !operations.JournalOpen;
        internal bool Flying => stage == Stage.Flying;
        internal bool ShowingBossHud => bossHud;
        internal bool Shopping => fuelShop != null && fuelShop.IsOpen;
        internal bool AtResult => stage == Stage.Result && !actionPopup.IsClosing;

        #region 流程控制

#if UNITY_EDITOR
        /// <summary>
        /// 关闭域重载时恢复上次退出后残留退出标记的旧版动画驱动
        /// </summary>
        private void Awake()
        {
            if (DOTween.instance != null)
                return;

            var quitting = typeof(DOTween).GetField("isQuitting",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            if (!(quitting?.GetValue(null) is true))
                return;

            // 仅在驱动已经销毁时重建并保留项目原有动画选项
            bool safeMode = DOTween.useSafeMode;
            bool recycle = DOTween.defaultRecyclable;
            var logging = DOTween.logBehaviour;
            DOTween.Clear(true);
            quitting.SetValue(null, false);
            DOTween.Init(recycle, safeMode, logging);
        }

        /// <summary>
        /// 脚本热重载丢失运行数据后仅重新加载独立运行的演示场景
        /// </summary>
        private void ReloadDemo()
        {
            enabled = false;
            var scene = gameObject.scene;
            if (UnityEngine.SceneManagement.SceneManager.sceneCount != 1 || scene.name != "LowPolyFlightDemo")
                return;

            Time.timeScale = previousScale;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        }
#endif

        /// <summary>
        /// 初始化局外数据并绑定界面
        /// </summary>
        private void Start()
        {
            previousScale = Time.timeScale;
            buffPosition = buff.rectTransform.anchoredPosition;
            Profile = new FlightProfile(settings: catalog.Fuel);
            Ads = new FlightRewardAdService(catalog);
            lobby.Setup(this);
            upgrade.Setup(this);
            takeoffCost.text = retryCost.text = $"-{catalog.Fuel.Cost}";
            operations = Instantiate(operationsPrefab, pause.transform.parent);
            operations.Setup(this, squadron, popups);
            revivePanel = Instantiate(revivePrefab, pause.transform.parent);
            revivePanel.Setup(this);
            fuelShop = Instantiate(fuelShopPrefab, pause.transform.parent);
            fuelShop.Setup(this);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Instantiate(gmPanel, pause.transform.parent).Setup(this);
#endif
            squadron.Scored += AwardPoints;
            pause.onClick.AddListener(Pause);
            action.onClick.AddListener(Continue);
            resultFuel.onClick.AddListener(OpenResultShop);
            homeButton.onClick.AddListener(ReturnToLobby);
            skillsButton.onClick.AddListener(OpenGuide);
            Home();
        }

        /// <summary>
        /// 解除事件并恢复进入场景前的时间倍率
        /// </summary>
        private void OnDestroy()
        {
            Ads?.Cancel();
            Time.timeScale = previousScale;
            squadron.Scored -= AwardPoints;
            pause.onClick.RemoveListener(Pause);
            action.onClick.RemoveListener(Continue);
            resultFuel.onClick.RemoveListener(OpenResultShop);
            homeButton.onClick.RemoveListener(ReturnToLobby);
            skillsButton.onClick.RemoveListener(OpenGuide);
        }

        /// <summary>
        /// 退场完成后再清理本局并显示大厅
        /// </summary>
        private void ReturnToLobby()
        {
            if (!fuelShop.IsOpen)
                actionPopup.Close(Home);
        }

        /// <summary>
        /// 主动退出不触发结算
        /// </summary>
        private void Home()
        {
            stage = Stage.Lobby;
            Time.timeScale = previousScale;
            squadron.ResetWave();
            popups.Clear();
            plane.ResetFlight();
            Run = null;
            upgrade.Hide();
            actionPopup.HideImmediate();
            SetHud(false);
            lobby.Open(false);
            view.Display(0);
            lobby.Display(0);
        }

        /// <summary>
        /// 打开全部技能或当前技能图鉴
        /// </summary>
        internal void OpenGuide()
        {
            upgrade.OpenBook(stage == Stage.Paused);
        }

        /// <summary>
        /// 从大厅或结算统一扣油 无油时保留当前界面并打开补给站
        /// </summary>
        internal void Launch()
        {
            bool retry = stage == Stage.Result;
            if (fuelShop.IsOpen || actionPopup.IsClosing || !retry && !AtHome)
                return;
            if (!Profile.TryTakeoff())
            {
                fuelShop.Open(retry ? FlightFuelSource.Retry : FlightFuelSource.Takeoff);
                return;
            }
            if (retry)
            {
                actionPopup.Close(Restart);
                return;
            }
            stage = Stage.Takeoff;
            transition = 0;
            lobby.gameObject.SetActive(false);
        }

        /// <summary>
        /// 清空上一局的运行状态
        /// </summary>
        private void Restart()
        {
            Time.timeScale = previousScale;
            stage = Stage.Flying;
            Run = new FlightSkillController(catalog, catalog.Aircraft[Profile.Selected], invincibleTime);
            plane.Equip(Run.Aircraft, Profile.Selected);
            elapsed = score = 0;
            seconds = lastHealth = lastLevel = lastExperience = lastFever = lastCombo = -1;
            scoreLabel.text = "得分  0";
            popups.Clear();
            actionPopup.HideImmediate();
            lobby.gameObject.SetActive(false);
            upgrade.Hide();
            SetHud(true);
            plane.ResetFlight();
            view.ResetView();
            squadron.ResetWave();
            squadron.BeginSortie(catalog);
            RefreshHud();
        }

        /// <summary>
        /// 展示时采用独立时钟 战斗分步检查碰撞
        /// </summary>
        private void Update()
        {
#if UNITY_EDITOR
            // 运行中重编译会丢失非序列化的局内数据和对象池管理器
            if (Profile == null)
            {
                ReloadDemo();
                return;
            }
#endif
            Ads.CheckTimeout();
            if (stage == Stage.Lobby || stage == Stage.Takeoff)
            {
                if (stage == Stage.Takeoff)
                    transition += Time.unscaledDeltaTime;
                float blend = stage == Stage.Lobby ? 0 : Mathf.SmoothStep(0, 1, transition / .8f);
                view.Display(blend);
                lobby.Display(blend);
                if (blend >= 1)
                    Restart();
                return;
            }
            if (stage == Stage.Evolution)
            {
                transition -= Time.unscaledDeltaTime;
                FlightPopup popup = upgrade.Evolution;
                float fade = Mathf.Clamp01(transition / popup.CloseDuration);
                evolutionFx.transform.localScale = Vector3.one * (Mathf.Lerp(2f, .5f, transition / 1.3f) * fade);
                if (transition <= popup.CloseDuration && !popup.IsClosing)
                    popup.Close(FinishEvolution);
                return;
            }
            if (stage != Stage.Flying)
                return;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
#else
            if (Input.GetKeyDown(KeyCode.Space))
#endif
                Run.Boost();
            Vector2 direction = ReadDirection();
            float remaining = Time.deltaTime;
            while (remaining > 0 && stage == Stage.Flying)
            {
                float dt = Mathf.Min(remaining, 1f / 60f);
                remaining -= dt;
                Simulate(direction, dt);
            }
            RefreshHud();
        }

        /// <summary>
        /// 横幅退场后再处理溢出的升级经验
        /// </summary>
        private void FinishEvolution()
        {
            evolutionFx.SetActive(false);
            NextChoice();
        }

        /// <summary>
        /// 完成整步战斗后优先结算阵亡 再处理升级
        /// </summary>
        private void Simulate(Vector2 direction, float dt)
        {
            int prior = (int)elapsed;
            elapsed += dt;
            if ((int)elapsed > prior)
                Run.Skills.Gain(catalog.SurvivalXp);
            Run.Gear.Tick(dt);
            view.Thrust = Run.Gear.Thrust;
            plane.Fly(direction, Run, dt);
            squadron.Supplies.Collect(this, squadron, popups);
            bool hit = squadron.Tick(plane, elapsed, dt, Run);
            FlightBoss boss = squadron.Boss;
            if (boss.Resolve(elapsed))
            {
                hit = false;
                Run.Gear.Bosses++;
                boss.Award = Mathf.RoundToInt(boss.Award * Run.Gear.ScoreRate);
                score += boss.Award;
                scoreLabel.text = $"得分  {score}";
                Run.Skills.Gain(boss.Xp);
            }
            view.FrameBattle(boss, elapsed);
            if (hit && !Run.Protected)
            {
                Run.Damage(squadron, plane.transform.position);
                view.Shake();
                if (Run.Health == 0)
                {
                    Crash();
                    return;
                }
            }
            if (revivePanel.Protecting)
                revivePanel.Step(dt, Run.Immunity, popups.Project(plane.transform.position));
            if (Run.Skills.Ready || boss.Award > 0)
                NextChoice();
        }

        /// <summary>
        /// 统一处理经验溢出与恢复战斗
        /// </summary>
        private void NextChoice()
        {
            if (squadron.Boss.Award > 0)
            {
                stage = Stage.Loot;
                Time.timeScale = 0;
                Controls(false);
                operations.OpenReward();
                RefreshHud();
                return;
            }
            bool ready = Run.Skills.Ready;
            stage = ready ? Stage.Picking : Stage.Flying;
            Time.timeScale = ready ? 0 : previousScale;
            Controls(!ready);
            if (ready)
                upgrade.Offer();
            RefreshHud();
        }

        /// <summary>
        /// 学习技能并在进化时短暂展示专属横幅
        /// </summary>
        internal void Choose(int index)
        {
            if (stage != Stage.Picking || Ads.Busy || index < 0 || index >= Run.Skills.Choices.Count)
                return;
            FlightAbility chosen = Run.Skills.Choices[index];
            int branch = Run.Skills.Learn(chosen);
            Run.Apply(chosen.Id, branch);
            ResolveEvolution(branch);
        }

        /// <summary>
        /// 首领奖励优先于溢出经验 领取后不再重复展示
        /// </summary>
        internal void TakeReward(FlightPrize prize)
        {
            if (stage != Stage.Loot || squadron.Boss.Award <= 0)
                return;
            squadron.Boss.Award = 0;
            ResolveEvolution(FlightLoot.Apply(prize, Run, Profile, catalog));
        }

        /// <summary>
        /// 普通升级和首领赠送的技能共用进化流程
        /// </summary>
        private void ResolveEvolution(int branch)
        {
            if (branch < 0)
            {
                NextChoice();
                return;
            }
            stage = Stage.Evolution;
            transition = 1.3f;
            evolutionFx.SetActive(true);
            upgrade.Announce(branch);
            RefreshHud();
        }

        /// <summary>
        /// 绑定同一个事件的经验与最终显示得分
        /// </summary>
        private void AwardPoints(FlightScoreKind kind, Vector3 position, FlightThreat type)
        {
            int points = kind switch
            {
                FlightScoreKind.Dodge => pointsPerDodge,
                FlightScoreKind.Collision => pointsPerCollision,
                _ => pointsPerMissile
            };
            int xp = kind == FlightScoreKind.Intercept ? catalog.KillXp : catalog.ManeuverXp;
            if (type != FlightThreat.Normal && kind != FlightScoreKind.Collision)
            {
                FlightWarhead stats = FlightDifficulty.Stats(type);
                points = kind == FlightScoreKind.Intercept ? stats.Kill : stats.Dodge;
                if (kind == FlightScoreKind.Intercept)
                    xp = stats.Xp;
            }
            points = Run.Reward(kind, points);
            // 按实际事件累计熟练度统计 不受得分倍率影响
            switch (kind)
            {
                case FlightScoreKind.Intercept:
                    Run.Gear.Kills++;
                    break;
                case FlightScoreKind.Dodge:
                    Run.Gear.Dodges++;
                    break;
                case FlightScoreKind.Collision:
                    Run.Gear.Collisions++;
                    break;
                case FlightScoreKind.Redirect:
                    points = Mathf.RoundToInt(300 * Run.Gear.ScoreRate);
                    xp = 0;
                    break;
            }
            Run.Skills.Gain(xp);
            score += points;
            scoreLabel.text = $"得分  {score}";
            popups.Show(kind, points, position);
        }

        #endregion

        #region 界面与输入

        /// <summary>
        /// 优先响应摇杆 其次读取键盘
        /// </summary>
        private Vector2 ReadDirection()
        {
            if (stick.Direction.sqrMagnitude > .01f)
                return stick.Direction;
#if ENABLE_INPUT_SYSTEM
            Keyboard keys = Keyboard.current;
            if (keys == null)
                return Vector2.zero;
            return new Vector2((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
                (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
#else
            return new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0),
                (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
#endif
        }

        /// <summary>
        /// 在首领战切换时整体移动顶部信息 退出后还原普通飞行布局
        /// </summary>
        private void SetBossHud(bool active)
        {
            if (bossHud == active)
                return;
            bossHud = active;
            Vector2 shift = Vector2.up * (active ? BossHudLift : -BossHudLift);
            hearts.anchoredPosition += shift;
            clock.rectTransform.anchoredPosition += shift;
            ((RectTransform)pause.transform).anchoredPosition += shift;
            ((RectTransform)progress.transform).anchoredPosition += shift;
        }

        /// <summary>
        /// 按变化刷新经验 耐久与战斗效果
        /// </summary>
        private void RefreshHud()
        {
            FlightProgression skills = Run.Skills;
            if (seconds != (int)elapsed)
            {
                seconds = (int)elapsed;
                clock.text = FormatTime(seconds);
            }
            if (lastHealth != Run.Health)
            {
                lastHealth = Run.Health;
                while (hearts.childCount < lastHealth)
                    Instantiate(heart, hearts);
                for (int i = 0; i < hearts.childCount; i++)
                {
                    RectTransform icon = (RectTransform)hearts.GetChild(i);
                    icon.anchoredPosition = new Vector2(-68 + (i % 4) * 68, -(i / 4) * 64);
                    icon.gameObject.SetActive(i < lastHealth);
                }
            }
            if (lastLevel != skills.Level || lastExperience != skills.Experience)
            {
                // 换级从空条展示溢出经验 连续得分则从当前显示位置接续
                if (lastLevel != skills.Level && !skills.Maxed)
                    xpFill.anchorMax = Vector2.up;
                lastLevel = skills.Level;
                lastExperience = skills.Experience;
                level.text = skills.Maxed ? "满级" : $"LV.{lastLevel}";
                xpFrom = xpFill.anchorMax.x;
                xpTarget = skills.Maxed ? 1 : Mathf.Clamp01((float)lastExperience / skills.Cost);
                xpRemaining = xpFrom == xpTarget ? 0 : xpFillDuration;
            }
            int fever = Mathf.CeilToInt(Run.Fever);
            FlightBoss boss = squadron.Boss;
            bool showBoss = boss != null && (boss.Active || boss.Incoming || boss.Retreating);
            tacticHud.Refresh(Run, showBoss, (RectTransform)xpFill.parent);
            bool evolved = skills.Evolved(4);
            if (tactical == evolved && lastFever == fever && lastCombo == Run.Combo && lastAlert == squadron.Alert && bossHud == showBoss)
                return;
            tactical = evolved;
            SetBossHud(showBoss);
            lastAlert = squadron.Alert;
            lastCombo = Run.Combo;
            lastFever = fever;
            feverEdge.SetActive(fever > 0);
            // 首领战中连击提示随主机下移 避开机身与尾翼
            buff.rectTransform.anchoredPosition = buffPosition + Vector2.down * (bossHud ? 1262 + BossHudLift : lastAlert != null ? 104 : tactical ? 42 : 0);
            buff.text = lastAlert != null ? $"<color=#FF472E>!</color>  <color=#FFF1A6>{lastAlert}</color>  <color=#FF472E>!</color>" :
                fever > 0 ? $"狂热 ×3   {fever}秒" : lastCombo > 1 ? $"连击 ×{lastCombo}" : "";
        }

        /// <summary>
        /// 经验条先快后慢地增长 升级暂停期间也能完成填充
        /// </summary>
        private void LateUpdate()
        {
            if (Run == null || xpRemaining <= 0)
                return;

            xpRemaining = Mathf.Max(0, xpRemaining - Time.unscaledDeltaTime);
            float remaining = xpRemaining / xpFillDuration;
            xpFill.anchorMax = new Vector2(Mathf.Lerp(xpTarget, xpFrom, remaining * remaining), 1);
        }

        /// <summary>
        /// 格式化生存时长
        /// </summary>
        internal static string FormatTime(int time) => $"{time / 60:00}:{time % 60:00}";

        /// <summary>
        /// 暂停战斗
        /// </summary>
        private void Pause()
        {
            if (stage != Stage.Flying)
                return;
            stage = Stage.Paused;
            Time.timeScale = 0;
            ShowPanel(true);
            result.text = $"生存时间  {FormatTime((int)elapsed)}\n得分  {score}    等级  {Run.Skills.Level}";
        }

        /// <summary>
        /// 死里逃生未生效时先暂停本局 再决定复活或结算
        /// </summary>
        private void Crash()
        {
            stage = Stage.Reviving;
            Controls(false);
            popups.Clear();
            if (Run.RevivesLeft <= 0)
            {
                Finish();
                return;
            }
            Time.timeScale = 0;
            revivePanel.Open(score, (int)elapsed);
        }

        /// <summary>
        /// 在原位置恢复战斗 阵亡帧若同时升级则先处理选卡
        /// </summary>
        internal void ContinueAfterRevive()
        {
            if (!Reviving || Ads.Busy || !Run.ReviveFromAd(catalog.CombatAds.Immunity))
                return;
            squadron.ClearThreats(elapsed + catalog.CombatAds.SafeInterval);
            revivePanel.BeginProtection();
            NextChoice();
        }

        /// <summary>
        /// 仅在复活次数耗尽或主动放弃时结算一次
        /// </summary>
        internal void Finish()
        {
            if (!Reviving || Ads.Busy)
                return;
            stage = Stage.Result;
            Time.timeScale = previousScale;
            squadron.StopWave();
            view.FrameBattle(null, elapsed);
            popups.Clear();
            squadron.Explode(plane.transform.position);
            plane.gameObject.SetActive(false);
            ShowPanel(false);
            bool updateRecords = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            updateRecords = !Run.TestRun;
#endif
            int aircraft = Profile.Selected;
            int prior = Profile.Career.Mastery(aircraft);
            int reward = Profile.Complete(elapsed, score, updateRecords, Run.Gear);
            masteryResult.Show(Run.Aircraft, prior, Profile.Career.Mastery(aircraft));
            string records = updateRecords
                ? $"    最佳  {FormatTime(Profile.BestTime)}\n最高分  {Profile.BestScore}"
                : "\nGM 测试对局不计入纪录";
            result.text = $"得分  {score}    等级  {Run.Skills.Level}\n生存  {FormatTime((int)elapsed)}{records}\n<color=#DB7A10>金币  +{reward}</color>";
        }

        /// <summary>
        /// 复用暂停和结算面板
        /// </summary>
        private void ShowPanel(bool paused)
        {
            Controls(false);
            masteryResult.gameObject.SetActive(!paused);
            actionPopup.Open();
            skillsButton.gameObject.SetActive(paused);
            resultFuel.gameObject.SetActive(!paused);
            if (!paused)
                fuelShop.Refresh();
            retryCost.transform.parent.gameObject.SetActive(!paused);
            title.text = paused ? "飞行暂停" : "飞行结束";
            caption.text = paused ? "继续飞行" : "重新挑战";
            caption.rectTransform.anchoredPosition = paused ? Vector2.zero : Vector2.left * 61;
        }

        /// <summary>
        /// 主动浏览补给站时保留结算页和本局奖励
        /// </summary>
        private void OpenResultShop()
        {
            if (AtResult)
                fuelShop.Open(FlightFuelSource.Browse);
        }

        /// <summary>
        /// 随补给站同步结算页的燃油和下一格恢复时间
        /// </summary>
        internal void RefreshResultFuel()
        {
            FlightFuel fuel = Profile.Fuel;
            resultFuelValue.text = fuel.Balance;
            resultFuelValue.color = fuel.Ready ? Color.white : new Color32(255, 112, 95, 255);
            resultFuelTime.text = fuel.RecoveryText;
        }

        /// <summary>
        /// 控制整套战斗信息的显示
        /// </summary>
        private void SetHud(bool playing)
        {
            revivePanel.EndProtection();
            clock.gameObject.SetActive(playing);
            hearts.gameObject.SetActive(playing);
            progress.SetActive(playing);
            evolutionFx.SetActive(false);
            feverEdge.SetActive(false);
            Controls(playing);
        }

        /// <summary>
        /// 停止输入时清除摇杆方向
        /// </summary>
        private void Controls(bool playing)
        {
            revivePanel.SetFlying(playing);
            if (!playing)
                stick.OnPointerUp(null);
            stick.gameObject.SetActive(playing);
            pause.gameObject.SetActive(playing);
            popups.gameObject.SetActive(playing);
        }

        /// <summary>
        /// 等待退场完成再恢复战斗或重新挑战
        /// </summary>
        private void Continue()
        {
            if (stage == Stage.Result)
                Launch();
            else if (stage == Stage.Paused)
                actionPopup.Close(Resume);
        }

        /// <summary>
        /// 关闭暂停面板后同步恢复时间和输入
        /// </summary>
        private void Resume()
        {
            stage = Stage.Flying;
            Time.timeScale = previousScale;
            Controls(true);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal bool CanOpenGM => stage == Stage.Flying || AtHome && !fuelShop.IsOpen;

        /// <summary>
        /// 只允许从飞行中的调试面板召唤首领
        /// </summary>
        internal bool SummonBoss(int type)
        {
            if (stage != Stage.Debugging || Run == null || !squadron.Boss.Summon(type, view, elapsed))
                return false;
            view.FrameBattle(squadron.Boss, elapsed);
            Run.MarkTestRun();
            return true;
        }

        /// <summary>
        /// 从大厅或飞行界面进入调试并阻止摇杆继续接收操作
        /// </summary>
        internal bool OpenGM()
        {
            if (!CanOpenGM)
                return false;
            if (stage == Stage.Flying)
            {
                Controls(false);
                Time.timeScale = 0;
            }
            stage = Stage.Debugging;
            return true;
        }

        /// <summary>
        /// 调试面板退场后回到原界面并同步满级状态
        /// </summary>
        internal void CloseGM()
        {
            if (stage != Stage.Debugging)
                return;
            if (Run == null)
            {
                stage = Stage.Lobby;
                return;
            }
            lastExperience = -1;
            RefreshHud();
            Resume();
        }

        /// <summary>
        /// 补充金币并同步大厅余额
        /// </summary>
        internal int AddGMCoins(int amount)
        {
            int credited = Profile.AddCoins(amount);
            RefreshBalance();
            return credited;
        }
#endif

        /// <summary>
        /// 购买后同步大厅金币并保留机身角度
        /// </summary>
        internal void RefreshBalance() => lobby.RefreshCoins();

        #endregion
    }
}
