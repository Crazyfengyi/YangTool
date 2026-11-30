using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// 创建使用独立运行状态的伤害检测片段
/// </summary>
[LabelText("伤害检测")]
[Serializable]
public class DamageCheckClip : AutoClip, ITimelineClipAsset
{
    public DamageCheckBehaviour data = new DamageCheckBehaviour(); // 伤害检测配置
    public ClipCaps clipCaps => ClipCaps.None;

    /// <summary>
    /// 将本次片段实例绑定到 Director 所在角色
    /// </summary>
    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<DamageCheckBehaviour>.Create(graph, data ?? new DamageCheckBehaviour());
        var behaviour = playable.GetBehaviour();
        behaviour.bindRole = owner != null ? owner.GetComponent<RoleBase>() : null;
        behaviour.Init();
        return playable;
    }
}
