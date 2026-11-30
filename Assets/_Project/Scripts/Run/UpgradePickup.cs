using UnityEngine;

namespace Raccooninja
{
    /// <summary>Touch to collect an upgrade. If price > 0 it costs shinies (shop item).</summary>
    [RequireComponent(typeof(Collider2D))]
    public class UpgradePickup : MonoBehaviour
    {
        [SerializeField] private Upgrade upgrade;
        [SerializeField] private int price;
        [SerializeField] private SpriteRenderer visual;

        public Upgrade Upgrade => upgrade;
        public int Price => price;

        private float startY;
        private float nextDeniedMessage;
        /// <summary>Not collectable before this time (so a dropped item isn't picked straight back up).</summary>
        public float ignoreUntil;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            startY = transform.position.y;
        }

        public void Setup(Upgrade u, int cost)
        {
            upgrade = u;
            price = cost;
            if (visual && u)
            {
                visual.color = u.color;
                if (u.icon)
                {
                    visual.sprite = u.icon;
                    visual.color = Color.white;                       // the icon has its own colors
                    visual.transform.localScale = Vector3.one * 1.25f; // 16 px icon → a bit over a tile
                }
            }
        }

        private void Update()
        {
            var p = transform.position;
            p.y = startY + Mathf.Sin(Time.time * 3f) * 0.15f;
            transform.position = p;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var stats = other.GetComponentInParent<PlayerStats>();
            if (stats == null || upgrade == null) return;
            if (Time.time < ignoreUntil) return; // just dropped here (a swapped active item): walk off and back

            var run = RunManager.Instance;
            // shop items: one of each per run (you may have picked this one up elsewhere since the shop was stocked)
            if (price > 0 && stats.Count(upgrade) > 0)
            {
                if (Time.time > nextDeniedMessage)
                {
                    nextDeniedMessage = Time.time + 1f;
                    Sfx.Play("deny");
                    DebugHUD.Message($"You already have {upgrade.displayName}");
                }
                return;
            }
            if (price > 0)
            {
                if (run == null || !run.TrySpendShinies(price))
                {
                    if (Time.time > nextDeniedMessage)
                    {
                        nextDeniedMessage = Time.time + 1f;
                        Sfx.Play("deny");
                        DebugHUD.Message($"{upgrade.displayName} costs {price} shinies");
                    }
                    return;
                }
            }

            stats.Apply(upgrade);
            Sfx.Play(price > 0 ? "buy" : "pickup", 1f, 0f);
            DebugHUD.Message($"Got {upgrade.displayName}: {upgrade.description}");
            Destroy(gameObject);
        }
    }
}
