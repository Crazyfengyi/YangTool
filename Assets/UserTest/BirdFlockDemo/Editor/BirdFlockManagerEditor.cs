using UnityEditor;

namespace YangTools.Demos
{
    /// <summary>
    /// 使用原生检查器显示障碍物数组并避免脚本重载后 Odin 绘制异常
    /// </summary>
    [CustomEditor(typeof(BirdFlockManager))]
    [CanEditMultipleObjects]
    public sealed class BirdFlockManagerEditor : Editor
    {
        /// <summary>
        /// 保留默认字段分组和序列化行为
        /// </summary>
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
        }
    }
}
