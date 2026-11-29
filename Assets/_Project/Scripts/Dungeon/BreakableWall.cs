using System;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Turns a door blocker into a cracked wall that hides a secret room. Hints: a crack pattern, a slightly
    /// different tint, and bits of bark/leaves that crumble off it now and then. Slash it 3 times to break it.
    /// The blocker stays solid until then (the room's own door logic opens it via <c>onBroken</c>).
    /// </summary>
    public class BreakableWall : MonoBehaviour
    {
        private Action onBroken;
        private Health health;
        private Transform wall;
        private float nextCrumble;
        private bool broken;

        private Collider2D hitBox;

        /// <summary>Every unbroken secret wall (Lantern Moth looks for them).</summary>
        public static readonly System.Collections.Generic.List<BreakableWall> All = new();
        /// <summary>A secret wall broke, at this position (Raccoon's Rummage finds something in the rubble).</summary>
        public static event Action<Vector2> AnyBroken;
        private SpriteRenderer glow;
        private float revealUntil;

        public Vector2 Center => hitBox ? (Vector2)hitBox.bounds.center : (Vector2)transform.position;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        /// <summary>Glow for a moment (refreshed every frame something is revealing it).</summary>
        public void Reveal()
        {
            revealUntil = Time.time + 0.3f;
            if (glow || hitBox == null) return;
            var g = new GameObject("RevealGlow");
            g.transform.SetParent(transform, false);
            g.transform.position = hitBox.bounds.center;
            Vector3 ls = transform.lossyScale;
            g.transform.localScale = new Vector3(hitBox.bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(ls.x)),
                                                 hitBox.bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(ls.y)), 1f);
            glow = g.AddComponent<SpriteRenderer>();
            glow.sprite = ProceduralSprites.SoftCircle;
            glow.sortingOrder = 3;
            glow.color = new Color(1f, 0.85f, 0.45f, 0f);
        }

        public static BreakableWall Attach(GameObject blocker, Action onBroken)
        {
            Physics2D.SyncTransforms(); // the room was just placed
            // The hit target: a trigger on the EnemyAttack layer (what the slash hits), same size as the wall.
            var target = new GameObject("SecretWall");
            target.transform.SetParent(blocker.transform, false);
            int layer = LayerMask.NameToLayer("EnemyAttack");
            if (layer >= 0) target.layer = layer;
            var box = target.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            var src = blocker.GetComponent<BoxCollider2D>();
            box.size = (src ? src.size : Vector2.one) + Vector2.one * 0.2f;
            box.offset = src ? src.offset : Vector2.zero;

            var w = target.AddComponent<BreakableWall>();
            w.onBroken = onBroken;
            w.wall = blocker.transform;
            w.health = target.AddComponent<Health>();
            w.health.SetMax(25, fill: true); // 3 base slashes
            w.health.Damaged += _ => w.OnHit();
            w.health.Died += _ => w.Break();

            // Look: a touch lighter than other blockers, with cracks.
            if (blocker.GetComponent<SpriteRenderer>() is SpriteRenderer sr) sr.color = Color.Lerp(sr.color, new Color(0.8f, 0.7f, 0.55f), 0.35f);
            w.AddCracks(blocker.transform);
            w.hitBox = box;
            return w;
        }

        private void AddCracks(Transform parent)
        {
            // three thin dark slashes across the wall (placeholder crack art), placed in world space
            var col = parent.GetComponent<Collider2D>();
            Bounds wb = col ? col.bounds : new Bounds(parent.position, Vector3.one);
            var rnd = new System.Random(Mathf.RoundToInt(parent.position.x * 13f + parent.position.y * 7f));
            for (int i = 0; i < 3; i++)
            {
                var c = new GameObject("Crack");
                c.transform.SetParent(parent, true);
                c.transform.position = wb.center + new Vector3((float)(rnd.NextDouble() - 0.5) * wb.size.x * 0.5f,
                                                               (float)(rnd.NextDouble() - 0.5) * wb.size.y * 0.6f, 0f);
                c.transform.rotation = Quaternion.Euler(0, 0, (float)rnd.NextDouble() * 120f - 60f);
                Vector3 ls = parent.lossyScale;
                float len = Mathf.Min(wb.size.x, wb.size.y) * 0.7f;
                c.transform.localScale = new Vector3(0.12f / Mathf.Max(0.0001f, Mathf.Abs(ls.x)), len / Mathf.Max(0.0001f, Mathf.Abs(ls.y)), 1f);
                var sr = c.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.Square;
                sr.color = new Color(0.12f, 0.08f, 0.06f, 0.85f);
                sr.sortingOrder = 2;
            }
        }

        private void Update()
        {
            if (glow)
            {
                // warm lantern-light pulse while revealed, fading out after
                float target = Time.time < revealUntil ? 0.35f + 0.15f * Mathf.Sin(Time.time * 5f) : 0f;
                var c = glow.color;
                c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 1.5f);
                glow.color = c;
            }
            if (broken || Time.time < nextCrumble || !EnemyBase.IsOnScreen(transform.position)) return;
            nextCrumble = Time.time + UnityEngine.Random.Range(1.2f, 2.4f);
            if (hitBox == null) return;
            Bounds b = hitBox.bounds;
            var p = new Vector2(UnityEngine.Random.Range(b.min.x, b.max.x), b.max.y);
            FxSprite.Spawn(ProceduralSprites.SoftCircle, p, Vector2.one * 0.2f, Vector2.one * 0.08f,
                           new Color(0.7f, 0.55f, 0.35f, 0.9f), 0.8f);
        }

        private void OnHit()
        {
            if (broken) return;
            Sfx.Play("bonk", 0.6f, 0.1f, 1.3f);
            FxSprite.Ring(transform.position, 0.8f, new Color(0.8f, 0.65f, 0.45f, 0.8f), 0.12f);
            CameraShake.Add(0.05f);
        }

        private void Break()
        {
            if (broken) return;
            broken = true;
            Sfx.Play("break", 1f, 0f);
            CameraShake.Add(0.25f);
            Vector2 c = transform.position;
            for (int i = 0; i < 8; i++)
            {
                var p = c + UnityEngine.Random.insideUnitCircle * 1.2f;
                FxSprite.Spawn(ProceduralSprites.Square, p, Vector2.one * 0.3f, Vector2.one * 0.05f,
                               new Color(0.6f, 0.45f, 0.3f, 1f), 0.4f);
            }
            DebugHUD.Message("A hidden passage!", 2f);
            onBroken?.Invoke();
            AnyBroken?.Invoke(c);
            Destroy(gameObject);
        }
    }
}
