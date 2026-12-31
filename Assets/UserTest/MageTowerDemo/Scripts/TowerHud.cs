using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MageTowerDemo
{
    /// <summary>
    /// 竖屏法杖面板和战斗仪表 采用统一的设计坐标
    /// </summary>
    public sealed partial class TowerHud : MonoBehaviour
    {
        private static readonly Color Ink = Hex("100F1E"), Panel = Hex("221C34"), Edge = Hex("51405F"), Gold = Hex("F6CC82"),
            Ivory = Hex("FFF1D6"), Lilac = Hex("BF9AFF"), Muted = Hex("AB9DBD"), Aqua = Hex("5FF1D6"), Red = Hex("FF6860"); // 画板配色
        [SerializeField] private TextMeshProUGUI label; // 居中文字预制体
        [SerializeField] private RectTransform layout; // 设计区域
        [SerializeField] private CanvasRenderer plate; // 矢量图形层
        private readonly List<TextMeshProUGUI> labels = new(); // 文本池
        private readonly VertexHelper vertices = new(); // 图元缓冲
        private MageTowerGameController game; // 当前战场
        private Mesh mesh; // 面板几何
        private int used; // 文本索引
        private float refresh; // 刷新时刻
        private Vector2 cursor; // 指针位置
        private bool pressed; // 是否正在拖动

        /// <summary>
        /// 创建面板缓冲
        /// </summary>
        internal void Setup(MageTowerGameController owner)
        {
            game = owner;
            mesh = new Mesh { name = "Arcane HUD" };
            mesh.MarkDynamic();
            plate.SetMaterial(Graphic.defaultGraphicMaterial, Texture2D.whiteTexture);
        }

        /// <summary>
        /// 释放运行时图形资源
        /// </summary>
        private void OnDestroy()
        {
            vertices.Dispose();
            if (mesh) Destroy(mesh);
        }

        /// <summary>
        /// 屏幕坐标转换为左上角原点
        /// </summary>
        internal Vector2 Project(Vector2 pixel)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layout, pixel, null, out var p);
            return new Vector2(540 + p.x, 960 - p.y);
        }

        /// <summary>
        /// 强制下帧刷新
        /// </summary>
        internal void Invalidate() => refresh = 0;

        /// <summary>
        /// 更新界面层
        /// </summary>
        internal void Refresh(Vector2 pointer, bool held)
        {
            if (Time.unscaledTime < refresh && !held && !pressed) return;
            cursor = pointer;
            pressed = held;
            refresh = Time.unscaledTime + .05f;
            used = 0;
            vertices.Clear();
            if (game.mode == ScreenMode.Fight) Fight();
            else
            {
                Box(540,960,5000,5000,new Color(.025f,.02f,.06f,.82f));
                if (game.mode == ScreenMode.Edit) Edit();
                else if (game.mode == ScreenMode.Choice) Choice();
                else Result();
            }
            for (int i = used; i < labels.Count; i++) labels[i].gameObject.SetActive(false);
            vertices.FillMesh(mesh);
            plate.SetMesh(mesh);
        }

        #region 对局面板

        /// <summary>
        /// 顶部生命 时间 等级与底部法杖
        /// </summary>
        private void Fight()
        {
            Box(540,54,1080,234,Alpha(Ink,.93f));
            Line(0,171,1080,171,3,Edge);
            Diamond(74,89,45,Gold);
            Diamond(74,89,39,Panel);
            if (game.TestMode)
            {
                Icon(Rune.Ring,74,89,.75f,Aqua);
                Text("无敌  ·  无限刷怪",317,65,36,Aqua,344);
                Text($"场上敌人  {game.army.live.Count}",317,121,27,Muted,344);
            }
            else
            {
                Text(game.level.ToString(),74,88,40,Gold,80);
                Bar(317,69,344,29,game.hp / game.maxHp,Red);
                Text($"{Mathf.CeilToInt(game.hp)} / {game.maxHp:0}",317,68,25,Ivory);
                Bar(317,121,344,10,(float)game.xp / game.Required,Aqua);
            }
            Text($"{(int)game.elapsed / 60:00}:{(int)game.elapsed % 60:00}",627,82,56,Ivory);
            Icon(Rune.Shadow,786,83,.74f,Muted);
            Text($"{game.kills}",864,83,34,Ivory,126);
            Frame(989,86,104,99,Panel,Edge);
            Box(978,86,10,38,Gold);
            Box(1000,86,10,38,Gold);
            if (game.army.boss)
            {
                Frame(540,237,764,108,Ink,Edge);
                Text("深渊骸骨领主",540,225,33,Ivory);
                Bar(540,268,690,15,game.army.boss.hp / game.army.boss.maxHp,Red);
            }
            if (game.armor > 0) Text(game.shield <= 0 ? "护盾就绪" : $"护盾 {game.shield:0.0}",90,218,25,Aqua,140);
            if (game.tower.dragging)
            {
                var o = game.tower.origin;
                var p = o + game.tower.stick;
                Circle(o.x,o.y,108,6,Alpha(Ivory,.5f));
                Diamond(p.x,p.y,37,Alpha(Gold,.85f));
            }
            if (game.flash > .32f) Box(540,960,1080,1920,Alpha(Red,.13f));
            int shift = game.slots.Length > 6 ? 144 : 0;
            float top = 1510 - shift;
            Box(540,top + 310,1080,620,Alpha(Ink,.965f));
            Line(0,top,1080,top,3,Edge);
            Header(game.TestMode ? "测 试 模 式" : "法 杖 序 列",top + 41);
            if (game.wand.FrozenSeconds > 0)
            {
                Box(149,top + 41,220,38,Ink);
                Text($"时停 {game.wand.FrozenSeconds:0.0} 秒",149,top + 41,27,Aqua,205);
            }
            int step = game.wand.ChargeStep;
            if (step > 0)
            {
                Box(931,top + 41,220,38,Ink);
                Text(step == 3 ? "五倍释放" : $"蓄力 {step} / 3",931,top + 41,27,Gold,205);
            }
            for (int i = 0; i < game.slots.Length; i++)
                Slot(game.slots[i],130 + i % 6 * 164,top + 151 + 144 * (i / 6),game.wand.light[i] > game.elapsed);
            Bar(540,1755,952,8,game.wand.Progress,Lilac);
            Button(540,1840,564,98,"编辑法杖",true);
            Text($"{game.wand.program.duration:0.00} 秒",136,1840,28,Muted,210);
            Text(game.mobile ? "浮空移动" : "驻守",944,1840,28,game.mobile ? Aqua : Muted,210);
        }

        /// <summary>
        /// 法杖编排页与实时分组
        /// </summary>
        private void Edit()
        {
            var e = game.editor;
            Frame(540,960,1040,1840,Ink,Edge);
            Header(game.TestMode ? "测试模式 · 法杖编程" : "法 杖 编 程",112);
            Text("×",973,105,59,Muted);
            var program = e.preview;
            Frame(540,248,934,152,Panel,Edge);
            if (program.Valid)
            {
                var parts = new List<string>();
                foreach (var group in program.groups) parts.Add(Describe(group));
                string formula = string.Join(" / ",parts);
                if (formula.Length > 47)
                {
                    int middle = formula.Length / 2;
                    Text(formula.Substring(0,middle),540,199,25,Ivory,898);
                    Text(formula.Substring(middle),540,236,25,Ivory,898);
                }
                else Text(formula,540,219,31,Ivory,898);
                Text($"共 {parts.Count} 组    ·    每轮 {program.duration:0.00} 秒",540,284,26,Lilac);
            }
            else Text(program.error,540,244,32,Red);
            Text($"施法顺序      {e.slots.Length} / 12",540,366,29,Gold);
            int index = 0;
            foreach (var group in program.groups)
            {
                Color color = index++ % 2 == 0 ? Lilac : Aqua;
                for (int j = group.start; j <= group.end; j++)
                {
                    int x = 130 + j % 6 * 164, y = 404 + j / 6 * 160;
                    Line(x - 74,y,x + 74,y,4,color);
                    if (j == group.start) Diamond(x-72,y,7,color);
                    if (j == group.end) Diamond(x+72,y,7,color);
                }
            }
            for (int i = 0; i < 12; i++)
                Slot(e.At(i),130 + i % 6 * 164,487 + i / 6 * 160,e.selected == i,i >= e.slots.Length,program.errorSlot == i);
            Rune r = e.At(e.selected);
            RuneData info = game.catalog[r];
            Frame(540,841,936,175,Panel,Edge);
            string stat = r switch
            {
                Rune.Empty => "",
                Rune.Stop or Rune.Gravity or Rune.Rewind or Rune.Copy => $"   ·   基础间隔 {game.catalog.interval * game.speed:0.00} 秒",
                Rune.Mine or Rune.Crystal or Rune.Parasite => $"   ·   伤害 {info.damage * game.power:0}",
                _ when info.damage > 0 => $"   ·   伤害 {info.damage * game.power:0}   弹速 {info.speed:0}",
                _ => $"   ·   额外间隔 {game.catalog.overhead * game.speed:0.00} 秒"
            };
            Text(info.title + stat,540,807,33,info.color,900);
            Text(info.detail,540,873,29,Ivory,910);
            Inventory(e);
            Button(203,1771,278,120,"恢复修改",false);
            Button(696,1771,620,120,program.Valid ? "确认并继续" : "请修正序列",program.Valid);
            if (pressed && e.drag >= 0 && Vector2.Distance(cursor,e.start) > 18)
                Slot(e.At(e.drag),cursor.x,cursor.y - 66,true);
        }

        /// <summary>
        /// 将施法树转为玩家可读的表达式
        /// </summary>
        private string Describe(CastGroup g)
        {
            string name = game.editor.slots[g.start] == Rune.Overload ? "超载 " : "";
            if (g.kind == Rune.Copy) return name + "复制上一组";
            if (g.first != null)
            {
                string operands = Describe(g.first);
                if (g.second != null) operands += (g.kind == Rune.Dual ? "+" : "|") + Describe(g.second);
                return name + game.catalog[g.kind].title + "(" + operands + ")";
            }
            for (int i = g.start; i <= g.end; i++)
            {
                Rune rune = game.editor.slots[i];
                if (rune == Rune.Empty || rune == Rune.Overload) continue;
                name += game.catalog[rune].title;
                if (WandCompiler.IsProjectile(rune)) break;
            }
            return g.child == null ? name : name + " → " + game.catalog[g.trigger].title.Substring(0,2) + "(" + Describe(g.child) + ")";
        }

        /// <summary>
        /// 升级三选一
        /// </summary>
        private void Choice()
        {
            Header("魔 力 觉 醒",393);
            Text($"等级 {game.level}    ·    选择一项强化",540,506,40,Ivory);
            for (int i = 0; i < 3; i++)
            {
                int id = game.offers[i], y = 760 + i * 248;
                int passive = id - MageTowerGameController.PassiveStart;
                var data = passive < 0 ? game.catalog[(Rune)id] : null;
                Color color = data?.color ?? Aqua;
                Frame(540,y,916,217,Panel,Edge);
                Diamond(210,y,76,Edge);
                Diamond(210,y,71,Ink);
                Icon(data == null ? Rune.Ring : (Rune)id,210,y,1.16f,color);
                Text(data?.title ?? MageTowerGameController.Rewards[passive],620,y-43,42,color,610);
                Text(data?.detail ?? MageTowerGameController.Details[passive],620,y+35,28,Ivory,620);
            }
            Text("获得法术后可立即调整法杖",540,1473,30,Muted);
        }

        /// <summary>
        /// 暂停和结算
        /// </summary>
        private void Result()
        {
            bool pause = game.mode == ScreenMode.Pause;
            Frame(540,984,934,1020,Ink,Edge);
            Header(pause ? "战 斗 暂 停" : game.won ? "遗 迹 守 卫 成 功" : "法 师 塔 陷 落",637);
            Text(game.TestMode ? $"无敌测试    ·    击败 {game.kills}" : $"击败 {game.kills}    ·    等级 {game.level}",540,781,45,Ivory);
            Text($"生存 {(int)game.elapsed / 60:00}:{(int)game.elapsed % 60:00}",540,872,36,Muted);
            if (pause) Button(540,1030,642,126,"继续战斗",true);
            Button(540,1200,642,126,"重新挑战",!pause);
            Button(540,1370,642,126,game.TestMode ? "新开普通模式" : "新开测试模式",false);
        }

        #endregion
    }
}
