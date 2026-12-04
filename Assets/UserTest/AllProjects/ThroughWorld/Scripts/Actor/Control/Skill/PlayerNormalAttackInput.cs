using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 将玩家普通攻击输入提交到表驱动连击
/// </summary>
public sealed class PlayerNormalAttackInput : MonoBehaviour
{
    [SerializeField] private PlayerController player; // 玩家角色
    [SerializeField] private SkillComboController combo; // 普攻连击
    private InputAction attack; // 鼠标攻击输入
    private bool attackPending; // 等待界面完成本帧指针处理
    private Animator attackAnimator; // 当前攻击动画器
    private bool restoreRootMotion; // 是否需要恢复原始根运动设置
    private bool previousRootMotion; // 攻击前的根运动设置

    /// <summary>
    /// 启用普通攻击输入
    /// </summary>
    private void OnEnable()
    {
        if (combo != null)
        {
            combo.OnStepStarted += OnStepStarted;
            combo.OnStepHit += OnStepHit;
            combo.OnComboCompleted += OnComboCompleted;
            combo.OnComboReset += OnComboReset;
        }
        if (attack == null) attack = new InputAction("NormalAttack", InputActionType.Button, "<Mouse>/leftButton");
        attack.performed += OnAttack;
        attack.Enable();
    }

    /// <summary>
    /// 记录本帧的普通攻击输入
    /// </summary>
    private void OnAttack(InputAction.CallbackContext context)
    {
        if (player != null && !player.CanUseGroundNormalAttack)
        {
            attackPending = false;
            Debug.Log("[普攻连击] 空中无法普攻", this);
            return;
        }
        attackPending = true;
    }

    /// <summary>
    /// 等待界面处理指针后根据模型朝向提交普攻
    /// </summary>
    private void LateUpdate()
    {
        if (player != null && !player.CanUseGroundNormalAttack)
        {
            if (attackPending) Debug.Log("[普攻连击] 空中无法普攻", this);
            attackPending = false;
            if (combo != null && combo.IsComboActive)
            {
                Debug.Log("[普攻连击] 离地或跳跃 清除连击", this);
                combo.ResetCombo();
            }
            RestoreRootMotion();
            return;
        }
        if (restoreRootMotion && (combo == null || !combo.IsStepCasting)) RestoreRootMotion();
        if (!attackPending) return;
        attackPending = false;
        if (player == null || combo == null || !player.IsCanAtk() ||
            GameInputManager.Instance == null || !GameInputManager.Instance.GameInput.Player.enabled)
        {
            Debug.Log("[普攻连击] 输入未执行 角色或输入状态不可用", this);
            return;
        }
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            Debug.Log("[普攻连击] 点击界面 已忽略普攻输入", this);
            return;
        }
        Vector3 direction = player.modelRoot != null ? player.modelRoot.transform.forward : player.transform.forward;
        if (!combo.TryTriggerInDirection(direction))
            Debug.Log("[普攻连击] 输入未被接受 请检查施法状态与技能配置", this);
        else if (combo.HasBufferedInput)
            Debug.Log("[普攻连击] 输入已缓冲 等待下一段", this);
    }

    /// <summary>
    /// 记录普攻段数和技能表编号
    /// </summary>
    private void OnStepStarted(int index, SkillDefinition skill)
    {
        if (!restoreRootMotion && player != null && player.Animator != null && player.Animator.applyRootMotion)
        {
            attackAnimator = player.Animator;
            previousRootMotion = attackAnimator.applyRootMotion;
            restoreRootMotion = true;
            attackAnimator.applyRootMotion = false;
        }
        SkillComboStep step = combo.ComboDefinition != null ? combo.ComboDefinition.GetStep(index) : null;
        Debug.Log($"[普攻连击] 第 {index + 1} 段开始 技能表 {step?.SkillTableId ?? 0} 技能 {(skill ? skill.name : "未配置")}", this);
    }

    /// <summary>
    /// 记录普攻命中的目标
    /// </summary>
    private void OnStepHit(int index, GameObject target)
    {
        Debug.Log($"[普攻连击] 第 {index + 1} 段命中 {(target ? target.name : "已销毁目标")}", this);
    }

    /// <summary>
    /// 记录普攻连击完成
    /// </summary>
    private void OnComboCompleted(SkillComboDefinition definition)
    {
        Debug.Log("[普攻连击] 连击完成", this);
    }

    /// <summary>
    /// 记录普攻连击重置
    /// </summary>
    private void OnComboReset(SkillComboDefinition definition)
    {
        Debug.Log("[普攻连击] 连击重置", this);
    }

    /// <summary>
    /// 跳跃按下时清除待处理输入和当前连击
    /// </summary>
    public void InterruptForJump()
    {
        attackPending = false;
        if (combo == null || !combo.IsComboActive) return;
        Debug.Log("[普攻连击] 跳跃打断普攻", this);
        combo.ResetCombo();
        RestoreRootMotion();
    }

    /// <summary>
    /// 恢复攻击前的根运动设置
    /// </summary>
    private void RestoreRootMotion()
    {
        if (!restoreRootMotion) return;
        if (attackAnimator != null) attackAnimator.applyRootMotion = previousRootMotion;
        attackAnimator = null;
        restoreRootMotion = false;
    }

    /// <summary>
    /// 禁用输入并取消当前连击
    /// </summary>
    private void OnDisable()
    {
        attackPending = false;
        if (attack != null)
        {
            attack.performed -= OnAttack;
            attack.Disable();
        }
        if (combo != null)
        {
            combo.ResetCombo();
            combo.OnStepStarted -= OnStepStarted;
            combo.OnStepHit -= OnStepHit;
            combo.OnComboCompleted -= OnComboCompleted;
            combo.OnComboReset -= OnComboReset;
        }
        RestoreRootMotion();
    }

    /// <summary>
    /// 释放输入动作
    /// </summary>
    private void OnDestroy()
    {
        attack?.Dispose();
    }
}
