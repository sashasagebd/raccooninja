using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// GRAPPLING TAIL (Legendary, Shadow, ACTIVE). Item button: your tail lashes out ahead (up to <see cref="range"/>)
    /// and latches onto the nearest rope, plank or enemy in front of you. Ropes, planks and heavy or flying enemies
    /// yank YOU to them (refreshing your air jump and dash); light walking enemies get yanked to you instead.
    /// Recharges on a short timer, not by fights.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Grappling Tail", fileName = "Effect_GrapplingTail")]
    public class GrapplingTailEffect : ActiveItemEffect
    {
        public float range = 8f;
        public float pullSpeed = 21f;
        [Tooltip("Enemies costing at most this much threat (and walking) are pulled to you; others pull you to them.")]
        public int lightEnemyMaxThreat = 3;
        public Color tailColor = new(0.42f, 0.4f, 0.48f, 1f);

        private void OnEnable() { if (cooldownSeconds <= 0f) cooldownSeconds = 1.2f; }

        public override bool Use(EffectContext ctx)
        {
            if (ctx == null || !ctx.Controller) return false;
            int f = ctx.Controller.Facing;
            Vector2 origin = ctx.Position + Vector2.up * 0.8f;
            int ground = LayerMask.GetMask("Ground");

            // the best target in front: the closest rope point, plank top or enemy (in line of sight)
            Vector2 best = default;
            EnemyBase bestEnemy = null;
            float bestScore = float.MaxValue;
            void Consider(Vector2 p, EnemyBase e)
            {
                Vector2 to = p - origin;
                if (to.magnitude > range || to.x * f < -0.5f || Mathf.Abs(to.y) > range * 0.8f) return;
                var block = Physics2D.Linecast(origin, p, ground);
                if (block && Vector2.Distance(block.point, p) > 0.6f) return;   // something solid in the way
                float score = to.magnitude - Mathf.Max(0f, to.y) * 0.3f;         // slightly prefer things above you
                if (score < bestScore) { bestScore = score; best = p; bestEnemy = e; }
            }
            foreach (var c in Physics2D.OverlapCircleAll(origin, range))
            {
                if (c == null) continue;
                if (c.GetComponent<Climbable>())
                {
                    Bounds b = c.bounds;
                    Consider(new Vector2(b.center.x, Mathf.Clamp(origin.y + 1.5f, b.min.y + 0.5f, b.max.y - 0.3f)), null);
                }
                else if (c.usedByEffector)
                {
                    Bounds b = c.bounds;
                    Consider(new Vector2(Mathf.Clamp(origin.x + f * 2f, b.min.x + 0.4f, b.max.x - 0.4f), b.max.y + 0.2f), null);
                }
                else if (c.GetComponentInParent<EnemyBase>() is EnemyBase e && !e.IsDead)
                    Consider(e.transform.position, e);
            }
            if (bestScore == float.MaxValue)
            {
                Sfx.Play("deny", 0.6f);
                DebugHUD.Message("Nothing to grab", 0.8f);
                return false; // keep the charge
            }

            DrawTail(origin, best);
            Sfx.Play("dash", 0.8f, 0.05f, 0.8f);
            bool lightEnemy = bestEnemy && bestEnemy.ThreatCost <= lightEnemyMaxThreat &&
                              bestEnemy.TryGetComponent(out Rigidbody2D erb) && erb.gravityScale > 0f;
            if (lightEnemy)
            {
                // yank it to you (a small hop so it lands at your feet)
                Vector2 to = origin - (Vector2)bestEnemy.transform.position;
                bestEnemy.Launch(new Vector2(Mathf.Clamp(to.x * 2.2f, -18f, 18f), Mathf.Max(5f, to.y * 2f + 6f)), 0.4f);
            }
            else
            {
                Vector2 dir = (best - origin).normalized;
                ctx.Controller.Yank(dir * pullSpeed + Vector2.up * 4f, 0.22f);
            }
            return true;
        }

        private void DrawTail(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            FxSprite.Spawn(ProceduralSprites.Square, (from + to) * 0.5f, new Vector2(d.magnitude, 0.22f),
                           new Vector2(d.magnitude, 0.08f), tailColor, 0.2f, angle);
            FxSprite.Ring(to, 0.6f, new Color(1f, 1f, 1f, 0.9f), 0.15f);
        }

        public override string Describe(int stacks) =>
            $"Latch onto a rope, plank or enemy up to {range:0} away. Recharge: {cooldownSeconds:0.#} s";
    }
}
