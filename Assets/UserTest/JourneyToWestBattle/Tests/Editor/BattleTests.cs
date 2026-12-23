using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace JourneyBattle.Tests
{
    /// <summary>
    /// 使用实际牌组配置验证回合规则
    /// </summary>
    public sealed class BattleTests
    {
        private CardDefinition[] deck; // 牌组配置

        /// <summary>
        /// 加载场景使用的三张卡
        /// </summary>
        [SetUp]
        public void Load()
        {
            deck = new[] { "Wukong", "Seal", "Jingu" }.Select(id =>
                AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/UserTest/JourneyToWestBattle/Cards/" + id + ".asset")).ToArray();
        }

        /// <summary>
        /// 验证起手与第三回合的保底抽牌
        /// </summary>
        [Test]
        public void Opening()
        {
            for (int seed=0;seed<128;seed++)
            {
                var s=new BattleState(deck,seed);
                foreach (var side in s.Sides)
                {
                    Assert.AreEqual(4,side.Hand.Count);
                    Assert.AreEqual(8,side.Deck.Count);
                    Assert.IsTrue(side.Hand.Any(c=>c.Definition.kind==CardKind.Staff));
                }
                for(int i=0;i<6;i++)
                {
                    Assert.AreEqual(5+i/2,s.Current.Mana);
                    if(i>=4) Assert.IsTrue(s.Current.Hand.Any(c=>c.Definition.kind==CardKind.Wukong));
                    BattleRules.EndTurn(s);
                }
            }
        }

        /// <summary>
        /// 验证分身上限与定身到期
        /// </summary>
        [Test]
        public void SummonsAndSeal()
        {
            var s=new BattleState(deck,3);
            Side a=s.Current;
            Assert.IsTrue(BattleRules.Skill(s));
            Assert.IsFalse(BattleRules.Skill(s));
            Assert.IsFalse(a.Board[0].CanAttack);
            var w=new Card(44,deck[0]);
            a.Hand.Add(w);
            Assert.IsFalse(BattleRules.Play(s,w,0));
            a.Mana=7;
            Assert.IsTrue(BattleRules.Play(s,w,0));
            Assert.AreEqual(4,a.Board.Count);
            Assert.AreEqual(2,a.Board[1].Attack);
            BattleRules.EndTurn(s);
            var seal=new Card(45,deck[1]);
            s.Current.Hand.Add(seal);
            Assert.IsTrue(BattleRules.Play(s,seal,0));
            var extra = new Card(46, deck[1]);
            s.Current.Hand.Add(extra);
            s.Current.Mana = 3;
            Assert.IsFalse(BattleRules.Play(s,extra,0));
            Assert.AreEqual(3,s.Current.Mana);
            BattleRules.EndTurn(s);
            Assert.IsTrue(a.Board.All(f=>!f.CanAttack&&f.Sealed));
            a.Mana=7;
            a.Hand.Add(w);
            Assert.IsTrue(BattleRules.Play(s,w,2));
            Assert.IsFalse(a.Board[2].Sealed);
            Assert.AreEqual(7,a.Board.Count);
            a.Mana=7;
            a.Hand.Add(w);
            Assert.IsFalse(BattleRules.Play(s,w,0));
            Assert.AreEqual(7,a.Mana);
            BattleRules.EndTurn(s);
            Assert.IsTrue(a.Board.All(f=>!f.Sealed));
            Assert.IsFalse(a.Board[2].CanAttack);
            BattleRules.EndTurn(s);
            Assert.IsTrue(a.Board.All(f=>f.CanAttack));
        }

        /// <summary>
        /// 只剩一到两个空位时优先保证悟空本体入场
        /// </summary>
        [TestCase(1)]
        [TestCase(2)]
        public void LimitedSlots(int free)
        {
            var s = new BattleState(deck, 13);
            Side side = s.Current;
            for (int i = 0; i < BattleState.BoardLimit - free; i++)
                side.Board.Add(new Fighter { Health = 1, Attack = 1 });
            var card = new Card(50, deck[0]);
            side.Hand.Add(card);
            side.Mana = 7;
            Assert.IsTrue(BattleRules.Play(s, card, 1));
            Assert.AreEqual(BattleState.BoardLimit, side.Board.Count);
            Assert.AreEqual(deck[0].title, side.Board[1].Name);
            Assert.AreEqual(free - 1, side.Board.Count(f => f.Name == "分身"));
        }

        /// <summary>
        /// 验证装备更换和耐久结算
        /// </summary>
        [Test]
        public void Equipment()
        {
            var s=new BattleState(deck,2);
            Fighter a=s.Current.Hero,b=s.Enemy.Hero;
            Assert.IsTrue(BattleRules.Play(s,s.Current.Hand[0],0));
            Assert.IsTrue(BattleRules.Strike(s,a,b));
            Assert.AreEqual(6,a.Attack);
            s.Current.Mana=5;
            var next=new Card(47,deck[2]);
            s.Current.Hand.Add(next);
            Assert.IsTrue(BattleRules.Play(s,next,0));
            Assert.IsFalse(BattleRules.Strike(s,a,b));
            for(int i=0;i<3;i++)
            {
                BattleRules.EndTurn(s);
                Assert.IsTrue(BattleRules.Skill(s));
                BattleRules.EndTurn(s);
                Assert.IsTrue(BattleRules.Strike(s,a,b));
            }
            Assert.AreEqual(13,b.Health);
            Assert.AreEqual(0,a.Durability);
            Assert.AreEqual(0,a.Attack);
        }

        /// <summary>
        /// 验证满手烧牌与疲劳递增
        /// </summary>
        [Test]
        public void Fatigue()
        {
            var a=new BattleState(deck,4).Current;
            for (int i=0;i<10;i++) BattleRules.Draw(a);
            Assert.AreEqual(10,a.Hand.Count);
            Assert.AreEqual(0,a.Deck.Count);
            Assert.AreEqual(27,a.Hero.Health);
        }

        /// <summary>
        /// 验证阵亡随从仍会反击且电脑能够结束整局
        /// </summary>
        [Test]
        public void CombatAndFinish()
        {
            var s=new BattleState(deck,9);
            Fighter f=new Fighter{Health=2,Attack=2};
            Fighter t=new Fighter{Health=1,Attack=2};
            s.Current.Board.Add(f);
            s.Enemy.Board.Add(t);
            Assert.IsTrue(BattleRules.Strike(s,f,t));
            Assert.AreEqual(0,s.Current.Board.Count+s.Enemy.Board.Count);
            for(int seed=0;seed<64;seed++)
            {
                s=new BattleState(deck,seed);
                for(int i=0;i<300&&!s.Finished;i++)
                {
                    Move m=BattleAI.Choose(s);
                    if(m.End) BattleRules.EndTurn(s);
                    else if(m.Skill) Assert.IsTrue(BattleRules.Skill(s));
                    else if(m.Card!=null) Assert.IsTrue(BattleRules.Play(s,m.Card,m.Slot));
                    else Assert.IsTrue(BattleRules.Strike(s,m.Attacker,m.Target));
                }
                Assert.IsTrue(s.Finished);
            }
        }
    }
}
