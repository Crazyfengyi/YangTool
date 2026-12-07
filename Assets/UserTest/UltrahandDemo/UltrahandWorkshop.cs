using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace YangTools.Ultrahand.Demo
{
    /// <summary>
    /// 管理试验场输入和操作面板
    /// </summary>
    public sealed class UltrahandWorkshop : MonoBehaviour
    {
        private const float WalkSpeed = 5f; // 地面移动速度
        private const float LookSpeed = 0.11f; // 每像素视角变化
        private const float JumpSpeed = 5.1f; // 起跳速度
        private static readonly Vector3 StartPosition = new(0f, 0.05f, -8f); // 玩家出生位置
        private static readonly Key[] SpawnKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0
        }; // 召唤快捷键
        private static readonly string[] Modes = { "关节", "合并", "围攻式" }; // 模式名称
        private static readonly string[] ModeDetails =
        {
            "独立刚体由固定关节连接",
            "固定连接共享复合刚体，轮轴保持转动",
            "冲击超过阈值时关节断开"
        }; // 物理方案说明
        private static readonly Color EnabledColor = new(0.25f, 0.33f, 0.33f); // 激活状态底色
        private static readonly Color DisabledColor = new(0.14f, 0.17f, 0.18f); // 普通按钮底色

        [SerializeField] private UltrahandAssembly world; // 装配体和物理模式
        [SerializeField] private UltrahandGrabber grabber; // 物体操作
        [SerializeField] private UltrahandPresets presets; // 预设生成
        [SerializeField] private CharacterController player; // 第一人称角色
        [SerializeField] private Camera view; // 第一人称相机
        [SerializeField] private CanvasGroup panel; // 解锁时可操作的面板
        [SerializeField] private GameObject clickPrompt; // 进入抓持模式提示
        [SerializeField] private RectTransform panelRect; // 试验区与操作区分界
        [SerializeField] private TMP_Text hud; // 当前场地状态
        [SerializeField] private TMP_Text toast; // 操作结果
        [SerializeField] private TMP_Text detail; // 模式说明
        [SerializeField] private TMP_Text iterationLabel; // 求解迭代读数
        [SerializeField] private Slider iterations; // 求解迭代设置
        [SerializeField] private Button[] modeButtons; // 三种粘接方案
        [SerializeField] private Button[] layerButtons; // 四个对比开关
        [SerializeField] private Button[] partButtons; // 十种零件快捷按钮
        [SerializeField] private Button[] presetButtons; // 四个一键预设
        [SerializeField] private Button powerButton; // 动力按钮
        [SerializeField] private Button resetButton; // 场地重置按钮
        private float pitch; // 第一人称观察俯仰
        private float verticalSpeed; // 玩家垂直速度
        private float toastUntil; // 提示结束时间
        private float nextHud; // HUD 刷新时间
        private bool locked; // 当前是否在操作场地
        private int revision; // 已观察到的图状态
        private int linkCount; // 上次采样的接点数
        private bool suppressBreakNotice; // 本帧已主动移除接点

        #region 生命周期与输入

        /// <summary>
        /// 绑定已在场景中配置的面板控件
        /// </summary>
        private void Start()
        {
            for (int i = 0; i < modeButtons.Length; i++)
            {
                int index = i;
                modeButtons[i].onClick.AddListener(() => SetMode(index));
            }

            for (int i = 0; i < layerButtons.Length; i++)
            {
                int index = i;
                layerButtons[i].onClick.AddListener(() => ToggleLayer(index));
            }

            for (int i = 0; i < partButtons.Length; i++)
            {
                int index = i;
                partButtons[i].onClick.AddListener(() => Spawn(index));
            }

            for (int i = 0; i < presetButtons.Length; i++)
            {
                int index = i;
                presetButtons[i].onClick.AddListener(() => Build(index));
            }

            powerButton.onClick.AddListener(Power);
            resetButton.onClick.AddListener(ResetArena);
            iterations.onValueChanged.AddListener(SetIterations);
            SetIterations(iterations.value);
            SetLocked(false);
            ResetArena();
        }

        /// <summary>
        /// 更新鼠标模式和试验场输入
        /// </summary>
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool left = mouse != null && mouse.leftButton.wasPressedThisFrame;
            if (locked && (Cursor.lockState != CursorLockMode.Locked || keyboard?.escapeKey.wasPressedThisFrame == true))
            {
                SetLocked(false);
                left = false;
            }

            if (!locked && left && !RectTransformUtility.RectangleContainsScreenPoint(panelRect, mouse.position.ReadValue()) &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                SetLocked(true);
                left = false;
            }

            if (locked && keyboard != null && mouse != null)
            {
                Move(keyboard, mouse.delta.ReadValue());
                grabber.Inspect(true);
                ReadActions(keyboard, mouse, left);
            }

            if (player.transform.position.y < -10f)
                ResetPlayer();

            if (toast.text.Length > 0 && Time.unscaledTime >= toastUntil)
                toast.text = string.Empty;

            if (revision != world.Revision)
            {
                if (!suppressBreakNotice && world.CurrentMode == UltrahandAssembly.Mode.Breakable && world.LinkCount < linkCount)
                    Notify("接点已断裂");
                revision = world.Revision;
                linkCount = world.LinkCount;
            }
            suppressBreakNotice = false;

            if (Time.unscaledTime >= nextHud)
            {
                nextHud = Time.unscaledTime + 0.1f;
                UltrahandPart part = grabber.ActivePart;
                string state = grabber.HasCandidate ? "可粘接" : grabber.IsHolding ? "抓持中" : part ? part.name : "瞄准零件";
                hud.text = $"{Modes[(int)world.CurrentMode]}     装配体 {grabber.ActiveCount}/21     接点 {world.LinkCount}     {state}";
            }
        }

        /// <summary>
        /// 失去窗口焦点时归还鼠标
        /// </summary>
        private void OnApplicationFocus(bool focused)
        {
            if (locked && !focused)
                SetLocked(false);
        }

        /// <summary>
        /// 退出演示时解除鼠标锁定
        /// </summary>
        private void OnDisable()
        {
            if (locked)
                SetLocked(false);
        }

        /// <summary>
        /// 在场地控制与面板控制之间切换
        /// </summary>
        private void SetLocked(bool value)
        {
            locked = value;
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
            panel.interactable = !value;
            clickPrompt.SetActive(!value);
            if (!value)
                grabber.HidePreview();
        }

        /// <summary>
        /// 处理第一人称移动和观察
        /// </summary>
        private void Move(Keyboard keyboard, Vector2 delta)
        {
            Transform root = player.transform;
            root.Rotate(0f, delta.x * LookSpeed, 0f);
            pitch = Mathf.Clamp(pitch - delta.y * LookSpeed, -80f, 80f);
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            float x = Pressed(keyboard.dKey.isPressed) - Pressed(keyboard.aKey.isPressed);
            float z = Pressed(keyboard.wKey.isPressed) - Pressed(keyboard.sKey.isPressed);
            Vector3 move = Vector3.ClampMagnitude(root.right * x + root.forward * z, 1f) * WalkSpeed;
            if (player.isGrounded)
                verticalSpeed = keyboard.spaceKey.wasPressedThisFrame ? JumpSpeed : -2f;
            verticalSpeed += Physics.gravity.y * Time.deltaTime;
            player.Move((move + Vector3.up * verticalSpeed) * Time.deltaTime);
        }

        /// <summary>
        /// 处理抓取 旋转和零件召唤
        /// </summary>
        private void ReadActions(Keyboard keyboard, Mouse mouse, bool left)
        {
            if (left)
                Notify(grabber.Primary());

            if (grabber.IsHolding)
            {
                if (mouse.rightButton.wasPressedThisFrame)
                {
                    grabber.Release();
                    Notify("已放下");
                }

                float scroll = mouse.scroll.ReadValue().y;
                if (scroll != 0f)
                    grabber.Zoom(Mathf.Abs(scroll) >= 10f ? scroll / 120f : scroll);

                if (keyboard.xKey.wasPressedThisFrame)
                {
                    int removed = grabber.Detach();
                    suppressBreakNotice = true;
                    Notify(removed > 0 ? "已拆下 " + removed + " 个接点" : "这个零件没有连接");
                }

                bool step = grabber.SnapRotation;
                float angle = step ? 45f : 95f * Time.deltaTime;
                float yaw = Pressed(step ? keyboard.eKey.wasPressedThisFrame : keyboard.eKey.isPressed) -
                            Pressed(step ? keyboard.qKey.wasPressedThisFrame : keyboard.qKey.isPressed);
                float tilt = Pressed(step ? keyboard.fKey.wasPressedThisFrame : keyboard.fKey.isPressed) -
                             Pressed(step ? keyboard.rKey.wasPressedThisFrame : keyboard.rKey.isPressed);
                grabber.Turn(yaw * angle, tilt * angle);
            }

            if (keyboard.vKey.wasPressedThisFrame)
                Power();

            for (int i = 0; i < SpawnKeys.Length; i++)
                if (keyboard[SpawnKeys[i]].wasPressedThisFrame)
                    Spawn(i);
        }

        /// <summary>
        /// 将按键状态映射为方向分量
        /// </summary>
        private static int Pressed(bool value) => value ? 1 : 0;

        #endregion

        #region 面板与场地操作

        /// <summary>
        /// 放下当前零件并切换物理方案
        /// </summary>
        private void SetMode(int index)
        {
            grabber.Release();
            world.SetMode((UltrahandAssembly.Mode)index);
            RefreshControls();
        }

        /// <summary>
        /// 切换用于物理对比的功能
        /// </summary>
        private void ToggleLayer(int index)
        {
            switch (index)
            {
                case 0: grabber.Teleport = !grabber.Teleport; break;
                case 1: grabber.SnapRotation = !grabber.SnapRotation; break;
                case 2: grabber.PreviewEnabled = !grabber.PreviewEnabled; break;
                case 3: grabber.ToggleDriveAll(); break;
            }

            RefreshControls();
        }

        /// <summary>
        /// 更新面板的状态色和模式说明
        /// </summary>
        private void RefreshControls()
        {
            for (int i = 0; i < modeButtons.Length; i++)
                modeButtons[i].image.color = (int)world.CurrentMode == i ? EnabledColor : DisabledColor;
            layerButtons[0].image.color = grabber.Teleport ? EnabledColor : DisabledColor;
            layerButtons[1].image.color = grabber.SnapRotation ? EnabledColor : DisabledColor;
            layerButtons[2].image.color = grabber.PreviewEnabled ? EnabledColor : DisabledColor;
            layerButtons[3].image.color = grabber.DriveAll ? EnabledColor : DisabledColor;
            detail.text = ModeDetails[(int)world.CurrentMode];
        }

        /// <summary>
        /// 设置本演示使用的求解器迭代次数
        /// </summary>
        private void SetIterations(float value)
        {
            world.SetIterations((int)value);
            iterationLabel.text = "求解器迭代     " + (int)value;
        }

        /// <summary>
        /// 在身前空位召唤一个零件
        /// </summary>
        private void Spawn(int index)
        {
            if (!presets.TrySpawn(index, player.transform))
                Notify("前方没有足够空间");
        }

        /// <summary>
        /// 在试验场生成选定预设
        /// </summary>
        private void Build(int index)
        {
            Notify(presets.TryBuild(index, player.transform) ? "已放置预设" : "预设区域有物体，请移开后再试");
        }

        /// <summary>
        /// 对瞄准或抓持的装配体切换动力
        /// </summary>
        private void Power()
        {
            Notify(world.TogglePower(grabber.ActivePart) ? "已切换装配体动力" : "请瞄准带动力的装配体");
        }

        /// <summary>
        /// 恢复场地和角色的初始状态
        /// </summary>
        private void ResetArena()
        {
            grabber.Release();
            world.Clear();
            presets.Populate();
            ResetPlayer();
            RefreshControls();
            linkCount = world.LinkCount;
            Notify("WASD 移动，左键抓取");
        }

        /// <summary>
        /// 将角色放回场地入口
        /// </summary>
        private void ResetPlayer()
        {
            player.enabled = false;
            player.transform.SetPositionAndRotation(StartPosition, Quaternion.identity);
            player.enabled = true;
            verticalSpeed = 0f;
            pitch = 17.5f;
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>
        /// 短暂显示最近一次操作结果
        /// </summary>
        private void Notify(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;
            toast.text = message;
            toastUntil = Time.unscaledTime + 2f;
        }

        #endregion
    }
}
