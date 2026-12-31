using static MageTowerDemo.Rune;

namespace MageTowerDemo
{
    /// <summary>
    /// 测试模式中的可编辑示例 按普通编排规则执行
    /// </summary>
    internal static class WandExamples
    {
        internal static readonly (string name, Rune[] slots)[] All = // 示例顺序与组成
        {
            ("太阳系", new[] { Orbit, Triple, Sun, Timer, Fire }),
            ("黑洞核弹", new[] { Giant, Well, Death, Triple, Meteor }),
            ("无人机航母", new[] { Triple, Eye, Timer, Dual, Fire, Storm }),
            ("无限传染", new[] { Split, Poison, Kill, Ring, Split, Poison }),
            ("会下蛋的导弹", new[] { Slow, Seek, Giant, Fire, Timer, Triple, Ice }),
            ("死亡绞肉机", new[] { Orbit, Ring, Ghost, Blade, Hit, Storm }),
            ("烟花大师", new[] { Triple, Spiral, Bolt, Death, Ring, Fire, Death, Ring, Ice }),
            ("雷电列车", new[] { Pierce, Bounce, Snake, Distance, Storm }),
            ("移动雷区", new[] { Ring, Boomerang, Distance, Mine }),
            ("一拳超塔", new[] { Charge, Power, Power, Giant, Giant, Growth, Meteor }),
            ("法术寄生", new[] { Pierce, Ghost, Bolt, Hit, Parasite, Timer, Ring, Fire }),
            ("时空回廊", new[] { Stop, Ring, Ghost, Slow, Bolt, Copy, Gravity, Delay, Rewind })
        };
    }
}
