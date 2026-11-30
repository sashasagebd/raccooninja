using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// ACORN STASH (Uncommon, Pogo). Every pogo drops an acorn bomb from your feet: it falls and bursts on the first
    /// enemy or floor it touches for <see cref="damage"/> of your slash in radius <see cref="radius"/>. Bombing runs.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Acorn Stash", fileName = "Effect_AcornStash")]
    public class AcornStashEffect : UpgradeEffect
    {
        public float damage = 0.6f;
        public float radius = 1.6f;
        public float knockback = 6f;

        public override void OnPogo(EffectContext ctx, int stacks, Vector2 position) =>
            AcornBomb.Drop(ctx, position + Vector2.down * 0.4f, this);

        public override string Describe(int stacks) => $"Pogos drop an acorn bomb: {damage:P0} slash, radius {radius:0.#}";
    }
}
