using UnityEngine;

namespace MageTowerDemo
{
    /// <summary>
    /// 池化亡灵的受击与状态记录
    /// </summary>
    public sealed class Revenant : MonoBehaviour, IDamageable
    {
        [SerializeField] private MeshFilter model; // 模型
        [SerializeField] private MeshRenderer skin; // 着色
        private MaterialPropertyBlock block; // 复用材质参数
        private MageTowerGameController game; // 所属对局
        internal Vector3 position, aim; // 位置与预警目标
        internal float hp, maxHp, radius, flash, cooldown, warning, dash; // 战斗计时
        internal int type, id, attack; // 敌人种类与连续编号
        internal float chill, frozen, burn, poison, tick, fireDamage, poisonDamage; // 元素计时和持续伤害
        internal int cold; // 寒冷层数
        internal System.Action<Vector3> fireKill, poisonKill; // 持续效果的击杀归属

        /// <summary>
        /// 复用时重置全部计时
        /// </summary>
        internal void Spawn(MageTowerGameController owner, int kind, int serial, Vector3 point)
        {
            block ??= new MaterialPropertyBlock();
            game = owner;
            id = serial;
            type = kind;
            position = point;
            transform.position = point;
            model.sharedMesh = game.catalog.foes[kind];
            radius = kind == 6 ? 1.15f : kind == 5 ? .68f : .37f;
            float difficultyTime = game.TestMode ? Mathf.Min(game.elapsed, game.catalog.duration) : game.elapsed;
            hp = maxHp = game.catalog.health[kind] * (kind == 6 ? 1 : 1 + difficultyTime * .0018f);
            cooldown = kind == 6 ? 2 : .5f;
            warning = flash = dash = chill = frozen = burn = poison = tick = fireDamage = poisonDamage = 0;
            cold = attack = 0;
            fireKill = poisonKill = null;
            gameObject.SetActive(true);
            skin.SetPropertyBlock(null);
        }

        /// <summary>
        /// 接入伤害跳字和死亡标记
        /// </summary>
        public bool TakeDamage(float amount, SkillContext context) => ApplyDamage(amount, null);

        /// <summary>
        /// 仅在生命首次降至零时通知施法组
        /// </summary>
        internal bool ApplyDamage(float amount, System.Action<Vector3> onKill)
        {
            if (hp <= 0 || amount <= 0) return false;
            hp -= amount;
            flash = .09f;
            game.numbers.ShowAtWorld(position + Vector3.up * (radius * 3), amount, amount >= 60, targetId: id);
            if (hp <= 0) onKill?.Invoke(position);
            return true;
        }

        /// <summary>
        /// 计算持续效果与状态色
        /// </summary>
        internal void Tick(float dt)
        {
            flash -= dt;
            chill -= dt;
            frozen -= dt;
            if (chill <= 0) cold = 0;
            burn -= dt;
            poison -= dt;
            tick -= dt;
            if ((burn > 0 || poison > 0) && tick <= 0)
            {
                tick = .5f;
                if (burn > 0) ApplyDamage(fireDamage, fireKill);
                if (poison > 0) ApplyDamage(poisonDamage, poisonKill);
            }
            Color tint = flash > 0 ? Color.white * 2 : frozen > 0 ? Color.cyan :
                chill > 0 ? new Color(.04f,.28f,.55f) : poison > 0 ? Color.green * .35f :
                burn > 0 ? new Color(.6f,.08f,.01f) : Color.black;
            block.SetColor("_Glow", tint);
            skin.SetPropertyBlock(block);
        }
    }
}
