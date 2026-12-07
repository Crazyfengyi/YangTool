using UnityEngine;

namespace YangTools.Ultrahand.Demo
{
    /// <summary>
    /// 放置试验场零件并使用接点图搭建预设
    /// </summary>
    public sealed class UltrahandPresets : MonoBehaviour
    {
        private static readonly Quaternion FacingDownTrack = Quaternion.identity; // 桥面沿纵向摆放
        private static readonly Vector3[] VehicleCorners =
        {
            new(-1.38f, 0f, -0.58f), new(1.38f, 0f, -0.58f),
            new(-1.38f, 0f, 0.58f), new(1.38f, 0f, 0.58f)
        }; // 两侧车轮坐标

        [SerializeField] private UltrahandAssembly world; // 零件生成和接点配置
        [SerializeField] private Transform bridgeOrigin; // 固定桥台之间的预设位置
        private readonly Collider[] blockers = new Collider[64]; // 空位检查缓存

        /// <summary>
        /// 在入口前放置初始零件
        /// </summary>
        internal void Populate()
        {
            Spawn(UltrahandPart.Kind.Board, new Vector3(0f, 0.22f, -3.3f), Quaternion.identity);
            Spawn(UltrahandPart.Kind.Plank, new Vector3(-2.65f, 0.19f, -3.3f), Quaternion.identity);
            Spawn(UltrahandPart.Kind.Crate, new Vector3(2.5f, 0.56f, -3.1f), Quaternion.identity);
            Spawn(UltrahandPart.Kind.Wheel, new Vector3(3.8f, 0.49f, -2.1f), Quaternion.identity);
            Spawn(UltrahandPart.Kind.Fan, new Vector3(-3.3f, 0.55f, -0.8f), Quaternion.identity);
            Spawn(UltrahandPart.Kind.Log, new Vector3(1.8f, 0.45f, 0.2f), Quaternion.Euler(0f, 40f, 0f));
        }

        /// <summary>
        /// 在玩家前方选择足够放置单个零件的位置
        /// </summary>
        internal bool TrySpawn(int index, Transform player)
        {
            for (int i = 0; i < 5; i++)
            {
                Vector3 position = player.position + player.forward * (3.6f + 1.85f * i);
                position.y = Mathf.Max(1.12f, player.position.y + 0.95f);
                Vector3 half = new(1.55f, 0.95f, 1.2f);
                if (!IsFree(position, half, player.rotation))
                    continue;

                Spawn((UltrahandPart.Kind)index, position, player.rotation);
                return true;
            }

            return false;
        }

        /// <summary>
        /// 在朝向前方或专用桥台上搭建选定预设
        /// </summary>
        internal bool TryBuild(int index, Transform player)
        {
            if (index == 3)
                return BuildBridge();

            Vector3 center = player.position + player.forward * 6f;
            center.y = 0f;
            Vector3 clearance = new(2.05f, 1.23f, 1.5f);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (IsFree(center + Vector3.up * 1.32f, clearance, player.rotation))
                {
                    BuildVehicle(index, center, player.rotation);
                    return true;
                }

                center += player.forward * 3.5f;
            }

            return false;
        }

        /// <summary>
        /// 在已确认的空位上搭建载具
        /// </summary>
        private void BuildVehicle(int index, Vector3 center, Quaternion rotation)
        {
            switch (index)
            {
                case 0: BuildRocket(center, rotation); break;
                case 1: BuildCar(center, rotation); break;
                case 2: BuildBalloon(center, rotation); break;
            }
        }

