using System.Collections.Generic;
using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 隔离编辑草稿和实战数据
    /// </summary>
    internal sealed class WandEditorPanel
    {
        internal static readonly string[] Tabs = { "攻击", "修饰", "逻辑", "传奇", "配方" }; // 测试库分类
        internal static readonly int[] Offsets = { 0, 18, 35, 50, 58 }; // 各类符文的背包起点
        internal const int Examples = 4; // 示例标签下标
        private MageTowerGameController game; // 当前战场
        internal Rune[] slots; // 编辑槽
        internal readonly List<Rune> bag = new(); // 临时背包
        internal WandProgram preview; // 最近一次编译结果
        internal int page, selected, drag; // 页码与操作位置
        internal Vector2 start; // 按下位置
        internal bool insert; // 是否插入而非交换
        internal int Pages => game.TestMode ? Tabs.Length : Mathf.Max(1, (bag.Count + 17) / 18);

        /// <summary>
        /// 将基础法术和进阶法术按作用分类 保留各自原始编号
        /// </summary>
        internal static void FillLibrary(List<Rune> library)
        {
            Add(Rune.Bolt, Rune.Meteor);
            Add(Rune.Well, Rune.Tornado);
            Add(Rune.Triple, Rune.Ring);
            Add(Rune.Orbit, Rune.Ghost);
            Add(Rune.Dual, Rune.Repeat);
            Add(Rune.Kill, Rune.Charge);
            Add(Rune.Stop, Rune.Recursive);

            void Add(Rune first, Rune last)
            {
                for (Rune rune = first; rune <= last; rune++) library.Add(rune);
            }
        }

        /// <summary>
        /// 复制编辑草稿
        /// </summary>
        internal void Open(MageTowerGameController owner)
        {
            game = owner;
            slots = (Rune[])game.slots.Clone();
            bag.Clear();
            bag.AddRange(game.bag);
            preview = game.Compile(slots);
            selected = game.TestMode ? 12 : bag.Count > 0 ? 11 + bag.Count : 0;
            page = game.TestMode ? 0 : Pages - 1;
            insert = false;
            drag = -1;
        }

        /// <summary>
        /// 映射六列格子
        /// </summary>
        private int Index(Vector2 point)
        {
            int x = Mathf.FloorToInt((point.x - 48) / 164);
            if (x < 0 || x > 5) return -1;
            int row = Mathf.FloorToInt((point.y - 408) / 160);
            if (row >= 0 && row < 2 && row * 6 + x < slots.Length) return row * 6 + x;
            if (game.TestMode)
            {
                if (page == Examples) return -1;
                row = Mathf.FloorToInt((point.y - 1070) / 143);
                int column = Mathf.FloorToInt((point.x - 50) / 196);
                int offset = Offsets[page] + row * 5 + column;
                return row >= 0 && row < 4 && column >= 0 && column < 5 && offset < Offsets[page+1] ? 12 + offset : -1;
            }
            row = Mathf.FloorToInt((point.y - 1090) / 160);
            return row >= 0 && row < 3 ? 12 + page * 18 + row * 6 + x : -1;
        }

        /// <summary>
        /// 读取背包或队列
        /// </summary>
        internal Rune At(int index) => index < 0 ? Rune.Empty : index < 12 ?
            (index < slots.Length ? slots[index] : Rune.Empty) : index - 12 < bag.Count ? bag[index - 12] : Rune.Empty;

        /// <summary>
        /// 处理操作按钮或准备拖动
        /// </summary>
        internal void Press(Vector2 p)
        {
            drag = -1;
            if (p.y > 1700 && p.y < 1860)
            {
                if (p.x < 350) Open(game);
                else if (preview.Valid)
                {
                    game.slots = slots;
                    game.bag.Clear();
                    game.bag.AddRange(bag);
                    game.wand.Equip(preview);
                    game.Switch(ScreenMode.Fight);
                }
                return;
            }
            if (p.y < 150 && p.x > 920) { game.Switch(ScreenMode.Fight); return; }
            if (game.TestMode && HandleLibrary(p)) return;
            if (!game.TestMode && p.y > 957 && p.y < 1088)
            {
                if (p.x > 730) insert = !insert;
                else if (p.x > 330) page = Mathf.Clamp(page + (p.x < 510 ? -1 : 1), 0, Pages - 1);
                return;
            }
            int index = Index(p);
            if (At(index) == Rune.Empty) return;
            drag = selected = index;
            start = p;
        }

        /// <summary>
        /// 在草稿中切换类别或载入配方
        /// </summary>
        private bool HandleLibrary(Vector2 p)
        {
            if (Mathf.Abs(p.y - 366) <= 36)
            {
                if (Mathf.Abs(p.x - 184) < 128)
                {
                    System.Array.Clear(slots, 0, slots.Length);
                    preview = game.Compile(slots);
                    selected = 12 + Offsets[page == Examples ? 0 : page];
                }
                else if (Mathf.Abs(p.x - 896) < 128) insert = !insert;
                return true;
            }
            if (Mathf.Abs(p.y - 1002) <= 51 && p.x >= 50 && p.x < 1030)
            {
                page = (int)((p.x - 50) / 196);
                if (page != Examples) selected = 12 + Offsets[page];
                return true;
            }
            if (page != Examples || p.y < 1070 || p.y >= 1642 || p.x < 50 || p.x >= 1030) return false;
            int index = (int)((p.y - 1070) / 143) * 3 + (int)((p.x - 50) * 3 / 980);
            var sample = WandExamples.All[index].slots;
            System.Array.Clear(slots, 0, slots.Length);
            sample.CopyTo(slots, 0);
            preview = game.Compile(slots);
            selected = 0;
            return true;
        }

        /// <summary>
        /// 处理插入 交换 空位卸下与背包重排
        /// </summary>
        internal void Release(Vector2 p)
        {
            int a = drag, b = Index(p);
            drag = -1;
            if (a < 0 || a == b || Vector2.Distance(start, p) < 18) return;
            Rune src = At(a);
            if (game.TestMode && p.y >= 1070 && p.y < 1642)
            {
                if (a >= 12) return;
                slots[a] = Rune.Empty;
                selected = 12 + bag.IndexOf(src);
                preview = game.Compile(slots);
                return;
            }
            if (b < 0) return;
            Rune dst = At(b);
            if (b >= 12)
            {
                if (a < 12)
                {
                    slots[a] = Rune.Empty;
                    bag.Insert(Mathf.Min(b - 12, bag.Count), src);
                }
                else if (dst != Rune.Empty) (bag[a-12], bag[b-12]) = (dst, src);
                else return;
                selected = Mathf.Min(b, bag.Count + 11);
            }
            else if (insert)
            {
                if (a < 12) slots[a] = Rune.Empty;
                else if (!game.TestMode) bag.RemoveAt(a - 12);
                int end = b;
                while (end < slots.Length && slots[end] != Rune.Empty) end++;
                if (end == slots.Length)
                {
                    int before = System.Array.LastIndexOf(slots, Rune.Empty);
                    if (before >= 0)
                    {
                        for (int i = before; i < b; i++) slots[i] = slots[i + 1];
                    }
                    else
                    {
                        if (!game.TestMode) bag.Add(slots[^1]);
                        for (int i = slots.Length - 1; i > b; i--) slots[i] = slots[i - 1];
                    }
                }
                else for (int i = end; i > b; i--) slots[i] = slots[i - 1];
                slots[b] = src;
                selected = b;
            }
            else
            {
                if (a < 12) slots[a] = dst;
                else if (!game.TestMode)
                {
                    if (dst == Rune.Empty) bag.RemoveAt(a - 12);
                    else bag[a - 12] = dst;
                }
                slots[b] = src;
                selected = b;
            }
            page = Mathf.Min(page, Pages - 1);
            preview = game.Compile(slots);
        }
    }
}
