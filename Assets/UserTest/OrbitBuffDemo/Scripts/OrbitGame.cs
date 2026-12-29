using UnityEngine;
using UnityEngine.InputSystem;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 驱动轨道战斗并将指针位置转换为轮盘角度
    /// </summary>
    public sealed class OrbitGame : MonoBehaviour
    {
        [SerializeField] private OrbitRules rules = new OrbitRules(); // 局内参数
        [SerializeField] private Camera gameCamera; // 正交相机
        [SerializeField] private MeshFilter ground; // 场地
        [SerializeField] private MeshFilter moving; // 动态切面
        [SerializeField] private OrbitHud hud; // 操作界面
        [SerializeField] private AudioSource speaker; // 战斗音效
        private OrbitRun run; // 单局状态
        private OrbitView view; // 合批绘制
        private AudioClip[] sounds; // 短提示音
        private bool dragging; // 当前是否持有轮盘
        private float previousAngle, preview; // 触点角度和大厅时钟

        /// <summary>
        /// 初始化已绑定的场景资源
        /// </summary>
        private void Start()
        {
            run = new OrbitRun(rules);
            view = new OrbitView(ground, moving);
            sounds = new[] { Tone(510, 160, .075f), Tone(540, 810, .1f), Tone(520, 1120, .22f),
                Tone(620, 1380, .42f), Tone(180, 56, .21f) };
            run.Sound = PlayTone;
            hud.Connect(run);
            Resize();
            view.Draw(run, 0);
        }

        /// <summary>
        /// 使用与画布扩展策略相同的设计尺寸
        /// </summary>
        private void Resize()
        {
            float scale = Mathf.Max(640f, 360f / gameCamera.aspect);
            if (!Mathf.Approximately(gameCamera.orthographicSize, scale)) gameCamera.orthographicSize = scale;
        }

        /// <summary>
        /// 以短步长推进战斗并在三选一期间冻结游戏时钟
        /// </summary>
        private void Update()
        {
            Resize();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) run.Pause();
            if (run.State == Phase.Lobby) preview += Time.unscaledDeltaTime;
            float elapsed = Mathf.Min(Time.deltaTime, .12f);
            float turn = ReadTurn();
            int steps = Mathf.Max(1, Mathf.CeilToInt(elapsed * 60));
            for (int i = 0; i < steps && run.State == Phase.Battle; i++)
            {
                run.Wheel.Angle = Mathf.Repeat(run.Wheel.Angle + turn / steps, Mathf.PI * 2);
                run.Tick(elapsed / steps);
            }
            view.Draw(run, preview);
            hud.Refresh();
        }

        /// <summary>
        /// 拖动通过角度差驱动并允许越过正负一百八十度边界
        /// </summary>
        private float ReadTurn()
        {
            var touch = Touchscreen.current?.primaryTouch;
            bool touching = touch != null && touch.press.isPressed;
            Pointer pointer = Pointer.current;
            if (run.State != Phase.Battle || !touching && (pointer == null || !pointer.press.isPressed))
            {
                dragging = false;
                return 0;
            }
            Vector2 screen = touching ? touch.position.ReadValue() : pointer.position.ReadValue();
            Vector2 point = gameCamera.ScreenToWorldPoint(screen);
            float angle = Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg;
            if (!dragging)
            {
                dragging = point.sqrMagnitude <= 337 * 337;
                previousAngle = angle;
            }
            if (!dragging) return 0;
            float delta = Mathf.DeltaAngle(previousAngle, angle);
            previousAngle = angle;
            return point.sqrMagnitude < 24 * 24 ? 0 : delta * Mathf.Deg2Rad;
        }

        /// <summary>
        /// 生成带衰减包络的电子提示音
        /// </summary>
        private static AudioClip Tone(float from, float to, float duration)
        {
            const int rate = 22050;
            float[] data = new float[(int)(rate * duration)];
            float phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / data.Length;
                phase += Mathf.Lerp(from, to, t) * Mathf.PI * 2 / rate;
                data[i] = Mathf.Sin(phase) * (1 - t) * (1 - t) * Mathf.Min(i / 50f, 1);
            }
            var clip = AudioClip.Create("Orbit tone", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// 射击声降低音量以便听清升级与警报
        /// </summary>
        private void PlayTone(int index) => speaker.PlayOneShot(sounds[index], index == 0 ? .09f : .28f);

        /// <summary>
        /// 应用切到后台时保护当前战斗
        /// </summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused && run?.State == Phase.Battle) run.Pause();
        }

        /// <summary>
        /// 销毁生命周期内生成的视听资源
        /// </summary>
        private void OnDestroy()
        {
            view?.Dispose();
            if (sounds == null) return;
            foreach (var clip in sounds) Destroy(clip);
        }
    }
}
