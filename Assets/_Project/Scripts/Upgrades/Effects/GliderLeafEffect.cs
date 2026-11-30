using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// GLIDER LEAF (Uncommon, Pogo). Hold Jump while falling to glide down slowly; air currents push you twice as far
    /// while gliding. The movement is in <see cref="PlayerController"/> (StatType.Glide); this shows the leaf.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Glider Leaf", fileName = "Effect_GliderLeaf")]
    public class GliderLeafEffect : UpgradeEffect
    {
        public Color leafColor = new(0.45f, 0.75f, 0.3f, 1f);

        private class RuntimeState { public SpriteRenderer leaf; }

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (newStacks == 0 && st.leaf) Destroy(st.leaf.gameObject);
        }

        public override void OnUpdate(EffectContext ctx, int stacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (!st.leaf)
            {
                var go = new GameObject("GliderLeaf");
                go.transform.SetParent(ctx.Controller.transform, false);
                st.leaf = go.AddComponent<SpriteRenderer>();
                st.leaf.sprite = ProceduralSprites.SoftCircle;
                st.leaf.color = leafColor;
                st.leaf.sortingOrder = 7;
            }
            bool gliding = ctx.Controller.IsGliding;
            st.leaf.enabled = gliding;
            if (!gliding) return;
            float sway = Mathf.Sin(Time.time * 6f) * 8f;
            st.leaf.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            st.leaf.transform.localRotation = Quaternion.Euler(0f, 0f, sway);
            st.leaf.transform.localScale = new Vector3(2f, 0.5f, 1f);
        }

        public override string Describe(int stacks) => "Hold Jump while falling to glide; air currents carry you twice as far";
    }
}
