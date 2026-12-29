using System;
using UnityEngine;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 对应大厅的四种关卡目标
    /// </summary>
    internal enum OrbitMode { Survival, Waves, Endless, Hunt }

    /// <summary>
    /// 战斗时钟只在作战阶段推进
    /// </summary>
    internal enum Phase { Lobby, Battle, Choice, Pause, Result }

    /// <summary>
    /// 四种模式共享的首版调试参数
    /// </summary>
    [Serializable]
    public sealed class OrbitRules
    {
        [Min(1)] public float duration = 180; // 限时秒数
        [Min(1)] public int waveCount = 10; // 挑战总波数
        [Min(1)] public float health = 100; // 初始生命
        [Min(0)] public float shield = 30; // 初始护盾
        [Min(0)] public float recoveryDelay = 3; // 护盾恢复延迟
        [Min(0)] public float recoveryRate = 10; // 每秒回盾
        [Min(1)] public float damage = 12; // 基础弹伤害
        [Min(.05f)] public float fireInterval = .19f; // 射击间隔
        [Min(1)] public float degreesPerSecond = 24; // 角色每秒绕行角度
        [Min(.1f)] public float spawnInterval = 1.35f; // 初始出怪间隔
        [Min(1)] public float enemyHealth = 23; // 普通怪基础生命
        [Min(1)] public float bossHealth = 920; // 首领基础生命
        [Min(1)] public int firstLevelKills = 2; // 首次升级击杀数
    }

    /// <summary>
    /// 管理轮盘槽位和本局强化候选
    /// </summary>
    internal sealed class OrbitWheel
    {
        internal const float Radius = 206; // 环中心线半径
        internal const int Count = 6; // 最大扇区数
        internal const int MaxRank = 5; // 自动进化等级
        internal const int Chain = 6, Burn = 7, Poison = 8, Gravity = 9; // 连锁与持续效果
        internal const int Execute = 10, Drain = 11, Critical = 12, Mark = 13; // 单体与标记效果
        internal const int EffectCount = 14; // 可选轮盘效果总数
        internal const int Damage = 14, Health = 15, Shield = 16, Speed = 17, FireRate = 18; // 基础强化
        internal const int Velocity = 19, DoubleShot = 20, Learning = 21, Regen = 22, Recharge = 23; // 射击与恢复强化
        internal const int Armor = 24, CloseCombat = 25, Hunter = 26; // 攻防强化
        internal const int Precision = 27, Switch = 28, Focus = 29, Edge = 30; // 操作机制
        internal const int Mastery = 31, Solo = 32, Guard = 33; // 构筑机制
        internal const int SpeedPercent = 5, FireRatePercent = 15; // 每级基础速度加成
        internal const int HealthGain = 25, ShieldGain = 15; // 同时增加当前值和上限
        internal static readonly string[] Names = {
            "分裂", "冰冻", "重击", "穿透", "爆炸", "击退", "连锁闪电", "灼烧", "剧毒", "引力", "斩杀", "吸血", "暴击", "标记",
            "火力强化", "生命强化", "护盾扩容", "移速提升", "射速提升", "子弹加速", "双重射击", "经验强化", "护盾再生", "快速充能",
            "强化装甲", "近战反制", "首领猎手", "精准校准", "切换过载", "持续聚能", "边界共鸣", "轮盘大师", "单核专精", "紧急防御"
        };
        internal static readonly string[] Evolutions = {
            "追踪分裂", "极寒冰爆", "破甲弹", "回旋弹", "连环爆弹", "冲击波", "雷暴", "燎原", "毒雾", "微型黑洞", "死亡宣告", "血能转化", "致命一击", "连锁引爆"
        };
        internal readonly int[] Slots = new int[Count]; // 槽位对应的增益编号
        internal readonly int[] Levels = new int[Names.Length]; // 扇区和角色强化等级
        internal readonly float[] Flash = new float[Count]; // 过环反馈
        internal readonly int[] Cards = new int[3]; // 当次可选强化
        internal float Angle; // 首槽朝向弧度
        private readonly int[] pool = new int[Names.Length]; // 不放回抽取的候选表
        internal int SectorCount { get; private set; }
        internal float SectorAngle => 2 * Mathf.PI / Mathf.Max(1, SectorCount);
        internal float SoloBonus => SectorCount == 1 && Levels[Solo] > 0 ? .6f : 0;
        internal float MasteryBonus => Levels[Mastery] * SectorCount * .08f;
        internal int Stacks { get; private set; }
        private int lastEffect; // 前一颗穿环主弹的效果

        /// <summary>
        /// 返回不含主弹的分裂弹数量
        /// </summary>
        internal static int SplitCount(int rank) => rank == 0 ? 0 : rank + 1;

        /// <summary>
        /// 返回命中后的移动速度削减比例
        /// </summary>
        internal static float SlowRatio(int rank) => rank == 0 ? 0 : .24f + rank * .09f;

        /// <summary>
        /// 未获得重击时使用基础伤害倍率
        /// </summary>
        internal static float HeavyMultiplier(int rank) => rank == 0 ? 1 : 1.6f + .4f * rank;

        /// <summary>
        /// 返回首次命中后仍能穿透的次数
        /// </summary>
        internal static int PierceCount(int rank) => rank == 0 ? 0 : rank + 1;

        /// <summary>
        /// 返回爆炸影响半径
        /// </summary>
        internal static int BlastRadius(int rank) => rank == 0 ? 0 : 36 + 10 * rank;

        /// <summary>
        /// 返回未计算首领抗性的基础击退距离
        /// </summary>
        internal static int PushDistance(int rank) => rank == 0 ? 0 : 22 + 7 * rank;

        /// <summary>
        /// 清空上局轮盘和动画
        /// </summary>
        internal void Reset()
        {
            Array.Fill(Slots, -1);
            Array.Clear(Levels, 0, Levels.Length);
            Array.Clear(Flash, 0, Count);
            Angle = Mathf.PI / 2;
            SectorCount = 0;
            Stacks = 0;
            lastEffect = -1;
        }

        /// <summary>
        /// 根据交点角度选取唯一槽位
        /// </summary>
        internal int Index(Vector2 point)
        {
            if (SectorCount == 0) return -1;
            float angle = Angle - Mathf.Atan2(point.y, point.x); // 相对首区中心的顺时针角度
            return Mathf.FloorToInt(Mathf.Repeat(angle / SectorAngle + .5f, SectorCount)) % SectorCount;
        }

        /// <summary>
        /// 按实际交点计算中心或边界强化并记录连续穿环
        /// </summary>
        internal void Empower(Round shot, int slot)
        {
            float center = Angle - slot * SectorAngle; // 扇区中线
            float offset = Mathf.Atan2(shot.Position.y, shot.Position.x) - center; // 相对中线的弧度
            float distance = Mathf.Abs(Mathf.Atan2(Mathf.Sin(offset), Mathf.Cos(offset))) / SectorAngle;
            bool same = lastEffect == shot.Id; // 连续命中同一增益
            Stacks = same && Levels[Focus] > 0 ? Mathf.Min(10, Stacks + 1) : 0;
            float bonus = Stacks * .05f; // 额外弹伤
            if (distance <= .1f && Levels[Precision] > 0) bonus += .5f;
            if (lastEffect >= 0 && !same && Levels[Switch] > 0) bonus += .4f;
            shot.Power *= 1 + bonus;
            shot.Scale = 1 + SoloBonus;
            if (SectorCount > 1 && distance >= .45f && Levels[Edge] > 0) shot.Scale += 1;
            lastEffect = shot.Id;
        }

        /// <summary>
        /// 满盘时只允许强化已有扇区
        /// </summary>
        internal void Deal(System.Random random)
        {
            int n = 0; // 可升级的已装效果
            for (int i = 0; i < SectorCount; i++)
                if (Levels[Slots[i]] < MaxRank) pool[n++] = Slots[i];
            int kept = Mathf.Min(n, 1); // 为现有构筑保留一次强化机会
            Draw(random, 0, kept, n);
            if (SectorCount < Count)
                for (int i = 0; i < EffectCount; i++)
                    if (Levels[i] == 0) pool[n++] = i;
            int effects = Mathf.Min(n, Cards.Length - 1); // 本次轮盘选项数量
            Draw(random, kept, effects, n);
            n = effects;
            for (int i = EffectCount; i < Names.Length; i++)
            {
                if (i == Solo && SectorCount != 1) continue;
                if ((i == Switch || i == Edge) && SectorCount < 2) continue;
                if (i >= Precision && i != Guard && SectorCount == 0) continue;
                if (Levels[i] < Limit(i)) pool[n++] = i;
            }
            Draw(random, effects, Cards.Length, n);
        }

        /// <summary>
        /// 机制只解锁一次 火力生命和护盾可无限叠加
        /// </summary>
        private static int Limit(int id) => id >= Precision ? 1 :
            id >= Damage && id <= Shield ? int.MaxValue : MaxRank;

        /// <summary>
        /// 从指定区间不放回抽取候选
        /// </summary>
        private void Draw(System.Random random, int start, int end, int size)
        {
            for (int i = start; i < end; i++)
            {
                int j = random.Next(i, size); // 本次抽中的候选
                (pool[i], pool[j]) = (pool[j], pool[i]);
                Cards[i] = pool[i];
            }
        }

        /// <summary>
        /// 新增效果插入最靠近弹道的扇区并保留原有相对顺序
        /// </summary>
        internal void Install(int id, Vector2 focus)
        {
            if (Levels[id] >= Limit(id)) return;
            if (id >= EffectCount)
            {
                Levels[id]++;
                return;
            }
            if (Levels[id] == 0)
            {
                if (SectorCount >= Count) return;
                SectorCount++;
                int index = Index(focus); // 新扇区在均分后的序号
                int moved = SectorCount - index - 1; // 后移的旧扇区数
                Array.Copy(Slots, index, Slots, index + 1, moved);
                Array.Copy(Flash, index, Flash, index + 1, moved);
                Slots[index] = id;
            }
            Levels[id] = Mathf.Min(MaxRank, Levels[id] + 1);
            Flash[Array.IndexOf(Slots, id)] = .36f;
        }
    }

    /// <summary>
    /// 在同一平面坐标系内计算弹道与环或敌人的首次交点
    /// </summary>
    internal static class OrbitMath
    {
        internal const float Step = Mathf.PI / 3; // 六向装饰间隔
        internal const float Track = 293; // 角色轨道半径

        /// <summary>
        /// 将弧度转换为平面单位向量
        /// </summary>
        internal static Vector2 Unit(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        /// <summary>
        /// 返回射线向内进入圆形区域的距离
        /// </summary>
        internal static float Entry(Vector2 relative, Vector2 direction, float radius)
        {
            float c = relative.sqrMagnitude - radius * radius;
            if (c <= 0) return 0;
            float b = -Vector2.Dot(relative, direction);
            float d = b * b - c;
            return b > 0 && d >= 0 ? b - Mathf.Sqrt(d) : float.PositiveInfinity;
        }
    }
}
