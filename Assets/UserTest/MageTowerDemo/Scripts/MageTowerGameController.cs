using System.Collections.Generic;
using NoitaStyleSpells;
using UnityEngine;
using UnityEngine.InputSystem;
using YangTools.DamageNumbers;

namespace MageTowerDemo
{
    /// <summary>
    /// 单局界面与时钟状态
    /// </summary>
    internal enum ScreenMode { Fight, Pause, Edit, Choice, Result }

    /// <summary>
    /// 管理战斗时钟 局内奖励与输入
    /// </summary>
    public sealed class MageTowerGameController : MonoBehaviour
    {
        internal const int PassiveStart = (int)Rune.Recursive + 1; // 被动奖励紧接法术编号
        internal static readonly string[] Rewards = { "法杖扩容", "快速充能", "施法加速", "魔力增幅", "坚固塔身", "魔法护盾", "浮空核心", "元素精通" }; // 强化选项
        internal static readonly string[] Details = { "法杖增加一个插槽", "整轮充能时间缩短 20%", "组间施法间隔缩短 20%", "所有法术伤害提高 35%", "最大生命增加 45  并恢复 65 点", "每 8 秒抵消一次攻击  重复获得加快恢复", "解锁手指拖动走位  自动攻击", "提高元素反应伤害与导电跳跃次数" }; // 奖励说明
        [SerializeField, InspectorName("开局进入测试模式")] private bool startInTestMode; // 场景启动时使用的模式
        [SerializeField] internal TowerCatalog catalog; // 数值与模型
        [SerializeField] internal BulletFactory factory; // 弹体工厂
        [SerializeField] internal Bullet bullet; // 弹体
        [SerializeField] internal MeshFilter pulse; // 特效
        [SerializeField] internal Revenant enemy; // 亡灵
        [SerializeField] internal DamageNumberOverlay numbers; // 跳字
        [SerializeField] internal MageTowerController tower; // 塔
        [SerializeField] private TowerHud hud; // 界面
        internal EnemyDirector army; // 敌群
        internal CombatEffects fx; // 表现
        internal WandExecutor wand; // 自动施法
        internal readonly WandEditorPanel editor = new(); // 队列编辑
        internal readonly int[] offers = new int[3]; // 三选一
        internal readonly List<Rune> bag = new(); // 持有法术
        internal Rune[] slots; // 装备
        internal ScreenMode mode; // 游戏阶段
        internal float hp, maxHp, elapsed, power, speed, charge, flash, shield; // 对局属性
        internal int kills, level, xp, mastery, armor; // 进度与增益
        internal bool won, mobile; // 通关与移动权限
        internal bool TestMode { get; private set; }
        private Vector2 pointer; // 指针位置
        private bool held; // 按下状态
        internal Vector3 Center => tower.transform.position;
        internal int Required => Mathf.Max(14, level * 5);

        #region 战场与时钟

        /// <summary>
        /// 组装战场依赖
        /// </summary>
        private void Start()
        {
            army = new EnemyDirector(this);
            fx = new CombatEffects(this);
            wand = new WandExecutor(this);
            hud.Setup(this);
            TestMode = startInTestMode;
            Restart();
        }

        /// <summary>
        /// 恢复首轮法杖和起始包围
        /// </summary>
        internal void Restart()
        {
            army.Clear();
            fx.Clear();
            wand.Clear();
            numbers.Clear();
            tower.ResetTower();
            hp = maxHp = catalog.towerHealth;
            power = speed = charge = 1;
            elapsed = flash = shield = 0;
            xp = kills = mastery = armor = 0;
            won = false;
            mobile = TestMode;
            level = 1;
            slots = new[] { Rune.Triple, Rune.Fire, Rune.Hit, Rune.Ice, Rune.Empty, Rune.Empty };
            bag.Clear();
            if (TestMode)
            {
                System.Array.Resize(ref slots, 12);
                WandEditorPanel.FillLibrary(bag);
            }
            else
            {
                bag.Add(Rune.Bolt);
                bag.Add(Rune.Power);
            }
            wand.Equip(Compile(slots));
            for (int i = 0; i < 15; i++)
            {
                float a = i * 2.4f;
                army.Spawn(0, new Vector3(Mathf.Sin(a) * (5 + i % 4),0,Mathf.Cos(a) * (6 + i % 5)));
            }
            if (TestMode) editor.Open(this);
            Switch(TestMode ? ScreenMode.Edit : ScreenMode.Fight);
        }

        /// <summary>
        /// 计算含增益的法杖周期
        /// </summary>
        internal WandProgram Compile(Rune[] source) => WandCompiler.Compile(source, catalog, speed, charge);

        /// <summary>
        /// 仅推进战斗时钟 不修改全局时间
        /// </summary>
        private void Update()
        {
            var input = Pointer.current;
            if (input != null)
            {
                pointer = hud.Project(input.position.ReadValue());
                bool down = input.press.isPressed;
                if (down && !held) Press(pointer);
                if (!down && held)
                {
                    tower.dragging = false;
                    if (mode == ScreenMode.Edit) editor.Release(pointer);
                }
                held = down;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (mode == ScreenMode.Fight) Switch(ScreenMode.Pause);
                else if (mode == ScreenMode.Pause || mode == ScreenMode.Edit) Switch(ScreenMode.Fight);
            }
            if (mode == ScreenMode.Fight) Simulate(Mathf.Min(Time.deltaTime, .1f));
            hud.Refresh(pointer, held);
        }

