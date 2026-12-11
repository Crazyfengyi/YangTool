using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 卡牌闪膜纹理编辑窗口
/// </summary>
public class FoilEditorWindow : EditorWindow
{
    private const double LoopDuration = 4.0; // 自动循环完整往返时间
    private const float LoopRange = 0.8f; // 自动循环角度范围
    [SerializeField] private FoilProject project; // 当前工程
    private SerializedObject serializedProject; // 工程序列化对象
    private Texture2D channels; // 合成通道预览
    private Texture2D layerChannels; // 当前层通道预览
    private Texture2D drawingOverlay; // 当前图层的绘制区域预览
    private Texture2DArray layerTextures; // 启用图层的独立通道
    private Texture2D layerSettings; // 各图层反光参数
    private int layerCount; // 启用图层数量
    private readonly Texture2D[] grayChannels = new Texture2D[3]; // 单通道预览
    private RenderTexture preview; // 闪膜动态预览
    private Material previewMaterial; // 预览材质
    private PreviewRenderUtility previewRenderer; // 透视预览相机
    private Mesh previewMesh; // 卡牌平面网格
    private Vector2 scroll; // 参数面板滚动位置
    private int selectedLayer; // 当前图层
    private int previewMode; // 通道显示模式
    private int drawMode; // 绘制模式
    private int shapeVertex = -1; // 正在拖动的图案顶点
    private float brushSize = 0.04f; // 画笔大小
    private bool showPaths = true; // 是否显示路径和顶点
    private FoilStroke activeStroke; // 当前绘制的路径
    private readonly List<Vector2> polygon = new List<Vector2>(); // 待完成的多边形
    private Vector2 previewAngle; // 手动预览角度
    private bool autoRotate = true; // 自动旋转
    private bool autoLoop; // 自动循环闪光
    private double loopElapsed; // 已播放的循环时间
    private double lastUpdateTime; // 上次编辑器更新时间
    private double rebuildAt; // 下次更新预览时间
    private bool dirty = true; // 通道是否需要更新
    private string status = ""; // 操作状态
    private static readonly string[] PreviewModes = { "动态闪膜", "RGB 合成", "R 强度", "G 横向", "B 纵向", "当前层" };
    private static readonly string[] DrawModes = { "查看", "排除闪膜", "恢复闪膜", "刻线画笔", "擦除刻线", "排除多边形", "刻线多边形" };

    /// <summary>
    /// 打开卡牌闪膜编辑器
    /// </summary>
    [MenuItem("YangTools/卡牌闪膜编辑器")]
    public static void Open()
    {
        var window = GetWindow<FoilEditorWindow>();
        window.titleContent = new GUIContent("卡牌闪膜编辑器");
        window.minSize = new Vector2(850, 600);
        window.Show();
    }

    /// <summary>
    /// 初始化窗口状态
    /// </summary>
    private void OnEnable()
    {
        wantsMouseMove = true;
        if (project == null) project = CreateInstance<FoilProject>();
        serializedProject = new SerializedObject(project);
        Undo.undoRedoPerformed += OnUndoRedo;
        EditorApplication.update += Tick;
        lastUpdateTime = EditorApplication.timeSinceStartup;
        dirty = true;
    }

