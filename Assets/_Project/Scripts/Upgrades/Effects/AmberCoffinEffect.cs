using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// AMBER COFFIN (Legendary, a kill becomes a tool). Enemies you kill set into amber blocks for 5 s. You can stand on
    /// a block (jump-through from below, like a plank). Any slash shatters it into 6 amber shards (60% slash each): a
    /// ring that always includes straight up and down, each shard turning toward an enemy near its line; pogoing it
    /// also bounces you freely (doesn't use up your enemy pogos). They bounce with Rubber
    /// Band). Enemies that explode (Firecracker Pelt) leave no block. Footholds in shafts, ammo in fights.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Amber Coffin", fileName = "Effect_AmberCoffin")]
    public class AmberCoffinEffect : UpgradeEffect
    {
        public float lifetime = 5f;
        public int shards = 6;
        public float shardDamage = 0.6f;
        public float shardSpeed = 14f;
        public float shardRange = 5f;
        public int maxBlocks = 6;
        public Color color = new(1f, 0.68f, 0.18f, 0.9f);

        public override void OnKill(EffectContext ctx, int stacks, Health target)
        {
            var enemy = target ? target.GetComponentInParent<EnemyBase>() : null;
            if (enemy == null || enemy.IsBoss) return;
            var col = target.GetComponent<Collider2D>();
            Bounds b = col ? col.bounds : new Bounds(target.transform.position, Vector3.one);
            AmberBlock.Spawn(ctx, this, target, b);
        }

        public override string Describe(int stacks) =>
            $"Kills leave an amber block for {lifetime:0} s: stand on it; slash or pogo it for {shards} shards ({shardDamage:P0} each)";
    }

    /// <summary>One Amber Coffin block. Root: a one-way solid on Ground. Child "Shell": a trigger the slash can hit.</summary>
    public class AmberBlock : MonoBehaviour
    {
        private EffectContext ctx;
        private AmberCoffinEffect cfg;
        private EntityId killedId;
        private SpriteRenderer sr;
        private float born, until;
        private bool checkedExplosion, broken;
        private static readonly System.Collections.Generic.List<AmberBlock> live = new();

        public static void Spawn(EffectContext ctx, AmberCoffinEffect cfg, Health killed, Bounds b)
        {
            live.RemoveAll(x => x == null);
            if (live.Count >= cfg.maxBlocks) live[0].Break(shatter: false);

            Vector2 size = new(Mathf.Clamp(b.size.x, 0.9f, 2.2f), Mathf.Clamp(b.size.y, 0.9f, 2f));
            var go = new GameObject("AmberBlock");
            int ground = LayerMask.NameToLayer("Ground");
            if (ground >= 0) go.layer = ground;
            go.transform.position = b.center;
            var block = go.AddComponent<AmberBlock>();
            block.ctx = ctx;
            block.cfg = cfg;
            block.killedId = killed.GetEntityId();
            block.born = Time.time;
            block.until = Time.time + cfg.lifetime;
            live.Add(block);

            // stand on it (jump up through it, like a plank)
            var solid = go.AddComponent<BoxCollider2D>();
            solid.size = size;
            solid.usedByEffector = true;
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;

            var art = new GameObject("Art");
            art.transform.SetParent(go.transform, false);
            art.transform.localScale = new Vector3(size.x, size.y, 1f);
            block.sr = art.AddComponent<SpriteRenderer>();
            block.sr.sprite = ProceduralSprites.Square;
            block.sr.color = cfg.color;
            block.sr.sortingOrder = 6;

            // the part the slash hits: any slash shatters it; a down-slash also bounces you (free pogo)
            var shell = new GameObject("Shell");
            int attack = LayerMask.NameToLayer("EnemyAttack");
            if (attack >= 0) shell.layer = attack;
            shell.transform.SetParent(go.transform, false);
            var trig = shell.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = size + Vector2.one * 0.1f;
            shell.AddComponent<Pogoable>();
            var h = shell.AddComponent<Health>(); // team Enemy: the player's slash can hit it
            h.SetMax(1, fill: true);
            h.DamageFilters.Add(info => !info.IsSlash);
            h.Died += _ => block.Break(shatter: true);

            FxSprite.Spawn(ProceduralSprites.SoftCircle, b.center, size * 0.5f, size * 1.6f, new Color(1f, 0.8f, 0.4f, 0.7f), 0.2f);
            Sfx.Play("land", 0.6f, 0.1f, 1.4f);
        }

        private void Update()
        {
            // Firecracker Pelt rolls in the same kill: an enemy that blew up leaves no block
            if (!checkedExplosion && Time.time > born)
            {
                checkedExplosion = true;
                if (FirecrackerPeltEffect.Exploded(killedId)) { Break(shatter: false); return; }
            }
            float left = until - Time.time;
            if (left <= 0f) { Break(shatter: false); return; }
            // cracks (blinks) in the last second
            float a = left < 1f && Mathf.Repeat(Time.time * 10f, 1f) > 0.5f ? 0.45f : cfg.color.a;
            sr.color = new Color(cfg.color.r, cfg.color.g, cfg.color.b, a);
        }

        private void Break(bool shatter)
        {
            if (broken) return;
            broken = true;
            Vector2 at = transform.position;
            if (shatter && ctx != null)
            {
                // a ring that always includes straight up and straight down; a shard with an enemy roughly in its
                // direction (within 50°) flies right at it
                var enemies = ctx.EnemiesInCircle(at, cfg.shardRange + 1f);
                for (int i = 0; i < cfg.shards; i++)
                {
                    float ang = (90f + i * 360f / cfg.shards) * Mathf.Deg2Rad;
                    var ring = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    Vector2 dir = ring;
                    float best = 50f;
                    foreach (var e in enemies)
                    {
                        Vector2 to = ((Vector2)e.transform.position - at).normalized;
                        float off = Vector2.Angle(ring, to);
                        if (off < best) { best = off; dir = to; }
                    }
                    ClawWave.Fire(ctx, at + dir * 0.5f, dir, cfg.shardSpeed, cfg.shardRange, 0.4f, cfg.shardDamage, cfg.color);
                }
                FxSprite.Ring(at, 1.4f, cfg.color, 0.2f);
                Sfx.Play("break", 0.8f, 0.08f, 1.3f);
                CameraShake.Add(0.15f);
            }
            else FxSprite.Spawn(ProceduralSprites.SoftCircle, at, Vector2.one, Vector2.one * 0.2f, cfg.color, 0.25f);
            live.Remove(this);
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false; // shards start inside it
            Destroy(gameObject);
        }
    }
}
