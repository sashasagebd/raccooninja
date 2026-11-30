using System;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// METEOR DIVE (Legendary, Pogo). Down + Dash in the air: you plunge straight down (invulnerable) and land in a
    /// shockwave that grows with how far you fell: 100% slash +10% per tile (max 250%), radius 2 +0.2 per tile (max 5).
    /// The dive itself is in <see cref="PlayerController"/> (StatType.MeteorDive); this is the landing.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Meteor Dive", fileName = "Effect_MeteorDive")]
    public class MeteorDiveEffect : UpgradeEffect
    {
        public float baseDamage = 1f, damagePerTile = 0.1f, maxDamage = 2.5f;
        public float baseRadius = 2f, radiusPerTile = 0.2f, maxRadius = 5f;
        public float knockback = 12f;
        public Color color = new(1f, 0.7f, 0.35f, 0.95f);

        private class RuntimeState { public Action<Vector2, float> handler; }

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (newStacks > 0 && st.handler == null)
            {
                st.handler = (pos, height) => Impact(ctx, pos, height);
                ctx.Controller.DiveImpact += st.handler;
            }
            else if (newStacks == 0 && st.handler != null)
            {
                ctx.Controller.DiveImpact -= st.handler;
                st.handler = null;
            }
        }

        private void Impact(EffectContext ctx, Vector2 feet, float height)
        {
            float radius = Mathf.Min(baseRadius + radiusPerTile * height, maxRadius);
            float damage = Mathf.Min(baseDamage + damagePerTile * height, maxDamage);
            Vector2 c = feet + Vector2.up * 0.4f;
            ctx.DamageCircle(c, radius, damage, knockback);
            FxSprite.Ring(c, radius, color, 0.3f);
            FxSprite.Ring(c, radius * 0.6f, new Color(1f, 0.95f, 0.7f, 0.9f), 0.2f);
            for (int i = -2; i <= 2; i++) // dust kicked out along the floor
                FxSprite.Spawn(ProceduralSprites.SoftCircle, feet + new Vector2(i * radius * 0.35f, 0.2f), Vector2.one * 0.5f,
                               Vector2.one * 1.3f, new Color(0.85f, 0.75f, 0.6f, 0.6f), 0.35f);
            Sfx.Play("explode", 0.9f, 0.05f, 0.85f);
        }

        public override string Describe(int stacks) =>
            $"Down + Dash in the air: dive; the landing hits {baseDamage:P0} +{damagePerTile:P0}/tile fallen";
    }
}
