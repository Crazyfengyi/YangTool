using UnityEngine;
using UnityEngine.UI;
using static YangTools.Demos.RiftTrack.OrbitWheel;

namespace YangTools.Demos.RiftTrack
{
    /// <summary>
    /// 管理预制体中的大厅战斗升级与结算面板
    /// </summary>
    public sealed class OrbitHud : MonoBehaviour
    {
        [SerializeField] private GameObject lobby, hud, chief, sockets, overlay; // 面板引用
        [SerializeField] private Button[] modes, cards; // 模式与升级入口
        [SerializeField] private Button pause, again, home; // 战斗控制
        [SerializeField] private Text clock, modeTitle, lives, shieldValue, level, kills, hint, alert; // 战斗文本
        [SerializeField] private Text dialogTag, dialogTitle, dialogSub, againTitle; // 结算标题
        [SerializeField] private Image lifeBar, shieldBar, expBar, bossBar; // 进度条
        [SerializeField] private Text[] slots, cardTitles, descriptions, cardLevels; // 槽位与卡面内容
        [SerializeField] private Image[] pips; // 卡面色条
        [SerializeField] private OrbitPause pauseMenu; // 暂停时的本局增益清单
        private static readonly string[] Modes = { "限时生存", "波次挑战", "无尽生存", "限时首领" };
        private static readonly string[] EvolutionEffects = {
            "自动追踪", "范围冻结", "目标易伤", "折返命中", "延迟连爆", "范围击退", "末跳雷击", "死亡传火", "死亡留雾", "持续 2 秒", "斩杀爆炸", "溢出转盾", "三倍暴击", "引爆周围"
        }; // 进化附加效果
        private OrbitRun run; // 当前战斗
        private int oldLevel, oldKills, oldSeconds, oldHp, oldShield, oldWave; // 上次刷新值
        private Phase previous = (Phase)(-1); // 上一个显示状态

        /// <summary>
        /// 将按钮输入转交给单局逻辑
        /// </summary>
        internal void Connect(OrbitRun current)
        {
            run = current;
            for (int i = 0; i < modes.Length; i++)
            {
                int index = i;
                modes[i].onClick.AddListener(() => Begin((OrbitMode)index));
            }
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cardTitles[i].supportRichText = descriptions[i].supportRichText = true;
                cards[i].onClick.AddListener(() => SelectCard(index));
            }
            pause.onClick.AddListener(run.Pause);
            pauseMenu.Connect(run);
            home.onClick.AddListener(run.Home);
            again.onClick.AddListener(Retry);
            Refresh();
        }

        /// <summary>
        /// 刷新选卡后发生变化的原槽等级
        /// </summary>
        private void SelectCard(int index)
        {
            run.Choose(index);
            oldLevel = -1;
        }

        /// <summary>
        /// 清除面板缓存并开始新局
        /// </summary>
        private void Begin(OrbitMode mode)
        {
            oldLevel = oldKills = oldSeconds = oldHp = oldShield = oldWave = -1;
            run.Start(mode);
            run.Sound?.Invoke(1);
        }

        /// <summary>
        /// 从结算界面重新开始当前模式
        /// </summary>
        private void Retry()
        {
            if (run.State == Phase.Result) Begin(run.Mode);
        }

        /// <summary>
        /// 同步页面显隐与变化的战斗数值
        /// </summary>
        internal void Refresh()
        {
            bool battle = run.State != Phase.Lobby;
            bool choice = run.State == Phase.Choice;
            if (run.State != previous || choice && oldLevel != run.Level)
            {
                lobby.SetActive(!battle);
                hud.SetActive(battle);
                sockets.SetActive(battle);
                pauseMenu.Refresh(run, Modes[(int)run.Mode]);
                overlay.SetActive(choice || run.State == Phase.Result);
                if (overlay.activeSelf) Dialog(choice);
                previous = run.State;
            }
            chief.SetActive(battle && run.Boss != null);
            if (!battle) return;
            if (run.Boss != null) bossBar.fillAmount = run.Boss.Hp / run.Boss.MaxHp;
            lifeBar.fillAmount = run.Health / run.MaxHealth;
            shieldBar.fillAmount = run.MaxShield > 0 ? run.Shield / run.MaxShield : 0;
            expBar.fillAmount = run.ExperienceProgress;
            int hp = Mathf.CeilToInt(run.Health);
            int shield = Mathf.CeilToInt(run.Shield);
            if (oldHp != hp) lives.text = "生命   " + hp;
            if (oldShield != shield) shieldValue.text = "护盾   " + shield;
            if (oldKills != run.Kills) kills.text = "击破  " + run.Kills;
            oldHp = hp;
            oldShield = shield;
            oldKills = run.Kills;
            bool timed = run.Mode == OrbitMode.Survival || run.Mode == OrbitMode.Hunt;
            int seconds = timed ? Mathf.Max(0, Mathf.CeilToInt(run.Rules.duration - run.Time)) : (int)run.Time;
            if (seconds != oldSeconds || run.Wave != oldWave)
            {
                clock.text = Clock(seconds);
                modeTitle.text = run.Mode == OrbitMode.Waves ? $"第 {run.Wave} / {run.Rules.waveCount} 波" : Modes[(int)run.Mode];
                oldSeconds = seconds;
                oldWave = run.Wave;
            }
            if (oldLevel != run.Level)
            {
                level.text = "LV. " + run.Level;
                int count = run.Wheel.SectorCount; // 本局已开启的扇区
                hint.text = count == 0 ? "升级时选轮盘增益，首个效果覆盖整环" :
                    count == 1 ? "整环生效  ·  选择不同增益可平分轮盘" :
                    $"{count} 个扇区  ·  拖动轮盘对准弹道";
            }
            alert.text = run.Hurt > 0 ? "受到攻击" : run.Boss != null ? "首领来袭" : "黑洞追击";
            for (int i = 0; i < Count; i++)
            {
                int id = run.Wheel.Slots[i];
                Text slot = slots[i];
                if (id < 0) { slot.text = ""; continue; }
                slot.rectTransform.anchoredPosition = OrbitMath.Unit(run.Wheel.Angle - i * run.Wheel.SectorAngle) * 251;
                int rank = run.Wheel.Levels[id];
                if (oldLevel != run.Level || slot.text.Length == 0)
                    slot.text = (id == Chain ? "闪电" : Names[id]) + (rank == MaxRank ? " 满" : " " + rank);
            }
            oldLevel = run.Level;
        }

