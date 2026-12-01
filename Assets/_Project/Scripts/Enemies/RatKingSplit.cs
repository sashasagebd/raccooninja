using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// RAT KING (Nov 30, Roots): three rats with knotted tails fighting as one slow brute (a big Ronin Rat). At half health
    /// the knot snaps: it bursts into <see cref="count"/> small, fast King Rats that scatter and surround you, and the
    /// king leaves the fight (no shinies from the king itself; each small rat drops its own).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class RatKingSplit : MonoBehaviour
    {
        [SerializeField] private GameObject ratPrefab;
        [SerializeField] private int count = 3;
        [SerializeField] private float scatterSpeed = 7f;

        private Health health;
        private bool split;

        private void Awake() => health = GetComponent<Health>();
        private void OnEnable() { if (health) health.Damaged += OnDamaged; }
        private void OnDisable() { if (health) health.Damaged -= OnDamaged; }

        private void OnDamaged(DamageInfo info)
        {
            if (split || health.IsDead || health.Current > health.Max / 2) return;
            split = true;
            Split();
        }

        private void Split()
        {
            var self = GetComponent<EnemyBase>();
            Room room = GetComponentInParent<Room>();
            Vector2 at = TryGetComponent(out Collider2D c) ? (Vector2)c.bounds.center : (Vector2)transform.position;
            CameraShake.Add(0.3f);
            Sfx.Play("break", 0.8f, 0.05f, 0.8f);
            FxSprite.Ring(at, 2f, new Color(0.85f, 0.8f, 0.7f, 0.9f), 0.3f);
            for (int i = 0; i < 6; i++)
                FxSprite.Spawn(ProceduralSprites.SoftCircle, at + Random.insideUnitCircle * 0.8f, new Vector2(0.4f, 0.4f),
                               new Vector2(1.2f, 1.2f), new Color(0.6f, 0.55f, 0.5f, 0.8f), 0.4f);
            if (ratPrefab)
            {
                for (int i = 0; i < count; i++)
                {
                    float side = count == 1 ? 0f : Mathf.Lerp(-1f, 1f, i / (float)(count - 1));
                    var go = Instantiate(ratPrefab, at + new Vector2(side * 0.6f, 0.2f), Quaternion.identity, transform.parent);
                    if (go.TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = new Vector2(side * scatterSpeed, 5f);
                    if (go.TryGetComponent(out EnemyBase e)) e.AlertNow();
                    if (room) room.AddToFight(go); // before the king leaves, so the room doesn't count as cleared in between
                }
            }
            if (room) room.LeaveFight(gameObject);
            DebugHUD.Message("The Rat King splits!", 1.2f);
            Destroy(gameObject);
        }
    }
}
