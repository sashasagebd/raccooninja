using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// TAIKO DRUM (Legendary, combo). Every slash hit you land without getting hurt adds a beat. Every 5 beats: +10%
    /// damage and attack speed, up to +50% at 25 beats. At full combo every slash also sends out a small shockwave
    /// ring (35% slash, radius 2). Getting hit breaks the drum: back to 0. A drum on your back fills up as you go.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Taiko Drum", fileName = "Effect_TaikoDrum")]
    public class TaikoDrumEffect : UpgradeEffect
    {
        public int beatsPerLevel = 5;
        public int maxLevel = 5;
        public float perLevel = 0.1f;
        public float ringDamage = 0.35f;
        public float ringRadius = 2f;
        public Color color = new(0.95f, 0.35f, 0.25f, 1f);

        private class RuntimeState { public int beats; public SpriteRenderer drum, fill; }

        private int Level(RuntimeState st) => Mathf.Min(maxLevel, st.beats / beatsPerLevel);
        private int MaxBeats => beatsPerLevel * maxLevel;

        public override void OnHitLanded(EffectContext ctx, int stacks, Health target)
        {
            var st = ctx.State<RuntimeState>(this);
            if (st.beats >= MaxBeats || !EffectContext.IsEnemy(target)) return;
            int before = Level(st);
            st.beats++;
            if (Level(st) > before)
            {
                bool full = Level(st) == maxLevel;
                FxSprite.Ring(ctx.Position + Vector2.up * 0.9f, full ? 1.8f : 1.1f, color, full ? 0.3f : 0.2f);
                Sfx.Play("bell", full ? 0.8f : 0.5f, 0.02f, full ? 0.6f : 0.5f + 0.06f * Level(st)); // a low boom
                if (full) CameraShake.Add(0.15f);
            }
            Sync(ctx, st);
        }

        public override void OnSlash(EffectContext ctx, int stacks, AttackDirection direction)
        {
            var st = ctx.State<RuntimeState>(this);
            if (Level(st) < maxLevel) return;
            Vector2 dir = direction switch
            {
                AttackDirection.Up => Vector2.up,
                AttackDirection.Down => Vector2.down,
                _ => new Vector2(ctx.Controller.Facing, 0f),
            };
            Vector2 at = ctx.Position + Vector2.up * 0.5f + dir * 1f;
            FxSprite.Ring(at, ringRadius, color, 0.18f);
            ctx.DamageCircle(at, ringRadius, ringDamage, 4f);
        }

        public override void OnPlayerDamaged(EffectContext ctx, int stacks, DamageInfo info)
        {
            var st = ctx.State<RuntimeState>(this);
            if (st.beats == 0) return;
            if (st.beats >= beatsPerLevel)
            {
                Sfx.Play("break", 1f, 0.02f, 0.6f); // the drum skin tears
                FxSprite.Spawn(ProceduralSprites.SoftCircle, ctx.Position + Vector2.up * 0.9f, Vector2.one * 1.2f,
                               Vector2.one * 0.2f, color, 0.3f);
            }
            st.beats = 0;
            Sync(ctx, st);
        }

        private void Sync(EffectContext ctx, RuntimeState st)
        {
            if (ctx.Combat) ctx.Combat.BonusAttackSpeed = perLevel * Level(st);
        }

        public override float DamageMultiplier(EffectContext ctx, int stacks, Health target, DamageKind kind) =>
            1f + perLevel * Level(ctx.State<RuntimeState>(this));

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            if (newStacks > 0) return;
            var st = ctx.State<RuntimeState>(this);
            if (ctx.Combat) ctx.Combat.BonusAttackSpeed = 0f;
            if (st.drum) Destroy(st.drum.gameObject);
        }

        public override void OnUpdate(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (!st.drum)
            {
                var go = new GameObject("TaikoDrum");
                go.transform.SetParent(ctx.Controller.transform, false);
                st.drum = go.AddComponent<SpriteRenderer>();
                st.drum.sprite = ProceduralSprites.SoftCircle;
                st.drum.color = new Color(0.35f, 0.2f, 0.15f, 0.9f);
                st.drum.sortingOrder = -2; // behind the raccoon
                var f = new GameObject("Fill");
                f.transform.SetParent(go.transform, false);
                st.fill = f.AddComponent<SpriteRenderer>();
                st.fill.sprite = ProceduralSprites.SoftCircle;
                st.fill.sortingOrder = -1;
            }
            int lvl = Level(st);
            st.drum.enabled = st.beats > 0;
            st.drum.transform.localPosition = new Vector3(-ctx.Controller.Facing * 0.35f, 0.95f, 0f);
            float beatPulse = lvl == maxLevel ? 1f + 0.08f * Mathf.Sin(Time.time * 14f) : 1f;
            st.drum.transform.localScale = Vector3.one * 0.6f * beatPulse;
            float t = st.beats / (float)MaxBeats;
            st.fill.transform.localScale = Vector3.one * Mathf.Lerp(0.15f, 0.85f, t);
            st.fill.color = Color.Lerp(new Color(1f, 0.8f, 0.5f, 0.9f), color, t);
        }

        public override string Describe(int stacks) =>
            $"Every {beatsPerLevel} hits without getting hurt: +{perLevel:P0} damage and attack speed (max +{perLevel * maxLevel:P0}); at max, slashes send a shockwave";

        public override string HudText(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (st.beats == 0) return null;
            return Level(st) == maxLevel ? $"Taiko Drum: FULL +{perLevel * maxLevel:P0}" : $"Taiko Drum {st.beats}/{MaxBeats}: +{perLevel * Level(st):P0}";
        }

        public override string Status(EffectContext ctx, int stacks) => HudText(ctx, stacks) ?? "Taiko Drum: 0 beats";
    }
}
