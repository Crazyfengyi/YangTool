using System;

namespace JourneyBattle
{
    /// <summary>
    /// 双方共用的回合与伤害结算
    /// </summary>
    public static class BattleRules
    {
        /// <summary>
        /// 抽牌时处理疲劳和手牌溢出
        /// </summary>
        public static void Draw(Side side)
        {
            if (side.Deck.Count == 0)
            {
                Hurt(side.Hero, ++side.Fatigue);
                return;
            }
            int top = side.Deck.Count - 1;
            if (side.Hand.Count < BattleState.HandLimit) side.Hand.Add(side.Deck[top]);
            side.Deck.RemoveAt(top);
        }

        /// <summary>
        /// 刷新灵石与攻击次数
        /// </summary>
        internal static void Begin(Side side, int round = 0)
        {
            side.Limit = Math.Min(5 + round, 10);
            side.Mana = side.Limit;
            side.SkillUsed = false;
            side.Hero.Used = false;
            foreach (Fighter unit in side.Board) unit.Used = false;
            Draw(side);
        }

        /// <summary>
        /// 定身在被定身方行动结束时到期
        /// </summary>
        public static void EndTurn(BattleState state)
        {
            if (state.Finished) return;
            foreach (Fighter unit in state.Current.Board) unit.Sealed = false;
            state.Turn++;
            Begin(state.Current, state.Turn / 2);
        }

        /// <summary>
        /// 给出手牌不能使用的原因
        /// </summary>
        public static string Check(BattleState state, Card card)
        {
            if (state.Finished || !state.Current.Hand.Contains(card)) return "无法出牌";
            if (card.Definition.cost > state.Current.Mana) return "灵石不足";
            if (card.Definition.kind == CardKind.Wukong && state.Current.Board.Count >= BattleState.BoardLimit)
                return "战场已满";
            if (card.Definition.kind == CardKind.Seal && !state.Enemy.Board.Exists(unit => !unit.Sealed))
                return "没有可定身的敌方随从";
            return null;
        }

        /// <summary>
        /// 创建当回合无法攻击的随从
        /// </summary>
        private static void Summon(BattleState state, int slot, string name, int power, int life)
        {
            var unit = new Fighter { Id = state.NextId++, Name = name, Attack = power, Health = life, Used = true };
            state.Current.Board.Insert(slot, unit);
        }

        /// <summary>
        /// 扣除灵石并执行入场法术或装备效果
        /// </summary>
        public static bool Play(BattleState state, Card card, int slot)
        {
            if (Check(state, card) != null) return false;
            Side side = state.Current;
            CardDefinition def = card.Definition;
            side.Mana -= def.cost;
            side.Hand.Remove(card);
            switch (def.kind)
            {
                case CardKind.Wukong:
                    slot = Math.Max(0, Math.Min(slot, side.Board.Count));
                    Summon(state, slot, def.title, def.power, def.life);
                    for (int i = 1; i <= 2 && side.Board.Count < BattleState.BoardLimit; i++)
                        Summon(state, slot + i, "分身", 2, 2);
                    break;
                case CardKind.Seal:
                    foreach (Fighter unit in state.Enemy.Board) unit.Sealed = true;
                    break;
                case CardKind.Staff:
                    side.Hero.Attack = def.power;
                    side.Hero.Durability = def.life;
                    break;
            }
            return true;
        }

        /// <summary>
        /// 检查本回合主将技能可用性
        /// </summary>
        public static bool CanSkill(BattleState state)
        {
            Side side = state.Current;
            return !state.Finished && !side.SkillUsed && side.Mana >= 2 &&
                   (state.Turn % 2 == 1 || side.Board.Count < BattleState.BoardLimit);
        }

        /// <summary>
        /// 召唤小猴或获得护甲
        /// </summary>
        public static bool Skill(BattleState state)
        {
            if (!CanSkill(state)) return false;
            Side side = state.Current;
            side.SkillUsed = true;
            side.Mana -= 2;
            if (state.Turn % 2 == 0) Summon(state, side.Board.Count, "小猴", 1, 1);
            else side.Hero.Armor += 2;
            return true;
        }

        /// <summary>
        /// 护甲优先吸收伤害
        /// </summary>
        private static void Hurt(Fighter unit, int damage)
        {
            int absorb = Math.Min(damage, unit.Armor);
            unit.Armor -= absorb;
            unit.Health = Math.Max(0, unit.Health - damage + absorb);
        }

        /// <summary>
        /// 结算同时伤害并移除阵亡随从
        /// </summary>
        public static bool Strike(BattleState state, Fighter from, Fighter to)
        {
            if (state.Finished || !state.Current.Contains(from) || !from.CanAttack || !state.Enemy.Contains(to))
                return false;
            from.Used = true;
            Hurt(to, from.Attack);
            if (!to.Hero) Hurt(from, to.Attack);
            if (from.Hero) from.Attack = --from.Durability == 0 ? 0 : from.Attack + 1;
            if (from.Health == 0) state.Current.Board.Remove(from);
            if (to.Health == 0) state.Enemy.Board.Remove(to);
            return true;
        }
    }
}
