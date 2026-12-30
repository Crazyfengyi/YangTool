using System.Collections.Generic;
using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 管理场地物品与各座塔独立的支撑状态
    /// </summary>
    public sealed partial class BlackHoleLevel : MonoBehaviour
    {
        internal const float HalfWidth = 9.5f; // 场地半宽
        internal const float HalfLength = 13f; // 场地半长

        [SerializeField] private SwallowableItem blueberry; // 蓝莓
        [SerializeField] private SwallowableItem strawberry; // 草莓
        [SerializeField] private SwallowableItem pink; // 草莓甜甜圈
        [SerializeField] private SwallowableItem sky; // 蓝莓甜甜圈
        [SerializeField] private SwallowableItem pineapple; // 菠萝片
        [SerializeField] private SwallowableItem kiwi; // 猕猴桃片
        [SerializeField] private SwallowableItem melon; // 西瓜
        [SerializeField] private SwallowableItem orange; // 橙片
        [SerializeField] private SwallowableItem rubyJelly; // 红果冻
        [SerializeField] private SwallowableItem lemonJelly; // 黄果冻
        [SerializeField] private SwallowableItem grapeJelly; // 紫果冻
        [SerializeField] private SwallowableItem swirl; // 卷心糖
        [SerializeField] private MeshFilter shadows; // 合批接触阴影

        private List<SwallowableItem> items = new List<SwallowableItem>(650); // 回合物品
        private List<Tower> towers = new List<Tower>(5); // 每座塔的支撑范围
        private int castleStart; // 轰炸专属城堡的起始索引
        private int flightItems; // 飞机模式开局物品总数
        private List<int> flightMelons = new List<int>(9); // 本局实际参与轰炸的西瓜索引
        internal int FlightItems => flightItems;
        internal int FlightMelons => flightMelons.Count;
        internal int MelonsDestroyed { get; private set; }
        internal int CastleLeft { get; private set; }
        private int routeStart; // 地面路线的起始索引
        private Mesh shade; // 动态阴影网格
        private Vector3[] corners; // 阴影顶点
        private Vector3[] uv; // 阴影坐标和浓度

        internal IReadOnlyList<SwallowableItem> Items => items;

        #region 场地与塔体

        /// <summary>
        /// 记录连续生成的塔底及上层物品索引
        /// </summary>
        [System.Serializable]
        private sealed class Tower
        {
            internal Vector2 Center; // 塔中心
            internal int Start; // 底层起点
            internal int Upper; // 上层起点
            internal int End; // 结束位置的后一项
            internal bool Standing; // 是否仍然锁定
        }

        /// <summary>
        /// 分组记录物品并保留塔底的实际形状
        /// </summary>
        private void BuildTower(float x, float z, System.Action<Tower> build)
        {
            Tower tower = new Tower { Center = new Vector2(x, z), Start = items.Count };
            build(tower);
            tower.End = items.Count;
            towers.Add(tower);
        }

        /// <summary>
        /// 重置当前塔群和地面散件
        /// </summary>
        internal void ResetLayout(bool flying, bool preview)
        {
            flightItems = 0;
            flightMelons.Clear();
            MelonsDestroyed = 0;
            CastleLeft = flying ? CastleCount : 0;
            foreach (Tower tower in towers) tower.Standing = flying || tower.Start < castleStart;
            for (int i = 0; i < items.Count; i++)
            {
                SwallowableItem item = items[i];
                if (i >= castleStart && !flying)
                {
                    item.Shatter();
                    continue;
                }
                item.ResetItem(preview || i < routeStart || i >= castleStart);
                if (!flying) continue;
                if (i >= routeStart && i < castleStart && Reserved(item))
                {
                    item.Shatter();
                    continue;
                }
                flightItems++;
                if (item.Kind == FoodKind.Melon) flightMelons.Add(i);
            }
        }

        /// <summary>
        /// 在飞机模式为城墙和桶底让出空位
        /// </summary>
        private bool Reserved(SwallowableItem food, bool route = true)
        {
            Vector3 p = food.Origin;
            float r = food.Radius;
            float x = Mathf.Abs(p.x);
            float z = Mathf.Abs(p.z);
            if (route && CastleCount > 0 && Mathf.Max(x, z) < 3.68f + r && Mathf.Max(x, z) > 2.48f - r && Mathf.Min(x, z) > .82f - r) return true;
            p.y = 0;
            foreach (Vector2 barrel in Barrels)
                if (Vector2.Distance(new Vector2(p.x, p.z), barrel) < .48f + r) return true;
            return false;
        }

        /// <summary>
        /// 按当前目标追踪滚落后的西瓜
        /// </summary>
        internal Vector3 NearestMelon(Vector3 plane, bool castleOnly)
        {
            Vector3 nearest = Vector3.zero;
            float best = float.MaxValue;
            foreach (int index in flightMelons)
            {
                if (castleOnly && index < castleStart) continue;
                SwallowableItem crown = items[index];
                if (!crown.InPlay) continue;
                Vector3 delta = crown.Position - plane;
                delta.y = 0;
                if (delta.sqrMagnitude >= best) continue;
                best = delta.sqrMagnitude;
                nearest = delta;
            }
            return nearest;
        }

        /// <summary>
        /// 只在实际炸毁西瓜时计数 城堡西瓜同时推进角楼挑战
        /// </summary>
        internal void DestroyFood(int index)
        {
            if (items[index].Kind == FoodKind.Melon)
            {
                MelonsDestroyed++;
                if (index >= castleStart) CastleLeft--;
            }
            items[index].Shatter();
        }

        /// <summary>
        /// 仅当洞口侵入实际底层物品时解除该塔的锁定
        /// </summary>
        internal void CheckSupport(Vector3 center, float radius)
        {
            Vector2 point = new Vector2(center.x, center.z);
            foreach (Tower tower in towers)
            {
                if (!tower.Standing || (point - tower.Center).sqrMagnitude > (4f + radius) * (4f + radius)) continue;
                for (int i = tower.Start; i < tower.Upper; i++)
                {
                    Vector3 p = items[i].Position;
                    float reach = radius + items[i].Radius * .4f;
                    if ((new Vector2(p.x, p.z) - point).sqrMagnitude > reach * reach) continue;
                    ReleaseTower(tower);
                    break;
                }
            }
        }

        /// <summary>
        /// 让整座塔恢复刚体模拟
        /// </summary>
        private void ReleaseTower(Tower tower)
        {
            tower.Standing = false;
            for (int i = tower.Start; i < tower.End; i++) items[i].Release();
        }

        /// <summary>
        /// 冲击波触及任意楼层时先解除对应塔体的锁定
        /// </summary>
        internal void ReleaseInBlast(Vector3 point, float range)
        {
            foreach (Tower tower in towers)
            {
                if (!tower.Standing) continue;
                for (int i = tower.Start; i < tower.End; i++)
                {
                    if (items[i].DistanceTo(point) > range) continue;
                    ReleaseTower(tower);
                    break;
                }
            }
        }

        /// <summary>
        /// 从预制体实例化并记录重置位置
        /// </summary>
        private void Place(SwallowableItem prefab, float x, float y, float z)
        {
            Quaternion rotation = Quaternion.Euler(0, items.Count * 137.5f, 0);
            SwallowableItem item = Rent(prefab);
            int slice = prefab == melon ? 0 : prefab == orange ? 1 : prefab == pineapple ? 2 : -1;
            item.Prepare(FragmentColor(prefab), slice, new Vector3(x, y, z), rotation);
            items.Add(item);
        }

        /// <summary>
        /// 为不同口味的碎片选取主色
        /// </summary>
        private Color FragmentColor(SwallowableItem food)
        {
            if (food == melon || food == kiwi) return new Color(.36f, .85f, .035f);
            if (food == pineapple || food == lemonJelly) return new Color(1, .72f, .018f);
            if (food == orange) return new Color(1, .28f, .006f);
            if (food == sky) return new Color(.035f, .53f, 1);
            if (food == pink) return new Color(1, .093f, .39f);
            if (food == blueberry) return new Color(.038f, .09f, .72f);
            if (food == grapeJelly) return new Color(.55f, .04f, .86f);
            return new Color(.94f, .028f, .018f);
        }

        #endregion

        #region 接触阴影

        /// <summary>
        /// 以一张网格绘制全部物品的软阴影
        /// </summary>
        private void CreateShadows()
        {
            if (shade && corners.Length == items.Count * 4) return;
            if (shade) Destroy(shade);
            corners = new Vector3[items.Count * 4];
            uv = new Vector3[corners.Length];
            int[] indices = new int[items.Count * 6];
            for (int i = 0; i < items.Count; i++)
            {
                int k = i * 6;
                int v = i * 4;
                indices[k] = indices[k + 3] = v;
                indices[k + 1] = v + 1;
                indices[k + 2] = indices[k + 4] = v + 2;
                indices[k + 5] = v + 3;
            }
            shade = new Mesh { name = "Contact Shadows" };
            shade.MarkDynamic();
            shade.vertices = corners;
            shade.triangles = indices;
            shade.bounds = new Bounds(Vector3.zero, new Vector3(HalfWidth * 2 + 4, 2, HalfLength * 2 + 4));
            shadows.sharedMesh = shade;
        }

        /// <summary>
        /// 按高度衰减阴影并隐藏已经落入洞内的部分
        /// </summary>
        private void LateUpdate()
        {
            if (!shade) return;
            for (int i = 0; i < items.Count; i++)
            {
                SwallowableItem item = items[i];
                Vector3 p = item.Position;
                float r = item.Radius;
                float opacity = item.InPlay && p.y > 0f ? Mathf.Clamp01(1.2f - (p.y - r) * .88f) : 0;
                Vector3 center = new Vector3(p.x + r * .3f, .006f, p.z - r * .28f);
                for (int j = 0; j < 4; j++)
                {
                    float x = j == 1 || j == 2 ? 1 : -1;
                    float z = j < 2 ? -1 : 1;
                    corners[4 * i + j] = center + new Vector3(x, 0, z) * (r * 1.64f);
                    uv[4 * i + j] = new Vector3(x, z, opacity);
                }
            }
            shade.vertices = corners;
            shade.SetUVs(0, uv);
        }

        /// <summary>
        /// 退出场景时释放阴影
        /// </summary>
        private void OnDestroy()
        {
            if (shade) Destroy(shade);
        }

        #endregion
    }
}
