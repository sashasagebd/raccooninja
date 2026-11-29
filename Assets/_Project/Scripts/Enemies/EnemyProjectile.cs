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
        [Tooltip("> 0: the player can slash it apart (this many hits).")]
        public int health;
        [Tooltip("The player can pogo off it with a down-slash, which pops it harmlessly.")]
        public bool pogoable;
        [Tooltip("> 0: sticks to the player, slowing them for this many seconds (Weaver Spider web). Dashing breaks free.")]
        public float webSeconds;
        [Tooltip("Landing on a floor leaves a sticky web patch (slashable).")]
        public bool webPatch;
        public Color color;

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
    }

    /// <summary>
    /// Enemy projectile (acorn bombs, spores). Kinematic, moved manually so it can detect the ground
    /// (the EnemyAttack layer doesn't physically collide with Ground). Always unparryable for now.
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
        private static int groundMask = -1, playerMask = -1;

        public static EnemyProjectile Spawn(Vector2 position, Vector2 direction, ProjectileSettings settings)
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
            var sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.color = settings.color;
            sr.sortingOrder = 12;

            var p = go.AddComponent<EnemyProjectile>();
            p.s = settings;
            p.rb = rb;
            p.visual = sr;
            p.velocity = direction.sqrMagnitude > 0f ? direction.normalized * settings.speed : Vector2.zero;
            var player = FindAnyObjectByType<PlayerController>();
            if (player) p.target = player.transform;

            if (settings.health > 0)
            {
                var h = go.AddComponent<Health>(); // team defaults to Enemy, so the player's slash hits it
                h.SetMax(settings.health, fill: true);
                h.Died += _ => p.Pop();
                h.Damaged += _ => p.flashUntil = Time.time + 0.06f;
            }
            if (settings.pogoable)
                go.AddComponent<Pogoable>().Pogoed += p.Pop;
            return p;
        }

        private void FixedUpdate()
        {
            if (done) return;
            float dt = Time.fixedDeltaTime;
            age += dt;
            if (age >= s.lifetime) { Expire(); return; }

            if (s.homing > 0f && target)
            {
                Vector2 to = (Vector2)target.position - rb.position;
                float speed = velocity.magnitude;
                Vector2 dir = Vector3.RotateTowards(velocity.normalized, to.normalized, s.homing * Mathf.Deg2Rad * dt, 0f);
                velocity = dir * speed;
            }
            velocity.y -= s.gravity * dt;

            Vector2 next = rb.position + velocity * dt;
            if (Physics2D.OverlapCircle(next, s.radius * 0.8f, groundMask))
            {
                if (s.webPatch) WebPatch.TrySpawn(rb.position, velocity);
                Expire();
                return;
            }
            rb.MovePosition(next);
        }

        private void Update()
        {
            if (visual) visual.color = Time.time < flashUntil ? Color.white : s.color;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (done) return;
            var h = other.GetComponentInParent<Health>();
            if (h == null || !h.CanBeHurtBy(Team.Enemy)) return; // only the player
            if (s.explodeRadius > 0f) { Explode(); return; }
            if (s.webSeconds > 0f && !h.IsInvulnerable) PlayerWebbed.Apply(h.gameObject, s.webSeconds);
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
            foreach (var c in Physics2D.OverlapCircleAll(rb.position, s.explodeRadius, playerMask))
            {
                var h = c.GetComponentInParent<Health>();
                if (h && h.CanBeHurtBy(Team.Enemy)) Hurt(h);
            }
            FxSprite.Ring(rb.position, s.explodeRadius, new Color(1f, 0.6f, 0.2f, 0.9f), 0.25f);
            Finish(new Color(1f, 0.7f, 0.3f, 0.7f), s.explodeRadius * 2f);
        }

        /// <summary>Destroyed by the player (slashed or pogoed): no damage.</summary>
        private void Pop()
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
