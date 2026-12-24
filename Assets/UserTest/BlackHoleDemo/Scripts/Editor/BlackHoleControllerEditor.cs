#if UNITY_EDITOR
using UnityEditor;

namespace BlackHoleDemo
{
    /// <summary>
    /// 使用原生检查器绘制黑洞数组 避免 Odin 在脚本重载后引用旧的绘制配置
    /// </summary>
    [CustomEditor(typeof(BlackHoleController))]
    [CanEditMultipleObjects]
    public sealed class BlackHoleControllerEditor : Editor
    {
        /// <summary>
        /// 保留 Unity 序列化字段和预制体覆盖操作
        /// </summary>
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
        }
    }
}
#endif
