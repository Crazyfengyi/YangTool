using UnityEngine.Playables;

namespace TimelineExtend
{
    /// <summary>
    /// 根据轨道绑定和混合权重管理特效实例
    /// </summary>
    public class EffectTrackMixerBehaviour : PlayableBehaviour
    {
        /// <summary>
        /// 更新有效片段并清理离开的片段
        /// </summary>
        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var binding = playerData as RoleBase;
            for (int i = 0; i < playable.GetInputCount(); i++)
            {
                var input = playable.GetInput(i);
                if (!input.IsValid() || input.GetPlayableType() != typeof(EffectTrackBehaviour)) continue;
                var effect = ((ScriptPlayable<EffectTrackBehaviour>)input).GetBehaviour();
                if (playable.GetInputWeight(i) > 0f && info.effectiveWeight > 0f)
                    effect.Evaluate(binding, input.GetTime());
                else
                    effect.Deactivate();
            }
        }
    }
}
