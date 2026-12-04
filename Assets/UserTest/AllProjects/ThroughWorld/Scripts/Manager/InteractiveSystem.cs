using System.Collections;
using DataStruct;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using YangInteractionSystem;
using YangTools;
using YangTools.Scripts.Core;
using YangTools.Scripts.Core.YangExtend;

/// <summary>
/// 检测最近的交互目标并管理提示表现
/// </summary>
public class InteractiveSystem : MonoSingleton<InteractiveSystem>
{
    private const string PromptPath = "UI/InteractionPrompt";
    private const int ColliderCapacity = 128;

    public GameObject ShowCircle; // 原有交互范围指示
    public float InteractiveRange = 3; // 交互检测半径
    private readonly WaitForSecondsRealtime timerInterval = new WaitForSecondsRealtime(0.2f); // 检测间隔
    private readonly Collider[] recordCollider = new Collider[ColliderCapacity]; // 可复用检测缓存
    private RoleBase target; // 当前交互者
    private IInteractive currentInteractive; // 当前检测目标
    private IInteractive lastInteractive; // 已显示的目标
    private Outline currentOutline; // 当前目标描边
    private Renderer[] targetRenderers; // 当前目标渲染器缓存
    private GameObject prompt; // 提示画布实例
    private TMP_Text promptText; // 按键提示文字
    private RectTransform promptRect; // 文字位置
    private InterActiveType interActiveType; // 当前交互类型

    /// <summary>
    /// 强制刷新当前交互目标
    /// </summary>
    public bool ForceUpdate { get; set; }

    /// <summary>
    /// 启动交互检测
    /// </summary>
    private void Start()
    {
        StartCoroutine(UpdateNearestInteractive());
    }

    /// <summary>
    /// 更新目标表现与提示位置
    /// </summary>
    private void LateUpdate()
    {
        if (!target) target = GameActorManager.Instance.MainPlayer;
        if (!IsAvailable(currentInteractive) || !target) currentInteractive = null;
        if (!ReferenceEquals(currentInteractive, lastInteractive) || ForceUpdate)
        {
            SetDisplayedTarget(currentInteractive);
            ForceUpdate = false;
        }

        bool valid = IsAvailable(currentInteractive) && target;
        if (ShowCircle) ShowCircle.SetActive(valid);
        if (!valid) return;
        interActiveType = currentInteractive.GetInterActiveType();
        if (ShowCircle)
        {
            ShowCircle.transform.position = currentInteractive.GetPos().SetYValue();
            ShowCircle.transform.localScale = Vector3.one * currentInteractive.GetSize(RoleSizeType.ColliderSize);
        }
        UpdatePrompt();
    }

    /// <summary>
    /// 检查交互组件及其所在对象是否仍可用
    /// </summary>
    private static bool IsAvailable(IInteractive interactive)
    {
        return interactive is Component component && component && component.gameObject.activeInHierarchy &&
               (component is not Behaviour behaviour || behaviour.isActiveAndEnabled) &&
               interactive.IsValid() && interactive.CanInter();
    }

    /// <summary>
    /// 切换目标并恢复旧目标的显示状态
    /// </summary>
    private void SetDisplayedTarget(IInteractive next)
    {
        if (currentOutline) currentOutline.enabled = false;
        currentOutline = null;
        targetRenderers = null;
        if (lastInteractive is Component previous && previous && lastInteractive.IsValid())
            lastInteractive.OnExitRang(target);
        lastInteractive = next;
        if (prompt) prompt.SetActive(false);
        if (!IsAvailable(next)) return;
        next.OnEnterRang(target);
        var component = (Component)next;
        targetRenderers = component.GetComponentsInChildren<Renderer>();
        currentOutline = component.GetComponentInChildren<Outline>(true);
        if (currentOutline) currentOutline.enabled = true;
        EnsurePrompt();
        if (prompt) prompt.SetActive(true);
    }

    /// <summary>
    /// 载入复用的交互提示预制体
    /// </summary>
    private void EnsurePrompt()
    {
        if (prompt) return;
        var prefab = Resources.Load<GameObject>(PromptPath);
        if (!prefab)
        {
            Debug.LogError($"交互提示预制体不存在: Resources/{PromptPath}");
            return;
        }
        prompt = Instantiate(prefab, transform);
        promptText = prompt.GetComponentInChildren<TMP_Text>(true);
        if (promptText) promptRect = promptText.rectTransform;
    }

    /// <summary>
    /// 根据目标上边界和当前输入绑定更新文字
    /// </summary>
    private void UpdatePrompt()
    {
        if (!prompt || !promptRect || currentInteractive is not Component component || !component) return;
        var camera = CameraManager.Instance.PlayerCamera;
        if (!camera) { prompt.SetActive(false); return; }
        Bounds bounds = new Bounds(component.transform.position, Vector3.zero);
        bool found = false;
        foreach (var renderer in targetRenderers)
        {
            if (!renderer || !renderer.enabled) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        Vector3 world = found ? new Vector3(bounds.center.x, bounds.max.y + 0.3f, bounds.center.z) : component.transform.position + Vector3.up * 1.5f;
        Vector3 screen = camera.WorldToScreenPoint(world);
        bool visible = screen.z > 0;
        prompt.SetActive(visible);
        if (!visible) return;
        promptRect.position = new Vector3(Mathf.Clamp(screen.x, 120, Screen.width - 120), Mathf.Clamp(screen.y + 55, 30, Screen.height - 30), 0);
        var input = GameInputManager.Instance.GameInput.Player.Interactive;
        int index = -1;
        for (int i = 0; i < input.bindings.Count; i++)
        {
            if (input.bindings[i].effectivePath?.StartsWith("<Keyboard>/", System.StringComparison.OrdinalIgnoreCase) == true)
            {
                index = i;
                break;
            }
        }
        string key = index >= 0 ? input.GetBindingDisplayString(index) : input.GetBindingDisplayString();
        promptText.text = $"按 {key} 交互";
    }

    /// <summary>
    /// 执行当前有效目标的交互
    /// </summary>
    public void OnInter()
    {
        if (!target || !IsAvailable(currentInteractive)) return;
        currentInteractive.Interact(target);
        currentInteractive = null;
        SetDisplayedTarget(null);
    }

    /// <summary>
    /// 按距离选择范围内最近的交互物
    /// </summary>
    private IEnumerator UpdateNearestInteractive()
    {
        while (true)
        {
            IInteractive nearest = null;
            if (target)
            {
                Vector3 position = target.transform.position;
                int count = Physics.OverlapSphereNonAlloc(position, InteractiveRange, recordCollider, ~LayerMask.GetMask("Player"));
                float nearestDistance = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    var hit = recordCollider[i];
                    if (!hit || !hit.TryGetComponent<IInteractive>(out var interactive) || !IsAvailable(interactive)) continue;
                    float distance = interactive.DistanceToPoint(position);
                    if (distance >= interactive.GetOverideMaxDistance() || distance >= nearestDistance) continue;
                    nearestDistance = distance;
                    nearest = interactive;
                }
            }
            currentInteractive = nearest;
            yield return timerInterval;
        }
    }

    /// <summary>
    /// 停用时移除高亮和提示
    /// </summary>
    private void OnDisable()
    {
        currentInteractive = null;
        SetDisplayedTarget(null);
        if (ShowCircle) ShowCircle.SetActive(false);
    }

    /// <summary>
    /// 销毁提示并释放单例
    /// </summary>
    protected override void OnDestroy()
    {
        if (prompt) Destroy(prompt);
        base.OnDestroy();
    }
}
