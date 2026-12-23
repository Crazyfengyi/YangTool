using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace JourneyBattle
{
    /// <summary>
    /// 以独立渲染队列排列手牌并隔离重叠窗口
    /// </summary>
    public sealed class HandView
    {
        private readonly BattleUI ui; // 棋盘素材
        private readonly Dictionary<Card, Piece> cards = new Dictionary<Card, Piece>(); // 双方手牌
        private readonly List<Material> copies = new List<Material>(); // 当前对局使用的材质
        private readonly Transform[] piles = new Transform[2]; // 抽牌起点

        /// <summary>
        /// 单张手牌的动画容器
        /// </summary>
        private sealed class Piece
        {
            public Transform Root; // 排列锚点
            public Transform Face; // 卡面
            public MeshRenderer Glow; // 可用提示
            public Renderer[] Parts; // 分层卡面及文字
            public int Order = -1; // 当前显示层级
            public readonly List<Material> Layers = new List<Material>(); // 独立层
            public readonly List<int> Offsets = new List<int>(); // 相对顺序
            public Vector3 Rest; // 扇形位置
            public float Angle; // 扇形角度
            public int Rank; // 牌序

            /// <summary>
            /// 先完整绘制底牌再绘制上层牌
            /// </summary>
            public void Sort(int rank)
            {
                if (Order == rank) return;
                Order = rank;
                int order = rank == 11 ? 105 : 35 + 2 * rank;
                Glow.sortingOrder = order;
                foreach (Renderer renderer in Parts)
                {
                    if (renderer.TryGetComponent(out TextMeshPro label)) label.sortingOrder = order + 1;
                    else renderer.sortingOrder = order + 1;
                }
                for (int i = 0; i < Layers.Count; i++)
                {
                    Material layer = Layers[i];
                    layer.renderQueue = 3100 + rank * 60 + Offsets[i];
                    if (layer.HasProperty("_Ref") && layer.GetInt("_Ref") != 0)
                        layer.SetInt("_Ref", rank + 1);
                }
            }
        }

        /// <summary>
        /// 记录牌库的显示位置
        /// </summary>
        public HandView(BattleUI ui, Transform lower, Transform upper)
        {
            this.ui = ui;
            piles[0] = lower;
            piles[1] = upper;
        }

        /// <summary>
        /// 实例化一张分层手牌或隐藏的敌方卡背
        /// </summary>
        public void Draw(Card card, bool hidden, bool instant)
        {
            var piece = new Piece { Root = ui.Group(hidden ? "天庭手牌" : card.Definition.title, ui.stage, Vector2.zero) };
            cards.Add(card, piece);
            piece.Root.localPosition = piles[hidden ? 1 : 0].localPosition;
            if (hidden)
            {
                piece.Face = ui.Image(piece.Root, ui.back, 0, 0, 102, 162, 21).transform;
                return;
            }
            piece.Glow = ui.Image(piece.Root, null, 0, 0, 174, 272, 24, 5);
            ui.Colorize(piece.Glow, new Color(.16f, 1, .58f, .92f));
            piece.Face = Object.Instantiate(card.Definition.prefab, piece.Root, false).transform;
            piece.Face.localPosition = Vector3.zero;
            piece.Face.localRotation = Quaternion.identity;
            piece.Face.localScale = Vector3.one * 60;
            var shared = new Dictionary<Material,Material>();
            piece.Parts = piece.Face.GetComponentsInChildren<Renderer>();
            foreach (Renderer renderer in piece.Parts)
            {
                Material source = renderer.sharedMaterial;
                if (!source) continue;
                if (!shared.TryGetValue(source, out Material layer))
                {
                    layer = new Material(source);
                    copies.Add(layer);
                    shared.Add(source, layer);
                    piece.Layers.Add(layer);
                    piece.Offsets.Add(Mathf.Clamp(source.renderQueue - 2700, 0, 54));
                }
                if (renderer.TryGetComponent(out TextMeshPro text)) text.fontSharedMaterial = layer;
                else renderer.sharedMaterial = layer;
            }
            if (!instant)
            {
                piece.Face.localRotation = Quaternion.Euler(0, 179, 0);
                piece.Face.DOLocalRotate(Vector3.zero, .38f).SetEase(Ease.OutCubic);
            }
        }

        /// <summary>
        /// 整理扇形并同步可用高亮
        /// </summary>
        public void Arrange(BattleState state, bool animate)
        {
            for (int side = 0; side < 2; side++)
            {
                var hand = state.Sides[side].Hand;
                for (int i = 0; i < hand.Count; i++)
                {
                    Piece p = cards[hand[i]];
                    float k = i - (hand.Count - 1) / 2f;
                    float x = k * Mathf.Min(side == 0 ? 150 : 85, 1000f / hand.Count);
                    p.Rest = new Vector3(x, side == 0 ? -409 - x*x*.00017f : 521 + x*x*.00025f);
                    p.Angle = x * (side == 0 ? -.023f : .025f);
                    p.Rank = i;
                    if (p.Glow)
                    {
                        p.Glow.enabled = state.Turn % 2 == 0 && BattleRules.Check(state, hand[i]) == null;
                        p.Sort(i);
                    }
                    else p.Face.GetComponent<Renderer>().sortingOrder = i + 8;
                    Place(p, p.Rest, p.Angle, 1, animate ? .32f : 0);
                }
            }
        }

        /// <summary>
        /// 按静态牌位命中以避免悬停跳动
        /// </summary>
        public Card Pick(Side side, Vector2 point)
        {
            for (int i = side.Hand.Count - 1; i >= 0; i--)
            {
                Piece p = cards[side.Hand[i]];
                Vector3 offset = Quaternion.Euler(0,0,-p.Angle) * ((Vector3)point - p.Rest);
                if (Mathf.Abs(offset.x) <= 74 && Mathf.Abs(offset.y) <= 117) return side.Hand[i];
            }
            return null;
        }

        /// <summary>
        /// 中断上一个目标并补间牌的位置姿态
        /// </summary>
        private static void Place(Piece p, Vector3 pos, float angle, float scale, float seconds)
        {
            p.Root.DOKill();
            if (seconds <= 0)
            {
                p.Root.localPosition = pos;
                p.Root.localRotation = Quaternion.Euler(0,0,angle);
                p.Root.localScale = Vector3.one * scale;
                return;
            }
            p.Root.DOLocalMove(pos, seconds);
            p.Root.DOLocalRotate(new Vector3(0,0,angle), seconds);
            p.Root.DOScale(scale, seconds);
        }

        /// <summary>
        /// 抬起选牌并随光标倾斜
        /// </summary>
        public void Lift(Card card, bool detail)
        {
            Piece p = cards[card];
            p.Sort(11);
            p.Glow.gameObject.SetActive(false);
            Place(p, detail ? Vector3.zero : new Vector3(p.Rest.x, -235), 0, detail ? 3.7f : 1.94f, .14f);
        }

        /// <summary>
        /// 让观察方向与局部反光联动
        /// </summary>
        public void Tilt(Card card, Vector2 point)
        {
            Piece p = cards[card];
            Vector2 diff = point - (Vector2)p.Rest;
            p.Face.localRotation = Quaternion.Euler(Mathf.Clamp(-diff.y*.14f,-14,14), Mathf.Clamp(diff.x*.24f,-18,18),0);
        }

        /// <summary>
        /// 将拖动物保持在指针下
        /// </summary>
        public void Drag(Card card, Vector2 point)
        {
            Piece p = cards[card];
            p.Sort(11);
            p.Face.localRotation = Quaternion.identity;
            Place(p, point, 0, 1.12f, 0);
        }

        /// <summary>
        /// 取消出牌或查看
        /// </summary>
        public void Return(Card card)
        {
            if (card == null || !cards.TryGetValue(card, out Piece p)) return;
            p.Sort(p.Rank);
            p.Glow.gameObject.SetActive(true);
            p.Face.localRotation = Quaternion.identity;
            Place(p, p.Rest, p.Angle, 1, .16f);
        }

        /// <summary>
        /// 展示电脑打出的牌
        /// </summary>
        public void Reveal(Card card)
        {
            Vector3 point = cards[card].Root.localPosition;
            Remove(card);
            Draw(card, false, false);
            Piece p = cards[card];
            p.Glow.enabled = false;
            p.Root.localPosition = point;
            p.Sort(11);
            Place(p, new Vector3(-430, 150), 0, 1.75f, .31f);
        }

        /// <summary>
        /// 播放卡牌落入战场或法宝槽的动画
        /// </summary>
        public void Cast(Card card, Vector2 target)
        {
            Piece p = cards[card];
            p.Glow.enabled = false;
            Place(p, target, card.Definition.kind == CardKind.Staff ? 150 : 0, .12f, .27f);
        }

        /// <summary>
        /// 移除手牌实例
        /// </summary>
        public void Remove(Card card)
        {
            Piece p = cards[card];
            p.Root.DOKill();
            p.Face.DOKill();
            Object.Destroy(p.Root.gameObject);
            cards.Remove(card);
        }

        /// <summary>
        /// 清理本局独立材质
        /// </summary>
        public void Dispose()
        {
            foreach (Material material in copies) Object.Destroy(material);
            copies.Clear();
        }
    }
}
