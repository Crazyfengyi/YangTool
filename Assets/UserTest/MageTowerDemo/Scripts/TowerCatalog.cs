using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 法术编号与配置顺序保持一致 新符文追加在末尾
    /// </summary>
    public enum Rune
    {
        Empty, Bolt, Fire, Ice, Storm, Shadow, Poison, Blade, Meteor,
        Triple, Giant, Haste, Power, Pierce, Seek, Ring, Dual, Hit, Death, Timer, Repeat,
        Well, Boomerang, Eye, Snake, Mine, Bat, Crystal, Boulder, Sun, Tornado,
        Orbit, Spiral, Return, Wave, Bounce, Slow, Hover, Split, Growth, Ghost,
        Kill, Distance, Returned, Near, Delay, RandomPair, Chance, Mirror, Alternate, Charge,
        Stop, Gravity, Devour, Rewind, Parasite, Copy, Overload, Recursive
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
            new("重复施法", "0.18 秒后再次施放下一组", "E393FF"),
            new("微型黑洞", "牵引周围敌人  3 秒后坍缩爆炸", "A371FF", 85, 9),
            new("回旋魔刃", "穿过敌群后返回发射点  返程可再次命中", "78E4EB", 31, 14),
            new("虚空魔眼", "悬浮追敌并发射奥术弹  定时触发可替换攻击", "EF82FF", 18, 5),
            new("灵蛇", "连续追击最多七个不同目标", "9CE65F", 29, 19),
            new("奥术地雷", "在发射点布雷  多发向外铺开  敌近引爆", "FF9842", 74, 8),
            new("吸血蝙蝠", "命中后返回发射点  为塔回复 4 点生命", "F3538B", 24, 15),
            new("冰晶", "多发向外铺开  被己方弹体击中后环射冰锥", "89EFFF", 24, 12),
            new("巨型滚石", "碾压路径上的敌人  击杀使滚石增大", "F1B679", 46, 7),
            new("小型太阳", "缓慢漂移  每 0.4 秒灼烧周围敌人", "FFB732", 19, 2),
            new("龙卷风", "吸附并携带周围敌人  周期造成伤害", "6EEEC6", 16, 4),
            new("环绕", "绕释放点旋转  从塔顶释放时环绕法师塔", "67E9E8"),
            new("螺旋", "旋转并向外扩散", "64CCD9"),
            new("回归", "飞至折返点后返回自身发射点", "74FFBA"),
            new("波浪", "沿正弦曲线左右摆动", "82DDFA"),
            new("弹射", "命中后转向其他目标  额外弹射三次", "7CFBC1"),
            new("迟缓", "弹速降至 20%  存在时间变为三倍", "5CE5DF"),
            new("悬停", "飞行一段距离后固定在空中", "6FD4FA"),
            new("分裂", "第一次命中后分出两枚较小的弹体", "56EDBD"),
            new("成长", "沿路增加体积与伤害  最多三倍", "ABE68C"),
            new("幽灵化", "反复穿过敌人  每 0.35 秒可再次命中", "89D9FF"),
            new("击杀触发", "击杀后从母弹施加伤害的位置释放下一组", "FF88A5"),
            new("距离触发", "每飞行 3 米释放下一组", "E795FF"),
            new("返回触发", "回到自身发射点时释放下一组  自带回归", "D493FF"),
            new("接近触发", "周围 3 米内聚集三名敌人时触发一次", "F698EA"),
            new("延迟施法", "等待 1 秒后施放下一组", "CE97FF"),
            new("随机施法", "随机选择后面两个完整组中的一组", "F6AEFF"),
            new("概率施法", "有 50% 概率施放下一组", "D39AFF"),
            new("镜像施法", "向正反两侧同时施放下一组", "DDA3FF"),
            new("交替施法", "每轮交替选择后面两个完整组", "E1A8FF"),
            new("蓄力施法", "跳过两轮  第三轮以五倍伤害释放下一组", "FF93B4"),
            new("时间停止", "冻结己方弹体 2 秒  期间法杖继续发射", "FFDD85"),
            new("万有引力", "弹体聚拢 2 秒  塔施法锁敌  子法术锁触发点", "FFCC72"),
            new("魔法黑洞", "吞噬附近的己方弹体  坍缩时释放累积伤害", "FF88DA", 45, 8),
            new("时光倒流", "场上弹体沿记录路径倒飞并可再次命中", "FFED9C"),
            new("法术寄生", "附着敌人后  从宿主位置触发子法术", "F68B7C", 9, 12),
            new("魔法复制器", "放在独立组后  再执行一次前一组", "FFE485"),
            new("超载", "同时释放本轮剩余组  整轮额外充能 1.6 秒", "FFB253"),
            new("无限递归", "下一组每次有 65% 概率重复  逐次衰减并共享额度", "FFD35B")
        };
        public float interval = .3f, overhead = .08f, recharge = .8f; // 基本间隔与附加时间
        public float[] rates = { 1.55f, 2.4f, 3.1f, 4.3f, 5.7f }; // 每分钟阶段的每秒刷怪数量
        public float[] health = { 21, 17, 65, 24, 45, 160, 1550 }; // 近战 兽类 重甲 弓手 冲锋 精英 首领
        public float[] speeds = { 1.12f, 2.1f, .77f, 1.24f, 1.22f, .96f, .78f }; // 基本移速
        public float duration = 300, towerHealth = 150; // 关卡时长与耐久
        public Mesh[] foes, missiles, effects; // 模型资源

        public RuneData this[Rune rune] => runes[(int)rune];

        /// <summary>
        /// 资源按基础弹体 进阶弹体和传奇弹体排列
        /// </summary>
        public Mesh Missile(Rune rune)
        {
            if (rune <= Rune.Meteor) return missiles[(int)rune - 1];
            if (rune <= Rune.Tornado) return missiles[8 + (int)rune - (int)Rune.Well];
            return missiles[rune == Rune.Devour ? 18 : 19];
        }
    }
}
