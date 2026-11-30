using Cysharp.Threading.Tasks;
using UnityEngine;
using YangTools.Scripts.Core.ResourceManager;
using YooAsset;

/// <summary>
/// 读取技能表中的展示信息和异步加载技能图标。
/// </summary>
public static class ThroughWorldSkillInfo
{
    /// <summary>
    /// 根据技能编号读取包含名称、描述和图标地址的表行。
    /// </summary>
    public static cfg.skill.Skill Get(int skillId)
    {
        var manager = GameTableManager.Instance;
        return manager != null && manager.Tables != null
            ? manager.Tables.TbSkill.GetOrDefault(skillId) : null;
    }

    /// <summary>
    /// 使用 YooAsset 地址加载图标，空地址或加载失败时返回空。
    /// </summary>
    public static async UniTask<Sprite> LoadIconAsync(cfg.skill.Skill skill)
    {
        if (skill == null || string.IsNullOrWhiteSpace(skill.IconAddress)) return null;
        if (!YooAssets.IsInitialized || !YooAssets.TryGetPackage("DefaultPackage", out _))
        {
            Debug.LogWarning($"技能 {skill.Id} 的图标加载失败：YooAsset 默认资源包未初始化");
            return null;
        }

        try
        {
            return await ResourceManager.LoadAssetAsync<Sprite>(skill.IconAddress);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"技能 {skill.Id} 的图标加载失败：{skill.IconAddress}，{exception.Message}");
            return null;
        }
    }

    /// <summary>
    /// 根据技能编号读取并加载对应图标。
    /// </summary>
    public static UniTask<Sprite> LoadIconAsync(int skillId)
    {
        return LoadIconAsync(Get(skillId));
    }
}
