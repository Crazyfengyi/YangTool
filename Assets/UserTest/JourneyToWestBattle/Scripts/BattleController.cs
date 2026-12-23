using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JourneyBattle
{
    /// <summary>
    /// 驱动单机对战与行动动画
    /// </summary>
    public sealed class BattleController : MonoBehaviour
    {
        [SerializeField] private BattleUI ui; // 展示资源
        [SerializeField] private CardDefinition[] definitions; // 牌组
        [SerializeField] private int seed; // 零为随机洗牌
        private Transform anchor; // 棋盘原点
        private BattleState state; // 当前对局
        private BoardView board; // 实体战场
        private BattleEffects fx; // 战斗提示
        private Card selected, detail, drag; // 当前手牌交互
        private Fighter attacker; // 指向攻击的起点
        private bool busy, ended; // 动画锁和结算状态
        private bool ignorePress; // 右键取消后等待松手
        private HandView Hand => board.Hand;

#if UNITY_EDITOR
        /// <summary>
        /// 禁用域重载时仅恢复上次停止运行后失去驱动的旧版 DOTween
        /// </summary>
        private void Awake()
        {
            if (DOTween.instance != null) return;

            // 当前插件的 Clear 不会重置退出标记 Init 会因此跳过驱动创建
            var quitting = typeof(DOTween).GetField("isQuitting",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            if (!(quitting?.GetValue(null) is true)) return;

            // 完整清理会覆盖原先的错误保护和日志选项
            bool safeMode = DOTween.useSafeMode;
            bool recycle = DOTween.defaultRecyclable;
            var logging = DOTween.logBehaviour;
            DOTween.Clear(true);
            quitting.SetValue(null, false);
            DOTween.Init(recycle, safeMode, logging);
        }
#endif

        /// <summary>
        /// 记录初始原点
        /// </summary>
        private void Start()
        {
            anchor = ui.stage;
            ui.Fit();
            StartCoroutine(NewGame());
        }

        /// <summary>
        /// 重新发牌并独立重建本局战场
        /// </summary>
        private IEnumerator NewGame()
        {
            busy = true;
            ended = false;
            if (board != null)
            {
                Hand.Dispose();
                Destroy(ui.stage.gameObject);
            }
            ui.stage = ui.Group("大闹天宫",anchor,Vector2.zero);
            state = new BattleState(definitions,seed == 0 ? System.Environment.TickCount : seed);
            fx = new BattleEffects(ui);
            board = new BoardView(ui,fx,state);
            foreach (Card card in state.Sides[1].Hand) Hand.Draw(card,true,true);
            foreach (Card card in state.Sides[0].Hand) Hand.Draw(card,false,false);
            board.Sync(state);
            fx.Toast("你的回合",.54f);
            yield return new WaitForSeconds(.56f);
            busy = false;
        }

        /// <summary>
        /// 限制结算期间的输入并处理玩家动作
        /// </summary>
        private void Update()
        {
            ui.Fit();
            var mouse=Mouse.current;
            if (mouse==null || busy) return;
            Vector2 point=ui.Pointer(mouse.position.ReadValue());
            bool down=mouse.leftButton.wasPressedThisFrame;
            if (ended)
            {
                if (down && Mathf.Abs(point.x)<175 && Mathf.Abs(point.y+108)<53)
                    StartCoroutine(NewGame());
                return;
            }
            bool inspect=mouse.rightButton.wasPressedThisFrame;
            bool cancel=inspect || (Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame);
            if (detail!=null)
            {
                if (cancel || down) Cancel();
                return;
            }
            if (cancel)
            {
                if (drag!=null || attacker!=null)
                {
                    Cancel();
                    ignorePress=true;
                    return;
                }
                Card hit=Hand.Pick(state.Current,point);
                Cancel();
                if (inspect && hit!=null) Hand.Lift(detail=hit,true);
                return;
            }
            if (ignorePress)
            {
                ignorePress=mouse.leftButton.isPressed;
                return;
            }
            if (drag!=null || attacker!=null)
            {
                Aim(point, !mouse.leftButton.isPressed);
                return;
            }
            Card hover=Hand.Pick(state.Current,point);
            board.Hint(state,point,hover!=null);
            if (hover!=selected)
            {
                Hand.Return(selected);
                selected=hover;
                if (hover!=null) Hand.Lift(hover,false);
            }
            if (hover!=null) Hand.Tilt(hover,point);
            if (!down) return;
            if (hover!=null)
            {
                drag=hover;
                Hand.Drag(drag,point);
                return;
            }
            if (Mathf.Abs(point.x-788)<149 && Mathf.Abs(point.y-46)<49)
            {
                StartCoroutine(Run(default));
                return;
            }
            if (Vector2.Distance(point,BoardView.SkillButton)<57)
            {
                if (BattleRules.CanSkill(state)) StartCoroutine(Run(new Move { Skill=true }));
                else fx.Toast(state.Current.SkillUsed?"本回合已用技能":state.Current.Mana<2?"灵石不足":"战场已满");
                return;
            }
            Fighter unit=board.At(state.Current,point);
            if (unit==null) return;
            if (unit.CanAttack) attacker=unit;
            else fx.Toast(unit.Sealed?"定身中":unit.Hero&&unit.Durability==0?"请先装备金箍棒":"本回合无法攻击");
        }

        /// <summary>
        /// 根据释放区域和规则确认行动
        /// </summary>
        private void Aim(Vector2 point,bool release)
        {
            Move move=default;
            string error=null;
            if (drag!=null)
            {
                Hand.Drag(drag,point);
                bool spell=drag.Definition.kind==CardKind.Seal;
                bool zone=Mathf.Abs(point.x)<670 && point.y>=-276 && point.y<(spell?395:46);
                int slot=state.Current.Board.FindAll(f=>board.Point(f).x<point.x).Count;
                board.Guide(state.Enemy,null,zone && drag.Definition.kind==CardKind.Wukong ? slot : -1,state.Current.Board.Count);
                if (!release) return;
                error=zone?BattleRules.Check(state,drag):"请拖至战场释放";
                move=new Move { Card=drag,Slot=slot };
            }
            else
            {
                Fighter target=board.At(state.Enemy,point);
                board.Guide(state.Enemy,target,-1,0);
                fx.Aim(board.Point(attacker),point,target!=null);
                if (!release) return;
                if (target==null) error="请选择敌方目标";
                move=new Move { Attacker=attacker,Target=target };
            }
            if (error==null) selected=null;
            Cancel();
            if (error!=null) fx.Toast(error);
            else StartCoroutine(Run(move));
        }

        /// <summary>
        /// 清除当前选择与指示线
        /// </summary>
        private void Cancel()
        {
            Hand.Return(selected);
            Hand.Return(detail);
            selected=drag=detail=null;
            attacker=null;
            fx.ClearAim();
            board.Guide(state.Enemy,null,-1,0);
        }

        /// <summary>
        /// 串行执行双方行动并在每次结算后检查胜负
        /// </summary>
        private IEnumerator Run(Move move)
        {
            busy=true;
            while (!state.Finished)
            {
                if (move.End) yield return BeginTurn();
                else if (move.Card!=null) yield return PlayCard(move);
                else if (move.Skill)
                {
                    if (BattleRules.Skill(state))
                    {
                        bool ai=state.Turn%2!=0;
                        fx.Pulse(ai ? BoardView.HeroPoint(1) : BoardView.SkillButton);
                        if (ai) fx.Float(BoardView.HeroPoint(1),"+2 护甲",BattleUI.Mint);
                        board.Sync(state);
                        yield return new WaitForSeconds(.55f);
                    }
                }
                else yield return Attack(move);
                if (state.Finished || state.Turn%2==0) break;
                yield return new WaitForSeconds(.44f);
                move=BattleAI.Choose(state);
            }
            if (state.Finished)
            {
                yield return new WaitForSeconds(.9f);
                ended=true;
                board.Result(state.Winner);
            }
            busy=false;
        }

        /// <summary>
        /// 切换回合并呈现抽牌或疲劳伤害
        /// </summary>
        private IEnumerator BeginTurn()
        {
            Side side=state.Enemy;
            int count=side.Hand.Count;
            bool empty=side.Deck.Count==0;
            BattleRules.EndTurn(state);
            bool ai=state.Turn%2==1;
            if (side.Hand.Count>count) Hand.Draw(side.Hand[count],ai,false);
            if (empty)
            {
                fx.Toast("疲劳伤害");
                board.Damage(side.Hero,side.Fatigue);
            }
            else fx.Toast(side.Hand.Count==count?"手牌已满":ai?"对方回合":"你的回合",.56f);
            if (!state.Finished) board.Sync(state);
            yield return new WaitForSeconds(.72f);
        }

        /// <summary>
        /// 展示打出的卡牌和入场效果
        /// </summary>
        private IEnumerator PlayCard(Move move)
        {
            int side=state.Turn%2;
            var card=move.Card;
            var kind=card.Definition.kind;
            if (side==1)
            {
                Hand.Reveal(card);
                yield return new WaitForSeconds(.94f);
            }
            if (!BattleRules.Play(state,card,move.Slot)) yield break;
            Vector2 target=BoardView.SlotPoint(side,move.Slot,state.Current.Board.Count);
            if (kind==CardKind.Seal) target=BoardView.SlotPoint(1-side,0,1);
            if (kind==CardKind.Staff) target=BoardView.HeroPoint(side)+Vector2.left*161;
            Hand.Cast(card,target);
            yield return new WaitForSeconds(.29f);
            Hand.Remove(card);
            if (kind!=CardKind.Wukong) fx.Pulse(target,kind==CardKind.Seal);
            board.Sync(state);
            yield return new WaitForSeconds(.53f);
        }

        /// <summary>
        /// 冲击帧同时结算进攻和反击
        /// </summary>
        private IEnumerator Attack(Move move)
        {
            Fighter from=move.Attacker;
            Fighter to=move.Target;
            int power=from.Attack;
            int counter=to.Hero?0:to.Attack;
            board.Lunge(from,to);
            yield return new WaitForSeconds(.26f);
            if (!BattleRules.Strike(state,from,to)) yield break;
            board.Damage(to,power);
            if (counter>0) board.Damage(from,counter);
            if (from.Hero && from.Durability==0)
                fx.Burst(BoardView.HeroPoint(state.Turn%2)+Vector2.left*161);
            yield return new WaitForSeconds(.29f);
            if (!state.Finished) board.Sync(state);
            yield return new WaitForSeconds(.22f);
        }

        /// <summary>
        /// 关闭场景时释放牌面材质
        /// </summary>
        private void OnDestroy()
        {
            board?.Hand.Dispose();
        }
    }
}
