using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YangTools.DamageNumbers
{
    /// <summary>
    /// 可在普通数字 暴击和连击总数之间复用的视图
    /// </summary>
    public sealed class DamageNumberView : MonoBehaviour
    {
        private static readonly Color NormalBottom = new Color32(223, 230, 238, 255); // 普通数字底色
        private static readonly Color PopBottom = new Color32(255, 233, 168, 255); // 回弹档数字底色
        private static readonly Color CriticalTop = new Color32(255, 246, 168, 255); // 暴击高光
        private static readonly Color CriticalBottom = new Color32(255, 61, 26, 255); // 暴击底色
        private static readonly Color TotalGold = new Color32(255, 207, 106, 255); // 连击金色
        private static readonly Color SlamTop = new Color32(255, 243, 160, 255); // 收尾高光
        private static readonly Color SlamBottom = new Color32(255, 122, 18, 255); // 收尾底色

        [SerializeField] private TextMeshProUGUI numberText; // 主数字
        [SerializeField] private TextMeshProUGUI labelText; // 暴击或连击提示
        [SerializeField] private Image labelBackground; // 暴击标签背景
        [SerializeField] private CanvasGroup group; // 整体透明度
        private RectTransform rectangle; // 跳字根节点
        private string shownValue; // 当前显示的数字文本
        private int shownCount = -1; // 缓存的连击数
        private double roundedTotal = double.NaN; // 缓存的滚动整数
        private DamageNumberFormat totalFormat; // 缓存的滚动格式

        /// <summary>
        /// 缓存跳字根节点
        /// </summary>
        private void Awake()
        {
            rectangle = (RectTransform)transform;
        }

        /// <summary>
        /// 更新一次普通命中或暴击的视图
        /// </summary>
        internal void Draw(DamageNumberTimeline.Number number, Vector2 position, float unit, int level, DamageNumberStyle style)
        {
            float size = number.Size * unit * (number.Secondary ? 0.7f : 1); // 显示字号
            ApplyTransform(position, number.Scale, number.Rotation, number.Alpha);
            ApplyText(number.Hit.Text, level < 2 ? size * 0.8f : size, level < 2, style,
                number.Critical ? style.CriticalOutline : style.Outline,
                number.Critical ? CriticalTop : Color.white,
                number.Critical ? CriticalBottom : level == 2 ? PopBottom : NormalBottom);
            if (number.Critical && shownCount != -2)
            {
                labelText.text = "暴击";
                shownCount = -2;
            }

            ApplyLabel(number.Critical, true, size);
            roundedTotal = double.NaN;
        }

        /// <summary>
        /// 更新一次滚动总数和连击标签
        /// </summary>
        internal void Draw(DamageNumberTimeline.Total total, Vector2 position, float unit,
            DamageNumberStyle style, DamageNumberFormat format)
        {
            double rounded = DamageNumberFormatter.Round(total.Value); // 可见数值的整数状态
            if (roundedTotal != rounded || totalFormat != format)
            {
                // 科学计数在格式化时自行保留有效位
                shownValue = DamageNumberFormatter.Format(total.Value, format);
                roundedTotal = rounded;
                totalFormat = format;
            }

            float size = total.Size * unit; // 总数显示字号
            ApplyTransform(position, total.Scale, 0, total.Alpha);
            ApplyText(shownValue, size, false, style, total.Slam ? style.CriticalOutline : style.TotalOutline,
                Color.Lerp(Color.white, SlamTop, total.Gold), Color.Lerp(TotalGold, SlamBottom, total.Gold));
            if (shownCount != total.Count)
            {
                labelText.SetText("连击 ×{0}", total.Count);
                shownCount = total.Count;
            }

            ApplyLabel(true, false, size);
        }

        /// <summary>
        /// 应用局部坐标和整体变换
        /// </summary>
        private void ApplyTransform(Vector2 position, float scale, float angle, float alpha)
        {
            rectangle ??= (RectTransform)transform;
            rectangle.anchoredPosition = position;
            rectangle.localScale = new Vector3(scale, scale, 1);
            rectangle.localRotation = Quaternion.Euler(0, 0, angle);
            group.alpha = alpha;
        }

        /// <summary>
        /// 应用字体材质和上下渐变
        /// </summary>
        private void ApplyText(string value, float size, bool plain, DamageNumberStyle style,
            Material outline, Color top, Color bottom)
        {
            TMP_FontAsset font = plain ? style.PlainFont : style.NumberFont; // 当前档位字体
            Material material = plain || outline == null ? font.material : outline; // 当前档位材质
            if (numberText.font != font)
                numberText.font = font;
            if (numberText.fontSharedMaterial != material)
                numberText.fontSharedMaterial = material;
            numberText.fontSize = size;
            if (numberText.enableVertexGradient != !plain)
                numberText.enableVertexGradient = !plain;
            if (!plain)
            {
                var gradient = numberText.colorGradient; // 上一帧渐变
                if (gradient.topLeft != top || gradient.bottomLeft != bottom)
                    numberText.colorGradient = new VertexGradient(top, top, bottom, bottom);
            }

            if (numberText.text != value)
                numberText.text = value;
        }

        /// <summary>
        /// 控制暴击标签和连击提示的位置
        /// </summary>
        private void ApplyLabel(bool visible, bool critical, float size)
        {
            if (labelText.gameObject.activeSelf != visible)
                labelText.gameObject.SetActive(visible);
            bool background = visible && critical; // 是否需要红色背板
            if (labelBackground.gameObject.activeSelf != background)
                labelBackground.gameObject.SetActive(background);
            if (!visible)
                return;

            Vector2 position = new Vector2(0, size * 0.78f); // 标签中心点
            labelText.rectTransform.anchoredPosition = position;
            labelText.fontSize = size * (critical ? 0.34f : 0.3f);
            labelText.color = critical ? Color.white : TotalGold;
            if (!background)
                return;

            labelBackground.rectTransform.anchoredPosition = position;
            labelBackground.rectTransform.sizeDelta = new Vector2(size * 1.04f, size * 0.44f);
        }
    }
}
