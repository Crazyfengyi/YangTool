using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 在飞行路径前方投放最多两份限时补给
    /// </summary>
    internal sealed class FlightSupplies
    {
        private static readonly int[] Weights = { 25, 15, 15, 15, 10, 5, 10, 5 }; // 补给权重
        private static readonly string[] Names = { "涡轮充能", "耐久 +1", "临时护盾", "火力增强", "时间减缓", "电磁清场", "金币", "双倍得分" }; // 拾取飘字
        private readonly FlightSortieSettings rules; // 生成配置
        internal readonly Drop[] Items = { new(), new() }; // 复用两个道具位置
        private float next; // 下次投放

        /// <summary>
        /// 位置固定在世界坐标中的单个补给
        /// </summary>
        internal sealed class Drop
        {
            internal Vector3 Position; // 拾取中心
            internal FlightSupply Kind; // 类型
            internal float Left; // 剩余时间
            internal bool Visible => Left > 3 || Left > 0 && Mathf.Repeat(Left, .46f) > .12f;
        }

        /// <summary>
        /// 初始化首件道具
        /// </summary>
        internal FlightSupplies(FlightSortieSettings settings)
        {
            rules = settings;
            next = settings.FirstSupply;
        }

        /// <summary>
        /// 满油门与满血时避免产生无效奖励
        /// </summary>
        private static int Weight(int index, FlightSkillController run, bool battle)
        {
            if (index == 0 && run.Gear.Charges == run.Gear.Capacity ||
                index == 1 && run.Health == run.MaxHealth || index == 2 && run.Gear.Barrier)
                return 0;
            return Weights[index] * (battle && index < 2 ? 2 : 1);
        }

        /// <summary>
        /// 在视野内选择前方位置
        /// </summary>
        internal void Tick(float time, Transform plane, FlightCamera view, FlightSkillController run, bool battle, float dt)
        {
            foreach (Drop item in Items)
            {
                item.Left -= dt;
                if (item.Left > 0 || time < next)
                    continue;
                int total = 0;
                for (int i = 0; i < Weights.Length; i++)
                    total += Weight(i, run, battle);
                int roll = Random.Range(0, total);
                for (int i = 0; i < Weights.Length; i++)
                {
                    roll -= Weight(i, run, battle);
                    if (roll >= 0)
                        continue;
                    item.Kind = (FlightSupply)i;
                    break;
                }
                Vector3 dir = Quaternion.Euler(0, Random.Range(-38f, 38f), 0) * plane.forward;
                float distance = Random.Range(8f, 14f);
                Vector2 bounds = view.HalfSize - Vector2.one * 2;
                Vector3 delta = plane.position - view.Center;
                while (distance > 8 && (Mathf.Abs(delta.x + dir.x * distance) > bounds.x ||
                    Mathf.Abs(delta.z + dir.z * distance) > bounds.y))
                    distance -= .5f;
                item.Position = plane.position + dir * Mathf.Max(8, distance);
                item.Position.z = view.Center.z + Mathf.Clamp(item.Position.z - view.Center.z, -bounds.y, bounds.y);
                item.Left = rules.SupplyLifetime;
                next = time + Random.Range(15f, 25f);
            }
        }

        /// <summary>
        /// 飞机接触后立即生效 不可使用的道具留在原地
        /// </summary>
        internal void Collect(FlightGame game, FlightSquadron squad, FlightScorePopups popups)
        {
            FlightSkillController run = game.Run;
            FlightEquipment gear = run.Gear;
            foreach (Drop item in Items)
            {
                if (item.Left <= 0 || Vector3.Distance(item.Position, game.Plane.transform.position) > 1.8f)
                    continue;
                if (Weight((int)item.Kind, run, false) == 0)
                    continue;
                string text = Names[(int)item.Kind];
                switch (item.Kind)
                {
                    case FlightSupply.Power: gear.Refill(); break;
                    case FlightSupply.Health: run.RepairHull(1); break;
                    case FlightSupply.Barrier: gear.Barrier = true; break;
                    case FlightSupply.Fire: gear.FireTime = 8; break;
                    case FlightSupply.Slow: gear.SlowTime = 5; break;
                    case FlightSupply.Bomb: squad.ClearNormal(item.Position); break;
                    case FlightSupply.Coins: text += $" +{game.Profile.Earn(Random.Range(30, 81))}"; break;
                    case FlightSupply.Double: gear.DoubleTime = 8; break;
                }
                gear.Pickups++;
                item.Left = 0;
                popups.ShowMessage(text, item.Position, new Color32(255, 243, 113, 255));
            }
        }
    }
}
