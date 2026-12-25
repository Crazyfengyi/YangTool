using UnityEngine;
using static YangTools.Demos.FlightSkill;

namespace YangTools.Demos
{
    /// <summary>
    /// 编队位置与僚机武器
    /// </summary>
    public sealed class FlightCompanion : MonoBehaviour
    {
        private const int OrbitIndex = 1; // 护盾僚机在对象池中的索引
        private const int BomberIndex = 3; // 自爆僚机在对象池中的索引
        private const int EmpIndex = 4; // 电磁僚机
        private const int GunStart = 5; // 机枪僚机从第六个对象开始
        private const int Capacity = GunStart + 4; // 五架专用与四架机枪
        private const float BossRange = 30f; // 激光与自爆僚机对首领的索敌距离
        private const float FullWingSpacing = .75f; // 四排满编时收紧间距以适配竖屏
        internal const float DefenseRadius = 6f; // 防御环绕半径
        internal const float EmergencyRadius = 4.9f; // 紧急编队避开主机翼尖
        internal const float EmpRadius = 10f; // 电磁波作用半径
        internal const float EmpDuration = .48f; // 扩散特效时长

        [SerializeField] private FlightCatalog data; // 僚机模型
        [SerializeField] private MeshFilter drone; // 僚机预制体
        [SerializeField] private MeshFilter beam; // 激光预制体
        private readonly MeshFilter[] fleet = new MeshFilter[Capacity]; // 编队对象池
        private readonly float[] timers = new float[Capacity]; // 独立冷却
        private readonly Vector3[] offsets = new Vector3[Capacity]; // 相对机头方向的平滑站位
        internal readonly Vector3[] Tails = new Vector3[Capacity]; // 真实轨迹的平滑尾端
        private readonly Vector3[] from = new Vector3[Capacity]; // 切换战术时的站位
        private FlightTactics tactics; // 当前对局的战术时钟
        private float transition; // 剩余变阵时间
        private float angle; // 环绕相位
        private float lightTime; // 激光时长
        private Transform ray; // 激光体
        internal MeshFilter[] Fleet => fleet;
        internal float TimeLeft => tactics?.Remaining ?? 0;
        internal bool Evolved { get; private set; }
        internal FlightTactic Mode { get; private set; }
        internal float WaveRadius { get; private set; }
        internal float WaveTime { get; private set; }
        internal Vector3 WaveOrigin { get; private set; }

        #region 编队

        /// <summary>
        /// 启动时准备全部编队槽位
        /// </summary>
        private void Awake()
        {
            for (int i = 0; i < fleet.Length; i++)
                fleet[i] = Instantiate(drone, transform);
            ray = Instantiate(beam, transform).transform;
            Clear();
        }

        /// <summary>
        /// 收起僚机与激光
        /// </summary>
        internal void Clear()
        {
            foreach (MeshFilter body in fleet)
                body.gameObject.SetActive(false);
            ray.gameObject.SetActive(false);
            Mode = FlightTactic.Cruise;
            tactics = null;
            Evolved = false;
            transition = angle = lightTime = WaveTime = 0;
            System.Array.Clear(timers, 0, timers.Length);
        }

