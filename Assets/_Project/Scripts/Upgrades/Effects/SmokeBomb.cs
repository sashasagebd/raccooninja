using UnityEngine;

namespace Raccooninja
{
    /// <summary>The thrown bomb: a small dark ball on an arc that bursts on the first thing it touches.</summary>
    public class SmokeBomb : MonoBehaviour
    {
        private Vector2 velocity;
        private SmokeBombEffect effect;
        private EffectContext ctx;
        private float born;

        public static void Throw(Vector2 from, Vector2 velocity, SmokeBombEffect effect, EffectContext ctx)
        {
            var go = new GameObject("SmokeBomb");
            go.transform.position = from;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.color = new Color(0.22f, 0.2f, 0.26f);
            sr.sortingOrder = 14;
            go.transform.localScale = Vector3.one * 0.45f;
            var fuse = new GameObject("Fuse").AddComponent<SpriteRenderer>();
            fuse.transform.SetParent(go.transform, false);
            fuse.transform.localPosition = new Vector3(0.25f, 0.35f, 0f);
            fuse.transform.localScale = Vector3.one * 0.5f;
            fuse.sprite = ProceduralSprites.SoftCircle;
            fuse.color = new Color(1f, 0.75f, 0.3f);
            fuse.sortingOrder = 15;
            var b = go.AddComponent<SmokeBomb>();
            b.velocity = velocity;
            b.effect = effect;
            b.ctx = ctx;
            b.born = Time.time;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            velocity.y -= 25f * dt;
            Vector2 p = transform.position;
            Vector2 step = velocity * dt;
            transform.Rotate(0f, 0f, -540f * dt * Mathf.Sign(velocity.x));
            bool hitGround = Physics2D.Raycast(p, step.normalized, step.magnitude + 0.2f, LayerMask.GetMask("Ground"));
            bool hitEnemy = Physics2D.OverlapCircle(p, 0.35f, LayerMask.GetMask("Enemy"));
            if (hitGround || hitEnemy || Time.time - born > 1.6f) { Burst(p); return; }
            transform.position = p + step;
            if (Random.value < 0.5f) // fuse sparks
                FxSprite.Spawn(ProceduralSprites.SoftCircle, p, Vector2.one * 0.12f, Vector2.one * 0.02f, new Color(1f, 0.7f, 0.3f, 0.9f), 0.2f);
        }

        private void Burst(Vector2 at)
        {
            SmokeScreen.Create(at, effect, ctx);
            Destroy(gameObject);
        }
    }
}
