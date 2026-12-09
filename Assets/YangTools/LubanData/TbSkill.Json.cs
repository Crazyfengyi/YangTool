namespace cfg.skill
{
    /// <summary>
    /// 为技能表提供独立于生成文件的 JSON 加载入口
    /// </summary>
    public sealed partial class TbSkill
    {
        /// <summary>
        /// 使用项目自己的 JSON 解析器加载技能表
        /// </summary>
        public static TbSkill ParseJson(string json)
        {
            return new TbSkill(SimpleJSON.JSON.Parse(json));
        }
    }
}
