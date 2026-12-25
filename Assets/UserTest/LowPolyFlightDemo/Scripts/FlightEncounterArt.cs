using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 将首领装甲、危险范围和加速尾焰合入战场的动态网格
    /// </summary>
    internal sealed partial class FlightIndicators
    {
        private static readonly Color32[] Paint =
        {
            new(54, 86, 147, 255), new(220, 42, 47, 255), new(250, 160, 36, 255),
            new(95, 54, 185, 255), new(69, 72, 94, 255)
        }; // 每种机体的主色
        private static readonly Color32 Steel = new(30, 42, 71, 255); // 钢甲
        private static readonly Color32 Ice = new(132, 250, 255, 0); // 蓝色尾焰
        private static readonly Color32 Pearl = new(245, 252, 255, 0); // 高光

        /// <summary>
        /// 以战斗时钟驱动特效 暂停时保持静止
        /// </summary>
        private void DrawBattle(FlightBoss boss, FlightSupplies supplies, Transform plane, FlightEquipment gear)
        {
            foreach (FlightSupplies.Drop item in supplies.Items)
                if (item.Visible)
                    Circle(item.Position, 1.6f + .15f * Mathf.Sin(item.Left * 5), .09f, Pearl);
            if (gear.Boosting)
            {
                Vector3 tail = plane.position - plane.forward * 1.25f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 nozzle = tail + plane.right * (.55f * side);
                    Vector3 end = nozzle - plane.forward * (gear.Thrust * 5);
                    Face(nozzle + plane.right * .27f, nozzle - plane.right * .27f, end, Ice);
                    Face(nozzle + plane.right * .16f, nozzle - plane.right * .16f, Vector3.Lerp(nozzle, end, .7f) + Vector3.up * .15f, Pearl);
                    for (int i = 0; i < 5; i++)
                    {
                        float offset = Mathf.Repeat(gear.BoostLeft * 32 + i * 7, 24) - 12;
                        Quad(tail + plane.right * (side * (4 + i * 1.6f)) + plane.forward * offset,
                            plane.right * .07f, plane.forward * (gear.Thrust * 3), Ice);
                    }
                }
            }
            if (!boss.Active)
                return;
            Danger(boss);
            Vector3 p = boss.Position;
            if (boss.Hidden)
            {
                for (int side = -1; side <= 1; side += 2)
                    Hull(boss, p + boss.DecoyAxis * (side * boss.Windup * 3), true);
                Path(p, -boss.Direction, 6, Ice);
                return;
            }
            Hull(boss, p, false);
            for (int i = 0; i < boss.Parts.Length; i++)
                if (boss.Parts[i] > 0)
                    Module(boss, i);
        }

        /// <summary>
        /// 冲锋与扫射使用同一条预警及伤害轴线
        /// </summary>
        private void Danger(FlightBoss boss)
        {
            if (boss.Windup > 0 && boss.Action == 3)
                WarningPath(boss.Position, boss.Direction, boss.ChargeLength);
            if (boss.FireLife > 0 || boss.Charging)
                Beam(boss.FireStart, boss.FireEnd - boss.FireStart, 2.24f, Armor);
            if (boss.Windup > 0 && boss.Action == 2 || boss.Blast > 0)
                foreach (Vector3 point in boss.Bombs)
                {
                    Circle(point, 3, .19f, Charge);
                    Circle(point, 3 - boss.Windup * 1.8f, .11f, Split);
                }
            if (boss.Windup > 0 && boss.Action == 5 || boss.Laser > 0)
                for (int i = 2; i < 4; i++)
                {
                    if (boss.Parts[i] <= 0)
                        continue;
                    if (boss.Laser > 0)
                        Beam(boss.Part(i), boss.Sweep * FlightBoss.LaserLength, 2, Charge);
                    else
                        WarningPath(boss.Part(i), boss.Sweep, FlightBoss.LaserLength);
                }
        }

        /// <summary>
        /// 预警虚线按实际攻击长度等分 最后一段与危险区末端重合
        /// </summary>
        private void WarningPath(Vector3 origin, Vector3 direction, float length)
        {
            int count = Mathf.CeilToInt(length);
            float step = length / count;
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            for (int i = 1; i <= count; i++)
                Quad(origin + direction * ((i - .3f) * step) + Vector3.down * .35f,
                    right * .1f, direction * (.6f * step), Charge);
        }

        /// <summary>
        /// 两层高亮危险轨道
        /// </summary>
        private void Beam(Vector3 start, Vector3 line, float width, Color32 color)
        {
            Vector3 center = start + line * .5f + Vector3.down * .35f;
            Vector3 right = Vector3.Cross(Vector3.up, line.normalized);
            Quad(center, right * width, line, color);
            Quad(center + Vector3.up * .05f, right * .35f, line, Split);
        }

        /// <summary>
        /// 根据世界半径绘制等距短弧
        /// </summary>
        private void Circle(Vector3 p, float radius, float width, Color32 color)
        {
            for (int i = 0; i < 32; i++)
            {
                float a = i * (Mathf.PI / 16);
                Vector3 r = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Quad(p + r * radius, r * width, Vector3.Cross(r, Vector3.up) * (.2f * radius), color);
            }
        }

        /// <summary>
        /// 以机背中脊和镜像后掠翼构造各机型轮廓
        /// </summary>
        private void Hull(FlightBoss boss, Vector3 p, bool ghost)
        {
            int type = boss.Type;
            Color32 paint = ghost ? new Color32(142, 164, 233, 255) : boss.Flash > 0 ? Pearl : Paint[type];
            Color32 trim = ghost ? Ice : boss.Rage || type == 4 ? Charge : type == 3 ? Ice : Gold;
            Color32 dark = ghost ? paint : Steel;
            float scale = boss.Size;
            Vector3 z = Vector3.forward * scale;
            Vector3 y = Vector3.up * scale;
            float span = type == 1 ? 6.8f : type == 2 ? 4.6f : type == 3 ? 6 : 5;
            float sweep = type == 1 || type == 3 ? 3.6f : type == 4 ? -1.5f : 1;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 x = Vector3.right * (side * scale);
                Vector3 root = p - z * 2.6f;
                Vector3 edge = p + x * span + z * sweep;
                Vector3 aft = p + z * 2.3f;
                Vector3 ridge = p + x * 2.2f + y * .6f;
                Face(root, edge, ridge, dark);
                Face(edge, aft, ridge, paint);
                Face(root, aft, ridge, paint);
                Face(Vector3.Lerp(root, edge, .38f), edge, Vector3.Lerp(ridge, edge, .23f) + y * .05f, trim);
                Face(aft, p + x * 2 + z * 3.9f, ridge, dark);
                Vector3 nacelle = p + x * 1.6f + z * .8f + y * .35f;
                Plate(nacelle, .78f * scale, 2.6f * scale, scale, dark);
                if (type != 4 || boss.Parts[side < 0 ? 4 : 5] > 0)
                {
                    Vector3 jet = nacelle + z * 2.1f;
                    Face(jet - x * .48f, jet + x * .48f, jet + z * (1.8f + .3f * Mathf.Sin(boss.Age * 35)), trim);
                }
                if (type == 2 || type == 4)
                {
                    Plate(p + x * 2.65f + y * .52f, .85f * scale, 3.25f * scale, scale * .68f, paint);
                    for (int i = -1; i <= 1; i++)
                        Quad(p + x * 2.65f + y * 1.23f + z * i, x * .16f, z * .58f, Pearl);
                }
            }
            Plate(p + y * .36f, 2.1f * scale, (type == 1 ? 4.8f : 3.65f) * scale, scale * 1.7f, paint);
            Plate(p + y * 1.65f - z, 1.18f * scale, 1.8f * scale, .86f * scale, dark);
            Plate(p + y * 2.22f - z, .76f * scale, .86f * scale, .48f * scale, trim);
            Face(p + y * 2.75f - z, p + y * 2.66f - z * 1.5f, p - Vector3.right * (.5f * scale) + y * 2.66f - z, Pearl);
            for (int i = 0; i < 3; i++)
                Quad(p + y * 2.1f + z * (i * .39f + .8f), Vector3.right * (1.27f - i * .22f), z * .16f, trim);
        }

        /// <summary>
        /// 独立挂载点随舰移动 损毁后不再绘制
        /// </summary>
        private void Module(FlightBoss boss, int index)
        {
            Vector3 p = boss.Part(index) + Vector3.up * 1.1f;
            bool drone = boss.Type == 2;
            if (drone)
            {
                Face(p - Vector3.right * 1.8f, p + Vector3.right * 1.8f, p - Vector3.forward * 1.3f, Armor);
                Circle(p, 1.7f, .08f, Ice);
            }
            Plate(p, 1.17f, 1.85f, 1, Steel);
            Plate(p + Vector3.up * .78f, .72f, 1, .56f, index >= 4 ? Ice : Charge);
            Vector3 bar = p + Vector3.up * 2 + Vector3.forward * 1.64f;
            float ratio = boss.Parts[index] / (drone ? 32f : boss.Type == 4 ? 45f : 24f);
            Quad(bar, Vector3.right * 2.1f, Vector3.forward * .27f, Steel);
            Quad(bar + Vector3.up * .04f + Vector3.right * (ratio - 1), Vector3.right * (2 * ratio), Vector3.forward * .16f, Gold);
        }

        /// <summary>
        /// 六边形装甲块的分面顶盖
        /// </summary>
        private void Plate(Vector3 p, float x, float z, float h, Color32 color)
        {
            Vector3 top = p + Vector3.up * h;
            Vector3 front = p - Vector3.forward * z;
            Vector3 rear = p + Vector3.forward * z;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = p + new Vector3(side * x, 0, -z * .43f);
                Vector3 b = p + new Vector3(side * x, 0, z * .68f);
                Face(front, a, top, color);
                Face(a, b, top, color);
                Face(b, rear, top, color);
            }
        }

        /// <summary>
        /// 每面独立法线保留硬边
        /// </summary>
        private void Face(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (n.y < 0)
                n = -n;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            for (int i = 0; i < 3; i++)
            {
                indices.Add(vertices.Count - 3 + i);
                normals.Add(n);
                colors.Add(color);
            }
        }
    }
}
