using TMPro;
using UnityEngine;

namespace JourneyBattle
{
    /// <summary>
    /// 为场景中的立体棋子和提示创建预制体实例
    /// </summary>
    public sealed class BattleUI : MonoBehaviour
    {
        private static readonly int Tint = Shader.PropertyToID("_Color"); // 图层颜色
        private static readonly int Crop = Shader.PropertyToID("_Crop"); // 图集坐标
        private static readonly int Shape = Shader.PropertyToID("_Shape"); // 边界形状
        private static readonly int Main = Shader.PropertyToID("_MainTex"); // 主图
        public static readonly Color Gold = new Color(1,.88f,.54f); // 金色文字
        public static readonly Color Mint = new Color(.4f,1,.79f); // 可操作状态
        [SerializeField] private MeshRenderer graphic; // 图片原件
        [SerializeField] private TextMeshPro letter; // 文字原件
        [SerializeField] private Transform group; // 空容器原件
        [SerializeField] private Camera view; // 对战相机
        [SerializeField] private Mesh tokenBase; // 铜制棋子底座
        public Transform stage; // 棋盘根节点
        public Texture2D faces, relics, back, plate, staff, seal, stone, swords; // 棋盘素材
        private MaterialPropertyBlock block; // 图层参数
        private int width, height; // 视口大小

        /// <summary>
        /// 在主线程准备本次运行的渲染参数
        /// </summary>
        private void Awake()
        {
            block = new MaterialPropertyBlock();
        }

        /// <summary>
        /// 固定横屏棋盘比例
        /// </summary>
        public void Fit()
        {
            if (width == Screen.width && height == Screen.height) return;
            width = Screen.width;
            height = Screen.height;
            float ratio = width * 9f / (16 * height);
            float w = Mathf.Min(1, 1 / ratio);
            float h = Mathf.Min(1, ratio);
            view.rect = new Rect((1-w)/2, (1-h)/2, w, h);
        }

        /// <summary>
        /// 将输入转换至棋盘中心坐标系
        /// </summary>
        public Vector2 Pointer(Vector2 screen)
        {
            Vector3 uv = view.ScreenToViewportPoint(screen);
            return new Vector2((uv.x-.5f)*1920, (uv.y-.5f)*1080);
        }

        /// <summary>
        /// 按棋盘像素对齐容器
        /// </summary>
        public Transform Group(string title, Transform parent, Vector2 point)
        {
            Transform t = Instantiate(group, parent, false);
            t.name = title;
            t.localPosition = point;
            return t;
        }

        /// <summary>
        /// 使用属性块切换图集与裁剪
        /// </summary>
        public void Paint(MeshRenderer image, Texture texture, int shape = 0, int cell = 0)
        {
            image.GetPropertyBlock(block);
            int cols = texture == faces ? 3 : texture == relics ? 4 : 1;
            int rows = texture == relics ? 2 : 1;
            block.SetTexture(Main, texture ? texture : Texture2D.whiteTexture);
            block.SetFloat(Shape, shape);
            block.SetVector(Crop, new Vector4(1f/cols, 1f/rows, (cell%cols)/(float)cols, 1f-(1+cell/cols)/(float)rows));
            image.SetPropertyBlock(block);
        }

        /// <summary>
        /// 保留图集参数并修改颜色
        /// </summary>
        public void Colorize(MeshRenderer image, Color color)
        {
            image.GetPropertyBlock(block);
            block.SetColor(Tint, color);
            image.SetPropertyBlock(block);
        }

        /// <summary>
        /// 放置棋盘图片
        /// </summary>
        public MeshRenderer Image(Transform root, Texture texture, float x, float y, float w, float h, int order, int shape=0, int cell=0)
        {
            var image = Instantiate(graphic, root, false);
            image.name = texture ? texture.name : "Glow";
            image.transform.localPosition = new Vector3(x,y,0);
            image.transform.localScale = new Vector3(w,h,1);
            image.sortingOrder = order;
            Paint(image, texture, shape, cell);
            return image;
        }

        /// <summary>
        /// 在肖像下方铺设带有厚度的铜制底座
        /// </summary>
        public void Pedestal(Transform root,float diameter)
        {
            var pedestal = Image(root,null,0,-5,diameter,diameter,16,7);
            pedestal.name = "鎏金底座";
            pedestal.transform.localScale = Vector3.one * diameter;
            pedestal.GetComponent<MeshFilter>().sharedMesh = tokenBase;
        }

        /// <summary>
        /// 放置居中描边文字
        /// </summary>
        public TextMeshPro Label(Transform root, string value, float x, float y, float size, int order, Color? tint=null)
        {
            var label = Instantiate(letter, root, false);
            label.name = "Text " + value;
            label.rectTransform.localPosition = new Vector3(x,y,0);
            label.rectTransform.localScale = Vector3.one * 10;
            label.text = value;
            label.fontSize = size;
            label.color = tint ?? Color.white;
            label.sortingOrder = order;
            return label;
        }
    }
}
