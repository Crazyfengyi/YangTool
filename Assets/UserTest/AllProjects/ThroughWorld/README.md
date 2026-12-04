# ThroughWorld 测试项目

ThroughWorld 包含角色移动、场景切换、战斗、技能、Buff、交互和界面等实验。场景位于 `Secenes`；按项目启动流程从 `Init.unity` 进入，`GameEntry` 加载 `GameMain`。场景加载依赖项目的初始化和资源配置。

- `Scripts/Actor`、`Scripts/Manager`、`Scripts/UI` 分别放置角色行为、管理器和界面逻辑。
- `AI/BehaviorExtend` 与 `AI/TimeLineExtend` 提供行为树和 Timeline 扩展，前者目录已有节点说明。
- `Resources`、`Prefabs`、`Animators` 与 `Setting` 存放示例使用的资源和设置。
- `SkillFlowDemo` 是技能表、Battle、行为树与 Timeline 整合演示，启动和配置方法见该目录 README。

## 玩家普通攻击

从 `Init` 进入正式场景后，鼠标左键触发普攻，连续输入可衔接三段；点击界面时不触发。未命中仍可继续连击，超过接招窗口后从第一段重新开始。

普攻只允许在接地且没有跳跃输入时施放。起跳或离地会打断连击并清除缓冲，空中点击不会在落地后补放；落地后重新输入从第一段开始。

普攻沿用 `SkillFlowDemo/Skills/NormalAttackCombo` 的三段配置，技能表 ID 为 1010、1011、1012。正式玩家通过 `ThroughWorldBattleAdapter` 读取技能表，`Skills/PlayerNormalAttack1–3` 分别配置动画和伤害时点，`Skills/PlayerMeleeEffect` 按表中距离检测玩家前方的敌方角色。普攻的接招时间、伤害和消耗分别在连击配置与技能表中调整。

本目录包含多个测试场景与旧流程，是否可直接运行取决于当前包、资源和表数据。技能演示与正式场景的入口和依赖请分别检查。
