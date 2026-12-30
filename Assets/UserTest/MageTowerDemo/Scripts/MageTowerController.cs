using UnityEngine;
using UnityEngine.InputSystem;

namespace MageTowerDemo
{
    /// <summary>
    /// 处理浮空核心 移动与镜头跟随
    /// </summary>
    public sealed class MageTowerController : MonoBehaviour
    {
        [SerializeField] private Transform keep, crown, runes, levitation; // 塔身 水晶 符文与浮石
        [SerializeField] private Camera view; // 战场相机
        internal Vector2 origin, stick; // 动态摇杆坐标
        internal bool dragging; // 是否操作摇杆
        private Vector3 cameraOrigin; // 初始镜头
        private float hover; // 浮动高度

        /// <summary>
        /// 记录初始相机位置
        /// </summary>
        private void Awake() => cameraOrigin = view.transform.position;

        /// <summary>
        /// 重置移动
        /// </summary>
        internal void ResetTower()
        {
            transform.position = Vector3.zero;
            view.transform.position = cameraOrigin;
            dragging = false;
            hover = 0;
        }

        /// <summary>
        /// 记录摇杆中心
        /// </summary>
        internal void Drag(Vector2 position)
        {
            dragging = true;
            origin = position;
        }

        /// <summary>
        /// 读取摇杆与键盘 推进悬浮表现
        /// </summary>
        internal void Step(MageTowerGameController game, Vector2 point, float dt)
        {
            stick = dragging ? Vector2.ClampMagnitude(point - origin, 110) : Vector2.zero;
            if (game.mobile)
            {
                Vector3 move = new Vector3(stick.x, 0, -stick.y) / 110;
                var k = Keyboard.current;
                if (k != null)
                {
                    move.x += k.dKey.ReadValue() - k.aKey.ReadValue();
                    move.z += k.wKey.ReadValue() - k.sKey.ReadValue();
                }
                transform.position = Vector3.ClampMagnitude(transform.position + Vector3.ClampMagnitude(move, 1) * (dt * 3.85f), 9);
            }
            hover = Mathf.MoveTowards(hover, game.mobile ? .58f : 0, dt * 2);
            float t = game.elapsed;
            keep.localPosition = Vector3.up * hover;
            crown.localPosition = Vector3.up * (hover + .11f * Mathf.Sin(t * 3));
            crown.localRotation = Quaternion.Euler(0, t * 52, 0);
            runes.localRotation = Quaternion.Euler(0, -t * 19, 0);
            levitation.gameObject.SetActive(game.mobile);
            levitation.localRotation = Quaternion.Euler(0, t * 72, 0);
            float aspect = view.aspect;
            view.orthographicSize = Mathf.Max(14.2f, 8 / aspect);
            view.transform.position = Vector3.Lerp(view.transform.position, cameraOrigin + transform.position, 1 - Mathf.Exp(-dt * 8));
        }
    }
}
