using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SHADOW RIPOSTE (bridge: parry → dash). A successful parry instantly refreshes your dash, and the
    /// next dash started within the window lasts longer. First copy: +50% dash length within 1 s.
    /// Each extra copy: +25%. Combines with Smoke Trail and Phantom Step (longer dash = more payoff)
    /// and with Shadow Dash (stacks with its distance bonus).
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Shadow Riposte", fileName = "Effect_ShadowRiposte")]
    public class ShadowRiposteEffect : UpgradeEffect
    {
        [Header("Stacking (bonus dash length)")]
        public float bonusFirst = 0.5f;
        public float bonusPerExtra = 0.25f;
        [Tooltip("Seconds after the parry to use the empowered dash (unscaled by hit-stop).")]
        public float window = 1f;
        public Color color = new(0.6f, 0.45f, 1f, 0.9f);

        public override void OnParry(EffectContext ctx, int stacks, DamageInfo parried)
        {
            ctx.Controller.RefreshDash();
            // The parry's hit-stop freezes Time.time, so the window starts counting once play resumes.
            ctx.Controller.SetNextDashBonus(1f + Stacking.Value(bonusFirst, bonusPerExtra, stacks), Time.time + window);
            FxSprite.Ring(ctx.Position, 1.4f, color, 0.3f);
        }

        public override string Describe(int stacks) => $"Next dash +{Stacking.Value(bonusFirst, bonusPerExtra, stacks):P0} longer";

        public override string Status(EffectContext ctx, int stacks) =>
            $"Shadow Riposte: parry → dash ready, next dash +{Stacking.Value(bonusFirst, bonusPerExtra, stacks):P0}";
    }
}
