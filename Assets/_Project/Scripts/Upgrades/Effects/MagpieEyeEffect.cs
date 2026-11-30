using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// MAGPIE'S EYE (Common). Enemies you kill drop +1 shiny. Elites you kill leave a small item totem (one item,
    /// the floor's odds).
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Magpie's Eye", fileName = "Effect_MagpieEye")]
    public class MagpieEyeEffect : UpgradeEffect
    {
        public int extraShinies = 1;

        public override void OnKill(EffectContext ctx, int stacks, Health target)
        {
            var e = target ? target.GetComponent<EnemyBase>() : null;
            if (e == null) return;
            var run = RunManager.Instance;
            if (run) run.AddShinies(extraShinies);
            FxSprite.Ring((Vector2)e.transform.position + Vector2.up * 0.6f, 0.5f, new Color(1f, 0.85f, 0.3f, 0.9f), 0.15f);
            if (!e.IsElite || run == null) return;
            // an elite's hoard: a one-item totem where it fell
            var room = e.GetComponentInParent<Room>();
            ItemTotem.Spawn(e.transform.position + Vector3.up * 0.5f, room ? room.transform : null, run.UpgradePool,
                            Random.Range(1, int.MaxValue), run.FloorIndex, "Magpie's find", rise: true, choices: 1);
            DebugHUD.Message("The elite dropped something shiny!", 1.2f);
        }

        public override string Describe(int stacks) => $"+{extraShinies} shiny per kill; elites leave an item";
    }
}
