using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// BOUNCY BONES (Uncommon, Pogo). Enemies you pogo off are knocked down: stunned for <see cref="stun"/> s
    /// (no damage bonus), so a pogo chain doubles as crowd control.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Bouncy Bones", fileName = "Effect_BouncyBones")]
    public class BouncyBonesEffect : UpgradeEffect
    {
        public float stun = 0.5f;
        public Color color = new(1f, 0.95f, 0.6f, 0.9f);

        public override void OnPogo(EffectContext ctx, int stacks, Vector2 position)
        {
            // the enemy you bounced off is right under your feet
            foreach (var c in ctx.EnemyCollidersInBox(position + Vector2.down * 1f, new Vector2(1.8f, 1.6f)))
            {
                var e = c ? c.GetComponentInParent<EnemyBase>() : null;
                if (e == null || e.IsDead) continue;
                e.Stagger(stun, 1f);
                Vector2 head = (Vector2)e.transform.position + Vector2.up * 0.9f;
                for (int i = 0; i < 3; i++) // little stars
                    FxSprite.Spawn(ProceduralSprites.SoftCircle, head + new Vector2((i - 1) * 0.4f, Mathf.Abs(i - 1) * -0.1f),
                                   Vector2.one * 0.3f, Vector2.one * 0.1f, color, stun);
            }
        }

        public override string Describe(int stacks) => $"Enemies you pogo off are stunned {stun:0.#} s";
    }
}
