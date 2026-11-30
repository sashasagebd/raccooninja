using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// PILLBUG ROLLER (Canopy and Trunk). An armored bug.
    /// <list type="bullet">
    /// <item><b>Armored front:</b> slashes from the side it's facing <b>clang off</b> (no damage, you're pushed back).
    ///   Hit it from behind, or down-slash its back. Item effects ignore the armor.</item>
    /// <item><b>Roll:</b> when it sees you on its level it curls up (red tell) and rolls at you like a pinball, bouncing
    ///   off walls and over ledges. Rolling it's armored all round, but you can <b>pogo off it</b> (and that hurts it).</item>
    /// <item>After a roll it uncurls <b>dizzy</b>: no armor, ×2 damage, the punish window.</item>
    /// </list>
    /// </summary>
    public class EnemyPillbug : EnemyBase
    {
        public override int ThreatCost => 2;
        public override float MinSpawnWidth => 4f;

        private enum State { Patrol, Curl, Roll, Dizzy }

        [Header("Patrol")]
        [SerializeField] private float patrolSpeed = 1.4f;
        [SerializeField] private float detectRange = 9f;
        [SerializeField] private float rollHeight = 1.5f;
        [SerializeField] private float rollMinRange = 2f;

        [Header("Roll")]
        [SerializeField] private float curlTime = 0.45f;
        [SerializeField] private float rollSpeed = 10f;
        [SerializeField] private int maxBounces = 3;
        [SerializeField] private float maxRollTime = 3f;
        [SerializeField] private float dizzyTime = 1.4f;
        [SerializeField] private float rollCooldown = 1.5f;
        [SerializeField] private float stunDamageMultiplier = 2f;

        [Header("Armor")]
        [Tooltip("Push on the player when a slash clangs off the armor.")]
        [SerializeField] private float clangRecoil = 9f;

        [Header("Colors")]
        [SerializeField] private Color rollTell = new(1f, 0.15f, 0.15f);
        [SerializeField] private Color armorFlash = new(0.8f, 0.85f, 1f);

        private State state = State.Patrol;
        private float stateUntil, nextRollAt, armorFlashUntil;
        private int bounces;

        protected override float DetectRange => detectRange;
        protected override bool IsHunting => state != State.Patrol;
        public override bool IsImmobilized => state == State.Dizzy || base.IsImmobilized;
        public override bool IsStaggered => state == State.Dizzy || base.IsStaggered;

        protected override void Awake()
        {
            base.Awake();
            health.DamageFilters.Add(ArmorFilter);
        }

        public override void Stagger(float duration, float damageMultiplier = 2f)
        {
            if (IsDead || duration <= 0f) return;
            Enter(State.Dizzy, duration);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, damageMultiplier);
        }

        /// <summary>True = blocked. Front slashes always; rolling, anything but a down-slash (pogo).</summary>
        private bool ArmorFilter(DamageInfo info)
        {
            if (!info.IsSlash || state == State.Dizzy) return false;
            bool downSlash = info.Source && info.Source.TryGetComponent(out PlayerCombat pc) && pc.CurrentAttack == AttackDirection.Down;
            if (downSlash) return false;                                    // its back / a pogo always lands
            float side = Mathf.Sign(info.SourcePosition.x - transform.position.x);
            bool fromFront = side == facing;
            if (state != State.Roll && state != State.Curl && !fromFront) return false;  // from behind: hits
            Clang(info);
            return true;
        }

        private void Clang(DamageInfo info)
        {
            armorFlashUntil = Time.time + 0.1f;
            Sound("bonk", 0.8f, 1.8f);
            FxSprite.Ring((Vector2)transform.position + Vector2.right * facing * 0.6f, 0.5f, armorFlash, 0.08f);
            if (info.Source && info.Source.TryGetComponent(out PlayerController pc))
                pc.Recoil(Mathf.Sign(info.SourcePosition.x - transform.position.x) * clangRecoil, 0.12f);
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            switch (state)
            {
                case State.Patrol:
                    if (CanRoll(now) && TryTakeAttackToken()) { FacePlayer(); Enter(State.Curl, curlTime * Mathf.Lerp(1f, AIDifficulty.ReactionScale, 0.5f)); v.x = 0f; break; }
                    if (Sees && player && player.position.y < transform.position.y - 1.5f && navProfile.canDrop)
                    { v = NavigateTo(v, player.position, patrolSpeed * 1.5f); break; }
                    if (Sees && !IsNavBusy) FacePlayer(); // keep the armor toward you
                    if (IsNavBusy) { v = NavigateTo(v, lastSeenPos, patrolSpeed * 1.5f); break; }
                    // AI v3: once alerted, roll into position for a clear run at you
                    if (IsAlerted && player && !Sees) { v = MoveToSpot(v, SpotPrefs.Charger(rollMinRange + 1f, rollMinRange + 7f), patrolSpeed * 1.5f); break; }
                    if (!Sees)
                    {
                        if (!GroundAhead() || WallAhead()) Face(-facing);
                        v.x = facing * patrolSpeed;
                    }
                    else v.x = Mathf.MoveTowards(v.x, 0f, 20f * Dt); // squares up, armor first
                    break;

                case State.Curl:
                    v.x = 0f;
                    if (now >= stateUntil) { bounces = 0; Enter(State.Roll, maxRollTime); }
                    break;

                case State.Roll:
                    if (WallAhead(0.75f))
                    {
                        bounces++;
                        Sound("bonk", 0.6f, 1.2f);
                        CameraShake.Add(0.05f);
                        if (bounces > maxBounces) { Uncurl(now); v.x = -facing * 2f; break; }
                        base.Face(-facing); // bounce (our Face() override is locked while rolling)
                    }
                    v.x = facing * rollSpeed; // rolls off ledges too: it's a ball
                    if (now >= stateUntil) Uncurl(now);
                    break;

                case State.Dizzy:
                    v.x = Mathf.MoveTowards(v.x, 0f, 25f * Dt);
                    if (now >= stateUntil)
                    {
                        health.IncomingDamageMultiplier = 1f;
                        nextRollAt = now + rollCooldown;
                        ResetNav();
                        Enter(State.Patrol, 0f);
                    }
                    break;
            }
            return v;
        }

        private bool CanRoll(float now)
        {
            if (now < nextRollAt || !Sees || !IsGrounded || IsNavBusy || !player) return false;
            Vector2 to = ToPlayer;
            return Mathf.Abs(to.y) < rollHeight && Mathf.Abs(to.x) > rollMinRange && CanSeePlayer();
        }

        private void Uncurl(float now)
        {
            ReleaseAttackToken();
            Enter(State.Dizzy, dizzyTime);
            health.IncomingDamageMultiplier = Mathf.Max(health.IncomingDamageMultiplier, stunDamageMultiplier);
        }

        private void Enter(State s, float duration)
        {
            state = s;
            stateUntil = Time.time + duration;
            switch (s)
            {
                case State.Curl: PlayAnim("curl", 0f); Sound("telegraph", 0.8f, 1.1f); break;
                case State.Roll: PlayAnim("roll"); Sound("charge", 0.8f, 1.3f); break;
                case State.Dizzy: PlayAnim("dizzy", 0f); break;
                default: PlayAnim("idle"); break;
            }
        }

        protected override void Face(int dir)
        {
            if (state == State.Curl || state == State.Roll) return;
            base.Face(dir);
        }

        // Rolling: a heavy ball, not pushed around. Otherwise normal knockback.
        protected override void ApplyKnockback(DamageInfo info, float kb)
        {
            if (state == State.Roll || state == State.Curl) return;
            base.ApplyKnockback(info, kb);
        }

        protected override void OnHurt(DamageInfo info)
        {
            if (player) { lastSeenPos = player.position; lastSeenTime = Time.time; }
        }

        protected override void OnAIDisabled()
        {
            ReleaseAttackToken();
            if (state != State.Dizzy) state = State.Patrol;
        }

        protected override Color TintColor(float now)
        {
            if (now < armorFlashUntil) return armorFlash;
            return state switch
            {
                State.Curl => Blink(now, rollTell),
                State.Roll => rollTell,
                State.Dizzy => staggerTint,
                _ => baseColor,
            };
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = rollTell;
            Gizmos.DrawWireCube(transform.position, new Vector3(detectRange * 2f, rollHeight * 2f, 0f));
        }
    }
}
