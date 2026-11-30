using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Placeholder attack and parry animations driven directly by PlayerCombat state, so what you
    /// see is exactly what the game checks: same hitbox rectangle, same frames, same timers.
    ///
    /// Slash:
    ///   • Bright crescent + filled box = hitbox is LIVE (can damage). Fades as the active window runs out.
    ///   • Dim outline only           = recovery: no hitbox, you can't swing yet. Disappears the frame you can.
    ///   • White flash                = the slash connected.
    /// Parry:
    ///   • Cyan ring closing inward   = parry window open. It reaches the body exactly when the window closes.
    ///   • Dull red ring fading       = whiff lockout: can't parry or attack until it's gone.
    ///   • White burst                = successful parry.
    ///
    /// Swap this for real sprite animations later; keep the hitbox overlay as a debug toggle.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public class PlayerCombatVisuals : MonoBehaviour
    {
        [Header("General")]
        [Tooltip("Draw the exact hitbox rectangle and recovery outline (turn off once real art exists).")]
        [SerializeField] private bool showHitboxOverlay = false;

        /// <summary>Debug overlay: exact hitbox fill + recovery outline. Toggled from the dev sandbox panel.</summary>
        public bool ShowHitboxOverlay { get => showHitboxOverlay; set => showHitboxOverlay = value; }
        [SerializeField] private int sortingOrder = 20;
        [Tooltip("Body sprite root to nudge on attacks (the 'Visual' child). Optional.")]
        [SerializeField] private Transform body;

        [Header("Slash")]
        [SerializeField] private Color slashColor = new(1f, 1f, 1f, 1f);
        [SerializeField] private Color hitboxFillColor = new(1f, 0.85f, 0.3f, 0.25f);
        [SerializeField] private Color recoveryOutlineColor = new(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color hitFlashColor = new(1f, 1f, 1f, 0.75f);
        [SerializeField] private float outlineThickness = 0.05f;
        [SerializeField] private float bodyLunge = 0.12f;

        [Header("Parry")]
        [SerializeField] private Color parryWindowColor = new(0.4f, 0.95f, 1f, 0.95f);
        [SerializeField] private Color parryWhiffColor = new(0.9f, 0.3f, 0.3f, 0.6f);
        [SerializeField] private Color parrySuccessColor = Color.white;
        [Tooltip("Ring diameter when the window opens / when it closes (≈ body size).")]
        [SerializeField] private float parryRingStart = 3f;
        [SerializeField] private float parryRingEnd = 1.8f;
        [SerializeField] private float successBurstDuration = 0.3f; // unscaled, plays through hit-stop

        private PlayerCombat combat;
        private SpriteRenderer crescent, fill, hitFlash, parryRing, burstRing, burstDisc, parryArc;
        private SpriteRenderer[] outline;
        private float hitFlashUntil;
        private float burstStart = float.NegativeInfinity;
        private Vector3 bodyRestPosition;

        private static Sprite squareSprite, crescentSprite, ringSprite, discSprite;

        private void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            if (body == null)
            {
                Transform v = transform.Find("Visual");
                if (v) body = v;
            }
            if (body) bodyRestPosition = body.localPosition;
            BuildSprites();

            var root = new GameObject("CombatVisuals").transform;
            root.SetParent(transform, false);

            fill = Make("HitboxFill", root, squareSprite, sortingOrder);
            crescent = Make("Slash", root, crescentSprite, sortingOrder + 2);
            hitFlash = Make("HitFlash", root, squareSprite, sortingOrder + 3);
            outline = new SpriteRenderer[4];
            for (int i = 0; i < 4; i++) outline[i] = Make($"Outline_{i}", root, squareSprite, sortingOrder + 1);
            parryRing = Make("ParryRing", root, ringSprite, sortingOrder + 1);
            parryArc = Make("ParryArc", root, crescentSprite, sortingOrder + 2); // the side the parry covers
            burstRing = Make("ParryBurst", root, ringSprite, sortingOrder + 4);
            burstDisc = Make("ParryBurstDisc", root, discSprite, sortingOrder + 3);
        }

        private void OnEnable()
        {
            combat.HitLanded += OnHitLanded;
            combat.ParrySucceeded += OnParrySucceeded;
        }

        private void OnDisable()
        {
            combat.HitLanded -= OnHitLanded;
            combat.ParrySucceeded -= OnParrySucceeded;
        }

        private void OnHitLanded(Health _) => hitFlashUntil = Time.unscaledTime + 0.07f;
        private void OnParrySucceeded(DamageInfo _) => burstStart = Time.unscaledTime;

        private static SpriteRenderer Make(string name, Transform parent, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        // Runs after PlayerCombat.Update, so the overlay matches this frame's hit check.
        private void LateUpdate()
        {
            UpdateSlash();
            UpdateParry();
            UpdateBody();
        }

        // ---------------------------------------------------------------- slash

        private void UpdateSlash()
        {
            Vector2 center = combat.CurrentHitboxCenter;
            Vector2 size = combat.CurrentHitboxSize;
            bool live = combat.IsAttacking;
            bool recovering = combat.IsAttackRecovering;

            // Crescent: only while the hitbox is live.
            crescent.enabled = live;
            if (live)
            {
                float t = combat.AttackActiveRemaining01;
                PlaceCrescent(center, size, combat.CurrentAttack, combat.AttackFacing);
                crescent.color = WithAlpha(slashColor, slashColor.a * Mathf.Lerp(0.55f, 1f, t));
            }

            // Exact hitbox fill while live.
            fill.enabled = live && showHitboxOverlay;
            if (fill.enabled) PlaceBox(fill.transform, center, size, fill, hitboxFillColor);

            // Hit flash over the hitbox when the slash connects (unscaled so it shows during hit-stop).
            hitFlash.enabled = Time.unscaledTime < hitFlashUntil;
            if (hitFlash.enabled) PlaceBox(hitFlash.transform, center, size, hitFlash, hitFlashColor);

            // Outline: solid while live, fading through recovery, gone the moment you can swing again.
            bool showOutline = showHitboxOverlay && (live || recovering);
            float outlineAlpha = live ? 1f : combat.AttackRecoveryRemaining01;
            DrawOutline(center, size, showOutline, WithAlpha(recoveryOutlineColor,
                live ? 0.9f : recoveryOutlineColor.a * outlineAlpha));
        }

        private void PlaceCrescent(Vector2 center, Vector2 size, AttackDirection dir, int facing)
        {
            // The crescent sprite bulges toward +X; rotate it to point along the attack.
            Transform t = crescent.transform;
            t.position = center;
            switch (dir)
            {
                case AttackDirection.Up:
                    t.rotation = Quaternion.Euler(0, 0, 90f);
                    t.localScale = new Vector3(size.y, size.x * facing, 1f);
                    break;
                case AttackDirection.Down:
                    t.rotation = Quaternion.Euler(0, 0, -90f);
                    t.localScale = new Vector3(size.y, size.x * -facing, 1f);
                    break;
                default:
                    t.rotation = Quaternion.identity;
                    t.localScale = new Vector3(size.x * facing, size.y, 1f);
                    break;
            }
        }

        private static void PlaceBox(Transform t, Vector2 center, Vector2 size, SpriteRenderer sr, Color c)
        {
            t.position = center;
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(size.x, size.y, 1f);
            sr.color = c;
        }

        private void DrawOutline(Vector2 center, Vector2 size, bool show, Color color)
        {
            float th = outlineThickness;
            Vector2 half = size * 0.5f;
            // top, bottom, left, right
            Vector2[] pos =
            {
                center + new Vector2(0, half.y - th * 0.5f),
                center - new Vector2(0, half.y - th * 0.5f),
                center - new Vector2(half.x - th * 0.5f, 0),
                center + new Vector2(half.x - th * 0.5f, 0),
            };
            Vector2[] scl = { new(size.x, th), new(size.x, th), new(th, size.y), new(th, size.y) };
            for (int i = 0; i < 4; i++)
            {
                outline[i].enabled = show;
                if (!show) continue;
                outline[i].transform.position = pos[i];
                outline[i].transform.rotation = Quaternion.identity;
                outline[i].transform.localScale = scl[i];
                outline[i].color = color;
            }
        }

        // ---------------------------------------------------------------- parry

        private void UpdateParry()
        {
            Vector2 center = transform.position;

            // directional parry (Nov 29): a bright crescent on the side it covers; the ring dims unless it covers all around
            parryArc.enabled = combat.IsParrying && !combat.ParriesAllAround;
            if (combat.IsParrying)
            {
                float t = combat.ParryWindowRemaining01; // 1 → 0
                SetRing(parryRing, center, Mathf.Lerp(parryRingEnd, parryRingStart, t),
                        combat.ParriesAllAround ? parryWindowColor : WithAlpha(parryWindowColor, parryWindowColor.a * 0.35f));
                if (parryArc.enabled)
                {
                    int f = combat.ParryFacing;
                    Transform a = parryArc.transform;
                    a.position = center + new Vector2(f * 0.75f, 0f);
                    a.rotation = Quaternion.identity;
                    a.localScale = new Vector3(0.9f * f, 2.2f, 1f);
                    parryArc.color = WithAlpha(parryWindowColor, parryWindowColor.a * Mathf.Lerp(0.6f, 1f, t));
                }
            }
            else if (combat.IsParryRecovering)
            {
                float t = combat.ParryRecoveryRemaining01;
                SetRing(parryRing, center, parryRingEnd, WithAlpha(parryWhiffColor, parryWhiffColor.a * t));
            }
            else parryRing.enabled = false;

            float b = (Time.unscaledTime - burstStart) / successBurstDuration;
            bool bursting = b >= 0f && b < 1f;
            burstRing.enabled = burstDisc.enabled = bursting;
            if (bursting)
            {
                float ease = 1f - (1f - b) * (1f - b);
                SetRing(burstRing, center, Mathf.Lerp(parryRingEnd, parryRingStart * 1.6f, ease),
                        WithAlpha(parrySuccessColor, 1f - b));
                SetRing(burstDisc, center, parryRingEnd * Mathf.Lerp(1.1f, 0.6f, b),
                        WithAlpha(parrySuccessColor, 0.8f * (1f - b)));
            }
        }

        private static void SetRing(SpriteRenderer sr, Vector2 center, float diameter, Color c)
        {
            sr.enabled = true;
            sr.transform.position = center;
            sr.transform.rotation = Quaternion.identity;
            sr.transform.localScale = new Vector3(diameter, diameter, 1f);
            sr.color = c;
        }

        // ---------------------------------------------------------------- body

        private void UpdateBody()
        {
            if (body == null) return;
            Vector3 offset = Vector3.zero;
            if (combat.IsAttacking)
            {
                float k = bodyLunge * combat.AttackActiveRemaining01;
                offset = combat.CurrentAttack switch
                {
                    AttackDirection.Up => new Vector3(0, k, 0),
                    AttackDirection.Down => new Vector3(0, -k, 0),
                    _ => new Vector3(k * combat.AttackFacing, 0, 0),
                };
            }
            body.localPosition = bodyRestPosition + offset;
        }

        private static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        // ---------------------------------------------------------------- sprites

        private static void BuildSprites()
        {
            squareSprite = ProceduralSprites.Square;
            crescentSprite = ProceduralSprites.Crescent;
            ringSprite = ProceduralSprites.Ring;
            discSprite = ProceduralSprites.SoftCircle;
        }
    }
}
