using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BlackHoleDemo
{
    /// <summary>
    /// 首页支持的单步操作
    /// </summary>
    internal enum MenuAction { None, Previous, Next, Eat, Fly, Play, Shuffle }

    /// <summary>
    /// 管理关卡浏览与实景预览上的控件
    /// </summary>
    public sealed class OrchardMenu : MonoBehaviour
    {
        [SerializeField] private RectTransform title; // 标题
        [SerializeField] private Image progress; // 进度点
        [SerializeField] private TMP_Text stageName; // 关卡名
        [SerializeField] private RectTransform previous; // 上一关
        [SerializeField] private RectTransform next; // 下一关
        [SerializeField] private TMP_Text mission; // 目标
        [SerializeField] private RectTransform eat; // 黑洞
        [SerializeField] private RectTransform fly; // 飞机
        [SerializeField] private TMP_Text eatGoal; // 黑洞记录
        [SerializeField] private TMP_Text flyGoal; // 飞机记录
        [SerializeField] private Image start; // 开始按钮
        [SerializeField] private TMP_Text playText; // 开始提示
        [SerializeField] private RectTransform infinite; // 无限挑战
        [SerializeField] private TMP_Text infiniteText; // 随机入口
        [SerializeField] private Image curtain; // 切关淡入
        private Vector2 pressed; // 按下位置
        private bool held; // 正在浏览
        private bool flying; // 飞机模式
        private float age; // 入场动画进度
        private Material dots; // 独立解锁进度
        private Material button; // 开始按钮状态
        private Rect safe; // 安全区域
        private Vector2 canvasSize; // 画布缩放完成后的实际尺寸
        private int width; // 屏幕宽度
        private int height; // 屏幕高度

        /// <summary>
        /// 为每个界面单独设置材质参数
        /// </summary>
        private void Awake()
        {
            progress.material = dots = new Material(progress.material);
            start.material = button = new Material(start.material);
        }

        /// <summary>
        /// 更新目标说明与解锁状态
        /// </summary>
        internal void Show(OrchardProgress save, OrchardStage map, int flightMelons)
        {
            held = false;
            age = 0;
            flying = save.Mode == GameMode.Bomber;
            Color inactive = new Color(1, 1, 1, .71f);
            eat.GetComponent<Image>().color = flying ? inactive : Color.white;
            fly.GetComponent<Image>().color = flying ? Color.white : inactive;
            string number = save.Infinite ? "无限挑战" : $"第 {save.Index + 1} 关";
            stageName.text = $"<color=#FFE269>{number}</color>   {map.title}";
            dots.SetFloat("_Page", save.Index);
            dots.SetFloat("_Done", save.Cleared);
            button.SetFloat("_Locked", save.Unlocked ? 0 : 1);
            string goals = !flying ? $"甜甜圈 ×{map.donuts}   西瓜 ×{map.melons}" :
                map.flight == FlightObjective.ItemCount ? $"炸毁 {map.destroy} 件物品" :
                map.flight == FlightObjective.Both ? $"西瓜 ×{flightMelons}   摧毁 {map.destroy} 件" : $"炸毁全部 {flightMelons} 个西瓜";
            mission.text = $"<color=#FFE36D>{map.duration} 秒</color>   ·   {goals}";
            playText.text = save.Unlocked ? "开始挑战" : $"通关第 {save.Index} 关解锁";
            infiniteText.text = save.Infinite ? "换一张" : save.CanShuffle ? "无限挑战" : "通关第 6 关开启无限挑战";
            eatGoal.text = flying ? "黑洞吞噬" : $"黑洞吞噬  {save.Cleared}/6";
            flyGoal.text = flying ? $"飞机轰炸  {save.Cleared}/6" : "飞机轰炸";
            Layout();
        }

        /// <summary>
        /// 以安全区域的宽高等比适配顶部与底部按钮组
        /// </summary>
        private void Layout()
        {
            safe = Screen.safeArea;
            width = Screen.width;
            height = Screen.height;
            canvasSize = ((RectTransform)transform).rect.size;
            Vector2 scale = canvasSize / new Vector2(width, height);
            float ratio = Mathf.Min(safe.width * scale.x / 1080, safe.height * scale.y / 2050);
            float center = (safe.center.x - width * .5f) * scale.x;
            float top = (safe.yMax - height) * scale.y;
            float bottom = safe.yMin * scale.y;
            void Position(RectTransform rect, float x, float y, bool above)
            {
                rect.anchoredPosition = new Vector2(center + x * ratio, (above ? top : bottom) + y * ratio);
                rect.localScale = Vector3.one * ratio;
            }
            Position(title, 0, -141, true);
            Position(progress.rectTransform, 0, -294, true);
            Position((RectTransform)stageName.transform.parent, 0, -388, true);
            Position(previous, -435, -388, true);
            Position(next, 435, -388, true);
            Position((RectTransform)mission.transform.parent, 0, 554, false);
            Position(eat, -229, 395, false);
            Position(fly, 229, 395, false);
            Position(start.rectTransform, 0, 192, false);
            Position(infinite, 0, 51, false);
        }

        /// <summary>
        /// 切关时标题滑入并短暂淡入地图
        /// </summary>
        private void Update()
        {
            // 切换分辨率后画布可能晚于屏幕一帧完成缩放
            if (width != Screen.width || height != Screen.height || safe != Screen.safeArea ||
                canvasSize != ((RectTransform)transform).rect.size) Layout();
            age += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(age / .32f);
            float k = (1 - t) * (1 - t);
            curtain.color = new Color(.08f, .025f, .22f, k * .64f);
            stageName.rectTransform.anchoredPosition = new Vector2(90 * k, 4);
            float bounce = 1 + k * (.16f * Mathf.Sin(t * 8) - .09f);
            float size = title.localScale.x;
            eat.localScale = Vector3.one * (size * (flying ? .88f : 1.04f * bounce));
            fly.localScale = Vector3.one * (size * (flying ? 1.04f * bounce : .88f));
            start.rectTransform.localScale = Vector3.one * (size * bounce * (1 + .024f * Mathf.Sin(Time.unscaledTime * 3)));
        }

        /// <summary>
        /// 识别按下和释放在同一区域的点击
        /// </summary>
        private bool Tap(RectTransform rect, Vector2 up)
        {
            return rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, pressed)
                && RectTransformUtility.RectangleContainsScreenPoint(rect, up);
        }

        /// <summary>
        /// 按抬手结算点击 避免一次滑动同时点中开始按钮
        /// </summary>
        internal MenuAction Read(Pointer device)
        {
            if (device == null || !device.added) return MenuAction.None;
            if (device.press.wasPressedThisFrame)
            {
                pressed = device.position.ReadValue();
                held = true;
            }
            if (!held || !device.press.wasReleasedThisFrame) return MenuAction.None;
            held = false;
            Vector2 point = device.position.ReadValue();
            Vector2 move = point - pressed;
            if (Mathf.Abs(move.x) > Screen.width * .11f && Mathf.Abs(move.x) > Mathf.Abs(move.y))
                return move.x > 0 ? MenuAction.Previous : MenuAction.Next;
            if (Tap(previous, point)) return MenuAction.Previous;
            if (Tap(next, point)) return MenuAction.Next;
            if (Tap(eat, point)) return MenuAction.Eat;
            if (Tap(fly, point)) return MenuAction.Fly;
            if (Tap(start.rectTransform, point)) return MenuAction.Play;
            if (Tap(infinite, point)) return MenuAction.Shuffle;
            return MenuAction.None;
        }

        /// <summary>
        /// 释放运行时材质
        /// </summary>
        private void OnDestroy()
        {
            if (dots) Destroy(dots);
            if (button) Destroy(button);
        }
    }
}
