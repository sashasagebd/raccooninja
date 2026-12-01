using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// What a ground enemy looks for in a place to stand (AI v3). Every spot on the room's walkable surfaces is rated
    /// with these weights and the enemy walks/jumps to the best one it can reach. Presets below; distances are
    /// scaled by each enemy's personality.
    /// </summary>
    public struct SpotPrefs
    {
        /// <summary>Distance to the player it likes (2D, body center to your center).</summary>
        public float minDist, maxDist;
        /// <summary>Height above your feet it likes (0 = your level, + = above you), ± slack.</summary>
        public float height, heightSlack;
        /// <summary>Bonus for a clear line of sight to you.</summary>
        public float sight;
        /// <summary>Keep about this far from other enemies (and from where they're heading).</summary>
        public float spacing;
        /// <summary>Bonus for your side with fewer enemies on it (pincers).</summary>
        public float pincer;
        /// <summary>Cost per unit of travel (lazy enemies stay closer to where they are).</summary>
        public float travel;
        /// <summary>Bonus for standing on your surface (chargers want a clear run at you).</summary>
        public float sameSurface;
        /// <summary>Penalty for camping escape routes: rope tops, the ledge right above you, the lip you'd climb onto.</summary>
        public float blockExits;

        /// <summary>Ronin Rat waiting for its turn: just outside reach, on your level, on your free side.</summary>
        public static SpotPrefs Duelist(float min, float max) => new()
        {
            minDist = min, maxDist = max, height = 0f, heightSlack = 0.6f, sight = 2f, spacing = 2.2f, pincer = 2.5f,
            travel = 0.12f, sameSurface = 1.5f, blockExits = 4f,
        };

        /// <summary>Termite: same height, 4–8 away with a clear shot.</summary>
        public static SpotPrefs Gunner(float min, float max) => new()
        {
            minDist = min, maxDist = max, height = 0f, heightSlack = 1f, sight = 5f, spacing = 2.8f, pincer = 0.8f,
            travel = 0.12f, sameSurface = 0f, blockExits = 4f,
        };

        /// <summary>Weaver Spider: high ground above you, mid range, a clear line for its webs.</summary>
        public static SpotPrefs HighGround(float min, float max) => new()
        {
            minDist = min, maxDist = max, height = 3f, heightSlack = 1.5f, sight = 3.5f, spacing = 3f, pincer = 0.5f,
            travel = 0.08f, sameSurface = 0f, blockExits = 3f,
        };

        /// <summary>Leaf Mantis: a perch above you to drop from (camping the ledge over you is the point).</summary>
        public static SpotPrefs Perch(float min, float max) => new()
        {
            minDist = min, maxDist = max, height = 3f, heightSlack = 1.2f, sight = 2f, spacing = 2.5f, pincer = 0.5f,
            travel = 0.12f, sameSurface = 0f, blockExits = 0f,
        };

        /// <summary>Quill Brute, Bark Beetle, Pillbug: the far end of a long flat run on your level.</summary>
        public static SpotPrefs Charger(float min, float max) => new()
        {
            minDist = min, maxDist = max, height = 0f, heightSlack = 0.5f, sight = 2.5f, spacing = 3f, pincer = 1f,
            travel = 0.1f, sameSurface = 4f, blockExits = 3f,
        };
    }

    // AI v3 (Nov 30): awareness, personality, spacing and position picking. The navigation half is in EnemyBase.cs.
    public abstract partial class EnemyBase
    {
        /// <summary>Every enemy currently active (for alerts, spacing and pincers).</summary>
        public static readonly List<EnemyBase> AllActive = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetActive() => AllActive.Clear();

        protected PlayerController playerController;
        protected PlayerCombat playerCombatRef;
        private Collider2D playerBody;

        // ================================================================== awareness

        /// <summary>
        /// Noticed you (decided Nov 30): by seeing you, being hit, an ally's shout, combat noise nearby, a later wave,
        /// or the room's wake-up timer. Once alerted it knows where you are for the rest of the fight (never gets lost),
        /// but it still needs line of sight to shoot or strike.
        /// </summary>
        public bool IsAlerted { get; private set; }
        /// <summary>Allies within this distance (or on the same platform) hear the shout and the fight.</summary>
        public const float AlertRadius = 6f;
        /// <summary>×damage of the first slash on an enemy that hasn't noticed you.</summary>
        public const float SneakAttackMultiplier = 2f;
        /// <summary>Sneak attacks are off (Nov 30): the first enemy to notice you alerts the whole room. Kept for possible
        /// stealth rooms later (GameDesign §4).</summary>
        public const bool SneakAttacks = false;

        /// <summary>False while it can't notice you by sight (a hidden Mantis keeps its ambush).</summary>
        protected virtual bool CanNotice => true;

        private float alertAt = -1f;
        private bool sneakUsed;

        private void UpdateAwareness()
        {
            if (!IsAlerted && alertAt >= 0f && Time.time >= alertAt) BecomeAlerted(spread: false);
            TrackPlayerLanding();
        }

        /// <summary>Become alerted now; with <paramref name="spread"/>, nearby allies follow a beat later.</summary>
        protected void BecomeAlerted(bool spread)
        {
            if (IsAlerted || IsDead) return;
            IsAlerted = true;
            alertAt = -1f;
            if (player) { lastSeenPos = player.position; lastSeenTime = Time.time; }
            if (bodyCollider && gameObject.activeInHierarchy)
            {
                Vector2 top = new Vector2(bodyCollider.bounds.center.x, bodyCollider.bounds.max.y + 0.55f);
                FxSprite.Spawn(ProceduralSprites.Exclaim, top, new Vector2(0.55f, 0.55f), new Vector2(0.7f, 0.7f),
                               new Color(1f, 0.85f, 0.25f, 1f), 0.55f, 0f, 30);
            }
            if (spread) ShoutToAllies();
            AlertRoom();
        }

        /// <summary>Nov 30: once one enemy notices you, the whole room does (a beat apart, so the "!" ripple reads).</summary>
        private void AlertRoom()
        {
            foreach (var o in AllActive)
            {
                if (o == this || o.IsDead || o.IsAlerted) continue;
                bool sameRoom = room ? o.room == room : Vector2.Distance(o.transform.position, transform.position) < 20f;
                if (sameRoom) o.AlertIn(Random.Range(0.1f, 0.3f));
            }
        }

        /// <summary>
        /// May fire at you: it sees you, or (while shots pass through solids, Nov 30) it's alerted and knows where you are,
        /// so hiding behind cover doesn't stop ranged enemies.
        /// </summary>
        protected bool CanShootPlayer() => player && (EnemyProjectile.PassThroughSolids && IsAlerted || CanSeePlayer());

        /// <summary>Alerted from outside (a later wave, the room's wake-up timer): no shout.</summary>
        public void AlertNow() => BecomeAlerted(spread: false);

        /// <summary>Become alerted after a short beat (heard an ally or the fight).</summary>
        public void AlertIn(float delay)
        {
            if (IsAlerted || IsDead) return;
            float at = Time.time + delay;
            if (alertAt < 0f || at < alertAt) alertAt = at;
        }

        private void ShoutToAllies()
        {
            NavGraph g = navArea ? navArea.Graph : null;
            int mySurface = g != null ? g.SurfaceAt(Feet.x, Feet.y, 0.6f) : -1;
            foreach (var o in AllActive)
            {
                if (o == this || o.IsDead || o.IsAlerted || o.room != room) continue;
                bool near = Vector2.Distance(o.transform.position, transform.position) < AlertRadius;
                bool samePlatform = mySurface >= 0 && g != null && o.navArea == navArea &&
                                    g.SurfaceAt(o.Feet.x, o.Feet.y, 0.6f) == mySurface;
                if (near || samePlatform) o.AlertIn(Random.Range(0.3f, 0.5f));
            }
        }

        /// <summary>Hits and deaths are loud: enemies within <paramref name="radius"/> come to look (after a beat).</summary>
        public static void MakeNoise(Vector2 at, float radius)
        {
            foreach (var o in AllActive)
                if (o && !o.IsDead && !o.IsAlerted && Vector2.Distance(o.transform.position, at) < radius)
                    o.AlertIn(Random.Range(0.3f, 0.5f));
        }

        /// <summary>The first slash on an enemy that hasn't noticed you deals ×2 (decided Nov 30, testing).</summary>
        private float SneakScale(DamageInfo info)
        {
            if (!SneakAttacks || IsAlerted || sneakUsed || !info.IsSlash || info.SourceTeam != Team.Player) return 1f;
            sneakUsed = true;
            Vector2 at = bodyCollider ? (Vector2)bodyCollider.bounds.center : (Vector2)transform.position;
            FxSprite.Ring(at, 1.4f, new Color(1f, 0.85f, 0.3f, 0.9f), 0.3f);
            DebugHUD.Message("Sneak attack! ×2", 1f);
            return SneakAttackMultiplier;
        }

        // ================================================================== reading the player

        protected Vector2 PlayerFeet => playerBody
            ? new Vector2(playerBody.bounds.center.x, playerBody.bounds.min.y)
            : player ? (Vector2)player.position + Vector2.down * 0.75f : Vector2.zero;
        protected Vector2 PlayerCenter => playerBody ? (Vector2)playerBody.bounds.center : player ? (Vector2)player.position : Vector2.zero;

        private bool playerWasGrounded = true;
        private float playerLandedAt = -10f;

        private void TrackPlayerLanding()
        {
            if (!playerController) return;
            bool g = playerController.IsGrounded;
            if (g && !playerWasGrounded) playerLandedAt = Time.time;
            playerWasGrounded = g;
        }

        /// <summary>
        /// You're open to a punish: recovering from a slash or a whiffed parry, healing (Focus), or just landed.
        /// Duelists close in on these moments (they still need an attack slot and still telegraph).
        /// </summary>
        protected bool PlayerOpening =>
            (playerCombatRef && (playerCombatRef.IsAttackRecovering || playerCombatRef.IsParryRecovering || playerCombatRef.IsFocusing)) ||
            Time.time - playerLandedAt < 0.2f;

        /// <summary>
        /// Another ground enemy on your level is already between this one and you (same side, closer): going in now
        /// would stack them. It holds (and the spot picker moves it to your free side) instead.
        /// </summary>
        protected bool AllyAheadOfMe()
        {
            if (!player) return false;
            float px = player.position.x, myDx = transform.position.x - px;
            foreach (var o in AllActive)
            {
                if (o == this || o.IsDead || !o.IsAlerted || o.room != room || o.rb == null || o.rb.gravityScale == 0f) continue;
                if (Mathf.Abs(o.transform.position.y - player.position.y) > 1.4f) continue;
                float dx = o.transform.position.x - px;
                if (Mathf.Sign(dx) == Mathf.Sign(myDx) && Mathf.Abs(dx) < Mathf.Abs(myDx)) return true;
            }
            return false;
        }

        // ================================================================== personality

        /// <summary>Small differences rolled at spawn so two of the same enemy never move in lockstep.</summary>
        protected struct Personality
        {
            public float speed;    // × walking speed (0.93–1.07)
            public float range;    // × preferred distances (0.85–1.15)
            public float reaction; // + seconds on reaction beats (0–0.12)
            public float flank;    // how much it likes your other side (0–1)
        }
        protected Personality persona = new() { speed = 1f, range = 1f };

        private static int nextSerial;
        private int serial;

        private void RollPersonality()
        {
            serial = ++nextSerial;
            persona = new Personality
            {
                speed = Random.Range(0.93f, 1.07f),
                range = Random.Range(0.85f, 1.15f),
                reaction = Random.Range(0f, 0.12f),
                flank = Random.value,
            };
        }

        /// <summary>A reaction beat (notice, decide): shorter deeper in the tree, plus this enemy's own delay.</summary>
        protected float ReactionDelay(float baseTime) => baseTime * AIDifficulty.ReactionScale + persona.reaction;

        // ================================================================== spacing

        /// <summary>
        /// Sideways push away from other ground enemies standing in this one's body space (enemy bodies don't collide
        /// with each other, so without this two Rats stack into one). Never pushes off a ledge or into a wall.
        /// </summary>
        protected float SeparationPush()
        {
            if (!IsGrounded || bodyCollider == null || rb == null || rb.gravityScale == 0f) return 0f;
            float push = 0f, myHalf = bodyCollider.bounds.extents.x;
            Vector2 me = transform.position;
            foreach (var o in AllActive)
            {
                if (o == this || o.IsDead || o.bodyCollider == null || o.rb == null || o.rb.gravityScale == 0f) continue;
                Vector2 d = me - (Vector2)o.transform.position;
                if (Mathf.Abs(d.y) > 0.8f) continue;
                float want = myHalf + o.bodyCollider.bounds.extents.x + 0.4f;
                float ax = Mathf.Abs(d.x);
                if (ax >= want) continue;
                float side = ax > 0.02f ? Mathf.Sign(d.x) : (serial > o.serial ? 1f : -1f);
                push += side * (want - ax) / want;
            }
            if (Mathf.Abs(push) < 0.01f) return 0f;
            int dir = push > 0f ? 1 : -1;
            // don't get pushed off a ledge or into a wall
            Vector2 origin = me + new Vector2(dir * (myHalf + 0.25f), 0f);
            if (!Physics2D.Raycast(origin, Vector2.down, 1.6f, standMask) ||
                Physics2D.Raycast(me, Vector2.right * dir, myHalf + 0.3f, groundMask)) return 0f;
            return Mathf.Clamp(push, -1f, 1f) * 2.5f;
        }

        // ================================================================== positions (spots)

        private Vector2 spot;
        private bool hasSpot;
        private float nextSpotAt;
        private static readonly Collider2D[] hazardHits = new Collider2D[6];

        /// <summary>Where it's heading (or standing), for other enemies' spacing.</summary>
        public Vector2 ClaimedSpot => hasSpot ? spot : (Vector2)transform.position;
        protected bool HasSpot => hasSpot;

        /// <summary>Forget the current spot (pick a fresh one next step).</summary>
        protected void ResetSpot() { hasSpot = false; nextSpotAt = 0f; }

        /// <summary>
        /// Go to (and hold) the best reachable spot for these preferences, re-rated about twice a second. Falls back to
        /// heading for your last known position if there's no graph or no spot.
        /// </summary>
        protected Vector2 MoveToSpot(Vector2 v, in SpotPrefs prefs, float speed)
        {
            float now = Time.time;
            if (!IsNavBusy && (now >= nextSpotAt || !hasSpot))
            {
                hasSpot = PickSpot(prefs, out spot);
                nextSpotAt = now + Random.Range(0.45f, 0.7f);
            }
            if (!hasSpot) return player ? NavigateTo(v, lastSeenPos, speed) : v;
            Vector2 feet = Feet;
            bool there = !IsNavBusy && IsGrounded && Mathf.Abs(spot.x - feet.x) < 0.4f && Mathf.Abs(spot.y - feet.y) < 0.5f;
            if (there)
            {
                v.x = Mathf.MoveTowards(v.x, 0f, 40f * Dt) + SeparationPush();
                if (player) FacePlayer();
                return v;
            }
            return NavigateTo(v, spot + Vector2.up * 0.1f, speed);
        }

        /// <summary>Rate every standing spot on the room's surfaces it can reach and pick the best (see <see cref="SpotPrefs"/>).</summary>
        private bool PickSpot(in SpotPrefs p, out Vector2 best)
        {
            best = default;
            NavGraph g = navArea ? navArea.Graph : null;
            if (g == null || !player || bodyCollider == null) return false;
            Vector2 feet = Feet;
            int cur = g.SurfaceAt(feet.x, feet.y);
            if (cur < 0) cur = g.SurfaceAt(feet.x, feet.y, 0.6f);
            if (cur < 0) return false;
            g.Costs(cur, feet.x, navProfile.CanNavigate ? navProfile : default, UsableEdge, out var dist, out var arrive, out _);

            Vector2 pFeet = PlayerFeet, pCenter = PlayerCenter;
            int pSurf = g.SurfaceBelow(pFeet.x, pFeet.y + 0.1f);
            float hw = bodyCollider.bounds.extents.x, eye = bodyCollider.bounds.size.y * 0.6f;
            float minD = p.minDist * persona.range, maxD = p.maxDist * persona.range;
            bool mySideLeft = feet.x < pFeet.x;

            // allies on each side of you (for pincers), not counting this one
            int left = 0, right = 0;
            foreach (var o in AllActive)
            {
                if (o == this || o.IsDead || !o.IsAlerted || o.room != room) continue;
                if (o.ClaimedSpot.x < pFeet.x) left++; else right++;
            }
            float pincer = p.pincer * AIDifficulty.FlankScale * (0.6f + 0.8f * persona.flank);

            float bestScore = float.MinValue;
            foreach (var s in g.Surfaces)
            {
                if (dist[s.Id] == float.MaxValue || s.Width < hw * 1.6f) continue;
                float a = s.xMin + hw + 0.1f, b = s.xMax - hw - 0.1f;
                if (b < a) a = b = (s.xMin + s.xMax) * 0.5f;
                int steps = Mathf.Max(0, Mathf.CeilToInt((b - a) / 1f));
                for (int i = 0; i <= steps + 2; i++)
                {
                    float x;
                    if (i <= steps) x = steps == 0 ? a : Mathf.Lerp(a, b, i / (float)steps);
                    else if (i == steps + 1) { if (s.Id != cur) continue; x = Mathf.Clamp(feet.x, a, b); } // staying put
                    else { if (!hasSpot || Mathf.Abs(spot.y - s.y) > 0.3f || !s.ContainsX(spot.x)) continue; x = spot.x; } // the current spot
                    float score = RateSpot(p, g, s, x, eye, cur, feet, pFeet, pCenter, pSurf, minD, maxD, dist, arrive,
                                           left, right, pincer, mySideLeft);
                    if (score > bestScore) { bestScore = score; best = new Vector2(x, s.y); }
                }
            }
            return bestScore > float.MinValue;
        }

        private float RateSpot(in SpotPrefs p, NavGraph g, NavSurface s, float x, float eye, int cur, Vector2 feet,
                               Vector2 pFeet, Vector2 pCenter, int pSurf, float minD, float maxD, float[] dist, float[] arrive,
                               int left, int right, float pincer, bool mySideLeft)
        {
            float score = 0f;
            var at = new Vector2(x, s.y + eye);

            // distance band
            float d = Vector2.Distance(at, pCenter);
            if (d < minD) score -= (minD - d) * 2f;
            else if (d > maxD) score -= (d - maxD) * 1f;

            // height
            float dy = s.y - pFeet.y;
            float err = Mathf.Max(0f, Mathf.Abs(dy - p.height) - p.heightSlack);
            score -= err * 1.5f;

            // line of sight
            if (p.sight > 0f && !Physics2D.Linecast(at, pCenter, groundMask)) score += p.sight;

            // travel
            float travel = dist[s.Id] + Mathf.Abs(arrive[s.Id] - x);
            score -= travel * p.travel;

            // your surface (chargers)
            if (s.Id == pSurf) score += p.sameSurface;
            // can't walk through you: the far side of you on your own surface is only fine if it's already there
            bool spotLeft = x < pFeet.x;
            if (s.Id == pSurf && cur == pSurf && spotLeft != mySideLeft) score -= 8f;

            // pincers: the side of you with fewer enemies
            int mine = spotLeft ? left : right, other = spotLeft ? right : left;
            if (mine < other) score += pincer;
            else if (mine > other) score -= pincer * 0.5f;

            // spacing from other enemies and where they're going
            if (p.spacing > 0f)
                foreach (var o in AllActive)
                {
                    if (o == this || o.IsDead || o.room != room) continue;
                    float od = Mathf.Min(Vector2.Distance(new Vector2(x, s.y), o.Feet), Vector2.Distance(new Vector2(x, s.y), o.ClaimedSpot));
                    if (od < p.spacing) score -= (p.spacing - od) / p.spacing * 4f;
                }

            // escape routes
            if (p.blockExits > 0f)
            {
                if (AvoidRopeTop(x, s.y, x + 0.01f) != x) score -= p.blockExits;                           // rope top
                if (Mathf.Abs(x - pFeet.x) < 1.4f && dy > 1f && dy < 4.5f) score -= p.blockExits;         // right over you
                bool lipL = x - s.xMin < 1.3f, lipR = s.xMax - x < 1.3f;                                   // the lip you'd climb onto
                if (dy > 0.8f && ((lipL && Mathf.Abs(pFeet.x - s.xMin) < 4f) || (lipR && Mathf.Abs(pFeet.x - s.xMax) < 4f)))
                    score -= p.blockExits * 0.75f;
            }

            // hazards (thorns, spikes): never stand in them
            int n = Physics2D.OverlapCircleNonAlloc(new Vector2(x, s.y + 0.3f), 0.25f, hazardHits);
            for (int i = 0; i < n; i++)
                if (hazardHits[i] && hazardHits[i].GetComponent<Hazard>()) { score -= 20f; break; }

            // stickiness: keep the current spot unless a clearly better one turns up
            if (hasSpot && Mathf.Abs(spot.x - x) < 0.6f && Mathf.Abs(spot.y - s.y) < 0.3f) score += 1f;
            else if (s.Id == cur && Mathf.Abs(x - feet.x) < 0.6f) score += 0.5f;
            return score;
        }

        /// <summary>Dev sandbox "Show enemy paths": a line to the chosen spot (magenta), red over attack-slot holders.</summary>
        private void DrawIntent()
        {
            if (!NavDebug.ShowPaths) return;
            if (hasSpot)
            {
                Vector3 sp = new Vector3(spot.x, spot.y + 0.1f);
                Debug.DrawLine(transform.position, sp, new Color(1f, 0.3f, 1f), Time.fixedDeltaTime);
                Debug.DrawLine(sp + new Vector3(-0.3f, 0f), sp + new Vector3(0.3f, 0f), new Color(1f, 0.3f, 1f), Time.fixedDeltaTime);
            }
            if (AttackTokens.Holds(this) && player)
                Debug.DrawLine(transform.position + Vector3.up * 0.6f, player.position, Color.red, Time.fixedDeltaTime);
        }

    }
}
