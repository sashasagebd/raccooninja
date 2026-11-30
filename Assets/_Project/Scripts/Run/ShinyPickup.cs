using UnityEngine;

namespace Raccooninja
{
    /// <summary>A loose shiny (currency) to collect by touching it. Traversal and secret rooms place these.</summary>
    public class ShinyPickup : MonoBehaviour
    {
        private int value;
        private float baseY, phase;
        private SpriteRenderer sr;

        public static ShinyPickup Spawn(Vector2 position, Transform parent, int value)
        {
            var go = new GameObject("Shiny");
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            var p = go.AddComponent<ShinyPickup>();
            p.value = value;
            p.baseY = position.y;
            p.phase = Random.value * 6f;
            p.sr = go.AddComponent<SpriteRenderer>();
            p.sr.sprite = ProceduralSprites.SoftCircle;
            p.sr.sortingOrder = 6;
            go.transform.localScale = Vector3.one * (value >= 4 ? 0.75f : 0.55f);
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.6f;
            return p;
        }

        private static PlayerStats playerStats;

        private void Update()
        {
            float t = Time.time * 3f + phase;
            var pos = transform.position;
            // Firefly Jar: shinies within reach fly to you
            if (playerStats == null) playerStats = FindAnyObjectByType<PlayerStats>();
            float magnet = playerStats ? playerStats.Get(StatType.ShinyMagnet) : 0f;
            if (magnet > 0f)
            {
                Vector3 target = playerStats.transform.position + Vector3.up * 0.7f;
                if (Vector2.Distance(pos, target) < magnet)
                {
                    transform.position = Vector3.MoveTowards(pos, target, 12f * Time.deltaTime);
                    baseY = transform.position.y;
                    return;
                }
            }
            pos.y = baseY + Mathf.Sin(t) * 0.12f;
            transform.position = pos;
            if (sr) sr.color = Color.Lerp(new Color(1f, 0.8f, 0.25f), new Color(1f, 0.97f, 0.7f), 0.5f + 0.5f * Mathf.Sin(t * 2f));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            if (RunManager.Instance) RunManager.Instance.AddShinies(value);
            Sfx.Play("shiny", 0.7f, 0.08f);
            FxSprite.Ring(transform.position, 0.6f, new Color(1f, 0.85f, 0.3f, 0.9f), 0.15f);
            Destroy(gameObject);
        }
    }
}
