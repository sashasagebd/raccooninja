using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Shows the player's art and picks which animation to play from movement/combat state.
    ///
    /// Setup: drag your .aseprite file into <see cref="artSource"/>. The Aseprite importer turns each TAG
    /// into an animation state with the same name, so name your tags like the fields below
    /// (idle, run, jump, fall, land, dash, attack, attack_up, attack_down, parry, parry_success, hurt,
    /// focus, death). Missing animations fall back sensibly (e.g. no "fall" → "jump" → "idle"), so you can
    /// add them one at a time. No Animator transitions to wire: states are played by name.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAnimator : MonoBehaviour
    {
        [Tooltip("Your character's .aseprite file (imported as an Animated Sprite).")]
        [SerializeField] private GameObject artSource;
        [Tooltip("The 'Visual' child (flipped for facing). Found automatically if empty.")]
        [SerializeField] private Transform visual;
        [Tooltip("Where the art's pivot (bottom-center = feet) sits relative to the player's center.")]
        [SerializeField] private float feetOffset = -0.75f;
        [SerializeField] private bool hidePlaceholderBoxes = true;
        [SerializeField] private int sortingOrder = 10;

        [Header("Animation names (= Aseprite tag names)")]
        [SerializeField] private string idle = "idle";
        [SerializeField] private string run = "run";
        [SerializeField] private string sprint = "sprint";
        [SerializeField] private string jump = "jump";
        [SerializeField] private string fall = "fall";
        [SerializeField] private string land = "land";
        [SerializeField] private string dash = "dash";
        [SerializeField] private string attackSide = "attack";
        [SerializeField] private string attackUp = "attack_up";
        [SerializeField] private string attackDown = "attack_down";
        [SerializeField] private string parry = "parry";
        [SerializeField] private string parrySuccess = "parry_success";
        [SerializeField] private string hurt = "hurt";
        [SerializeField] private string focus = "focus";
        [SerializeField] private string death = "death";
        [SerializeField] private string climb = "climb";
        [Header("Item animations (optional tags; missing ones fall back)")]
        [SerializeField] private string wallSlide = "wall_slide";

        [Header("Timing")]
        [Tooltip("Used for one-shot animations (attacks, land…) when the clip length can't be read.")]
        [SerializeField] private float defaultOneShotTime = 0.3f;

        public Animator Animator { get; private set; }

        private PlayerController controller;
        private PlayerCombat combat;
        private Health health;
        private string current;
        private string oneShot;
        private float oneShotUntil;
        private readonly Dictionary<string, float> clipLengths = new();
        private float deathStart = -1f;
        private Dictionary<string, string> fallback;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            combat = GetComponent<PlayerCombat>();
            health = GetComponent<Health>();
            if (visual == null) visual = transform.Find("Visual");

            fallback = new Dictionary<string, string>
            {
                [fall] = jump, [jump] = idle, [land] = idle, [run] = idle, [sprint] = run, [dash] = run,
                [attackUp] = attackSide, [attackDown] = attackSide, [attackSide] = idle,
                [parrySuccess] = parry, [parry] = idle, [hurt] = idle, [focus] = idle, [death] = hurt, [climb] = jump,
                // item animations: play your own tag if the raccoon .aseprite has it, otherwise the closest basic one
                [wallSlide] = fall, ["wall_jump"] = jump, ["tail_whip"] = attackDown, ["ki_burst"] = focus,
                ["throw"] = attackSide,
            };

            if (visual == null) return;
            // Prefer art already placed in the prefab (child named "Art"), so it shows in the editor too.
            // Otherwise spawn it from artSource at runtime.
            Transform existing = FindChildRecursive(visual, "Art");
            if (existing != null) UseArt(existing.gameObject);
            else if (artSource != null) UseArt(SpawnArt());
        }

        private GameObject SpawnArt()
        {
            // PlayerFeel may already have moved the visuals under a feet-level squash pivot.
            Transform parent = visual.Find("SquashPivot") ?? visual;
            GameObject art = Instantiate(artSource, parent);
            art.name = "Art";
            art.transform.position = visual.position + new Vector3(0f, feetOffset, 0f);
            art.transform.localRotation = Quaternion.identity;
            art.transform.localScale = Vector3.one;
            return art;
        }

        private void UseArt(GameObject art)
        {
            var artRenderers = art.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in artRenderers) sr.sortingOrder = sortingOrder;
            if (hidePlaceholderBoxes)
                foreach (var sr in visual.GetComponentsInChildren<SpriteRenderer>(true))
                    if (System.Array.IndexOf(artRenderers, sr) < 0) sr.enabled = false;

            Animator = art.GetComponentInChildren<Animator>();
            if (Animator && Animator.runtimeAnimatorController)
                foreach (var clip in Animator.runtimeAnimatorController.animationClips)
                    clipLengths[clip.name] = clip.length;
        }

        private void OnEnable()
        {
            if (combat)
            {
                combat.AttackStarted += OnAttack;
                combat.ParrySucceeded += OnParrySuccess;
            }
            if (controller) { controller.Landed += OnLanded; controller.WallJumped += OnWallJumped; }
        }

        private void OnDisable()
        {
            if (combat)
            {
                combat.AttackStarted -= OnAttack;
                combat.ParrySucceeded -= OnParrySuccess;
            }
            if (controller) { controller.Landed -= OnLanded; controller.WallJumped -= OnWallJumped; }
        }

        private void OnWallJumped() => PlayOneShot("wall_jump");

        private void OnAttack(AttackDirection dir) => PlayOneShot(dir switch
        {
            AttackDirection.Up => attackUp,
            AttackDirection.Down => combat.HasTailWhip ? "tail_whip" : attackDown,
            _ => attackSide,
        });

        private void OnParrySuccess(DamageInfo _) => PlayOneShot(parrySuccess);

        private void OnLanded(float fallSpeed)
        {
            if (oneShot == null && fallSpeed > 4f && Has(land)) PlayOneShot(land);
        }

        private void LateUpdate()
        {
            if (Animator == null) return;

            if (health && health.IsDead)
            {
                // Play the death animation once, then hold its last frame (lying down) even if the clip loops.
                if (deathStart < 0f) { deathStart = Time.time; Animator.speed = 1f; Play(death, restart: true); }
                else if (Animator.speed > 0f && current != null &&
                         Time.time - deathStart >= (clipLengths.TryGetValue(current, out float len) ? len : 1f))
                {
                    Animator.Play(current, 0, 0.999f);
                    Animator.speed = 0f;
                }
                return;
            }
            if (deathStart >= 0f) { deathStart = -1f; Animator.speed = 1f; } // revived (dev tools)
            if (oneShot != null)
            {
                if (Time.time < oneShotUntil) return;
                oneShot = null;
            }

            string next = controller.State switch
            {
                MoveState.Climb => climb,
                MoveState.WallSlide => wallSlide,
                MoveState.Dash => dash,
                MoveState.Hurt => hurt,
                MoveState.Jump => jump,
                MoveState.Fall => fall,
                MoveState.Run => controller.IsSprinting ? sprint : run,
                _ => idle,
            };
            if (combat && combat.IsParrying) next = parry;
            Play(next);
            // climbing: the cycle only plays while moving along the rope
            Animator.speed = controller.State == MoveState.Climb && Mathf.Abs(controller.ClimbSpeed) < 0.1f ? 0f
                           : current == run && controller.IsSprinting ? 1.4f : 1f; // no sprint tag: faster run legs
        }

        /// <summary>Play an action animation by tag once (items use this: "tail_whip", "ki_burst", "throw", "wall_jump").
        /// Falls back to a basic animation when the tag doesn't exist yet.</summary>
        public void PlayAction(string tag) => PlayOneShot(tag);

        private void PlayOneShot(string name)
        {
            string resolved = Resolve(name);
            if (resolved == null || Animator == null) return;
            oneShot = resolved;
            oneShotUntil = Time.time + (clipLengths.TryGetValue(resolved, out float len) && len > 0f ? len : defaultOneShotTime);
            Play(resolved, restart: true);
        }

        private void Play(string name, bool restart = false)
        {
            string resolved = Resolve(name);
            if (resolved == null || (resolved == current && !restart)) return;
            Animator.Play(resolved, 0, 0f);
            current = resolved;
        }

        private static Transform FindChildRecursive(Transform root, string name)
        {
            foreach (Transform child in root)
            {
                if (child.name == name) return child;
                Transform found = FindChildRecursive(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private bool Has(string name) =>
            Animator && !string.IsNullOrEmpty(name) && Animator.HasState(0, Animator.StringToHash(name));

        /// <summary>Follow the fallback chain until an animation that exists is found.</summary>
        private string Resolve(string name)
        {
            for (int i = 0; i < 6 && name != null; i++)
            {
                if (Has(name)) return name;
                name = fallback.TryGetValue(name, out string next) ? next : null;
            }
            return Has(idle) ? idle : null;
        }
    }
}
