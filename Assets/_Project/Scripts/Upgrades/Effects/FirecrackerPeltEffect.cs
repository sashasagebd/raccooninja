using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// FIRECRACKER PELT (Uncommon, on kill). Enemies you kill have a 35% chance to explode: 150% slash to every enemy
    /// within 2.5, with big knockback. An explosion that kills can set off another one, at 70% of the chance before it,
    /// so a chain fizzles out. Effect damage: Whetstone boosts it, Ripple Charm lets it proc, Lucky Bottle Cap rerolls it.
    /// An enemy that explodes leaves no Amber Coffin block.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Firecracker Pelt", fileName = "Effect_FirecrackerPelt")]
    public class FirecrackerPeltEffect : UpgradeEffect
    {
        public float chance = 0.35f;
        [Tooltip("Each explosion in a chain rolls at this much of the chance before it.")]
        public float chainFalloff = 0.7f;
        public float damage = 1.5f;
        public float radius = 2.5f;
        public float knockback = 16f;
        public Color color = new(1f, 0.55f, 0.2f, 0.95f);

        /// <summary>Instance ids of the last enemies that blew up (Amber Coffin skips them; ids survive the corpse being destroyed).</summary>
        private static readonly Queue<EntityId> exploded = new();
        public static bool Exploded(EntityId enemyId) => exploded.Contains(enemyId);

        private class RuntimeState { public float chainChance = -1f; } // -1 = not inside an explosion

        public override void OnKill(EffectContext ctx, int stacks, Health target)
        {
            if (!EffectContext.IsEnemy(target)) return;
            var st = ctx.State<RuntimeState>(this);
            float roll = st.chainChance < 0f ? chance : st.chainChance * chainFalloff;
            if (roll < 0.02f || !ctx.Roll(roll)) return;
            exploded.Enqueue(target.GetEntityId());
            while (exploded.Count > 32) exploded.Dequeue();

            Vector2 at = target.transform.position;
            FxSprite.Spawn(ProceduralSprites.SoftCircle, at, Vector2.one * 0.6f, Vector2.one * radius * 2.2f,
                           new Color(1f, 0.85f, 0.4f, 0.85f), 0.18f);
            FxSprite.Ring(at, radius, color, 0.25f);
            Sfx.Play("explode", 0.8f, 0.1f);
            CameraShake.Add(0.25f);

            float saved = st.chainChance;
            st.chainChance = roll;                       // kills by this blast roll at roll × falloff
            ctx.DamageCircle(at, radius, damage, knockback);
            st.chainChance = saved;
        }

        public override string Describe(int stacks) =>
            $"Kills: {chance:P0} to explode for {damage:P0} slash (radius {radius:0.#}); chains at ×{chainFalloff:0.#} chance";

        public override string Status(EffectContext ctx, int stacks) => $"Firecracker Pelt: {ctx.EffectiveChance(chance):P0} per kill";
    }
}
