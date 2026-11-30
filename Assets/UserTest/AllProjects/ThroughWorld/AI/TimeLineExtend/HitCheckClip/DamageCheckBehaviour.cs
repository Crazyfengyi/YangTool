using System;
using DataStruct;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// 在本次 ThroughWorld 施法中按片段时间执行伤害检测
/// </summary>
[Serializable]
public class DamageCheckBehaviour : AutoBehaviour
{
    [HideInInspector] public RoleBase bindRole; // Director 所在角色
    [LabelText("检测模式")] public TimeLineCheckType timeLineCheckType; // 单次或间隔检测
    [HideIf("@(timeLineCheckType != TimeLineCheckType.间隔伤害)")]
    [LabelText("间隔时间")] public float intervalTime; // 片段时间间隔
    [LabelText("伤害类型")]
    [PropertyTooltip("保留旧配置 当前 ThroughWorld 伤害结算由技能表决定")]
    public DamageType damageType; // 旧配置的伤害类型
    [LabelText("检测信息")] public CheckConfig checkConfig; // 物理查询参数

    private SkillControl castControl; // 当前片段关联的控制器
    private int executionId; // 对应的施法编号
    private double nextHitTime; // 下一次检测的片段时间
    private int lastHitFrame; // 防止同一帧重复检测
    private bool repeat; // 间隔配置有效

    /// <summary>
    /// 为新播放实例清除触发与时间记录
    /// </summary>
    public override void Init()
    {
        base.Init();
        castControl = null;
        executionId = 0;
        nextHitTime = 0;
        lastHitFrame = -1;
        repeat = timeLineCheckType == TimeLineCheckType.间隔伤害 &&
            intervalTime > 0 && !float.IsInfinity(intervalTime);
    }

    /// <summary>
    /// 在有效片段内检查当前施法 使用片段时间而非累计帧长
    /// </summary>
    internal void Evaluate(Playable input, bool seek)
    {
        if (bindRole == null || checkConfig == null) return;
        var control = bindRole.SkillControl;
        if (control == null || !control.IsExecuting || !control.IsTimeLine ||
            control.SkillTimeLine == null || !control.SkillTimeLine.playableGraph.Equals(input.GetGraph())) return;

        if (castControl == null)
        {
            castControl = control;
            executionId = control.ExecutionId;
        }
        if (castControl != control || executionId != control.ExecutionId) return;

        double time = input.GetTime();
        if (seek)
        {
            if (isTrigger && repeat) nextHitTime = time + intervalTime;
            return;
        }
        if (lastHitFrame == Time.frameCount || (isTrigger && (!repeat || time < nextHitTime))) return;
        if (!isTrigger && timeLineCheckType == TimeLineCheckType.间隔伤害 && !repeat)
            Debug.LogWarning("Timeline 伤害检测间隔必须大于零且为有限值 本片段仅检测一次", bindRole);

        isTrigger = true;
        lastHitFrame = Time.frameCount;
        if (repeat) nextHitTime = time + intervalTime;
        HitCheck();
    }

    /// <summary>
    /// 使用 ThroughWorld 统一入口检测伤害
    /// </summary>
    public void HitCheck()
    {
        if (Application.isPlaying && checkConfig != null && bindRole != null && bindRole.ModelInfo?.Root != null)
            bindRole.DamageCheck(checkConfig);
    }
}

/// <summary>
/// Timeline 片段的伤害检测模式
/// </summary>
public enum TimeLineCheckType
{
    单次伤害,
    间隔伤害
}
