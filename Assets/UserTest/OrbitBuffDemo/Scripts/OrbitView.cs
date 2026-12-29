using UnityEngine;
using static YangTools.Demos.RiftTrack.OrbitMath;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 在一个动态网格内绘制轨道载具追兵和弹道
    /// </summary>
    internal sealed class OrbitView
    {
        internal static readonly int[] Colors = {
            0x68e397, 0x65dfff, 0xff7367, 0xffd054, 0xff943d, 0xd29aff, 0xffef67, 0xff673a, 0xc1ef42, 0x9985ff,
            0xff85bd, 0xff536f, 0xffb641, 0x55e6cd
        }; // 轮盘主色
        private static readonly int[] Dark = {
            0x267252, 0x26769d, 0xa33946, 0xc58029, 0xc0482a, 0x7545ab, 0xbf9313, 0xc83214, 0x5f8e12, 0x5330ba,
            0x9f3168, 0xa62845, 0xc46315, 0x087c78
        }; // 轮盘暗面
        private const int Ink = 0x1c2438; // 轮廓色
        private const int Cream = 0xfff5ce; // 受光色
        private readonly OrbitMesh mesh = new OrbitMesh(); // 活动对象合批
        private readonly OrbitMesh terrain = new OrbitMesh(); // 静态场景
        private static readonly Vector2 O = Vector2.zero; // 黑洞中心

        /// <summary>
        /// 使用场景内预先绑定的渲染组件
        /// </summary>
        internal OrbitView(MeshFilter ground, MeshFilter moving)
        {
            OrbitDunes.Build(terrain);
            ground.sharedMesh = terrain.Mesh;
            mesh.Mesh.MarkDynamic();
            moving.sharedMesh = mesh.Mesh;
        }

        /// <summary>
        /// 释放本次运行创建的网格
        /// </summary>
        internal void Dispose()
        {
            Object.Destroy(mesh.Mesh);
            Object.Destroy(terrain.Mesh);
        }

        /// <summary>
        /// 大厅用同一战场展示满槽轮盘
        /// </summary>
        internal void Draw(OrbitRun run, float preview)
        {
            bool lobby = run.State == Phase.Lobby;
            float time = lobby ? preview : run.Time;
            mesh.Begin();
            Hole(time);
            Ring(run, lobby, time);
            if (lobby)
            {
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 2.4f;
                    Enemy(Unit(a) * (94 + i * 9 + Mathf.Sin(time * 2 + i) * 6), 13, i % 3, time, false, false, 1);
                }
                float car = -.68f - time * .16f;
                Car(Unit(car) * Track, car, -Unit(car), 0, false);
            }
            else
            {
                DrawFields(run);
                Guide(run);
                foreach (var enemy in run.Enemies)
                {
                    Enemy(enemy.Position, enemy.Radius, enemy.Kind, time, enemy.Hit > 0, enemy.Slow > 0 || enemy.Freeze > 0, enemy.Hp / enemy.MaxHp);
                    DrawStatus(enemy);
                }
                Car(run.Player, run.Angle, run.Aim, run.Muzzle, run.Hurt > .15f);
                Effects(run);
            }
            mesh.Commit();
        }

        /// <summary>
        /// 多层偏心碎片绕黑洞逆向流动
        /// </summary>
        private void Hole(float time)
        {
            mesh.Depth = 42;
            mesh.Disc(O, 64, 0xc08268, 18);
            mesh.Disc(O, 58, 0x452959, 22);
            mesh.Disc(O, 49, 0x793ad1, 26);
            mesh.Disc(O, 39, 0x130e2b, 26);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Step + time * 1.45f;
                mesh.Arc(O, 53, 4, 0xc778ff, angle, .72f, 5);
                mesh.Arc(O, 41, 5, 0xecc0ff, angle * -1, .53f, 5);
                mesh.Tri(Unit(angle) * 46, Unit(angle + .4f) * 27, Unit(angle + .19f) * 40, 0x53279b);
                mesh.Disc(Unit(angle + .55f) * (62 + 6 * Mathf.Sin(i + time)), 3, 0x472462, 4);
                mesh.Disc(Unit(-angle) * 30, 1.8f, 0xc18cff, 4);
            }
            mesh.Disc(O, 23, 0x0d0b20);
        }

        /// <summary>
        /// 让扇区边界与弹道判定共用同一角度
        /// </summary>
        private void Ring(OrbitRun run, bool lobby, float time)
        {
            const float radius = OrbitWheel.Radius;
            mesh.Depth = 48;
            mesh.Arc(new Vector2(0, -5), radius, 46, 0xaf7055, count: 108);
            mesh.Arc(O, radius, 47, Ink, count: 108);
            int count = lobby ? OrbitWheel.Count : Mathf.Max(1, run.Wheel.SectorCount); // 空轮盘仅绘制完整底环
            float span = lobby ? 2 * Mathf.PI / count : run.Wheel.SectorAngle; // 单区弧度
            float gap = count > 1 ? .024f : 0; // 扇区分割线
            int segments = Mathf.CeilToInt(96f / count); // 保持圆弧平滑
            int ticks = Mathf.RoundToInt(30f / count); // 半区刻度数
            for (int i = 0; i < count; i++)
            {
                float a = (lobby ? Mathf.PI / 2 + time * .09f : run.Wheel.Angle) - span * i;
                float start = a - (span - gap) / 2;
                int id = lobby ? i : run.Wheel.Slots[i];
                bool flash = !lobby && run.Wheel.Flash[i] > 0;
                int color = id < 0 ? 0x576074 : Colors[id];
                mesh.Arc(O, radius, 39, id < 0 ? 0x384056 : Dark[id], start, span - gap, segments);
                mesh.Arc(O, radius + 2, 31, color, start, span - gap, segments);
                if (!lobby && id >= 0 && run.Wheel.Levels[OrbitWheel.Precision] > 0)
                    mesh.Arc(O, radius - 14, 5, Cream, a - span * .1f, span * .2f, 12);
                if (!lobby && count > 1 && run.Wheel.Levels[OrbitWheel.Edge] > 0)
                    mesh.Arc(O, radius - 14, 5, 0x71ffff, a - span * .55f, span * .1f, 8);
                if (flash || id >= 0 && run.Wheel.Levels[id] == OrbitWheel.MaxRank && !lobby)
                    mesh.Arc(O, radius + 19, 4, Cream, start, span - gap, segments);
                for (int j = 1 - ticks; j < ticks; j++)
                {
                    if (j == 0) continue;
                    Vector2 d = Unit(a + span * j / (2 * ticks));
                    mesh.Box(d * (radius + 10), d, j % 2 == 0 ? 6 : 3, 2, id < 0 ? 0x838999 : Cream);
                }
                Vector2 p = Unit(a) * radius;
                mesh.Disc(p, flash ? 26 : 22, Ink, 8);
                mesh.Disc(p, 18, flash ? Cream : color, 8);
                Symbol(p, id);
            }
        }

        /// <summary>
        /// 用不同符号标识空槽和轮盘增益
        /// </summary>
        private void Symbol(Vector2 p, int id)
        {
            if (id >= OrbitWheel.Chain)
            {
                ExtraSymbol(p, id);
                return;
            }
            if (id == -1)
            {
                mesh.Box(p, Vector2.right, 13, 3, 0x929bad);
                mesh.Box(p, Vector2.up, 13, 3, 0x929bad);
            }
            if (id == 0 || id == 3 || id == 5)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 d = Unit(Mathf.PI / 2 + (id == 0 ? i * .78f : 0));
                    Vector2 q = p + Vector2.up * (id == 0 ? -5 : i * 6);
                    Vector2 side = Vector2.Perpendicular(d);
                    if (id == 0) mesh.Box(q + d * 5, d, 9, 2.8f, Ink);
                    if (id == 3 && i == 0) mesh.Box(p, d, 23, 3, Ink);
                    if (id != 3 || i == 1)
                    {
                        q += d * (id == 0 ? 10 : 1);
                        float w = id == 5 ? 8 : 4;
                        mesh.Tri(q + side * w, q - side * w, q + d * 5, Ink);
                    }
                }
            }
            if (id == 1)
                for (int j = 0; j < 3; j++) mesh.Box(p, Unit(j * Step), 22, 3, Ink);
            if (id == 2)
            {
                mesh.Tri(p + new Vector2(4, 13), p + new Vector2(-9, -2), p + new Vector2(1, -2), Ink);
                mesh.Tri(p + new Vector2(-4, -13), p + new Vector2(9, 2), p + new Vector2(-1, 2), Ink);
            }
            if (id == 4)
            {
                for (int j = 0; j < 4; j++) mesh.Box(p, Unit(j * .7854f), 24, 5, Ink);
                mesh.Disc(p, 4, Cream, 6);
            }
        }

        /// <summary>
        /// 预瞄线只标记命中前会经过的槽位
        /// </summary>
        private void Guide(OrbitRun run)
        {
            if (run.Enemies.Count == 0) return;
            float first = float.PositiveInfinity;
            foreach (var enemy in run.Enemies)
                first = Mathf.Min(first, Entry(run.Player - enemy.Position, run.Aim, enemy.Radius + 3));
            if (float.IsInfinity(first)) return;
            mesh.Depth = 50;
            float dist = Entry(run.Player, run.Aim, OrbitWheel.Radius);
            for (float t = 29; t < first; t += 13)
                mesh.Box(run.Player + run.Aim * t, run.Aim, 7, 2.2f, Cream);
            if (dist < first) mesh.Arc(run.Player + run.Aim * dist, 23, 3, Cream, count: 16);
        }

        #region 载具与敌人

        /// <summary>
        /// 用切面外壳轮胎玻璃和独立转向炮塔组成小车
        /// </summary>
        private void Car(Vector2 p, float angle, Vector2 aim, float kick, bool hurt)
        {
            Vector2 side = Unit(angle);
            Vector2 f = -Vector2.Perpendicular(side);
            mesh.Depth = 90;
            mesh.Box(p + new Vector2(3, -5), f, 49, 39, 0x663f42);
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector2 q = p + i * 16 * side + j * 14 * f;
                    mesh.Box(q, f, 16, 10, 0x121928);
                    mesh.Box(q, f, 9, 7, 0x46536a);
                }
                mesh.Box(p + side * i * 9 - f * 26, f, 8, 6, 0x79edfe);
            }
            mesh.Box(p, f, 51, 30, Ink);
            mesh.Box(p + f, f, 46, 26, hurt ? 0xff4a42 : 0x22c7df);
            mesh.Box(p + f * 9, f, 11, 23, 0x135379);
            mesh.Box(p - f * 16, f, 4, 25, 0xf7f0d0);
            mesh.Box(p + f * 22, f, 4, 19, Cream);
            mesh.Box(p + aim * (19 - kick * 55), aim, 27, 10, Ink);
            mesh.Box(p + aim * (21 - kick * 55), aim, 21, 5, 0x87bac8);
            mesh.Prism(p, 14, 8, 8, 0xffcb49, Ink, 0xef8625);
            mesh.Depth = 100;
            mesh.Disc(p + Vector2.up * 3, 5, Ink, 6);
            if (kick > 0) mesh.Disc(p + aim * 34, kick * 130, Cream, 5);
        }

        /// <summary>
        /// 普通怪快速怪重甲怪和首领采用不同体型及轮廓
        /// </summary>
        private void Enemy(Vector2 p, float r, int kind, float time, bool flash, bool frozen, float ratio)
        {
            mesh.Depth = 53;
            mesh.Disc(p + new Vector2(2, -4), r, 0xb67559, 8);
            p.y += Mathf.Sin(time * 11 + p.x * .13f) * 2;
            int color = flash ? Cream : frozen ? 0x72eeff : kind == 3 ? 0xab65eb : kind == 2 ? 0xbe424c : kind == 1 ? 0xff9536 : 0xfa555c;
            mesh.Prism(p, r * 1.12f, r * .8f, kind == 1 ? 5 : 7, color, 0x6e2546, 0xad3651);
            mesh.Depth = 82;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 q = p + new Vector2(i * r * .6f, r * .7f);
                mesh.Tri(q - Vector2.right * r * .3f, q + Vector2.right * r * .3f,
                    q + new Vector2(i * r * .42f, r * (kind >= 2 ? .85f : .44f)), kind == 3 ? 0xffca44 : Ink);
                Vector2 eye = p + Vector2.right * (r * i * .35f);
                mesh.Box(eye, Unit(i * .29f), .67f * r, .48f * r, Ink);
                mesh.Box(eye, Unit(i * .29f), .34f * r, .2f * r, Cream);
            }
            if (ratio >= 1 || kind == 3) return;
            Vector2 bar = p + Vector2.up * (r + 10);
            mesh.Box(bar, Vector2.right, 28, 5, Ink);
            mesh.Box(bar - Vector2.right * (13 * (1 - ratio)), Vector2.right, 26 * ratio, 3, 0xff7552);
        }

        #endregion

        #region 增益表现

        /// <summary>
        /// 以轮盘图案区分闪电火焰毒液引力斩杀吸血暴击和标记
        /// </summary>
        private void ExtraSymbol(Vector2 p, int id)
        {
            Vector2 x = Vector2.right; // 水平轴
            Vector2 y = Vector2.up; // 垂直轴
            switch (id)
            {
                case OrbitWheel.Chain:
                    mesh.Tri(p + y * 13, p - x * 9 - y, p + x * 3 - y, Ink);
                    mesh.Tri(p - y * 13, p + x * 9 + y, p - x * 3 + y, Ink);
                    break;
                case OrbitWheel.Burn:
                    mesh.Disc(p - y * 3, 9, Ink, 7);
                    mesh.Tri(p - x * 9 - y * 3, p - x * 3 + y * 13, p + x * 7 - y * 2, Ink);
                    mesh.Disc(p - y * 6, 4, Colors[id], 5);
                    break;
                case OrbitWheel.Poison:
                    mesh.Disc(p + y * 2, 10, Ink, 8);
                    mesh.Box(p - y * 7, x, 11, 7, Ink);
                    for (int i = -1; i <= 1; i += 2) mesh.Disc(p + x * i * 4 + y * 2, 3, Colors[id], 5);
                    break;
                case OrbitWheel.Gravity:
                    mesh.Disc(p, 5, Ink);
                    for (int i = 0; i < 3; i++) mesh.Arc(p, 10, 4, Ink, i * Step * 2, 1.6f, 6);
                    break;
                case OrbitWheel.Execute:
                    mesh.Box(p, Unit(.78f), 27, 5, Ink);
                    mesh.Box(p, Unit(-.78f), 27, 5, Ink);
                    break;
                case OrbitWheel.Drain:
                    mesh.Disc(p - y * 4, 8, Ink, 9);
                    mesh.Tri(p - x * 8 - y * 3, p + x * 8 - y * 3, p + y * 13, Ink);
                    mesh.Box(p - y * 4, y, 9, 3, Colors[id]);
                    mesh.Box(p - y * 4, x, 9, 3, Colors[id]);
                    break;
                case OrbitWheel.Critical:
                    for (int i = 0; i < 5; i++)
                        mesh.Tri(p, p + Unit(i * 2 * Step * .6f) * 13, p + Unit((i + 2) * 2 * Step * .6f) * 13, Ink);
                    break;
                case OrbitWheel.Mark:
                    mesh.Arc(p, 9, 3, Ink, count: 12);
                    mesh.Disc(p, 4, Ink, 6);
                    mesh.Box(p, y, 25, 2, Ink);
                    break;
            }
        }

        /// <summary>
        /// 用收缩环和旋转光点标出引力场及毒雾
        /// </summary>
        private void DrawFields(OrbitRun run)
        {
            mesh.Depth = 46;
            foreach (OrbitField field in run.Fields)
            {
                int id = field.Poison > 0 ? OrbitWheel.Poison : OrbitWheel.Gravity; // 区域类型
                float r = field.Radius; // 当前半径
                mesh.Arc(field.Center, r, 3, Dark[id], count: 32);
                for (int i = 0; i < 9; i++)
                {
                    float t = Mathf.Repeat(field.Life * 1.4f + i * .37f, 1); // 粒子相位
                    Vector2 pos = field.Center + Unit(i * 2.4f + run.Time * 3) * (r * t);
                    mesh.Disc(pos, 4, Colors[id], 5);
                }
            }
        }

        /// <summary>
        /// 用状态环和小圆点记录持续伤害与标记层数
        /// </summary>
        private void DrawStatus(Raider enemy)
        {
            mesh.Depth = 86;
            if (enemy.BurnTime > 0) mesh.Arc(enemy.Position, enemy.Radius + 2, 3, Colors[OrbitWheel.Burn], count: 10);
            if (enemy.PoisonTime > 0) mesh.Arc(enemy.Position, enemy.Radius + 5, 3, Colors[OrbitWheel.Poison], count: 10);
            for (int i = 0; i < enemy.Marks; i++)
                mesh.Disc(enemy.Position + new Vector2(-9 + i * 6, -enemy.Radius - 5), 3, Colors[OrbitWheel.Mark], 5);
        }

        #endregion

        /// <summary>
        /// 绘制弹道拖尾与逐步扩张的命中环
        /// </summary>
        private void Effects(OrbitRun run)
        {
            mesh.Depth = 115;
            foreach (Round s in run.Shots)
            {
                int tint = s.Id < 0 ? Cream : Colors[s.Id];
                mesh.Box(s.Position - s.Direction * 7, s.Direction, 14, 4, tint);
                mesh.Disc(s.Position, s.Id == 2 ? 8 : 5, Ink, 7);
                mesh.Disc(s.Position, s.Id == 2 ? 6 : 4, tint, 7);
            }
            foreach (Impact fx in run.Impacts)
            {
                float t = fx.Life / .22f;
                int tint = fx.Id < 0 ? Cream : Colors[fx.Id];
                if (fx.Bolt)
                {
                    Vector2 line = fx.Point - fx.Origin; // 本次闪电连线
                    mesh.Box((fx.Point + fx.Origin) * .5f, line.normalized, line.magnitude, 5 * t, tint);
                }
                mesh.Arc(fx.Point, fx.Radius * (1 - t), t * 5, tint, count: 14);
                for (int i = 0; i < 6; i++)
                {
                    Vector2 d = Unit(i * Step);
                    mesh.Box(fx.Point + d * (fx.Radius * (1.2f - t)), d, t * 10, t * 4, Cream);
                }
            }
        }
    }
}
