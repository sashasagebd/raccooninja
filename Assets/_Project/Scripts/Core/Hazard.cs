using UnityEngine;

namespace Raccooninja
{
    /// <summary>Static damaging trigger, e.g. spikes. Unparryable. Also pogoable.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hazard : Pogoable
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockback = 14f;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerStay2D(Collider2D other)
        {
            var health = other.GetComponentInParent<Health>();
            if (health == null || health.Team != Team.Player) return;
            health.TakeDamage(new DamageInfo
            {
                Amount = damage,
                SourcePosition = other.ClosestPoint(transform.position) + Vector2.down * 0.5f,
                Knockback = knockback,
                Parryable = false,
                SourceTeam = Team.Neutral,
                Source = gameObject,
            });
        }
    }
}
