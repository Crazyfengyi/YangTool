# 伤害跳字

## 运行演示

打开 `Assets/UserTest/DamageNumbersDemo/DamageNumbersDemo.unity` 并进入 Play Mode，默认显示 L5。点击竞技场或按 **Space / J** 攻击，按 **K** 打出 8 连击，按 **C** 强制暴击，按 **0–7** 切换层级。右侧面板提供自动攻击、左右对比、暴击率、六种格式模式、数值膨胀、慢放、暂停和清屏。

左侧对照固定为 L0，使用与右侧完全相同的命中数据。L7 从第三击起把同一连击里的普通数字合进总数，主要数字默认限制为 7 个，超额数字缩小并淡显。

## 接入项目

1. 将 `DamageNumberOverlay.prefab` 放到 HUD 的 Canvas 下，使它的 RectTransform 覆盖跳字区域。预制体已绑定文字视图及默认样式。未指定 Canvas 时，组件使用最近的父 Canvas。Screen Space - Camera 或 World Space Canvas 需设置 Canvas 的渲染相机。
2. 在伤害结算组件中序列化绑定 `DamageNumberOverlay`。世界坐标的调用还需为 Overlay 指定 World Camera，可以在 Inspector 绑定或通过 `SetWorldCamera` 传入。
3. 伤害结算后调用 `ShowAtWorld` 或 `ShowAtScreen`。伤害传入有限的非负数，暴击与伤害值由业务层计算。相同 `targetId` 的命中会在 0.36 秒间隔内累计，省略 ID 时使用同一个默认目标。

```csharp
using YangTools.DamageNumbers;
using UnityEngine;

public sealed class DamageFeedback : MonoBehaviour
{
    [SerializeField] private DamageNumberOverlay overlay;

    public void OnDamageApplied(Transform target, int targetId, double amount, bool isCritical)
    {
        overlay.ShowAtWorld(target.position, amount, isCritical,
            targetId: targetId);
    }
}
```

`ShowAtScreen` 接收以屏幕左下角为原点的像素坐标。`comboTick: true` 使用连击分段的小号、短寿命外观。`Level` 和 `Format` 可以在游戏内切换，`Clear()` 在战斗重置时清除跳字与连击。

## 模块组成

| 内容 | 职责 |
| --- | --- |
| `DamageNumberOverlay` | 坐标投影、公开接口、局部时钟、文字实例复用 |
| `DamageNumberTimeline` | 确定性偏移、寿命曲线、顿帧时间、连击累计和 L7 筛选 |
| `DamageNumberView` 与文字 Prefab | TextMesh Pro 渐变、描边、暴击标签和连击标签 |
| `Damage Number Style.asset` | 默认档位、字号、上飘距离、寿命、主要数字上限和材质 |
| `DamageNumberFormatter` | 原样、千分位、英文缩写、中文缩写和科学计数 |

复制样式资产即可调整一套独立的视觉参数。模块默认使用非缩放时间，L4 的局部顿帧可通过 `IsStopped` 读取。Demo 的木桩、场地震动、挥砍火花和模拟伤害位于演示目录。跨项目迁移时导出本目录与其依赖，目标项目使用 uGUI 和 TextMesh Pro。需要同时移植演示时再带上演示目录和 Input System 依赖。

时间、阈值和分层表现参考网页的效果预览。重叠顿帧在 Unity 中按局部暂停区间合并，避免短时间内连续暴击导致表现时间倒退。左右同屏采用同一局部坐标比例，各自裁切。字体由项目现有的 Anton 和 Noto Sans CJK SC 烘焙，授权文本分别位于 `Assets/TextMesh Pro/Examples & Extras/Fonts/Anton OFL.txt` 和 `Assets/Art/Fonts/Noto/Chinese/OFL-NotoSansCJK-SC.txt`。[机制拆解 · 跳字简史](https://mechanics-breakdown.pages.dev/04-damage-numbers/)
