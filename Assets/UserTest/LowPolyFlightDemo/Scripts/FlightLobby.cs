using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YangTools.Demos
{
    /// <summary>
    /// 管理云海大厅 机库与机型选择
    /// </summary>
    public sealed class FlightLobby : MonoBehaviour, IDragHandler
    {
        [SerializeField] private GameObject home; // 主菜单
        [SerializeField] private FlightPopup hangarPopup; // 机库
        [SerializeField] private TMP_Text best; // 最高分
        [SerializeField] private TMP_Text coins; // 金币余额
        [SerializeField] private TMP_Text record; // 生存记录
        [SerializeField] private TMP_Text nameplate; // 当前战机
        [SerializeField] private FlightHangar sheet; // 机库信息与属性对比
        [SerializeField] private TMP_Text buyLabel; // 价格
        [SerializeField] private Button launch; // 起飞
        [SerializeField] private Button garage; // 进入机库
        [SerializeField] private Button guide; // 打开图鉴
        [SerializeField] private Button back; // 返回大厅
        [SerializeField] private Button buy; // 购买与出战
        [SerializeField] private FlightTile thumbnail; // 机库选项
        [SerializeField] private RectTransform strip; // 缩略图区域

        private readonly FlightTile[] tiles = new FlightTile[6]; // 机库缩略图
        private FlightGame game; // 战斗入口
        private int focus; // 正在预览的飞机
        private float toast; // 提示时间
        private float angle; // 展示方向
        internal bool AtHome => home.activeInHierarchy;

        /// <summary>
        /// 绑定局外操作
        /// </summary>
        internal void Setup(FlightGame owner)
        {
            game = owner;
            launch.onClick.AddListener(game.Launch);
            garage.onClick.AddListener(() => Open(true));
            guide.onClick.AddListener(game.OpenGuide);
            back.onClick.AddListener(() => hangarPopup.Close(() => Open(false)));
            buy.onClick.AddListener(Select);
            for (int i = 0; i < tiles.Length; i++)
            {
                FlightTile tile = Instantiate(thumbnail, strip);
                tiles[i] = tile;
                ((RectTransform)tile.transform).anchoredPosition = new Vector2((i - 2.5f) * 158, 0);
                tile.Bind(i, Preview);
            }
        }

        /// <summary>
        /// 打开大厅或机库并恢复出战飞机
        /// </summary>
        internal void Open(bool browsing)
        {
            gameObject.SetActive(true);
            home.SetActive(!browsing);
            if (browsing)
                hangarPopup.Open();
            else
                hangarPopup.HideImmediate();
            angle = 32;
            Preview(game.Profile.Selected);
        }

        /// <summary>
        /// 拖动机体查看不同角度
        /// </summary>
        public void OnDrag(PointerEventData eventData)
        {
            angle -= 300 * eventData.delta.x / Screen.width;
        }

        /// <summary>
        /// 切换展示模型与面板内容
        /// </summary>
        private void Preview(int id)
        {
            focus = id;
            toast = 0;
            FlightProfile profile = game.Profile;
            FlightAircraft craft = game.Data.Aircraft[id];
            game.Plane.Equip(craft, id);
            best.text = $"最高分  {profile.BestScore}";
            RefreshCoins();
            record.text = "最长生存   " + FlightGame.FormatTime(profile.BestTime);
            nameplate.text = $"{craft.Title}    <size=72%>{craft.Trait}</size>";
            if (hangarPopup.IsOpen)
                sheet.Show(game.Data, craft, game.Data.Aircraft[profile.Selected]);
            buyLabel.text = !profile.Owns(id) ? $"解锁   {craft.Cost} 金币" : id == profile.Selected ? "已出战" : "选择出战";
            for (int i = 0; i < tiles.Length; i++)
                tiles[i].Aircraft(game.Data.Aircraft[i], profile.Owns(i), i == id, profile.Selected == i);
        }

        /// <summary>
        /// 单独刷新余额并保留当前预览角度
        /// </summary>
        internal void RefreshCoins() => coins.text = game.Profile.Coins.ToString();

        /// <summary>
        /// 确认购买或切换战机
        /// </summary>
        private void Select()
        {
            if (game.Profile.Select(focus, game.Data))
                Preview(focus);
            else
            {
                toast = 1.2f;
                buyLabel.text = "金币不足";
            }
        }

        /// <summary>
        /// 以独立时间驱动模型展示与提示
        /// </summary>
        internal void Display(float blend)
        {
            if (toast > 0 && (toast -= Time.unscaledDeltaTime) <= 0)
                Preview(focus);
            game.Plane.Display(angle + 6 * Mathf.Sin(Time.unscaledTime * .7f), blend, hangarPopup.IsOpen);
        }
    }
}
