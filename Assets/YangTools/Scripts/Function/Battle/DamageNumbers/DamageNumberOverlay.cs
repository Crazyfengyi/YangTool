using System;
using System.Collections.Generic;
using UnityEngine;

namespace YangTools.DamageNumbers
{
    /// <summary>
    /// 接收游戏命中并在指定画布区域绘制伤害跳字
    /// </summary>
    public sealed class DamageNumberOverlay : MonoBehaviour
    {
        [SerializeField] private RectTransform content; // 跳字显示区域
        [SerializeField] private DamageNumberView viewPrefab; // 池化文字预制体
        [SerializeField] private DamageNumberStyle style; // 默认表现配置
        [SerializeField] private Canvas canvas; // 所属显示画布
        [SerializeField] private Camera worldCamera; // 世界坐标投影相机
        [SerializeField] private DamageNumberFormat format; // 默认数字格式
        [SerializeField, Min(0.01f)] private float effectScale = 1; // 常规接入字号系数
        private readonly DamageNumberTimeline timeline = new(); // 伤害时间轴
        private readonly List<DamageNumberView> views = new(); // 当前组件独占的视图池
        private int usedViews; // 当前使用的视图实例数
        private int level = -1; // 外部档位覆盖值
        private bool manual; // 外部驱动时间开关
        private double clock; // 当前真实演示时间
        private double? latestTotal; // 当前画面最后一个连击总数

        public int Level
        {
            get => level < 0 ? style.Level : level;
            set => level = Mathf.Clamp(value, 0, 7);
        }

        public DamageNumberFormat Format { get => format; set => format = value; }
        public int VisibleCount => timeline.Numbers.Count;
        public double? LatestTotal => latestTotal;
        public bool IsStopped => timeline.IsStopped(clock, Level);
        public float DisplayScale { get => effectScale; set => effectScale = Mathf.Max(0.01f, value); }
        public Vector2 AreaSize => content.rect.size;

        /// <summary>
        /// 缓存所在 Canvas 并检查必要的资源绑定
        /// </summary>
        private void Awake()
        {
            if (canvas == null)
                canvas = GetComponentInParent<Canvas>();

            if (content == null || style == null || viewPrefab == null || canvas == null ||
                style.PlainFont == null || style.NumberFont == null)
            {
                Debug.LogError("伤害跳字缺少显示区域、样式、字体、文字预制体或 Canvas 绑定", this);
                enabled = false;
            }
        }

        /// <summary>
        /// 由局部时钟更新跳字
        /// </summary>
        private void LateUpdate()
        {
            if (!manual)
                RenderAt(clock + Time.unscaledDeltaTime);
        }

        /// <summary>
        /// 禁用时回收活跃的跳字状态
        /// </summary>
        private void OnDisable()
        {
            Clear();
        }

        /// <summary>
        /// 指定世界坐标的显式投影相机
        /// </summary>
        public void SetWorldCamera(Camera camera)
        {
            worldCamera = camera;
        }

        /// <summary>
        /// 在世界命中位置显示伤害
        /// </summary>
        public bool ShowAtWorld(Vector3 point, double amount, bool critical = false, bool comboTick = false, int targetId = 0)
        {
            if (worldCamera == null)
                return false;

            Vector3 screen = worldCamera.WorldToScreenPoint(point); // 世界命中点的屏幕坐标
            return screen.z > 0 && ShowAtScreen(screen, amount, critical, comboTick, targetId);
        }

        /// <summary>
        /// 在屏幕像素坐标显示伤害
        /// </summary>
        public bool ShowAtScreen(Vector2 point, double amount, bool critical = false, bool comboTick = false, int targetId = 0)
        {
            if (!isActiveAndEnabled || !double.IsFinite(amount) || amount < 0)
                return false;

            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera; // 画布投影相机
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(content, point, uiCamera, out Vector2 local))
                return false;

            Rect rect = content.rect; // 命中所在区域
            if (rect.width <= 0 || rect.height <= 0)
                return false;

