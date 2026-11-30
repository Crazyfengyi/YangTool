using BehaviorDesigner.Runtime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Timeline;

/// <summary>
/// 将 ThroughWorld 技能表编号映射到 Battle 技能与执行资源。
/// </summary>
[CreateAssetMenu(menuName = "ThroughWorld/Battle技能映射")]
public sealed class ThroughWorldBattleSkill : ScriptableObject
{
    [HideInInspector] public int skillId; // 兼容旧版直接使用映射的调用
    [LabelText("Battle技能定义")] public SkillDefinition skill; // 效果与目标类型配置
    [LabelText("技能时间线")] public TimelineAsset timeline; // 表现与效果触发时序
    [LabelText("技能执行树")] public ExternalBehaviorTree behaviorTree; // 表指定行为树时使用
}
