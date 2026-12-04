using BehaviorDesigner.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 在独立场景对照表驱动的 Timeline 与行为树执行方式。
/// </summary>
public sealed class SkillFlowBattleDemo : MonoBehaviour
{
    [SerializeField] private BehaviorTree integrationTree; // 整合流程调度树
    [SerializeField] private BehaviorTree behaviorIntegrationTree; // 行为树技能的调度树
    [SerializeField] private SkillCaster caster; // Battle 施法器
    [SerializeField] private SkillFlowDemoRole target; // 显示生命的测试目标
    [SerializeField] private Button castButton; // 触发整合技能
    [SerializeField] private Button behaviorCastButton; // 触发行为树整合技能
    [SerializeField] private TMP_Text label; // 状态文本
    [SerializeField] private Button interruptButton; // 同一面板的打断入口
    [SerializeField] private Button resetButton; // 同一面板的重置入口
    [SerializeField] private SkillComboController combo;
    [SerializeField] private ThroughWorldHomingWeapons homingWeapons;
    private SkillCastSession current; // 最近一次施法会话
    private BehaviorTree activeDispatch;

    public bool IsCasting => activeDispatch != null || (caster != null && caster.IsCasting)
        || (combo != null && combo.IsComboActive);

    /// <summary>
    /// 订阅按钮与会话事件
    /// </summary>
    private void Start()
    {
        castButton.onClick.AddListener(Cast);
        behaviorCastButton.onClick.AddListener(CastBehavior);
        caster.OnCastSessionStarted += OnStarted;
        caster.OnCastSessionCompleted += OnCompleted;
        integrationTree.OnBehaviorEnd += OnTreeEnded;
        behaviorIntegrationTree.OnBehaviorEnd += OnTreeEnded;
        interruptButton.onClick.AddListener(Interrupt);
        resetButton.onClick.AddListener(ResetDemo);
    }

    /// <summary>
    /// 不并发启动两条 Battle 技能
    /// </summary>
    public void Cast()
    {
        Dispatch(integrationTree);
    }

    /// <summary>
    /// 提交表配置为行为树执行的技能。
    /// </summary>
    public void CastBehavior()
    {
        Dispatch(behaviorIntegrationTree);
    }

    /// <summary>
    /// 启动指定调度树，避免与旧技能或其他调度并发。
    /// </summary>
    private void Dispatch(BehaviorTree tree)
    {
        if (tree == null || activeDispatch != null || caster.IsCasting) return;
        current = null;
        activeDispatch = tree;
        label.text = "技能 / AI 调度中";
        tree.EnableBehavior();
    }

    /// <summary>
    /// 记录本次真实施法会话
    /// </summary>
    private void OnStarted(SkillCastSession session)
    {
        if (activeDispatch == null) return;
        current = session;
        label.text = activeDispatch == behaviorIntegrationTree ? "技能 / 行为树执行中" : "技能 / 时间线执行中";
    }

    /// <summary>
    /// 显示最终结果和实际命中次数
    /// </summary>
    private void OnCompleted(SkillCastSession session)
    {
        if (session != current) return;
        label.text = $"技能 / {(session.WasInterrupted ? "失败或打断" : "完成")}\n命中 {session.HitCount}  靶子生命 {target.CurrentHealth:0.##}";
    }

    /// <summary>
    /// 目标超距或配置无效时显示调度失败
    /// </summary>
    private void OnTreeEnded(Behavior behavior)
    {
        if (behavior != activeDispatch) return;
        activeDispatch = null;
        if (current == null)
            label.text = "技能 / 请求失败";
    }

    /// <summary>
    /// 中止当前会话 结束事件负责更新状态
    /// </summary>
    private void Interrupt()
    {
        if (homingWeapons != null) homingWeapons.CancelWeapons();
        if (combo != null) combo.ResetCombo();
        caster.CancelCast();
        var tree = activeDispatch;
        activeDispatch = null;
        if (tree != null) tree.DisableBehavior(false);
    }

    /// <summary>
    /// 测试重置同时清理整合技能的冷却
    /// </summary>
    private void ResetDemo()
    {
        Interrupt();
        caster.ResetCooldowns();
        if (homingWeapons != null) homingWeapons.ResetCooldowns();
        current = null;
        label.text = "技能 / 待执行";
    }

    /// <summary>
    /// 移除事件并清理未完成技能
    /// </summary>
    private void OnDestroy()
    {
        if (castButton != null) castButton.onClick.RemoveListener(Cast);
        if (behaviorCastButton != null) behaviorCastButton.onClick.RemoveListener(CastBehavior);
        if (interruptButton != null) interruptButton.onClick.RemoveListener(Interrupt);
        if (resetButton != null) resetButton.onClick.RemoveListener(ResetDemo);
        if (integrationTree != null) integrationTree.OnBehaviorEnd -= OnTreeEnded;
        if (behaviorIntegrationTree != null) behaviorIntegrationTree.OnBehaviorEnd -= OnTreeEnded;
        if (caster != null)
        {
            caster.OnCastSessionStarted -= OnStarted;
            caster.OnCastSessionCompleted -= OnCompleted;
            caster.CancelCast();
        }
    }
}
