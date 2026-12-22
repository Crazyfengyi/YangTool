using UnityEngine;

/// <summary>
/// 控制西游卡牌的悬停倾斜与各层闪膜
/// </summary>
public sealed class JourneyCard : MonoBehaviour
{
    private static readonly int FoilEnabled = Shader.PropertyToID("_FoilEnabled"); // 单卡反光开关
    private const float MaxYaw = 30f; // 水平最大角度
    private const float MaxPitch = 20f; // 竖直最大角度

    [SerializeField] private Renderer[] foilLayers; // 可反光的图层
    [SerializeField] private float phase; // 自动旋转相位
    private Vector3 home; // 初始位置
    private Vector3 originalScale; // 初始大小
    private Quaternion front; // 初始正面
    private Vector2 tilt; // 当前俯仰与偏航
    private MaterialPropertyBlock properties; // 实例材质参数

    /// <summary>
    /// 保存预制体的正面姿态
    /// </summary>
    private void Awake()
    {
        home = transform.localPosition;
        front = transform.localRotation;
        originalScale = transform.localScale;
        properties = new MaterialPropertyBlock();
    }

    /// <summary>
    /// 切换当前实例的局部反光
    /// </summary>
    public void SetFoil(bool enabledFoil)
    {
        foreach (Renderer layer in foilLayers)
        {
            if (!layer) continue;
            layer.GetPropertyBlock(properties);
            properties.SetFloat(FoilEnabled, enabledFoil ? 1f : 0f);
            layer.SetPropertyBlock(properties);
        }
    }

    /// <summary>
    /// 根据拖动量和空闲状态更新卡牌姿态
    /// </summary>
    public void Animate(bool hover, bool drag, Vector2 delta, bool autoRotate, bool paused)
    {
        float ease = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f);
        if (drag)
        {
            tilt.x = Mathf.Clamp(tilt.x + delta.y * 90f, -MaxPitch, MaxPitch);
            tilt.y = Mathf.Clamp(tilt.y - delta.x * 90f, -MaxYaw, MaxYaw);
        }
        else if (!paused || hover)
        {
            float t = Time.unscaledTime * 0.85f + phase;
            Vector2 target = autoRotate && !hover ? new Vector2(7f * Mathf.Sin(t * 0.8f), 17f * Mathf.Sin(t)) : Vector2.zero;
            tilt = Vector2.Lerp(tilt, target, ease);
        }
        transform.localRotation = front * Quaternion.Euler(tilt.x, tilt.y, 0);
        transform.localScale = Vector3.Lerp(transform.localScale, originalScale * (hover ? 1.12f : 1f), ease);
        transform.localPosition = Vector3.Lerp(transform.localPosition, home + (hover ? new Vector3(0, 0.06f, -0.22f) : Vector3.zero), ease);
    }
}
