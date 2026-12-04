/* 
 *Copyright(C) 2020 by DefaultCompany 
 *All rights reserved. 
 *Author:       DESKTOP-AJS8G4U 
 *UnityVersion：2022.1.0f1c1 
 *创建时间:         2022-07-24 
*/
using CMF;
using UnityEngine;

/// <summary>
/// 将玩家输入转换为移动控制器输入
/// </summary>
[DefaultExecutionOrder(-100)]
public class PlayerInputContent : CharacterInput
{
    private PlayerController player;
    private SkillComboController combo; // 玩家普攻连击
    private AdvancedWalkerController walker; // 玩家移动控制器
    /// <summary>
    /// 缓存玩家和移动控制器
    /// </summary>
    private void Awake()
    {
        player = GetComponent<PlayerController>();
        combo = GetComponent<SkillComboController>();
        walker = GetComponent<AdvancedWalkerController>();
    }

    /// <summary>
    /// 普攻期间清除水平惯性并保留竖直运动
    /// </summary>
    private void FixedUpdate()
    {
        if (combo == null || !combo.IsStepCasting || walker == null) return;
        Vector3 momentum = walker.GetMomentum();
        walker.SetMomentum(Vector3.Project(momentum, transform.up));
    }

    /// <summary>
    /// 获取水平移动输入
    /// </summary>
    public override float GetHorizontalMovementInput()
    {
        return combo != null && combo.IsStepCasting ? 0f : player.inputVector3.x;
    }

    /// <summary>
    /// 获取前后移动输入
    /// </summary>
    public override float GetVerticalMovementInput()
    {
        return combo != null && combo.IsStepCasting ? 0f : player.inputVector3.y;
    }

    /// <summary>
    /// 获取跳跃输入
    /// </summary>
    public override bool IsJumpKeyPressed()
    {
        return player.isJumpPressed;
    }
}
