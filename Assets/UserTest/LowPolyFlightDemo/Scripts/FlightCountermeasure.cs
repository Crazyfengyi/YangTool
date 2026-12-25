using System.Collections.Generic;
using UnityEngine;
using static YangTools.Demos.FlightSkill;

namespace YangTools.Demos
{
    /// <summary>
    /// 管理诱饵 友方追踪弹及幻影残像
    /// </summary>
    public sealed class FlightCountermeasure : MonoBehaviour
    {
        [SerializeField] private FlightCatalog data; // 模型配置
        [SerializeField] private MeshFilter rocket; // 友方导弹预制体
        [SerializeField] private MeshFilter effect; // 特效预制体

        internal MeshFilter EffectPrefab => effect;

        /// <summary>
        /// 一枚可回收的友方追踪弹
        /// </summary>
        private sealed class HunterShot
        {
            internal Transform Body; // 模型
            internal FlightMissile Target; // 目标
            internal int Serial; // 锁定时的发射代次
            internal float Life; // 剩余飞行时长
            internal bool Small; // 是否为分裂子弹
        }

        private readonly List<HunterShot> rockets = new(); // 友弹池
        private readonly Transform[] ghosts = new Transform[5]; // 幻影
        private readonly HashSet<FlightMissile> assigned = new(); // 本轮已锁定目标
        private Transform bait; // 热诱弹
        private Transform decoy; // 分身
        private Transform ring; // 能量护盾
        private Transform pulse; // 脉冲
        private float pulseClock; // 脉冲进度
        private float pulseSize; // 脉冲半径
        private float salvo; // 发射间隔
        private float storm; // 风暴计时
        private float lure; // 热诱弹间隔
        private float baitTime; // 诱饵时间
        private float decoyTime; // 分身时间
        private float trail; // 残影进度
        private int cursor; // 残影下标

        /// <summary>
        /// 复用预制体建立各项能力的表现节点
        /// </summary>
        private void Awake()
        {
            ring = Create(data.Ring);
            pulse = Create(data.Ring);
            bait = Create(data.Bait);
            decoy = Create(data.Ghost);
            for (int i = 0; i < ghosts.Length; i++)
                ghosts[i] = Create(data.Ghost);
            Clear();
        }

        /// <summary>
        /// 实例化已配置渲染组件的特效
        /// </summary>
        private Transform Create(Mesh mesh)
        {
            MeshFilter instance = Instantiate(effect, transform);
            instance.sharedMesh = mesh;
            return instance.transform;
        }

        /// <summary>
        /// 收回全部武器与临时效果
        /// </summary>
        internal void Clear()
        {
            foreach (Transform item in transform)
                item.gameObject.SetActive(false);
            salvo = storm = lure = baitTime = decoyTime = pulseClock = trail = 0;
        }

        /// <summary>
        /// 诱导附近导弹飞向替代目标
        /// </summary>
        internal Vector3 Aim(Vector3 origin, Vector3 player)
        {
            if (decoyTime > 0 && Vector3.Distance(origin, decoy.position) < 25)
                return decoy.position;
            return baitTime > 0 ? bait.position : player;
        }

        /// <summary>
        /// 保留躲避时的飞机姿态
        /// </summary>
        internal void LeaveDecoy(Transform plane, float duration)
        {
            if (duration <= 0)
                return;
            decoyTime = duration;
            decoy.SetPositionAndRotation(plane.position, plane.rotation);
            decoy.gameObject.SetActive(true);
        }

        /// <summary>
        /// 触发能量环
        /// </summary>
        internal void Wave(Vector3 origin, float size)
        {
            pulse.position = origin;
            pulseSize = size;
            pulseClock = .38f;
        }

        /// <summary>
        /// 发射或复用一枚友方导弹
        /// </summary>
        internal void Launch(Vector3 origin, Quaternion rotation, FlightMissile target, bool small = false)
        {
            HunterShot shot = rockets.Find(s => !s.Body.gameObject.activeSelf);
            if (shot == null)
            {
                shot = new HunterShot { Body = Instantiate(rocket, transform).transform };
                rockets.Add(shot);
            }
            shot.Life = small ? 2 : 4;
            shot.Small = small;
            shot.Target = target;
            shot.Serial = target != null ? target.Serial : 0;
            shot.Body.SetPositionAndRotation(origin, rotation);
            shot.Body.localScale = Vector3.one * (small ? .49f : .8f);
            shot.Body.gameObject.SetActive(true);
        }