    /// <summary>
    /// 释放窗口持有的临时资源
    /// </summary>
    private void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndoRedo;
        EditorApplication.update -= Tick;
        ReleasePreview();
    }

    /// <summary>
    /// 更新预览与自动旋转
    /// </summary>
    private void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (autoLoop && previewMode == 0)
        {
            loopElapsed = (loopElapsed + Math.Max(0, now - lastUpdateTime)) % LoopDuration;
            previewAngle = new Vector2(Mathf.Sin((float)(loopElapsed / LoopDuration * Math.PI * 2)) * LoopRange, 0);
        }
        lastUpdateTime = now;
        if (dirty && now >= rebuildAt) Rebuild();
        if ((autoRotate || autoLoop) && previewMode == 0) Repaint();
    }

    /// <summary>
    /// 撤销后重建预览
    /// </summary>
    private void OnUndoRedo()
    {
        if (project != null) serializedProject = new SerializedObject(project);
        MarkDirty();
    }

    /// <summary>
    /// 绘制编辑界面
    /// </summary>
    private void OnGUI()
    {
        if (project == null) OnEnable();
        serializedProject.Update();
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("新建", EditorStyles.toolbarButton, GUILayout.Width(55))) NewProject();
        if (GUILayout.Button("打开工程", EditorStyles.toolbarButton, GUILayout.Width(80))) OpenProject();
        if (GUILayout.Button("保存工程", EditorStyles.toolbarButton, GUILayout.Width(80))) SaveProject();
        if (GUILayout.Button("导出图片", EditorStyles.toolbarButton, GUILayout.Width(80))) ExportImages();
        if (GUILayout.Button("生成材质", EditorStyles.toolbarButton, GUILayout.Width(80))) ExportMaterial();
        GUILayout.FlexibleSpace();
        GUILayout.Label(status, EditorStyles.miniLabel);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        DrawSettings();
        DrawPreview();
        EditorGUILayout.EndHorizontal();
    }

    /// <summary>
    /// 绘制工程参数和图层编辑区
    /// </summary>
    private void DrawSettings()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Width(350));
        EditorGUI.BeginChangeCheck();
        EditorGUILayout.LabelField("卡牌与输出", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedProject.FindProperty("card"), new GUIContent("卡牌底图"));
        EditorGUILayout.PropertyField(serializedProject.FindProperty("cardBackground"), new GUIContent("卡牌背景色"));
        EditorGUILayout.PropertyField(serializedProject.FindProperty("width"), new GUIContent("宽度"));
        EditorGUILayout.PropertyField(serializedProject.FindProperty("height"), new GUIContent("高度"));
        EditorGUILayout.PropertyField(serializedProject.FindProperty("intensity"), new GUIContent("闪膜强度"));
        EditorGUILayout.PropertyField(serializedProject.FindProperty("sharpness"), new GUIContent("反光锐度"));
        EditorGUILayout.PropertyField(serializedProject.FindProperty("rainbow"), new GUIContent("彩虹强度"));
        EditorGUILayout.Space(8);
        DrawLayers();
        bool changed = EditorGUI.EndChangeCheck();
        if (serializedProject.ApplyModifiedProperties() || changed)
        {
            project.width = Mathf.Clamp(project.width, 16, 2048);
            project.height = Mathf.Clamp(project.height, 16, 2048);
            MarkDirty();
        }
        EditorGUILayout.EndScrollView();
    }

    /// <summary>
    /// 绘制图层列表与选中图层参数
    /// </summary>
    private void DrawLayers()
    {
        EditorGUILayout.LabelField("贴膜层", EditorStyles.boldLabel);
        SerializedProperty layers = serializedProject.FindProperty("layers");
        if (layers.arraySize == 0) layers.InsertArrayElementAtIndex(0);
        selectedLayer = Mathf.Clamp(selectedLayer, 0, layers.arraySize - 1);
        for (int i = 0; i < layers.arraySize; i++)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(layer.FindPropertyRelative("enabled"), GUIContent.none, GUILayout.Width(18));
            if (GUILayout.Toggle(selectedLayer == i, layer.FindPropertyRelative("name").stringValue, EditorStyles.miniButton) && selectedLayer != i) { selectedLayer = i; MarkDirty(); }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("新增"))
        {
            serializedProject.ApplyModifiedProperties();
            Undo.RecordObject(project, "新增闪膜层");
            project.layers.Add(new FoilLayer());
            selectedLayer = project.layers.Count - 1;
            EditorUtility.SetDirty(project);
            serializedProject.Update();
            MarkDirty();
            GUIUtility.ExitGUI();
        }
        if (GUILayout.Button("复制")) { layers.InsertArrayElementAtIndex(selectedLayer); selectedLayer++; }
        using (new EditorGUI.DisabledScope(layers.arraySize <= 1))
            if (GUILayout.Button("删除")) { layers.DeleteArrayElementAtIndex(selectedLayer); selectedLayer = Mathf.Clamp(selectedLayer, 0, layers.arraySize - 1); }
        if (GUILayout.Button("上移") && selectedLayer > 0) { layers.MoveArrayElement(selectedLayer, selectedLayer - 1); selectedLayer--; }
        if (GUILayout.Button("下移") && selectedLayer < layers.arraySize - 1) { layers.MoveArrayElement(selectedLayer, selectedLayer + 1); selectedLayer++; }
        EditorGUILayout.EndHorizontal();
        SerializedProperty current = layers.GetArrayElementAtIndex(selectedLayer);
        Field(current, "name", "名称");
        Field(current, "channelImage", "独立 RGB 通道图");
        Field(current, "mask", "图片蒙版");
        EditorGUILayout.LabelField("图层反光", EditorStyles.boldLabel);
        Field(current, "reflectionIntensity", "强度倍率");
        Field(current, "reflectionSharpness", "锐度倍率");
        Field(current, "rainbowStrength", "彩虹倍率");
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("R 点阵", EditorStyles.boldLabel);
        Field(current, "shape", "图案");
        Field(current, "diameter", "直径（像素）");
        Field(current, "spacingX", "横向间距");
        Field(current, "spacingY", "纵向间距");
        Field(current, "rowOffset", "奇数行错位");
        Field(current, "jitter", "位置抖动");
        EditorGUILayout.Slider(current.FindPropertyRelative("density"), 0, 1, new GUIContent("点阵密度"));
        EditorGUILayout.Slider(current.FindPropertyRelative("strength"), 0, 1, new GUIContent("反光强度"));
        Field(current, "seed", "随机种子");
        if (GUILayout.Button("随机种子")) current.FindPropertyRelative("seed").intValue = UnityEngine.Random.Range(0, int.MaxValue);
        if ((FoilShape)current.FindPropertyRelative("shape").enumValueIndex == FoilShape.Custom) DrawCustomShape(current);
        EditorGUILayout.LabelField("G / B 角度场", EditorStyles.boldLabel);
        Field(current, "centerSample", "图形中心采样");
        DrawAngle(current, "X", "横向 G");
        DrawAngle(current, "Y", "纵向 B");
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("蒙版与刻线", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(current.FindPropertyRelative("strokes"), new GUIContent("已绘制路径和顶点"), true);
        drawMode = EditorGUILayout.Popup("工具", drawMode, DrawModes);
        brushSize = EditorGUILayout.Slider("画笔大小", brushSize, 0.002f, 0.25f);
        showPaths = EditorGUILayout.Toggle("显示路径和顶点", showPaths);
        EditorGUILayout.HelpBox("在右侧预览上绘制。多边形逐点点击后使用完成按钮。Ctrl+Z / Ctrl+Y 可撤销和重做。", MessageType.None);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("完成多边形")) FinishPolygon();
        if (GUILayout.Button("取消路径")) { polygon.Clear(); Repaint(); }
        EditorGUILayout.EndHorizontal();
        if (GUILayout.Button("清空当前层绘制"))
        {
            serializedProject.ApplyModifiedProperties();
            Undo.RecordObject(project, "清空闪膜绘制");
            project.layers[selectedLayer].strokes.Clear();
            EditorUtility.SetDirty(project);
            serializedProject.Update();
            MarkDirty();
        }
    }

    /// <summary>
    /// 绘制指定字段
    /// </summary>
    private static void Field(SerializedProperty parent, string name, string label)
    {
        EditorGUILayout.PropertyField(parent.FindPropertyRelative(name), new GUIContent(label), true);
    }

    /// <summary>
    /// 绘制方向场参数
    /// </summary>
    private static void DrawAngle(SerializedProperty layer, string axis, string title)
    {
        EditorGUILayout.LabelField(title, EditorStyles.miniBoldLabel);
        Field(layer, "angle" + axis, "模式");
        Field(layer, "angle" + axis + "Min", "最小值");
        Field(layer, "angle" + axis + "Max", "最大值");
        if ((FoilAngleMode)layer.FindPropertyRelative("angle" + axis).enumValueIndex == FoilAngleMode.Image)
            Field(layer, "angleImage" + axis, "角度图");
    }

    /// <summary>
    /// 编辑自定义多边形图案
    /// </summary>
    private void DrawCustomShape(SerializedProperty layer)
    {
        SerializedProperty points = layer.FindPropertyRelative("customShape");
        DrawShapeCanvas(points);
        EditorGUILayout.PropertyField(points, new GUIContent("自定义顶点（-0.5 至 0.5）"), true);
        EditorGUILayout.HelpBox("左键添加或拖动顶点 右键删除顶点", MessageType.None);
        if (GUILayout.Button("导入 SVG 路径或多边形")) ImportSvg(points);
    }

    /// <summary>
    /// 通过图形交互编辑自定义图案顶点
    /// </summary>
    private void DrawShapeCanvas(SerializedProperty points)
    {
        Rect rect = GUILayoutUtility.GetRect(180, 180, GUILayout.ExpandWidth(false));
        EditorGUI.DrawRect(rect, new Color(0.12f, 0.15f, 0.19f));
        Func<Vector2, Vector2> toScreen = point => new Vector2(rect.center.x + point.x * rect.width, rect.center.y - point.y * rect.height);
        Handles.BeginGUI();
        Handles.color = Color.cyan;
        if (points.arraySize > 1)
        {
            for (int i = 0; i < points.arraySize; i++)
                Handles.DrawLine(toScreen(points.GetArrayElementAtIndex(i).vector2Value), toScreen(points.GetArrayElementAtIndex((i + 1) % points.arraySize).vector2Value));
        }
        for (int i = 0; i < points.arraySize; i++) Handles.DrawSolidDisc(toScreen(points.GetArrayElementAtIndex(i).vector2Value), Vector3.forward, 4);
        Handles.EndGUI();
        Event e = Event.current;
        int control = GUIUtility.GetControlID(FocusType.Passive, rect);
        EventType eventType = e.GetTypeForControl(control);
        if (eventType == EventType.MouseDown && rect.Contains(e.mousePosition))
        {
            int nearest = -1;
            float distance = 9;
            for (int i = 0; i < points.arraySize; i++)
            {
                float candidate = Vector2.Distance(e.mousePosition, toScreen(points.GetArrayElementAtIndex(i).vector2Value));
                if (candidate < distance) { distance = candidate; nearest = i; }
            }
            if (e.button == 1 && nearest >= 0) points.DeleteArrayElementAtIndex(nearest);
            else if (e.button == 0)
            {
                if (nearest < 0) { nearest = points.arraySize; points.InsertArrayElementAtIndex(nearest); }
                shapeVertex = nearest;
                GUIUtility.hotControl = control;
                points.GetArrayElementAtIndex(nearest).vector2Value = new Vector2(Mathf.Clamp((e.mousePosition.x - rect.center.x) / rect.width, -0.5f, 0.5f), Mathf.Clamp((rect.center.y - e.mousePosition.y) / rect.height, -0.5f, 0.5f));
            }
            GUI.changed = true;
            e.Use();
        }
        if (shapeVertex >= 0 && GUIUtility.hotControl == control && e.button == 0 && eventType == EventType.MouseDrag)
        {
            if (shapeVertex < points.arraySize)
                points.GetArrayElementAtIndex(shapeVertex).vector2Value = new Vector2(Mathf.Clamp((e.mousePosition.x - rect.center.x) / rect.width, -0.5f, 0.5f), Mathf.Clamp((rect.center.y - e.mousePosition.y) / rect.height, -0.5f, 0.5f));
            GUI.changed = true;
            e.Use();
        }
        if (eventType == EventType.MouseUp && GUIUtility.hotControl == control)
        {
            GUIUtility.hotControl = 0;
            shapeVertex = -1;
            e.Use();
        }
    }

    /// <summary>
    /// 从 SVG 导入闭合轮廓
    /// </summary>
    private void ImportSvg(SerializedProperty points)
    {
        string path = EditorUtility.OpenFilePanel("选择 SVG", "", "svg");
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            List<Vector2> vertices = FoilSvgImporter.Load(path);
            points.arraySize = vertices.Count;
            for (int i = 0; i < vertices.Count; i++) points.GetArrayElementAtIndex(i).vector2Value = vertices[i];
            status = "已导入 SVG 轮廓";
        }
        catch (Exception exception) { EditorUtility.DisplayDialog("SVG 导入失败", exception.Message, "确定"); }
    }

    /// <summary>
    /// 绘制图片及交互预览
    /// </summary>
    private void DrawPreview()
    {
        EditorGUILayout.BeginVertical();
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        int mode = EditorGUILayout.Popup(previewMode, PreviewModes, EditorStyles.toolbarPopup, GUILayout.Width(120));
        if (mode != previewMode) { previewMode = mode; Repaint(); }
        bool rotate = GUILayout.Toggle(autoRotate, "自动旋转", EditorStyles.toolbarButton, GUILayout.Width(80));
        if (rotate != autoRotate)
        {
            if (!rotate) previewAngle = GetAutomaticAngle();
            autoRotate = rotate;
            if (autoRotate) autoLoop = false;
        }
        bool loop = GUILayout.Toggle(autoLoop, "自动循环", EditorStyles.toolbarButton, GUILayout.Width(80));
        if (loop != autoLoop)
        {
            autoLoop = loop;
            if (autoLoop) autoRotate = false;
            lastUpdateTime = EditorApplication.timeSinceStartup;
        }
        if (GUILayout.Button("居中", EditorStyles.toolbarButton, GUILayout.Width(50)))
        {
            autoRotate = false;
            autoLoop = false;
            previewAngle = Vector2.zero;
        }
        if (GUILayout.Button("更新", EditorStyles.toolbarButton, GUILayout.Width(50))) Rebuild();
        EditorGUILayout.EndHorizontal();
        Rect available = GUILayoutUtility.GetRect(100, 10000, 100, 10000, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        EditorGUI.DrawRect(available, new Color(0.10f, 0.12f, 0.16f));
        float aspect = Mathf.Max(1, project.width) / (float)Mathf.Max(1, project.height);
        float height = Mathf.Min(available.height - 30, (available.width - 30) / aspect);
        height = Mathf.Max(1, height);
        Rect cardRect = new Rect(available.center.x - height * aspect / 2, available.center.y - height / 2, height * aspect, height);
        Texture image = channels;
        
        if (previewMode == 0)
        {
            if (Event.current.type == EventType.Repaint) UpdatePreview();
            image = preview;
        }
        else if (previewMode == 5) image = layerChannels;
        else if (previewMode >= 2 && previewMode <= 4 && channels != null)
        {
            image = grayChannels[previewMode - 2];
        }
        if (image != null) GUI.DrawTexture(cardRect, image, ScaleMode.StretchToFill, previewMode == 0 && drawMode == 0 && !autoLoop);
        if (drawMode != 0 && drawingOverlay != null) GUI.DrawTexture(cardRect, drawingOverlay, ScaleMode.StretchToFill, true);
        HandleDrawing(cardRect);
        if (drawMode != 0) DrawDrawingGuides(cardRect);
        GUILayout.Label("拖动预览可调整角度，选择绘制工具后可直接编辑蒙版与刻线", EditorStyles.centeredGreyMiniLabel);
        EditorGUILayout.EndVertical();
    }

    /// <summary>
    /// 将归一化卡片坐标转换为界面坐标
    /// </summary>
    private static Vector2 ToGui(Rect rect, Vector2 point)
    {
        return new Vector2(rect.x + point.x * rect.width, rect.yMax - point.y * rect.height);
    }

    /// <summary>
    /// 绘制当前图层路径 多边形顶点和画笔范围
    /// </summary>
    private void DrawDrawingGuides(Rect rect)
    {
        Event current = Event.current;
        if (current.type == EventType.MouseMove) Repaint();
        if (current.type != EventType.Repaint) return;
        Vector2 mouse = current.mousePosition;
        bool inside = rect.Contains(mouse);
        GUI.BeginGroup(rect);
        Rect localRect = new Rect(0, 0, rect.width, rect.height);
        Handles.BeginGUI();
        Color previous = Handles.color;
        if (showPaths && selectedLayer >= 0 && selectedLayer < project.layers.Count)
        {
            foreach (FoilStroke stroke in project.layers[selectedLayer].strokes)
            {
                Handles.color = stroke.engraving
                    ? (stroke.erase ? new Color(0.35f, 0.55f, 1f, 0.9f) : new Color(0.2f, 0.9f, 1f, 0.9f))
                    : (stroke.erase ? new Color(0.3f, 1f, 0.5f, 0.9f) : new Color(1f, 0.5f, 0.25f, 0.9f));
                for (int i = 1; i < stroke.points.Count; i++)
                    Handles.DrawLine(ToGui(localRect, stroke.points[i - 1]), ToGui(localRect, stroke.points[i]));
                if (stroke.polygon && stroke.points.Count > 2)
                {
                    Handles.DrawLine(ToGui(localRect, stroke.points[stroke.points.Count - 1]), ToGui(localRect, stroke.points[0]));
                    foreach (Vector2 point in stroke.points) Handles.DrawSolidDisc(ToGui(localRect, point), Vector3.forward, 3);
                }
            }
        }
        if (polygon.Count > 0 && drawMode >= 5)
        {
            Handles.color = Color.yellow;
            for (int i = 1; i < polygon.Count; i++) Handles.DrawLine(ToGui(localRect, polygon[i - 1]), ToGui(localRect, polygon[i]));
            foreach (Vector2 point in polygon) Handles.DrawSolidDisc(ToGui(localRect, point), Vector3.forward, 3);
            if (inside) Handles.DrawLine(ToGui(localRect, polygon[polygon.Count - 1]), mouse - rect.position);
        }
        if (inside && drawMode <= 4)
        {
            switch (drawMode)
            {
                case 1: Handles.color = new Color(1f, 0.65f, 0.25f, 1f); break;
                case 2: Handles.color = new Color(0.3f, 1f, 0.5f, 1f); break;
                case 3: Handles.color = new Color(0.25f, 0.9f, 1f, 1f); break;
                default: Handles.color = new Color(0.45f, 0.65f, 1f, 1f); break;
            }
            Handles.DrawWireDisc(mouse - rect.position, Vector3.forward, Mathf.Max(1, brushSize * rect.width * 0.5f));
        }
        Handles.color = previous;
        Handles.EndGUI();
        GUI.EndGroup();
    }

    /// <summary>
    /// 处理预览区绘制和视角输入
    /// </summary>
    private void HandleDrawing(Rect rect)
    {
        Event e = Event.current;
        int control = GUIUtility.GetControlID(FocusType.Passive, rect);
        EventType eventType = e.GetTypeForControl(control);
        if (eventType == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
        {
            GUIUtility.hotControl = control;
            Vector2 point = new Vector2(Mathf.InverseLerp(rect.x, rect.xMax, e.mousePosition.x), Mathf.InverseLerp(rect.yMax, rect.y, e.mousePosition.y));
            if (drawMode == 0) { autoRotate = false; autoLoop = false; previewAngle = (point - Vector2.one * 0.5f) * 1.6f; }
            else if (drawMode >= 5) polygon.Add(point);
            else
            {
                serializedProject.ApplyModifiedProperties();
                Undo.RegisterCompleteObjectUndo(project, "绘制闪膜");
                activeStroke = new FoilStroke { engraving = drawMode >= 3, erase = drawMode == 2 || drawMode == 4, size = brushSize };
                activeStroke.points.Add(point);
                project.layers[selectedLayer].strokes.Add(activeStroke);
                EditorUtility.SetDirty(project);
            }
            e.Use();
            if (drawMode == 0) Repaint(); else MarkDirty();
        }
        else if (eventType == EventType.MouseDrag && GUIUtility.hotControl == control && e.button == 0)
        {
            Vector2 point = new Vector2(Mathf.InverseLerp(rect.x, rect.xMax, e.mousePosition.x), Mathf.InverseLerp(rect.yMax, rect.y, e.mousePosition.y));
            if (drawMode == 0) { autoRotate = false; autoLoop = false; previewAngle = (point - Vector2.one * 0.5f) * 1.6f; }
            else if (activeStroke != null) activeStroke.points.Add(point);
            e.Use();
            if (drawMode == 0) Repaint(); else if (activeStroke != null) MarkDirty();
        }
        else if (eventType == EventType.MouseUp && GUIUtility.hotControl == control && e.button == 0)
        {
            GUIUtility.hotControl = 0;
            bool wasDrawing = activeStroke != null;
            activeStroke = null;
            if (wasDrawing)
            {
                EditorUtility.SetDirty(project);
                serializedProject.Update();
                MarkDirty();
                rebuildAt = EditorApplication.timeSinceStartup;
            }
            e.Use();
        }
    }

    /// <summary>
    /// 保存待完成的多边形
    /// </summary>
    private void FinishPolygon()
    {
        if (polygon.Count < 3) { status = "多边形至少需要三个顶点"; return; }
        serializedProject.ApplyModifiedProperties();
        Undo.RecordObject(project, "绘制闪膜多边形");
        project.layers[selectedLayer].strokes.Add(new FoilStroke { polygon = true, engraving = drawMode == 6, points = new List<Vector2>(polygon) });
        polygon.Clear();
        EditorUtility.SetDirty(project);
        serializedProject.Update();
        MarkDirty();
    }

    /// <summary>
    /// 标记需要重新生成通道
    /// </summary>
    private void MarkDirty()
    {
        if (!dirty) rebuildAt = EditorApplication.timeSinceStartup + 0.12;
        dirty = true;
        Repaint();
    }

    /// <summary>
    /// 重新生成图层及合成通道
    /// </summary>
    private void Rebuild()
    {
        if (project == null || project.layers.Count == 0) return;
        if (channels != null) DestroyImmediate(channels);
        if (layerChannels != null) DestroyImmediate(layerChannels);
        selectedLayer = Mathf.Clamp(selectedLayer, 0, project.layers.Count - 1);
        channels = FoilGenerator.Generate(project);
        if (layerTextures != null) DestroyImmediate(layerTextures);
        if (layerSettings != null) DestroyImmediate(layerSettings);
        layerTextures = null;
        layerSettings = null;
        try { layerCount = FoilGenerator.CreateLayerTextures(project, out layerTextures, out layerSettings); }
        catch (Exception exception) { layerCount = 0; status = "图层预览失败 " + exception.Message; }
        for (int i = 0; i < grayChannels.Length; i++)
        {
            if (grayChannels[i] != null) DestroyImmediate(grayChannels[i]);
            grayChannels[i] = ExtractChannel(channels, i);
        }
        layerChannels = FoilGenerator.Generate(project, selectedLayer);
        RebuildDrawingOverlay();
        dirty = false;
        Repaint();
    }

    /// <summary>
    /// 重建当前图层的蒙版和刻线区域提示
    /// </summary>
    private void RebuildDrawingOverlay()
    {
        int width = channels.width;
        int height = channels.height;
        var mask = new float[width * height];
        var engraving = new float[width * height];
        for (int i = 0; i < mask.Length; i++) mask[i] = 1;
        foreach (FoilStroke stroke in project.layers[selectedLayer].strokes)
            FoilGenerator.RasterStroke(stroke, stroke.engraving ? engraving : mask, width, height);
        var colors = new Color32[mask.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            if (mask[i] < 0.5f) colors[i] = new Color32(255, 70, 40, 90);
            else if (engraving[i] > 0.5f) colors[i] = new Color32(35, 210, 255, 100);
            else colors[i] = new Color32(0, 0, 0, 0);
        }
        if (drawingOverlay != null) DestroyImmediate(drawingOverlay);
        drawingOverlay = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        drawingOverlay.SetPixels32(colors);
        drawingOverlay.Apply();
    }

    /// <summary>
    /// 绘制动态闪膜预览
    /// </summary>
    private void UpdatePreview()
    {
        if (channels == null) return;
        Shader shader = Shader.Find("YangTool/Card Foil");
        if (shader == null) { status = "闪膜 Shader 不可用"; return; }
        if (previewMaterial == null) previewMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        if (preview == null || preview.width != channels.width || preview.height != channels.height)
        {
            if (preview != null) { preview.Release(); DestroyImmediate(preview); }
            preview = new RenderTexture(channels.width, channels.height, 0, RenderTextureFormat.ARGB32) { hideFlags = HideFlags.HideAndDontSave };
            preview.Create();
        }
        Vector2 angle = autoRotate ? GetAutomaticAngle() : previewAngle;
        previewMaterial.SetTexture("_FoilMap", channels);
        previewMaterial.SetFloat("_LayerCount", layerCount);
        if (layerCount > 0)
        {
            previewMaterial.SetTexture("_FoilLayers", layerTextures);
            previewMaterial.SetTexture("_LayerSettings", layerSettings);
        }
        previewMaterial.SetFloat("_Preview", 1);
        Vector2 reflectionAngle = angle;
        if (drawMode == 0 && !autoLoop)
        {
            Vector3 viewDirection = Quaternion.Inverse(GetCardRotation(angle)) * Vector3.back;
            reflectionAngle = new Vector2(viewDirection.x, viewDirection.y) / Mathf.Max(Mathf.Abs(viewDirection.z), 0.1f);
        }
        previewMaterial.SetVector("_PreviewAngle", new Vector4(reflectionAngle.x, reflectionAngle.y, 0, 0));
        previewMaterial.SetFloat("_Intensity", project.intensity);
        previewMaterial.SetFloat("_Sharpness", Mathf.Max(1, project.sharpness));
        previewMaterial.SetFloat("_Rainbow", project.rainbow);
        previewMaterial.SetColor("_CardBackground", project.cardBackground);
        previewMaterial.SetTexture("_MainTex", project.card != null ? project.card : Texture2D.grayTexture);
        RenderTexture previous = RenderTexture.active;
        try
        {
            if (drawMode != 0 || autoLoop)
            {
                Graphics.Blit(project.card != null ? project.card : Texture2D.grayTexture, preview, previewMaterial);
            }
            else
            {
                RenderCardPerspective(angle);
            }
        }
        finally
        {
            RenderTexture.active = previous;
        }
    }

    /// <summary>
    /// 获取自动旋转的当前角度
    /// </summary>
    private static Vector2 GetAutomaticAngle()
    {
        float time = (float)EditorApplication.timeSinceStartup;
        return new Vector2(Mathf.Sin(time * 0.7f), Mathf.Cos(time * 0.5f)) * 0.6f;
    }

    /// <summary>
    /// 根据预览角度计算卡牌姿态
    /// </summary>
    private static Quaternion GetCardRotation(Vector2 angle)
    {
        return Quaternion.Euler(-Mathf.Atan(angle.y) * Mathf.Rad2Deg, Mathf.Atan(angle.x) * Mathf.Rad2Deg, 0);
    }

    /// <summary>
    /// 使用透视相机绘制卡牌旋转预览
    /// </summary>
    private void RenderCardPerspective(Vector2 angle)
    {
        if (previewRenderer == null)
        {
            previewRenderer = new PreviewRenderUtility();
            previewRenderer.camera.transform.position = new Vector3(0, 0, -5);
            previewRenderer.camera.transform.rotation = Quaternion.identity;
            previewRenderer.camera.clearFlags = CameraClearFlags.SolidColor;
            previewRenderer.camera.backgroundColor = Color.clear;
            previewRenderer.camera.nearClipPlane = 0.1f;
            previewRenderer.camera.farClipPlane = 20;
            previewRenderer.cameraFieldOfView = 36;
        }
        if (previewMesh == null)
        {
            previewMesh = new Mesh { name = "Foil Preview Card", hideFlags = HideFlags.HideAndDontSave };
            previewMesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) };
            previewMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            previewMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            previewMesh.RecalculateBounds();
        }
        float aspect = preview.width / (float)preview.height;
        Quaternion rotation = GetCardRotation(angle);
        Matrix4x4 transform = Matrix4x4.TRS(Vector3.zero, rotation, new Vector3(aspect, 1, 1));
        previewRenderer.BeginPreview(new Rect(0, 0, preview.width, preview.height), GUIStyle.none);
        previewRenderer.DrawMesh(previewMesh, transform, previewMaterial, 0);
        previewRenderer.Render(true, false);
        Texture rendered = previewRenderer.EndPreview();
        Graphics.Blit(rendered, preview);
    }

    /// <summary>
    /// 从 RGB 图中提取灰度通道
    /// </summary>
    private static Texture2D ExtractChannel(Texture2D source, int channel)
    {
        Color[] values = source.GetPixels();
        for (int i = 0; i < values.Length; i++)
        {
            float value = channel == 0 ? values[i].r : channel == 1 ? values[i].g : values[i].b;
            values[i] = new Color(value, value, value, 1);
        }
        var result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.HideAndDontSave };
        result.SetPixels(values); result.Apply();
        return result;
    }

    /// <summary>
    /// 释放临时贴图和材质
    /// </summary>
    private void ReleasePreview()
    {
        if (channels != null) DestroyImmediate(channels);
        if (layerChannels != null) DestroyImmediate(layerChannels);
        if (drawingOverlay != null) DestroyImmediate(drawingOverlay);
        if (layerTextures != null) DestroyImmediate(layerTextures);
        if (layerSettings != null) DestroyImmediate(layerSettings);
        foreach (Texture2D texture in grayChannels) if (texture != null) DestroyImmediate(texture);
        if (previewMaterial != null) DestroyImmediate(previewMaterial);
        if (preview != null) { preview.Release(); DestroyImmediate(preview); }
        if (previewMesh != null) DestroyImmediate(previewMesh);
        if (previewRenderer != null) { previewRenderer.Cleanup(); previewRenderer = null; }
    }

    /// <summary>
    /// 切换工程前确认保存未提交的修改
    /// </summary>
    private bool ConfirmDiscard()
    {
        if (project == null || (AssetDatabase.Contains(project) && !EditorUtility.IsDirty(project))) return true;
        return EditorUtility.DisplayDialog("切换工程", "当前工程存在未保存的修改 请先保存或选择放弃", "放弃修改", "取消");
    }
    /// <summary>
    /// 新建临时工程
    /// </summary>
    private void NewProject()
    {
        if (!ConfirmDiscard()) return;
        if (project != null && !AssetDatabase.Contains(project)) DestroyImmediate(project);
        project = CreateInstance<FoilProject>();
        serializedProject = new SerializedObject(project);
        selectedLayer = 0; polygon.Clear(); MarkDirty();
        status = "已新建工程";
    }

    /// <summary>
    /// 打开已有工程资源
    /// </summary>
    private void OpenProject()
    {
        string path = EditorUtility.OpenFilePanel("打开闪膜工程", Application.dataPath, "asset");
        if (string.IsNullOrEmpty(path) || !ConfirmDiscard()) return;
        string relative = FileUtil.GetProjectRelativePath(path);
        FoilProject loaded = AssetDatabase.LoadAssetAtPath<FoilProject>(relative);
        if (loaded == null) { EditorUtility.DisplayDialog("无法打开", "请选择项目内的闪膜工程资源", "确定"); return; }
        if (project != null && !AssetDatabase.Contains(project)) DestroyImmediate(project);
        project = loaded;
        serializedProject = new SerializedObject(project);
        selectedLayer = 0; polygon.Clear(); MarkDirty();
        status = "已打开 " + project.name;
    }

    /// <summary>
    /// 保存工程资源
    /// </summary>
    private void SaveProject()
    {
        serializedProject.ApplyModifiedProperties();
        if (!AssetDatabase.Contains(project))
        {
            string path = EditorUtility.SaveFilePanelInProject("保存闪膜工程", "FoilProject", "asset", "请选择保存位置");
            if (string.IsNullOrEmpty(path)) return;
            AssetDatabase.CreateAsset(project, path);
        }
        EditorUtility.SetDirty(project);
        AssetDatabase.SaveAssets();
        status = "工程已保存";
    }

    /// <summary>
    /// 导出合成图 单通道图及各层图案和绘制图
    /// </summary>
    private void ExportImages()
    {
        serializedProject.ApplyModifiedProperties();
        string folder = EditorUtility.OpenFolderPanel("选择图片导出目录", Application.dataPath, "");
        if (string.IsNullOrEmpty(folder)) return;
        if (File.Exists(Path.Combine(folder, "Foil_RGB.png")) && !EditorUtility.DisplayDialog("覆盖导出文件", "目标目录已有闪膜导出文件 是否覆盖", "覆盖", "取消")) return;
        try
        {
            Rebuild();
            WritePng(Path.Combine(folder, "Foil_RGB.png"), channels);
            for (int i = 0; i < 3; i++)
            {
                Texture2D texture = ExtractChannel(channels, i);
                WritePng(Path.Combine(folder, "Foil_" + "RGB"[i] + ".png"), texture);
                DestroyImmediate(texture);
            }
            for (int i = 0; i < project.layers.Count; i++)
            {
                Texture2D texture = FoilGenerator.Generate(project, i);
                WritePng(Path.Combine(folder, "Foil_Layer_" + (i + 1) + ".png"), texture);
                DestroyImmediate(texture);
                ExportDrawing(folder, i, false);
                ExportDrawing(folder, i, true);
            }
            UpdatePreview();
            if (preview != null)
            {
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = preview;
                var capture = new Texture2D(preview.width, preview.height, TextureFormat.RGBA32, false);
                capture.ReadPixels(new Rect(0, 0, preview.width, preview.height), 0, 0); capture.Apply();
                RenderTexture.active = previous;
                WritePng(Path.Combine(folder, "Foil_Preview.png"), capture);
                DestroyImmediate(capture);
            }
            AssetDatabase.Refresh();
            status = "图片已导出";
        }
        catch (Exception exception) { EditorUtility.DisplayDialog("导出失败", exception.Message, "确定"); }
    }

    /// <summary>
    /// 导出指定图层的蒙版或刻线
    /// </summary>
    private void ExportDrawing(string folder, int index, bool engraving)
    {
        int width = channels.width, height = channels.height;
        float[] values = new float[width * height];
        if (!engraving) for (int i = 0; i < values.Length; i++) values[i] = 1;
        foreach (FoilStroke stroke in project.layers[index].strokes)
            if (stroke.engraving == engraving) FoilGenerator.RasterStroke(stroke, values, width, height);
        Color[] mask = engraving ? null : FoilGenerator.ReadTexture(project.layers[index].mask, width, height);
        var pixels = new Color[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            float value = values[i] * (mask == null ? 1 : mask[i].grayscale * mask[i].a);
            pixels[i] = new Color(value, value, value, 1);
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        texture.SetPixels(pixels); texture.Apply();
        WritePng(Path.Combine(folder, "Foil_Layer_" + (index + 1) + (engraving ? "_Engraving.png" : "_Mask.png")), texture);
        DestroyImmediate(texture);
    }

    /// <summary>
    /// 写入 PNG 图片
    /// </summary>
    private static void WritePng(string path, Texture2D texture)
    {
        File.WriteAllBytes(path, texture.EncodeToPNG());
    }

    /// <summary>
    /// 创建可直接使用的材质及线性通道贴图
    /// </summary>
    private void ExportMaterial()
    {
        serializedProject.ApplyModifiedProperties();
        string path = EditorUtility.SaveFilePanelInProject("保存闪膜材质", "CardFoil", "mat", "请选择材质保存位置");
        if (string.IsNullOrEmpty(path)) return;
        Shader shader = Shader.Find("YangTool/Card Foil");
        if (shader == null) { EditorUtility.DisplayDialog("生成失败", "找不到卡牌闪膜 Shader", "确定"); return; }
        try
        {
            Rebuild();
            int enabledCount = project.layers.FindAll(layer => layer.enabled).Count;
            if (layerTextures == null || layerSettings == null || layerCount != enabledCount)
                throw new InvalidOperationException("无法生成独立图层纹理 请检查设备支持与图层数量");
            string texturePath = AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(path, null) + "_RGB.png");
            WritePng(texturePath, channels);
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer != null)
            {
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            var material = new Material(shader);
            material.SetTexture("_MainTex", project.card != null ? project.card : Texture2D.grayTexture);
            material.SetTexture("_FoilMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            string arrayPath = AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(path, null) + "_Layers.asset");
            string settingsPath = AssetDatabase.GenerateUniqueAssetPath(Path.ChangeExtension(path, null) + "_Settings.asset");
            Texture2DArray savedLayers = Instantiate(layerTextures);
            Texture2D savedSettings = Instantiate(layerSettings);
            AssetDatabase.CreateAsset(savedLayers, arrayPath);
            AssetDatabase.CreateAsset(savedSettings, settingsPath);
            material.SetTexture("_FoilLayers", savedLayers);
            material.SetTexture("_LayerSettings", savedSettings);
            material.SetFloat("_LayerCount", layerCount);
            material.SetFloat("_Intensity", project.intensity);
            material.SetFloat("_Sharpness", Mathf.Max(1, project.sharpness));
            material.SetFloat("_Rainbow", project.rainbow);
            material.SetColor("_CardBackground", project.cardBackground);
            AssetDatabase.CreateAsset(material, AssetDatabase.GenerateUniqueAssetPath(path));
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(material);
            status = "已生成材质和独立图层纹理";
        }
        catch (Exception exception) { EditorUtility.DisplayDialog("生成失败", exception.Message, "确定"); }
    }
}




