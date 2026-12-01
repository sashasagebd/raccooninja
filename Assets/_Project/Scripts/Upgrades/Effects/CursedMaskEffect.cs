using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// CURSED MASK (Legendary, General, risk/reward). Max masks are capped at 2 for the rest of the run (whatever else
    /// you own), slash damage is doubled (on top of everything), and every kill restores 5 Ki. The stat side lives in
    /// PlayerStats (cap) and PlayerCombat (×2); this effect gives the Ki and the look: dark purple wisps rising off the
    /// raccoon's head.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Cursed Mask", fileName = "Effect_CursedMask")]
    public class CursedMaskEffect : UpgradeEffect
    {
        public float kiPerKill = 5f; // Dec 2026: halved (was 10) with the auto-heal

        private class RuntimeState { public float nextWisp; }

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            if (oldStacks != 0 || newStacks == 0) return;
            DebugHUD.Message($"The mask's curse takes hold: {PlayerStats.CursedMaxMasks} masks, double damage.", 3f);
            FxSprite.Ring(ctx.Position + Vector2.up * 0.8f, 2f, new Color(0.55f, 0.2f, 0.7f, 0.9f), 0.4f);
            Sfx.Play("telegraph", 0.8f, 0f, 0.6f);
        }

        public override void OnKill(EffectContext ctx, int stacks, Health target)
        {
            if (ctx.Combat) ctx.Combat.AddKi(kiPerKill);
        }

        public override void OnUpdate(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (Time.time < st.nextWisp) return;
            st.nextWisp = Time.time + 0.2f;
            Vector2 head = ctx.Position + new Vector2(Random.Range(-0.3f, 0.3f), 1.1f);
            var fx = FxSprite.Spawn(ProceduralSprites.SoftCircle, head, Vector2.one * 0.3f, Vector2.one * 0.05f,
                                    new Color(0.4f, 0.12f, 0.5f, 0.7f), 0.6f);
            if (fx) fx.gameObject.AddComponent<RiseAndFade>();
        }

        public override string Describe(int stacks) =>
            $"Max {PlayerStats.CursedMaxMasks} masks, slash damage ×2, +{kiPerKill:0} Ki per kill";
    }
}
