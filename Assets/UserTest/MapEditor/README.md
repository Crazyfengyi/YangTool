# MapEditor 地图搭建工具

MapEditor 是一个在 Unity Scene 视图中手工放置方块的编辑工具，可用于搭建简单的方块地形、墙体和关卡原型。地图由场景中的 GameObject 组成，需保存场景来保留编辑结果。

测试场景为 `MapEditorDemo.unity`。打开后选中 Hierarchy 中的 `MapBuilder`，在 Inspector 点击 **Enter edit mode**，即可在 Scene 视图中编辑。

## 使用步骤

1. 在场景中新建空 GameObject，添加 `Minimalist.MapBuilder.MapBuilder` 组件并选中该对象。
2. 在 Inspector 中点击 **Enter edit mode**。组件会创建 `Grid`、`Base` 和 `Tiles` 子对象，分别用于放置位置、底板和已放置方块。
3. 在编辑模式下配置底板和方块的预制体、颜色与尺寸。组件的默认引用指向本目录 `Prefabs` 中的 `Base` 和 `Tile`；引用为空时请手动指定。
4. 在 Scene 视图中移动鼠标查看位置预览，左键点击或拖动放置方块；右键按下并释放删除方块。场景视图需显示 Gizmos。
5. 点击 **Clear all tiles** 清空已放置的方块，点击 **Exit edit mode** 退出编辑模式，再保存场景。

## 配置

- `Base Prefab`、`Base Color`、`Base Scale` 分别设置底板预制体、颜色和尺寸。底板尺寸的每个轴会限制在 1 到 50。
- `Tile Prefab`、`Tile Color`、`Tile Scale` 分别设置方块预制体、颜色和尺寸。方块的 X、Z 尺寸不能超过底板对应尺寸，Y 尺寸最小为 1。
- 预制体需要 `EditModeInstanceBhv`、Renderer 和 Collider 组件。网格位置会根据场景中的碰撞体计算，并排除被其他碰撞体占据的位置。

## 注意事项

- 这是编辑器测试工具，当前实现依赖 `UnityEditor`，尚未验证玩家构建或运行时编辑。
- 放置与删除直接修改场景对象，删除功能使用立即销毁；操作前建议先保存场景。右键命中会基于碰撞体处理，使用时请注意场景中其他带碰撞体的对象。
- 将组件放在 Prefab 实例上时，其 `Awake` 会解包该实例。建议在普通场景对象上使用。
- 当前脚本中的部分中文注释和 Inspector 分组标题存在乱码。本文按照代码行为说明，未对工具功能和运行表现做额外修改。
