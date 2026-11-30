using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TimelineExtend
{
    /// <summary>
    /// 按导演所属角色选择动画 并保留原生动画播放图
    /// </summary>
    public class AniExtendClip : AnimationPlayableAsset
    {
        [LabelText("目标动画")] public AnimationClip defaultAni; // 优先匹配的动画
        [LabelText("备用动画名称")] public string reserveAniName; // 动画控制器中的备用片段名

        /// <summary>
        /// 构图时使用本次匹配的动画 随后恢复序列化配置
        /// </summary>
        public override Playable CreatePlayable(PlayableGraph graph, GameObject go)
        {
            var original = clip;
            var animator = go != null ? go.GetComponent<RoleBase>()?.Animator : null;
            var resolved = Resolve(animator, original);
            if (resolved == original) return base.CreatePlayable(graph, go);

            try
            {
                clip = resolved;
                return base.CreatePlayable(graph, go);
            }
            finally
            {
                clip = original;
            }
        }

        /// <summary>
        /// 优先使用目标动画 其次按名称找备用动画
        /// </summary>
        private AnimationClip Resolve(Animator animator, AnimationClip original)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return original;
            AnimationClip fallback = null;
            foreach (var candidate in animator.runtimeAnimatorController.animationClips)
            {
                if (candidate == null) continue;
                if (candidate == defaultAni) return candidate;
                if (fallback == null && !string.IsNullOrEmpty(reserveAniName) && candidate.name == reserveAniName)
                    fallback = candidate;
            }

            return fallback != null ? fallback : original;
        }
    }
}