        /// <summary>
        /// 尽量分散各枚导弹的锁定目标
        /// </summary>
        private void Volley(FlightSquadron squad, Vector3 origin, int count, bool small)
        {
            assigned.Clear();
            for (int i = 0; i < count; i++)
            {
                FlightMissile target = squad.Nearest(origin, assigned, preferVisible: true) ?? squad.Nearest(origin, preferVisible: true);
                if (target != null)
                    assigned.Add(target);
                Launch(origin, Quaternion.Euler(0, 360f * i / count, 0), target, small);
            }
        }

        /// <summary>
        /// 追踪与分裂伤害统一经过敌弹销毁入口
        /// </summary>
        internal void Step(FlightSquadron squad, Transform plane, FlightSkillController run, float dt)
        {
            FlightProgression skills = run.Skills;
            Effects(plane, run, dt);
            if (skills[Hunter] > 0 && (salvo += dt) >= skills[Hunter])
            {
                salvo = 0;
                Volley(squad, plane.position, 1 + (int)skills[Salvo], false);
            }
            if (skills.Evolved(3) && (storm += dt) >= 10)
            {
                storm = 0;
                Volley(squad, plane.position, 8, false);
            }

            for (int i = rockets.Count - 1; i >= 0; i--)
            {
                HunterShot shot = rockets[i];
                Transform body = shot.Body;
                if (!body.gameObject.activeSelf)
                    continue;
                if ((shot.Life -= dt) <= 0)
                {
                    body.gameObject.SetActive(false);
                    continue;
                }
                if (shot.Target == null || !shot.Target.Active || shot.Target.Serial != shot.Serial ||
                    !squad.Visible(shot.Target.transform.position))
                {
                    shot.Target = squad.Nearest(body.position, preferVisible: true);
                    shot.Serial = shot.Target != null ? shot.Target.Serial : 0;
                }
                bool boss = squad.AimBoss(body.position, 38) && (shot.Target == null ||
                    Vector3.Distance(shot.Target.transform.position, plane.position) > 10);
                if (boss || shot.Target != null)
                {
                    Vector3 delta = (boss ? squad.Boss.Position : shot.Target.transform.position) - body.position;
                    if (boss ? squad.Boss.Hit(body.position, .45f, shot.Small ? 2 : 4) : delta.sqrMagnitude <= 1)
                    {
                        bool split = !shot.Small && skills[Split] > 0;
                        if (!boss)
                            squad.Strike(shot.Target, shot.Small ? 2 : 4);
                        body.gameObject.SetActive(false);
                        if (split)
                            Volley(squad, body.position, (int)skills[Split], true);
                        continue;
                    }
                    Quaternion aim = Quaternion.LookRotation(delta);
                    body.rotation = Quaternion.RotateTowards(body.rotation, aim, dt * 580);
                }
                body.position += body.forward * (dt * 26);
            }
        }

        /// <summary>
        /// 更新护盾 热诱弹与穿梭残影
        /// </summary>
        private void Effects(Transform plane, FlightSkillController run, float dt)
        {
            float period = run.Skills[FlightSkill.Flare];
            if (period > 0 && (lure += dt) >= period)
            {
                lure = 0;
                baitTime = 3;
                bait.position = plane.position - plane.forward * 4;
            }
            bait.gameObject.SetActive((baitTime -= dt) > 0);
            decoy.gameObject.SetActive((decoyTime -= dt) > 0);
            ring.gameObject.SetActive(run.Armored || run.Gear.Barrier);
            ring.position = plane.position;
            ring.localScale = Vector3.one * 4.1f;
            pulse.gameObject.SetActive((pulseClock -= dt) > 0);
            if (pulseClock > 0)
                pulse.localScale = Vector3.one * (pulseSize * (1 - pulseClock / .38f));

            if ((run.Phantom > 0 || run.Gear.Boosting && run.Skills.Evolved(1)) && (trail -= dt) <= 0)
            {
                trail = .075f;
                Transform ghost = ghosts[cursor++ % ghosts.Length];
                ghost.SetPositionAndRotation(plane.position + Vector3.down, plane.rotation);
                ghost.localScale = Vector3.one;
                ghost.gameObject.SetActive(true);
            }
            foreach (Transform ghost in ghosts)
            {
                if (!ghost.gameObject.activeSelf)
                    continue;
                ghost.localScale *= Mathf.Exp(-6 * dt);
                if (ghost.localScale.x < .13f)
                    ghost.gameObject.SetActive(false);
            }
        }
    }
}
