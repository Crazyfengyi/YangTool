using System.Collections.Generic;
using UnityEngine;

namespace YangTools.Ultrahand.Demo
{
    /// <summary>
    /// 查询装配体表面的候选接点并检查贴合空间
    /// </summary>
    internal sealed class UltrahandSnap
    {
        private const float Reach = 0.38f; // 接点搜索距离
        private const float Skin = 0.006f; // 碰撞体之间的小间隙
        private const float OverlapTolerance = 0.015f; // 允许的接触误差
        private readonly Collider[] nearby = new Collider[128]; // 近邻碰撞体缓存
        private readonly Collider[] obstacles = new Collider[128]; // 贴合空间查询缓存

        /// <summary>
        /// 保存两个碰撞体上的匹配点
        /// </summary>
        internal struct Contact
        {
            internal UltrahandPart A; // 抓持侧零件
            internal UltrahandPart B; // 目标零件
            internal Vector3 From; // 抓持侧表面点
            internal Vector3 To; // 目标侧表面点
            internal Vector3 Shift; // 保留表面间隙的贴合位移
        }

        /// <summary>
        /// 在可粘接的外部零件中寻找最近有效点对
        /// </summary>
        internal bool TryFind(UltrahandAssembly world, List<UltrahandPart> held, out Contact contact)
        {
            contact = default;
            float best = Reach * Reach;
            foreach (UltrahandPart part in held)
            {
                Collider a = part.Shape;
                Bounds bounds = a.bounds;
                int count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents + Vector3.one * Reach,
                    nearby, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    Collider b = nearby[i];
                    if (!b.TryGetComponent(out UltrahandPart other) || !world.CanConnect(held, part, other))
                        continue;

                    FindPair(a, b, out Vector3 from, out Vector3 to);
                    Vector3 shift = to - from;
                    float distance = shift.sqrMagnitude;
                    if (distance >= best)
                        continue;

                    if (distance > Skin * Skin)
                        shift -= shift.normalized * Skin;
                    else
                        shift = Vector3.zero;

                    if (!CanTranslate(held, shift))
                        continue;

                    best = distance;
                    contact = new Contact { A = part, B = other, From = from, To = to, Shift = shift };
                }
            }

            return contact.B;
        }

        /// <summary>
        /// 从形状中心和盒体特征点双向投影到候选表面
        /// </summary>
        private static void FindPair(Collider a, Collider b, out Vector3 from, out Vector3 to)
        {
            to = b.ClosestPoint(a.bounds.center);
            from = a.ClosestPoint(to);
            to = b.ClosestPoint(from);
            SampleBox(a, b, false, ref from, ref to);
            SampleBox(b, a, true, ref from, ref to);
        }

        /// <summary>
        /// 补充角点和边中点以覆盖长木板的偏心接触
        /// </summary>
        private static void SampleBox(Collider shape, Collider other, bool reverse, ref Vector3 from, ref Vector3 to)
        {
            if (shape is not BoxCollider box)
                return;

            float best = (from - to).sqrMagnitude;
            Vector3 half = box.size * 0.5f;
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            for (int z = -1; z <= 1; z++)
            {
                Vector3 sample = box.transform.TransformPoint(box.center + new Vector3(x * half.x, y * half.y, z * half.z));
                Vector3 target = other.ClosestPoint(sample);
                Vector3 origin = shape.ClosestPoint(target);
                float distance = (origin - target).sqrMagnitude;
                if (distance >= best)
                    continue;

                best = distance;
                from = reverse ? target : origin;
                to = reverse ? origin : target;
            }
        }

        /// <summary>
        /// 检查平移后的所有零件和外部碰撞体
        /// </summary>
        private bool CanTranslate(List<UltrahandPart> held, Vector3 shift)
        {
            foreach (UltrahandPart part in held)
            {
                Collider shape = part.Shape;
                Bounds bounds = shape.bounds;
                int count = Physics.OverlapBoxNonAlloc(bounds.center + shift, bounds.extents, obstacles,
                    Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                if (count == obstacles.Length)
                    return false;

                for (int i = 0; i < count; i++)
                {
                    Collider other = obstacles[i];
                    if (other.TryGetComponent(out UltrahandPart neighbor) && held.Contains(neighbor))
                        continue;

                    if (Physics.ComputePenetration(shape, shape.transform.position + shift, shape.transform.rotation,
                        other, other.transform.position, other.transform.rotation, out _, out float depth) &&
                        depth > OverlapTolerance)
                        return false;
                }
            }

            return true;
        }
    }
}
