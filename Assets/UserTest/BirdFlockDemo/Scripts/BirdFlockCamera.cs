using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 斜俯视跟随鸟群并根据群体展开程度调整视距
    /// </summary>
    public sealed class BirdFlockCamera : MonoBehaviour
    {
        [SerializeField] private BirdFlockManager flock; // 跟随的鸟群
        [SerializeField] private Camera view; // 场景相机
        [SerializeField, Range(10f, 65f)] private float pitch = 14f; // 俯视角度
        [SerializeField, Min(.1f)] private float response = 4f; // 跟随速度
        [SerializeField, Min(1f)] private float distance = 16f; // 基础视距
        private bool initialized; // 首帧直接就位

        /// <summary>
        /// 在所有小鸟移动后更新观察位置
        /// </summary>
        private void LateUpdate()
        {
            if (!flock || !view)
                return;

            Quaternion rotation = Quaternion.Euler(pitch, -22f, 0f);
            float range = Mathf.Max(distance, flock.Spread * 4.8f) / Mathf.Min(1f, view.aspect);
            Vector3 position = flock.Center - rotation * Vector3.forward * range;
            float t = initialized ? 1f - Mathf.Exp(-response * Time.deltaTime) : 1f;
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, position, t), rotation);
            initialized = true;
        }
    }
}
