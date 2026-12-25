using System.Collections.Generic;
using UnityEngine;

namespace YangTools.Demos
{
    /// <summary>
    /// 以不同滚动速度循环铺设海岛和两层云
    /// </summary>
    public sealed class FlightScenery : MonoBehaviour
    {
        [SerializeField] private Transform sea; // 海面
        [SerializeField] private Transform island; // 海岛预制体
        [SerializeField] private Transform cloud; // 云朵预制体

        private readonly List<Transform> islands = new List<Transform>(); // 海岛层
        private readonly List<Transform> far = new List<Transform>(); // 远云层
        private readonly List<Transform> near = new List<Transform>(); // 近云层
        private Vector2 extent; // 已覆盖的视野

        /// <summary>
        /// 调整海面覆盖范围并更新各层位置
        /// </summary>
        internal void Scroll(Vector3 center, Vector2 size, float drift = 0)
        {
            extent = Vector2.Max(size, extent);
            sea.position = center + new Vector3(0, -20f, 4f);
            sea.localScale = new Vector3(extent.x + 2f, 1, extent.y + 2f);
            Layer(islands, island, center, 40f, -17f, .28f, .88f);
            center.x += drift;
            Layer(far, cloud, center, 25f, -11f, .54f, .75f);
            center.x -= drift * 1.65f;
            Layer(near, cloud, center, 21f, -5f, .83f, 1f);
        }

        /// <summary>
        /// 将越界景物绕回另一端并保留屏幕外的缓冲区
        /// </summary>
        private void Layer(List<Transform> tiles, Transform prefab, Vector3 center, float step, float height, float speed, float scale)
        {
            int columns = Mathf.CeilToInt((extent.x * 2 + 25) / step);
            int rows = Mathf.CeilToInt((extent.y * 2 + 25) / step);
            float width = columns * step;
            float depth = rows * step;
            for (int i = 0; i < columns * rows; i++)
            {
                if (i == tiles.Count)
                {
                    Transform item = Instantiate(prefab, transform);
                    item.name = prefab.name;
                    item.localScale = Vector3.one * (scale * (.73f + .43f * Mathf.Repeat(i * .38f + .48f, 1f)));
                    item.rotation = Quaternion.Euler(0, i * 137f, 0);
                    tiles.Add(item);
                }

                float x = (i % columns + .6f * Mathf.Sin(i * 32f + height)) * step + height * .58f;
                float z = (i / columns + .45f * Mathf.Cos(i * 27f)) * step - height * .17f;
                x = Mathf.Repeat(x - center.x * speed + width * .5f, width) - width * .5f;
                z = Mathf.Repeat(z - center.z * speed + depth * .5f, depth) - depth * .5f;
                tiles[i].position = center + new Vector3(x, height, z);
            }
        }
    }
}
