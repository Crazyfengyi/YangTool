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
        private const int GunStart = 4; // 机枪僚机从第五个对象开始

        [SerializeField] private FlightCatalog data; // 僚机模型
        [SerializeField] private MeshFilter drone; // 僚机预制体
        [SerializeField] private MeshFilter beam; // 激光预制体
        private readonly MeshFilter[] fleet = new MeshFilter[8]; // 四架专用与四架机枪
        private readonly float[] timers = new float[8]; // 独立冷却
        private readonly Vector3[] offsets = new Vector3[8]; // 相对机头方向的平滑站位
        private float angle; // 环绕相位
        private float lightTime; // 激光时长
        private Transform ray; // 激光体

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
            angle = lightTime = 0;
            System.Array.Clear(timers, 0, timers.Length);
        }

        /// <summary>
        /// 按已获得的僚机计算进化补位并按实际在队数量排列两翼
        /// </summary>
        internal void Step(FlightSquadron squad, FlightGun gun, Transform plane, FlightSkillController run, float dt)
        {
            FlightProgression skills = run.Skills;
            angle += 125 * dt;
            if ((lightTime -= dt) <= 0)
                ray.gameObject.SetActive(false);

            bool laser = skills[Laser] > 0;
            bool orbit = skills[Orbit] > 0;
            bool medic = skills[Medic] > 0;
            bool bomber = skills[Bomber] > 0;
            int support = (laser ? 1 : 0) + (medic ? 1 : 0);
            int guns = run.Aircraft.Escorts + (int)skills[Escort];
            if (skills.Evolved(4))
                guns = Mathf.Max(guns, 4 - support - (orbit ? 1 : 0) - (bomber ? 1 : 0));

            // 自爆僚机排在末位 出击只影响最后一排的配对
            int count = guns + support;
            if (bomber)
                timers[BomberIndex] -= dt;
            bool bomberReady = bomber && timers[BomberIndex] <= 0;
            Vector3 bomberOffset = Vector3.zero;
            FlightMissile target = null;
            if (bomberReady)
            {
                bomberOffset = WingOffset(count, count + 1);
                Transform body = fleet[BomberIndex].transform;
                Vector3 origin = body.gameObject.activeSelf ? body.position : plane.position + plane.rotation * bomberOffset;
                target = squad.Nearest(origin, range: 18);
                if (target == null)
                    count++;
            }

            // 机枪占据连续的内侧位置 专用僚机沿用原有的攻击顺序
            int slot = guns;
            if (laser)
                Fly(0, WingOffset(slot++, count), plane, squad, gun, skills, dt);
            if (orbit)
                Fly(OrbitIndex, Vector3.zero, plane, squad, gun, skills, dt);
            if (medic)
                Fly(2, WingOffset(slot, count), plane, squad, gun, skills, dt);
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
        private static Vector3 WingOffset(int slot, int count)
        {
            int row = slot / 2;
            if (slot == count - 1 && count % 2 == 1)
                return Vector3.back * (3f + 2.7f * Mathf.Max(1, row));

            float side = slot % 2 == 0 ? -1 : 1;
            return new Vector3(side * (4.6f + 2.3f * row), 0, -3f - 2.7f * row);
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
                timers[index] -= dt;
            if (type == 2 && timers[index] > 0)
                return;

            Vector3 goal = plane.position + plane.rotation * offset;
            if (type == 2)
                goal = plane.position + Quaternion.Euler(0, angle, 0) * Vector3.forward * 3.7f;
            if (!body.gameObject.activeSelf)
            {
                filter.sharedMesh = data.Drones[type];
                offsets[index] = offset;
                body.position = goal;
                body.gameObject.SetActive(true);
            }
            if ((type == 1 || type == 2) && timers[index] <= 0)
                enemy = squad.Nearest(body.position, range: type == 1 ? 20 : 1.3f);
            // 激光或护盾可能已在本帧击毁自爆僚机预选的目标
            if (type == 4 && enemy != null && !enemy.Active)
                enemy = squad.Nearest(body.position, range: 18);
            bool diving = type == 4 && enemy != null;
            if (diving)
                goal = enemy.transform.position;
            body.rotation = diving && (goal - body.position).sqrMagnitude > .001f
                ? Quaternion.LookRotation(goal - body.position) : plane.rotation;
            Move(index, plane, offset, goal, diving, dt);
            if (type == 0)
            {
                float rate = 5f * (1 + skills[Rapid] * .01f);
                if (FlightGun.ReadyToFire(ref timers[index], rate, dt))
                    gun.Launch(body.position, plane.rotation, skills);
                return;
            }
            if (timers[index] > 0)
                return;

            if (type == 1 && enemy != null)
            {
                timers[index] = skills[Laser];
                Vector3 delta = enemy.transform.position - body.position;
                ray.position = body.position + delta * .5f;
                ray.rotation = delta.sqrMagnitude > .001f ? Quaternion.LookRotation(delta) : plane.rotation;
                ray.localScale = new Vector3(.09f,.09f,delta.magnitude * .5f);
                ray.gameObject.SetActive(true);
                lightTime = .14f;
                squad.Strike(enemy, 5);
            }
            else if ((type == 2 || diving) && enemy != null && Vector3.Distance(body.position, enemy.transform.position) < 1.3f)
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

            offsets[index] = Vector3.Lerp(offsets[index], offset, blend);
            body.position = plane.position + plane.rotation * offsets[index];
        }
    }
}
