using System;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 混合邻域行为和巡游意图并优先为避障与分离保留转向能力
    /// </summary>
    [Serializable]
    public sealed class BirdSteering
    {
        [Header("飞行限制")]
        [SerializeField, Min(.1f)] private float minSpeed = 4f; // 最小速度
        [SerializeField, Min(.1f)] private float maxSpeed = 8f; // 最大速度
        [SerializeField, Min(1f)] private float acceleration = 22f; // 最大加速度
        [SerializeField, Min(1f)] private float turnRate = 155f; // 每秒最大转角
        [Header("邻域行为")]
        [SerializeField, Min(.1f)] private float perception = 6f; // 感知半径
        [SerializeField, Min(.1f)] private float spacing = 1.5f; // 分离距离
        [SerializeField, Min(0f)] private float cohesion = 1f; // 聚集权重
        [SerializeField, Min(0f)] private float separation = 2f; // 分离权重
        [SerializeField, Min(0f)] private float alignment = 1.5f; // 对齐权重
        [SerializeField, Min(0f)] private float wander = 1.65f; // 漫游强度
        [SerializeField, Min(0f)] private float seek = 1.25f; // 目标引导强度
        [Header("障碍预测")]
        [SerializeField, Min(0f)] private float avoidance = 5f; // 避障权重
        [SerializeField, Min(.1f)] private float lookAhead = 1.5f; // 预判秒数

        internal float MinSpeed => minSpeed;
        internal float MaxSpeed => Mathf.Max(minSpeed, maxSpeed);
        internal float Acceleration => acceleration;
        internal float TurnRate => turnRate;
        internal float Perception => Mathf.Max(spacing, perception);

        /// <summary>
        /// 累积同一时刻的邻居信息
        /// </summary>
        internal struct Neighbors
        {
            public Vector3 Offset; // 相对位置之和
            public Vector3 Flow; // 速度差之和
            public Vector3 Repulsion; // 近距离排斥
            public int Count; // 可见邻居数
        }

        /// <summary>
        /// 使用对称的邻居贡献减少重复距离计算
        /// </summary>
        internal void Pair(Vector3 delta, Vector3 velocity, ref Neighbors a, ref Neighbors b)
        {
            float distanceSq = delta.sqrMagnitude;
            if (distanceSq > Perception * Perception)
                return;

            a.Count++;
            b.Count++;
            a.Offset += delta;
            b.Offset -= delta;
            a.Flow += velocity;
            b.Flow -= velocity;

            // 对迎面接近的邻居提前分离
            float time = Mathf.Clamp(-Vector3.Dot(delta, velocity) / (velocity.sqrMagnitude + .001f), 0f, .35f);
            Vector3 closest = delta + velocity * time;
            float distance = closest.magnitude;
            float range = spacing * 1.4f;
            if (distance >= range)
                return;

            Vector3 direction = distance > .01f ? closest / distance : Vector3.right;
            Vector3 push = direction * ((range - distance) / range);
            // 即将交错时同时保留当前位置的排斥方向
            if (distanceSq < spacing * spacing)
                push += delta.normalized * (2.4f * (1f - distanceSq / (spacing * spacing)));
            a.Repulsion -= push;
            b.Repulsion += push;
        }

        /// <summary>
        /// 计算目标速度差并在临近障碍时减弱普通巡游意图
        /// </summary>
        internal Vector3 Calculate(BirdAgent bird, Vector3 position, Neighbors neighbors,
            Vector3 goal, Bounds bounds, Bounds[] obstacles, float time)
        {
            Vector3 velocity = bird.Velocity;
            Vector3 delta = goal - position;
            float cruise = Mathf.Lerp(MinSpeed, MaxSpeed,
                .25f + .12f * bird.Variation + .05f * (delta.magnitude - 5f));
            Vector3 steering = (delta.normalized * cruise - velocity) * seek;
            if (neighbors.Count > 0)
                steering += (neighbors.Offset * (.72f * cohesion) + neighbors.Flow * alignment) / neighbors.Count;

            float phase = time + bird.Variation * 25f;
            steering += new Vector3(Mathf.Sin(phase), .64f * Mathf.Sin(phase * 1.23f),
                Mathf.Cos(phase * .83f)) * wander;
            Vector3 prediction = position + velocity * 1.6f;
            Vector3 boundary = (bounds.ClosestPoint(prediction) - prediction) * 4f;

            Vector3 repel = neighbors.Repulsion * (separation * 6f);
            Vector3 avoid = Avoid(position, velocity, obstacles);
            bird.Avoidance = avoid;
            float urgency = Mathf.Clamp01(avoidance * avoid.magnitude * .2f);
            return avoid * (avoidance * 5f) + (1f - urgency) *
                (repel + boundary + steering * (1f - Mathf.Clamp01(repel.magnitude / acceleration)));
        }

        /// <summary>
        /// 在直立岩柱前预判水平最近点并沿可通行的一侧绕行
        /// </summary>
        private Vector3 Avoid(Vector3 position, Vector3 velocity, Bounds[] obstacles)
        {
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 result = Vector3.zero;
            foreach (Bounds obstacle in obstacles)
            {
                Vector3 offset = position - obstacle.center;
                offset.y = 0f;
                float t = Mathf.Clamp(-Vector3.Dot(offset, horizontal) /
                    (horizontal.sqrMagnitude + .001f), 0f, lookAhead);
                float top = obstacle.max.y;
                if (Mathf.Min(position.y, position.y + velocity.y * t) > top + 1.2f)
                    continue;

                Vector3 nearest = offset + horizontal * t;
                float margin = obstacle.extents.x + 1.25f;
                float risk = Mathf.Clamp01((margin + 1.3f - nearest.magnitude) / 1.6f);
                if (risk <= 0f)
                    continue;

                Vector3 side = nearest.sqrMagnitude > .001f ? nearest.normalized :
                    Vector3.Cross(Vector3.up, horizontal).normalized;
                if (position.y > top - .8f)
                    side = (side + Vector3.up * 1.6f).normalized;
                result += (side + offset.normalized * .45f).normalized * risk;
            }
            return result;
        }
    }
}
