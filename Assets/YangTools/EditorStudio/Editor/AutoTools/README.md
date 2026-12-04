# AutoTools 编辑器工具

本目录收集 Unity 编辑器下的资源处理、构建、场景和 UI 辅助工具。功能以当前脚本实现为准；部分工具通过菜单启动，部分随编辑器初始化或资源导入自动运行。

## 工具目录

| 目录 | 功能和入口 |
|---|---|
| `2DPhysicsShapeTool` | 为 Sprite 生成 2D Physics Shape。可从 `Tools/GameWindow/Physics Shape 批量生成` 打开批量工具，也可在 Project 选中资源后使用 `Assets/GameWindow/生成 Physics Shape`。 |
| `AniEditor` | 扩展 Animator 的 Inspector，提供动画片段选择和预览。`AnimatorFactoryWindow.cs` 当前整体注释，不提供菜单。 |
| `AniSplitTool` | 自动切割动画的编辑器窗口；从 `YangTools/功能/自动切割动画` 打开。 |
| `AutoEditorTool` | 编辑器启动时注册的 Inspector 辅助逻辑，包含 Raycast 相关显示处理。 |
| `Autohook` | 自动挂接相关的属性绘制和代码生成参考；`CreateScript.cs` 当前整体注释，生成窗口未启用。 |
| `BuildTool` | 打包配置窗口、Android APK 打包入口、构建参数和后处理代码；菜单位于 YangTools 的打包工具分类。 |
| `CommonTool` | 通用编辑器工具和资源导入回调。包含文件复制、清理预制体丢失脚本、移除动画事件、图片重命名、更新表格、切图，以及存档目录和 `LOCAL_MODE` 宏等菜单。`AssetChangeListener` 会在资源导入时处理符合条件的纹理。 |
| `CompileTimer` | 监听 Unity 脚本编译开始和结束，在 Console 输出编译耗时；编辑器加载后自动注册。 |
| `FactoryTool` | `AnimatorFactoryTool` 提供从资源路径或模型中查找 AnimationClip 的辅助方法，供编辑器代码调用。 |
| `FindRedoTool` | 重复文件查找工具；通过 `YangTools/OdinExtendWindow` 打开 Odin 窗口并选择 `FindRedo`。 |
| `ImageFragmentTool` | 不规则图片切割窗口与 Voronoi 切割算法；从 `YangTools/功能/不规则图片切割` 打开。输出包含切片 PNG 和描述文件，目录内另有算法测试。 |
| `MinTool` | 小型编辑器工具，包括合并网格、复制和粘贴组件、生成文件夹、Transform 和 RectTransform 显示辅助以及属性绘制代码。 |
| `PrefabTool` | 预制体引用替换窗口；从 `YangTools/Test/预制体引用替换工具` 打开。 |
| `SceneTool` | `EditorSwitchScene` 为编辑器工具栏提供场景切换辅助，编辑器加载时注册。 |
| `SerializedCopy` | 在组件 Inspector 的右键菜单中提供 `SerializeCopy` 和 `SerializePaste`，复制和粘贴序列化属性。 |
| `TextTool` | 提供字体替换和 TMP 字体子资源重命名窗口；菜单分别为 `YangTools/功能/替换字体` 和 `YangTools/功能/TMP字体子资源重命名`。后者处理字体内嵌 Atlas 与材质的名称。 |
| `UITool` | `DebugUILine` 提供 UI 线条调试相关组件。 |

目录根部的 `ToolShowUI.cs` 在 Scene 视图没有选中物体时，提供右键选择物体的辅助菜单。

## 使用说明

1. 菜单路径中的公共前缀由项目的 `SettingInfo` 定义；如果调整了该配置，以编辑器中实际显示的菜单为准。
2. 资源处理、引用替换、清理和打包工具可能修改选中的资源或输出文件。先确认选择范围和工具配置，再执行。
3. 自动运行的 Inspector 扩展、编译计时和资源导入回调无需打开窗口。若调整其行为，检查相关脚本的启用条件及现有资源导入设置。
4. 此目录中的脚本主要服务于 Unity 编辑器；各窗口的具体限制、依赖和参数以源码与面板提示为准。