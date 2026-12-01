using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Trigger that damages the player. Use one for contact damage (always on, unparryable)
    /// and one per attack (enabled only during active frames, usually parryable).
    /// Put it on the EnemyAttack layer.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class EnemyHitbox : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockback = 10f;
        [SerializeField] private bool parryable = true;
        [SerializeField] private Team team = Team.Enemy;

        public bool Parryable { get => parryable; set => parryable = value; }
        public int Damage { get => damage; set => damage = value; }
        public float Knockback { get => knockback; set => knockback = value; }

        private IParryable owner;
        private Collider2D col;
        private SpriteRenderer visual; // optional: shows the attack while it's live (greybox)

        private void Awake() => Init();

        private void Init()
        {
            if (col != null) return;
            col = GetComponent<Collider2D>();
            col.isTrigger = true;
            owner = GetComponentInParent<IParryable>();
            visual = GetComponent<SpriteRenderer>();
            // The greybox rectangle is only for enemies without pixel art; with art the animation shows the attack.
            if (visual != null && OwnerHasArt())
            {
                visual.enabled = false;
                visual = null;
            }
        }

        /// <summary>True if the enemy this hitbox belongs to has pixel art (an "Art" child or an Animator).</summary>
        private bool OwnerHasArt()
        {
            var enemy = GetComponentInParent<EnemyBase>();
            Transform root = enemy != null ? enemy.transform : transform.root;
            return root.Find("Art") != null || root.GetComponentInChildren<Animator>(true) != null;
        }

        public void SetActive(bool active)
        {
            Init();
            col.enabled = active;
            if (visual) visual.enabled = active;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            var target = other.GetComponentInParent<Health>();
            if (target == null || !target.CanBeHurtBy(team)) return;

            target.TakeDamage(new DamageInfo
            {
                Amount = damage,
                SourcePosition = transform.position,
                Knockback = knockback,
                Parryable = parryable,
                SourceTeam = team,
                Source = gameObject,
                ParryTarget = owner,
            });
        }
    }
}
