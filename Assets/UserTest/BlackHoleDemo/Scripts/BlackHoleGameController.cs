using UnityEngine;
using UnityEngine.InputSystem;

namespace BlackHoleDemo
{
    /// <summary>
    /// 管理拖动操作以及限时收集回合
    /// </summary>
    public sealed class BlackHoleGameController : MonoBehaviour
    {
        [SerializeField] private BlackHoleController hole; // 玩家黑洞
        [SerializeField] private BlackHoleLevel level; // 水果布局
        [SerializeField] private BlackHoleCamera follow; // 视口控制
        [SerializeField] private BlackHoleHUD hud; // 关卡界面
        [SerializeField] private Renderer meadow; // 草坪
        [SerializeField] private Renderer shadows; // 软阴影
        [SerializeField, Min(1)] private int duration = 60; // 时限
        [SerializeField, Min(1)] private int donutGoal = 12; // 甜甜圈目标
        [SerializeField, Min(1)] private int melonGoal = 3; // 西瓜目标
        private int donuts; // 已收集甜甜圈
        private int melons; // 已收集西瓜
        private float timeLeft; // 剩余时间
        private bool playing; // 正在计时
        private bool finished; // 已经结算
        private Pointer pointer; // 当前指针
        private Vector2 previous; // 上次指针位置

        /// <summary>
        /// 初始化或重新开始一局
        /// </summary>
        private void Start()
        {
            ResetRound();
        }

        /// <summary>
        /// 复用已有物品恢复初始进度
        /// </summary>
        private void ResetRound()
        {
            playing = finished = false;
            pointer = null;
            donuts = melons = 0;
            timeLeft = duration;
            hole.ResetHole();
            level.ResetLayout();
            hud.ResetView();
            hud.Clock(timeLeft);
            hud.Targets(donutGoal, melonGoal);
        }

        /// <summary>
        /// 支持鼠标与单指相对拖动
        /// </summary>
        private void Update()
        {
            Pointer current = Pointer.current;
            if (current != null && current.press.wasPressedThisFrame)
            {
                Vector2 position = current.position.ReadValue();
                if (finished)
                {
                    if (hud.OverRetry(position)) ResetRound();
                    return;
                }
                if (!hud.OverHud(position))
                {
                    pointer = current;
                    previous = position;
                }
            }
            if (pointer == null) return;
            if (!pointer.press.isPressed || !pointer.added)
            {
                pointer = null;
                hole.Stop();
                return;
            }
            Vector2 next = pointer.position.ReadValue();
            if (!playing && (next - previous).sqrMagnitude < 4f) return;
            if (!playing)
            {
                playing = true;
                hud.Begin();
            }
            hole.Drag(follow.Project(next - previous));
            previous = next;
        }

        /// <summary>
        /// 按物理步结算下落并在同一时刻达标时优先判胜
        /// </summary>
        private void FixedUpdate()
        {
            if (!playing) return;
            hole.Step();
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
            timeLeft = Mathf.Max(0, timeLeft - Time.fixedDeltaTime);
            hud.Clock(timeLeft);
            bool won = donuts == donutGoal && melons == melonGoal;
            if (!won && timeLeft > 0) return;
            finished = true;
            playing = false;
            pointer = null;
            hole.Stop();
            for (int i = 0; i < level.Items.Count; i++)
                if (level.Items[i].InPlay) level.Items[i].Freeze();
            hud.Finish(won, donuts, donutGoal, melons, melonGoal);
        }

        /// <summary>
        /// 在物理模拟完成后更新可见洞口
        /// </summary>
        private void LateUpdate()
        {
            hole.Draw(meadow, shadows);
        }
    }
}
