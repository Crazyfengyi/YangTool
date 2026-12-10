using UnityEngine;

/// <summary>
/// 驱动模型穿过窗口边缘以展示遮挡效果
/// </summary>
public class StencilCardMotion : MonoBehaviour
{
    [SerializeField] private float speed = 1f; // 运动速度
    [SerializeField] private float amplitude = 0.8f; // 水平运动幅度
    private Vector3 initialPosition; // 初始位置

    /// <summary>
    /// 记录模型初始位置
    /// </summary>
    private void Awake()
    {
        initialPosition = transform.localPosition;
    }

    /// <summary>
    /// 更新模型位置和旋转
    /// </summary>
    private void Update()
    {
        transform.localPosition = initialPosition + Vector3.right * (Mathf.Sin(Time.time * speed) * amplitude);
        transform.localRotation = Quaternion.Euler(0f, Time.time * speed * 35f, 0f);
    }
}
