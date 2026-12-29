using static YangTools.Demos.RiftTrack.OrbitWheel;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 新增卡片与暂停清单共用的属性文案
    /// </summary>
    internal static class OrbitBuffText
    {
        private static readonly string[] Labels = {
            "额外弹射", "灼烧每秒弹伤", "每秒最大生命", "吸附半径", "小怪斩杀线", "吸血比例", "暴击率", "五击爆炸伤害",
            "弹速", "额外射击率", "经验加成", "每秒回盾", "回盾等待", "受到伤害减免", "环外增伤", "首领增伤",
            "中心命中增伤", "切换扇区增伤", "同区每层增伤", "边界效果加成", "每区基础增伤", "仅单区效果", "过环防御伤害"
        }; // 与新增轮盘效果及强化顺序一致

        /// <summary>
        /// 从轮盘颜色和两类强化颜色中选取
        /// </summary>
        internal static int ColorFor(int id) => id < EffectCount ? OrbitView.Colors[id] : id >= Precision ? 0x70e8df : 0xffd054;

        /// <summary>
        /// 原有角色属性沿用各自的展示格式
        /// </summary>
        internal static string Label(int id) => Labels[id < EffectCount ? id - Chain : id - Velocity + EffectCount - Chain];

        /// <summary>
        /// 以实际等级计算轮盘基础强度以及本局角色加成
        /// </summary>
        internal static string Value(OrbitRun run, int id, int rank)
        {
            if (id < EffectCount)
            {
                float value = OrbitRun.EffectAt(id, rank); // 不包含穿环时触发的临时加成
                if (id == Chain) return $"{value} 个";
                if (id == Gravity) return $"{value}";
                return $"{value:0.#}%";
            }
            switch (id)
            {
                case Velocity: return $"{OrbitRun.VelocityAt(rank):0}/秒";
                case DoubleShot: return $"{12 * rank}%";
                case Learning: return $"{15 * rank}%";
                case Regen: return $"{run.RegenAt(rank):0.##}";
                case Recharge: return $"{run.DelayAt(rank):0.##} 秒";
                case Armor: return $"{6 * rank}%";
                case CloseCombat: return $"{20 * rank}%";
                case Hunter: return $"{25 * rank}%";
                case Precision: return $"{50 * rank}%";
                case Switch: return $"{40 * rank}%";
                case Focus: return $"{5 * rank}%";
                case Edge: return $"{100 * rank}%";
                case Mastery: return $"{8 * rank}%";
                case Solo: return $"{60 * rank}%";
                case Guard: return $"{run.ShotDamage * rank:0.##} 点";
                default: return string.Empty;
            }
        }
    }
}
