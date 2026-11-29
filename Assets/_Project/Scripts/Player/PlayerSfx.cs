using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Player sound effects, driven entirely by existing gameplay events (added automatically by PlayerController).
    /// </summary>
    public class PlayerSfx : MonoBehaviour
    {
        private PlayerController controller;
        private PlayerCombat combat;
        private Health health;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            combat = GetComponent<PlayerCombat>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            if (controller)
            {
                controller.Jumped += OnJumped;
                controller.Landed += OnLanded;
                controller.DashStarted += OnDash;
                controller.Mantled += OnMantle;
            }
            if (combat)
            {
                combat.AttackStarted += OnAttack;
                combat.HitLanded += OnHit;
                combat.Pogoed += OnPogo;
                combat.ParryStarted += OnParryStarted;
                combat.ParrySucceeded += OnParried;
                combat.FocusStarted += OnFocus;
                combat.FocusCompleted += OnFocusDone;
            }
            if (health)
            {
                health.Damaged += OnDamaged;
                health.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (controller)
            {
                controller.Jumped -= OnJumped;
                controller.Landed -= OnLanded;
                controller.DashStarted -= OnDash;
                controller.Mantled -= OnMantle;
            }
            if (combat)
            {
                combat.AttackStarted -= OnAttack;
                combat.HitLanded -= OnHit;
                combat.Pogoed -= OnPogo;
                combat.ParryStarted -= OnParryStarted;
                combat.ParrySucceeded -= OnParried;
                combat.FocusStarted -= OnFocus;
                combat.FocusCompleted -= OnFocusDone;
            }
            if (health)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
        }

        private void OnJumped(bool airJump) => Sfx.Play(airJump ? "air_jump" : "jump", 0.7f);

        private void OnLanded(float fallSpeed)
        {
            if (fallSpeed < 5f) return; // tiny hops stay quiet
            Sfx.Play("land", Mathf.InverseLerp(5f, 16f, fallSpeed) * 0.6f + 0.4f);
        }

        private void OnDash(int _) => Sfx.Play("dash");
        private void OnMantle() => Sfx.Play("land", 0.45f, 0.05f, 1.25f);
        private void OnAttack(AttackDirection _) => Sfx.Play("slash", 0.8f, 0.1f);
        private void OnHit(Health target) => Sfx.Play(target && target.IsDead ? "kill" : "hit");
        private void OnPogo(Vector2 _) => Sfx.Play("pogo");
        private void OnParryStarted() => Sfx.Play("parry_start", 0.6f);
        private void OnParried(DamageInfo _) => Sfx.Play("parry_success", 1f, 0.02f);
        private void OnFocus() => Sfx.Play("focus", 0.6f, 0f);
        private void OnFocusDone() => Sfx.Play("heal");
        private void OnDamaged(DamageInfo _) { if (health && !health.IsDead) Sfx.Play("hurt"); }
        private void OnDied(DamageInfo _) => Sfx.Play("death", 1f, 0f);
    }
}
