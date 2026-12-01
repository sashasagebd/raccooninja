using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// THORN BUD (made by baking Thorn Bud tiles, Dec 2026). A thorny bud in the air: it hurts to touch (a Hazard), but you
    /// can always pogo off it. Each pogo knocks a petal off; after <see cref="petals"/> it withers and grows back
    /// <see cref="regrowTime"/> later. Unlike a pogo orb, Jump doesn't bounce you off it: down-slash only.
    /// </summary>
    public class ThornBud : LiveBlock
    {
        public int petals = 3;
        public float regrowTime = 4f;
        [Tooltip("The hazard trigger (off while it's withered).")]
        public Collider2D hitBox;

        private int left;
        private float witheredAt = -1f, squashUntil;
        private static readonly Color PetalColor = new(0.9f, 0.35f, 0.45f, 0.8f);

        protected override void Awake()
        {
            base.Awake();
            left = petals;
            if (hitBox && hitBox.TryGetComponent(out Pogoable p)) p.Pogoed += OnPogoed;
        }

        private void OnPogoed()
        {
            if (left <= 0) return;
            left--;
            squashUntil = Time.time + 0.12f;
            Vector2 at = hitBox ? (Vector2)hitBox.bounds.center : (Vector2)transform.position;
            FxSprite.Spawn(ProceduralSprites.SoftCircle, at + Vector2.right * Random.Range(-0.3f, 0.3f), Vector2.one * 0.3f,
                           Vector2.one * 0.6f, PetalColor, 0.3f);
            if (left > 0) { Sound("pogo", 0.6f, 1.2f); return; }
            witheredAt = Time.time;
            if (hitBox) hitBox.enabled = false;
            Dust(new Color(0.45f, 0.3f, 0.25f, 0.7f), 4);
            Sound("bonk", 0.5f, 1.4f);
        }

        private void FixedUpdate()
        {
            if (left > 0 || witheredAt < 0f) return;
            if (Time.time - witheredAt >= regrowTime && !PlayerIn(WorldArea))
            {
                left = petals;
                witheredAt = -1f;
                if (hitBox) hitBox.enabled = true;
                ResetArt();
            }
        }

        private void Update()
        {
            if (!art) return;
            if (left <= 0)
            {
                // withered: a small dry husk that slowly swells back toward the end of the regrow time
                float t = Mathf.Clamp01((Time.time - witheredAt) / regrowTime);
                float s = Mathf.Lerp(0.3f, 0.6f, t * t);
                art.transform.localScale = artBaseScale * s;
                art.color = new Color(0.45f, 0.38f, 0.3f, artBaseColor.a);
                return;
            }
            // fewer petals: smaller and paler
            float size = Mathf.Lerp(0.7f, 1f, (left - 1f) / Mathf.Max(1f, petals - 1f));
            float squash = Time.time < squashUntil ? 1f - (squashUntil - Time.time) / 0.12f : 1f;
            art.transform.localScale = new Vector3(artBaseScale.x * size * (1f + 0.2f * (1f - squash)),
                                                   artBaseScale.y * size * (1f - 0.3f * (1f - squash)), artBaseScale.z);
            float pale = Mathf.Lerp(0.75f, 1f, (float)left / petals);
            art.color = new Color(artBaseColor.r, artBaseColor.g * pale, artBaseColor.b * pale, artBaseColor.a);
        }
    }
}
