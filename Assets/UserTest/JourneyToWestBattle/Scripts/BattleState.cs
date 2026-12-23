using System;
using System.Collections.Generic;

namespace JourneyBattle
{
    /// <summary>
    /// 牌库与手牌中的单张卡
    /// </summary>
    public sealed class Card
    {
        public readonly int Id; // 对局内编号
        public readonly CardDefinition Definition; // 静态配置

        /// <summary>
        /// 记录同名卡的独立身份
        /// </summary>
        public Card(int id, CardDefinition definition)
        {
            Id = id;
            Definition = definition;
        }
    }

    /// <summary>
    /// 主将或场上随从的即时属性
    /// </summary>
    public sealed class Fighter
    {
        public int Id; // 对局内编号
        public string Name; // 战场名称
        public int Health; // 当前生命
        public int Attack; // 攻击力
        public int Armor; // 护甲
        public int Durability; // 法宝耐久
        public bool Hero; // 主将
        public bool Used; // 已攻击或刚召唤
        public bool Sealed; // 下个己方回合结束时解除

        public bool CanAttack => Health > 0 && Attack > 0 && !Used && !Sealed;
    }

    /// <summary>
    /// 单方的主将与卡牌区域
    /// </summary>
    public sealed class Side
    {
        public readonly List<Card> Deck = new List<Card>(); // 从末尾抽取
        public readonly List<Card> Hand = new List<Card>(); // 手牌
        public readonly List<Fighter> Board = new List<Fighter>(); // 从左到右
        public Fighter Hero; // 主将
        public int Mana = 5; // 当前灵石
        public int Limit = 5; // 首回合上限
        public int Fatigue; // 累积疲劳
        public bool SkillUsed; // 技能使用状态

        /// <summary>
        /// 判断目标仍在战场
        /// </summary>
        public bool Contains(Fighter unit) => unit == Hero || Board.Contains(unit);
    }

    /// <summary>
    /// 对局状态与起手保护
    /// </summary>
    public sealed class BattleState
    {
        public const int BoardLimit = 7; // 战场容量
        public const int HandLimit = 10; // 手牌上限
        public readonly Side[] Sides = { new Side(), new Side() }; // 花果山与天庭
        public int Turn; // 从零开始的半回合
        public int NextId; // 实体编号

        public Side Current => Sides[Turn % 2];
        public Side Enemy => Sides[1 - Turn % 2];
        public bool Finished => Sides[0].Hero.Health <= 0 || Sides[1].Hero.Health <= 0;
        public int Winner => Sides[0].Hero.Health <= 0 ? Sides[1].Hero.Health <= 0 ? -1 : 1 : 0;

        /// <summary>
        /// 洗牌并保证起手有法宝且第三回合前能抽到悟空
        /// </summary>
        public BattleState(CardDefinition[] definitions, int seed)
        {
            var random = new Random(seed);
            for (int i = 0; i < 2; i++)
            {
                Side side = Sides[i];
                side.Hero = new Fighter { Id = NextId++, Hero = true, Health = 30, Name = i == 0 ? "美猴王" : "玉皇大帝" };
                foreach (CardDefinition def in definitions)
                    for (int copy = 0; copy < 4; copy++)
                        side.Deck.Add(new Card(NextId++, def));

                for (int n = side.Deck.Count - 1; n > 0; n--)
                    Swap(side.Deck, n, random.Next(n + 1));
                int last = side.Deck.Count - 1;
                Swap(side.Deck, last, side.Deck.FindIndex(c => c.Definition.kind == CardKind.Staff));
                int monk = side.Deck.FindLastIndex(c => c.Definition.kind == CardKind.Wukong);
                int thirdDraw = last - (5 + i);
                if (monk < thirdDraw) Swap(side.Deck, monk, thirdDraw);
                for (int n = 0; n < 3 + i; n++) BattleRules.Draw(side);
            }
            BattleRules.Begin(Current);
        }

        /// <summary>
        /// 调换两张牌并保持牌库数量不变
        /// </summary>
        private static void Swap(List<Card> deck, int from, int to)
        {
            Card item = deck[from];
            deck[from] = deck[to];
            deck[to] = item;
        }
    }
}
