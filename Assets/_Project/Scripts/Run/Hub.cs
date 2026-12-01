using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// The lobby (the Crown Nest, GameDesign §3 "The hub"): a hand-painted room prefab (HandRoom tilemaps, baked like any
    /// room, but shelved so it's never on a floor). The RunManager spawns it when the scene loads (and after a death or a
    /// win); walking off the drop-off edge (<see cref="HubDrop"/>) starts the run. NPCs and stations go in the
    /// <see cref="HubSlot"/>s. Built by *Raccooninja ▸ Build Hub (Crown Nest)*.
    /// </summary>
    [RequireComponent(typeof(RoomTemplate2))]
    public class Hub : MonoBehaviour
    {
        [Header("Look (warm golden hour: the safe place)")]
        public Color lightColor = new(1f, 0.88f, 0.7f);
        [Min(0f)] public float lightIntensity = 1.05f;
        [Tooltip("Camera clear color behind everything (used when there's no parallax background).")]
        public Color skyColor = new(0.96f, 0.7f, 0.45f);

        private RoomTemplate2 template;
        private RoomTemplate2 Template => template ? template : template = GetComponent<RoomTemplate2>();

        /// <summary>World rect of the room (the camera stays inside it).</summary>
        public Rect Bounds => new((Vector2)transform.position, Template.SizeInUnits);

        public Vector2 Spawn => Template.playerSpawn
            ? (Vector2)Template.playerSpawn.position
            : (Vector2)transform.position + new Vector2(Template.SizeInUnits.x * 0.5f, 2.5f);

        /// <summary>Turns off the room's own full-size background (when a parallax background is shown instead).</summary>
        public void HideBackdrop()
        {
            var bg = transform.Find("Background");
            if (bg && bg.TryGetComponent(out SpriteRenderer sr)) sr.enabled = false;
        }

        /// <summary>Unlock ids that fill a station slot (NPCs are found by their HubNpcDef instead).</summary>
        public const string TrainingDummyId = "TrainingDummy";

        private void Start() => FillSlots();

        /// <summary>Put every unlocked NPC / station in its slot (the rest keep their tarp-covered crate).</summary>
        private void FillSlots()
        {
            var defs = Resources.LoadAll<HubNpcDef>("HubNpcs");
            foreach (var slot in GetComponentsInChildren<HubSlot>())
            {
                if (slot.Filled) continue;
                if (slot.id == Workbench.SlotId) // Tinker's: there once Tinker is
                {
                    if (!SaveFile.IsUnlocked(TinkerCage.UnlockId)) continue;
                    Workbench.Spawn(slot.transform);
                    slot.Fill();
                    continue;
                }
                if (!SaveFile.IsUnlocked(slot.id)) continue;
                if (slot.id == TrainingDummyId)
                {
                    TrainingDummy.Spawn(slot.transform);
                    slot.Fill();
                    continue;
                }
                HubNpcDef def = null;
                foreach (var d in defs) if (d && d.id == slot.id) { def = d; break; }
                if (def == null) { Debug.LogWarning($"Hub: \"{slot.id}\" is unlocked but has no HubNpcDef (Build Hub makes them)."); continue; }
                HubNpc.Spawn(def, slot.transform);
                slot.Fill();
            }
        }

        private void Update()
        {
            // safety net: fell out of the nest some other way than the drop-off hole
            var run = RunManager.Instance;
            if (run && run.InHub && run.Player && run.Player.transform.position.y < transform.position.y - 8f) run.LeaveHub();
        }
    }
}
