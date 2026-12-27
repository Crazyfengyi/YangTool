using UnityEngine;
using static YangTools.Demos.FlightSkill;

namespace YangTools.Demos
{
    /// <summary>
    /// 管理单局战机属性与生效中的技能
    /// </summary>
    internal sealed class FlightSkillController
    {
        private const float DodgeSpeedMultiplier = 1.3f; // 所有战机自带的闪避加速倍率
        private const float DodgeSpeedDuration = 2f; // 成功闪避后重新计时

        private readonly float protection; // 基础无敌秒数
        private float shieldTime; // 护盾回复进度
        private float repairTime; // 自动维修进度
        private float medicTime; // 维修僚机进度
        private float slowCooldown; // 减速冷却
        private float slowTime; // 敌弹减速剩余时间
        private float dashTime; // 加速剩余时间
        private float unhurt; // 连续无伤时长
        private float chainTime; // 连击窗口
        private int dodges; // 连续躲避次数
        private bool revived; // 已用复活
        internal readonly FlightAircraft Aircraft; // 机型能力
        internal readonly FlightProgression Skills; // 本局成长
        internal readonly FlightTactics Tactics; // 战术编队状态
        internal readonly FlightEquipment Gear; // 加速与战场强化

        internal int Health { get; private set; }
        internal int RevivesLeft { get; private set; }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal bool HealthLocked { get; private set; }
        internal bool TestRun { get; private set; }
#endif
        internal int MaxHealth => Aircraft.BaseHealth + (int)Skills[Hull] + Gear.ExtraHealth;
        internal float Immunity { get; private set; }
        internal float DodgeTimeLeft => Mathf.Max(0, dashTime);
        internal float Phantom { get; private set; }
        internal bool Protected => Immunity > 0 || Phantom > 0;
        internal bool Armored { get; private set; }
        internal float Fever { get; private set; }
        internal int Combo { get; private set; }
        internal float EnemySpeed => slowTime > 0 || Gear.SlowTime > 0 ? .5f : 1;
        internal float Speed => Mathf.Min(30, Aircraft.CruisingSpeed(Skills.Rank(Engine), Skills[Engine])
            * Mathf.Max(dashTime > 0 ? DodgeSpeedMultiplier : 1, Gear.Multiplier));
        internal float Turning => Aircraft.TurnSpeed * (1 + Skills[Agile] * .01f) * (1 + Gear.Thrust * .2f);
        internal float FireRate => Aircraft.FireRate * (1 + Skills[Rapid] * .01f) * Gear.FireRate;

        /// <summary>
        /// 每局从机型基础值开始计算
        /// </summary>
        internal FlightSkillController(FlightCatalog catalog, FlightAircraft aircraft, float invincible)
        {
            Aircraft = aircraft;
            Skills = new FlightProgression(catalog);
            Tactics = new FlightTactics(catalog.Tactics);
            Gear = new FlightEquipment(Skills, catalog.Sortie);
            Health = MaxHealth;
            RevivesLeft = catalog.CombatAds.Revives;
            protection = invincible;
        }

