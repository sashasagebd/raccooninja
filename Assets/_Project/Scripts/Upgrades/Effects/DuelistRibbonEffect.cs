using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// DUELIST'S RIBBON (Uncommon, Riposte). Every parry in a row adds +<see cref="perParry"/> damage (all your
    /// damage) until you get hit, up to <see cref="maxStreak"/> parries. A red ribbon on your back grows with the streak.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Duelist's Ribbon", fileName = "Effect_DuelistRibbon")]
    public class DuelistRibbonEffect : UpgradeEffect
    {
        public float perParry = 0.2f;
        public int maxStreak = 5;
        public Color color = new(0.9f, 0.2f, 0.22f, 1f);

        private class RuntimeState { public int streak; public SpriteRenderer ribbon; }

        public override void OnParry(EffectContext ctx, int stacks, DamageInfo parried)
        {
            var st = ctx.State<RuntimeState>(this);
            st.streak = Mathf.Min(maxStreak, st.streak + 1);
            if (st.streak == maxStreak) FxSprite.Ring(ctx.Position + Vector2.up * 0.8f, 1.2f, color, 0.25f);
        }

        public override void OnPlayerDamaged(EffectContext ctx, int stacks, DamageInfo info)
        {
            var st = ctx.State<RuntimeState>(this);
            if (st.streak > 0) FxSprite.Spawn(ProceduralSprites.SoftCircle, ctx.Position + Vector2.up, Vector2.one * 0.8f,
                                              Vector2.one * 0.2f, color, 0.25f);
            st.streak = 0;
        }

        public override float DamageMultiplier(EffectContext ctx, int stacks, Health target, DamageKind kind) =>
            1f + perParry * ctx.State<RuntimeState>(this).streak;

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (newStacks == 0 && st.ribbon) Destroy(st.ribbon.gameObject);
        }

        public override void OnUpdate(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (!st.ribbon)
            {
                var go = new GameObject("DuelistRibbon");
                go.transform.SetParent(ctx.Controller.transform, false);
                st.ribbon = go.AddComponent<SpriteRenderer>();
                st.ribbon.sprite = ProceduralSprites.Square;
                st.ribbon.color = color;
                st.ribbon.sortingOrder = -1; // behind the raccoon
            }
            st.ribbon.enabled = st.streak > 0;
            if (st.streak == 0) return;
            int f = ctx.Controller.Facing;
            float len = 0.35f + 0.25f * st.streak;
            float flutter = Mathf.Sin(Time.time * 9f) * 10f;
            st.ribbon.transform.localPosition = new Vector3(-f * (0.3f + len * 0.5f), 1.05f, 0f);
            st.ribbon.transform.localRotation = Quaternion.Euler(0f, 0f, f * (8f + flutter));
            st.ribbon.transform.localScale = new Vector3(len, 0.14f, 1f);
        }

        public override string Describe(int stacks) => $"+{perParry:P0} damage per parry in a row (max {maxStreak}) until you're hit";

        public override string Status(EffectContext ctx, int stacks)
        {
            int s = ctx.State<RuntimeState>(this).streak;
            return $"Duelist's Ribbon: {s} parr{(s == 1 ? "y" : "ies")}, +{perParry * s:P0}";
        }
    }
}