        /// <summary>
        /// 保留所有已获得与机型自带的僚机 按当前战术重新分配站位
        /// </summary>
        internal void Step(FlightSquadron squad, FlightGun gun, Transform plane, FlightSkillController run, float dt)
        {
            FlightProgression skills = run.Skills;
            tactics = run.Tactics;
            Evolved = skills.Evolved(4);
            if (Mode != tactics.Mode)
            {
                Mode = tactics.Mode;
                System.Array.Copy(offsets, from, Capacity);
                transition = data.Tactics.Transition;
            }
            transition = Mathf.Max(0, transition - dt);
            angle += 125 * dt;
            if ((lightTime -= dt) <= 0)
                ray.gameObject.SetActive(false);

            bool laser = skills[Laser] > 0;
            bool orbit = skills[Orbit] > 0;
            bool medic = skills[Medic] > 0;
            bool bomber = skills[Bomber] > 0;
            bool emp = skills[EmpDrone] > 0;
            int support = (laser ? 1 : 0) + (medic ? 1 : 0) + (emp ? 1 : 0);
            int guns = run.Aircraft.Escorts + (int)skills[Escort];

            // 自爆僚机排在末位 出击只影响最后一排的配对
            int count = guns + support;
            if (bomber)
                timers[BomberIndex] -= dt * tactics.Recovery;
            bool bomberReady = bomber && timers[BomberIndex] <= 0;
            Vector3 bomberOffset = Vector3.zero;
            FlightMissile target = null;
            if (bomberReady)
            {
                bomberOffset = WingOffset(count, count + 1);
                Transform body = fleet[BomberIndex].transform;
                Vector3 origin = body.gameObject.activeSelf ? body.position : plane.position + plane.rotation * bomberOffset;
                target = FindTarget(squad, origin, plane, 18);
                if (target == null && !squad.AimBoss(origin, BossRange))
                    count++;
            }

            // 机枪占据连续的内侧位置 专用僚机沿用原有的攻击顺序
            int slot = guns;
            if (laser)
                Fly(0, WingOffset(slot++, count), plane, squad, gun, skills, dt);
            if (orbit)
                Fly(OrbitIndex, Vector3.zero, plane, squad, gun, skills, dt);
            if (medic)
                Fly(2, WingOffset(slot++, count), plane, squad, gun, skills, dt);
            if (emp)
            {
                Fly(EmpIndex, WingOffset(slot, count), plane, squad, gun, skills, dt);
                EmitWave(squad, plane, skills[EmpDrone], dt);
            }
            if (bomberReady)
                Fly(BomberIndex, bomberOffset, plane, squad, gun, skills, dt, target);
            for (int i = 0; i < fleet.Length - GunStart; i++)
            {
                if (i < guns)
                    Fly(GunStart + i, WingOffset(i, count), plane, squad, gun, skills, dt);
                else
                    fleet[GunStart + i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 两翼逐排向外展开 奇数队尾沿机身中线跟随并避开护盾轨道
        /// </summary>
        private Vector3 WingOffset(int slot, int count)
        {
            if (tactics.Attacking)
            {
                // 保持机枪僚机分居两翼 中间留出主机弹道
                if (slot == count - 1 && count % 2 == 1)
                    return Vector3.back * 5.5f;
                return Vector3.right * ((slot % 2 == 0 ? -1 : 1) * (5.2f + slot / 2 * 2.35f));
            }
            if (tactics.Covering)
            {
                float degrees = (slot - (count - 1) * .5f) * 360f / count;
                float radius = Mode == FlightTactic.Defense ? DefenseRadius : EmergencyRadius;
                return Quaternion.Euler(0, degrees, 0) * Vector3.back * radius;
            }

            int row = slot / 2;
            if (slot == count - 1 && count % 2 == 1)
                return Vector3.back * (3f + 2.7f * Mathf.Max(1, row));

            float side = slot % 2 == 0 ? -1 : 1;
            float distance = count == 8 ? row * FullWingSpacing : row;
            return new Vector3(side * (4.6f + 2.3f * distance), 0, -3f - 2.7f * distance);
        }

        #endregion

        #region 僚机行动

        /// <summary>
        /// 紧急时改以主机为中心 命中至少一枚敌弹才开始冷却
        /// </summary>
        private void EmitWave(FlightSquadron squad, Transform plane, float interval, float dt)
        {
            WaveTime = Mathf.Max(0, WaveTime - dt);
            timers[EmpIndex] = Mathf.Max(0, timers[EmpIndex] - dt * tactics.ShieldRecovery);
            if (timers[EmpIndex] > 0)
                return;
            Vector3 origin = Mode == FlightTactic.Emergency ? plane.position : fleet[EmpIndex].transform.position;
            float radius = EmpRadius * tactics.Range;
            if (!squad.DisruptMissiles(origin, radius))
                return;
            timers[EmpIndex] = interval;
            WaveTime = EmpDuration;
            WaveOrigin = origin;
            WaveRadius = radius;
        }

        /// <summary>
        /// 按类型跟随 环绕 射击或冲撞
        /// </summary>
        private void Fly(int index, Vector3 offset, Transform plane, FlightSquadron squad,
            FlightGun gun, FlightProgression skills, float dt, FlightMissile enemy = null)
        {
            int type = index < GunStart ? index + 1 : 0;
            MeshFilter filter = fleet[index];
            Transform body = filter.transform;
            if (type == 1 || type == 2)
                timers[index] -= dt * (type == 2 ? tactics.ShieldRecovery : tactics.Recovery);
            if (type == 2 && timers[index] > 0)
                return;

            Vector3 goal = plane.position + plane.rotation * offset;
            if (type == 2)
                goal = plane.position + Quaternion.Euler(0, angle, 0) * Vector3.forward * 3.7f;
            if (!body.gameObject.activeSelf)
            {
                filter.sharedMesh = data.Drones[type];
                from[index] = offsets[index] = offset;
                Tails[index] = body.position = goal;
                body.gameObject.SetActive(true);
            }
            if ((type == 1 || type == 2) && timers[index] <= 0)
                enemy = FindTarget(squad, body.position, plane, type == 1 ? 20 : 1.3f);
            // 激光或护盾可能已在本帧击毁自爆僚机预选的目标
            if (type == 4 && enemy != null && !enemy.Active)
                enemy = FindTarget(squad, body.position, plane, 18);
            bool boss = (type == 1 || type == 4) && squad.AimBoss(body.position, BossRange)
                && (tactics.Attacking || enemy == null || !tactics.Covering &&
                    Vector3.Distance(enemy.transform.position, plane.position) > 10);
            bool diving = type == 4 && (enemy != null || boss);
            if (diving)
                goal = boss ? squad.Boss.Position : enemy.transform.position;
            body.rotation = diving && (goal - body.position).sqrMagnitude > .001f
                ? Quaternion.LookRotation(goal - body.position) : plane.rotation;
            Move(index, plane, offset, goal, diving, dt);
            float drag = tactics.Attacking ? 4 : 6;
            Tails[index] = Vector3.Lerp(Tails[index], body.position, 1 - Mathf.Exp(-drag * dt));
            if (type == 0)
            {
                Shoot(index, body, plane, squad, gun, skills, dt);
                return;
            }
            if (timers[index] > 0)
                return;

            if (diving && boss)
            {
                if (squad.Boss.Hit(body.position, .6f, 8, tactics.Attacking))
                {
                    timers[index] = skills[Bomber];
                    body.gameObject.SetActive(false);
                }
                return;
            }
            if (type == 1 && (enemy != null || boss))
            {
                timers[index] = skills[Laser];
                Vector3 delta = (boss ? squad.Boss.Position : enemy.transform.position) - body.position;
                ray.position = body.position + delta * .5f;
                ray.rotation = delta.sqrMagnitude > .001f ? Quaternion.LookRotation(delta) : plane.rotation;
                ray.localScale = new Vector3(.09f,.09f,delta.magnitude * .5f);
                ray.gameObject.SetActive(true);
                lightTime = .14f;
                if (boss)
                    squad.Boss.Hit(squad.Boss.Position, 0, 5, tactics.Attacking);
                else
                    squad.Strike(enemy, 5);
            }
            else if ((type == 2 || diving) && enemy != null && Vector3.Distance(body.position, enemy.transform.position) < 1.3f * tactics.Range)
            {
                timers[index] = skills[type == 2 ? Orbit : Bomber];
                body.gameObject.SetActive(false);
                if (type == 4)
                    squad.Strike(enemy, 8, 3f, true);
                else
                    squad.Strike(enemy, enemy.Health);
            }
        }

        /// <summary>
        /// 防御和紧急状态在僚机射程内优先保护主机
        /// </summary>
        private FlightMissile FindTarget(FlightSquadron squad, Vector3 origin, Transform plane, float range)
        {
            return squad.Nearest(origin, range: range * tactics.Range,
                priority: tactics.Covering ? plane.position : null);
        }

        /// <summary>
        /// 机枪按战术独立瞄准 发射后的子弹保持直线飞行
        /// </summary>
        private void Shoot(int index, Transform body, Transform plane, FlightSquadron squad,
            FlightGun gun, FlightProgression skills, float dt)
        {
            float rate = 5f * (1 + skills[Rapid] * .01f);
            if (tactics.Attacking || Mode == FlightTactic.Emergency)
                rate *= 1.5f;
            Vector3 direction = plane.forward;
            if (tactics.Attacking && squad.AimBoss(body.position, gun.Range))
                direction = squad.Boss.Position - body.position;
            else if (tactics.Covering)
            {
                FlightMissile target = squad.Nearest(body.position, range: gun.Range * tactics.Range, preferVisible: true);
                if (target != null)
                    direction = target.transform.position - body.position;
            }
            if (direction.sqrMagnitude > .0001f)
                body.rotation = Quaternion.LookRotation(direction);
            if (FlightGun.ReadyToFire(ref timers[index], rate, dt))
                gun.Launch(body.position, body.rotation, skills, tactics.Attacking, tactics.Range);
        }

        /// <summary>
        /// 出击与环绕使用世界坐标 队内换位使用机身坐标以保持转弯时两翼对称
        /// </summary>
        private void Move(int index, Transform plane, Vector3 offset, Vector3 goal, bool diving, float dt)
        {
            Transform body = fleet[index].transform;
            if (diving)
            {
                body.position = Vector3.MoveTowards(body.position, goal, 32 * dt);
                offsets[index] = Quaternion.Inverse(plane.rotation) * (body.position - plane.position);
                return;
            }

            float blend = 1 - Mathf.Exp(-16 * dt);
            if (index == OrbitIndex)
            {
                body.position = Vector3.Lerp(body.position, goal, blend);
                return;
            }

            offsets[index] = transition > 0
                ? Vector3.Lerp(from[index], offset, Mathf.SmoothStep(0, 1, 1 - transition / data.Tactics.Transition))
                : Vector3.Lerp(offsets[index], offset, blend);
            body.position = plane.position + plane.rotation * offsets[index];
        }

        #endregion
    }
}
