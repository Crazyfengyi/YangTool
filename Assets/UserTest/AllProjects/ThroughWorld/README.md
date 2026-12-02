# ThroughWorld 测试项目

ThroughWorld 包含角色移动、场景切换、战斗、技能、Buff、交互和界面等实验。场景位于 `Secenes`；按项目启动流程从 `Init.unity` 进入，`GameEntry` 加载 `GameMain`。场景加载依赖项目的初始化和资源配置。

- `Scripts/Actor`、`Scripts/Manager`、`Scripts/UI` 分别放置角色行为、管理器和界面逻辑。
- `AI/BehaviorExtend` 与 `AI/TimeLineExtend` 提供行为树和 Timeline 扩展，前者目录已有节点说明。
- `Resources`、`Prefabs`、`Animators` 与 `Setting` 存放示例使用的资源和设置。
- `SkillFlowDemo` 是技能表、Battle、行为树与 Timeline 整合演示，启动和配置方法见该目录 README。

本目录包含多个测试场景与旧流程，是否可直接运行取决于当前包、资源和表数据。技能演示与正式场景的入口和依赖请分别检查。
