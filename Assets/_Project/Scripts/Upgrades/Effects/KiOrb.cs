using UnityEngine;

namespace Raccooninja
{
    /// <summary>A Ki pickup: pops up, then homes in on the player.</summary>
    public class KiOrb : MonoBehaviour
    {
        private EffectContext ctx;
        private float ki, born;
        private Vector2 velocity;

        public static void Spawn(Vector2 position, EffectContext ctx, float ki)
        {
            var go = new GameObject("KiOrb");
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.color = new Color(0.45f, 0.85f, 1f, 0.95f);
            sr.sortingOrder = 15;
            go.transform.localScale = Vector3.one * 0.6f;
            var orb = go.AddComponent<KiOrb>();
            orb.ctx = ctx;
            orb.ki = ki;
            orb.born = Time.time;
            orb.velocity = new Vector2(Random.Range(-2f, 2f), 5f);
        }

        private void Update()
        {
            if (ctx == null || ctx.Combat == null) { Destroy(gameObject); return; }
            Vector2 pos = transform.position;
            Vector2 to = ctx.Position - pos;
            if (Time.time - born < 0.35f) velocity = Vector2.MoveTowards(velocity, Vector2.zero, 12f * Time.deltaTime);
            else velocity = Vector2.MoveTowards(velocity, to.normalized * 18f, 60f * Time.deltaTime);
            transform.position = pos + velocity * Time.deltaTime;
            transform.localScale = Vector3.one * (0.55f + 0.1f * Mathf.Sin(Time.time * 20f));
            if (to.sqrMagnitude < 0.5f && Time.time - born > 0.2f)
            {
                ctx.Combat.AddKi(ki);
                Sfx.Play("ki_orb", 0.7f);
                FxSprite.Ring(ctx.Position, 0.8f, new Color(0.45f, 0.85f, 1f, 0.9f), 0.15f);
                Destroy(gameObject);
            }
        }
    }
}
