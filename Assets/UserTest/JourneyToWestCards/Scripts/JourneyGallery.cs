using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 管理西游卡牌展示场景的交互与视口
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class JourneyGallery : MonoBehaviour
{
    [SerializeField] private Camera view; // 展示相机
    [SerializeField] private Transform landscape; // 云海远景
    [SerializeField] private JourneyCard[] cards; // 从左向右排列的卡牌
    [SerializeField] private TextMeshProUGUI rotationLabel; // 旋转按钮文字
    [SerializeField] private TextMeshProUGUI foilLabel; // 闪膜按钮文字
    [SerializeField] private bool autoRotate = true; // 空闲时旋转
    [SerializeField] private bool foil = true; // 显示局部闪膜
    private JourneyCard held; // 正在拖动的卡牌
    private Vector2 previous; // 上次指针位置
    private float resumeTime; // 恢复自动旋转的时间
    private float aspect; // 当前宽高比
    private bool paused; // 保持当前旋转角度

    /// <summary>
    /// 初始化各卡的反光状态
    /// </summary>
    private void Start()
    {
        ApplyFoil();
        RefreshLabels();
    }

    /// <summary>
    /// 保持三张卡与底部控制区完整可见
    /// </summary>
    private void FitView()
    {
        if (Mathf.Approximately(aspect, view.aspect)) return;
        aspect = view.aspect;
        float height = Mathf.Max(5.88f, 8.65f / aspect);
        float distance = Mathf.Abs(view.transform.position.z);
        view.fieldOfView = 2f * Mathf.Atan(height * 0.5f / distance) * Mathf.Rad2Deg;
        float size = height * (distance + landscape.position.z) / distance * Mathf.Max(1f, aspect * 9f / 16f);
        landscape.localScale = new Vector3(size * 16f / 9f, size, 1f);
    }

    /// <summary>
    /// 拖动时锁定按下的卡牌并在释放后回正
    /// </summary>
    private void Update()
    {
        FitView();
#if ENABLE_INPUT_SYSTEM
        Pointer pointer = Pointer.current;
        Vector2 position = pointer != null ? pointer.position.ReadValue() : Vector2.zero;
        bool down = pointer != null && pointer.press.wasPressedThisFrame;
        bool pressed = pointer != null && pointer.press.isPressed;
#else
        Vector2 position = Input.mousePosition;
        bool down = Input.GetMouseButtonDown(0);
        bool pressed = Input.GetMouseButton(0);
#endif
        JourneyCard hover = null;
        if (position.y > Screen.height * 0.085f && Physics.Raycast(view.ScreenPointToRay(position), out RaycastHit hit))
            hover = hit.collider.GetComponent<JourneyCard>();
        if (down) held = hover;
        if (held && !pressed)
        {
            held = null;
            paused = false;
            resumeTime = Time.unscaledTime + 0.55f;
        }
        Vector2 delta = down ? Vector2.zero : (position - previous) / Mathf.Max(1, Screen.height);
        previous = position;
        foreach (JourneyCard card in cards)
        {
            bool focused = card == (held ? held : hover);
            card.Animate(focused, card == held, delta, autoRotate && Time.unscaledTime >= resumeTime, paused);
        }
    }

    /// <summary>
    /// 同步各卡的闪膜开关
    /// </summary>
    private void ApplyFoil()
    {
        foreach (JourneyCard card in cards) card.SetFoil(foil);
    }

    /// <summary>
    /// 同步控制按钮与当前展示状态
    /// </summary>
    private void RefreshLabels()
    {
        rotationLabel.text = autoRotate ? "暂停旋转" : "自动旋转";
        foilLabel.text = foil ? "关闭闪膜" : "开启闪膜";
    }

    /// <summary>
    /// 暂停或恢复卡牌旋转
    /// </summary>
    public void ToggleRotation()
    {
        autoRotate = !autoRotate;
        paused = !autoRotate;
        RefreshLabels();
    }

    /// <summary>
    /// 切换卡牌闪膜
    /// </summary>
    public void ToggleFoil()
    {
        foil = !foil;
        ApplyFoil();
        RefreshLabels();
    }

    /// <summary>
    /// 停止旋转并恢复正面视角
    /// </summary>
    public void ResetView()
    {
        held = null;
        autoRotate = false;
        paused = false;
        RefreshLabels();
    }
}
