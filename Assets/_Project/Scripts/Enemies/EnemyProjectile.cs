using System;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>Tuning for one kind of projectile. Lives on the enemy that fires it, so it's editable in the Inspector.</summary>
    [Serializable]
    public struct ProjectileSettings
    {
        public int damage;
        public float knockback;
        [Tooltip("Initial speed (direction comes from the shooter).")]
        public float speed;
        [Tooltip("Downward acceleration in units/s². 0 = floats.")]
        public float gravity;
        public float lifetime;
        [Tooltip("Collision/visual radius.")]
        public float radius;
        [Tooltip("> 0: explodes (on ground, player or timeout) hurting the player within this radius.")]
        public float explodeRadius;
        [Tooltip("Degrees per second the projectile turns toward the player. 0 = no homing.")]
        public float homing;
        [Tooltip("> 0: the player can slash it apart (this many hits), with Arrow Cutter (Dec 2: not in the base kit).")]
        public int health;
        [Tooltip("The player can pogo off it with a down-slash, which pops it harmlessly.")]
        public bool pogoable;
        [Tooltip("> 0: sticks to the player, slowing them for this many seconds (Weaver Spider web). Dashing breaks free.")]
        public float webSeconds;
        [Tooltip("Landing on a floor leaves a sticky web patch (slashable).")]
        public bool webPatch;
        [Tooltip("A parry sends it back at its shooter (not just with Mirror Shell): Nest Mother's yellow orbs.")]
        public bool parryable;
        [Tooltip("Parried shots hit back for this × your slash (0 = the usual Mirror Shell 2×).")]
        public float reflectScale;
        [Tooltip("Like a pogo orb: touch it in the air and press Jump to spring off it, which pops it (Nest Mother's red orbs).")]
        public bool jumpOff;
        [Tooltip("Seconds it hangs still (blinking) before it flies: a readable warning (Nest Mother's feather walls).")]
        public float delay;
        [Tooltip("> 0: drawn this many times longer than wide, pointing where it flies (feathers).")]
        public float length;
        public Color color;
        [Tooltip("> 0: hitting a floor leaves a sap puddle this wide that slows you (Amber Slug's globs).")]
        public float sapPuddle;
        [Tooltip("The parry can't block it (dodge it): Nest Mother's feathers and red orbs.")]
        public bool unblockable;
        [Tooltip("> 0: a hit darkens your view to a small circle for this many seconds (Old Brock's dirt). Parry blocks it.")]
        public float blindSeconds;

        public static ProjectileSettings AcornBomb => new()
        {
            damage = 1, knockback = 10f, speed = 1f, gravity = 18f, lifetime = 4f, radius = 0.3f,
            explodeRadius = 1.3f, pogoable = true, color = new Color(0.55f, 0.35f, 0.15f),
        };

        /// <summary>Termite Soldier bolt: straight, fast-ish, unparryable, can be slashed apart.</summary>
        public static ProjectileSettings Bolt => new()
        {
            damage = 1, knockback = 7f, speed = 9f, gravity = 0f, lifetime = 3f, radius = 0.25f,
            health = 1, color = new Color(0.95f, 0.85f, 0.35f),
        };

        public static ProjectileSettings Spore => new()
        {
            damage = 1, knockback = 6f, speed = 1.4f, gravity = 0f, lifetime = 4.5f, radius = 0.35f,
            homing = 35f, health = 1, color = new Color(0.75f, 0.45f, 0.85f, 0.85f),
        };

        /// <summary>Quill Brute quills: short, fast arcs. Unparryable, can be slashed apart.</summary>
        public static ProjectileSettings Quill => new()
        {
            damage = 1, knockback = 8f, speed = 10f, gravity = 16f, lifetime = 0.9f, radius = 0.18f,
            health = 1, color = new Color(0.9f, 0.85f, 0.7f),
        };

        /// <summary>Weaver Spider web: no damage, slows you (dash to break free). Misses leave a web patch on the floor.</summary>
        public static ProjectileSettings Web => new()
        {
            damage = 0, knockback = 0f, speed = 8.5f, gravity = 3f, lifetime = 2.2f, radius = 0.35f,
            health = 1, webSeconds = 1.6f, webPatch = true, color = new Color(0.92f, 0.92f, 1f, 0.9f),
        };

        /// <summary>Amber Slug sap glob: a lobbed arc, slashable; where it lands it leaves a sap puddle (5 s).</summary>
        public static ProjectileSettings SapGlob => new()
        {
            damage = 1, knockback = 7f, speed = 8f, gravity = 14f, lifetime = 3f, radius = 0.3f,
            health = 1, sapPuddle = 3f, color = new Color(0.95f, 0.6f, 0.15f),
        };

        /// <summary>Nest Mother feather: fast and straight, can't be parried or slashed. Weave through the gaps.</summary>
        public static ProjectileSettings Feather => new()
        {
            damage = 1, knockback = 8f, speed = 11f, gravity = 0f, lifetime = 6f, radius = 0.2f, length = 2.6f, unblockable = true,
            color = new Color(0.82f, 0.74f, 0.62f),
        };

        /// <summary>Old Brock's thrown dirt (Roots boss, phase 2): a lobbed clod, no damage; a hit blinds you for a few
        /// seconds (your view shrinks to a circle). The parry blocks it.</summary>
        public static ProjectileSettings DirtClod => new()
        {
            damage = 0, knockback = 0f, speed = 11f, gravity = 12f, lifetime = 3f, radius = 0.45f, blindSeconds = 3f,
            color = new Color(0.45f, 0.31f, 0.19f),
        };

        /// <summary>Nest Mother yellow orb: slow and homing. Parry it and it flies back at her (3× your slash, staggers her).</summary>
        public static ProjectileSettings YellowOrb => new()
        {
            damage = 1, knockback = 8f, speed = 4.2f, gravity = 0f, lifetime = 6.5f, radius = 0.42f, homing = 75f,
            parryable = true, reflectScale = 3f, color = new Color(1f, 0.88f, 0.3f),
        };

        /// <summary>Nest Mother red orb: slow and homing, can't be parried. Pogo off it, or jump off it in the air, to pop it.</summary>
        public static ProjectileSettings RedOrb => new()
        {
            damage = 1, knockback = 8f, speed = 3.6f, gravity = 0f, lifetime = 6.5f, radius = 0.36f, homing = 65f,
            pogoable = true, jumpOff = true, unblockable = true, color = new Color(1f, 0.25f, 0.2f),
        };
    }

    /// <summary>
    /// Enemy projectile (acorn bombs, spores, feathers, orbs). Kinematic, moved manually so it can detect the ground
    /// (the EnemyAttack layer doesn't physically collide with Ground). The parry blocks it (pops it) unless it's
    /// <see cref="ProjectileSettings.unblockable"/>; it flies back with Mirror Shell or <see cref="ProjectileSettings.parryable"/>.
    /// Slashing it apart needs Arrow Cutter (Dec 2).
    /// </summary>
    public class EnemyProjectile : MonoBehaviour
    {
        private ProjectileSettings s;
        private Rigidbody2D rb;
        private Vector2 velocity;
        private float age;
        private bool done;
        private Transform target;
        private SpriteRenderer visual;
        private float flashUntil;
        private static int groundMask = -1, playerMask = -1, enemyMask = -1;
        private bool reflected;       // Mirror Shell: parried back, now it hurts enemies
        private int reflectDamage;
        private int bouncesLeft;      // Rubber Band: a parried shot bounces off walls
        private static readonly Collider2D[] enemyHits = new Collider2D[8];
        private GameObject shooter;
        /// <summary>The shooter's name (run log: who hit you).</summary>
        public string FiredBy { get; private set; }
        private float visualBase;
        private Rect arena;
        private bool hasArena;

        /// <summary>
        /// Nov 30 (trying it): enemy shots pass through every solid (platforms, ledges, walls inside the room) and only
        /// stop at the room's outer walls. Outside a room (no nav area) they hit the ground as before.
        /// </summary>
        public const bool PassThroughSolids = true;

        /// <summary>The open inside of the room around a point (its outer walls trimmed off), if there is one.</summary>
        public static bool ArenaAt(Vector2 p, out Rect inner)
        {
            inner = default;
            NavArea a = NavArea.Find(p);
            if (a == null) return false;
            Rect b = a.Bounds;
            float w = DoorGeometry.Wall;
            inner = new Rect(b.xMin + w, b.yMin + w, b.width - 2f * w, b.height - 2f * w);
            return inner.width > 0f && inner.height > 0f;
        }

        /// <summary>It was parried back and now flies at enemies (bosses check this to stagger).</summary>
        public bool Reflected => reflected;

        /// <summary>Mirror Shell sends parried shots back at this much of your slash damage.</summary>
        public const float ReflectDamage = 2f;

        /// <param name="from">Who fired it: a parried shot flies back at them (else at the nearest enemy).</param>
        /// <param name="by">Who fired it, for the run log only (when <paramref name="from"/> isn't passed).</param>
        public static EnemyProjectile Spawn(Vector2 position, Vector2 direction, ProjectileSettings settings, GameObject from = null,
                                            string by = null)
        {
            if (groundMask < 0) groundMask = LayerMask.GetMask("Ground");
            if (playerMask < 0) playerMask = LayerMask.GetMask("Player");

            var go = new GameObject("EnemyProjectile");
            int attackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (attackLayer >= 0) go.layer = attackLayer;
            go.transform.position = position;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = settings.radius;

            var vis = new GameObject("Visual");
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = Vector3.one * settings.radius * 2.4f;
            if (settings.length > 0f) vis.transform.localScale = new Vector3(settings.radius * 2.4f * settings.length, settings.radius * 2.4f, 1f);
            var sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.color = settings.color;
            sr.sortingOrder = 12;

            var p = go.AddComponent<EnemyProjectile>();
            p.s = settings;
            p.hasArena = PassThroughSolids && ArenaAt(position, out p.arena);
            p.rb = rb;
            p.visual = sr;
            p.shooter = from;
            p.FiredBy = from ? from.name : by;
            p.visualBase = settings.radius * 2.4f;
            p.velocity = direction.sqrMagnitude > 0f ? direction.normalized * settings.speed : Vector2.zero;
            var player = FindAnyObjectByType<PlayerController>();
            if (player) p.target = player.transform;

            if (settings.health > 0)
            {
                var h = go.AddComponent<Health>(); // team defaults to Enemy, so the player's slash hits it
                h.SetMax(settings.health, fill: true);
                // Dec 2: slashing shots apart is an item now (Arrow Cutter), not the base kit
                var cutter = player ? player.GetComponent<PlayerStats>() : null;
                h.DamageFilters.Add(_ => !(cutter && cutter.Get(StatType.SlashProjectiles) > 0f));
                h.Died += _ => p.Pop();
                h.Damaged += _ => p.flashUntil = Time.time + 0.06f;
            }
            if (settings.pogoable)
                go.AddComponent<Pogoable>().Pogoed += p.Pop;
            if (settings.jumpOff)
            {
                var orb = go.AddComponent<PogoOrb>();
                orb.Reach = 0.75f; // generous: jump just before it touches you
                orb.Used += p.Pop;
            }
            if (settings.parryable)
            {
                // a white rim: the game's "parry this" color
                var rim = new GameObject("Rim");
                rim.transform.SetParent(go.transform, false);
                rim.transform.localScale = Vector3.one * settings.radius * 2.9f;
                var rsr = rim.AddComponent<SpriteRenderer>();
                rsr.sprite = ProceduralSprites.Ring;
                rsr.color = new Color(1f, 1f, 0.9f, 0.9f);
                rsr.sortingOrder = 13;
            }
            p.PointVisual();
            return p;
        }

        private void FixedUpdate()
        {
            if (done) return;
            float dt = Time.fixedDeltaTime;
            age += dt;
            if (age >= s.lifetime) { Expire(); return; }
            if (age < s.delay) return; // hanging still before it flies (the warning)

            if (s.homing > 0f && target)
            {
                Vector2 to = (Vector2)target.position - rb.position;
                float speed = velocity.magnitude;
                Vector2 dir = Vector3.RotateTowards(velocity.normalized, to.normalized, s.homing * Mathf.Deg2Rad * dt, 0f);
                velocity = dir * speed;
            }
            velocity.y -= s.gravity * dt;

            if (reflected && HitEnemy(rb.position)) return;

            Vector2 next = rb.position + velocity * dt;
            Vector2 edgeNormal = Vector2.zero;
            bool hit = hasArena ? OutsideArena(next, s.radius * 0.8f, out edgeNormal)
                                : Physics2D.OverlapCircle(next, s.radius * 0.8f, groundMask);
            if (hit)
            {
                if (reflected && bouncesLeft > 0) { BounceOffWall(dt, edgeNormal); return; }
                if (s.webPatch) WebPatch.TrySpawn(rb.position, velocity);
                if (s.sapPuddle > 0f) GooPatch.Lay(rb.position, s.sapPuddle, 5f, GooPatch.Sap);
                Expire();
                return;
            }
            rb.MovePosition(next);
        }

        /// <summary>Past the room's outer walls; <paramref name="normal"/> points back into the room.</summary>
        private bool OutsideArena(Vector2 p, float r, out Vector2 normal)
        {
            normal = Vector2.zero;
            if (p.x - r < arena.xMin) normal.x = 1f;
            else if (p.x + r > arena.xMax) normal.x = -1f;
            if (p.y - r < arena.yMin) normal.y = 1f;
            else if (p.y + r > arena.yMax) normal.y = -1f;
            if (normal == Vector2.zero) return false;
            normal.Normalize();
            return true;
        }

        private void Update()
        {
            if (!visual) return;
            bool waiting = age < s.delay && Mathf.Repeat(Time.time * 12f, 1f) > 0.5f;
            visual.color = Time.time < flashUntil || waiting ? Color.white : s.color;
            PointVisual();
        }

        /// <summary>Long projectiles (feathers) point where they fly.</summary>
        private void PointVisual()
        {
            if (s.length <= 0f || !visual || velocity.sqrMagnitude < 0.0001f) return;
            visual.transform.right = velocity.normalized;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (done) return;
            var h = other.GetComponentInParent<Health>();
            if (reflected || h == null || !h.CanBeHurtBy(Team.Enemy)) return; // only the player (until it's sent back)
            // the parry blocks it (Dec 2: base kit); with Mirror Shell it flies back at whoever threw it (bombs and webs too)
            if (!s.unblockable && h.TryGetComponent(out PlayerCombat pc) && pc.TryParryProjectile(rb.position, gameObject, s.parryable, out bool reflect))
            {
                if (!reflect) { Pop(); return; }
                float scale = s.reflectScale > 0f ? s.reflectScale : ReflectDamage;
                Reflect(Mathf.Max(1, Mathf.RoundToInt(pc.SlashDamage * scale)));
                return;
            }
            if (s.explodeRadius > 0f) { Explode(); return; }
            if (s.webSeconds > 0f && !h.IsInvulnerable) PlayerWebbed.Apply(h.gameObject, s.webSeconds);
            if (s.blindSeconds > 0f && !h.IsInvulnerable) PlayerBlinded.Apply(h.gameObject, s.blindSeconds);
            if (s.damage > 0) Hurt(h);
            Finish(new Color(s.color.r, s.color.g, s.color.b, 0.8f), 0.6f);
        }

        /// <summary>Lifetime ran out or hit the ground.</summary>
        private void Expire()
        {
            if (s.explodeRadius > 0f) Explode();
            else Finish(new Color(s.color.r, s.color.g, s.color.b, 0.5f), 0.4f);
        }

        private void Explode()
        {
            if (EnemyBase.IsOnScreen(rb.position)) Sfx.Play("explode");
            if (reflected)
            {
                // sent back: the blast hurts enemies instead
                int n = Physics2D.OverlapCircleNonAlloc(rb.position, s.explodeRadius, enemyHits, enemyMask);
                for (int i = 0; i < n; i++) HurtEnemy(enemyHits[i]);
                FxSprite.Ring(rb.position, s.explodeRadius, new Color(0.6f, 0.95f, 1f, 0.9f), 0.25f);
                Finish(new Color(0.7f, 0.95f, 1f, 0.7f), s.explodeRadius * 2f);
                return;
            }
            foreach (var c in Physics2D.OverlapCircleAll(rb.position, s.explodeRadius, playerMask))
            {
                var h = c.GetComponentInParent<Health>();
                if (!h || !h.CanBeHurtBy(Team.Enemy)) continue;
                if (!s.unblockable && h.TryGetComponent(out PlayerCombat pc) && pc.TryParryProjectile(rb.position, gameObject, false, out _))
                    continue; // parried the blast
                Hurt(h);
            }
            FxSprite.Ring(rb.position, s.explodeRadius, new Color(1f, 0.6f, 0.2f, 0.9f), 0.25f);
            Finish(new Color(1f, 0.7f, 0.3f, 0.7f), s.explodeRadius * 2f);
        }

        /// <summary>
        /// Mirror Shell: turn around toward the nearest enemy (its shooter, usually) and home in on it, faster, with no
        /// gravity. It now hurts enemies (<see cref="ReflectDamage"/> × your slash) and ignores you.
        /// </summary>
        private void Reflect(int damage)
        {
            if (enemyMask < 0) enemyMask = LayerMask.GetMask("Enemy");
            reflected = true;
            reflectDamage = damage;
            bouncesLeft = RubberBandEffect.Bounces;
            age = 0f;
            s.gravity = 0f;
            s.webSeconds = 0f;
            s.blindSeconds = 0f;
            s.webPatch = false;
            s.color = new Color(0.65f, 0.95f, 1f);
            s.delay = 0f;
            s.jumpOff = false;
            if (TryGetComponent(out PogoOrb orb)) Destroy(orb);
            if (TryGetComponent(out Pogoable pogo)) Destroy(pogo);
            target = null;
            float best = 16f;
            // back at whoever threw it, if it's still alive
            if (shooter && shooter.TryGetComponent(out EnemyBase from) && !from.IsDead) { target = from.transform; best = 0f; }
            if (target == null) foreach (var e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (e == null || e.IsDead) continue;
                float d = Vector2.Distance(e.transform.position, rb.position);
                if (d < best) { best = d; target = e.transform; }
            }
            float speed = Mathf.Max(velocity.magnitude, 10f) * 1.4f;
            Vector2 dir = target ? ((Vector2)target.position - rb.position).normalized : -velocity.normalized;
            velocity = dir * speed;
            s.homing = target ? 360f : 0f;
            Sfx.Play("parry", 0.6f, 0.05f, 1.4f);
            FxSprite.Ring(rb.position, 0.9f, new Color(0.7f, 0.95f, 1f, 0.9f), 0.2f);
        }

        /// <summary>Rubber Band: a parried shot bounces off the wall, harder each time.</summary>
        private void BounceOffWall(float dt, Vector2 edgeNormal)
        {
            bouncesLeft--;
            Vector2 dir = velocity.sqrMagnitude > 0.0001f ? velocity.normalized : Vector2.up;
            Vector2 n;
            if (edgeNormal != Vector2.zero) n = edgeNormal; // the room's outer wall
            else
            {
                RaycastHit2D wall = Physics2D.CircleCast(rb.position, s.radius * 0.8f, dir, velocity.magnitude * dt + 0.2f, groundMask);
                n = wall && wall.normal.sqrMagnitude > 0.01f ? wall.normal : -dir;
            }
            velocity = Vector2.Reflect(velocity, n);
            if (Vector2.Dot(velocity, n) < 0.1f) velocity = n * velocity.magnitude; // started inside the wall: push out
            reflectDamage = Mathf.Max(reflectDamage + 1, Mathf.RoundToInt(reflectDamage * (1f + RubberBandEffect.DamagePerBounce)));
            age = 0f;
            // home in on the nearest enemy again after the bounce
            target = null;
            float best = 16f;
            foreach (var e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (e == null || e.IsDead) continue;
                float d = Vector2.Distance(e.transform.position, rb.position);
                if (d < best) { best = d; target = e.transform; }
            }
            FxSprite.Ring(rb.position, 0.6f, new Color(0.7f, 0.95f, 1f, 0.9f), 0.12f);
            Sfx.Play("bonk", 0.4f, 0.1f, 1.5f);
        }

        private bool HitEnemy(Vector2 at)
        {
            int n = Physics2D.OverlapCircleNonAlloc(at, s.radius + 0.2f, enemyHits, enemyMask);
            for (int i = 0; i < n; i++)
            {
                if (enemyHits[i] == null || enemyHits[i].GetComponentInParent<EnemyBase>() == null) continue;
                if (s.explodeRadius > 0f) { Explode(); return true; }
                HurtEnemy(enemyHits[i]);
                Finish(new Color(0.7f, 0.95f, 1f, 0.8f), 0.8f);
                return true;
            }
            return false;
        }

        private void HurtEnemy(Collider2D c)
        {
            var h = c ? c.GetComponentInParent<Health>() : null;
            if (h == null || !h.CanBeHurtBy(Team.Player) || c.GetComponentInParent<EnemyBase>() == null) return;
            h.TakeDamage(new DamageInfo
            {
                Amount = reflectDamage, SourcePosition = rb.position, Knockback = 6f,
                Parryable = false, SourceTeam = Team.Player, Source = gameObject,
            });
        }

        /// <summary>Destroyed by the player (slashed or pogoed), or broken by its shooter: no damage.</summary>
        public void Pop()
        {
            if (done) return;
            Sfx.Play("projectile_pop");
            Finish(new Color(1f, 1f, 1f, 0.7f), s.radius * 3f);
        }

        private void Hurt(Health h) => h.TakeDamage(new DamageInfo
        {
            Amount = s.damage,
            SourcePosition = rb.position,
            Knockback = s.knockback,
            Parryable = false,
            SourceTeam = Team.Enemy,
            Source = gameObject,
        });

        private void Finish(Color puffColor, float puffSize)
        {
            done = true;
            FxSprite.Spawn(ProceduralSprites.SoftCircle, rb.position, Vector2.one * puffSize * 0.5f,
                Vector2.one * puffSize, puffColor, 0.2f);
            Destroy(gameObject);
        }
    }
}
