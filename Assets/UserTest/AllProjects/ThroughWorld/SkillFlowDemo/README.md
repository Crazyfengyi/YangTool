# ThroughWorld 技能流程测试

打开 [SkillFlowDemo.unity](SkillFlowDemo.unity) 并进入 Play Mode，无需从 Init 启动。

- 「时间线技能」使用技能表 ID 1002，经调度树启动 Timeline。
- 「行为树技能」使用技能表 ID 1003，经调度树启动独立技能执行树。
- 「普通攻击」按钮或鼠标左键每次输入推进一段，连续输入可完成三段普攻。
- 按数字键 `1` 发射一轮追踪导弹；按住数字键 `2` 持续发射激光，松开后结束。两种技能可以同时使用。
- 「打断技能」结束当前会话并保留已产生的伤害。
- 「重置测试」还原角色位置、生命、命中次数和技能冷却。

靶子初始生命为 200。两种技能的表数据均为固定伤害 50、攻击倍率 1、施法距离 2、冷却 5 秒。施法者攻击为 30、靶子防御为 20，两个效果时点各扣约 66.67 生命，靶子剩余约 66.67 生命。施法请求时检查距离，直接伤害效果使用请求时的目标。

## 技能流程

```text
技能按钮 → AI 调度树 → ThroughWorldBattleSkillAction
  → 技能表 ID → Luban 技能表 → ResName 加载技能映射
  → ThroughWorldBattleAdapter → SkillCaster 校验并创建施法会话
  ├─ Timeline → Battle 技能效果片段
  └─ 行为树 → 执行 Battle 技能效果节点
  → Battle 伤害计算 → ThroughWorldBattleAdapter → 目标受击
  → 执行成功后记录冷却并通知会话结束
```

会话被拒绝、失败或打断时不启动本次冷却。技能表 ID 是冷却标识。多条表记录可以用相同的 ResName 指向同一映射，各自使用表中的伤害、距离、消耗和独立冷却。

普通攻击使用表 ID 1010、1011、1012。每段通过 `SkillComboController` 和 `ThroughWorldBattleAdapter` 启动独立 Timeline，会话中各触发一次伤害。前一段结束后有 0.8 秒接招窗口，提前 0.25 秒内的输入会被缓冲。未命中仍可接招，超时或打断后从第一段重新开始。三段固定伤害分别为 10、15、20，攻击倍率为 1，重置后全部命中靶子剩余 87.5 生命。

追踪导弹和激光分别使用技能表 ID 1020、1021，通过 `ThroughWorldHomingWeapons` 的独立施法通道提交 Battle 会话，共享角色技能资源。导弹默认每轮发射 8 枚，每枚抵达有效目标时结算一次表伤害；激光默认每 0.5 秒结算一次表伤害。目标失效或超出激光范围时停止施法，释放按键后记录激光冷却。打断会停止尚未发射的导弹，已经发射的导弹继续飞行。

Battle 独立技能、连招步骤和武器也必须配置技能表 ID，并使用相应表行的 `resourceCost`。正式流程读取已初始化的 `GameTableManager`；独立演示可以在施法器上显式绑定技能表 JSON。未配置表 ID、表行缺失或消耗非法时施法失败。消耗大于零需要绑定资源组件，资源不足时不会启动施法。

## 资源关系

| 资源 | 用途 |
| --- | --- |
| [TimelineSkillScheduler](Skills/TimelineSkillScheduler.asset) | 提交技能表 ID 1002 并等待施法会话 |
| [TimelineSkillMapping](Resources/Skills/TimelineSkillMapping.asset) | 关联时间线技能定义与表现 |
| [TimelineSkill](Skills/TimelineSkill.asset) | 时间线技能的 Battle 定义 |
| [TimelineSkill 时间线](Skills/TimelineSkill.playable) | 编排动画及两个 Battle 效果触发点 |
| [BehaviorSkillScheduler](Skills/BehaviorSkillScheduler.asset) | 提交技能表 ID 1003 并等待施法会话 |
| [BehaviorSkillMapping](Resources/Skills/BehaviorSkillMapping.asset) | 关联行为树技能定义与执行树 |
| [BehaviorSkill](Skills/BehaviorSkill.asset) | 行为树技能的 Battle 定义 |
| [BehaviorSkillExecution](Skills/BehaviorSkillExecution.asset) | 编排前摇、两个效果节点和收招 |
| [SkillDamage](Skills/SkillDamage.asset) | 两种技能共用的 Battle 伤害效果 |
| [NormalAttackCombo](Skills/NormalAttackCombo.asset) | 配置三段技能表 ID、接招窗口与输入缓冲 |
| [NormalAttack1Mapping](Resources/Skills/NormalAttack1Mapping.asset) | 第一段技能映射，关联对应的技能定义与 Timeline；第二、三段使用同名编号资源 |
| [NormalAttack1 时间线](Skills/NormalAttack1.playable) | 第一段攻击动画与一次伤害触发；第二、三段分别使用各自时间线 |
| [HomingMissileMapping](Resources/Skills/HomingMissileMapping.asset) | 追踪导弹技能定义，由技能表 1020 加载 |
| [SustainedLaserMapping](Resources/Skills/SustainedLaserMapping.asset) | 持续激光技能定义，由技能表 1021 加载 |
| [HomingWeaponDamage](Resources/Skills/HomingWeaponDamage.asset) | 两种武器共用的技能表伤害效果 |

## 配置说明

1. 在技能表中配置技能 ID、伤害、距离、冷却和资源消耗。`TimelineORbehavior` 为 0 时使用 Timeline，为 1 时使用行为树，为 2 时由对应武器组件提供自定义执行器。`ResName` 填写映射相对 Resources 目录的路径，省略扩展名。
2. 映射配置 Battle 技能定义和对应执行资源。角色上配置 `ThroughWorldBattleAdapter`、`SkillCaster`，时间线技能另需 `SkillTimelinePlayer`，行为树技能另需专用 `ThroughWorldBattleTreeExecutor` 和 BehaviorTree。
3. AI 调度树使用 `ThroughWorldBattleSkillAction` 提交表 ID 并等待会话。独立场景的节点引用 JSON 以便脱离 Init 测试，正式流程读取 `GameTableManager`。
4. Timeline 效果片段或行为树效果节点引用 Battle 效果资产。选择技能表伤害来源时，效果读取本次施法的固定伤害和攻击倍率。
5. 表中的 `name`、`desc`、`iconAddress` 配置展示信息。`ThroughWorldSkillInfo.Get` 按 ID 读取表行，`LoadIconAsync` 通过已初始化的 YooAsset DefaultPackage 加载图标。空地址返回空。

本场景仅验证整合技能链路，测试角色使用演示属性和生命，不涉及正式关卡初始化、怪物选技或完整 Buff 流程。
