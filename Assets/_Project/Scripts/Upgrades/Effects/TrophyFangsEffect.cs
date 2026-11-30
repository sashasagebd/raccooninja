using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// TROPHY FANGS (Uncommon, grows over the run). Each different enemy type you kill this run adds a fang: +4% damage
    /// each (all your damage), and +15% for a boss. Kinds killed before you picked it up don't count. About 20 types
    /// across the Canopy and Trunk, so a long run reaches roughly +80%. The count shows on the HUD.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Trophy Fangs", fileName = "Effect_TrophyFangs")]
    public class TrophyFangsEffect : UpgradeEffect
    {
        public float perType = 0.04f;
        public float perBoss = 0.15f;
        public Color color = new(1f, 0.95f, 0.8f, 0.95f);

        private class RuntimeState { public readonly HashSet<System.Type> kinds = new(); public int normal, bosses; }

        public override void OnKill(EffectContext ctx, int stacks, Health target)
        {
            var enemy = target ? target.GetComponentInParent<EnemyBase>() : null;
            if (enemy == null) return;
            var st = ctx.State<RuntimeState>(this);
            if (!st.kinds.Add(enemy.GetType())) return;
            if (enemy.IsBoss) st.bosses++; else st.normal++;
            FxSprite.Spawn(ProceduralSprites.Crescent, (Vector2)target.transform.position + Vector2.up * 0.6f,
                           Vector2.one * 0.3f, Vector2.one * 0.9f, color, 0.35f, 90f);
            Sfx.Play("shiny", 0.7f, 0.05f, 0.8f);
            DebugHUD.Message($"New trophy fang: {Bonus(st):+0%} damage", 1.5f);
        }

        private float Bonus(RuntimeState st) => perType * st.normal + perBoss * st.bosses;

        public override float DamageMultiplier(EffectContext ctx, int stacks, Health target, DamageKind kind) =>
            1f + Bonus(ctx.State<RuntimeState>(this));

        public override string Describe(int stacks) => $"+{perType:P0} damage per enemy type killed this run (+{perBoss:P0} per boss)";

        public override string HudText(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            return $"Trophy Fangs {st.kinds.Count}: +{Bonus(st):P0}";
        }

        public override string Status(EffectContext ctx, int stacks) => HudText(ctx, stacks);
    }
}
