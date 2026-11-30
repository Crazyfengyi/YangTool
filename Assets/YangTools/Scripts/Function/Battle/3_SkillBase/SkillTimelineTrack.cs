using UnityEngine.Timeline;

/// <summary>
/// 承载可视化技能效果片段的 Timeline 轨道
/// </summary>
[TrackColor(0.2f, 0.65f, 0.75f)]
[TrackClipType(typeof(SkillTimelineClip))]
public sealed class SkillTimelineTrack : TrackAsset
{
}
