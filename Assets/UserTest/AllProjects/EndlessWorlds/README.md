# 无限世界示例

打开 `Scene/EndlessWorld.unity`。`Script/EndlessWord.cs` 根据目标位置生成周围地图块、分批生成块内对象，并移除超出范围的地图块；`Script/Tools/FollowTarget.cs` 提供跟随目标的辅助行为。

在 `EndlessWord` 组件配置目标、地图块尺寸、加载范围以及预制体密度和随机规则。`Prefab` 目录包含地面、树和石头示例资源。近处块按配置强制完成生成，其他生成任务进入协程队列。

启动逻辑使用 `AstarPath.active.Scan()`，场景需要配置 A* Pathfinding；脚本使用旧输入接口，鼠标左键锁定光标，Escape 解锁。调整 `disableAsyncLoadWithinRange` 时应保持其不大于 `range`。
