using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace BlackHoleDemo
{
    /// <summary>
    /// 同场景的玩法与选择状态
    /// </summary>
    internal enum GameMode { Menu, Hole, Bomber }

    /// <summary>
    /// 飞机模式的通关条件
    /// </summary>
    internal enum FlightObjective
    {
        [InspectorName("炸毁所有西瓜")] AllMelons,
        [InspectorName("炸毁指定数量的物品")] ItemCount,
        [InspectorName("炸毁所有西瓜并满足物品数量")] Both
    }

    /// <summary>
    /// 管理拖动操作以及限时收集回合
    /// </summary>
    public sealed partial class BlackHoleGameController : MonoBehaviour
    {
        [SerializeField] private BlackHoleController hole; // 玩家黑洞
        [SerializeField] private BomberController bomber; // 轰炸机
        [SerializeField] private Collider flightFloor; // 无开孔地面
        [SerializeField] private GameObject depth; // 洞内背景
        [SerializeField] private BlackHoleLevel level; // 水果布局
        [SerializeField] private BlackHoleCamera follow; // 视口控制
        [SerializeField] private BlackHoleHUD hud; // 关卡界面
        [SerializeField] private BlackHoleJoystick joystick; // 动态摇杆
        [SerializeField] private Renderer meadow; // 草坪
        [SerializeField] private Renderer shadows; // 软阴影
        [SerializeField] private OrchardCampaign campaign; // 关卡与随机规则
        [SerializeField] private OrchardMenu home; // 选关界面
        private OrchardProgress progress; // 本地进度
        private OrchardStage currentStage; // 当前布局数据
        private int seed; // 本次随机挑战的种子
        private int duration; // 关卡时限
        private int donutGoal; // 甜甜圈目标
        private int melonGoal; // 西瓜目标
        private FlightObjective flightObjective; // 轰炸目标
        private int destroyGoal; // 摧毁数量目标
        private GameMode mode; // 当前玩法
        private float slowTime; // 升级慢放的剩余真实时间
        private float priorScale; // 进入慢放前的时间倍率
        private int destroyed; // 已摧毁件数
        private int donuts; // 已收集甜甜圈
        private int melons; // 已收集西瓜
        private float timeLeft; // 剩余时间
        private bool playing; // 正在计时
        private bool finished; // 已经结算
        private Pointer pointer; // 本次按下的设备
        private TouchControl finger; // 首次按下的真实触点
        private int fingerId; // 触点编号
        private Vector3 movement; // 地面方向与力度

        /// <summary>
        /// 初始化或重新开始一局
        /// </summary>
        private void Start()
        {
            progress = new OrchardProgress(campaign.stages.Length);
            LoadPage();
        }

        /// <summary>
        /// 复用已有物品恢复初始进度
        /// </summary>
        private void ResetRound(GameMode next)
        {
            RestoreSpeed();
            mode = next;
            playing = finished = false;
            ReleaseInput();
            donuts = melons = destroyed = 0;
            timeLeft = duration;
            hole.ResetHole();
            bool preview = mode == GameMode.Menu;
            bool flying = progress.Mode == GameMode.Bomber;
            bool opening = mode == GameMode.Hole;
            hole.SetOpening(opening, meadow, shadows);
            flightFloor.enabled = !opening;
            depth.SetActive(opening);
            level.ResetLayout(flying, preview);
            bomber.ResetFlight(flying && !preview, hole.Center, duration, level.Barrels, flying && preview);
            follow.Focus(flying && !preview ? bomber.transform : null, preview);
            hud.ResetView(mode == GameMode.Menu, flying, donutGoal, melonGoal, flightObjective);
            if (preview) home.Show(progress, currentStage, level.FlightMelons);
            else if (flying) hud.Destruction(0, destroyGoal, level, bomber);
            hud.Clock(timeLeft);
        }

        /// <summary>
        /// 锁定首次按下的触点以免其他手指延长主触点的按压时间
        /// </summary>
        private void BeginInput(Pointer current, Vector2 position)
        {
            if (current is Touchscreen screen)
            {
                fingerId = screen.primaryTouch.touchId.ReadValue();
                foreach (TouchControl touch in screen.touches)
                {
                    if (touch.touchId.ReadValue() != fingerId || !touch.press.isPressed) continue;
                    finger = touch;
                    break;
                }
                if (finger == null) return;
            }
            pointer = current;
            joystick.Show(position);
        }

        /// <summary>
        /// 结束本次操控并清空物理步使用的输入
        /// </summary>
        private void ReleaseInput()
        {
            pointer = null;
            finger = null;
            movement = Vector3.zero;
            joystick.Hide();
        }

        /// <summary>
        /// 切出窗口时取消仍在持续的移动
        /// </summary>
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && pointer != null) ReleaseInput();
        }

        /// <summary>
        /// 读取鼠标或单指摇杆并在首次推出静止区时开始计时
        /// </summary>
        private void Update()
        {
            if (slowTime > 0 && (slowTime -= Time.unscaledDeltaTime) <= 0) RestoreSpeed();
            Pointer current = Pointer.current;
            if (mode == GameMode.Menu)
            {
                Browse(home.Read(current));
                return;
            }
            if (pointer == null && current != null && current.press.wasPressedThisFrame)
            {
                Vector2 position = current.position.ReadValue();
                if (finished)
                {
                    if (hud.OverRetry(position)) ResetRound(mode);
                    else if (hud.OverSwitch(position)) ResetRound(GameMode.Menu);
                    else if (hud.OverAdvance(position)) Advance();
                    return;
                }
                if (!hud.OverHud(position)) BeginInput(current, position);
            }
            if (pointer == null) return;
            if (!pointer.added || !pointer.press.isPressed ||
                (finger != null && (!finger.press.isPressed || finger.touchId.ReadValue() != fingerId)))
            {
                ReleaseInput();
                return;
            }
            Vector2 point = (finger != null ? finger.position : pointer.position).ReadValue();
            movement = follow.Project(joystick.Read(point));
            if (!playing && movement.sqrMagnitude > 0f)
            {
                playing = true;
                hud.Begin();
            }
        }

        /// <summary>
        /// 结算黑洞物理下落和收集进度
        /// </summary>
        private bool StepHole()
        {
            hole.Step(movement);
            level.CheckSupport(hole.Center, hole.Radius);
            for (int i = 0; i < level.Items.Count; i++)
            {
                SwallowableItem item = level.Items[i];
                if (!item.InPlay || !item.Step(hole.Center, hole.Radius)) continue;
                hole.Grow();
                if (item.Kind == FoodKind.Donut) donuts = Mathf.Min(donutGoal, donuts + 1);
                if (item.Kind == FoodKind.Melon) melons = Mathf.Min(melonGoal, melons + 1);
                hud.Targets(donutGoal - donuts, melonGoal - melons);
            }
            return donuts == donutGoal && melons == melonGoal;
        }

        #region 飞机轰炸

        /// <summary>
        /// 累加同一物理步中所有炸弹的命中数
        /// </summary>
        private bool StepFlight()
        {
            int hits = bomber.Step(movement, level, follow, hud);
            destroyed += hits;
            int previousSeconds = bomber.UpgradeSeconds;
            bool promoted = bomber.Promote(destroyed);
            if (promoted)
            {
                if (priorScale <= 0) priorScale = Time.timeScale;
                slowTime = .32f;
                Time.timeScale = priorScale * .42f;
                hud.Upgrade(bomber.Stage);
            }
            if (hits > 0 || promoted || (destroyed >= bomber.NextGoal && previousSeconds != bomber.UpgradeSeconds))
                hud.Destruction(destroyed, destroyGoal, level, bomber);
            else hud.TrackMelons(level, bomber);
            return destroyed >= level.FlightItems || (flightObjective != FlightObjective.ItemCount && FlightWon());
        }

        /// <summary>
        /// 提前完成与倒计时结束共用同一套判定
        /// </summary>
        private bool FlightWon()
        {
            bool allMelons = level.MelonsDestroyed == level.FlightMelons;
            bool enoughItems = destroyed >= destroyGoal;
            if (flightObjective == FlightObjective.ItemCount) return enoughItems;
            return allMelons && (flightObjective == FlightObjective.AllMelons || enoughItems);
        }

        /// <summary>
        /// 结束升级特写并恢复原有时间倍率
        /// </summary>
        private void RestoreSpeed()
        {
            if (priorScale > 0) Time.timeScale = priorScale;
            slowTime = priorScale = 0;
        }

        /// <summary>
        /// 防止退出时带出局内慢放
        /// </summary>
        private void OnDisable()
        {
            RestoreSpeed();
        }

        #endregion

        /// <summary>
        /// 两种模式共用倒计时并优先判定最后一刻的胜利
        /// </summary>
        private void FixedUpdate()
        {
            if (!playing) return;
            bool won = mode == GameMode.Bomber ? StepFlight() : StepHole();
            timeLeft = Mathf.Max(0, timeLeft - Time.fixedDeltaTime);
            hud.Clock(timeLeft);
            if (!won && timeLeft > 0) return;
            if (mode == GameMode.Bomber) won = FlightWon();
            RestoreSpeed();
            finished = true;
            playing = false;
            ReleaseInput();
            if (mode == GameMode.Bomber) bomber.StopFlight();
            for (int i = 0; i < level.Items.Count; i++)
                if (level.Items[i].InPlay) level.Items[i].Freeze();
            bool firstFinal = won && !progress.CanShuffle && progress.Index == campaign.stages.Length - 1;
            if (won) progress.Complete();
            hud.ShowActions(won, progress.Infinite, firstFinal, progress.Index == campaign.stages.Length - 1);
            hud.Finish(won, donuts, donutGoal, melons, melonGoal, destroyed, destroyGoal, bomber.Detonated);
        }

        /// <summary>
        /// 在物理模拟完成后更新可见洞口
        /// </summary>
        private void LateUpdate()
        {
            if (mode == GameMode.Hole) hole.Draw(meadow, shadows);
        }
    }
}
