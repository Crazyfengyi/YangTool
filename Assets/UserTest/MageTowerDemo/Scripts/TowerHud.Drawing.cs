using TMPro;
using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 构建切角边框与法术图标
    /// </summary>
    public sealed partial class TowerHud
    {
        /// <summary>
        /// 读取界面色
        /// </summary>
        private static Color Hex(string code)
        {
            ColorUtility.TryParseHtmlString("#" + code, out Color c);
            return c;
        }

        /// <summary>
        /// 指定不透明度
        /// </summary>
        private static Color Alpha(Color c, float a) => new Color(c.r,c.g,c.b,a);

        /// <summary>
        /// 取用预制体文本
        /// </summary>
        private void Text(string message, float x, float y, float size, Color color, float width = 940)
        {
            if (used == labels.Count) labels.Add(Instantiate(label, layout));
            var t = labels[used++];
            t.gameObject.SetActive(true);
            t.rectTransform.anchoredPosition = new Vector2(x - 540,960 - y);
            t.rectTransform.sizeDelta = new Vector2(width,size * 1.9f);
            t.fontSize = t.fontSizeMax = size;
            t.color = color;
            t.text = message;
        }

        /// <summary>
        /// 添加凸四边形
        /// </summary>
        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int i = vertices.currentVertCount;
            Add(a); Add(b); Add(c); Add(d);
            vertices.AddTriangle(i,i+1,i+2);
            vertices.AddTriangle(i,i+2,i+3);
            void Add(Vector2 v) => vertices.AddVert(new Vector3(v.x-540,960-v.y),color,Vector2.zero);
        }

        /// <summary>
        /// 实心矩形
        /// </summary>
        private void Box(float x, float y, float w, float h, Color color)
        {
            float l = x-w/2, r = x+w/2, t = y-h/2, b = y+h/2;
            Quad(new(l,t),new(r,t),new(r,b),new(l,b),color);
        }

        /// <summary>
        /// 菱形装饰
        /// </summary>
        private void Diamond(float x, float y, float r, Color c) =>
            Quad(new(x,y-r),new(x+r,y),new(x,y+r),new(x-r,y),c);

        /// <summary>
        /// 有宽度的直线
        /// </summary>
        private void Line(float x, float y, float u, float v, float w, Color color)
        {
            Vector2 a = new(x,y), b = new(u,v);
            Vector2 n = Vector2.Perpendicular(b-a).normalized * (w/2);
            Quad(a-n,b-n,b+n,a+n,color);
        }

        /// <summary>
        /// 多边形线圈
        /// </summary>
        private void Circle(float x, float y, float r, float w, Color c, int count = 22)
        {
            float a = Mathf.PI * 2 / count;
            for (int i = 0; i < count; i++)
                Line(x+r*Mathf.Sin(a*i),y-r*Mathf.Cos(a*i),x+r*Mathf.Sin(a*(i+1)),y-r*Mathf.Cos(a*(i+1)),w,c);
        }

        /// <summary>
        /// 双层切角面板
        /// </summary>
        private void Frame(float x, float y, float w, float h, Color fill, Color edge)
        {
            Cut(w,h,edge);
            Cut(w-5,h-5,fill);
            void Cut(float width,float height,Color col)
            {
                float l = x-width/2, r = x+width/2, t = y-height/2, b = y+height/2;
                Box(x,y,width,height-28,col);
                Quad(new(l,t+14),new(l+14,t),new(r-14,t),new(r,t+14),col);
                Quad(new(l,b-14),new(r,b-14),new(r-14,b),new(l+14,b),col);
            }
        }

        /// <summary>
        /// 带底槽的进度条
        /// </summary>
        private void Bar(float x, float y, float w, float h, float f, Color c)
        {
            Box(x,y,w,h,Edge);
            float fill = Mathf.Clamp01(f) * w;
            Box(x+(fill-w)/2,y,fill,h,c);
        }

        /// <summary>
        /// 金色饰线标题
        /// </summary>
        private void Header(string title, float y)
        {
            Text(title,540,y,39,Gold,430);
            foreach (int sign in new[]{-1,1})
            {
                Line(540+sign*221,y,540+sign*434,y,2,Edge);
                Diamond(540+sign*216,y,7,Gold);
                Diamond(540+sign*240,y,4,Gold);
            }
        }

        /// <summary>
        /// 操作按钮
        /// </summary>
        private void Button(float x, float y, float w, float h, string title, bool accent)
        {
            Frame(x,y,w,h,accent ? Hex("543489") : Panel,accent ? Lilac : Edge);
            Diamond(x-w/2+25,y,6,accent ? Gold : Muted);
            Diamond(x+w/2-25,y,6,accent ? Gold : Muted);
            Text(title,x,y,accent ? 38 : 32,Ivory,w - 62);
        }

        /// <summary>
        /// 普通背包分页显示 测试法术库按功能分组
        /// </summary>
        private void Inventory(WandEditorPanel editor)
        {
            if (game.TestMode)
            {
                Button(184,366,252,64,"清空队列",false);
                Button(896,366,252,64,editor.insert ? "插入模式" : "交换模式",false);
                int page = editor.page;
                for (int i = 0; i < WandEditorPanel.Tabs.Length; i++)
                    Button(148 + i * 196,1002,183,91,WandEditorPanel.Tabs[i],page == i);
                if (page == WandEditorPanel.Examples)
                {
                    for (int i = 0; i < WandExamples.All.Length; i++)
                        Button(213 + i % 3 * 327,1141 + i / 3 * 143,310,120,WandExamples.All[i].name,false);
                    Text("点击配方替换草稿   ·   确认后生效",540,1673,27,Gold);
                    return;
                }
                int first = WandEditorPanel.Offsets[page];
                for (int i = 0; i < WandEditorPanel.Offsets[page+1] - first; i++)
                    Slot(editor.bag[first+i],148 + i % 5 * 196,1141 + i / 5 * 143,editor.selected == 12 + first + i);
                Text("拖入可重复装备   ·   拖回法术库卸下",540,1673,27,Aqua);
                return;
            }
            Button(866,1015,252,81,editor.insert ? "插入模式" : "交换模式",false);
            Text("法术背包",180,1015,35,Gold);
            Text($"‹      {editor.page+1} / {editor.Pages}      ›",527,1013,34,Muted);
            for (int i = 0; i < 18; i++)
            {
                int k = 12 + editor.page * 18 + i;
                Slot(editor.At(k),130 + i % 6 * 164,1170 + i / 6 * 160,editor.selected == k);
            }
            Text("拖动符文编排顺序   ·   拖回背包卸下",540,1637,30,Muted);
        }

        /// <summary>
        /// 绘制符文槽
        /// </summary>
        private void Slot(Rune rune, float x, float y, bool active, bool locked = false, bool error = false)
        {
            var data = game.catalog[rune];
            Color c = data.color;
            Frame(x,y,145,135,active ? Color.Lerp(Panel,c,.28f) : rune == Rune.Empty ? Ink : Panel,
                error ? Red : active ? Ivory : rune == Rune.Empty ? Edge : Color.Lerp(Edge,c,.48f));
            if (rune == Rune.Empty)
            {
                if (locked)
                {
                    Circle(x,y-8,11,4,Edge);
                    Box(x,y+7,32,24,Edge);
                }
                else Text("+",x,y,45,Edge,96);
                return;
            }
            Icon(rune,x,y-16,.89f,c);
            Text(data.title,x,y+41,26,Ivory,135);
            if (active) Diamond(x,y-66,8,Ivory);
        }

        /// <summary>
        /// 用不同的几何轮廓区分法术
        /// </summary>
        private void Icon(Rune rune, float x, float y, float scale, Color c)
        {
            if (rune > Rune.Repeat)
            {
                AdvancedIcon(rune,x,y,scale,c);
                return;
            }
            float X(float v) => x+v*scale;
            float Y(float v) => y+v*scale;
            void L(float a,float b,float u,float v,float w=6) => Line(X(a),Y(b),X(u),Y(v),w*scale,c);
            void D(float a,float b,float r) => Diamond(X(a),Y(b),r*scale,c);
            void O(float a,float b,float r,int n=16) => Circle(X(a),Y(b),r*scale,5*scale,c,n);
            switch (rune)
            {
                case Rune.Bolt: D(8,-7,23); L(-29,28,5,-5); L(-26,9,-9,-8,3); break;
                case Rune.Fire:
                    Quad(new(X(-23),Y(9)),new(X(-6),Y(-13)),new(X(-5),Y(-40)),new(X(24),Y(10)),c);
                    D(0,10,24); Diamond(x,Y(16),13*scale,Gold); break;
                case Rune.Ice:
                    for (int i=0;i<6;i++)
                    {
                        float a = i*Mathf.PI/3, u = Mathf.Sin(a), v = Mathf.Cos(a);
                        L(0,0,34*u,34*v,5); D(24*u,24*v,7);
                    }
                    break;
                case Rune.Storm: L(16,-34,-12,2,13); L(-17,2,16,-3,9); L(12,-4,-17,34,11); break;
                case Rune.Shadow: O(0,0,25,6); D(-9,-3,9); D(9,-3,9); L(-9,24,-9,34); L(9,24,9,34); break;
                case Rune.Poison: O(0,10,22,8); L(-10,-8,-10,-25); L(10,-8,10,-25); L(-16,-26,16,-26); D(0,12,11); break;
                case Rune.Blade: L(-32,21,-3,-24); L(-3,-24,34,-31); L(-32,21,5,0,4); L(5,0,34,-31,4); break;
                case Rune.Meteor: O(-9,9,19,7); L(-21,-9,6,-36); L(8,0,34,-27); D(-9,9,11); break;
                case Rune.Triple: for (int i=-1;i<=1;i++){L(0,26,24*i,-21+Mathf.Abs(i)*10,4); D(26*i,-27+Mathf.Abs(i)*10,9);} break;
                case Rune.Giant: O(0,0,32,4); D(0,0,16); break;
                case Rune.Haste: for (int i=-1;i<=1;i++){L(-25,14*i+11,0,14*i-5); L(0,14*i-5,25,14*i+11);} break;
                case Rune.Power: D(0,0,30); Box(x,y,7,34,Panel); Box(x,y,34,7,Panel); break;
                case Rune.Pierce: L(-25,30,22,-24); D(22,-24,11); L(-32,-6,6,31,4); L(-15,-22,22,15,4); break;
                case Rune.Seek: O(0,0,23); L(-34,0,-14,0); L(14,0,34,0); L(0,-34,0,-14); L(0,14,0,34); D(0,0,7); break;
                case Rune.Ring: O(0,0,19,8); for (int i=0;i<8;i++) D(32*Mathf.Sin(i*.7854f),32*Mathf.Cos(i*.7854f),6); break;
                case Rune.Dual: L(0,27,0,6); L(0,6,-20,-14); L(0,6,20,-14); D(-20,-20,11); D(20,-20,11); break;
                case Rune.Hit: O(0,0,27,8); L(-9,-15,10,0); L(10,0,-9,15); break;
                case Rune.Death: L(-20,-20,20,20); L(20,-20,-20,20); D(0,-29,7); D(0,29,7); D(-29,0,7); D(29,0,7); break;
                case Rune.Timer: O(0,0,29); L(0,-19,0,0); L(0,0,16,9); break;
                case Rune.Repeat: O(-13,0,16); O(13,0,16); break;
            }
        }
    }
}