        /// <summary>
        /// 将四个推进器和驾驶假人连接到平台
        /// </summary>
        private void BuildRocket(Vector3 origin, Quaternion rotation)
        {
            Vector3 deck = origin + Vector3.up * 0.57f;
            UltrahandPart board = Spawn(UltrahandPart.Kind.Board, deck, rotation);
            foreach (Vector3 corner in VehicleCorners)
            {
                Vector3 point = deck + rotation * new Vector3(corner.x * 0.74f, 0f, corner.z * 0.88f);
                UltrahandPart rocket = Spawn(UltrahandPart.Kind.Rocket, point + Vector3.up * 0.4f, rotation);
                world.Connect(rocket, board, point + Vector3.up * 0.11f);
            }

            UltrahandPart pilot = Spawn(UltrahandPart.Kind.Pilot, deck + Vector3.up * 0.58f, rotation);
            world.Connect(pilot, board, deck + Vector3.up * 0.11f);
        }

        /// <summary>
        /// 为车身安装四个同轴方向的动力轮
        /// </summary>
        private void BuildCar(Vector3 origin, Quaternion rotation)
        {
            Vector3 deck = origin + Vector3.up * 0.49f;
            UltrahandPart board = Spawn(UltrahandPart.Kind.Board, deck, rotation);
            foreach (Vector3 corner in VehicleCorners)
            {
                Vector3 point = deck + rotation * new Vector3(corner.x * 1.15f, 0f, corner.z);
                UltrahandPart wheel = Spawn(UltrahandPart.Kind.Wheel, point, rotation);
                world.Connect(wheel, board, point);
            }
        }

        /// <summary>
        /// 用四个气球平衡升力并添加水平风扇
        /// </summary>
        private void BuildBalloon(Vector3 origin, Quaternion rotation)
        {
            Vector3 deck = origin + Vector3.up * 0.24f;
            UltrahandPart board = Spawn(UltrahandPart.Kind.Board, deck, rotation);
            foreach (Vector3 corner in VehicleCorners)
            {
                Vector3 point = deck + rotation * new Vector3(corner.x * 0.61f, 0f, corner.z * 0.76f);
                UltrahandPart balloon = Spawn(UltrahandPart.Kind.Balloon, point + Vector3.up * 0.67f, rotation);
                world.Connect(balloon, board, point + Vector3.up * 0.11f);
            }

            Vector3 fanPoint = deck - rotation * Vector3.forward * 0.68f + Vector3.up * 0.48f;
            UltrahandPart fan = Spawn(UltrahandPart.Kind.Fan, fanPoint, rotation);
            world.Connect(fan, board, fanPoint - Vector3.up * 0.35f);
        }

        /// <summary>
        /// 铺设悬跨并在中央落下重物
        /// </summary>
        private bool BuildBridge()
        {
            Vector3 middle = bridgeOrigin.position;
            if (!IsFree(middle + Vector3.up * 0.5f, new Vector3(0.72f, 0.54f, 3.9f), FacingDownTrack))
                return false;

            UltrahandPart previous = null;
            for (int i = 0; i < 3; i++)
            {
                Vector3 point = middle + Vector3.forward * ((i - 1) * 2.59f);
                UltrahandPart plank = Spawn(UltrahandPart.Kind.Plank, point, FacingDownTrack);
                if (previous)
                    world.Connect(plank, previous, point - Vector3.forward * 1.295f);
                previous = plank;
            }

            Spawn(UltrahandPart.Kind.Boulder, middle + Vector3.up * 4.8f, FacingDownTrack);
            return true;
        }

        /// <summary>
        /// 生成预设成员并保留物理属性
        /// </summary>
        private UltrahandPart Spawn(UltrahandPart.Kind kind, Vector3 position, Quaternion rotation)
        {
            return world.Spawn(kind, position, rotation);
        }

        /// <summary>
        /// 拒绝与场景或其他零件重叠的生成区域
        /// </summary>
        private bool IsFree(Vector3 position, Vector3 half, Quaternion rotation)
        {
            Physics.SyncTransforms();
            return Physics.OverlapBoxNonAlloc(position, half, blockers, rotation,
                Physics.AllLayers, QueryTriggerInteraction.Ignore) == 0;
        }
    }
}
