using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Runs the behaviors (UpgradeEffects) of owned items. Counts stacks per effect from PlayerStats
    /// and forwards gameplay events (dash, pogo, landing, parry, hits, kills) to them.
    /// Added automatically by PlayerStats if missing.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerEffects : MonoBehaviour
    {
        public EffectContext Context { get; private set; }

        private PlayerStats stats;
        private PlayerController controller;
        private PlayerCombat combat;
        private Health health;

        private readonly Dictionary<UpgradeEffect, int> stacks = new();
        private readonly List<UpgradeEffect> active = new();
        private UpgradeEffect[] snapshot = System.Array.Empty<UpgradeEffect>();

        public int StacksOf(UpgradeEffect effect) => effect != null && stacks.TryGetValue(effect, out int n) ? n : 0;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            controller = GetComponent<PlayerController>();
            combat = GetComponent<PlayerCombat>();
            health = GetComponent<Health>();
            Context = new EffectContext(this, controller, combat, stats, health);
        }

        private void OnEnable()
        {
            if (stats) stats.Changed += Rebuild;
            if (controller)
            {
                controller.DashStarted += OnDashStarted;
                controller.DashEnded += OnDashEnded;
                controller.Landed += OnLanded;
            }
            if (combat)
            {
                combat.Pogoed += OnPogo;
                combat.AttackStarted += OnSlash;
                combat.ParrySucceeded += OnParry;
                combat.HitLanded += OnHitLanded;
                combat.OutgoingDamageModifier = SlashModifier;
            }
            if (health) health.Damaged += OnPlayerDamaged;
            Rebuild();
        }

        private void OnDisable()
        {
            if (stats) stats.Changed -= Rebuild;
            if (controller)
            {
                controller.DashStarted -= OnDashStarted;
                controller.DashEnded -= OnDashEnded;
                controller.Landed -= OnLanded;
            }
            if (combat)
            {
                combat.Pogoed -= OnPogo;
                combat.AttackStarted -= OnSlash;
                combat.ParrySucceeded -= OnParry;
                combat.HitLanded -= OnHitLanded;
                if (combat.OutgoingDamageModifier == SlashModifier) combat.OutgoingDamageModifier = null;
            }
            if (health) health.Damaged -= OnPlayerDamaged;
            // Let effects clean up (e.g. restore collisions).
            foreach (var e in active) e.OnStacksChanged(Context, stacks[e], 0);
            stacks.Clear();
            active.Clear();
            snapshot = System.Array.Empty<UpgradeEffect>();
        }

        /// <summary>Recount stacks from owned items and notify effects whose count changed.</summary>
        private void Rebuild()
        {
            if (stats == null || Context == null) return;
            var counts = new Dictionary<UpgradeEffect, int>();
            foreach (var u in stats.Owned)
            {
                if (u == null || u.effect == null) continue;
                counts.TryGetValue(u.effect, out int n);
                counts[u.effect] = n + 1;
            }
            // Ringtail Talisman: +N stacks to every OTHER effect item you own (stat-only items are unaffected).
            int bonus = 0;
            foreach (var kv in counts) if (kv.Key.BoostsOtherEffects) bonus += kv.Value;
            if (bonus > 0)
                foreach (var e in new List<UpgradeEffect>(counts.Keys))
                    if (!e.BoostsOtherEffects) counts[e] += bonus;

            foreach (var e in active.ToArray())
            {
                if (counts.ContainsKey(e)) continue;
                int old = stacks[e];
                stacks.Remove(e);
                active.Remove(e);
                e.OnStacksChanged(Context, old, 0);
                Context.ClearState(e);
            }
            foreach (var kv in counts)
            {
                stacks.TryGetValue(kv.Key, out int old);
                if (old == kv.Value) continue;
                stacks[kv.Key] = kv.Value;
                if (old == 0) active.Add(kv.Key);
                kv.Key.OnStacksChanged(Context, old, kv.Value);
            }
            snapshot = active.ToArray();
        }

        private void Update()
        {
            if (Time.timeScale == 0f || (health && health.IsDead)) return;
            foreach (var e in snapshot) e.OnUpdate(Context, stacks[e]);
        }

        private void FixedUpdate()
        {
            if (controller == null || !controller.IsDashing) return;
            foreach (var e in snapshot) e.OnDashTick(Context, stacks[e]);
        }

        // ---------------------------------------------------------------- event forwarding

        private void OnDashStarted(int dir) { foreach (var e in snapshot) e.OnDashStarted(Context, stacks[e], dir); }
        private void OnDashEnded() { foreach (var e in snapshot) e.OnDashEnded(Context, stacks[e]); }
        private void OnLanded(float speed) { foreach (var e in snapshot) e.OnLanded(Context, stacks[e], speed); }
        private void OnPogo(Vector2 pos) { foreach (var e in snapshot) e.OnPogo(Context, stacks[e], pos); }
        private void OnSlash(AttackDirection dir) { foreach (var e in snapshot) e.OnSlash(Context, stacks[e], dir); }
        private void OnParry(DamageInfo info) { foreach (var e in snapshot) e.OnParry(Context, stacks[e], info); }

        private void OnHitLanded(Health target)
        {
            foreach (var e in snapshot) e.OnHitLanded(Context, stacks[e], target);
            RaiseProcHit(new ProcHit { Target = target, Coefficient = 1f, Depth = 0 });
            if (target && target.IsDead) NotifyKill(target);
        }

        /// <summary>Give chance-based items a shot at this hit (slashes, and ripples from Ripple Charm).</summary>
        public void RaiseProcHit(ProcHit hit)
        {
            if (hit.Target == null) return;
            foreach (var e in snapshot) e.OnProcHit(Context, stacks[e], hit);
        }

        private void OnPlayerDamaged(DamageInfo info)
        {
            foreach (var e in snapshot) e.OnPlayerDamaged(Context, stacks[e], info);
        }

        public void NotifyKill(Health target)
        {
            foreach (var e in snapshot) e.OnKill(Context, stacks[e], target);
        }

        // ---------------------------------------------------------------- damage

        private float SlashModifier(Health target, AttackDirection dir) => DamageMultiplier(target, dir switch
        {
            AttackDirection.Up => DamageKind.SlashUp,
            AttackDirection.Down => DamageKind.SlashDown,
            _ => DamageKind.SlashSide,
        });

        /// <summary>Product of every active effect's multiplier for this target and damage kind.</summary>
        public float DamageMultiplier(Health target, DamageKind kind)
        {
            float m = 1f;
            foreach (var e in snapshot) m *= e.DamageMultiplier(Context, stacks[e], target, kind);
            return m;
        }

        /// <summary>Item counters for the HUD (under the Ki bar).</summary>
        public IEnumerable<string> HudLines()
        {
            foreach (var e in snapshot)
            {
                string s = e.HudText(Context, stacks[e]);
                if (!string.IsNullOrEmpty(s)) yield return s;
            }
        }

        /// <summary>Live status lines for the dev panel.</summary>
        public IEnumerable<string> StatusLines()
        {
            foreach (var e in snapshot)
            {
                string s = e.Status(Context, stacks[e]);
                if (!string.IsNullOrEmpty(s)) yield return s;
            }
        }
    }
}
