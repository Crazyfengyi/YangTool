using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 控制悬停飞行 姿态和自动投弹
    /// </summary>
    public sealed class BomberController : MonoBehaviour
    {
        [SerializeField] private Transform airframe; // 机身
        [SerializeField] private Transform propeller; // 螺旋桨
        [SerializeField] private TrailRenderer left; // 左翼气流
        [SerializeField] private TrailRenderer right; // 右翼气流
        [SerializeField] private Transform sightPrefab; // 地面瞄准圈
        [SerializeField] private BombProjectile bombPrefab; // 炸弹
        [SerializeField] private ExplosionController blastPrefab; // 爆炸
        [SerializeField, Min(5)] private float altitude = 6f; // 飞行高度
        [SerializeField, Min(.1f)] private float speed = 3.2f; // 最大移速
        [SerializeField, Min(1)] private float turnSpeed = 360f; // 每秒转向角度
        [SerializeField, Min(.15f)] private float interval = .65f; // 投弹间隔
        [SerializeField, Min(.1f)] private float fallTime = .45f; // 落地耗时
        private Transform sight; // 当前落点
        private BombProjectile[] bombs; // 在途炸弹池
        private ExplosionController[] blasts; // 爆炸池
        private int nextBomb; // 下次发射索引
        private int nextBlast; // 下次爆炸索引
        private float cooldown; // 距下次投放的时间
        private float heading; // 当前机头方向
        private float bank; // 机身侧倾
        private Vector3 input; // 当前移动方向

        /// <summary>
        /// 根据下落时间预留足够的在途实例
        /// </summary>
        private void Awake()
        {
            sight = Instantiate(sightPrefab);
            float diameter = blastPrefab.Radius * 2.45f;
            sight.localScale = new Vector3(diameter, diameter, 1);
            bombs = new BombProjectile[Mathf.CeilToInt(fallTime / interval) + 1];
            for (int i = 0; i < bombs.Length; i++)
            {
                bombs[i] = Instantiate(bombPrefab);
                bombs[i].gameObject.SetActive(false);
            }
            blasts = new ExplosionController[Mathf.CeilToInt(ExplosionController.Lifetime / interval) + 1];
            for (int i = 0; i < blasts.Length; i++)
            {
                blasts[i] = Instantiate(blastPrefab);
                blasts[i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 重置航向和飞机位置并清空前一局的所有效果
        /// </summary>
        internal void ResetFlight(bool active, Vector3 start)
        {
            StopFlight();
            foreach (ExplosionController blast in blasts) blast.gameObject.SetActive(false);
            nextBomb = nextBlast = 0;
            cooldown = heading = bank = 0;
            transform.SetPositionAndRotation(new Vector3(start.x, altitude, start.z), Quaternion.identity);
            airframe.localPosition = Vector3.zero;
            airframe.localRotation = Quaternion.identity;
            airframe.gameObject.SetActive(active);
            sight.position = new Vector3(start.x, .02f, start.z);
            sight.gameObject.SetActive(active);
            left.Clear();
            right.Clear();
        }

        /// <summary>
        /// 结算后回收在途炸弹并允许最后一次爆炸播完
        /// </summary>
        internal void StopFlight()
        {
            input = Vector3.zero;
            left.emitting = right.emitting = false;
            sight.gameObject.SetActive(false);
            foreach (BombProjectile bomb in bombs) bomb.gameObject.SetActive(false);
        }

        /// <summary>
        /// 以固定步长推进飞机并结算每枚炸弹的唯一命中
        /// </summary>
        internal int Step(Vector3 direction, BlackHoleLevel level, BlackHoleCamera follow, BlackHoleHUD hud)
        {
            float dt = Time.fixedDeltaTime;
            input = direction;
            Vector3 p = transform.position + direction * (speed * dt);
            p.x = Mathf.Clamp(p.x, .55f - BlackHoleLevel.HalfWidth, BlackHoleLevel.HalfWidth - .55f);
            p.z = Mathf.Clamp(p.z, .55f - BlackHoleLevel.HalfLength, BlackHoleLevel.HalfLength - .55f);
            transform.position = p;
            sight.position = new Vector3(p.x, .02f, p.z);
            cooldown -= dt;
            if (cooldown <= 0)
            {
                bombs[nextBomb].Drop(p - Vector3.up * .24f);
                nextBomb = (nextBomb + 1) % bombs.Length;
                cooldown += interval;
            }
            int total = 0;
            foreach (BombProjectile bomb in bombs)
            {
                if (!bomb.gameObject.activeSelf || !bomb.Step(fallTime, out Vector3 point)) continue;
                bomb.gameObject.SetActive(false);
                int hits = blasts[nextBlast].Detonate(point, level, follow.transform);
                nextBlast = (nextBlast + 1) % blasts.Length;
                if (hits > 0)
                {
                    follow.Shake(hits);
                    hud.ShowBonus(point, hits);
                    total += hits;
                }
            }
            return total;
        }

        /// <summary>
        /// 保持移动方向与摇杆一致并让机身平滑转向和悬浮
        /// </summary>
        private void Update()
        {
            if (!airframe.gameObject.activeSelf) return;
            float dt = Time.deltaTime;
            bool moving = input.sqrMagnitude > .0001f;
            float target = moving ? Mathf.Atan2(input.x, input.z) * Mathf.Rad2Deg : heading;
            float turn = Mathf.Clamp(Mathf.DeltaAngle(heading, target) / 45f, -1, 1);
            heading = Mathf.MoveTowardsAngle(heading, target, turnSpeed * dt);
            bank = Mathf.Lerp(bank, -turn * 27, 1 - Mathf.Exp(-9 * dt));
            transform.rotation = Quaternion.Euler(0, heading, 0);
            airframe.localRotation = Quaternion.Euler(0, 0, bank);
            airframe.localPosition = Vector3.up * (.085f * Mathf.Sin(Time.time * 3.6f));
            propeller.Rotate(0, 0, 1490 * dt);
            left.emitting = right.emitting = moving;
        }
    }
}
