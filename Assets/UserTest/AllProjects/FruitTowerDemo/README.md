# 水果堆叠演示

打开 `Scenes/FruitTowerDemo.unity`。按住鼠标左键或触摸开始瞄准，移动指针调整横向位置，按住期间纵深往返变化，释放后投放水果。相同种类的水果碰撞后可合并并获得分数，游戏结束后可通过界面按钮重新开始。

- `FruitTowerGameController` 管理回合、分数、投放和游戏状态。
- `FruitDropInput` 与 `FruitTrajectoryPreview` 处理输入和轨迹预览。
- `FruitPiece`、`FruitDangerLine` 和 `FruitTowerHud` 分别处理水果物理、危险线与界面。
- `Prefabs` 和 `Materials` 存放水果、托盘和演示材质。

示例使用 Unity 物理、旧输入接口和 TextMesh Pro；场景的相机、控制器、轨迹与界面引用需要保持完整。
