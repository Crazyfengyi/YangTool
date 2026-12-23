using DG.Tweening;
using TMPro;
using UnityEngine;

namespace JourneyBattle
{
    /// <summary>
    /// 负责战场特效与短时提示
    /// </summary>
    public sealed class BattleEffects
    {
        private readonly BattleUI ui; // 棋盘资源
        private readonly Transform arrow, banner; // 指示箭头与回合横幅
        private readonly MeshRenderer line, tip; // 指示箭头图案
        private readonly TextMeshPro notice; // 横幅文字

        /// <summary>
        /// 使用预制体构造提示层
        /// </summary>
        public BattleEffects(BattleUI ui)
        {
            this.ui = ui;
            arrow = ui.Group("攻击方向", ui.stage, Vector2.zero);
            line = ui.Image(arrow, null, 0, 0, 1, 8, 80);
            tip = ui.Image(arrow, null, 0, 0, 42, 42, 81, 4);
            arrow.gameObject.SetActive(false);
            banner = ui.Group("回合提示", ui.stage, new Vector2(0,46));
            ui.Image(banner,ui.plate,0,0,486,103,110);
            notice = ui.Label(banner,"",0,0,36,111,BattleUI.Gold);
            banner.gameObject.SetActive(false);
        }

        /// <summary>
        /// 沿拖动方向绘制箭头
        /// </summary>
        public void Aim(Vector2 from, Vector2 to, bool valid)
        {
            Vector2 d = to-from;
            arrow.gameObject.SetActive(d.magnitude > 65);
            arrow.localPosition = from;
            arrow.localEulerAngles = new Vector3(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            float length = Mathf.Max(0,d.magnitude-76);
            line.transform.localPosition = new Vector3(38+length/2,0);
            line.transform.localScale = new Vector3(length,8,1);
            tip.transform.localPosition = new Vector3(d.magnitude-19,0);
            Color tint = valid ? BattleUI.Mint : new Color(1,.53f,.16f);
            ui.Colorize(line,tint);
            ui.Colorize(tip,tint);
        }

        /// <summary>
        /// 隐藏指示线
        /// </summary>
        public void ClearAim() => arrow.gameObject.SetActive(false);

        /// <summary>
        /// 显示操作反馈或回合切换
        /// </summary>
        public void Toast(string value, float duration = .82f)
        {
            notice.text = value;
            banner.gameObject.SetActive(true);
            banner.DOKill();
            banner.localScale = new Vector3(.1f,1,1);
            DOTween.Sequence().SetTarget(banner).Append(banner.DOScaleX(1,.13f))
                .AppendInterval(duration).Append(banner.DOScaleY(0,.13f))
                .OnComplete(()=>banner.gameObject.SetActive(false));
        }

        /// <summary>
        /// 弹出伤害或状态文字
        /// </summary>
        public void Float(Vector2 point, string text, Color color)
        {
            var label = ui.Label(ui.stage,text,point.x,point.y,50,92,color);
            label.transform.DOLocalMoveY(point.y+78,.72f);
            DOTween.To(()=>label.alpha,a=>label.alpha=a,0,.34f).SetTarget(label).SetDelay(.38f).OnComplete(()=>Object.Destroy(label.gameObject));
        }

        /// <summary>
        /// 扩散法阵或落地光圈
        /// </summary>
        public void Pulse(Vector2 point, bool magic = false)
        {
            var image = ui.Image(ui.stage,magic ? ui.seal : ui.relics,point.x,point.y,45,45,71,0,magic ? 0 : 2);
            image.transform.DOLocalRotate(new Vector3(0,0,magic ? 40 : -55),.49f);
            image.transform.DOScale(new Vector3(magic ? 356 : 222,magic ? 356 : 222,1),.53f)
                .OnUpdate(()=>ui.Colorize(image,new Color(1,1,1,Mathf.Clamp01(1.45f-image.transform.localScale.x/(magic?245:150)))))
                .OnComplete(()=>Object.Destroy(image.gameObject));
        }

        /// <summary>
        /// 金色碎片向外飞散
        /// </summary>
        public void Burst(Vector2 point)
        {
            for (int i=0;i<15;i++)
            {
                float angle = i * 2.4f;
                Vector2 d = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * (58+ i%6*14);
                var chip = ui.Image(ui.stage,null,point.x,point.y,8,18,87);
                ui.Colorize(chip,i%2==0 ? BattleUI.Gold : new Color(1,.44f,.07f));
                chip.transform.localEulerAngles = new Vector3(0,0,-angle*Mathf.Rad2Deg);
                chip.transform.DOLocalMove(point+d,.45f).SetEase(Ease.OutCubic);
                chip.transform.DOScale(Vector3.zero,.48f).OnComplete(()=>Object.Destroy(chip.gameObject));
            }
        }
    }
}
