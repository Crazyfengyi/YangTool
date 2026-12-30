#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 按武器解锁顺序并排编辑时间与摧毁条件
    /// </summary>
    [CustomEditor(typeof(BomberController))]
    [CanEditMultipleObjects]
    public sealed class BomberControllerEditor : Editor
    {
        private static readonly string[] Labels =
        {
            "Lv.2  双排", "Lv.3  三路散射", "Lv.4  集束炸弹", "Lv.5  环形轰炸", "MAX  巨型炸弹"
        }; // 每行解锁的武器

        /// <summary>
        /// 固定五行避免误删或拖动升级条件
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
            DrawPropertiesExcluding(serializedObject, "upgrades", "m_Script");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("飞机升级条件", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("摧毁数按整局累计  时间从获得上一档武器开始计算\n秒数以 60 秒回合为基准  设为 0 可取消等待", MessageType.None);
            SerializedProperty rules = serializedObject.FindProperty("upgrades");
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("解锁武器", GUILayout.Width(108));
                GUILayout.Label("累计摧毁数", EditorStyles.centeredGreyMiniLabel, GUILayout.Width(76));
                GUILayout.Label("最短秒数", EditorStyles.centeredGreyMiniLabel, GUILayout.Width(76));
            }
            for (int i = 0; i < rules.arraySize; i++)
            {
                SerializedProperty rule = rules.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(Labels[i], GUILayout.Width(108));
                    EditorGUILayout.PropertyField(rule.FindPropertyRelative("hits"), GUIContent.none, GUILayout.Width(76));
                    EditorGUILayout.PropertyField(rule.FindPropertyRelative("seconds"), GUIContent.none, GUILayout.Width(76));
                }
            }
            serializedObject.ApplyModifiedProperties();
        }
    }
}
#endif
