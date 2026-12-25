using UnityEngine;
using static YangTools.Demos.FlightThreat;

namespace YangTools.Demos
{
    /// <summary>
    /// 调度常规来袭与特殊袭击 每个待发位置独立预警
    /// </summary>
    internal sealed class FlightWaves
    {
        private static readonly float[] Milestones = { 45, 75, 105, 150, 180 }; // 首轮事件
        private static readonly string[] Titles = { "双侧来袭", "导弹连射", "环形围攻", "多重来袭", "王牌编队" }; // 预警提示
        private const float Lead = 2f; // 袭击提示时长
        private const float Rest = 2.5f; // 波次后常规发射的最短间隔

        /// <summary>
        /// 一枚已排期导弹的方向与预警标记
        /// </summary>
        private sealed class Ticket
        {
            internal RectTransform Arrow; // 对应方向标
            internal CanvasRenderer Renderer; // 极速预警闪烁
            internal Vector2 Edge; // 归一化屏幕边界
            internal FlightThreat Type; // 预告弹种
            internal float Due; // 到达屏幕边缘的时刻
            internal bool Raid; // 特殊波次
            internal bool Pending; // 是否待发
        }

        private readonly Ticket[] queue = new Ticket[12]; // 同时容纳多个预警
        private readonly FlightSquadron owner; // 导弹池
        private readonly float notice; // 常规预警提前量
        private readonly float initial; // 开局间隔
        private readonly float final; // 最短间隔
        private float next; // 常规发射时刻
        private float raidAt; // 特殊事件发射时刻
        private int wave; // 已启动的事件次数
        private bool announced; // 此次波次已预告
        private bool first; // 首发固定方向

        internal string Alert { get; private set; }

        /// <summary>
        /// 从场景预警模板预热与菜单同层级的方向标
        /// </summary>
        internal FlightWaves(FlightSquadron squad, RectTransform template, float warning, float slow, float fast)
        {
            owner = squad;
            notice = warning;
            initial = slow;
            final = fast;
            template.gameObject.SetActive(false);
            for (int i = 0; i < queue.Length; i++)
            {
                RectTransform arrow = i == 0 ? template : Object.Instantiate(template, template.parent);
                arrow.SetSiblingIndex(template.GetSiblingIndex() + i);
                queue[i] = new Ticket { Arrow = arrow, Renderer = arrow.GetComponent<CanvasRenderer>() };
            }
        }