        /// <summary>
        /// 依次结算战斗与互斥的结束事件
        /// </summary>
        internal void Simulate(float dt)
        {
            if (dt <= 0) return;
            elapsed += dt;
            flash -= dt;
            shield -= dt;
            tower.Step(this, pointer, dt);
            wand.Step(dt);
            fx.Step(dt);
            army.Step(dt);
            if (TestMode) return;
            if (hp <= 0 || won) Switch(ScreenMode.Result);
            else if (xp >= Required)
            {
                xp -= Required;
                level++;
                Roll();
                Switch(ScreenMode.Choice);
            }
        }

        #endregion

        #region 交互与奖励

        /// <summary>
        /// 按当前面板处理点击
        /// </summary>
        private void Press(Vector2 p)
        {
            if (p.x < 0 || p.x > 1080 || p.y < 0 || p.y > 1920) return;
            switch (mode)
            {
                case ScreenMode.Fight:
                    if (p.x > 914 && p.y < 176) Switch(ScreenMode.Pause);
                    else if (p.y > (slots.Length > 6 ? 1366 : 1510))
                    {
                        editor.Open(this);
                        Switch(ScreenMode.Edit);
                    }
                    else if (mobile && p.y > 165) tower.Drag(p);
                    break;
                case ScreenMode.Edit:
                    editor.Press(p);
                    break;
                case ScreenMode.Choice:
                    for (int i = 0; i < 3; i++)
                        if (Mathf.Abs(p.y - (760 + i * 248)) < 109 && Mathf.Abs(p.x - 540) < 462) Choose(i);
                    break;
                case ScreenMode.Pause:
                case ScreenMode.Result:
                    if (Mathf.Abs(p.x - 540) > 321) break;
                    if (mode == ScreenMode.Pause && Mathf.Abs(p.y - 1030) < 63) Switch(ScreenMode.Fight);
                    else if (Mathf.Abs(p.y - 1200) < 63) Restart();
                    else if (Mathf.Abs(p.y - 1370) < 63)
                    {
                        TestMode = !TestMode;
                        Restart();
                    }
                    break;
            }
        }

        /// <summary>
        /// 切换面板并取消未结束的移动
        /// </summary>
        internal void Switch(ScreenMode value)
        {
            tower.dragging = false;
            mode = value;
            if (value != ScreenMode.Fight) numbers.Clear();
            hud.Invalidate();
        }

        /// <summary>
        /// 结算护盾与受击保护
        /// </summary>
        internal void Hurt(float damage)
        {
            if (TestMode || flash > 0) return;
            flash = .55f;
            if (armor > 0 && shield <= 0)
            {
                shield = Mathf.Max(2, 10 - armor * 2);
                fx.Show(0, Center, Color.cyan, 3, .35f);
                return;
            }
            hp = Mathf.Max(0, hp - damage);
            fx.Show(1, Center, Color.red, 2, .3f);
        }

        /// <summary>
        /// 普通模式首轮可选移动
        /// </summary>
        private void Roll()
        {
            offers[1] = level == 2 ? PassiveStart + 6 : Passive();
            offers[0] = DrawSpell();
            if (level % 3 == 0 && slots.Length < 12) offers[1] = PassiveStart;
            do offers[2] = Random.value < .65f ? DrawSpell() : Passive();
            while (offers[2] == offers[0] || offers[2] == offers[1]);
        }

        /// <summary>
        /// 每次法术抽取有百分之六概率出现传奇
        /// </summary>
        private static int DrawSpell() => Random.value < .06f
            ? Random.Range((int)Rune.Stop, PassiveStart)
            : Random.Range(1, (int)Rune.Stop);

        /// <summary>
        /// 排除已满或已获得的唯一增益
        /// </summary>
        private int Passive()
        {
            int id;
            do id = Random.Range(0, Rewards.Length);
            while ((id == 0 && slots.Length >= 12) || (id == 6 && mobile) || (id == 5 && armor >= 4));
            return PassiveStart + id;
        }

        /// <summary>
        /// 拾取奖励 法术直接进入可编辑背包
        /// </summary>
        internal void Choose(int index)
        {
            int id = offers[index];
            if (id < PassiveStart)
            {
                bag.Add((Rune)id);
                editor.Open(this);
                Switch(ScreenMode.Edit);
                return;
            }
            switch (id - PassiveStart)
            {
                case 0: System.Array.Resize(ref slots, slots.Length + 1); break;
                case 1: charge *= .8f; break;
                case 2: speed *= .8f; break;
                case 3: power *= 1.35f; break;
                case 4: maxHp += 45; hp = Mathf.Min(hp + 65, maxHp); break;
                case 5: armor++; shield = 0; break;
                case 6: mobile = true; break;
                case 7: mastery++; break;
            }
            wand.Equip(Compile(slots));
            Switch(ScreenMode.Fight);
        }

        #endregion
    }
}
