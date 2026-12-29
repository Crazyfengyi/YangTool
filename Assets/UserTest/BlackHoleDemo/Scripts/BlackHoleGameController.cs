using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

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
        [SerializeField] private BlackHoleJoystick joystick; // 动态摇杆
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
        private Pointer pointer; // 本次按下的设备
        private TouchControl finger; // 首次按下的真实触点
        private int fingerId; // 触点编号
        private Vector3 movement; // 地面方向与力度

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
            ReleaseInput();
            donuts = melons = 0;
            timeLeft = duration;
            hole.ResetHole();
            level.ResetLayout();
            hud.ResetView();
            hud.Clock(timeLeft);
            hud.Targets(donutGoal, melonGoal);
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
            Pointer current = Pointer.current;
            if (pointer == null && current != null && current.press.wasPressedThisFrame)
            {
                Vector2 position = current.position.ReadValue();
                if (finished)
                {
                    if (hud.OverRetry(position)) ResetRound();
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
        /// 按物理步结算下落并在同一时刻达标时优先判胜
        /// </summary>
        private void FixedUpdate()
        {
            if (!playing) return;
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
            timeLeft = Mathf.Max(0, timeLeft - Time.fixedDeltaTime);
            hud.Clock(timeLeft);
            bool won = donuts == donutGoal && melons == melonGoal;
            if (!won && timeLeft > 0) return;
            finished = true;
            playing = false;
            ReleaseInput();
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
