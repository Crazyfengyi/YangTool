using UnityEngine;
using static YangTools.Demos.FlightSkill;

namespace YangTools.Demos
{
    /// <summary>
    /// 编队位置与僚机武器
    /// </summary>
    public sealed class FlightCompanion : MonoBehaviour
    {
        [SerializeField] private FlightCatalog data; // 僚机模型
        [SerializeField] private MeshFilter drone; // 僚机预制体
        [SerializeField] private MeshFilter beam; // 激光预制体
        private readonly MeshFilter[] fleet = new MeshFilter[8]; // 四架专用与四架机枪
        private readonly float[] timers = new float[8]; // 独立冷却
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
        /// 专用僚机优先 不足四架时补充进化机枪僚机
        /// </summary>
        internal void Step(FlightSquadron squad, FlightGun gun, Transform plane, FlightSkillController run, float dt)
        {
            FlightProgression skills = run.Skills;
            int slot = 0;
            angle += 125 * dt;
            if ((lightTime -= dt) <= 0)
                ray.gameObject.SetActive(false);
            for (int i = 1; i <= 4; i++)
            {
                FlightSkill skill = (FlightSkill)((int)Escort + i);
                if (skills[skill] > 0)
                    Fly(i - 1, i, slot++, plane, squad, gun, skills, dt);
            }
            int count = run.Aircraft.Escorts + (int)skills[Escort];
            if (skills.Evolved(4))
                count = Mathf.Max(count, 4 - slot);
            for (int i = 0; i < 4; i++)
            {
                if (i < count)
                    Fly(4 + i, 0, slot++, plane, squad, gun, skills, dt);
                else
                    fleet[4 + i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 按类型跟随 环绕 射击或冲撞
        /// </summary>
        private void Fly(int index, int type, int slot, Transform plane, FlightSquadron squad,
            FlightGun gun, FlightProgression skills, float dt)
        {
            MeshFilter filter = fleet[index];
            Transform body = filter.transform;
            if (type != 0)
                timers[index] -= dt;
            if ((type == 2 || type == 4) && timers[index] > 0)
                return;

            Vector3 goal = plane.position + plane.right * (slot % 2 == 0 ? -4.6f : 4.6f)
                - plane.forward * (2 + 2.1f * (slot / 2));
            if (type == 2)
                goal = plane.position + Quaternion.Euler(0, angle, 0) * Vector3.forward * 3.7f;
            if (!body.gameObject.activeSelf)
            {
                filter.sharedMesh = data.Drones[type];
                body.position = goal;
                body.gameObject.SetActive(true);
            }
            float range = type == 1 ? 20 : type == 4 ? 18 : 1.3f;
            FlightMissile enemy = type == 0 || timers[index] > 0 ? null : squad.Nearest(body.position, range: range);
            bool diving = type == 4 && enemy != null;
            if (diving)
                goal = enemy.transform.position;
            body.rotation = diving && (goal - body.position).sqrMagnitude > .001f
                ? Quaternion.LookRotation(goal - body.position) : plane.rotation;
            body.position = diving ? Vector3.MoveTowards(body.position, goal, 32 * dt)
                : Vector3.Lerp(body.position, goal, 1 - Mathf.Exp(-16 * dt));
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
            else if ((type == 2 || type == 4) && enemy != null && Vector3.Distance(body.position, enemy.transform.position) < 1.3f)
            {
                timers[index] = skills[type == 2 ? Orbit : Bomber];
                body.gameObject.SetActive(false);
                if (type == 4)
                    squad.Strike(enemy, 8, 3f, true);
                else
                    squad.Strike(enemy, enemy.Health);
            }
        }
    }
}
