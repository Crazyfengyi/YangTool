using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 队列符文 前八项为可发射的基础法术
    /// </summary>
    public enum Rune
    {
        Empty, Bolt, Fire, Ice, Storm, Shadow, Poison, Blade, Meteor,
        Triple, Giant, Haste, Power, Pierce, Seek, Ring, Dual, Hit, Death, Timer, Repeat
    }

    /// <summary>
    /// 法术面板与弹体共用的定义
    /// </summary>
    [System.Serializable]
    public class RuneData
    {
        public string title, detail; // 名称与说明
        public Color color; // 法术代表色
        public float damage, speed; // 基础伤害与飞行速度

        /// <summary>
        /// 初始化默认词条
        /// </summary>
        public RuneData(string name, string description, string hex, float power = 0, float velocity = 0)
        {
            title = name;
            detail = description;
            ColorUtility.TryParseHtmlString("#" + hex, out color);
            damage = power;
            speed = velocity;
        }
    }

    /// <summary>
    /// 法师塔单局参数与资源
    /// </summary>
    [CreateAssetMenu(menuName = "Mage Tower/Catalog")]
    public sealed class TowerCatalog : ScriptableObject
    {
        public RuneData[] runes = {
            new("空位", "拖入符文来装备", "9389A5"),
            new("奥术弹", "快速射击  弹道笔直", "D2A3FF", 26, 24),
            new("火球", "爆炸并点燃周围敌人  可引爆毒素和冻结", "FF7544", 34, 12),
            new("冰锥", "减速两秒  叠加三次冻结", "6DEAFF", 24, 18),
            new("雷电球", "连锁两次  减速目标增加两次跳跃", "FFE76A", 28, 16),
            new("暗影弹", "贯穿四名敌人", "CA80FF", 52, 13),
            new("毒液弹", "留下持续三秒的毒池", "A1F65F", 22, 12),
            new("风刃", "宽幅切割  将燃烧扩散给周围敌人", "6BF6BD", 32, 17),
            new("陨石", "抛向目标  落地造成大范围伤害", "FF9B56", 76, 13),
            new("三发", "下一种弹体增加两枚  扇形发射", "FFC963"),
            new("巨大化", "体积乘以 1.6  伤害提高 40%", "F9BF71"),
            new("加速", "飞行速度提高 60%", "F9BF71"),
            new("强化", "下一种弹体伤害提高 80%", "F9BF71"),
            new("穿透", "额外穿透三个敌人", "F9BF71"),
            new("追踪", "飞行中自动转向附近敌人", "F9BF71"),
            new("环形", "向四周等分发射  额外增加七枚", "F9BF71"),
            new("双重施法", "后面两个完整法术组同时发射", "DF9BFF"),
            new("命中触发", "弹体命中时从命中点释放下一组", "E393FF"),
            new("消亡触发", "弹体结束时从消失点释放下一组", "E393FF"),
            new("定时触发", "飞行中每 0.25 秒释放下一组", "E393FF"),
            new("重复施法", "0.18 秒后再次施放下一组", "E393FF")
        };
        public float interval = .3f, overhead = .08f, recharge = .8f; // 基本间隔与附加时间
        public float[] rates = { 1.55f, 2.4f, 3.1f, 4.3f, 5.7f }; // 每分钟阶段的每秒刷怪数量
        public float[] health = { 21, 17, 65, 24, 45, 160, 1550 }; // 近战 兽类 重甲 弓手 冲锋 精英 首领
        public float[] speeds = { 1.12f, 2.1f, .77f, 1.24f, 1.22f, .96f, .78f }; // 基本移速
        public float duration = 300, towerHealth = 150; // 关卡时长与耐久
        public Mesh[] foes, missiles, effects; // 模型资源

        public RuneData this[Rune rune] => runes[(int)rune];
    }
}
