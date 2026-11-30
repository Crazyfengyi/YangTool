/// <summary>
/// 表示独立技能执行器的运行结果。
/// </summary>
public enum SkillExecutionStatus
{
    Running,
    Succeeded,
    Failed
}

/// <summary>
/// 将一次施法委托给外部执行器，由 Battle 管理会话和冷却。
/// </summary>
public interface ISkillCastExecutor
{
    /// <summary>在扣除资源前确认执行器可用。</summary>
    bool CanBegin();

    /// <summary>绑定本次施法上下文并启动，可以同步完成。</summary>
    bool Begin(SkillContext context);

    /// <summary>读取本次执行的状态。</summary>
    SkillExecutionStatus Status { get; }

    /// <summary>停止执行并释放本次会话绑定。</summary>
    void Stop();
}
