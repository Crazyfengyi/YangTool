using System.Collections.Generic;

namespace MageTowerDemo
{
    /// <summary>
    /// 单次发射或逻辑分支的只读执行快照
    /// </summary>
    public sealed class CastGroup
    {
        public Rune kind, trigger; // 发射主体与后置触发器
        public CastGroup first, second, child; // 前缀操作数与后置子组
        public int start, end, mask, triggerSlot; // 展示范围与直接点亮的插槽
        public float delay; // 本组消耗时间
        public int count = 1, pierce; // 发射数与穿透数
        public float scale = 1, power = 1, speed = 1; // 弹体倍率
        public bool seeking, ring; // 追踪与环射
        public bool orbit, spiral, returning, wave, hover, ghost, growth; // 运动与接触规则
        public int bounce, split; // 弹射与分裂次数
        public float lifetime = 1; // 寿命倍率
    }

    /// <summary>
    /// 一轮法杖程序 预览与实战共用
    /// </summary>
    public sealed class WandProgram
    {
        public readonly List<CastGroup> groups = new(); // 顺序执行的根组
        public int errorSlot = -1; // 首个语法错误所在插槽
        public string error; // 错误提示
        public float duration; // 整轮秒数
        public float recharge; // 轮末充能时间
        public int overload = -1; // 同时施放的起始组
        public bool Valid => error == null;
    }

    /// <summary>
    /// 将逻辑前缀和触发后缀递归解析为有界施法树
    /// </summary>
    public sealed class WandCompiler
    {
        /// <summary>
        /// 判断符文是否单独生成弹体
        /// </summary>
        public static bool IsProjectile(Rune r) => r is >= Rune.Bolt and <= Rune.Meteor
            or >= Rune.Well and <= Rune.Tornado or Rune.Devour or Rune.Parasite;

        /// <summary>
        /// 判断作用于紧随弹体的修饰器
        /// </summary>
        internal static bool IsModifier(Rune r) => r is >= Rune.Triple and <= Rune.Ring or >= Rune.Orbit and <= Rune.Ghost;

        /// <summary>
        /// 判断后置生命周期事件
        /// </summary>
        internal static bool IsTrigger(Rune r) => r is >= Rune.Hit and <= Rune.Timer or >= Rune.Kill and <= Rune.Near;

        /// <summary>
        /// 是否需要读取两个完整子组
        /// </summary>
        internal static bool IsPair(Rune r) => r is Rune.Dual or Rune.RandomPair or Rune.Alternate;

        private readonly WandProgram program = new(); // 当前编译产物
        private readonly Rune[] slots; // 编译期间的输入
        private int cursor, cost; // 读指针与本组开销

        /// <summary>
        /// 保存本次输入
        /// </summary>
        private WandCompiler(Rune[] source)
        {
            slots = source;
        }

        /// <summary>
        /// 仅在编辑与升级时编译
        /// </summary>
        public static WandProgram Compile(Rune[] source, TowerCatalog data, float speed = 1, float charge = 1)
        {
            var reader = new WandCompiler(source);
            var result = reader.program;
            result.recharge = data.recharge * charge;
            float simultaneous = 0;
            while (reader.Peek() != Rune.Empty)
            {
                reader.cost = 0;
                int marker = -1;
                if (reader.Peek() == Rune.Overload)
                {
                    marker = reader.cursor++;
                    if (result.overload >= 0 || reader.Peek() == Rune.Empty)
                    {
                        reader.Fail(marker, "每轮只能超载一次且后面需要法术");
                        return result;
                    }
                    result.overload = result.groups.Count;
                    result.recharge += 1.6f;
                    reader.cost++;
                }
                CastGroup group = reader.Read(0, reader.cursor);
                if (!result.Valid) return result;
                if (marker >= 0)
                {
                    group.start = marker;
                    group.mask |= 1 << marker;
                }
                group.delay = (data.interval + reader.cost * data.overhead) * speed;
                if (result.overload < 0) result.duration += group.delay;
                else simultaneous = System.Math.Max(simultaneous, group.delay);
                result.groups.Add(group);
            }
            result.duration += simultaneous + result.recharge;
            if (result.groups.Count == 0) reader.Fail(0, "请至少装备一个攻击法术");
            return result;
        }

