using TMPro;
using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 刷新收集目标与回合界面
    /// </summary>
    public sealed class BlackHoleHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text donuts; // 甜甜圈剩余数量
        [SerializeField] private TMP_Text melons; // 西瓜剩余数量
        [SerializeField] private TMP_Text seconds; // 时间文本
        [SerializeField] private GameObject guide; // 拖动提示
        [SerializeField] private GameObject result; // 结算框
        [SerializeField] private TMP_Text headline; // 结算标题
        [SerializeField] private TMP_Text score; // 收集详情
        [SerializeField] private RectTransform again; // 重玩区域
        [SerializeField] private RectTransform switchMode; // 返回选择
        [SerializeField] private GameObject menu; // 模式选择
        [SerializeField] private RectTransform eat; // 黑洞入口
        [SerializeField] private RectTransform bomb; // 飞机入口
        [SerializeField] private TMP_Text eatGoal; // 黑洞玩法说明
        [SerializeField] private TMP_Text bombGoal; // 飞机玩法说明
        [SerializeField] private TMP_Text guideLabel; // 操控说明
        [SerializeField] private TMP_Text counter; // 摧毁进度
        [SerializeField] private TMP_Text bonus; // 爆炸飘字
        [SerializeField] private Camera worldCamera; // 世界坐标投影
        private Vector3 burst; // 爆点位置
        private float bonusTime; // 飘字剩余时间
        private int displayed = -1; // 已显示的秒数

        /// <summary>
        /// 恢复开局界面
        /// </summary>
        internal void ResetView(bool selecting, bool flying, int ringGoal, int fruitGoal, int goal)
        {
            result.SetActive(false);
            menu.SetActive(selecting);
            seconds.transform.parent.gameObject.SetActive(!selecting);
            donuts.transform.parent.gameObject.SetActive(!selecting && !flying);
            melons.transform.parent.gameObject.SetActive(!selecting && !flying);
            counter.transform.parent.gameObject.SetActive(flying);
            bonusTime = 0;
            bonus.gameObject.SetActive(false);
            guide.SetActive(!selecting);
            guideLabel.text = flying ? "推动摇杆 · 自动投弹" : "拖动摇杆 · 先吃小水果";
            eatGoal.text = $"甜甜圈 ×{ringGoal}   西瓜 ×{fruitGoal}";
            bombGoal.SetText("炸毁 {0} 件物品", goal);
            Targets(ringGoal, fruitGoal);
            Destruction(0, goal);
        }

        /// <summary>
        /// 返回按下位置对应的玩法
        /// </summary>
        internal GameMode Choice(Vector2 position)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(eat, position)) return GameMode.Hole;
            if (RectTransformUtility.RectangleContainsScreenPoint(bomb, position)) return GameMode.Bomber;
            return GameMode.Menu;
        }

        /// <summary>
        /// 检测切换玩法按钮
        /// </summary>
        internal bool OverSwitch(Vector2 position)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(switchMode, position);
        }

        /// <summary>
        /// 更新实际摧毁总数
        /// </summary>
        internal void Destruction(int hits, int goal)
        {
            counter.text = $"摧毁 {hits}/{goal}";
        }

        /// <summary>
        /// 在本次爆点旁显示摧毁数量
        /// </summary>
        internal void ShowBonus(Vector3 point, int hits)
        {
            burst = point;
            bonusTime = .62f;
            bonus.SetText("+{0}", hits);
            bonus.gameObject.SetActive(true);
        }

        /// <summary>
        /// 飘字随爆点与镜头移动并淡出
        /// </summary>
        private void LateUpdate()
        {
            if (bonusTime <= 0) return;
            bonusTime -= Time.deltaTime;
            if (bonusTime <= 0)
            {
                bonus.gameObject.SetActive(false);
                return;
            }
            Vector3 screen = worldCamera.WorldToScreenPoint(burst);
            float t = 1 - bonusTime / .62f;
            screen.x += (screen.x > Screen.width * .72f ? -.07f : .07f) * Screen.height;
            screen.y += Screen.height * (.046f + .05f * t);
            screen.z = 0;
            bonus.rectTransform.position = screen;
            bonus.alpha = Mathf.Clamp01(bonusTime * 5);
            bonus.rectTransform.localScale = Vector3.one * (1 + .28f * Mathf.Exp(-9 * t));
        }

        /// <summary>
        /// 首次拖动后隐藏引导
        /// </summary>
        internal void Begin()
        {
            guide.SetActive(false);
        }

        /// <summary>
        /// 避免从目标卡与计时区域开始拖动
        /// </summary>
        internal bool OverHud(Vector2 position)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)seconds.transform.parent, position)) return true;
            if (counter.gameObject.activeInHierarchy)
                return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)counter.transform.parent, position);
            return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)donuts.transform.parent, position)
                || RectTransformUtility.RectangleContainsScreenPoint((RectTransform)melons.transform.parent, position);
        }

        /// <summary>
        /// 检测结算按钮
        /// </summary>
        internal bool OverRetry(Vector2 position)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(again, position);
        }

        /// <summary>
        /// 同步目标剩余数量
        /// </summary>
        internal void Targets(int rings, int fruit)
        {
            donuts.SetText("{0}", rings);
            melons.SetText("{0}", fruit);
        }

        /// <summary>
        /// 每秒刷新文字并在最后十秒提示
        /// </summary>
        internal void Clock(float time)
        {
            int value = Mathf.CeilToInt(time);
            if (displayed != value)
            {
                displayed = value;
                seconds.text = $"{value / 60:00}:{value % 60:00}";
                seconds.color = value <= 10 ? new Color(1f, .32f, .23f) : Color.white;
            }
            float beat = time > 0 && time <= 10 ? Mathf.Pow(time % 1, 4) * .09f : 0;
            seconds.transform.localScale = Vector3.one * (1 + beat);
        }

        /// <summary>
        /// 显示本局结果与收集进度
        /// </summary>
        internal void Finish(bool won, int rings, int ringGoal, int fruit, int fruitGoal, int hits, int goal)
        {
            bool flying = counter.gameObject.activeInHierarchy;
            headline.text = !won ? "时间到" : flying ? "轰炸成功" : "收集完成";
            score.text = flying ? $"摧毁物品  {hits}/{goal}" : $"甜甜圈  {rings}/{ringGoal}    西瓜  {fruit}/{fruitGoal}";
            bonusTime = 0;
            bonus.gameObject.SetActive(false);
            result.SetActive(true);
        }
    }
}
