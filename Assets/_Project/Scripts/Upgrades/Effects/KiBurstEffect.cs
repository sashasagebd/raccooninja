using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// KI BURST (Uncommon, Riposte/Ki). In the AIR at full Ki, press Focus: spend all your Ki on a shockwave around you
    /// (250% slash, radius 3.5, heavy knockback, staggers 1 s) and hang in the air for a beat. Holding Focus on the
    /// ground still heals as usual, so Ki is now a choice: heal, or burst.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Ki Burst", fileName = "Effect_KiBurst")]
    public class KiBurstEffect : UpgradeEffect
    {
        public float damagePercent = 2.5f;
        public float radius = 3.5f;
        public float knockback = 18f;
        public float stagger = 1f;
        [Tooltip("Upward speed you get (a short hover so the burst reads).")]
        public float hover = 5f;

        private class RuntimeState { public PlayerInputReader input; public PlayerAnimator anim; public float nextReadyFx; }

        public override void OnUpdate(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (!st.input) { st.input = ctx.Host.GetComponent<PlayerInputReader>(); st.anim = ctx.Host.GetComponent<PlayerAnimator>(); }
            if (!st.input || !ctx.Combat || !ctx.Controller) return;
            bool full = ctx.Combat.Ki >= ctx.Combat.MaxKi - 0.01f;
            // ready tell: full Ki glints blue now and then, so you know a burst is available
            if (full && Time.time >= st.nextReadyFx)
            {
                st.nextReadyFx = Time.time + 0.6f;
                FxSprite.Spawn(ProceduralSprites.SoftCircle, ctx.Position + Vector2.up * 0.7f + Random.insideUnitCircle * 0.5f,
                               Vector2.one * 0.25f, Vector2.one * 0.05f, new Color(0.45f, 0.85f, 1f, 0.9f), 0.4f);
            }
            if (!full || ctx.Controller.IsGrounded || ctx.Controller.IsClimbing) return;
            if (!st.input.ConsumeFocusPress(0.12f)) return;
            Burst(ctx, st);
        }

        private void Burst(EffectContext ctx, RuntimeState st)
        {
            if (!ctx.Combat.SpendKi(ctx.Combat.Ki)) return;
            Vector2 c = ctx.Position + Vector2.up * 0.5f;
            var hit = ctx.EnemiesInCircle(c, radius);
            foreach (var h in hit.ToArray())
            {
                ctx.DealDamage(h, damagePercent, c, knockback);
                if (h && !h.IsDead && h.GetComponentInParent<EnemyBase>() is EnemyBase e) e.Stagger(stagger);
            }
            ctx.Controller.Pogo(hover);
            if (st.anim) st.anim.PlayAction("ki_burst");
            // look: a bright Ki-blue flash, two rings racing out, sparks flung outward
            FxSprite.Spawn(ProceduralSprites.SoftCircle, c, Vector2.one * 1f, Vector2.one * radius * 1.6f, new Color(0.6f, 0.9f, 1f, 0.55f), 0.25f);
            FxSprite.Ring(c, radius, new Color(0.45f, 0.85f, 1f, 1f), 0.3f);
            FxSprite.Ring(c, radius * 0.6f, new Color(1f, 1f, 1f, 0.9f), 0.2f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                FxSprite.Spawn(ProceduralSprites.Square, c + d * radius * 0.8f, Vector2.one * 0.25f, Vector2.one * 0.05f,
                               new Color(0.6f, 0.95f, 1f, 1f), 0.3f, a * Mathf.Rad2Deg);
            }
            Sfx.Play("bell", 0.9f, 0f, 1.5f);
            Sfx.Play("explode", 0.5f, 0f, 1.6f);
            CameraShake.Add(0.5f);
            HitStop.Do(hit.Count > 0 ? 0.09f : 0.04f);
        }

        public override string Describe(int stacks) =>
            $"In the air at full Ki, press Focus: {damagePercent:P0} burst, radius {radius:0.#}, stagger {stagger:0.#} s";
    }
}
