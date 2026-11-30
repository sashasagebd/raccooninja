using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// SPIRIT JAR (Legendary, grows as you kill). Every kill stores a wisp that circles you (up to 8). Each slash
    /// launches one at the nearest enemy (homing, 60% slash). A circling wisp also blocks one enemy projectile, then
    /// pops. The wisps stay between rooms and floors, so you walk into fights with ammo.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Spirit Jar", fileName = "Effect_SpiritJar")]
    public class SpiritJarEffect : UpgradeEffect
    {
        public int maxWisps = 8;
        public float damage = 0.6f;
        public float targetRange = 11f;
        public float orbitRadius = 1.15f;
        public float orbitSpeed = 150f; // degrees per second
        public float blockRadius = 0.35f;
        public Color color = new(0.65f, 1f, 0.85f, 0.9f);

        private class RuntimeState
        {
            public int wisps;
            public Transform root;
            public SpriteRenderer[] dots;
            public float angle;
        }

        private static int attackMask = -1;
        private static readonly Collider2D[] found = new Collider2D[4];

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (newStacks == 0 && st.root) Destroy(st.root.gameObject);
        }

        public override void OnKill(EffectContext ctx, int stacks, Health target)
        {
            var st = ctx.State<RuntimeState>(this);
            if (st.wisps >= maxWisps || !EffectContext.IsEnemy(target)) return;
            st.wisps++;
            if (target) FxSprite.Ring(target.transform.position, 0.5f, color, 0.15f);
        }

        public override void OnSlash(EffectContext ctx, int stacks, AttackDirection direction)
        {
            var st = ctx.State<RuntimeState>(this);
            if (st.wisps <= 0) return;
            Health aim = ctx.NearestEnemy(ctx.Position, targetRange);
            if (aim == null) return;
            Vector2 from = WispPosition(ctx, st, st.wisps - 1);
            st.wisps--;
            SpiritWisp.Fire(ctx, from, aim, damage, color);
            Sfx.Play("wave", 0.35f, 0.1f, 1.5f);
        }

        public override void OnUpdate(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (!st.root)
            {
                st.root = new GameObject("SpiritJarWisps").transform;
                st.dots = new SpriteRenderer[maxWisps];
                for (int i = 0; i < maxWisps; i++)
                {
                    var go = new GameObject("Wisp");
                    go.transform.SetParent(st.root, false);
                    go.transform.localScale = Vector3.one * 0.32f;
                    st.dots[i] = go.AddComponent<SpriteRenderer>();
                    st.dots[i].sprite = ProceduralSprites.SoftCircle;
                    st.dots[i].color = color;
                    st.dots[i].sortingOrder = 15;
                }
            }
            st.angle = Mathf.Repeat(st.angle + orbitSpeed * Time.deltaTime, 360f);
            if (attackMask < 0) attackMask = LayerMask.GetMask("EnemyAttack");
            for (int i = 0; i < maxWisps; i++)
            {
                bool on = i < st.wisps;
                st.dots[i].enabled = on;
                if (!on) continue;
                Vector2 p = WispPosition(ctx, st, i);
                st.dots[i].transform.position = p;
                float pulse = 0.28f + 0.05f * Mathf.Sin(Time.time * 7f + i);
                st.dots[i].transform.localScale = Vector3.one * pulse;
                // a circling wisp eats one enemy shot
                int n = Physics2D.OverlapCircleNonAlloc(p, blockRadius, found, attackMask);
                for (int k = 0; k < n; k++)
                {
                    if (!found[k] || !found[k].TryGetComponent(out EnemyProjectile shot) || shot.Reflected) continue;
                    shot.Pop();
                    FxSprite.Ring(p, 0.6f, color, 0.15f);
                    st.wisps--;
                    break;
                }
            }
        }

        private Vector2 WispPosition(EffectContext ctx, RuntimeState st, int i)
        {
            int count = Mathf.Max(1, st.wisps);
            float a = (st.angle + i * 360f / count) * Mathf.Deg2Rad;
            return ctx.Position + Vector2.up * 0.9f + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * orbitRadius;
        }

        public override string Describe(int stacks) =>
            $"Kills store a wisp (max {maxWisps}); slashes launch one for {damage:P0} slash; a wisp blocks one shot";

        public override string HudText(EffectContext ctx, int stacks)
        {
            int n = ctx.State<RuntimeState>(this).wisps;
            return n > 0 ? $"Spirit Jar: {n}/{maxWisps} wisps" : null;
        }

        public override string Status(EffectContext ctx, int stacks) => $"Spirit Jar: {ctx.State<RuntimeState>(this).wisps} wisps";
    }

    /// <summary>A launched Spirit Jar wisp: homes in on its target (passing through walls) and hits once.</summary>
    public class SpiritWisp : MonoBehaviour
    {
        private EffectContext ctx;
        private Health target;
        private float percent, age;
        private Vector2 velocity;
        private SpriteRenderer sr;
        private const float Speed = 15f, Turn = 720f, Lifetime = 2.5f;

        public static void Fire(EffectContext ctx, Vector2 from, Health target, float percent, Color color)
        {
            var go = new GameObject("SpiritWisp");
            go.transform.position = from;
            go.transform.localScale = Vector3.one * 0.38f;
            var w = go.AddComponent<SpiritWisp>();
            w.ctx = ctx;
            w.target = target;
            w.percent = percent;
            w.sr = go.AddComponent<SpriteRenderer>();
            w.sr.sprite = ProceduralSprites.SoftCircle;
            w.sr.color = color;
            w.sr.sortingOrder = 15;
            Vector2 to = (Vector2)target.transform.position - from;
            // leaves sideways, then curves in
            w.velocity = (Vector2.Perpendicular(to.normalized) * (Random.value < 0.5f ? 1f : -1f) * 0.8f + to.normalized).normalized * Speed;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (ctx == null || age > Lifetime) { Destroy(gameObject); return; }
            if (target == null || target.IsDead) target = ctx.NearestEnemy(transform.position, 10f);
            Vector2 pos = transform.position;
            if (target)
            {
                Vector2 to = (Vector2)target.transform.position - pos;
                velocity = (Vector2)Vector3.RotateTowards(velocity, to.normalized * Speed, Turn * Mathf.Deg2Rad * Time.deltaTime, 0f);
            }
            pos += velocity * Time.deltaTime;
            transform.position = pos;
            if (Random.value < 0.5f)
                FxSprite.Spawn(ProceduralSprites.SoftCircle, pos, Vector2.one * 0.25f, Vector2.one * 0.05f,
                               new Color(sr.color.r, sr.color.g, sr.color.b, 0.5f), 0.2f);
            Health hit = ctx.NearestEnemy(pos, 0.5f);
            if (hit == null) return;
            ctx.DealDamage(hit, percent, pos, 3f);
            FxSprite.Ring(pos, 0.6f, sr.color, 0.12f);
            Destroy(gameObject);
        }
    }
}
