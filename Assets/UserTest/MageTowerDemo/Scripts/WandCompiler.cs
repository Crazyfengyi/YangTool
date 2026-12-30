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
        public bool Valid => error == null;
    }

    /// <summary>
    /// 将逻辑前缀和触发后缀递归解析为有界施法树
    /// </summary>
    public sealed class WandCompiler
    {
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
            result.duration = data.recharge * charge;
            while (reader.Peek() != Rune.Empty)
            {
                reader.cost = 0;
                CastGroup group = reader.Read(0, reader.cursor);
                if (!result.Valid) return result;
                group.delay = (data.interval + reader.cost * data.overhead) * speed;
                result.duration += group.delay;
                result.groups.Add(group);
            }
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
            if (token == Rune.Dual || token == Rune.Repeat)
            {
                cost++;
                group.mask = 1 << cursor++;
                group.first = Read(depth + 1, group.start);
                if (program.Valid && token == Rune.Dual)
                    group.second = Read(depth + 1, group.start);
            }
            else
            {
                while (token >= Rune.Triple && token <= Rune.Ring)
                {
                    Modify(group, token);
                    group.mask |= 1 << cursor++;
                    cost++;
                    token = Peek();
                }
                if (token == Rune.Empty || token > Rune.Meteor)
                    return Fail(group.start, "修饰后需接弹体  触发前需有弹体");
                group.kind = token;
                group.mask |= 1 << cursor++;
                token = Peek();
                if (token >= Rune.Hit && token <= Rune.Timer)
                {
                    cost++;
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
