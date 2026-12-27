using System;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 局内技能的稳定标识
    /// </summary>
    public enum FlightSkill
    {
        Rapid, // 高速机枪
        Multi, // 多重射击
        Caliber, // 大口径子弹
        Pierce, // 穿甲弹
        Blast, // 爆裂弹
        Rear, // 尾部机枪
        Agile, // 灵活机翼
        Engine, // 极速引擎
        Slow, // 时间减缓
        Decoy, // 幻影分身
        Hull, // 强化机身
        Shield, // 能量护盾
        Repair, // 自动维修
        Guard, // 应急保护
        Pulse, // 电磁脉冲
        Revive, // 死里逃生
        Hunter, // 自动追踪弹
        Salvo, // 多重导弹
        Split, // 分裂导弹
        Jam, // 电磁干扰
        Flare, // 热诱弹
        Convert, // 导弹策反
        Escort, // 机枪僚机
        Laser, // 激光僚机
        Orbit, // 护盾僚机
        Medic, // 维修僚机
        Bomber, // 自爆僚机
        Kill, // 战斗专家
        Evade, // 闪避大师
        Trick, // 借刀杀人
        Chain, // 连续操作
        Risk, // 危险驾驶
        Perfect, // 完美飞行
        Recharge, // 极速冷却
        Twin, // 双重涡轮
        EmpDrone, // 电磁僚机
    }

    /// <summary>
    /// 可供图鉴和战斗共同使用的技能配置
    /// </summary>
    [Serializable]
    public sealed class FlightAbility
    {
        public FlightSkill Id; // 技能标识
        public int Branch; // 流派索引
        public string Title; // 名称
        public string Description; // 效果文案
        public float[] Values; // 每级累计效果
        public Sprite Icon; // 图标

        /// <summary>
        /// 按所选机型说明当前等级的效果 零级表示图鉴中的全部等级
        /// </summary>
        internal string Describe(int rank, FlightAircraft craft)
        {
            if (Id == FlightSkill.Engine && craft.EngineGainPerLevel > 0)
            {
                float gain = craft.EngineGainPerLevel;
                return rank == 0 ? $"每级飞行速度增加{gain:0.##}米/秒" : $"基础飞行速度增加{rank * gain:0.##}米/秒";
            }
            if (rank == 0)
                return Description.Replace("{0}", string.Join("/", Values));
            return string.Format(Description, Values[rank - 1]);
        }
    }

    /// <summary>
    /// 战机外观与初始特性
    /// </summary>
    [Serializable]
    public sealed class FlightAircraft
    {
        public const float SpeedLimit = 15.6f; // 常驻速度上限

        public string Title; // 战机名称
        public string Model; // 机型
        public string Trait; // 专属能力
        public int Cost; // 购买价格
        public Mesh Body; // 机身模型
        public Sprite Preview; // 机库缩略图
        public string Role; // 机型定位
        public Color RoleColor; // 机型标签颜色
        public string Strategy; // 操作思路
        [TextArea] public string Advantage; // 优点
        [TextArea] public string Weakness; // 缺点
        [Range(0, 5)] public int FirstBranch; // 首选流派
        [Range(0, 5)] public int SecondBranch; // 次选流派
        [Range(1, 5)] public int Difficulty; // 操作难度
        [Range(1, SpeedLimit)] public float BaseSpeed = 12; // 基础速度
        [Min(1)] public float TurnSpeed = 220; // 每秒转向角度
        [Min(1)] public int BaseHealth = 3; // 初始耐久
        [Min(.1f)] public float FireRate = 5; // 主炮每秒射击轮数
        [Min(0)] public float EngineGainPerLevel; // 固定引擎增量 零表示使用技能百分比
        public float DodgeBonus; // 躲避加成
        public int ExtraPairs; // 额外成对弹道
        public int Escorts; // 自带机枪僚机

        internal int Lanes => 2 * (1 + ExtraPairs);

        /// <summary>
        /// 计算机型和引擎提供的常驻速度
        /// </summary>
        internal float CruisingSpeed(int rank, float percent)
        {
            float gain = EngineGainPerLevel > 0 ? rank * EngineGainPerLevel : BaseSpeed * percent * .01f;
            return Mathf.Min(SpeedLimit, BaseSpeed + gain);
        }
    }

    /// <summary>
    /// 导弹别追我成长与资源配置
    /// </summary>
    [CreateAssetMenu(menuName = "导弹别追我/成长配置")]
    public sealed class FlightCatalog : ScriptableObject
    {
        public FlightFuelSettings Fuel = new(); // 燃油恢复与补给价格
        public FlightCombatAds CombatAds = new(); // 战斗激励广告
        public FlightSortieSettings Sortie = new(); // 涡轮 道具与首领配置
        public FlightTacticSettings Tactics = new(); // 战术编队计时
        public FlightAircraft[] Aircraft; // 战机
        public FlightAbility[] Skills; // 基础技能
        public FlightAbility[] Evolutions; // 流派进化
        public Mesh[] Drones; // 各类僚机
        public Mesh Ally; // 友方导弹
        public Mesh Bait; // 热诱弹
        public Mesh Ring; // 能量环
        public Mesh Beam; // 激光
        public Mesh Ghost; // 蓝色幻影
        public string[] Branches = { "火力", "闪避", "防御", "反制", "僚机", "高分" }; // 流派名称
        public Color[] Colors; // 流派主色
        [Min(1)] public int FirstCost = 30; // 首次升级经验
        [Min(0)] public int Increment = 15; // 升级经验增量
        [Min(1)] public int EvolutionCost = 3; // 流派进化次数
        [Min(0)] public int SurvivalXp = 2; // 每秒生存经验
        [Min(0)] public int KillXp = 10; // 击毁经验
        [Min(0)] public int ManeuverXp = 20; // 躲避与互撞经验
    }

    /// <summary>
    /// 战斗复活与升级刷新的独立额度和保护时间
    /// </summary>
    [Serializable]
    public sealed class FlightCombatAds
    {
        [Min(0)] public int Revives = 3; // 每局广告复活次数
        [Min(0)] public float Immunity = 3; // 复活无敌秒数
        [Min(0)] public float SafeInterval = 3; // 复活后发射保护秒数
        [Min(0)] public int Refreshes = 1; // 每次升级广告刷新次数
        [Min(1)] public int AdTimeout = 120; // 战斗广告超时秒数
    }
}