        /// <summary>
        /// 格式化生存时间
        /// </summary>
        private static string Clock(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

        /// <summary>
        /// 在同一遮罩内切换升级与结算
        /// </summary>
        private void Dialog(bool choice)
        {
            foreach (var card in cards) card.gameObject.SetActive(choice);
            again.gameObject.SetActive(!choice);
            home.gameObject.SetActive(!choice);
            dialogTag.text = choice ? "LEVEL UP    /    " + run.Level : Modes[(int)run.Mode];
            dialogTitle.text = choice ? "选择强化" :
                run.Mode == OrbitMode.Endless ? "生存记录" : run.Won ? "防守成功" : "防线失守";
            dialogSub.text = choice ? "不同增益均分轮盘，角色强化不占扇区" :
                $"生存  {Clock((int)run.Time)}      击破  {run.Kills}      等级  {run.Level}";
            againTitle.text = "再来一局";
            if (!choice) return;
            for (int i = 0; i < cards.Length; i++) ShowCard(i);
        }

        /// <summary>
        /// 以当前持有等级展示本次选择的扇区和进化信息
        /// </summary>
        private void ShowCard(int index)
        {
            int id = run.Wheel.Cards[index]; // 候选增益
            int rank = run.Wheel.Levels[id]; // 选择前的实际等级
            bool evolution = id < EffectCount && rank + 1 == MaxRank; // 本次是否进化
            string tag = id >= Precision ? "机制 · 唯一" : id >= EffectCount ? "角色" : evolution ? $"进化 · {Evolutions[id]}" : rank > 0 ? "轮盘" :
                run.Wheel.SectorCount == 0 ? "整环" : $"1/{run.Wheel.SectorCount + 1} 环";
            if (id < EffectCount && rank == 0 && run.Wheel.SoloBonus > 0) tag = "平分 · 单核失效";
            cardTitles[index].text = $"{Names[id]}  <size=20><color=#FFD079>{tag}</color></size>";
            cardLevels[index].text = $"Lv.{rank} → {rank + 1}";
            descriptions[index].text = Preview(id, rank) + (evolution ? "   " + EvolutionEffects[id] : "");
            pips[index].color = cardLevels[index].color = OrbitMesh.Tint(OrbitBuffText.ColorFor(id));
        }

        /// <summary>
        /// 复用实战公式预览升级前后的属性
        /// </summary>
        private string Preview(int id, int rank)
        {
            int next = rank + 1; // 选择后等级
            switch (id)
            {
                case 0: return Change("额外分裂弹", $"{SplitCount(rank)} 发", $"{SplitCount(next)} 发");
                case 1: return Change("减速比例", $"{SlowRatio(rank) * 100:0}%", $"{SlowRatio(next) * 100:0}%");
                case 2: return Change("伤害倍率", $"{HeavyMultiplier(rank):0.0} 倍", $"{HeavyMultiplier(next):0.0} 倍");
                case 3: return Change("穿透次数", $"{PierceCount(rank)} 次", $"{PierceCount(next)} 次");
                case 4: return Change("爆炸半径", $"{BlastRadius(rank)}", $"{BlastRadius(next)}");
                case 5: return Change("基础击退距离", $"{PushDistance(rank)}", $"{PushDistance(next)}");
                case Damage: return Change("基础弹伤害", $"{run.ShotDamage:0.##}", $"{run.DamageAt(next):0.##}");
                case Health: return Capacity("生命", run.Health, run.MaxHealth, HealthGain);
                case Shield: return Capacity("护盾", run.Shield, run.MaxShield, ShieldGain);
                case Speed: return Change("移速", $"{run.MoveSpeed:0.##}°/秒", $"{run.SpeedAt(next):0.##}°/秒");
                case FireRate: return Change("射速", $"{1 / run.ShotInterval:0.00} 发/秒", $"{1 / run.IntervalAt(next):0.00} 发/秒");
                default: return Change(OrbitBuffText.Label(id), OrbitBuffText.Value(run, id, rank), OrbitBuffText.Value(run, id, next));
            }
        }

        /// <summary>
        /// 按战斗面板的取整方式对比当前值与上限
        /// </summary>
        private static string Capacity(string label, float current, float max, int gain)
        {
            int value = Mathf.CeilToInt(current); // 与血条和护盾条保持一致
            int limit = Mathf.CeilToInt(max); // 当前容量
            return Change(label, $"{value}/{limit}", $"{value + gain}/{limit + gain}");
        }

        /// <summary>
        /// 用统一颜色标出选择后可获得的数值
        /// </summary>
        private static string Change(string label, string before, string after)
        {
            return $"{label}   {before}  →  <color=#72F0B5>{after}</color>";
        }
    }
}
