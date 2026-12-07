using TMPro;
using UnityEngine;

namespace YangTools.DamageNumbers
{
    /// <summary>
    /// 可跨场景共享的伤害跳字样式
    /// </summary>
    [CreateAssetMenu(menuName = "YangTools/伤害跳字样式")]
    public sealed class DamageNumberStyle : ScriptableObject
    {
        [SerializeField, Range(0, 7)] private int level = 5; // 默认表现层级
        [SerializeField, Min(1)] private int primaryLimit = 7; // L7 主要跳字数量
        [SerializeField, Min(1)] private float plainSize = 44; // 基础字号
        [SerializeField, Min(1)] private float popSize = 54; // 回弹档字号
        [SerializeField, Min(0)] private float rise = 90; // L1 上飘距离
        [SerializeField, Min(0)] private float popRise = 70; // L2 起上飘距离
        [SerializeField, Min(0.01f)] private float plainLife = 0.8f; // 纯文本寿命
        [SerializeField, Min(0.01f)] private float normalLife = 0.95f; // 普通跳字寿命
        [SerializeField, Min(0.01f)] private float criticalLife = 1.25f; // 暴击跳字寿命
        [SerializeField] private TMP_FontAsset plainFont; // 基础文字字体
        [SerializeField] private TMP_FontAsset numberFont; // 粗体数字字体
        [SerializeField] private Material outline; // 普通数字描边
        [SerializeField] private Material criticalOutline; // 暴击数字描边和光晕
        [SerializeField] private Material totalOutline; // 连击总数描边

        public int Level => level;
        public int PrimaryLimit => primaryLimit;
        public float PlainSize => plainSize;
        public float PopSize => popSize;
        public float Rise => rise;
        public float PopRise => popRise;
        public float PlainLife => plainLife;
        public float NormalLife => normalLife;
        public float CriticalLife => criticalLife;
        public TMP_FontAsset PlainFont => plainFont;
        public TMP_FontAsset NumberFont => numberFont;
        public Material Outline => outline;
        public Material CriticalOutline => criticalOutline;
        public Material TotalOutline => totalOutline;
    }
}
