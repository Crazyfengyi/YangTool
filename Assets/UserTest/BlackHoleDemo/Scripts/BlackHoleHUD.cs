using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 刷新收集目标与回合界面
    /// </summary>
    public sealed class BlackHoleHUD : MonoBehaviour
    {
        private static readonly int Progress = Shader.PropertyToID("_Progress"); // 全场摧毁比例
        private static readonly string[] Directions = { "上", "右上", "右", "右下", "下", "左下", "左", "左上", "脚下" }; // 角楼目标方位
        private static readonly string[] Weapons = { "单发", "双排", "三路散射", "集束炸弹", "环形轰炸", "巨型炸弹" }; // 火力名称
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
        [SerializeField] private RectTransform advance; // 下一关与换图
        [SerializeField] private TMP_Text retryLabel; // 重试文案
        [SerializeField] private TMP_Text nextLabel; // 下一关文案
        [SerializeField] private TMP_Text guideLabel; // 操控说明
        [SerializeField] private TMP_Text counter; // 摧毁进度
        [SerializeField] private TMP_Text bonus; // 爆炸飘字
        [SerializeField] private Camera worldCamera; // 世界坐标投影
        private Material gauge; // 进度条独立材质
        private FlightObjective objective; // 本局轰炸通关条件
        private string melonProgress; // 全场西瓜进度
        private string itemProgress; // 轰炸物品进度
        private int bearing; // 上一次显示的目标方位
        private string flightStatus; // 升级结束后恢复的提示
        private float upgradeTime; // 升级提示时长
        private int percent; // 全图破坏百分比
        private int castleCount; // 角楼总数
        private int crowns; // 已摧毁的角楼数量
        private Vector3 burst; // 爆点位置
        private float bonusTime; // 飘字剩余时间
        private int displayed = -1; // 已显示的秒数

        private string CastleLabel => castleCount > 0 ? $"城堡 {crowns}/{castleCount}" : string.Empty;

        /// <summary>
        /// 缓存进度材质并给连击飘字留出空间
        /// </summary>
        private void Awake()
        {
            Image card = counter.transform.parent.GetComponent<Image>();
            gauge = new Material(card.material);
            card.material = gauge;
            counter.fontSize = 35;
            counter.rectTransform.anchoredPosition = new Vector2(0, 12);
            bonus.rectTransform.sizeDelta = new Vector2(530, 152);
            bonus.fontSize = 58;
        }

        /// <summary>
        /// 释放独立的进度条材质
        /// </summary>
        private void OnDestroy()
        {
            if (gauge) Destroy(gauge);
        }

        /// <summary>
        /// 恢复开局界面
        /// </summary>
        internal void ResetView(bool selecting, bool flying, int ringGoal, int fruitGoal, FlightObjective flightGoal)
        {
            objective = flightGoal;
            result.SetActive(false);
            menu.SetActive(selecting);
            seconds.transform.parent.gameObject.SetActive(!selecting);
            donuts.transform.parent.gameObject.SetActive(!selecting && !flying);
            melons.transform.parent.gameObject.SetActive(!selecting && !flying);
            counter.transform.parent.gameObject.SetActive(flying && !selecting);
            bearing = -1;
            flightStatus = null;
            upgradeTime = bonusTime = 0;
            guideLabel.fontSize = flying ? 33 : 39;
            bonus.gameObject.SetActive(false);
            guide.SetActive(!selecting);
            guideLabel.text = !flying ? "拖动摇杆 · 先吃小水果" :
                objective == FlightObjective.ItemCount ? "摇杆飞行 · 炸红桶触发连爆" : "炸毁全部西瓜 · 红桶可连爆";
            Targets(ringGoal, fruitGoal);
        }

        /// <summary>
        /// 根据通关状态显示两个或三个操作
        /// </summary>
        internal void ShowActions(bool won, bool infinite, bool firstFinal, bool final)
        {
            bool showNext = won || infinite;
            bool triple = showNext && !firstFinal;
            again.gameObject.SetActive(!firstFinal);
            advance.gameObject.SetActive(showNext);
            retryLabel.text = infinite ? "重试本关" : "重新挑战";
            nextLabel.text = infinite ? "换一张" : firstFinal ? "进入随机挑战" : final ? "无限挑战" : "下一关";
            nextLabel.rectTransform.sizeDelta = new Vector2(firstFinal ? 306 : 226, 124);
            float x = triple ? 242 : 176;
            Vector2 size = new Vector2(triple ? 232 : 325, 146);
            switchMode.sizeDelta = again.sizeDelta = advance.sizeDelta = size;
            switchMode.anchoredPosition = new Vector2(-x, -165);
            again.anchoredPosition = new Vector2(triple ? 0 : x, -165);
            advance.anchoredPosition = new Vector2(x, -165);
        }

        /// <summary>
        /// 检查结算页下一关入口
        /// </summary>
        internal bool OverAdvance(Vector2 position)
        {
            return advance.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(advance, position);
        }

        /// <summary>
        /// 检测切换玩法按钮
        /// </summary>
        internal bool OverSwitch(Vector2 position)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(switchMode, position);
        }

        #region 轰炸进度与目标追踪

        /// <summary>
        /// 更新实际摧毁总数
        /// </summary>
        internal void Destruction(int hits, int goal, BlackHoleLevel level, BomberController plane)
        {
            percent = hits * 100 / level.FlightItems;
            castleCount = level.CastleCount;
            crowns = castleCount - level.CastleLeft;
            gauge.SetFloat(Progress, (float)hits / level.FlightItems);
            bearing = -1;
            if (objective == FlightObjective.ItemCount)
            {
                string target = hits < goal ? $"{hits}/{goal}" : $"<color=#87FF9D>达标 {hits}</color>";
                counter.text = $"{target}\n<size=70%>全场 {percent}%   {CastleLabel}</size>";
            }
            else
            {
                melonProgress = $"西瓜 {level.MelonsDestroyed}/{level.FlightMelons}";
                itemProgress = objective == FlightObjective.Both ? $"{hits}/{goal}" : $"{hits}";
            }
            string next = plane.NextGoal == 0 ? (castleCount > 0 && crowns == castleCount ? "城堡攻破" : "火力全开") :
                hits < plane.NextGoal ? $"距升级 {plane.NextGoal - hits} 件" : $"{plane.UpgradeSeconds} 秒后升级";
            flightStatus = $"<color=#FFD845>LV.{plane.Stage + 1}</color>  {Weapons[plane.Stage]}   ·   {next}";
            TrackMelons(level, plane);
            if (upgradeTime <= 0 && hits > 0) guideLabel.text = flightStatus;
        }

        /// <summary>
        /// 仅在剩余目标方向变化时更新追踪提示
        /// </summary>
        internal void TrackMelons(BlackHoleLevel level, BomberController plane)
        {
            bool castleOnly = objective == FlightObjective.ItemCount;
            if (castleOnly && (plane.NextGoal > 0 || level.CastleLeft == 0 || level.MelonsDestroyed == level.FlightMelons)) return;
            int index = Directions.Length;
            if (level.MelonsDestroyed < level.FlightMelons)
            {
                Vector3 delta = level.NearestMelon(plane.transform.position, castleOnly);
                float angle = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                index = delta.sqrMagnitude < 2.25f ? 8 : (Mathf.RoundToInt(angle / 45f) + 8) % 8;
            }
            if (bearing == index) return;
            bearing = index;
            if (!castleOnly)
            {
                string direction = index < Directions.Length ? Directions[index] : "完成";
                counter.text = $"{melonProgress}  <color=#FFDF58>{direction}</color>\n<size=70%>摧毁 {itemProgress}   全场 {percent}%</size>";
                return;
            }
            flightStatus = $"<color=#FFD845>MAX</color>  巨型炸弹   ·   城堡西瓜在{Directions[index]}";
            if (upgradeTime <= 0) guideLabel.text = flightStatus;
        }

        /// <summary>
        /// 突出新解锁的武器
        /// </summary>
        internal void Upgrade(int stage)
        {
            upgradeTime = 1.12f;
            guideLabel.text = $"<color=#FFDE3B>火力升级   LV.{stage + 1}   {Weapons[stage]}</color>";
        }

        /// <summary>
        /// 在爆点显示连续命中和本轮摧毁数
        /// </summary>
        internal void ShowBonus(Vector3 point, int hits, int combo, int barrels)
        {
            burst = point;
            bonusTime = .72f;
            string label = barrels > 0 ? "连爆" : "连击";
            string amount = hits > 0 ? $"+{hits}" : "引爆";
            bonus.text = combo > 1 || barrels > 0 ? $"{amount}\n<size=60%><color=#FFF391>{label} ×{combo}</color></size>" : amount;
            bonus.gameObject.SetActive(true);
        }

        /// <summary>
        /// 飘字随爆点与镜头移动并淡出
        /// </summary>
        private void LateUpdate()
        {
            if (upgradeTime > 0 && (upgradeTime -= Time.unscaledDeltaTime) <= 0) guideLabel.text = flightStatus;
            if (bonusTime <= 0) return;
            bonusTime -= Time.deltaTime;
            if (bonusTime <= 0)
            {
                bonus.gameObject.SetActive(false);
                return;
            }
            Vector3 screen = worldCamera.WorldToScreenPoint(burst);
            float t = 1 - bonusTime / .72f;
            screen.x += (screen.x > Screen.width * .72f ? -.07f : .07f) * Screen.height;
            screen.y += Screen.height * (.046f + .05f * t);
            screen.z = 0;
            bonus.rectTransform.position = screen;
            bonus.alpha = Mathf.Clamp01(bonusTime * 5);
            bonus.rectTransform.localScale = Vector3.one * (1 + .28f * Mathf.Exp(-9 * t));
        }

        #endregion

        /// <summary>
        /// 首次拖动后隐藏引导
        /// </summary>
        internal void Begin()
        {
            if (flightStatus == null) guide.SetActive(false);
            else guideLabel.text = flightStatus;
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
            return again.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(again, position);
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
        internal void Finish(bool won, int rings, int ringGoal, int fruit, int fruitGoal, int hits, int goal, int barrels)
        {
            bool flying = counter.gameObject.activeInHierarchy;
            headline.text = !won ? "时间到" : flying ? "轰炸成功" : "收集完成";
            guide.SetActive(false);
            if (!flying) score.text = $"甜甜圈  {rings}/{ringGoal}    西瓜  {fruit}/{fruitGoal}";
            else if (objective == FlightObjective.ItemCount)
                score.text = $"摧毁 {hits}/{goal}   全场 {percent}%\n<size=74%>引爆 {barrels} 桶    {CastleLabel}</size>";
            else score.text = $"{melonProgress}   摧毁 {itemProgress}\n<size=74%>全场 {percent}%    引爆 {barrels} 桶    {CastleLabel}</size>";
            bonusTime = 0;
            bonus.gameObject.SetActive(false);
            result.SetActive(true);
        }
    }
}
