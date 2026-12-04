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

三段 Timeline 的「普攻刀光」特效轨道分别引用 `Resources/Effects/PlayerAttackSlash1–3.prefab`，使用白青色半弧刀光，空挥也会播放。片段从 0.31 秒开始，原伤害时点仍为 0.36 秒；前两段持续 0.18 秒，第三段持续 0.24 秒且尺寸放大为 1.2 倍，不延长普攻总时长。

调整显示位置时修改特效片段的根挂点局部偏移；调整弧光倾斜与尺寸时修改特效预制体的粒子初始三维旋转和根节点缩放。三个预制体共用 `PlayerAttackArc.asset` 与 `PlayerAttackSlash.mat`，网格取自现有 Cartoon FX 半弧资源并添加白青顶点色，插件原资源保持不变。片段结束、施法打断和播放图销毁时，由现有特效轨道清理本次实例。

玩家预制体的 `ModelRoot` 配置 `ModelInfo`，为特效轨道提供随模型朝向旋转的根挂点。刀光使用 URP 的无光照粒子材质和粒子生命周期淡出，不依赖场景灯光，也不额外触发伤害。

本目录包含多个测试场景与旧流程，是否可直接运行取决于当前包、资源和表数据。技能演示与正式场景的入口和依赖请分别检查。
