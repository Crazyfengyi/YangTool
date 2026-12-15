#if UNITY_EDITOR
/*
 *Copyright(C) 2020 by Test
 *All rights reserved.
 *Author:DESKTOP-JVG8VG4
 *UnityVersion：6000.0.17f1c1
 *创建时间:2025-02-17
 */

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using YangTools;

namespace YangTools
{
    //组件图标
    public abstract class CustomHierarchyWindow
    {
        [InitializeOnLoadMethod]
        static void InitializeOnLoad()
        {
#if UNITY_7000_0_OR_NEWER
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI -= HierarchyWindowItemOnGUI;
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI += HierarchyWindowItemOnGUI;
#else
            EditorApplication.hierarchyWindowItemOnGUI -= HierarchyWindowItemOnGUI;
            EditorApplication.hierarchyWindowItemOnGUI += HierarchyWindowItemOnGUI;
#endif
        }

        private static readonly List<Type> Types = new List<Type>();
        /// <summary>
        /// 在层级窗口绘制不重复的组件图标
        /// </summary>
#if UNITY_7000_0_OR_NEWER
        private static void HierarchyWindowItemOnGUI(EntityId instanceID, Rect selectionRect)
        {
            var go = EditorUtility.EntityIdToObject(instanceID) as GameObject;
#else
        private static void HierarchyWindowItemOnGUI(int instanceID, Rect selectionRect)
        {
            var go = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
#endif
            if (go == null) return;
            Types.Clear();
            var components = go.GetComponents<Component>();
            for (var i = 0; i < components.Length; i++)
            {
                var component = components[i];
                if (component == null) continue;
                if (Types.Contains(component.GetType())) continue;
                Types.Add(component.GetType());
                
                Texture texture = AssetPreview.GetMiniTypeThumbnail(component.GetType()) ??
                                  AssetPreview.GetMiniThumbnail(component);
                if(texture == null) continue;
                Rect rect = selectionRect;
                rect.x += selectionRect.width - (i + 1) * 20f;
                rect.width = 20f;
                GUI.Label(rect,new GUIContent(texture,component.GetType().Name));
            }
        }
    }

    /// <summary>
    /// 缓存并显示 Project 窗口的资源依赖数量
    /// </summary>
    public abstract class CustomProjectWindow
    {
        private static readonly Dictionary<string, GUIContent> DependencyLabels = new Dictionary<string, GUIContent>();

        /// <summary>
        /// 注册资源绘制和项目变化事件
        /// </summary>
        [InitializeOnLoadMethod]
        static void InitializeOnLoad()
        {
            EditorApplication.projectWindowItemOnGUI -= OnProjectWindowItemOnGUI;
            EditorApplication.projectWindowItemOnGUI += OnProjectWindowItemOnGUI;
            EditorApplication.projectChanged -= ClearDependencyCache;
            EditorApplication.projectChanged += ClearDependencyCache;
        }

        /// <summary>
        /// 项目资源变化后清理依赖缓存并刷新显示
        /// </summary>
        private static void ClearDependencyCache()
        {
            DependencyLabels.Clear();
            EditorApplication.RepaintProjectWindow();
        }

        /// <summary>
        /// 获取资源的依赖数量标签并缓存查询结果
        /// </summary>
        private static GUIContent GetDependencyLabel(string guid)
        {
            if (DependencyLabels.TryGetValue(guid, out GUIContent label))
            {
                return label;
            }

            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(assetPath) && !AssetDatabase.IsValidFolder(assetPath))
            {
                int count = AssetDatabase.GetDependencies(assetPath).Length;
                if (count > 0)
                {
                    label = new GUIContent(count.ToString(), "依赖");
                }
            }

            DependencyLabels[guid] = label;
            return label;
        }

        /// <summary>
        /// 仅在重绘事件显示缓存的依赖数量
        /// </summary>
        private static void OnProjectWindowItemOnGUI(string guid, Rect selectionRect)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint || string.IsNullOrEmpty(guid))
            {
                return;
            }

            GUIContent label = GetDependencyLabel(guid);
            if (label == null)
            {
                return;
            }

            Rect rect = selectionRect;
            rect.x += selectionRect.width - 20f;
            rect.width = 20f;
            GUI.Label(rect, label);
        }
    }
}
#endif
