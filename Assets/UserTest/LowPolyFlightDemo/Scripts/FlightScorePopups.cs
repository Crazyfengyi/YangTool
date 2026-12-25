using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 区分首次躲避 双翼击毁与导弹互撞
    /// </summary>
    internal enum FlightScoreKind
    {
        Dodge,
        Intercept,
        Collision,
        Redirect
    }

    /// <summary>
    /// 在相机跟随后投影固定得分位置并播放池化飘字
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class FlightScorePopups : MonoBehaviour
    {
        private const int InitialCount = 12; // 预热数量
        private const float RowHeight = 86f; // 相邻飘字的错开高度
        [SerializeField] private Camera worldCamera; // 游戏相机
        [SerializeField] private RectTransform layer; // 全屏飘字区域
        [SerializeField] private TMP_Text labelPrefab; // 居中跳字预制体
        [SerializeField, Min(.1f)] private float duration = .9f; // 完整动画时长
        [SerializeField, Min(0)] private float rise = 104f; // 上浮距离
        [SerializeField] private Color dodgeColor = new Color32(118, 255, 193, 255); // 薄荷绿
        [SerializeField] private Color interceptColor = new Color32(255, 222, 75, 255); // 金黄
        [SerializeField] private Color collisionColor = new Color32(255, 171, 95, 255); // 橙色

        private readonly List<Popup> pool = new List<Popup>(InitialCount); // 可复用飘字

        /// <summary>
        /// 记录独立飘字的世界位置和播放进度
        /// </summary>
        private sealed class Popup
        {
            internal TMP_Text Label; // 文字实例
            internal Vector3 Point; // 事件发生位置
            internal float Age; // 已播放时长
            internal float Offset; // 避让高度
        }

        /// <summary>
        /// 预热默认同屏导弹数量两倍的文字实例
        /// </summary>
        private void Awake()
        {
            for (int i = 0; i < InitialCount; i++)
                CreatePopup();
        }

        /// <summary>
        /// 从预制体扩容并保留实例
        /// </summary>
        private Popup CreatePopup()
        {
            Popup item = new Popup { Label = Instantiate(labelPrefab, layer) };
            item.Label.gameObject.SetActive(false);
            pool.Add(item);
            return item;
        }

        /// <summary>
        /// 回收本局尚未播完的飘字
        /// </summary>
        internal void Clear()
        {
            foreach (Popup item in pool)
                item.Label.gameObject.SetActive(false);
        }

        /// <summary>
        /// 为每次得分单独记录世界坐标并选择文字与颜色
        /// </summary>
        internal void Show(FlightScoreKind kind, int points, Vector3 point)
        {
            (string title, Color color) = kind switch
            {
                FlightScoreKind.Dodge => ("躲避", dodgeColor),
                FlightScoreKind.Collision => ("互撞", collisionColor),
                FlightScoreKind.Redirect => ("借刀杀人", collisionColor),
                _ => ("击毁", interceptColor)
            };
            ShowMessage($"{title} +{points}", point, color);
        }

        /// <summary>
        /// 复用战场飘字展示补给与额外奖励
        /// </summary>
        internal void ShowMessage(string message, Vector3 point, Color color)
        {
            Popup item = pool.Find(entry => !entry.Label.gameObject.activeSelf) ?? CreatePopup();
            item.Point = point;
            item.Age = 0;
            item.Offset = FindOffset(Project(point));
            item.Label.color = color;
            item.Label.text = message;
            item.Label.gameObject.SetActive(true);
            Draw(item);
        }

        /// <summary>
        /// 将事件位置映射到以画布中心为原点的局部坐标
        /// </summary>
        internal Vector2 Project(Vector3 point)
        {
            Vector3 viewport = worldCamera.WorldToViewportPoint(point);
            return new Vector2((viewport.x - .5f) * layer.rect.width, (viewport.y - .5f) * layer.rect.height);
        }

        /// <summary>
        /// 邻近事件逐行避让并为每个实例保留稳定的偏移
        /// </summary>
        private float FindOffset(Vector2 origin)
        {
            float offset = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                bool occupied = false;
                foreach (Popup other in pool)
                {
                    if (!other.Label.gameObject.activeSelf)
                        continue;
                    Vector2 delta = Project(other.Point) - origin;
                    if (Mathf.Abs(delta.x) < 310f && Mathf.Abs(delta.y + other.Offset - offset) < RowHeight)
                    {
                        occupied = true;
                        break;
                    }
                }
                if (!occupied)
                    break;
                offset += origin.y > 0 ? -RowHeight : RowHeight;
            }
            return offset;
        }

        /// <summary>
        /// 按游戏时间更新飘字 暂停时保持进度
        /// </summary>
        private void LateUpdate()
        {
            if (Time.deltaTime <= 0)
                return;

            foreach (Popup item in pool)
            {
                if (!item.Label.gameObject.activeSelf)
                    continue;
                item.Age += Time.deltaTime;
                if (item.Age >= duration)
                    item.Label.gameObject.SetActive(false);
                else
                    Draw(item);
            }
        }

        /// <summary>
        /// 按默认九百毫秒的节奏缩放回弹 上浮并淡出
        /// </summary>
        private void Draw(Popup item)
        {
            float t = item.Age / duration * .9f;
            float scale = t < .12f ? Mathf.SmoothStep(.6f, 1.25f, t / .12f)
                : Mathf.SmoothStep(1.25f, 1f, (t - .12f) / .13f);
            float height = rise * Mathf.Clamp01((t - .25f) / .65f);
            RectTransform rect = item.Label.rectTransform;
            rect.anchoredPosition = Project(item.Point) + Vector2.up * (item.Offset + height);
            rect.localScale = Vector3.one * scale;
            item.Label.alpha = Mathf.Clamp01((.9f - t) / .3f);
        }
    }
}
