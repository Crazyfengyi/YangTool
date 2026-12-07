using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace YangTools.DamageNumbers.Demo
{
    /// <summary>
    /// 驱动网页风格的伤害跳字交互演示
    /// </summary>
    public sealed class DamageNumbersDemo : MonoBehaviour
    {
        private const double AutoInterval = 0.45; // 自动攻击间隔
        private const double BurstInterval = 0.12; // 连击段间隔
        private const int BurstCount = 8; // 连击段数
        private const double BaseAmount = 120; // 基础伤害
        private static readonly Vector2 HitAnchor = new Vector2(0.5f, 0.46f); // 木桩靶心坐标
        private static readonly Color Gold = new Color32(255, 207, 115, 255); // 选中按钮颜色
        private static readonly Color GoldDim = new Color32(95, 72, 43, 255); // 已积累层级按钮颜色
        private static readonly Color ButtonBase = new Color32(38, 43, 54, 255); // 普通按钮颜色
        private static readonly Color ButtonInk = new Color32(28, 23, 17, 255); // 选中按钮前景
        private static readonly string[] LevelNames = { "能显示", "动起来", "弹出来", "分等级", "打击感", "攒起来", "涨上去", "收得住" }; // 八个层级的标题
        private static readonly string[] LevelDescriptions =
        {
            "命中点显示纯白数字，0.8 秒后消失",
            "上飘、淡出和随机横向偏移",
            "回弹放大、粗描边与四槽位错开",
            "字号随伤害量级增长，暴击变大、变色、倾斜和抖动",
            "暴击顿帧、震屏、闪白、火花与抛物线",
            "连击合并成一个滚动累加的总数",
            "支持数值膨胀，自动改用万、亿等缩写",
            "小数字并入连击总数，优先保留暴击和主要数字"
        }; // 选中层级的说明
        private static readonly Key[] LevelKeys = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7 }; // 键盘切换档位

        [SerializeField] private DamageNumberOverlay baseline; // 左侧 L0 显示器
        [SerializeField] private DamageNumberOverlay current; // 当前档位显示器
        [SerializeField] private DamageNumberArena baselineArena; // 左侧场地
        [SerializeField] private DamageNumberArena currentArena; // 当前场地
        [SerializeField] private RectTransform screen; // 布局根节点
        [SerializeField] private RectTransform stage; // 场地区域
        [SerializeField] private RectTransform panel; // 操作面板区域
        [SerializeField] private RectTransform baselinePane; // 左侧对照片
        [SerializeField] private RectTransform currentPane; // 当前预览片
        [SerializeField] private TMP_Text hud; // 实时统计
        [SerializeField] private TMP_Text stopBadge; // 顿帧提示
        [SerializeField] private Image stopBadgeBackground; // 顿帧提示底色
        [SerializeField] private TMP_Text currentTag; // 当前档位
        [SerializeField] private TMP_Text hint; // 攻击快捷键
        [SerializeField] private TMP_Text rightCaption; // 对照区当前层级
        [SerializeField] private TMP_Text description; // 当前层级说明
        [SerializeField] private TMP_Text rateText; // 暴击率数值
        [SerializeField] private TMP_Text growthText; // 数值膨胀倍率
        [SerializeField] private Button[] levelButtons; // 八档按钮
        [SerializeField] private Button[] speedButtons; // 时间倍率按钮
        [SerializeField] private Button autoButton; // 自动攻击按钮
        [SerializeField] private Button compareButton; // 左右对比按钮
        [SerializeField] private Button pauseButton; // 暂停按钮
        [SerializeField] private Button inflateButton; // 膨胀按钮
        [SerializeField] private CanvasGroup growthGroup; // 膨胀倍率区域
        [SerializeField, Range(0, 7)] private int level = 5; // 默认显示层级
        private readonly List<ScheduledHit> pending = new(); // 已排定的连击命中
        private readonly List<DamageNumberArena.Impact> impacts = new(); // 靶标受击表现序列
        private bool compare; // 是否左右对比
        private bool auto; // 是否自动攻击
        private bool paused; // 是否暂停局部时钟
        private bool inflate; // 是否累积膨胀指数
        private double speed = 1; // 局部播放速率
        private double clock; // 当前演示时刻
        private double autoAt; // 下次自动攻击时刻
        private double inflation; // 已累积的增长指数
        private double growth = 0.25; // 每秒指数增长率
        private double crit = 0.25; // 暴击率
        private double? lastAmount; // 上一次结算伤害
        private int index; // 下一个命中编号
        private Vector2 lastSize; // 上次布局尺寸
        private int visible = -1; // 已缓存的 HUD 数字个数
        private double? shownLast; // 已缓存的 HUD 上一击
        private double? shownTotal; // 已缓存的 HUD 总数
        private DamageNumberFormat shownFormat = (DamageNumberFormat)(-1); // 已缓存的 HUD 格式
        private int shownLevel = -1; // 已缓存的 HUD 档位

        /// <summary>
        /// 记录有计划的连击段
        /// </summary>
        private struct ScheduledHit
        {
            internal double Time; // 命中时刻
            internal double Multiplier; // 当前段伤害系数
            internal double End; // 本轮最后一击时刻
        }

        #region 输入与模拟

        /// <summary>
        /// 初始化双场地和控制区
        /// </summary>
        private void Start()
        {
            baseline.UseExternalClock();
            current.UseExternalClock();
            baseline.Level = 0;
            SetLevel(level);
            SetCompare(false);
            SetSpeed(1);
            SetCrit(25);
            SetGrowth(25);
            SetInflation(false);
            Layout();
        }

        /// <summary>
        /// 按当前倍率推进局部时钟并消费输入
        /// </summary>
        private void Update()
        {
            if (!paused)
                Advance(Math.Min(0.05, Time.unscaledDeltaTime) * speed);

            Keyboard keyboard = Keyboard.current; // 当前键盘设备
            if (keyboard == null || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed ||
                keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed)
                return;

            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.jKey.wasPressedThisFrame)
                Attack();
            if (keyboard.kKey.wasPressedThisFrame)
                Burst();
            if (keyboard.cKey.wasPressedThisFrame)
                CriticalAttack();

            for (int i = 0; i < LevelKeys.Length; i++)
            {
                if (keyboard[LevelKeys[i]].wasPressedThisFrame)
                    SetLevel(i);
            }
        }

        /// <summary>
        /// 在布局或模拟变化后更新两个场地
        /// </summary>
        private void LateUpdate()
        {
            if (screen.rect.size != lastSize)
                Layout();

            DrawPane(current, currentArena, compare);
            if (compare)
                DrawPane(baseline, baselineArena, false);
            else
                baseline.RenderAt(clock, false);

            UpdateHud();
        }

        /// <summary>
        /// 生成普通攻击
        /// </summary>
        public void Attack()
        {
            Hit(clock, 1, false, false, clock);
        }

        /// <summary>
        /// 生成必暴击攻击
        /// </summary>
        public void CriticalAttack()
        {
            Hit(clock, 1, true, false, clock);
        }

        /// <summary>
        /// 排入八次递增的连击段
        /// </summary>
        public void Burst()
        {
            double end = clock + (BurstCount - 1) * BurstInterval; // 整轮结束时刻
            for (int i = 1; i < BurstCount; i++)
            {
                var hit = new ScheduledHit { Time = clock + i * BurstInterval, Multiplier = 0.35 * (1 + i * 0.08), End = end }; // 尚未结算的一段
                int slot = pending.Count; // 按时间插入的位置
                while (slot > 0 && pending[slot - 1].Time > hit.Time)
                    slot--;
                pending.Insert(slot, hit);
            }

            Hit(clock, 0.35, false, true, end);
        }

        /// <summary>
        /// 清除所有跳字和待结算连击
        /// </summary>
        public void Clear()
        {
            pending.Clear();
            impacts.Clear();
            current.Clear();
            baseline.Clear();
            lastAmount = null;
            inflation = 0;
            autoAt = clock;
        }

        /// <summary>
        /// 按时间顺序结算自动攻击和待触发连击
        /// </summary>
        private void Advance(double delta)
        {
            double end = clock + delta; // 本轮时间终点
            while (true)
            {
                double scheduled = pending.Count > 0 ? pending[0].Time : double.PositiveInfinity; // 最近待结算连击
                double automatic = auto ? autoAt : double.PositiveInfinity; // 最近自动攻击
                double next = Math.Min(scheduled, automatic); // 最近命中
                if (next > end)
                    break;

                AdvanceClock(next);
                if (scheduled <= automatic)
                {
                    ScheduledHit hit = pending[0]; // 到期的一段连击
                    pending.RemoveAt(0);
                    Hit(clock, hit.Multiplier, false, true, hit.End);
                }
                else
                {
                    Hit(clock, 1, false, false, clock);
                    autoAt += AutoInterval;
                }
            }

            AdvanceClock(end);
            double warped = current.ImpactTime(clock); // 当前扣除顿帧后的时刻
            int count = 0; // 两个场地均已播放完的命中
            while (count < impacts.Count && clock - impacts[count].Time > 0.46 && warped - impacts[count].ImpactTime > 0.46)
                count++;
            if (count > 0)
                impacts.RemoveRange(0, count);
        }

        /// <summary>
        /// 累加指定时间段的指数增长量
        /// </summary>
        private void AdvanceClock(double at)
        {
            if (inflate)
                inflation = Math.Min(700, inflation + growth * (at - clock));
            clock = at;
        }

        /// <summary>
        /// 创建一次命中并将同一数据交给两套显示器
        /// </summary>
        private void Hit(double time, double multiplier, bool forceCritical, bool tick, double expectedEnd)
        {
            bool critical = forceCritical || DamageNumberArena.Hash(index, 8) < crit; // 本次结算的暴击判定
            double variance = 0.65 + 0.7 * DamageNumberArena.Hash(index, 1); // 确定性伤害浮动
            double amount = Math.Round(BaseAmount * Math.Exp(inflation) * multiplier * variance * (critical ? 2.6 : 1),
                MidpointRounding.AwayFromZero); // 本次伤害
            impacts.Add(new DamageNumberArena.Impact
            {
                Time = time, ImpactTime = current.ImpactTime(time), Index = index, Critical = critical, Tick = tick
            });
            current.Submit(time, HitAnchor, amount, critical, tick, 0, expectedEnd, index);
            baseline.Submit(time, HitAnchor, amount, critical, tick, 0, expectedEnd, index);
            lastAmount = amount;
            index++;
        }

        #endregion

        #region 面板控制

        /// <summary>
        /// 选择八级累加表现中的一档
        /// </summary>
        public void SetLevel(int value)
        {
            level = Mathf.Clamp(value, 0, 7);
            current.Level = level;
            string label = $"L{level} · {LevelNames[level]}"; // 玩家看到的层级标题
            currentTag.text = rightCaption.text = label;
            description.text = $"<b>{label}</b>\n{LevelDescriptions[level]}";
            for (int i = 0; i < levelButtons.Length; i++)
                Tint(levelButtons[i], i == level, i < level);
        }

        /// <summary>
        /// 启用或禁用自动攻击
        /// </summary>
        public void ToggleAuto()
        {
            auto = !auto;
            autoAt = clock + 0.1;
            Tint(autoButton, auto);
        }

        /// <summary>
        /// 切换左右对比
        /// </summary>
        public void ToggleCompare()
        {
            SetCompare(!compare);
        }

        /// <summary>
        /// 配置对照场地及各区域宽度
        /// </summary>
        private void SetCompare(bool value)
        {
            compare = value;
            // 保持左侧时间轴接收命中 只隐藏其父物体内的画面
            baselinePane.localScale = compare ? Vector3.one : Vector3.zero;
            currentPane.anchorMin = new Vector2(compare ? 0.5f : 0, 0);
            rightCaption.transform.parent.gameObject.SetActive(compare);
            hint.gameObject.SetActive(!compare);
            Tint(compareButton, compare);
        }

        /// <summary>
        /// 设置玩家看到的攻击暴击率
        /// </summary>
        public void SetCrit(float value)
        {
            crit = Mathf.Clamp(value, 0, 100) / 100;
            rateText.SetText("{0:0}%", value);
        }

        /// <summary>
        /// 切换数字的格式
        /// </summary>
        public void SetFormat(int value)
        {
            baseline.Format = current.Format = (DamageNumberFormat)value;
        }

        /// <summary>
        /// 切换指数伤害膨胀
        /// </summary>
        public void ToggleInflation()
        {
            SetInflation(!inflate);
        }

        /// <summary>
        /// 应用膨胀状态并更新控制区
        /// </summary>
        private void SetInflation(bool value)
        {
            inflate = value;
            Tint(inflateButton, inflate);
            growthGroup.alpha = inflate ? 1 : 0.5f;
        }

        /// <summary>
        /// 设置每模拟秒的数值增长
        /// </summary>
        public void SetGrowth(float value)
        {
            growth = Mathf.Clamp(value, 5, 60) / 100;
            growthText.SetText("×{0:2}", Mathf.Exp((float)growth));
        }

        /// <summary>
        /// 切换局部播放速率
        /// </summary>
        public void SetSpeed(float value)
        {
            speed = value;
            Tint(speedButtons[0], value == 1);
            Tint(speedButtons[1], value != 1);
        }

        /// <summary>
        /// 暂停或继续演示的局部时钟
        /// </summary>
        public void TogglePause()
        {
            paused = !paused;
            Tint(pauseButton, paused);
        }

        /// <summary>
        /// 按面板功能设置默认与选中颜色
        /// </summary>
        private static void Tint(Button button, bool active, bool earlier = false)
        {
            var palette = button.colors; // 按钮状态颜色
            Color basis = active ? Gold : earlier ? GoldDim : ButtonBase; // 当前底色
            palette.normalColor = basis;
            palette.selectedColor = basis;
            palette.highlightedColor = Color.Lerp(basis, Color.white, 0.14f);
            palette.pressedColor = Color.Lerp(basis, Color.black, 0.2f);
            button.colors = palette;
            button.GetComponentInChildren<TMP_Text>().color = active ? ButtonInk : Color.white;
        }

        /// <summary>
        /// 使窄窗口采用上下布局
        /// </summary>
        private void Layout()
        {
            lastSize = screen.rect.size;
            bool narrow = lastSize.x < 810; // 窄屏布局开关
            stage.anchorMin = narrow ? new Vector2(0, 0.42f) : Vector2.zero;
            stage.anchorMax = Vector2.one;
            stage.offsetMax = new Vector2(narrow ? 0 : -360, 0);
            panel.anchorMin = narrow ? Vector2.zero : new Vector2(1, 0);
            panel.anchorMax = narrow ? new Vector2(1, 0.42f) : Vector2.one;
            panel.offsetMin = new Vector2(narrow ? 0 : -360, 0);
            panel.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// 绘制一个独立场地与同步的跳字
        /// </summary>
        private void DrawPane(DamageNumberOverlay overlay, DamageNumberArena arena, bool warm)
        {
            Vector2 size = overlay.AreaSize; // 场地宽高
            overlay.DisplayScale = Mathf.Max(0.01f, Mathf.Min(size.y / 700, size.x / 560));
            overlay.RenderAt(clock);
            arena.Draw(impacts, clock, overlay.ImpactTime(clock), overlay.Level, overlay.DisplayScale, warm, overlay.IsStopped);
        }

        /// <summary>
        /// 同步屏幕数字计数 上一击和累计总数
        /// </summary>
        private void UpdateHud()
        {
            int count = current.VisibleCount; // 当前档位候选数字数
            double? total = current.LatestTotal; // 当前连击滚动值
            DamageNumberFormat format = DamageNumberFormatter.Resolve(current.Format, level); // 实际使用的格式
            if (visible != count || shownLast != lastAmount || shownTotal != total || shownFormat != format || shownLevel != level)
            {
                string lastText = lastAmount.HasValue ? DamageNumberFormatter.Format(lastAmount.Value, format) : "—"; // 上次命中显示
                string totalText = total.HasValue ? DamageNumberFormatter.Format(total.Value, format) : level < 5 ? "L5 起" : "—"; // 当前总数显示
                hud.text = $"屏上数字 <color=#FFCF73>{count}</color>    上一击 <color=#FFCF73>{lastText}</color>    连击总数 <color=#FFCF73>{totalText}</color>";
                visible = count;
                shownLast = lastAmount;
                shownTotal = total;
                shownFormat = format;
                shownLevel = level;
            }

            bool stopped = current.IsStopped; // 本帧顿帧状态
            stopBadge.color = stopped ? Color.white : new Color32(142, 150, 166, 103);
            stopBadgeBackground.color = stopped ? new Color32(223, 64, 35, 255) : new Color32(18, 22, 30, 135);
        }

        #endregion
    }
}