        /// <summary>
        /// 空槽不占用组也不阻断修饰
        /// </summary>
        private Rune Peek()
        {
            while (cursor < slots.Length && slots[cursor] == Rune.Empty) cursor++;
            return cursor < slots.Length ? slots[cursor] : Rune.Empty;
        }

        /// <summary>
        /// 仅读取一个完整操作数 防止触发器吞掉后续独立组
        /// </summary>
        private CastGroup Read(int depth, int owner)
        {
            Rune token = Peek();
            if (depth > 4) return Fail(owner, "嵌套最多四层");
            if (token == Rune.Empty) return Fail(owner, "后面缺少完整的法术组");
            var group = new CastGroup { start = cursor, kind = token };
            if (IsPair(token) || token is Rune.Repeat or Rune.Delay or Rune.Chance or Rune.Mirror or Rune.Charge or Rune.Recursive)
            {
                cost++;
                group.mask = 1 << cursor++;
                group.first = Read(depth + 1, group.start);
                if (program.Valid && IsPair(token))
                    group.second = Read(depth + 1, group.start);
            }
            else if (token is Rune.Stop or Rune.Gravity or Rune.Rewind or Rune.Copy)
            {
                if (token == Rune.Copy)
                {
                    if (depth != 0 || program.groups.Count == 0)
                        return Fail(cursor, "复制器需要放在上一完整组之后");
                    var previous = program.groups[^1];
                    group.first = previous.kind == Rune.Copy ? previous.first : previous;
                }
                group.mask = 1 << cursor++;
            }
            else
            {
                while (IsModifier(token))
                {
                    Modify(group, token);
                    group.mask |= 1 << cursor++;
                    cost++;
                    token = Peek();
                }
                if (!IsProjectile(token))
                    return Fail(group.start, "修饰后需接弹体  触发前需有弹体");
                group.kind = token;
                group.mask |= 1 << cursor++;
                token = Peek();
                if (IsTrigger(token))
                {
                    cost++;
                    if (token == Rune.Returned) group.returning = true;
                    group.trigger = token;
                    group.triggerSlot = cursor++;
                    group.child = Read(depth + 1, group.triggerSlot);
                }
            }
            group.end = cursor - 1;
            while (group.end > group.start && slots[group.end] == Rune.Empty) group.end--;
            return group;
        }

        /// <summary>
        /// 顺序叠加前缀修饰
        /// </summary>
        private static void Modify(CastGroup group, Rune rune)
        {
            switch (rune)
            {
                case Rune.Triple: group.count += 2; break;
                case Rune.Giant: group.scale *= 1.6f; group.power *= 1.4f; break;
                case Rune.Haste: group.speed *= 1.6f; break;
                case Rune.Power: group.power *= 1.8f; break;
                case Rune.Pierce: group.pierce += 3; break;
                case Rune.Seek: group.seeking = true; break;
                case Rune.Ring: group.ring = true; group.count += 7; break;
                case Rune.Orbit: group.orbit = true; break;
                case Rune.Spiral: group.spiral = true; break;
                case Rune.Return: group.returning = true; break;
                case Rune.Wave: group.wave = true; break;
                case Rune.Bounce: group.bounce += 3; break;
                case Rune.Slow: group.speed *= .2f; group.lifetime *= 3; break;
                case Rune.Hover: group.hover = true; break;
                case Rune.Split: group.split++; break;
                case Rune.Growth: group.growth = true; break;
                case Rune.Ghost: group.ghost = true; break;
            }
        }

        /// <summary>
        /// 记录可定位的语法错误
        /// </summary>
        private CastGroup Fail(int slot, string reason)
        {
            program.errorSlot = slot;
            program.error = $"第 {slot + 1} 格  {reason}";
            return null;
        }
    }
}
