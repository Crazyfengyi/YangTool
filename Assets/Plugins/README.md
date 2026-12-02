# Plugins 插件与资源说明

本目录汇集项目导入的第三方插件、工具和美术资源。下表按 `Assets/Plugins` 一级目录整理；它说明目录中包含什么，不代表其中每项资源都已接入正式玩法或会进入最终构建。

| 目录 | 功能与内容 | 目录内文档 |
|---|---|---|
| `AstarPathfindingProject` | A* 寻路系统。包含网格、导航网格、点图等路径图，寻路、路径平滑、图更新、局部避障、编辑器工具和示例场景。项目内版本信息见包清单。 | [项目说明](<AstarPathfindingProject/Readme.txt>)、[升级说明](<AstarPathfindingProject/Readme_upgrading.txt>)、[官方文档](https://arongranberg.com/astar/docs) |
| `AZURE Nature` | 自然环境美术资源，包括模型、预制体、材质、纹理、地形图层、环境特效和着色器，并附带演示场景。 | [渲染管线与演示设置](<AZURE Nature/Readme.txt>) |
| `Behavior Designer` | 可视化行为树工具，用于编辑和运行 AI 决策逻辑；目录包含 Runtime、Editor 和集成资源。 | [集成说明 PDF](<Behavior Designer/Integrations/Readme.pdf>)、`Documentation.pdf` |
| `Character Movement Fundamentals` | 角色移动控制器与配套输入、相机和地面检测代码；含行走、侧平台、点击移动控制器及示例场景和预制体。 | [README](<Character Movement Fundamentals/README.txt>)、[使用手册 PDF](<Character Movement Fundamentals/Manual.pdf>) |
| `Easy Save 3` | 游戏数据持久化插件，提供运行时保存/读取 API、编辑器工具及 Legacy、PlayMaker、Web 等兼容目录。 | 主要内容位于 `Scripts`、`Editor`、`Legacy`、`PlayMaker`、`Web` |
| `ExplosiveLLC` | 包含 SuperCharacterController 角色控制与碰撞/接地处理代码、状态机和演示脚本；同时带有 RPG 角色 Mecanim 动画资源。 | [SuperCharacterController 说明](<ExplosiveLLC/SuperCharacterController/SuperCharacterController/README.txt>) |
| `JMO Assets` | Cartoon FX Remaster 卡通粒子特效、旧版 Cartoon FX 特效和欢迎界面资源。Remaster 提供粒子预制体与专用着色器。 | [Remaster 说明与 URP 注意事项](<JMO Assets/Cartoon FX Remaster/Readme Cartoon FX Remaster FREE.txt>) |
| `Joystick Pack` | 面向触屏操作的虚拟摇杆预制体、脚本和图片资源，并提供示例。 | [使用文档 PDF](<Joystick Pack/Documentaion.pdf>) |
| `Kawaii Slimes` | 卡通史莱姆角色模型、动画、Animator、材质、预制体和示例场景，附带不同渲染管线的着色器资源。 | [渲染管线设置说明](<Kawaii Slimes/Readme.txt>) |
| `PigeonCoopToolkit` | 拖尾/轨迹特效资源及其示例，并包含环形缓冲区、范围类型和 Gizmo 等通用辅助代码。 | 示例位于 `__Effects (Trails) Examples` |
| `Polygon Planets Pack` | 行星主题资源包，包含网格、纹理、着色器和配套脚本。 | 内容按 `Meshes`、`Textures`、`Shaders`、`Scripts` 分类 |
| `RockTools` | 岩石生成与烘焙工具，包含生成脚本、材质、纹理、着色器、示例及管线适配资源。 | [文档 PDF](<RockTools/RockTools/documentation 1.1.0.pdf>) |
| `RootMotion_FinalIK` | 角色逆向运动学（Final IK）系统，包含多种 IK 求解器、身体/手指约束、接地与交互组件，以及烘焙和演示资源。 | [Final IK 使用手册 PDF](<RootMotion_FinalIK/FinalIK/FinalIK User Manual.pdf>) |
| `RPGMonsterBuddiesPBRPA` | PBR 风格怪物伙伴模型资源，包含网格、材质、纹理、动画、预制体和示例场景。 | 内容按资源类型分类，无单独 README |
| `SpringBone` | 弹簧骨骼二次运动组件，可用于头发、尾巴等部位的延迟摆动；包含碰撞辅助和编辑器工具。 | `SpringBone` 为运行组件，`Utility` 为辅助工具 |

## 查找与使用

- 运行时代码插件通常同时带有 `Editor`、`Demo`、`Examples` 或 `Integrations` 目录；接入项目时先查看对应手册和示例，再确认版本与渲染管线兼容。
- 美术资源包主要提供模型、贴图、材质、动画或粒子预制体；是否被场景或脚本引用，需要结合项目实际引用检查。
- 移除或升级目录前，先检查场景、预制体、材质、脚本和程序集引用，避免丢失资源或破坏已有功能。