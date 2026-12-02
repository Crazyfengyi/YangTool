# 房间与通道生成实验

打开 `../../Scenes/房间创建.unity`。`MazeCreator` 在启动时划分区域、生成随机房间，再按可行路径长度逐步连接房间，并使用单元格预制体显示墙体和房间中心标记。

在组件上可配置房间数量 `roomCount`、房间范围 `maxRoomSize`、连接区域预留 `connectMaxTileCount` 和 `titlePrefab`。通道为单格宽，周围生成墙体；房间的 `connectRooms` 记录双向连接。

`minNumPassRooms` 字段目前没有用于选择起点、终点或约束路径。示例面向网格生成验证，较大的房间数量和尺寸会增加寻路计算与生成对象数量。
