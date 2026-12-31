using NUnit.Framework;
using UnityEngine;
using static MageTowerDemo.Rune;

namespace MageTowerDemo.Tests
{
    /// <summary>
    /// 法杖顺序与时间回归
    /// </summary>
    public sealed class WandCompilerTests
    {
        private TowerCatalog catalog; // 测试使用的独立配置

        /// <summary>
        /// 初始化默认数值
        /// </summary>
        [SetUp]
        public void SetUp() => catalog = ScriptableObject.CreateInstance<TowerCatalog>();

        /// <summary>
        /// 释放临时配置
        /// </summary>
        [TearDown]
        public void TearDown() => Object.DestroyImmediate(catalog);

        /// <summary>
        /// 三发移到命中之后只作用于子弹
        /// </summary>
        [Test]
        public void MovingModifierChangesScope()
        {
            var left = WandCompiler.Compile(new[] { Triple, Fire, Hit, Ice, Storm }, catalog);
            var right = WandCompiler.Compile(new[] { Fire, Hit, Triple, Ice, Storm }, catalog);
            Assert.AreEqual(2, left.groups.Count);
            Assert.AreEqual(3, left.groups[0].count);
            Assert.AreEqual(1, left.groups[0].child.count);
            Assert.AreEqual(1, right.groups[0].count);
            Assert.AreEqual(3, right.groups[0].child.count);
            Assert.AreEqual(Storm, right.groups[1].kind);
            Assert.AreEqual(1.56f, left.duration, .001f);
        }

        /// <summary>
        /// 检查前缀双发消费完整子组并保留后续槽位
        /// </summary>
        [Test]
        public void DoubleCastConsumesTwoGroups()
        {
            var plan = WandCompiler.Compile(new[] { Dual, Power, Fire, Hit, Empty, Ice, Repeat, Storm, Bolt }, catalog);
            Assert.IsTrue(plan.Valid);
            Assert.AreEqual(2, plan.groups.Count);
            Assert.AreEqual(Ice, plan.groups[0].first.child.kind);
            Assert.AreEqual(Storm, plan.groups[0].second.first.kind);
            Assert.AreEqual(Bolt, plan.groups[1].kind);
            Assert.AreEqual(6, plan.groups[0].first.mask);
            Assert.AreEqual(3, plan.groups[0].first.triggerSlot);
        }

        /// <summary>
        /// 快照独立于后续编辑
        /// </summary>
        [Test]
        public void NestedCastRetainsCompiledSequence()
        {
            var slots = new[] { Triple, Fire, Hit, Triple, Ice, Death, Storm };
            var group = WandCompiler.Compile(slots, catalog).groups[0];
            slots[6] = Poison;
            Assert.AreEqual(9, group.count * group.child.count);
            Assert.AreEqual(Storm, group.child.child.kind);
        }

        /// <summary>
        /// 进阶触发器可以包裹完整的交替组
        /// </summary>
        [Test]
        public void AdvancedTriggersRespectGrouping()
        {
            var plan = WandCompiler.Compile(new[] { Slow, Orbit, Triple, Sun, Timer, Alternate, Fire, Ice, Storm }, catalog);
            Assert.IsTrue(plan.Valid);
            Assert.AreEqual(2,plan.groups.Count);
            var sun = plan.groups[0];
            Assert.AreEqual(3,sun.count);
            Assert.IsTrue(sun.orbit);
            Assert.AreEqual(.2f,sun.speed,.001f);
            Assert.AreEqual(3,sun.lifetime);
            Assert.AreEqual(Alternate,sun.child.kind);
            Assert.AreEqual(Ice,sun.child.second.kind);
            Assert.AreEqual(Storm,plan.groups[1].kind);
        }

        /// <summary>
        /// 超载组并行耗时采用最长分支 并且只追加一次充能
        /// </summary>
        [Test]
        public void OverloadUsesLongestRemainingGroup()
        {
            var plan = WandCompiler.Compile(new[] { Fire, Overload, Copy, Triple, Power, Ice }, catalog);
            Assert.IsTrue(plan.Valid);
            Assert.AreSame(plan.groups[0],plan.groups[1].first);
            Assert.AreEqual(1,plan.overload);
            Assert.AreEqual(2.4f,plan.recharge,.001f);
            Assert.AreEqual(3.16f,plan.duration,.001f);
        }

        /// <summary>
        /// 每种弹体都能与新增触发器组合
        /// </summary>
        [Test]
        public void ProjectileAndTriggerMatrix()
        {
            Assert.AreEqual((int)Recursive + 1,catalog.runes.Length);
            int count = 0;
            for (Rune rune = Bolt; rune <= Recursive; rune++)
            {
                Assert.IsNotEmpty(catalog[rune].title);
                if (!WandCompiler.IsProjectile(rune)) continue;
                count++;
                foreach (var trigger in new[] { Hit, Death, Timer, Kill, Distance, Returned, Near })
                {
                    var plan = WandCompiler.Compile(new[] { rune, trigger, Mirror, Bolt }, catalog);
                    Assert.IsTrue(plan.Valid);
                    Assert.AreEqual(trigger,plan.groups[0].trigger);
                    Assert.AreEqual(Mirror,plan.groups[0].child.kind);
                }
            }
            Assert.AreEqual(20,count);
        }

        /// <summary>
        /// 拒绝缺失操作数和过深嵌套
        /// </summary>
        [Test]
        public void InvalidProgramsReportSlot()
        {
            foreach (var slots in new[] { new[] { Empty }, new[] { Hit, Fire }, new[] { Triple }, new[] { Ring, Timer, Ring },
                new[] { Dual, Fire }, new[] { Ice, Timer }, new[] { Repeat, Repeat, Repeat, Repeat, Repeat, Bolt },
                new[] { Copy }, new[] { Bolt, Overload }, new[] { Overload, Fire, Overload, Ice },
                new[] { Alternate, Ice }, new[] { RandomPair, Fire }, new[] { Sun, Near }, new[] { Spiral, Delay, Bolt } })
            {
                var plan = WandCompiler.Compile(slots, catalog);
                Assert.IsFalse(plan.Valid);
                Assert.GreaterOrEqual(plan.errorSlot, 0);
            }
        }
    }
}