        /// <summary>
        /// 结束战斗时回收未发射的预警
        /// </summary>
        internal void Clear()
        {
            Alert = null;
            foreach (Ticket item in queue)
            {
                item.Pending = false;
                item.Arrow.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 复活取消待发弹并延后临近波次 保留当前袭击进度与完整预警
        /// </summary>
        internal void DelayAfterRevive(float safeUntil)
        {
            Clear();
            announced = false;
            next = Mathf.Max(next, safeUntil + notice);
            raidAt = Mathf.Max(raidAt, safeUntil + Lead);
        }

        /// <summary>
        /// 跳过首领战与休整期覆盖的特殊事件
        /// </summary>
        internal void SkipUntil(float time)
        {
            Clear();
            announced = false;
            next = time + notice;
            while (raidAt < time + Lead)
            {
                wave++;
                raidAt = wave < Milestones.Length ? Milestones[wave] : raidAt + Random.Range(20f, 30f);
            }
        }

        /// <summary>
        /// 重置时间轴
        /// </summary>
        internal void Reset(float launch)
        {
            Clear();
            next = launch;
            first = true;
            wave = 0;
            raidAt = Milestones[0];
            announced = false;
        }

        /// <summary>
        /// 特殊事件优先 常规满员时跳过该次发射以免无预警补弹
        /// </summary>
        internal void Tick(float time, float difficulty, Vector3 target, FlightSkillController run)
        {
            if (!announced && time >= raidAt - Lead)
            {
                int pattern = wave < Milestones.Length ? wave : Random.Range(0, Titles.Length);
                Alert = Titles[pattern];
                announced = true;
                next = raidAt + Rest;
                Arrange(pattern);
            }
            if (announced && time >= raidAt)
            {
                Alert = null;
                announced = false;
                wave++;
                float spacing = Mathf.Max(15, Random.Range(20f, 30f) - FlightDifficulty.Endless(difficulty) * 1.5f);
                raidAt = wave < Milestones.Length ? Milestones[wave] : raidAt + spacing;
            }

            if (!announced && time >= next - notice && next < raidAt - Lead)
            {
                Vector2 direction = first ? new Vector2(.83f, 1) : Random.insideUnitCircle;
                float launchTime = difficulty + Mathf.Max(0, next - time);
                FlightThreat type = FlightDifficulty.Roll(launchTime);
                Enqueue(direction, type, next, false);
                first = false;
                next = Mathf.Max(time, next) + FlightDifficulty.Interval(launchTime, initial, final);
            }

            foreach (Ticket item in queue)
            {
                if (!item.Pending)
                    continue;
                if (time < item.Due)
                {
                    float pulse = item.Type == Fast ? .28f : .1f;
                    item.Arrow.localScale = Vector3.one * (1 + pulse * Mathf.Sin(time * (item.Type == Fast ? 25 : 12)));
                    if (item.Type == Fast)
                        item.Renderer.SetAlpha(.7f + .3f * Mathf.Sin(time * 25));
                    continue;
                }
                if (!owner.TryLaunch(item.Edge, item.Type, target, run) && item.Raid && time < item.Due + 2)
                    continue;
                item.Pending = false;
                item.Arrow.gameObject.SetActive(false);
                if (item.Raid)
                    next = Mathf.Max(next, time + Rest);
            }
        }

        /// <summary>
        /// 为每次袭击选择方向 沿屏幕边界布置有间距的入口
        /// </summary>
        private void Arrange(int pattern)
        {
            int side = Random.Range(0, 4);
            Vector2 Rotate(Vector2 v)
            {
                for (int i = 0; i < side; i++)
                    v = new Vector2(-v.y, v.x);
                return v;
            }

            if (pattern == 0)
            {
                for (int i = 0; i < 4; i++)
                    Enqueue(Rotate(new Vector2(i % 2 == 0 ? 1 : -1, i < 2 ? .53f : -.53f)),
                        i < 2 ? Normal : Fast, raidAt + (i / 2) * .62f);
            }
            else if (pattern == 1)
            {
                for (int i = 0; i < 5; i++)
                    Enqueue(Rotate(new Vector2((i - 2) * .32f, 1)), i == 2 ? Heavy : Normal, raidAt + i * .22f);
            }
            else if (pattern == 4)
            {
                Enqueue(Rotate(Vector2.up), Elite, raidAt);
                for (int i = 0; i < 4; i++)
                    Enqueue(Rotate(new Vector2((i % 2 == 0 ? 1 : -1) * (i < 2 ? .4f : .8f), 1)),
                        i < 2 ? Normal : Fast, raidAt + (i < 2 ? .2f : .46f));
            }
            else
            {
                // 留出正前方的一段扇区作为逃生口
                for (int i = 1; i < 8; i++)
                {
                    float angle = Mathf.PI * i / 4;
                    FlightThreat kind = pattern == 2 ? Normal : i switch
                    {
                        2 or 6 => Fast,
                        3 => Carrier,
                        4 => Heavy,
                        5 => Snake,
                        _ => Normal
                    };
                    Enqueue(Rotate(new Vector2(Mathf.Sin(angle), Mathf.Cos(angle))), kind, raidAt + i % 2 * .32f);
                }
            }
        }

        /// <summary>
        /// 将归一化方向映射到屏幕边缘 并预留顶部耐久栏空间
        /// </summary>
        private void Enqueue(Vector2 direction, FlightThreat type, float due, bool raid = true)
        {
            foreach (Ticket item in queue)
            {
                if (item.Pending)
                    continue;
                float max = Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
                Vector2 edge = max > .001f ? direction / max : Vector2.right;
                item.Pending = true;
                item.Edge = edge;
                item.Type = type;
                item.Due = due;
                item.Raid = raid;
                RectTransform arrow = item.Arrow;
                Vector2 anchor = Vector2.one * .5f + new Vector2(edge.x * .45f, edge.y * (edge.y > 0 ? .31f : .45f));
                arrow.anchorMin = arrow.anchorMax = anchor;
                arrow.anchoredPosition = Vector2.zero;
                arrow.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, edge));
                arrow.localScale = Vector3.one;
                arrow.gameObject.SetActive(true);
                item.Renderer.SetAlpha(1);
                return;
            }
        }
    }
}
