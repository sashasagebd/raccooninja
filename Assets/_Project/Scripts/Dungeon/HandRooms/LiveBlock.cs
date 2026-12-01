using UnityEngine;
using UnityEngine.Tilemaps;

namespace Raccooninja
{
    /// <summary>
    /// Base for baked tiles that change while you play (Crumbling Bark, Flip-Leaf, Thorn Bud; Dec 2026). The bake gives it
    /// its own copy of the tile art (<see cref="art"/>) and the painted cells; at runtime those painted tiles are cleared,
    /// so the block can shake, flip or vanish without the static tilemap showing through.
    /// </summary>
    public abstract class LiveBlock : MonoBehaviour
    {
        [Tooltip("This block's own art (a copy of the painted tiles).")]
        public SpriteRenderer art;
        [Tooltip("The tilemap the tiles were painted on, and their cells (cleared at runtime).")]
        public Tilemap paintedOn;
        public Vector3Int[] cells;
        [Tooltip("The area it occupies (room-local, set by the bake). Used to check the player isn't inside before it comes back.")]
        public Rect area;

        protected Vector3 artBasePos, artBaseScale;
        protected Color artBaseColor = Color.white;
        private static int playerMask = -1;

        protected virtual void Awake()
        {
            if (art)
            {
                artBasePos = art.transform.localPosition;
                artBaseScale = art.transform.localScale;
                artBaseColor = art.color;
            }
        }

        protected virtual void Start()
        {
            if (paintedOn && cells != null)
                foreach (var c in cells) paintedOn.SetTile(c, null);
        }

        /// <summary>The player's body overlaps this world-space box.</summary>
        protected static bool PlayerIn(Bounds b)
        {
            if (playerMask < 0) playerMask = LayerMask.GetMask("Player");
            return Physics2D.OverlapBox(b.center, b.size, 0f, playerMask) != null;
        }

        /// <summary>The block's area in world space (follows the room's position and mirroring).</summary>
        protected Bounds WorldArea
        {
            get
            {
                Transform room = transform.parent ? transform.parent : transform;
                Vector3 a = room.TransformPoint(area.min), b = room.TransformPoint(area.max);
                var bounds = new Bounds((a + b) * 0.5f, new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), 1f));
                return bounds;
            }
        }

        /// <summary>Jitter the art (a warning before it gives way).</summary>
        protected void Shake(float amount)
        {
            if (!art) return;
            art.transform.localPosition = artBasePos + new Vector3(Random.Range(-amount, amount), Random.Range(-amount, amount) * 0.5f, 0f);
        }

        protected void ResetArt()
        {
            if (!art) return;
            art.transform.localPosition = artBasePos;
            art.transform.localScale = artBaseScale;
            art.color = artBaseColor;
            art.enabled = true;
        }

        protected void Sound(string name, float volume = 1f, float pitch = 1f)
        {
            if (EnemyBase.IsOnScreen(transform.position)) Sfx.Play(name, volume, 0.08f, pitch);
        }

        protected void Dust(Color color, int count = 5)
        {
            if (!EnemyBase.IsOnScreen(transform.position)) return;
            Bounds b = WorldArea;
            for (int i = 0; i < count; i++)
            {
                Vector2 at = new(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y));
                FxSprite.Spawn(ProceduralSprites.SoftCircle, at, Vector2.one * 0.25f, Vector2.one * 0.7f, color, 0.35f);
            }
        }
    }
}
