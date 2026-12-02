# Jammo 角色演示

打开 `Scenes/JammoScene.unity` 查看角色场景。`Prefabs/Jammo_Player.prefab` 是角色预制体；`Models`、`Animations`、`Materials` 和 `Textures` 保存对应资源。

`MovementInput` 使用旧输入管理器的 `Horizontal`、`Vertical` 轴及主相机方向驱动角色控制器，并设置 Animator 的 `Blend` 参数。`CharacterSkinController` 使用数字键 **1、2、3、4** 切换对应眼部状态与 Animator 触发器。

角色依赖 `CharacterController`、Animator、主相机和正确设置的 `PlayerEyes` 标签。具体场景操作与运行效果需在项目当前输入设置下验证。
