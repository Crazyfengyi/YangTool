using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 管理驻守塔的水晶与符文动画
    /// </summary>
    public sealed class MageTowerController : MonoBehaviour
    {
        [SerializeField] private Transform keep, crown, runes, levitation; // 塔身 水晶 符文与浮石
        [SerializeField] private Camera view; // 战场相机

        /// <summary>
        /// 所有模式均固定在法阵中心
        /// </summary>
        internal void ResetTower()
        {
            transform.position = Vector3.zero;
            keep.localPosition = Vector3.zero;
            levitation.gameObject.SetActive(false);
            Step(0);
        }

        /// <summary>
        /// 按战斗时间播放装饰动画并适配竖屏视野
        /// </summary>
        internal void Step(float elapsed)
        {
            crown.localPosition = Vector3.up * (.11f * Mathf.Sin(elapsed * 3));
            crown.localRotation = Quaternion.Euler(0, elapsed * 52, 0);
            runes.localRotation = Quaternion.Euler(0, -elapsed * 19, 0);
            view.orthographicSize = Mathf.Max(14.2f, 8 / view.aspect);
        }
    }
}
