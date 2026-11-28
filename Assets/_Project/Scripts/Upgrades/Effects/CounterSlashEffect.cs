using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// COUNTER-SLASH (Riposte). A successful parry instantly strikes the attacker.
    /// First copy: 100% slash. Each extra copy: +50%. The attacker is already staggered when this lands,
    /// so it takes the stagger's ×2 (and Exploit Weakness, if owned).
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Counter-Slash", fileName = "Effect_CounterSlash")]
    public class CounterSlashEffect : UpgradeEffect
    {
        [Header("Stacking (fraction of slash damage)")]
        public float damageFirst = 1.0f;
        public float damagePerExtra = 0.5f;
        public float knockback = 12f;
        public Color color = new(1f, 0.95f, 0.6f, 1f);

        public override void OnParry(EffectContext ctx, int stacks, DamageInfo parried)
        {
            if (parried.Source == null) return;
            var target = parried.Source.GetComponentInParent<Health>();
            if (target == null || target.IsDead || !target.CanBeHurtBy(Team.Player)) return;

            ctx.DealDamage(target, Stacking.Value(damageFirst, damagePerExtra, stacks), ctx.Position, knockback);

            Vector2 to = (Vector2)target.transform.position - ctx.Position;
            float angle = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            FxSprite.Spawn(ProceduralSprites.Crescent, target.transform.position,
                new Vector2(1.6f, 1.4f), new Vector2(2.4f, 1.8f), color, 0.22f, angle);
        }

        public override string Describe(int stacks) => $"{Stacking.Value(damageFirst, damagePerExtra, stacks):P0} slash counter";

        public override string Status(EffectContext ctx, int stacks) =>
            $"Counter-Slash: {Stacking.Value(damageFirst, damagePerExtra, stacks):P0} slash on parry";
    }
}
