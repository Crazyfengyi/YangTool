using UnityEngine;

/// <summary>
/// 根据玩家普攻连击状态切换背剑和持剑姿态
/// </summary>
public sealed class PlayerSwordView : MonoBehaviour
{
    [SerializeField] private SkillComboController combo; // 普攻连击
    [SerializeField] private Transform sword; // 剑的根节点
    [SerializeField] private Transform backPoint; // 背剑挂点
    [SerializeField] private Transform handPoint; // 右手握剑挂点

    /// <summary>
    /// 订阅连击事件并恢复当前姿态
    /// </summary>
    private void OnEnable()
    {
        if (combo == null || sword == null || backPoint == null || handPoint == null)
        {
            Debug.LogError("[玩家持剑] 连击组件或武器挂点未配置", this);
            return;
        }

        combo.OnComboStarted += DrawSword;
        combo.OnComboCompleted += SheatheSword;
        combo.OnComboReset += SheatheSword;

        // 末段收招期间连击仍处于激活状态 但剑已归背
        bool waitingForNext = combo.IsComboActive && combo.CurrentStepIndex < combo.ComboDefinition.StepCount - 1;
        AttachSword(combo.IsStepCasting || waitingForNext ? handPoint : backPoint);
    }

    /// <summary>
    /// 取消订阅并在单独禁用组件时收剑
    /// </summary>
    private void OnDisable()
    {
        if (combo == null) return;
        combo.OnComboStarted -= DrawSword;
        combo.OnComboCompleted -= SheatheSword;
        combo.OnComboReset -= SheatheSword;
        if (sword != null && backPoint != null) AttachSword(backPoint);
    }

    /// <summary>
    /// 首段普攻成功开始时拔剑
    /// </summary>
    private void DrawSword(SkillComboDefinition definition)
    {
        AttachSword(handPoint);
    }

    /// <summary>
    /// 连击完成或中断时收剑
    /// </summary>
    private void SheatheSword(SkillComboDefinition definition)
    {
        AttachSword(backPoint);
    }

    /// <summary>
    /// 复用同一把剑并对齐目标挂点
    /// </summary>
    private void AttachSword(Transform point)
    {
        // 角色整体禁用时不能切换子节点父级 下次启用时恢复
        if (!gameObject.activeInHierarchy || sword.parent == point) return;
        sword.SetParent(point, false);
        sword.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
    }
}
