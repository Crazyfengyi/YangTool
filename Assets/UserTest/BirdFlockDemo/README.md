# 山谷鸟群

打开 `BirdFlockDemo.unity` 后进入 Play Mode。推荐 16∶9 横屏。鸟群从河谷上方起飞，沿双环路线反复穿过中央岩柱。每只鸟独立转向，绕行方向由当前位置和飞行速度决定。

## 调整鸟群

- 选中 `Flock`，在进入 Play Mode 之前设置 Count、Size 和 Obstacles。默认生成 100 只鸟，飞行范围为 60 × 20 × 60，以 Flock 的位置为中心。竖直方向预留了树冠和上下边界缓冲。
- 展开 Rules 可在运行时调整速度、转向、感知半径和各项行为的权重。Spacing 是分离的参考距离，急转和合流时个体间距可能更小。
- 若要增加避障目标，请给静态岩柱配置直立的 CapsuleCollider，并把它拖入 Obstacles。系统启动时缓存这些碰撞体的包围盒，按水平半径和柱顶高度预测绕行。远山和低矮树木属于环境装饰。
- 选中 `Main Camera` 调整跟随速度、俯角和基础视距。修改 `Prefabs/Bird.prefab` 上的 Flap Rate 和 Flap Angle 可改变振翅频率和幅度。

## 观察转向

开启 Scene 视图的 Gizmos。选中 Flock 可查看飞行范围与黄色目标点，运行时选中其子节点 Bird(Clone) 可查看感知球和红色避障方向。
