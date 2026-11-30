using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// 根据输入片段的实际权重触发 ThroughWorld 伤害检测
/// </summary>
public class AutoMixer : PlayableBehaviour
{
    /// <summary>
    /// 只在运行中的时间线处理伤害 输入权重来自轨道混合器
    /// </summary>
    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        if (!Application.isPlaying || info.evaluationType != FrameData.EvaluationType.Playback ||
            info.effectivePlayState != PlayState.Playing || info.effectiveWeight <= 0f) return;

        for (int i = 0; i < playable.GetInputCount(); i++)
        {
            if (playable.GetInputWeight(i) <= 0f) continue;
            var input = playable.GetInput(i);
            if (!input.IsValid() || input.GetPlayableType() != typeof(DamageCheckBehaviour)) continue;
            var damage = ((ScriptPlayable<DamageCheckBehaviour>)input).GetBehaviour();
            damage.Evaluate(input, info.seekOccurred || info.timeLooped);
        }
    }
}
