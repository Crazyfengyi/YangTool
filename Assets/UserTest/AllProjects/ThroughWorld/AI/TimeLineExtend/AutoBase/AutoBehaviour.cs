using System;
using UnityEngine.Playables;

/// <summary>
/// 保存各播放实例的触发状态
/// </summary>
[Serializable]
public class AutoBehaviour : PlayableBehaviour
{
    protected bool isTrigger; // 当前实例是否已触发

    /// <summary>
    /// 在构建播放图时初始化实例状态
    /// </summary>
    public virtual void Init()
    {
        isTrigger = false;
    }
}
