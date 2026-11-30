using System;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// The active-item slot. Holds one <see cref="ActiveItemEffect"/> item at a time: picking up another drops the old
    /// one where you stand (walk off and back to swap again). The item button uses it when it's charged; it recharges by
    /// winning fights (<see cref="Room.AnyCleared"/>). Draws a small slot readout at the bottom left.
    /// Added automatically by PlayerStats.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerActiveItem : MonoBehaviour
    {
        private PlayerStats stats;
        private PlayerEffects effects;
        private PlayerInputReader input;
        private Health health;
        private PlayerAnimator animator;
        private GUIStyle style;
        private float flashUntil, nextDeny, nextSandboxCharge;

        public Upgrade Current { get; private set; }
        public int Charge { get; private set; }
        public ActiveItemEffect Effect => Current ? Current.effect as ActiveItemEffect : null;
        public int MaxCharge => Effect ? Effect.roomsToRecharge : 0;
        public bool Ready => Effect && (Timed ? Time.time >= readyAt : Charge >= MaxCharge);
        /// <summary>Recharges on a timer (seconds) instead of by fights.</summary>
        private bool Timed => Effect && Effect.cooldownSeconds > 0f;
        private float readyAt;
        public event Action<Upgrade> Used;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            effects = GetComponent<PlayerEffects>();
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<Health>();
            animator = GetComponent<PlayerAnimator>();
        }

        private void OnEnable()
        {
            if (stats) stats.Changed += Refresh;
            Room.AnyCleared += OnRoomCleared;
        }

        private void OnDisable()
        {
            if (stats) stats.Changed -= Refresh;
            Room.AnyCleared -= OnRoomCleared;
        }

        /// <summary>The newest active item is the one you hold; any older one is dropped.</summary>
        private void Refresh()
        {
            if (stats == null) return;
            Upgrade newest = null;
            foreach (var u in stats.Owned) if (u && u.effect is ActiveItemEffect) newest = u;
            foreach (var u in new System.Collections.Generic.List<Upgrade>(stats.Owned))
            {
                if (u == null || u == newest || !(u.effect is ActiveItemEffect)) continue;
                stats.Remove(u); // re-enters Refresh; harmless
                Drop(u);
            }
            if (newest == Current) return;
            Current = newest;
            Charge = MaxCharge; // a new active item arrives charged
            readyAt = 0f;
            flashUntil = Time.time + 1f;
        }

        private void Drop(Upgrade u)
        {
            var run = RunManager.Instance;
            if (run == null || run.PickupPrefab == null) return;
            var go = Instantiate(run.PickupPrefab, transform.position + Vector3.up * 0.6f, Quaternion.identity);
            if (go.TryGetComponent(out UpgradePickup pickup))
            {
                pickup.Setup(u, 0);
                pickup.ignoreUntil = Time.time + 1.5f;
            }
            DebugHUD.Message($"Dropped {u.displayName} (walk back over it to swap)");
        }

        private void OnRoomCleared(Room room)
        {
            if (!Effect || Timed || Charge >= MaxCharge) return;
            Charge++;
            if (Charge >= MaxCharge)
            {
                flashUntil = Time.time + 1f;
                Sfx.Play("ki_orb", 0.8f, 0f, 0.8f);
                FxSprite.Ring((Vector2)transform.position + Vector2.up * 0.6f, 1.2f, new Color(0.7f, 1f, 0.8f, 0.9f), 0.3f);
                DebugHUD.Message($"{Current.displayName} is ready [E]");
            }
        }

        private void Update()
        {
            if (Time.timeScale == 0f || (health && health.IsDead) || input == null || !input.enabled) return;
            if (!Effect) { input.ConsumeItem(0.12f); return; }
            // Dev Sandbox (no run, no rooms to clear): recharge one pip every few seconds so items can be tested
            if (RunManager.Instance == null && Charge < MaxCharge && Time.time >= nextSandboxCharge)
            {
                nextSandboxCharge = Time.time + 4f;
                Charge++;
            }
            if (!input.ConsumeItem(0.12f)) return;
            if (!Ready)
            {
                if (Time.time > nextDeny)
                {
                    nextDeny = Time.time + 0.6f;
                    Sfx.Play("deny");
                    DebugHUD.Message(Timed ? $"{Current.displayName}: recharging" : $"{Current.displayName}: recharging ({Charge}/{MaxCharge} fights)");
                }
                return;
            }
            if (!Effect.Use(effects ? effects.Context : null)) return;
            Charge = 0;
            if (Timed) readyAt = Time.time + Effect.cooldownSeconds;
            if (animator) animator.PlayAction("throw");
            Used?.Invoke(Current);
        }

        private void OnGUI()
        {
            if (!Effect || Time.timeScale == 0f) return;
            float s = Screen.height / 540f;
            style ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            style.fontSize = Mathf.RoundToInt(13 * s);
            var r = new Rect(12 * s, Screen.height - 34 * s, 360 * s, 24 * s);
            if (Current.icon && Current.icon.texture)
            {
                // the item's icon in front of the slot text
                var ir = new Rect(r.x, r.y - 2f * s, 26f * s, 26f * s);
                Texture2D tex = Current.icon.texture;
                Rect tr = Current.icon.textureRect;
                GUI.DrawTextureWithTexCoords(ir, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
                r.x += 30f * s;
            }
            string pips = Timed ? (Ready ? "" : $"{Mathf.Max(0f, readyAt - Time.time):0.0}s")
                                : new string('●', Mathf.Min(Charge, MaxCharge)) + new string('○', Mathf.Max(0, MaxCharge - Charge));
            bool flash = Time.time < flashUntil && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f;
            style.normal.textColor = Ready ? (flash ? Color.white : new Color(0.7f, 1f, 0.8f)) : new Color(0.75f, 0.75f, 0.8f);
            GUI.Label(r, $"[E] {Current.displayName}  {pips}{(Ready ? "  READY" : "")}", style);
        }
    }
}
