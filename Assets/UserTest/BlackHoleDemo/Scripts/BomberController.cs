using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 控制悬停飞行 姿态和自动投弹
    /// </summary>
    public sealed partial class BomberController : MonoBehaviour
    {
        private const int RingCount = 6; // 环形弹数量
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
        [SerializeField] private Transform kegPrefab; // 连锁炸药桶
        [SerializeField] private Rigidbody melonPiece; // 西瓜切块
        [SerializeField] private Rigidbody orangePiece; // 橙片切块
        [SerializeField] private Rigidbody pineapplePiece; // 菠萝切块
        [SerializeField] private UpgradeRule[] upgrades =
        {
            new UpgradeRule(20, 5), new UpgradeRule(60, 7), new UpgradeRule(120, 8),
            new UpgradeRule(220, 10), new UpgradeRule(350, 10)
        }; // 五次武器升级条件
        private FruitDebris debris; // 立体碎块池
        private PowderChain chain; // 本局引爆队列
        private int stage; // 当前武器等级
        private float stageTime; // 本档已使用的游戏时间
        private float durationScale; // 按回合长度缩放升级间隔
        private int combo; // 连续命中次数
        private float grace; // 连击有效时间
        private Transform[] racks = new Transform[4]; // 翼下挂弹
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
            chain = new PowderChain(kegPrefab);
            debris = new FruitDebris(melonPiece, orangePiece, pineapplePiece);
            for (int i = 0; i < racks.Length; i++)
            {
                Transform rack = Instantiate(bombPrefab, airframe).transform;
                rack.localPosition = new Vector3((i % 2 == 0 ? -1 : 1) * (1.45f + i / 2 * 1.2f), -.35f, .12f);
                rack.localRotation = Quaternion.Euler(-90, 0, 0);
                rack.localScale *= 1.95f;
                racks[i] = rack;
            }
            sight = Instantiate(sightPrefab);
            bombs = new BombProjectile[(Mathf.CeilToInt(fallTime / interval) + 2) * (RingCount + 1)];
            for (int i = 0; i < bombs.Length; i++)
            {
                bombs[i] = Instantiate(bombPrefab);
                bombs[i].gameObject.SetActive(false);
            }
            blasts = new ExplosionController[(Mathf.CeilToInt(ExplosionController.Lifetime / interval) + 1) * (RingCount + 1) + 8];
            for (int i = 0; i < blasts.Length; i++)
            {
                blasts[i] = Instantiate(blastPrefab);
                blasts[i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 重置航向和飞机位置并清空前一局的所有效果
        /// </summary>
        internal void ResetFlight(bool active, Vector3 start, int duration, Vector2[] barrels, bool preview)
        {
            StopFlight();
            foreach (ExplosionController blast in blasts) blast.gameObject.SetActive(false);
            nextBomb = nextBlast = 0;
            chain.Configure(barrels);
            chain.Reset(active || preview);
            debris.Clear();
            stage = combo = 0;
            stageTime = 0;
            durationScale = duration / 60f;
            ApplyWeapon();
            cooldown = heading = bank = grace = 0;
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
            chain.Stop();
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
            grace -= dt;
            if (cooldown <= 0)
            {
                Fire(p - Vector3.up * .24f);
                cooldown += interval;
            }
            int total = 0;
            int barrels = 0;
            Vector3 center = Vector3.zero;
            for (int i = 0; i < chain.Count; i++)
            {
                if (!chain.Tick(i, dt, out Vector3 point)) continue;
                barrels++;
                total += Blast(point, 1.42f, level, follow, ref center);
            }
            foreach (BombProjectile bomb in bombs)
            {
                if (!bomb.gameObject.activeSelf || !bomb.Step(out Vector3 point)) continue;
                bomb.gameObject.SetActive(false);
                total += Blast(point, bomb.Power, level, follow, ref center);
                if (bomb.Cluster) Spread(point + Vector3.up * .45f, 2.05f, .76f, .36f, 5);
            }
            if (total > 0 || barrels > 0)
            {
                combo = grace > 0 ? combo + 1 : 1;
                grace = interval + .6f;
                follow.Shake(total + barrels * 3);
                hud.ShowBonus(total > 0 ? center / total : p - Vector3.up * altitude, total, combo, barrels);
            }
            return total;
        }

        /// <summary>
        /// 保持移动方向与摇杆一致并让机身平滑转向和悬浮
        /// </summary>
        private void Update()
        {
            debris.Tick();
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
            left.emitting = right.emitting = moving || stage >= 3;
        }
    }
}
