using System.Collections.Generic;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 首领额外奖励的稳定编号
    /// </summary>
    internal enum FlightPrize { Repair, Rate, Cooldown, Skill, Hull, Cash, Score }

    /// <summary>
    /// 从可生效的七项奖励中无放回抽取三张
    /// </summary>
    internal static class FlightLoot
    {
        internal static readonly string[] Titles = { "紧急维修", "主炮强化", "涡轮强化", "技能强化", "机身改装", "金币补给", "王牌勋章" }; // 奖励名称
        internal static readonly string[] Details = { "恢复 2 点耐久", "主炮射速 +10%", "冷却时间 -10%", "随机已学技能升一级", "最大耐久 +1", "获得 100 金币", "后续得分 +10%" }; // 奖励说明
        internal static readonly FlightSkill[] Icons = { FlightSkill.Repair, FlightSkill.Rapid, FlightSkill.Recharge, FlightSkill.Perfect, FlightSkill.Hull, FlightSkill.Kill, FlightSkill.Chain }; // 复用图标

        /// <summary>
        /// 只允许升级已学习且仍有成长空间的技能
        /// </summary>
        private static bool Eligible(FlightSkillController run, FlightAbility skill)
        {
            int level = run.Skills.Rank(skill.Id);
            return level > 0 && level < skill.Values.Length;
        }

        /// <summary>
        /// 满耐久及无可升级技能时跳过对应选项
        /// </summary>
        internal static void Draw(FlightPrize[] picks, FlightSkillController run, FlightCatalog data)
        {
            var pool = new List<FlightPrize> { FlightPrize.Rate, FlightPrize.Hull, FlightPrize.Cash, FlightPrize.Score };
            if (run.Gear.Cooldown > 1)
                pool.Add(FlightPrize.Cooldown);
            if (run.Health < run.MaxHealth)
                pool.Add(FlightPrize.Repair);
            if (System.Array.Exists(data.Skills, s => Eligible(run, s)))
                pool.Add(FlightPrize.Skill);
            for (int i = 0; i < picks.Length; i++)
            {
                int k = Random.Range(0, pool.Count);
                picks[i] = pool[k];
                pool.RemoveAt(k);
            }
        }

        /// <summary>
        /// 只向当前飞行实例发放属性 并返回进化分支
        /// </summary>
        internal static int Apply(FlightPrize prize, FlightSkillController run, FlightProfile profile, FlightCatalog data)
        {
            switch (prize)
            {
                case FlightPrize.Repair: run.RepairHull(2); break;
                case FlightPrize.Rate: run.Gear.Guns++; break;
                case FlightPrize.Cooldown: run.Gear.Engines++; break;
                case FlightPrize.Hull: run.Gear.ExtraHealth++; run.RepairHull(1); break;
                case FlightPrize.Cash: profile.Earn(100); break;
                case FlightPrize.Score: run.Gear.Medals++; break;
                case FlightPrize.Skill:
                    var skills = System.Array.FindAll(data.Skills, s => Eligible(run, s));
                    if (skills.Length == 0)
                        break;
                    FlightAbility skill = skills[Random.Range(0, skills.Length)];
                    if (run.Skills.TryGrant(skill, out int branch))
                    {
                        run.Apply(skill.Id, branch);
                        return branch;
                    }
                    break;
            }
            return -1;
        }
    }
}
