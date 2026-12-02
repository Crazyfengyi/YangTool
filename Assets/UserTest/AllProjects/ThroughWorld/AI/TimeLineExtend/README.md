# ThroughWorld Timeline 扩展

本目录为 ThroughWorld 的角色技能提供 Timeline 轨道和片段。

- `Animation`：动画片段扩展，根据 Animator 控制器选择动画。
- `AutoBase`：自定义轨道、混合器和片段的基础类型。
- `HitCheckClip`：单次或按间隔触发角色伤害检测。
- `Effect`：按轨道绑定和挂点创建、更新和清理技能特效。

在技能 Timeline 中添加对应轨道并配置片段，伤害检测依赖当前施法上下文和角色的 `DamageCheck`，特效轨道优先使用绑定角色。现有整合流程与测试方法见 `../../SkillFlowDemo/README.md`；具体行为以轨道绑定和技能配置为准。
