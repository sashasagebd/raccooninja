using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// CAVE CRICKET (Nov 30, Roots): a big jumper. It crouches (red: the landing can't be parried), a shadow marks where
    /// it'll land (where you're standing), then it flings itself across the room in a tall arc. The landing stomp hits the
    /// floor out to <see cref="stompRange"/> either side; be in the air or away. After landing it's dazed (blue): the
    /// opening. In the air it's a great pogo target.
    /// </summary>
    public class EnemyCaveCricket : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Floor;
        public override int ThreatCost => 2;

        [SerializeField] private float detectRange = 11f;
        [SerializeField] private float crouchTell = 0.55f;
        [Tooltip("How far above the higher end of the jump its arc peaks.")]
        [SerializeField] private float arcHeight = 4f;
        [SerializeField] private float stompRange = 2.6f;
        [SerializeField] private float stompKnockback = 11f;
        [SerializeField] private float dazedTime = 0.9f;
        [SerializeField] private float jumpCooldown = 1.1f;
        [SerializeField] private Color crouchColor = new(1f, 0.15f, 0.15f);

        private enum State { Idle, Crouch, Air, Dazed }
        private State state = State.Idle;
        private float stateUntil, nextJumpAt, targetX, targetY;
        private GameObject shadowGo;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => IsAlerted;
        protected override bool ContactDamageActive => state != State.Dazed && base.ContactDamageActive;
        private float Gravity => -Physics2D.gravity.y * rb.gravityScale;

        protected override void OnDisable()
        {
            base.OnDisable();
            ClearShadow();
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Idle:
                    v.x = IsGrounded ? 0f : v.x;
                    PlayAnim("idle");
                    if (player && IsAlerted && IsGrounded && now >= nextJumpAt)
                    {
                        FacePlayer();
                        PickTarget();
                        state = State.Crouch;
                        stateUntil = now + crouchTell;
                        PlayAnim("crouch");
                        Sound("telegraph", 0.8f, 1.4f);
                        ShowShadow();
                    }
                    break;

                case State.Crouch:
                    v.x = 0f;
                    if (now >= stateUntil)
                    {
                        state = State.Air;
                        stateUntil = now + 0.15f; // don't count as landed the frame it takes off
                        PlayAnim("leap");
                        Sound("dash", 0.8f, 1.3f);
                        Face(targetX >= transform.position.x ? 1 : -1);
                        return Leap();
                    }
                    break;

                case State.Air:
                    if (now >= stateUntil && IsGrounded && v.y <= 0.05f)
                    {
                        Stomp();
                        ClearShadow();
                        state = State.Dazed;
                        stateUntil = now + dazedTime;
                        PlayAnim("dazed");
                        v.x = 0f;
                    }
                    break;

                case State.Dazed:
                    v.x = 0f;
                    if (now >= stateUntil) { state = State.Idle; nextJumpAt = now + jumpCooldown; }
                    break;
            }
            return v;
        }

        /// <summary>Where you're standing (the floor under you), kept inside the room.</summary>
        private void PickTarget()
        {
            Vector2 feet = PlayerFeet;
            targetX = feet.x;
            if (EnemyProjectile.ArenaAt(transform.position, out Rect r)) targetX = Mathf.Clamp(targetX, r.xMin + BodyHalf.x, r.xMax - BodyHalf.x);
            var hit = Physics2D.Raycast(new Vector2(targetX, feet.y + 0.5f), Vector2.down, 20f, groundMask);
            targetY = hit ? hit.point.y : feet.y;
        }

        /// <summary>A ballistic arc from here to the target, peaking <see cref="arcHeight"/> above the higher end.</summary>
        private Vector2 Leap()
        {
            float g = Gravity;
            float y0 = Feet.y;
            float apex = Mathf.Max(y0, targetY) + arcHeight;
            float up = Mathf.Sqrt(2f * g * (apex - y0));
            float t = up / g + Mathf.Sqrt(2f * (apex - targetY) / g);
            return new Vector2((targetX - transform.position.x) / Mathf.Max(0.2f, t), up);
        }

        /// <summary>Landing: a shockwave along the floor either side (unparryable; be in the air or away).</summary>
        private void Stomp()
        {
            Vector2 at = Feet;
            CameraShake.Add(0.25f);
            Sound("boss_slam", 0.6f, 1.5f);
            for (int side = -1; side <= 1; side += 2)
                FxSprite.Spawn(ProceduralSprites.SoftCircle, at + new Vector2(side * 0.6f, 0.2f), new Vector2(0.8f, 0.4f),
                               new Vector2(stompRange * 1.1f, 0.7f), new Color(0.75f, 0.7f, 0.85f, 0.7f), 0.3f);
            if (!player) return;
            Vector2 feet = PlayerFeet;
            if (Mathf.Abs(feet.y - at.y) > 0.6f || Mathf.Abs(feet.x - at.x) > stompRange + BodyHalf.x * 0.5f) return;
            var target = player.GetComponent<Health>();
            if (target == null || !target.CanBeHurtBy(Team.Enemy)) return;
            target.TakeDamage(new DamageInfo
            {
                Amount = 1, SourcePosition = at, Knockback = stompKnockback, Parryable = false,
                SourceTeam = Team.Enemy, Source = gameObject,
            });
        }

        private void ShowShadow()
        {
            ClearShadow();
            shadowGo = new GameObject("CricketShadow");
            shadowGo.transform.position = new Vector3(targetX, targetY + 0.08f, 0f);
            var sr = shadowGo.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.color = new Color(0.3f, 0.02f, 0.02f, 0.6f);
            sr.sortingOrder = 4;
            shadowGo.transform.localScale = new Vector3(stompRange * 2f, 0.4f, 1f);
        }

        private void ClearShadow()
        {
            if (shadowGo) Destroy(shadowGo);
            shadowGo = null;
        }

        protected override void OnStaggered() { ClearShadow(); state = State.Dazed; stateUntil = Time.time + dazedTime; }

        protected override Color TintColor(float now) => state switch
        {
            State.Crouch => Blink(now, crouchColor),
            State.Dazed => new Color(0.75f, 0.8f, 1f),
            _ => baseColor,
        };
    }
}
