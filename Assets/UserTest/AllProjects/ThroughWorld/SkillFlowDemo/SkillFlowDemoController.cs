using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 初始化技能流程演示角色并维护靶子状态。
/// </summary>
public class SkillFlowDemoController : MonoBehaviour
{
    [SerializeField] private SkillFlowDemoRole caster;
    [SerializeField] private SkillFlowDemoRole target;
    [SerializeField] private Button interruptButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private SkillFlowBattleDemo battleDemo;
    private Vector3 casterPosition;
    private Vector3 targetPosition;
    private Quaternion casterRotation;
    private Quaternion targetRotation;

    /// <summary>
    /// 初始化角色和重置按钮。
    /// </summary>
    private void Start()
    {
        caster.IInit();
        target.IInit();
        casterPosition = caster.transform.position;
        targetPosition = target.transform.position;
        casterRotation = caster.transform.rotation;
        targetRotation = target.transform.rotation;
        resetButton.onClick.AddListener(ResetTest);
        RefreshPanel();
    }

    /// <summary>
    /// 显示靶子状态并根据施法状态控制打断按钮。
    /// </summary>
    private void Update()
    {
        RefreshPanel();
    }

    /// <summary>
    /// 还原角色位置和生命。
    /// </summary>
    public void ResetTest()
    {
        caster.transform.SetPositionAndRotation(casterPosition, casterRotation);
        target.transform.SetPositionAndRotation(targetPosition, targetRotation);
        caster.ResetHealth();
        target.ResetHealth();
        RefreshPanel();
    }

    /// <summary>
    /// 更新生命与打断按钮状态。
    /// </summary>
    private void RefreshPanel()
    {
        healthText.text = $"靶子生命  {target.CurrentHealth:0.##}\n累计命中  {target.ReceivedHits}";
        interruptButton.interactable = battleDemo != null && battleDemo.IsCasting;
    }

    /// <summary>
    /// 移除界面事件。
    /// </summary>
    private void OnDestroy()
    {
        if (resetButton != null) resetButton.onClick.RemoveListener(ResetTest);
    }
}
