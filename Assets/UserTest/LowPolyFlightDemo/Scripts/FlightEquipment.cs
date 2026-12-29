using UnityEngine;
using static YangTools.Demos.FlightSkill;

namespace YangTools.Demos
{
    /// <summary>
    /// 战斗节奏及战场补给的基础数值
    /// </summary>
    [System.Serializable]
    public sealed class FlightSortieSettings
    {
        [Min(1)] public float TurboSpeed = 1.8f; // 主动加速倍率
        [Min(.4f)] public float TurboDuration = 1.2f; // 含启动和减速
        [Min(1)] public float RechargeTime = 8; // 单次恢复秒数
        [Min(5)] public float FirstSupply = 15; // 首件道具时间
        [Min(1)] public float SupplyLifetime = 12; // 道具寿命
        [Min(20)] public float BossInterval = 120; // 首领周期
        [Min(10)] public float BossDuration = 60; // 撤退时限
        [Range(5, 16)] public int BossMissiles = 9; // 战舰阶段的敌弹上限
    }

    /// <summary>
    /// 战场补给类型与图标顺序
    /// </summary>
    internal enum FlightSupply { Power, Health, Barrier, Fire, Slow, Bomb, Coins, Double }

    /// <summary>
    /// 单局主动涡轮与限时增益
    /// </summary>
    internal sealed class FlightEquipment
    {
        private readonly FlightProgression skills; // 当前流派
        private readonly FlightSortieSettings rules; // 基础配置
        private float charge; // 已充能秒数
        internal int Charges { get; private set; } = 1;
        internal int Uses { get; private set; }
        internal int Pickups { get; set; }
        internal int Kills { get; set; }
        internal int Dodges { get; set; } // 每枚敌弹只统计首次有效擦身
        internal int Collisions { get; set; } // 两枚敌弹互撞记一次
        internal int Bosses { get; set; }
        internal float FireTime { get; set; }
        internal float SlowTime { get; set; }
        internal float DoubleTime { get; set; }
        internal bool Barrier { get; set; }
        internal int ExtraHealth { get; set; }
        internal int Guns { get; set; }
        internal int Engines { get; set; }
        internal int Medals { get; set; }
        internal int Capacity => skills.Rank(Twin) + 1;
        internal float BoostLeft { get; private set; }
        internal bool Boosting => BoostLeft > 0;
        internal float Thrust => !Boosting ? 0 : Mathf.SmoothStep(0, 1,
            Mathf.Min((rules.TurboDuration - BoostLeft) / .12f, BoostLeft / .25f));
        internal float Multiplier => Mathf.Lerp(1, rules.TurboSpeed, Thrust);
        internal float Cooldown => Mathf.Max(1, (skills.Rank(Recharge) == 0 ? rules.RechargeTime : skills[Recharge]) * Mathf.Pow(.9f, Engines));
        internal float Next => Charges >= Capacity ? 0 : Mathf.Max(0, Cooldown - charge);
        internal float FireRate => (1 + .1f * Guns) * (FireTime > 0 ? 1.5f : 1);
        internal float ScoreRate => (1 + .1f * Medals) * (DoubleTime > 0 ? 2 : 1);

        /// <summary>
        /// 每次出发默认一格充能
        /// </summary>
        internal FlightEquipment(FlightProgression progression, FlightSortieSettings settings)
        {
            skills = progression;
            rules = settings;
        }

        /// <summary>
        /// 激活期间不重复消耗
        /// </summary>
        internal bool StartBoost()
        {
            if (Boosting || Charges == 0)
                return false;
            Uses++;
            Charges--;
            BoostLeft = rules.TurboDuration;
            return true;
        }

        /// <summary>
        /// 单次补充不丢失未满的充能进度
        /// </summary>
        internal void Refill()
        {
            Charges = Mathf.Min(Capacity, Charges + 1);
            if (Charges == Capacity)
                charge = 0;
        }

        /// <summary>
        /// 使用飞行时间推进所有补给与加速计时
        /// </summary>
        internal void Tick(float dt)
        {
            BoostLeft = Mathf.Max(0, BoostLeft - dt);
            FireTime = Mathf.Max(0, FireTime - dt);
            SlowTime = Mathf.Max(0, SlowTime - dt);
            DoubleTime = Mathf.Max(0, DoubleTime - dt);
            if (Charges < Capacity && (charge += dt) >= Cooldown)
            {
                charge -= Cooldown;
                Refill();
            }
        }
    }
}
