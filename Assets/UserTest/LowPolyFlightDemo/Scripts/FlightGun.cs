using UnityEngine;
using System.Collections.Generic;
using static YangTools.Demos.FlightSkill;

namespace YangTools.Demos
{
    /// <summary>
    /// 从左右机翼同步发射两列平行子弹并复用弹体
    /// </summary>
    public sealed class FlightGun : MonoBehaviour
    {
        private const int InitialRounds = 16; // 初始弹池容量
        [SerializeField] private Transform bullet; // 子弹预制体
        [SerializeField, Min(1)] private float speed = 38f; // 子弹速度
        [SerializeField, Min(.1f)] private float lifetime = 1.3f; // 子弹寿命
        [SerializeField, Min(.05f)] private float radius = .27f; // 子弹碰撞半径
        [SerializeField] private Transform leftMuzzle; // 左翼枪口
        [SerializeField] private Transform rightMuzzle; // 右翼枪口

        private readonly List<Round> active = new(); // 在飞子弹
        private float cooldown; // 射击冷却
        private float radial; // 环射冷却
        private float hitRadius; // 当前弹径
        internal float Range => speed * lifetime;

        /// <summary>
        /// 记录弹体剩余时长与可命中次数
        /// </summary>
        private sealed class Round
        {
            internal Transform Body; // 弹体
            internal float Time; // 剩余寿命
            internal bool Assault; // 发射时的僚机强袭加成
            internal int Hits; // 剩余命中次数
            internal readonly List<(FlightMissile target, int serial)> Contacts = new(4); // 本次发射已命中的弹体与代次
        }

        /// <summary>
        /// 预热普通射击并按实际峰值扩容
        /// </summary>
        private void Awake()
        {
            for (int i = 0; i < InitialRounds; i++)
                Allocate();
        }

        /// <summary>
        /// 追加可复用的弹体
        /// </summary>
        private void Allocate()
        {
            Transform body = Instantiate(bullet, transform);
            body.gameObject.SetActive(false);
            active.Add(new Round { Body = body });
        }

        /// <summary>
        /// 结束战斗时收回所有弹体
        /// </summary>
        internal void Clear()
        {
            cooldown = radial = 0;
            foreach (Round item in active)
                item.Body.gameObject.SetActive(false);
        }

        /// <summary>
        /// 本帧开始时判定开火并保留不足一帧的冷却余量
        /// </summary>
        internal static bool ReadyToFire(ref float remaining, float rate, float dt)
        {
            bool ready = remaining <= .00001f;
            if (ready)
                remaining += 1f / rate;
            remaining -= dt;
            return ready;
        }

        /// <summary>
        /// 更新主武器 尾枪和堡垒环射
        /// </summary>
        internal void Fire(Transform plane, FlightSkillController run, float dt)
        {
            FlightProgression skills = run.Skills;
            float size = 1 + skills[Caliber] * .01f;
            hitRadius = radius * size;
            if (ReadyToFire(ref cooldown, run.FireRate, dt))
            {
                int pairs = run.Aircraft.Lanes / 2 + (int)skills[Multi];
                for (int i = 0; i < pairs; i++)
                {
                    Vector3 offset = plane.right * ((i - (pairs - 1) * .5f) * .63f);
                    Launch(leftMuzzle.position - offset, plane.rotation, skills);
                    Launch(rightMuzzle.position + offset, plane.rotation, skills);
                }
                int rear = (int)skills[Rear];
                for (int i = 0; i < rear; i++)
                {
                    Vector3 offset = plane.right * (i - (rear - 1) * .5f);
                    Launch(plane.position - plane.forward * 2.4f + offset, Quaternion.LookRotation(-plane.forward), skills);
                }
            }
            if (skills.Evolved(0) && (radial -= dt) <= 0)
            {
                radial += .6f;
                for (int i = 0; i < 8; i++)
                    Launch(plane.position, plane.rotation * Quaternion.Euler(0, 45 * i, 0), skills);
            }
            foreach (Round item in active)
            {
                if (!item.Body.gameObject.activeSelf)
                    continue;
                item.Time -= dt;
                if (item.Time <= 0)
                    item.Body.gameObject.SetActive(false);
                else
                    item.Body.position += item.Body.forward * (speed * dt);
            }
        }

        /// <summary>
        /// 从空闲池位发射 避免覆盖仍在飞行的子弹
        /// </summary>
        internal void Launch(Vector3 origin, Quaternion heading, FlightProgression skills, bool assault = false, float range = 1)
        {
            int index = 0;
            while (index < active.Count && active[index].Body.gameObject.activeSelf)
                index++;
            if (index == active.Count)
                Allocate();
            Round item = active[index];
            item.Body.SetPositionAndRotation(origin, heading);
            item.Body.localScale = Vector3.one * (1 + skills[Caliber] * .01f);
            item.Body.gameObject.SetActive(true);
            item.Assault = assault;
            item.Time = lifetime * range;
            item.Hits = 1 + (int)skills[Pierce];
            item.Contacts.Clear();
        }

        /// <summary>
        /// 各种机枪命中首领后回收 避免穿甲弹重复扣血
        /// </summary>
        internal void AttackBoss(FlightBoss boss)
        {
            foreach (Round round in active)
                if (round.Body.gameObject.activeSelf && boss.Hit(round.Body.position, hitRadius, 1, round.Assault))
                    round.Body.gameObject.SetActive(false);
        }

        /// <summary>
        /// 在水平面判定命中并扣除穿透次数
        /// </summary>
        internal void Intercept(FlightMissile target, FlightSquadron squad, float blast)
        {
            float range = hitRadius + target.Radius;
            foreach (Round item in active)
            {
                if (!item.Body.gameObject.activeSelf)
                    continue;
                Vector3 offset = target.transform.position - item.Body.position;
                if (offset.x * offset.x + offset.z * offset.z > range * range)
                    continue;
                var contact = (target, target.Serial);
                if (item.Contacts.Contains(contact))
                    continue;
                if (--item.Hits == 0)
                    item.Body.gameObject.SetActive(false);
                else
                    item.Contacts.Add(contact);
                squad.Strike(target, 1, blast);
                if (!target.Active)
                    return;
            }
        }
    }
}
