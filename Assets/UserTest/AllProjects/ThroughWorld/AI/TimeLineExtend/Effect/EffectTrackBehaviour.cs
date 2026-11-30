using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace TimelineExtend
{
    /// <summary>
    /// 持有本次片段生成的特效实例和预览状态
    /// </summary>
    [Serializable]
    public class EffectTrackBehaviour : PlayableBehaviour
    {
        [HideInEditorMode, LabelText("绑定的角色")] public RoleBase role; // Director 所在角色回退
        [LabelText("特效名称")] public string effectName; // Resources 下的特效名称
        [LabelText("特效是否在自己身上")] public bool isInSelf; // 是否跟随挂点
        [LabelText("特效点")] public ModelPointType effectPoint = ModelPointType.Root; // 角色模型挂点
        [LabelText("偏移值")] public Vector3 offsetVector; // 挂点局部偏移量
        [HideInInspector] public GameObject effect; // 本次片段生成的实例
        [HideInInspector] public ParticleSystem particleSystem; // 首个粒子系统

        private RoleBase activeRole; // 当前实例对应的角色
        private ParticleSystem[] particles; // 编辑器预览需要采样的粒子
        private double previewTime; // 最近一次预览的时间
        private bool attempted; // 本次进入片段是否已尝试生成
        private bool warned; // 每个播放实例仅报告一次配置错误

        /// <summary>
        /// 清除模板中的运行时引用
        /// </summary>
        internal void Init(RoleBase fallbackRole)
        {
            role = fallbackRole;
            activeRole = null;
            effect = null;
            particleSystem = null;
            particles = null;
            attempted = false;
            warned = false;
            previewTime = double.NaN;
        }

        /// <summary>
        /// 按当前轨道绑定生成实例并采样编辑器预览
        /// </summary>
        internal void Evaluate(RoleBase binding, double time)
        {
            var target = binding != null ? binding : role;
            if (!ReferenceEquals(activeRole, target))
            {
                Deactivate();
                activeRole = target;
            }
            if (!attempted)
            {
                attempted = true;
                Spawn(target);
            }
            if (Application.isPlaying || effect == null || particles == null ||
                double.IsNaN(time) || double.IsInfinity(time) || time == previewTime) return;

            previewTime = time;
            float previewSeconds = (float)Math.Max(0, time);
            foreach (var particle in particles)
                if (particle != null) particle.Simulate(previewSeconds, false, true, false);
        }

        /// <summary>
        /// 在挂点位置生成独立实例 按配置选择是否跟随
        /// </summary>
        private void Spawn(RoleBase target)
        {
            if (target == null || string.IsNullOrWhiteSpace(effectName)) return;
            var model = target.ModelInfo != null ? target.ModelInfo : target.GetComponentInChildren<ModelInfo>(true);
            var point = model != null ? model.GetEffectPoint(effectPoint) : null;
            if (point == null)
            {
                Warn("缺少特效挂点");
                return;
            }
            var prefab = Resources.Load<GameObject>($"Effects/{effectName}");
            if (prefab == null)
            {
                Warn($"缺少特效资源 Effects/{effectName}");
                return;
            }

            effect = Object.Instantiate(prefab, point.TransformPoint(offsetVector), point.rotation, isInSelf ? point : null);
            if (!Application.isPlaying) effect.hideFlags = HideFlags.HideAndDontSave;
            particles = effect.GetComponentsInChildren<ParticleSystem>(true);
            particleSystem = particles.Length > 0 ? particles[0] : null;
        }

        /// <summary>
        /// 报告一次片段配置问题
        /// </summary>
        private void Warn(string message)
        {
            if (warned) return;
            warned = true;
            Debug.LogWarning($"Timeline 特效片段 {message}", activeRole);
        }

        /// <summary>
        /// 离开片段时释放实例并允许下次进入时重建
        /// </summary>
        internal void Deactivate()
        {
            Destory();
            attempted = false;
            previewTime = double.NaN;
        }

        /// <summary>
        /// 图停止时清理当前实例
        /// </summary>
        public override void OnGraphStop(Playable playable)
        {
            Deactivate();
        }

        /// <summary>
        /// 图销毁时释放剩余的实例
        /// </summary>
        public override void OnPlayableDestroy(Playable playable)
        {
            Deactivate();
        }

        /// <summary>
        /// 保留旧清理入口并只销毁生成的实例
        /// </summary>
        public void Destory()
        {
            var instance = effect;
            effect = null;
            particleSystem = null;
            particles = null;
            if (instance == null) return;
            if (Application.isPlaying) Object.Destroy(instance);
            else Object.DestroyImmediate(instance);
        }
    }
}
