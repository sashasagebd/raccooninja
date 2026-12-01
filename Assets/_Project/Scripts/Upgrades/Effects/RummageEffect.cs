using System;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// RACCOON'S RUMMAGE (Uncommon, General, loot). Winning a fight has a 25% chance to turn up a find (a few shinies,
    /// or a Ki orb); breaking a secret wall always does. Once per floor, the first fight you win leaves a TRASH PILE:
    /// press Up in it to dig out a random Common item you don't own yet.
    /// </summary>
    [CreateAssetMenu(menuName = "Raccooninja/Effects/Raccoon's Rummage", fileName = "Effect_Rummage")]
    public class RummageEffect : UpgradeEffect
    {
        public float findChance = 0.25f;
        public float kiFind = 10f; // Dec 2026: halved (was 20) with the auto-heal

        private class RuntimeState
        {
            public Action<Room> onCleared;
            public Action<Vector2> onBroken;
            public int pileFloor = int.MinValue;
        }

        public override void OnStacksChanged(EffectContext ctx, int oldStacks, int newStacks)
        {
            var st = ctx.State<RuntimeState>(this);
            if (oldStacks == 0 && newStacks > 0)
            {
                st.onCleared = room => OnCleared(ctx, st, room);
                st.onBroken = pos => Find(ctx, pos, null);
                Room.AnyCleared += st.onCleared;
                BreakableWall.AnyBroken += st.onBroken;
            }
            else if (newStacks == 0)
            {
                if (st.onCleared != null) Room.AnyCleared -= st.onCleared;
                if (st.onBroken != null) BreakableWall.AnyBroken -= st.onBroken;
                st.onCleared = null;
                st.onBroken = null;
            }
        }

        private void OnCleared(EffectContext ctx, RuntimeState st, Room room)
        {
            if (room == null || ctx.Controller == null) return;
            Vector2 spot = FloorSpot(room);
            int floor = RunManager.Instance ? RunManager.Instance.FloorIndex : 0;
            if (st.pileFloor != floor && (room.Type == RoomType.Combat || room.Type == RoomType.Challenge))
            {
                st.pileFloor = floor;
                TrashPile.Spawn(spot, room.transform, ctx);
                DebugHUD.Message("A trash pile... worth a rummage? [Up]");
            }
            else if (ctx.Roll(findChance)) Find(ctx, spot, room.transform);
        }

        /// <summary>A little something: three shinies (65%) or a Ki orb (35%), with a puff of debris.</summary>
        public void Find(EffectContext ctx, Vector2 at, Transform parent)
        {
            if (ctx == null) return;
            for (int i = 0; i < 6; i++)
                FxSprite.Spawn(ProceduralSprites.Square, at + UnityEngine.Random.insideUnitCircle * 0.6f + Vector2.up * 0.4f,
                               Vector2.one * 0.2f, Vector2.one * 0.05f, new Color(0.55f, 0.45f, 0.35f, 1f), 0.35f,
                               UnityEngine.Random.Range(0f, 90f));
            if (UnityEngine.Random.value < 0.65f)
                for (int i = 0; i < 3; i++)
                    ShinyPickup.Spawn(at + new Vector2((i - 1) * 0.6f, 0.6f), parent, UnityEngine.Random.Range(1, 3));
            else KiOrb.Spawn(at + Vector2.up * 0.6f, ctx, kiFind);
            Sfx.Play("shiny", 0.8f);
        }

        /// <summary>On the floor under the room's reward point (or its center).</summary>
        private static Vector2 FloorSpot(Room room)
        {
            Vector2 p = room.RewardSpawn ? (Vector2)room.RewardSpawn.position : room.Bounds.center;
            var hit = Physics2D.Raycast(p, Vector2.down, 12f, LayerMask.GetMask("Ground"));
            return hit ? hit.point : p;
        }

        public override string Describe(int stacks) =>
            $"{findChance:P0} per fight won: a find. Secret walls always. One trash pile per floor (a Common item)";
    }
}
