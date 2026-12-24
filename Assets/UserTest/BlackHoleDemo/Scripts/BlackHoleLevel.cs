using System.Collections.Generic;
using UnityEngine;

namespace BlackHoleDemo
{
    /// <summary>
    /// 生成对称的水果路线与逐层收窄的水果塔
    /// </summary>
    public sealed class BlackHoleLevel : MonoBehaviour
    {
        [SerializeField] private SwallowableItem blueberry; // 蓝莓
        [SerializeField] private SwallowableItem strawberry; // 草莓
        [SerializeField] private SwallowableItem pink; // 草莓甜甜圈
        [SerializeField] private SwallowableItem sky; // 蓝莓甜甜圈
        [SerializeField] private SwallowableItem pineapple; // 菠萝片
        [SerializeField] private SwallowableItem kiwi; // 猕猴桃片
        [SerializeField] private SwallowableItem melon; // 西瓜
        [SerializeField] private MeshFilter shadows; // 合批接触阴影
        private readonly List<SwallowableItem> items = new List<SwallowableItem>(180); // 回合物品
        private Mesh shade; // 动态阴影网格
        private Vector3[] corners; // 阴影顶点
        private Vector3[] uv; // 阴影坐标和浓度
        private int towerStart; // 堆叠物品的起始索引
        private bool standing; // 塔底尚未受到影响

        internal IReadOnlyList<SwallowableItem> Items => items;

        /// <summary>
        /// 布置两侧引导路线与中央塔
        /// </summary>
        private void Awake()
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int i = 0; i < 9; i++)
                {
                    float x = sign * (.57f + .51f * i);
                    Place(blueberry, x, .195f, -5.83f + .46f * i);
                    Place(strawberry, x, .30f, -6.78f + .46f * i);
                    if (i < 7)
                        Place(i % 2 == 0 ? pink : sky, sign * (.56f + .67f * i), .135f, -4.66f + .635f * i);
                }
                for (int i = 0; i < 8; i++)
                {
                    Place(i % 2 == 0 ? sky : pink, sign * 4.72f, .135f, .1f + i * 1.01f);
                    Place(strawberry, sign * 3.78f, .30f, -.22f + i * 1.01f);
                    Place(blueberry, sign * (i == 5 ? 3.96f : 3.52f), .195f, .31f + i * 1.01f);
                }
                for (int i = 0; i < 5; i++)
                {
                    float x = sign * (.6f + .63f * i);
                    Place(i % 2 == 0 ? pink : sky, x, .134f, 7.98f - i * .67f);
                    Place(blueberry, x, .194f, 6.84f - i * .57f);
                }
            }

            towerStart = items.Count;
            Layer(pineapple, 5, 1.17f, .16f);
            Layer(pineapple, 5, 1.17f, .48f);
            Layer(kiwi, 4, 1.07f, .785f);
            Layer(kiwi, 4, 1.07f, 1.075f);
            Layer(pink, 3, .95f, 1.355f);
            Layer(pink, 3, .95f, 1.625f);
            Place(melon, -.95f, 2.55f, .56f);
            Place(melon, .95f, 2.55f, .56f);
            Place(melon, 0, 2.55f, 2.46f);
            CreateShadows();
        }

        /// <summary>
        /// 复原外围路线并保持水果塔初始姿态
        /// </summary>
        internal void ResetLayout()
        {
            standing = true;
            for (int i = 0; i < items.Count; i++) items[i].ResetItem(i >= towerStart);
        }

        /// <summary>
        /// 洞沿开始侵入底层时整塔交给物理模拟
        /// </summary>
        internal void CheckSupport(Vector3 center, float radius)
        {
            if (!standing) return;
            float dx = Mathf.Max(0, Mathf.Abs(center.x) - 2.34f);
            float dz = Mathf.Max(0, Mathf.Abs(center.z - 1.51f) - 2.34f);
            float reach = radius + pineapple.Radius * .4f;
            if (dx * dx + dz * dz > reach * reach) return;
            standing = false;
            for (int i = towerStart; i < items.Count; i++) items[i].Release();
        }

        /// <summary>
        /// 居中铺设一层堆叠物
        /// </summary>
        private void Layer(SwallowableItem prefab, int count, float spacing, float y)
        {
            float half = (count - 1) * .5f;
            for (int row = 0; row < count; row++)
            for (int col = 0; col < count; col++)
            {
                bool blue = prefab == pink && (row + col) % 2 == 1;
                Place(blue ? sky : prefab, (col - half) * spacing, y, 1.51f + (row - half) * spacing);
            }
        }

        /// <summary>
        /// 从预制体实例化并记录重置位置
        /// </summary>
        private void Place(SwallowableItem prefab, float x, float y, float z)
        {
            Quaternion rotation = Quaternion.Euler(0, items.Count * 137.5f, 0);
            SwallowableItem item = Instantiate(prefab, new Vector3(x, y, z), rotation, transform);
            item.Prepare();
            items.Add(item);
        }

        /// <summary>
        /// 以一张网格绘制全部物品的软阴影
        /// </summary>
        private void CreateShadows()
        {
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
            shade.bounds = new Bounds(Vector3.zero, new Vector3(16, 2, 23));
            shadows.sharedMesh = shade;
        }

        /// <summary>
        /// 按高度衰减阴影并隐藏已经落入洞内的部分
        /// </summary>
        private void LateUpdate()
        {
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
    }
}
