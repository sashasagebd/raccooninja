using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A Trash Token, the meta currency (GameDesign §3/§6): bosses burst a few of them when they die. They pop out, then
    /// fly to you on their own (so none are lost in a boss room), and go straight into the save file: they're yours
    /// whether the run ends in a win or a fall. Spent at the workbench (Tinker Squirrel).
    /// </summary>
    public class TrashTokenPickup : MonoBehaviour
    {
        private Vector2 velocity;
        private float bornAt;
        private Transform target;
        private SpriteRenderer face;

        /// <summary>A burst of <paramref name="count"/> tokens (worth 1 each) from <paramref name="at"/>.</summary>
        public static void Burst(Vector2 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Trash Token");
                go.transform.position = at;
                var p = go.AddComponent<TrashTokenPickup>();
                float angle = Mathf.Lerp(60f, 120f, count > 1 ? i / (float)(count - 1) : 0.5f) * Mathf.Deg2Rad;
                p.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(6f, 8f);
                p.bornAt = Time.time + i * 0.04f;
                p.Build();
            }
        }

        private void Build()
        {
            // a squashed tin token: a dark rim around a teal face
            var rim = Part("Rim", new Vector2(0.55f, 0.55f), new Color(0.22f, 0.3f, 0.3f), 7);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            face = Part("Face", new Vector2(0.38f, 0.38f), new Color(0.55f, 0.82f, 0.74f), 8);
            face.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var player = FindAnyObjectByType<PlayerController>();
            target = player ? player.transform : null;
        }

        private SpriteRenderer Part(string name, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            Vector2 unit = ProceduralSprites.Square.bounds.size;
            go.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.Square;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private void Update()
        {
            float age = Time.time - bornAt;
            if (face) face.color = Color.Lerp(new Color(0.55f, 0.82f, 0.74f), new Color(0.85f, 1f, 0.95f), 0.5f + 0.5f * Mathf.Sin(Time.time * 9f));
            if (age < 0.7f || target == null)
            {
                // pop out, slow down
                velocity += Vector2.down * 14f * Time.deltaTime;
                velocity *= Mathf.Exp(-2.5f * Time.deltaTime);
                transform.position += (Vector3)(velocity * Time.deltaTime);
                if (target == null && age > 4f) Collect();
                return;
            }
            // then home in, faster and faster
            Vector3 to = target.position + Vector3.up * 0.6f;
            float speed = 8f + (age - 0.7f) * 30f;
            transform.position = Vector3.MoveTowards(transform.position, to, speed * Time.deltaTime);
            if (Vector2.Distance(transform.position, to) < 0.35f) Collect();
        }

        private void Collect()
        {
            if (RunManager.Instance) RunManager.Instance.AddTrashTokens(1);
            Sfx.Play("ki_orb", 0.7f, 0.1f);
            FxSprite.Ring(transform.position, 0.7f, new Color(0.6f, 1f, 0.85f, 0.9f), 0.18f);
            Destroy(gameObject);
        }
    }
}
