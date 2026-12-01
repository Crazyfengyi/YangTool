using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 将普攻按钮与鼠标输入连接到三段连招示例。
/// </summary>
public sealed class SkillFlowComboDemo : MonoBehaviour
{
    [SerializeField] private SkillComboController combo;
    [SerializeField] private SkillFlowDemoRole target;
    [SerializeField] private Button attackButton;
    [SerializeField] private TMP_Text status;

    /// <summary>
    /// 注册界面与连招通知。
    /// </summary>
    private void Start()
    {
        attackButton.onClick.AddListener(Attack);
        combo.OnStepStarted += OnStepStarted;
        combo.OnStepHit += OnStepHit;
        combo.OnComboCompleted += OnCompleted;
        combo.OnComboReset += OnReset;
    }

    /// <summary>
    /// 每次点击鼠标提交一次输入，界面点击由按钮自身处理。
    /// </summary>
    private void Update()
    {
        if (Input.GetMouseButtonDown(0) &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            Attack();
    }

    /// <summary>
    /// 向固定靶子提交一次普通攻击。
    /// </summary>
    public void Attack()
    {
        if (!combo.TryTrigger(target.gameObject))
            status.text = "普通攻击 / 当前无法施放";
    }

    /// <summary>
    /// 显示当前攻击段数。
    /// </summary>
    private void OnStepStarted(int index, SkillDefinition skill)
    {
        status.text = $"普通攻击 / 第 {index + 1} 段";
    }

    /// <summary>
    /// 显示本段的实际命中。
    /// </summary>
    private void OnStepHit(int index, GameObject hit)
    {
        status.text = $"普通攻击 / 第 {index + 1} 段命中";
    }

    /// <summary>
    /// 显示连招完成。
    /// </summary>
    private void OnCompleted(SkillComboDefinition definition)
    {
        status.text = "普通攻击 / 三段完成";
    }

    /// <summary>
    /// 显示连招中断或超时。
    /// </summary>
    private void OnReset(SkillComboDefinition definition)
    {
        status.text = "普通攻击 / 已重置";
    }

    /// <summary>
    /// 移除按钮和连招事件。
    /// </summary>
    private void OnDestroy()
    {
        if (attackButton != null) attackButton.onClick.RemoveListener(Attack);
        if (combo == null) return;
        combo.OnStepStarted -= OnStepStarted;
        combo.OnStepHit -= OnStepHit;
        combo.OnComboCompleted -= OnCompleted;
        combo.OnComboReset -= OnReset;
    }
}
