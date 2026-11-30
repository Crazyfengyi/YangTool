using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 在专用 BehaviorTree 组件上运行一次 Battle 技能，并提供本次施法上下文。
/// </summary>
[DisallowMultipleComponent]
public sealed class ThroughWorldBattleTreeExecutor : MonoBehaviour
{
    [SerializeField, LabelText("专用技能执行树")] private BehaviorTree executionTree;
    private Execution current;
    private SkillContext context;

    /// <summary>
    /// 检查执行树组件及资源是否也被用于调度或旧技能。
    /// </summary>
    internal bool ConflictsWith(RoleBase role, Behavior scheduler, ExternalBehaviorTree asset)
    {
        var legacy = role.SkillControl?.SkillTree;
        var ai = role.AIBehavior;
        return (scheduler != null && (executionTree == scheduler || scheduler.ExternalBehavior == asset))
            || (legacy != null && (executionTree == legacy || legacy.ExternalBehavior == asset))
            || (ai != null && (executionTree == ai || ai.ExternalBehavior == asset));
    }

    /// <summary>
    /// 为请求创建独立的执行状态。
    /// </summary>
    internal ISkillCastExecutor Create(ExternalBehaviorTree asset)
    {
        return new Execution(this, asset);
    }

    /// <summary>
    /// 仅向本次执行树上的节点提供活动施法上下文。
    /// </summary>
    internal SkillContext GetContext(Behavior owner)
    {
        return owner == executionTree && context != null && !context.Session.IsCompleted ? context : null;
    }

    /// <summary>
    /// 记录独立施法对树组件的占用及最终结果。
    /// </summary>
    private sealed class Execution : ISkillCastExecutor
    {
        private readonly ThroughWorldBattleTreeExecutor runner;
        private readonly ExternalBehaviorTree asset;
        private BehaviorTree tree;
        private ExternalBehavior previousAsset;
        private SkillExecutionStatus status = SkillExecutionStatus.Running;

        public SkillExecutionStatus Status => status == SkillExecutionStatus.Running && (runner == null
            || !runner.isActiveAndEnabled || tree == null || !tree.isActiveAndEnabled
            || BehaviorManager.instance == null || !BehaviorManager.instance.IsBehaviorEnabled(tree))
            ? SkillExecutionStatus.Failed : status;

        /// <summary>
        /// 保存本次请求的执行组件和外部树资源。
        /// </summary>
        internal Execution(ThroughWorldBattleTreeExecutor runner, ExternalBehaviorTree asset)
        {
            this.runner = runner;
            this.asset = asset;
        }

        /// <summary>
        /// 检查组件可用性和外部树根节点。
        /// </summary>
        public bool CanBegin()
        {
            if (runner == null || !runner.isActiveAndEnabled || runner.current != null || asset == null)
                return false;
            var candidate = runner.executionTree;
            if (candidate == null || !candidate.isActiveAndEnabled || candidate.gameObject != runner.gameObject
                || candidate.StartWhenEnabled || candidate.RestartWhenComplete
                || candidate.PauseWhenDisabled || candidate.AsynchronousLoad
                || (BehaviorManager.instance != null && BehaviorManager.instance.IsBehaviorEnabled(candidate)))
                return false;
            var source = asset.GetBehaviorSource();
            if (source == null) return false;
            // 外部资源首次反序列化时需要资源自身提供任务引用。
            source.Owner = asset;
            source.CheckForSerialization(false, null);
            return source.RootTask != null;
        }

        /// <summary>
        /// 先绑定上下文和结束事件，再启动执行树。
        /// </summary>
        public bool Begin(SkillContext context)
        {
            if (!CanBegin()) return false;
            tree = runner.executionTree;
            previousAsset = tree.ExternalBehavior;
            runner.current = this;
            runner.context = context;
            tree.ExternalBehavior = asset;
            tree.OnBehaviorEnd += OnEnded;
            tree.EnableBehavior();
            return Status != SkillExecutionStatus.Failed;
        }

        /// <summary>
        /// 记录树的自然结束结果，交由 Battle 统一完成会话。
        /// </summary>
        private void OnEnded(Behavior behavior)
        {
            status = behavior.ExecutionStatus == TaskStatus.Success && runner != null && runner.isActiveAndEnabled
                && tree != null && tree.isActiveAndEnabled
                ? SkillExecutionStatus.Succeeded : SkillExecutionStatus.Failed;
        }

        /// <summary>
        /// 先清除上下文及订阅，再停止本次专用执行树。
        /// </summary>
        public void Stop()
        {
            if (runner == null || runner.current != this) return;
            runner.context = null;
            try
            {
                if (tree == null) return;
                tree.OnBehaviorEnd -= OnEnded;
                if (status == SkillExecutionStatus.Running) tree.DisableBehavior(false);
                tree.ExternalBehavior = previousAsset;
            }
            finally
            {
                runner.current = null;
            }
        }
    }
}
