using System.Collections.Generic;

namespace cfg.skill
{
    /// <summary>
    /// 兼容尚未提供展示字段和资源消耗的旧技能创建代码。
    /// </summary>
    public sealed partial class Skill
    {
        /// <summary>
        /// 使用旧参数创建技能，新增字段使用默认值。
        /// </summary>
        public Skill(int id, string name, string desc, AtkData atk, int atkRang, int cd,
            int timelineORbehavior, string resName, long? expireTime, bool batchUseable,
            item.EQuality quality, item.ItemExchange exchangeStream, List<item.ItemExchange> exchangeList,
            item.ItemExchange exchangeColumn)
            : this(id, name, desc, atk, atkRang, cd, timelineORbehavior, resName, expireTime,
                batchUseable, quality, exchangeStream, exchangeList, exchangeColumn, null, 0f)
        {
        }
    }
}