            Vector2 anchor = new Vector2((local.x - rect.xMin) / rect.width, (local.y - rect.yMin) / rect.height); // 区域内锚点
            timeline.Add(clock, anchor, amount, critical, comboTick, targetId, clock, null);
            return true;
        }

        /// <summary>
        /// 允许同一组命中由外部时间驱动多个显示区域
        /// </summary>
        public void UseExternalClock()
        {
            manual = true;
        }

        /// <summary>
        /// 按时间顺序提交已结算的命中
        /// </summary>
        public void Submit(double time, Vector2 anchor, double amount, bool critical, bool comboTick,
            int targetId, double expectedEnd, int index)
        {
            timeline.Add(time, anchor, amount, critical, comboTick, targetId, expectedEnd, index);
        }

        /// <summary>
        /// 将原始时间转换为当前档位的表现时间
        /// </summary>
        public double ImpactTime(double time)
        {
            return timeline.Warp(time);
        }

        /// <summary>
        /// 刷新给定时刻的所有可见跳字
        /// </summary>
        public void RenderAt(double time, bool draw = true)
        {
            if (!isActiveAndEnabled || style == null)
                return;

            clock = time;
            int currentLevel = Level; // 本次绘制所用层级
            DamageNumberFormat resolved = DamageNumberFormatter.Resolve(format, currentLevel); // 本次绘制格式
            timeline.Evaluate(time, currentLevel, style, resolved);
            if (!draw)
            {
                HideUnused(0);
                return;
            }

            int next = 0; // 下一个要分配的视图槽
            Rect rect = content.rect; // 当前显示区域
            DrawHits(false, currentLevel, rect, ref next);
            DrawHits(true, currentLevel, rect, ref next);

            latestTotal = null;
            double lastTime = double.NegativeInfinity; // 当前总数中最新的命中时刻
            foreach (var total in timeline.Totals)
            {
                if (total.Hit.Time >= lastTime)
                {
                    lastTime = total.Hit.Time;
                    latestTotal = total.Value;
                }

                if (total.Alpha <= 0.01f)
                    continue;

                Vector2 position = Position(rect, total.Hit.Anchor) + new Vector2(10, 250 + total.Rise) * effectScale; // 总数位置
                GetView(next++).Draw(total, position, effectScale, style, resolved);
            }

            HideUnused(next);
        }

        /// <summary>
        /// 清除数字 连击与顿帧
        /// </summary>
        public void Clear()
        {
            timeline.Clear();
            latestTotal = null;
            HideUnused(0);
        }

        /// <summary>
        /// 分两次绘制以保证暴击数字盖在普通数字上
        /// </summary>
        private void DrawHits(bool critical, int currentLevel, Rect rect, ref int next)
        {
            foreach (var number in timeline.Numbers)
            {
                if (number.Critical != critical || number.Alpha <= 0.01f || number.Scale <= 0.01f)
                    continue;

                Vector2 position = Position(rect, number.Hit.Anchor) + number.Offset * effectScale; // 跳字位置
                GetView(next++).Draw(number, position, effectScale, currentLevel, style);
            }
        }

        /// <summary>
        /// 将归一化点换算为视图中心锚点坐标
        /// </summary>
        private static Vector2 Position(Rect rect, Vector2 anchor)
        {
            return new Vector2((anchor.x - 0.5f) * rect.width, (anchor.y - 0.5f) * rect.height);
        }

        /// <summary>
        /// 按渲染顺序复用本地视图
        /// </summary>
        private DamageNumberView GetView(int index)
        {
            if (index == views.Count)
                views.Add(Instantiate(viewPrefab, content, false));

            DamageNumberView view = views[index]; // 当前绘制实例
            if (!view.gameObject.activeSelf)
                view.gameObject.SetActive(true);
            return view;
        }

        /// <summary>
        /// 隐藏本帧未使用的视图
        /// </summary>
        private void HideUnused(int count)
        {
            for (int i = count; i < usedViews; i++)
                views[i].gameObject.SetActive(false);
            usedViews = count;
        }
    }
}
