using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// WALL SLAM (bridge: knockback → stagger). Enemies your hits knock into a wall are staggered
    /// (×2 damage, no contact damage, Exploit Weakness applies).
    /// First copy: 0.6 s. Each extra copy: +0.2 s. Combines with Heavy Paws (more slams),
    /// Exploit Weakness and Counter-Slash.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Wall Slam", fileName = "Effect_WallSlam")]
    public class WallSlamEffect : UpgradeEffect
    {
        [Header("Stacking (stagger seconds)")]
        public float durationFirst = 0.6f;
        public float durationPerExtra = 0.2f;
        public float damageMultiplier = 2f;
        public Color color = new(0.7f, 0.8f, 1f, 0.9f);

        private class RuntimeState
        {
            public int stacks;
            public System.Action<EnemyBase, float> handler;
        }

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            var st = ctx.State<RuntimeState>(this);
            st.stacks = newStacks;
            if (oldStacks == 0 && newStacks > 0)
            {
                st.handler = (enemy, speed) =>
                {
                    if (enemy == null || enemy.IsDead) return;
                    enemy.Stagger(Stacking.Value(durationFirst, durationPerExtra, st.stacks), damageMultiplier);
                    FxSprite.Ring(enemy.transform.position, 1.2f, color, 0.2f);
                    CameraShake.Add(0.15f);
                };
                EnemyBase.SlammedIntoWall += st.handler;
            }
            else if (newStacks == 0 && st.handler != null)
            {
                EnemyBase.SlammedIntoWall -= st.handler;
                st.handler = null;
            }
        }

        public override string Describe(int stacks) => $"{Stacking.Value(durationFirst, durationPerExtra, stacks):0.0} s stagger on wall impact";

        public override string Status(EffectContext ctx, int stacks) =>
            $"Wall Slam: stagger {Stacking.Value(durationFirst, durationPerExtra, stacks):0.0}s on wall impact";
    }
}
