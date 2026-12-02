# 追踪弹与激光演示

打开 `HomingMissileDemo.unity` 并进入 Play Mode。场景启动后会自动发射一轮追踪弹；按 **Space** 追加一轮，按 **T** 切换靶标移动，按住 **L** 显示持续激光。

`HomingMissileDemoController` 管理发射点、目标、每轮弹数、间隔和移动靶参数；`HomingMissileDemoShot` 控制弹体运动，`HomingMissileDemoLaser` 管理激光效果。`HomingMissile.prefab`、`ArrivalEffect.prefab` 和 `SustainedLaser.prefab` 分别提供弹体、到达特效与激光资源。

场景依赖相机、发射点、目标及预制体绑定。激光曲线可由控制器的 `Use Curved Laser` 设置切换。支持新输入系统或旧输入接口，具体取决于项目编译配置。
