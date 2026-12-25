using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 战术编队独立计时参数 单位为秒
    /// </summary>
    [System.Serializable]
    public sealed class FlightTacticSettings
    {
        [Min(.1f)] public float DefenseDuration = 4; // 防御持续时间
        [Min(.1f)] public float DefenseCooldown = 20; // 防御冷却
        [Min(.1f)] public float AssaultDuration = 5; // 强袭持续时间
        [Min(.1f)] public float AssaultCooldown = 25; // 强袭冷却
        [Min(.1f)] public float EmergencyDuration = 5; // 紧急持续时间
        [Min(.1f)] public float EmergencyCooldown = 45; // 紧急冷却
        [Min(0)] public float SharedCooldown = 8; // 退回巡航后的公共冷却
        [Min(.01f)] public float Transition = .45f; // 编队变阵时间
    }

    /// <summary>
    /// 当前生效的僚机战术
    /// </summary>
    internal enum FlightTactic { Cruise, Defense, Assault, Emergency }

    /// <summary>
    /// 每局独立的战术时钟 只在战斗模拟中推进
    /// </summary>
    internal sealed class FlightTactics
    {
        private readonly FlightTacticSettings settings; // 对局配置
        private float defense; // 防御剩余冷却
        private float assault; // 强袭剩余冷却
        private float emergency; // 紧急剩余冷却

        internal FlightTactic Mode { get; private set; }
        internal float Remaining { get; private set; }
        internal float Duration { get; private set; }
        internal float Range => Mode == FlightTactic.Defense ? 1.2f : 1;
        internal float Recovery => Mode == FlightTactic.Emergency ? 1.5f : 1;
        internal float ShieldRecovery => Mode == FlightTactic.Defense ? 1.5f : Recovery;
        internal bool Attacking => Mode == FlightTactic.Assault;
        internal bool Covering => Mode == FlightTactic.Defense || Mode == FlightTactic.Emergency;

        /// <summary>
        /// 持有本局共享的时间设置
        /// </summary>
        internal FlightTactics(FlightTacticSettings settings) => this.settings = settings;

        /// <summary>
        /// 独立冷却从触发开始 公共冷却从退出战术开始
        /// </summary>
        internal void Tick(float dt, bool surrounded, FlightBoss boss)
        {
            defense -= dt;
            assault -= dt;
            emergency -= dt;
            Remaining = Mathf.Max(0, Remaining - dt);
            if (Mode != FlightTactic.Cruise && (Remaining == 0 || Attacking && !boss.Active))
                Cruise();
            if (Mode != FlightTactic.Cruise || Remaining > 0)
                return;

            if (surrounded && defense <= 0)
            {
                Mode = FlightTactic.Defense;
                Remaining = Duration = settings.DefenseDuration;
                defense = settings.DefenseCooldown;
            }
            else if (boss.Targetable && assault <= 0)
            {
                Mode = FlightTactic.Assault;
                Remaining = Duration = settings.AssaultDuration;
                assault = settings.AssaultCooldown;
            }
        }

        /// <summary>
        /// 首领在本步被击破时立即结束强袭
        /// </summary>
        internal void BossDefeated()
        {
            if (Attacking)
                Cruise();
        }

        /// <summary>
        /// 仅由实际掉血触发 可抢占常规战术但不返还原冷却
        /// </summary>
        internal bool Rescue()
        {
            if (emergency > 0 || Mode == FlightTactic.Emergency)
                return false;
            Mode = FlightTactic.Emergency;
            Remaining = Duration = settings.EmergencyDuration;
            emergency = settings.EmergencyCooldown;
            return true;
        }

        /// <summary>
        /// 退出强化后进入公共冷却
        /// </summary>
        private void Cruise()
        {
            Mode = FlightTactic.Cruise;
            Remaining = Duration = settings.SharedCooldown;
        }
    }
}
