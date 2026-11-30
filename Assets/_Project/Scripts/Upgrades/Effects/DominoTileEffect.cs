using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// DOMINO TILE (Uncommon, overkill). Damage left over after a kill jumps to the nearest enemy within 6 (exactly that
    /// much, as effect damage), and keeps jumping while it keeps killing. Big single hits (a charged Bamboo Spear, Heel
    /// Drop, Cursed Mask) turn into chains. Chain kills also roll Firecracker Pelt.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Domino Tile", fileName = "Effect_DominoTile")]
    public class DominoTileEffect : UpgradeEffect
    {
        public float range = 6f;
        public int maxJumps = 12;
        public Color color = new(1f, 0.95f, 0.85f, 0.95f);

        private class RuntimeState { public int depth; }

        public override void OnKill(EffectContext ctx, int stacks, Health target)
        {
            if (!EffectContext.IsEnemy(target)) return;
            int over = target.LastOverkill;
            var st = ctx.State<RuntimeState>(this);
            if (over <= 0 || st.depth >= maxJumps) return;
            Vector2 from = target.transform.position;
            Health next = ctx.NearestEnemy(from, range, target);
            if (next == null) return;
            Vector2 to = next.transform.position;
            Zap.Draw(from, to, color, 0.15f);
            FxSprite.Spawn(ProceduralSprites.Square, to, Vector2.one * 0.5f, Vector2.one * 0.9f, color, 0.15f, 45f);
            Sfx.Play("bonk", 0.5f, 0.1f, 1.3f + 0.08f * st.depth); // rising clacks down the chain
            st.depth++;
            ctx.DealRawDamage(next, over, from, 5f);
            st.depth--;
        }

        public override string Describe(int stacks) => $"Overkill damage jumps to the nearest enemy within {range:0}";
    }
}
