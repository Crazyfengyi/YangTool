using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace JourneyBattle
{
    /// <summary>
    /// 负责双方面板和随从的场上表现
    /// </summary>
    public sealed class BoardView
    {
        public static readonly Vector2 EndButton = new Vector2(788,46); // 结束回合
        public static readonly Vector2 SkillButton = new Vector2(164,-202); // 我方技能
        private static readonly Color Dim = new Color(.48f,.48f,.48f); // 禁用状态
        private readonly BattleUI ui; // 预制体工厂
        private readonly BattleEffects fx; // 战场特效
        private readonly Dictionary<Fighter, Token> tokens = new Dictionary<Fighter, Token>(); // 战场单位
        private readonly Panel[] panels = new Panel[2]; // 双方信息
        private readonly TextMeshPro endText, round, hint; // 回合信息
        private readonly MeshRenderer prompt, marker; // 按钮发光与插入提示
        public readonly HandView Hand; // 双方手牌

        /// <summary>
        /// 单位显示引用
        /// </summary>
        private sealed class Token
        {
            public Transform Root; // 棋子
            public MeshRenderer Glow, Portrait, Ring, Lock, AttackIcon; // 形象和攻击图标
            public TextMeshPro Life, Power, Status; // 属性
            public int Frame; // 圆框序号
        }

        /// <summary>
        /// 每方常驻信息
        /// </summary>
        private sealed class Panel
        {
            public Transform Stack, Weapon; // 牌库和装备
            public MeshRenderer Skill, Halo; // 技能
            public TextMeshPro Count, Mana, Armor, Durability; // 数值
            public readonly MeshRenderer[] Gems = new MeshRenderer[10]; // 灵石
        }

        /// <summary>
        /// 创建主将与战场控件
        /// </summary>
        public BoardView(BattleUI ui, BattleEffects fx, BattleState state)
        {
            this.ui = ui;
            this.fx = fx;
            for (int i=0;i<2;i++)
            {
                panels[i] = BuildPanel(i);
                Spawn(state.Sides[i].Hero, i, HeroPoint(i), 0);
            }
            Hand = new HandView(ui,panels[0].Stack,panels[1].Stack);
            prompt = ui.Image(ui.stage,null,788,46,362,150,9,2);
            ui.Image(ui.stage,ui.plate,788,46,315,99,10);
            endText = ui.Label(ui.stage,"结束回合",788,46,35,11,BattleUI.Gold);
            ui.Image(ui.stage,ui.plate,-787,46,255,78,10);
            round = ui.Label(ui.stage,"", -787,46,27,11,BattleUI.Gold);
            hint = ui.Label(ui.stage,"",-453,-216,24,30,BattleUI.Gold);
            marker = ui.Image(ui.stage,null,0,0,9,124,33);
            ui.Colorize(marker,BattleUI.Mint);
            marker.enabled=false;
        }

        /// <summary>
        /// 主将战位
        /// </summary>
        public static Vector2 HeroPoint(int side) => new Vector2(0,side == 0 ? -212 : 312);

        /// <summary>
        /// 随从按数量居中排开
        /// </summary>
        public static Vector2 SlotPoint(int side, int index, int count) =>
            new Vector2((index-(count-1)*.5f)*157,side == 0 ? -43 : 138);

        /// <summary>
        /// 创建牌库灵石和主将技能
        /// </summary>
        private Panel BuildPanel(int side)
        {
            var p = new Panel();
            float y = HeroPoint(side).y;
            p.Stack = ui.Group("牌库",ui.stage,new Vector2(-811, side==0 ? -192 : 271));
            for(int i=0;i<5;i++) ui.Image(p.Stack,ui.back,i*2,i*3,110,175,2+i);
            ui.Image(p.Stack,ui.plate,4,-66,135,53,8);
            p.Count=ui.Label(p.Stack,"",4,-66,24,9,BattleUI.Gold);
            p.Weapon=ui.Group("法宝",ui.stage,new Vector2(-161,y));
            var baseIcon=ui.Image(p.Weapon,null,0,0,102,102,10,1);
            ui.Colorize(baseIcon,new Color(.05f,.11f,.12f));
            ui.Image(p.Weapon,ui.relics,0,0,116,116,11,0,2);
            ui.Image(p.Weapon,ui.staff,0,4,86,86,12);
            p.Durability=ui.Label(p.Weapon,"",0,-47,25,14,BattleUI.Gold);
            float sy = y+10;
            p.Halo=ui.Image(ui.stage,null,164,sy,166,166,9,2);
            ui.Colorize(p.Halo,BattleUI.Mint);
            p.Skill=ui.Image(ui.stage,ui.relics,164,sy,108,108,10,0,4+side);
            ui.Image(ui.stage,ui.stone,205,sy+32,50,47,11);
            ui.Label(ui.stage,"2",205,sy+32,27,12,new Color(.05f,.11f,.09f));
            ui.Label(ui.stage,side==0?"猴子猴孙":"天罡护体",164,sy-65,21,12,BattleUI.Gold);
            p.Armor=ui.Label(ui.stage,"",-77,y+43,25,31,BattleUI.Mint);
            ui.Image(ui.stage,ui.plate,473,y+17,263,69,10);
            p.Mana=ui.Label(ui.stage,"",473,y+17,26,11,BattleUI.Gold);
            for(int j=0;j<10;j++) p.Gems[j]=ui.Image(ui.stage,ui.stone,347+28*j,y-28,32,31,11);
            return p;
        }

        /// <summary>
        /// 添加带立体金框和独立数值的战斗头像
        /// </summary>
        private void Spawn(Fighter unit, int side, Vector2 pos, float delay)
        {
            var t = new Token { Root=ui.Group(unit.Name,ui.stage,pos), Frame=unit.Hero?side:2 };
            tokens.Add(unit,t);
            float d=unit.Hero?166:135;
            var shadow=ui.Image(t.Root,null,0,-10,d*1.42f,d*1.42f,15,2);
            ui.Colorize(shadow,new Color(0,0,0,.85f));
            t.Glow=ui.Image(t.Root,null,0,0,d*1.2f,d*1.2f,15,3);
            ui.Pedestal(t.Root,d);
            int face = unit.Hero ? side : unit.Name=="小猴"?2:0;
            t.Portrait=ui.Image(t.Root,ui.faces,0,0,d*.88f,d*.88f,17,1,face);
            t.Ring=ui.Image(t.Root,ui.relics,0,0,d,d,18,0,t.Frame);
            t.Lock=ui.Image(t.Root,ui.seal,0,0,d*.91f,d*.91f,19);
            float x=d*.33f;
            ui.Image(t.Root,ui.relics,x,-x,52,52,20,0,7);
            t.Life=ui.Label(t.Root,"",x,-x,31,21);
            t.AttackIcon=ui.Image(t.Root,ui.swords,-x,-x,54,54,20);
            t.Power=ui.Label(t.Root,"",-x,-x,31,21,BattleUI.Gold);
            ui.Image(t.Root,ui.plate,0,-d*.44f,d*.61f,37,19);
            t.Status=ui.Label(t.Root,"",0,-d*.44f,unit.Hero?19:16,22,BattleUI.Gold);
            if (unit.Hero) return;
            t.Root.localScale=Vector3.zero;
            t.Root.DOScale(1,.28f).SetDelay(delay).SetEase(Ease.OutBack).OnStart(()=>fx.Pulse(pos));
        }

        /// <summary>
        /// 刷新双方面板与场上状态
        /// </summary>
        public void Sync(BattleState state, bool animate=true)
        {
            bool player = state.Turn%2==0;
            Hand.Arrange(state,animate);
            bool option=BattleRules.CanSkill(state)||state.Current.Hero.CanAttack||
                state.Current.Board.Exists(u=>u.CanAttack)||state.Current.Hand.Exists(c=>BattleRules.Check(state,c)==null);
            round.text="第 "+(state.Turn/2+1)+" 回合";
            endText.text=player?"结束回合":"对方回合";
            endText.color=player?(option?BattleUI.Gold:BattleUI.Mint):Color.gray;
            ui.Colorize(prompt,option?BattleUI.Gold:BattleUI.Mint);
            prompt.enabled=player;
            Hint(state,Vector2.zero);
            for (int i=0;i<2;i++)
            {
                Side side=state.Sides[i];
                Panel p=panels[i];
                bool active=i==state.Turn%2;
                p.Count.text=side.Deck.Count+" 张";
                p.Mana.text="灵石   "+side.Mana+" / "+side.Limit;
                for(int n=0;n<10;n++) ui.Colorize(p.Gems[n],n<side.Mana?Color.white:n<side.Limit?Dim:new Color(.12f,.15f,.19f,.6f));
                p.Halo.enabled=active && BattleRules.CanSkill(state);
                ui.Colorize(p.Skill,p.Halo.enabled?Color.white:Dim);
                p.Weapon.gameObject.SetActive(side.Hero.Durability>0);
                p.Durability.text=side.Hero.Attack+" / "+side.Hero.Durability;
                p.Armor.text=side.Hero.Armor>0?"甲 "+side.Hero.Armor:"";
                Show(side.Hero,active);
                int added=0;
                for(int n=0;n<side.Board.Count;n++)
                {
                    Fighter unit=side.Board[n];
                    Vector2 pos=SlotPoint(i,n,side.Board.Count);
                    if(!tokens.ContainsKey(unit)) Spawn(unit,i,pos,.11f*added++);
                    else tokens[unit].Root.DOLocalMove(pos,.2f);
                    Show(unit,active);
                }
            }
        }

        /// <summary>
        /// 根据光标位置解释技能与攻击操作
        /// </summary>
        public void Hint(BattleState state,Vector2 point,bool inspecting=false)
        {
            if (inspecting) hint.text="";
            else if (state.Turn%2!=0) hint.text="天庭正在行动";
            else if (Vector2.Distance(point,SkillButton)<57) hint.text="2 灵石   ·   召唤 1/1 小猴";
            else if (Vector2.Distance(point,new Vector2(164,322))<57) hint.text="2 灵石   ·   获得 2 点护甲";
            else if (state.Current.Hero.CanAttack) hint.text="拖动主将攻击敌方";
            else hint.text="拖牌出战   ·   右键查看";
        }

        /// <summary>
        /// 显示单位的生命攻击和禁用状态
        /// </summary>
        private void Show(Fighter unit,bool active)
        {
            Token t=tokens[unit];
            bool ready=active&&unit.CanAttack;
            t.Life.text=unit.Health.ToString();
            t.AttackIcon.enabled=unit.Attack>0;
            t.Power.text=unit.Attack==0?"":unit.Attack.ToString();
            t.Status.text=unit.Hero?unit.Name:unit.Sealed?"定身":unit.Name;
            t.Lock.enabled=unit.Sealed;
            t.Glow.enabled=ready;
            ui.Colorize(t.Glow,BattleUI.Mint);
            ui.Paint(t.Ring,ui.relics,0,ready?3:t.Frame);
            ui.Colorize(t.Portrait,unit.Sealed?Dim:unit.Name=="分身"?new Color(1,.8f,.55f):Color.white);
        }

        /// <summary>
        /// 获取单位当前棋盘位置
        /// </summary>
        public Vector2 Point(Fighter f) => tokens[f].Root.localPosition;

        /// <summary>
        /// 查找光标下的主将或随从
        /// </summary>
        public Fighter At(Side side,Vector2 p)
        {
            if (Vector2.Distance(Point(side.Hero),p)<83) return side.Hero;
            foreach(Fighter unit in side.Board)
                if(Vector2.Distance(Point(unit),p)<69) return unit;
            return null;
        }

        /// <summary>
        /// 标明随从落点与合法攻击目标
        /// </summary>
        public void Guide(Side enemy,Fighter target,int slot,int count)
        {
            marker.enabled=slot>=0;
            if(marker.enabled) marker.transform.localPosition=SlotPoint(0,slot,count+1);
            foreach(Fighter f in enemy.Board) tokens[f].Glow.enabled=f==target;
            tokens[enemy.Hero].Glow.enabled=target==enemy.Hero;
        }

        /// <summary>
        /// 攻击者蓄力并冲击目标
        /// </summary>
        public void Lunge(Fighter from,Fighter to)
        {
            Transform actor=tokens[from].Root;
            Vector2 start=Point(from);
            Vector2 d=Point(to)-start;
            Vector3 raised = Vector3.back * 110;
            DOTween.Sequence().SetTarget(actor)
                .Append(actor.DOLocalMove((Vector3)(start-d.normalized*29)+raised,.12f))
                .Join(actor.DOLocalRotate(new Vector3(16*d.normalized.y,-16*d.normalized.x,0),.12f))
                .Append(actor.DOLocalMove((Vector3)(Point(to)-d.normalized*55)+raised,.14f).SetEase(Ease.InCubic))
                .Join(actor.DOLocalRotate(Vector3.zero,.14f))
                .Append(actor.DOLocalMove(start,.21f));
        }

        /// <summary>
        /// 播放受击或阵亡反馈
        /// </summary>
        public void Damage(Fighter unit,int amount)
        {
            var t=tokens[unit];
            Vector2 pos=Point(unit);
            fx.Float(pos,"-"+amount,new Color(1,.37f,.23f));
            t.Life.text=unit.Health.ToString();
            t.Portrait.transform.DOShakePosition(.19f,9,17);
            ui.Colorize(t.Portrait,new Color(1,.23f,.14f));
            if(unit.Health>0)
            {
                DOVirtual.DelayedCall(.18f,()=>ui.Colorize(t.Portrait,Color.white)).SetTarget(t.Root);
                return;
            }
            fx.Burst(pos);
            t.Root.DOScale(0,.24f).OnComplete(()=>Object.Destroy(t.Root.gameObject));
            tokens.Remove(unit);
        }

        /// <summary>
        /// 结算后显示再战入口
        /// </summary>
        public void Result(int winner)
        {
            var cover=ui.Image(ui.stage,null,0,0,1920,1080,130);
            ui.Colorize(cover,new Color(.01f,.04f,.07f,.73f));
            ui.Image(ui.stage,ui.plate,0,58,730,180,131);
            ui.Label(ui.stage,winner==0?"花果山胜利":winner==1?"天庭胜利":"平局",0,58,64,132,BattleUI.Gold);
            ui.Image(ui.stage,ui.plate,0,-108,358,108,131);
            ui.Label(ui.stage,"重新挑战",0,-108,36,132,BattleUI.Mint);
        }
    }
}
