using System;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

/// <summary>
/// 使用当前 Battle 会话触发效果，每个节点在同一会话内只执行一次。
/// </summary>
[TaskCategory("ThroughWorld/技能")]
[TaskName("执行 Battle 技能效果")]
public sealed class ThroughWorldBattleEffectAction : BehaviorDesigner.Runtime.Tasks.Action
{
    [SerializeField] private SkillEffect effect;
    private SkillCastSession triggeredSession;
    private TaskStatus result;

    /// <summary>
    /// 执行节点配置的效果，重复进入时返回首次结果。
    /// </summary>
    public override TaskStatus OnUpdate()
    {
        var executor = GetComponent<ThroughWorldBattleTreeExecutor>();
        var context = executor != null ? executor.GetContext(Owner) : null;
        if (context == null || effect == null) return TaskStatus.Failure;
        if (triggeredSession == context.Session) return result;

        triggeredSession = context.Session;
        result = TaskStatus.Failure;
        try
        {
            effect.Execute(context);
            result = TaskStatus.Success;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, gameObject);
        }
        return result;
    }
}
