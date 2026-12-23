namespace JourneyBattle
{
    /// <summary>
    /// 电脑每次只决定一个合法动作
    /// </summary>
    public struct Move
    {
        public Card Card; // 要打出的手牌
        public Fighter Attacker; // 攻击者
        public Fighter Target; // 目标
        public bool Skill; // 使用主将技能
        public int Slot; // 插入位置
        public bool End => Card == null && Attacker == null && !Skill;
    }

    /// <summary>
    /// 根据明牌伤害与场面威胁选择天庭行动
    /// </summary>
    public static class BattleAI
    {
        /// <summary>
        /// 计算直接斩杀与防守收益
        /// </summary>
        public static Move Choose(BattleState state)
        {
            if (state.Finished) return default;
            Side me = state.Current;
            Side foe = state.Enemy;
            Card staff = null, seal = null, summon = null;
            foreach (Card card in me.Hand)
            {
                if (BattleRules.Check(state, card) != null) continue;
                switch (card.Definition.kind)
                {
                    case CardKind.Staff: staff = card; break;
                    case CardKind.Wukong: summon = card; break;
                    case CardKind.Seal: seal = card; break;
                }
            }
            int hit = me.Hero.CanAttack ? me.Hero.Attack : 0;
            Fighter ready = me.Hero.CanAttack ? me.Hero : null;
            foreach (Fighter unit in me.Board)
            {
                if (!unit.CanAttack) continue;
                hit += unit.Attack;
                ready = unit;
            }
            int life = foe.Hero.Health + foe.Hero.Armor;
            if (hit >= life) return new Move { Attacker = ready, Target = foe.Hero };
            bool equip = staff != null && !me.Hero.Used && me.Hero.Durability == 0;
            if (equip && hit + staff.Definition.power >= life) return new Move { Card = staff };

            Fighter danger = null;
            int threat = 0;
            foreach (Fighter unit in foe.Board)
            {
                if (unit.Sealed) continue;
                threat += unit.Attack;
                if (danger == null || unit.Attack > danger.Attack) danger = unit;
            }
            if (danger != null && danger.Attack >= 2)
            {
                Fighter trade = null;
                foreach (Fighter unit in me.Board)
                    if (unit.CanAttack && unit.Attack >= danger.Health && (trade == null || unit.Attack < trade.Attack))
                        trade = unit;
                if (trade != null) return new Move { Attacker = trade, Target = danger };
                if (me.Hero.CanAttack && me.Hero.Attack >= danger.Health && me.Hero.Health + me.Hero.Armor > danger.Attack + 4)
                    return new Move { Attacker = me.Hero, Target = danger };
            }
            if (seal != null && threat >= 5 && (threat + foe.Hero.Attack >= me.Hero.Health + me.Hero.Armor || summon == null || me.Mana >= 10))
                return new Move { Card = seal };
            if (summon != null) return new Move { Card = summon, Slot = me.Board.Count };
            if (equip) return new Move { Card = staff };
            if (ready != null) return new Move { Attacker = ready, Target = foe.Hero };
            if (seal != null && threat >= 3) return new Move { Card = seal };
            return new Move { Skill = BattleRules.CanSkill(state) };
        }
    }
}
