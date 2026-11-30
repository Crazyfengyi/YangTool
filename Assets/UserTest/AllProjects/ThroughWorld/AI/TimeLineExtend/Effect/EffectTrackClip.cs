using Sirenix.OdinInspector;
using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TimelineExtend
{
    /// <summary>
    /// 创建独立的特效播放片段
    /// </summary>
    [LabelText("播放特效")]
    [Serializable]
    public class EffectTrackClip : PlayableAsset, ITimelineClipAsset
    {
        public EffectTrackBehaviour template = new EffectTrackBehaviour(); // 可序列化的特效配置
        public ClipCaps clipCaps => ClipCaps.Blending;

        /// <summary>
        /// 初始化片段实例和未绑定轨道时的角色回退
        /// </summary>
        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<EffectTrackBehaviour>.Create(graph, template ?? new EffectTrackBehaviour());
            playable.GetBehaviour().Init(owner != null ? owner.GetComponent<RoleBase>() : null);
            return playable;
        }
    }
}
