using UnityEngine;

namespace JourneyBattle
{
    /// <summary>
    /// 西游牌组中的三种效果
    /// </summary>
    public enum CardKind { Wukong, Seal, Staff }

    /// <summary>
    /// 对战牌面与规则共用的卡牌配置
    /// </summary>
    [CreateAssetMenu(menuName = "西游对战/卡牌")]
    public sealed class CardDefinition : ScriptableObject
    {
        public CardKind kind; // 卡牌类型
        public string title; // 名称
        public int cost; // 消耗灵石
        public int power; // 基础攻击
        public int life; // 生命或耐久
        public GameObject prefab; // 分层卡牌预制体
    }
}
