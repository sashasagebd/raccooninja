using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// MOON MIRROR (Legendary, riposte build). A successful parry flashes moonlight across the whole screen: every
    /// enemy you can see takes 150% slash and is staggered for 0.8 s (×2 damage while staggered). Turns every parry
    /// into a room-wide opening. Effect damage, so Whetstone and Exploit Weakness boost it.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Moon Mirror", fileName = "Effect_MoonMirror")]
    public class MoonMirrorEffect : UpgradeEffect
    {
        public float damage = 1.5f;
        public float stagger = 0.8f;
        public float knockback = 6f;
        public Color color = new(0.75f, 0.85f, 1f, 0.9f);

        public override void OnParry(EffectContext ctx, int stacks, DamageInfo parried)
        {
            foreach (var enemy in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (enemy == null || enemy.IsDead || !EnemyBase.IsOnScreen(enemy.transform.position, 0f)) continue;
                enemy.Stagger(stagger, 2f);                       // stagger first, so the hit gets the ×2
                if (enemy.TryGetComponent(out Health h)) ctx.DealDamage(h, damage, ctx.Position, knockback);
                FxSprite.Ring(enemy.transform.position, 0.9f, color, 0.2f);
            }
            FxSprite.Ring(ctx.Position, 6f, color, 0.35f);
            CameraShake.Add(0.3f);
            Sfx.Play("bell", 1f, 0.03f, 0.6f);
        }

        public override string Describe(int stacks) => $"Parries hit every enemy on screen: {damage:P0} slash and a {stagger:0.0} s stagger";

        public override string Status(EffectContext ctx, int stacks) => "Moon Mirror: " + Describe(stacks);
    }
}
