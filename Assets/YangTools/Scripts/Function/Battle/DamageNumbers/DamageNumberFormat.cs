using System;
using System.Globalization;

namespace YangTools.DamageNumbers
{
    /// <summary>
    /// 伤害数值的显示格式
    /// </summary>
    public enum DamageNumberFormat
    {
        Automatic,
        Raw,
        Comma,
        English,
        Chinese,
        Scientific
    }

    /// <summary>
    /// 按参考演示的数量级阈值格式化伤害
    /// </summary>
    public static class DamageNumberFormatter
    {
        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture; // 固定数值分隔符
        private static readonly string[] ChineseUnits = { "万", "亿", "兆", "京" }; // 中文单位
        private static readonly string[] EnglishUnits = { "K", "M", "B", "T", "Q" }; // 英文单位

        /// <summary>
        /// 根据表现层级解析自动格式
        /// </summary>
        public static DamageNumberFormat Resolve(DamageNumberFormat format, int level)
        {
            return format == DamageNumberFormat.Automatic
                ? level >= 6 ? DamageNumberFormat.Chinese : DamageNumberFormat.Raw
                : format;
        }

        /// <summary>
        /// 将非负伤害转换为与系统区域无关的文本
        /// </summary>
        public static string Format(double value, DamageNumberFormat format)
        {
            if (double.IsNaN(value) || value <= 0)
                return "0";

            value = Math.Min(value, double.MaxValue);
            return format switch
            {
                DamageNumberFormat.Comma => Round(value).ToString("N0", Culture),
                DamageNumberFormat.Chinese when value >= 1e5 => Shorten(value, 1e4, ChineseUnits),
                DamageNumberFormat.English when value >= 1e4 => Shorten(value, 1e3, EnglishUnits),
                DamageNumberFormat.Scientific when value >= 1e6 => value.ToString("0.00e0", Culture),
                _ => Round(value).ToString(value >= 1e21 ? "G" : "0", Culture).Replace("E", "e")
            };
        }

        /// <summary>
        /// 按伤害演示的整数规则四舍五入
        /// </summary>
        internal static double Round(double value)
        {
            return Math.Round(value, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// 选择适用单位并去掉小数尾零
        /// </summary>
        private static string Shorten(double value, double step, string[] units)
        {
            double divisor = step; // 当前单位的倍数
            int index = 0; // 当前单位
            while (index < units.Length - 1 && value >= divisor * step)
            {
                divisor *= step;
                index++;
            }

            double scaled = value / divisor; // 缩写前的有效值
            int decimals = scaled >= 100 ? 0 : scaled >= 10 ? 1 : 2; // 保留的小数位数
            return Math.Round(scaled, decimals, MidpointRounding.AwayFromZero)
                .ToString(decimals == 0 ? "0" : decimals == 1 ? "0.#" : "0.##", Culture) + units[index];
        }
    }
}
