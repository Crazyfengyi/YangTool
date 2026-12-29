using UnityEngine;
using UnityEngine.UI;
using static YangTools.Demos.RiftTrack.OrbitWheel;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 在暂停时按轮盘顺序和角色属性分类展示本局已获得的增益
    /// </summary>
    [System.Serializable]
    internal sealed class OrbitPause
    {
        [SerializeField] private GameObject shade, wheelGroup, traitGroup, empty; // 遮罩与分类标题
        [SerializeField] private Text mode, stats, wheelLabel, traitLabel; // 暂停概览
        [SerializeField] private Text[] rows, details; // 同行的等级名称与实际属性
        [SerializeField] private Button resume, home; // 暂停操作
        [SerializeField] private ScrollRect list; // 仅纵向拖动增益区
        [SerializeField] private Text scrollHint; // 清单超出视口时提示滑动
        private const float MaxListHeight = 584; // 预留顶部概览与底部按钮

        /// <summary>
        /// 复用单局暂停与返回大厅的状态切换
        /// </summary>
        internal void Connect(OrbitRun run)
        {
            resume.onClick.AddListener(run.Pause);
            home.onClick.AddListener(run.Home);
        }

        /// <summary>
        /// 只在进入暂停时生成属性快照
        /// </summary>
        internal void Refresh(OrbitRun run, string modeName)
        {
            bool paused = run.State == Phase.Pause; // 当前是否展示清单
            shade.SetActive(paused);
            if (!paused) return;

            mode.text = $"{modeName}     /     Lv.{run.Level}     /     击破 {run.Kills}";
            stats.text = $"移速 {run.MoveSpeed:0.##}°/秒    射速 {1 / run.ShotInterval:0.00} 发/秒    弹伤 {run.ShotDamage:0.##}";
            int sectors = run.Wheel.SectorCount; // 已获得的轮盘增益数
            for (int i = 0; i < Count; i++)
                ShowRow(run, i, run.Wheel.Slots[i]);

            int traits = 0; // 已获得的角色与机制强化数量
            for (int id = EffectCount; id < Names.Length; id++)
            {
                bool owned = run.Wheel.Levels[id] > 0; // 只保留已获得的行
                if (owned) traits++;
                ShowRow(run, Count + id - EffectCount, owned ? id : -1);
            }
            wheelGroup.SetActive(sectors > 0);
            traitGroup.SetActive(traits > 0);
            empty.SetActive(sectors + traits == 0);
            wheelLabel.text = $"轮盘增益    {sectors} / {Count}       每区 {run.Wheel.SectorAngle * Mathf.Rad2Deg:0}°";
            traitLabel.text = $"角色与机制    {traits} 项";
            ResetList(sectors + traits);
        }

        /// <summary>
        /// 每次暂停从列表顶部开始 短清单按内容收缩
        /// </summary>
        private void ResetList(int count)
        {
            list.StopMovement();
            list.gameObject.SetActive(count > 0);
            scrollHint.gameObject.SetActive(false);
            if (count == 0) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(list.content);
            float height = list.content.rect.height; // 所有可见行的自然高度
            list.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Min(MaxListHeight, height));
            list.vertical = height > MaxListHeight;
            scrollHint.gameObject.SetActive(list.vertical);
            list.content.anchoredPosition = Vector2.zero;
        }

        /// <summary>
        /// 隐藏空行并为已进化的扇区补充进化名称
        /// </summary>
        private void ShowRow(OrbitRun run, int index, int id)
        {
            Text row = rows[index]; // 详情随整行显隐
            row.gameObject.SetActive(id >= 0);
            if (id < 0) return;
            int rank = run.Wheel.Levels[id]; // 当前持有等级
            int color = OrbitBuffText.ColorFor(id); // 与升级卡片保持一致
            row.text = $"<color=#{color:X6}>Lv.{rank}</color>   {Names[id]}";
            string value = CurrentValue(run, id, rank); // 当前实战数值
            if (id < EffectCount && rank == MaxRank)
                value += $"   <color=#FFD079>{Evolutions[id]}</color>";
            details[index].text = value;
        }

        /// <summary>
        /// 轮盘使用当前等级效果值 角色同时展示累计加成与实战结果
        /// </summary>
        private static string CurrentValue(OrbitRun run, int id, int rank)
        {
            switch (id)
            {
                case 0: return $"额外分裂 {SplitCount(rank)} 发";
                case 1: return $"减速 {SlowRatio(rank) * 100:0}%";
                case 2: return $"伤害 {HeavyMultiplier(rank):0.0} 倍";
                case 3: return $"穿透 {PierceCount(rank)} 次";
                case 4: return $"爆炸半径 {BlastRadius(rank)}";
                case 5: return $"基础击退距离 {PushDistance(rank)}";
                case Damage: return $"基础 +{rank * 2}   弹伤 {run.ShotDamage:0.##}";
                case Health: return $"上限 +{rank * HealthGain}   生命 {Mathf.CeilToInt(run.Health)}/{Mathf.CeilToInt(run.MaxHealth)}";
                case Shield: return $"上限 +{rank * ShieldGain}   护盾 {Mathf.CeilToInt(run.Shield)}/{Mathf.CeilToInt(run.MaxShield)}";
                case Speed: return $"移速 +{rank * SpeedPercent}%   {run.MoveSpeed:0.##}°/秒";
                case FireRate: return $"射速 +{rank * FireRatePercent}%   {1 / run.ShotInterval:0.00} 发/秒";
                case Solo: return run.Wheel.SectorCount == 1 ? "单扇区效果 +60%" : "需单扇区  ·  未生效";
                case Mastery: return $"每区 +8%   弹伤 +{run.Wheel.SectorCount * 8}%";
                case Focus: return $"每层 +5%   当前 {run.Wheel.Stacks}/10 层";
                default: return OrbitBuffText.Label(id) + " " + OrbitBuffText.Value(run, id, rank);
            }
        }
    }
}
