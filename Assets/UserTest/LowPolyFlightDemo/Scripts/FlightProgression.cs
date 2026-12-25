using System.Collections.Generic;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 单局经验与三选一候选池
    /// </summary>
    internal sealed class FlightProgression
    {
        private readonly FlightCatalog catalog; // 成长配置
        private readonly int[] ranks; // 技能等级
        private readonly List<FlightAbility> available = new(); // 未满级候选
        private readonly List<FlightAbility> previous = new(); // 上一组卡片
        internal readonly List<FlightAbility> Choices = new(3); // 当前卡片
        internal readonly int[] Counts = new int[6]; // 流派进度

        internal int Level { get; private set; } = 1;
        internal int Experience { get; private set; }
        internal int Cost => catalog.FirstCost + (Level - 1) * catalog.Increment;
        internal bool Ready => !Maxed && Experience >= Cost;
        internal bool Maxed { get; private set; }
        internal int RefreshesUsed { get; private set; }
        internal int RefreshesLeft => Mathf.Max(0, catalog.CombatAds.Refreshes - RefreshesUsed);
        internal bool CanRefresh => Ready && RefreshesLeft > 0 && HasAlternative;
        private bool HasAlternative { get; set; }

        /// <summary>
        /// 查询技能等级
        /// </summary>
        internal int Rank(FlightSkill id) => ranks[(int)id];
        /// <summary>
        /// 查询进化状态
        /// </summary>
        internal bool Evolved(int branch) => Counts[branch] >= catalog.EvolutionCost;

        /// <summary>
        /// 建立新一局的空等级表
        /// </summary>
        internal FlightProgression(FlightCatalog data)
        {
            catalog = data;
            ranks = new int[data.Skills.Length];
        }

        /// <summary>
        /// 读取已学习技能的实际效果
        /// </summary>
        internal float this[FlightSkill id] => Rank(id) == 0 ? 0 : catalog.Skills[(int)id].Values[Rank(id) - 1];

        /// <summary>
        /// 累计经验并保留越级部分
        /// </summary>
        internal void Gain(int amount)
        {
            if (!Maxed)
                Experience += amount;
        }

        /// <summary>
        /// 多重与分裂导弹依赖已获得的自动追踪弹
        /// </summary>
        internal bool NeedsHunter(FlightSkill id) => (id == FlightSkill.Salvo || id == FlightSkill.Split)
            && Rank(FlightSkill.Hunter) == 0;

        /// <summary>
        /// 排除满级和缺少前置能力的技能
        /// </summary>
        private bool Eligible(FlightAbility skill)
        {
            return !NeedsHunter(skill.Id) && Rank(skill.Id) < skill.Values.Length;
        }

        /// <summary>
        /// 优先抽取已投入但未进化的流派 从完整候选池判断下一次能否刷新
        /// </summary>
        internal void Draw(bool refresh)
        {
            if (!Ready || refresh && !CanRefresh)
                return;

            previous.Clear();
            if (refresh)
                previous.AddRange(Choices);
            RefreshesUsed = refresh ? RefreshesUsed + 1 : 0;
            Choices.Clear();
            available.Clear();
            foreach (FlightAbility skill in catalog.Skills)
                if (Eligible(skill) && !previous.Contains(skill))
                    available.Add(skill);

            while (available.Count > 0 && Choices.Count < 3)
            {
                int index = Random.Range(0, available.Count);
                if (Choices.Count == 0)
                {
                    int seen = 0;
                    for (int i = 0; i < available.Count; i++)
                    {
                        int branch = available[i].Branch;
                        if (Counts[branch] > 0 && !Evolved(branch) && Random.Range(0, ++seen) == 0)
                            index = i;
                    }
                }
                Choices.Add(available[index]);
                available.RemoveAt(index);
            }
            foreach (FlightAbility skill in previous)
                if (Choices.Count < 3)
                    Choices.Add(skill);
            // 多次刷新时上轮未保留的卡片可再次进入候选池
            HasAlternative = System.Array.Exists(catalog.Skills, skill => Eligible(skill) && !Choices.Contains(skill));
        }

        /// <summary>
        /// 扣除本级经验并返回刚解锁的进化索引
        /// </summary>
        internal int Learn(FlightAbility skill)
        {
            Experience -= Cost;
            Level++;
            Choices.Clear();
            return GrantRank(skill);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 调试授予一级技能并保留当前经验和升级门槛
        /// </summary>
        internal bool TryGrant(FlightAbility skill, out int evolution)
        {
            evolution = -1;
            if (!Eligible(skill))
                return false;
            evolution = GrantRank(skill);
            return true;
        }
#endif

        /// <summary>
        /// 同步技能等级与流派进度并仅在首次达到门槛时返回进化索引
        /// </summary>
        private int GrantRank(FlightAbility skill)
        {
            ranks[(int)skill.Id]++;
            Counts[skill.Branch]++;
            Maxed = !System.Array.Exists(catalog.Skills, Eligible);
            return Counts[skill.Branch] == catalog.EvolutionCost ? skill.Branch : -1;
        }
    }
}
