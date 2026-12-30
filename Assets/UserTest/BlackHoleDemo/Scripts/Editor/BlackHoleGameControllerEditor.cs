#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 在回合控制器上提供本地关卡进度调试入口
    /// </summary>
    [CustomEditor(typeof(BlackHoleGameController))]
    public sealed class BlackHoleGameControllerEditor : Editor
    {
        /// <summary>
        /// 两种操作同时作用于黑洞和飞机 重置前确认以免覆盖正常进度
        /// </summary>
        public override void OnInspectorGUI()
        {
            BlackHoleGameController game = (BlackHoleGameController)target;
            EditorGUILayout.LabelField("关卡进度调试", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("同时修改黑洞和飞机的编辑器本地存档。运行时操作会结束当前回合并返回首页。", MessageType.Info);
            if (GUILayout.Button("一键解锁全部关卡和无限挑战", GUILayout.Height(28)))
                game.SetDebugProgress(true);
            if (GUILayout.Button("重置通关进度") && EditorUtility.DisplayDialog("重置通关进度",
                    "黑洞和飞机都将回到第 1 关，无限挑战会重新锁定。此操作无法撤销。", "确认重置", "取消"))
                game.SetDebugProgress(false);
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
#endif