        /// <summary>
        /// 广告复活仅恢复当前耐久和保护 不重置死里逃生与技能冷却
        /// </summary>
        internal bool ReviveFromAd(float seconds)
        {
            if (Health != 0 || RevivesLeft <= 0)
                return false;
            RevivesLeft--;
            Health = MaxHealth;
            Immunity = seconds;
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 锁血 授予技能和召唤首领共用测试局标记
        /// </summary>
        internal void MarkTestRun() => TestRun = true;

        /// <summary>
        /// 本局一旦开启锁血便不再参与历史成绩结算
        /// </summary>
        internal void ToggleHealthLock()
        {
            HealthLocked = !HealthLocked;
            MarkTestRun();
        }

        /// <summary>
        /// 逐级应用调试技能以保留首次护盾和强化机身等即时效果
        /// </summary>
        internal int GrantSkill(FlightAbility skill, bool maximize)
        {
            int granted = 0;
            while (Skills.TryGrant(skill, out int evolution))
            {
                MarkTestRun();
                Apply(skill.Id, evolution);
                granted++;
                if (!maximize)
                    break;
            }
            return granted;
        }
#endif

        /// <summary>
        /// 获得即时耐久与初次护盾
        /// </summary>
        internal void Apply(FlightSkill skill, int evolution)
        {
            if (skill == Twin)
                Gear.Refill();
            if (skill == Hull)
                Health++;
            if (skill == Shield && Skills.Rank(Shield) == 1 || evolution == 2 && Skills.Rank(Shield) == 0)
                Armored = true;
        }

        /// <summary>
        /// 主动加速仅在成功消耗充能时给予启动保护
        /// </summary>
        internal void Boost()
        {
            if (Gear.StartBoost())
                Immunity = Mathf.Max(Immunity, .25f);
        }

        /// <summary>
        /// 战场维修不可超过强化后的上限
        /// </summary>
        internal void RepairHull(int amount) => Health = Mathf.Min(MaxHealth, Health + amount);

        /// <summary>
        /// 更新冷却 护盾 无伤与恢复
        /// </summary>
        internal void Advance(float dt, bool danger)
        {
            Immunity = Mathf.Max(0, Immunity - dt);
            Phantom = Mathf.Max(0, Phantom - dt);
            Fever = Mathf.Max(0, Fever - dt);
            unhurt += dt;
            dashTime -= dt;
            chainTime -= dt;
            if (chainTime <= 0)
                Combo = 0;

            slowTime -= dt;
            slowCooldown -= dt;
            if (danger && Skills[Slow] > 0 && slowCooldown <= 0)
            {
                slowCooldown = Skills[Slow];
                slowTime = 1.5f;
            }

            float interval = Skills[Shield];
            if (interval == 0 && Skills.Evolved(2))
                interval = 15;
            if (!Armored && interval > 0 && (shieldTime += dt) >= interval)
            {
                Armored = true;
                shieldTime = 0;
            }
            Heal(ref repairTime, Skills[Repair], dt);
            Heal(ref medicTime, Skills[Medic], dt * Tactics.Recovery);
        }

        /// <summary>
        /// 不同维修来源分别累计时间
        /// </summary>
        private void Heal(ref float time, float period, float dt)
        {
            if (period <= 0 || (time += dt) < period)
                return;
            time -= period;
            Health = Mathf.Min(MaxHealth, Health + 1);
        }

        /// <summary>
        /// 先消耗护盾再结算耐久与复活
        /// </summary>
        internal void Damage(FlightSquadron squadron, Vector3 position)
        {
            if (Protected)
                return;
            if (Gear.Barrier)
            {
                Gear.Barrier = false;
                return;
            }
            if (Armored)
            {
                Armored = false;
                shieldTime = 0;
                if (Skills.Evolved(2))
                    squadron.PulseAt(position, 0, true);
                return;
            }
            int previous = Health;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Health -= HealthLocked ? 0 : 1;
#else
            Health--;
#endif
            if (previous > 1 && Health == 1 && Skills.Evolved(4) && Tactics.Rescue())
            {
                // 维修进度按已走过的秒数保存 只缩短尚未走完的一半
                float remaining = Skills[Medic] - medicTime;
                if (remaining > 0)
                    medicTime += remaining * .5f;
            }
            unhurt = 0;
            dodges = 0;
            Immunity = protection + Skills[Guard];
            if (Skills[Pulse] > 0)
                squadron.PulseAt(position, Skills[Pulse], false);
            if (Health <= 0 && !revived && Skills[Revive] > 0)
            {
                revived = true;
                Health = Mathf.Min(MaxHealth, 2);
                Immunity = 3;
            }
        }

        /// <summary>
        /// 刷新战机自带的加速 仅触发幻影穿梭时补充涡轮
        /// </summary>
        private void OnDodge()
        {
            dashTime = DodgeSpeedDuration;
            if (Skills.Evolved(1) && ++dodges >= 3)
            {
                Phantom = 3;
                Gear.Refill();
                dodges = 0;
            }
        }

        /// <summary>
        /// 同类百分比相加后依次计算连击与独立倍率
        /// </summary>
        internal int Reward(FlightScoreKind kind, int points)
        {
            float bonus = Mathf.Min(10, Mathf.FloorToInt(unhurt / 10)) * Skills[Perfect] * .01f;
            if (kind == FlightScoreKind.Dodge)
            {
                OnDodge();
                bonus += Aircraft.DodgeBonus + Skills[Evade] * .01f;
            }
            if (kind == FlightScoreKind.Intercept)
                bonus += Skills[Kill] * .01f;

            if (Fever <= 0)
            {
                Combo++;
                chainTime = 3;
                bonus += Mathf.Min(1, (Combo - 1) * Skills[Chain] * .01f);
                if (Skills.Evolved(5) && Combo >= 10)
                {
                    Fever = 8;
                    Combo = 0;
                }
            }
            float result = points * (1 + bonus);
            if (kind == FlightScoreKind.Collision && Skills[Trick] > 0)
                result *= Skills[Trick];
            if (Health == 1 && Skills[Risk] > 0)
                result *= Skills[Risk];
            return Mathf.RoundToInt(result * (Fever > 0 ? 3 : 1) * Gear.ScoreRate);
        }
    }
}
