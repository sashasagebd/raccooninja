using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Raccooninja
{
    /// <summary>
    /// Temporary IMGUI HUD for greybox testing: masks, Ki, floor, shinies, upgrades, messages,
    /// and a minimap of the current floor. Replace with a real UI later.
    /// </summary>
    public class DebugHUD : MonoBehaviour
    {
        [SerializeField] private bool showControls = true;
        [SerializeField] private bool showMinimap = true;

        private static readonly List<(string text, float until)> messages = new();
        private PlayerCombat combat;
        private Health health;
        private PlayerStats stats;
        private GUIStyle style;
        private Texture2D pixel;

        public static void Message(string text, float duration = 3f)
        {
            messages.Add((text, Time.unscaledTime + duration));
            Debug.Log(text);
        }

        private void Start()
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player == null) return;
            combat = player.GetComponent<PlayerCombat>();
            health = player.GetComponent<Health>();
            stats = player.GetComponent<PlayerStats>();
            pixel = Texture2D.whiteTexture;
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var kb = Keyboard.current;
            // F1, or ` (backquote) for laptops where F1 is a media key
            if (kb != null && (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame))
            {
                DevSettings.InfiniteHealth = !DevSettings.InfiniteHealth;
                Message(DevSettings.InfiniteHealth ? "Infinite health ON (F1 / `)" : "Infinite health OFF (F1 / `)", 1.5f);
            }
#endif
            if (health) health.InfiniteHealth = DevSettings.InfiniteHealth;
        }

        private void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, richText = true };
            var run = RunManager.Instance;

            GUILayout.BeginArea(new Rect(16, 12, 520, 400));
            if (health)
            {
                Rect row = GUILayoutUtility.GetRect(health.Max * 26f, 24f);
                for (int i = 0; i < health.Max; i++)
                {
                    var mask = new Rect(row.x + i * 26f, row.y, 20f, 20f);
                    Fill(mask, Color.white);
                    if (i >= health.Current) Fill(new Rect(mask.x + 3, mask.y + 3, 14, 14), new Color(0.1f, 0.1f, 0.12f));
                }
                GUILayout.Space(4);
            }
            if (combat)
            {
                Rect r = GUILayoutUtility.GetRect(200, 12);
                r.width = 200;
                Fill(r, new Color(0, 0, 0, 0.6f));
                Fill(new Rect(r.x, r.y, r.width * combat.Ki / combat.MaxKi, r.height), new Color(0.6f, 0.85f, 1f));
                if (combat.IsFocusing)
                    Fill(new Rect(r.x, r.y + 14, r.width * combat.FocusProgress, 4), Color.white);
                GUILayout.Space(8);
            }
            if (DevSettings.InfiniteHealth)
                GUILayout.Label("<size=13><color=#7fffb0>INFINITE HEALTH (F1 / `)</color></size>", style);
            if (run)
                GUILayout.Label($"Floor {run.FloorIndex + 1}/{run.FloorCount}   Shinies {run.Shinies}   Seed {run.Seed}", style);
            if (stats && stats.Owned.Count > 0)
            {
                var names = new StringBuilder();
                foreach (var u in stats.Owned) names.Append(u.displayName).Append(", ");
                GUILayout.Label($"<size=14>{names.ToString().TrimEnd(',', ' ')}</size>", style);
            }
            if (showControls)
                GUILayout.Label("<size=13><color=#aaaaaa>Move WASD/Arrows · Jump Space/Z · Attack J/X/LMB · " +
                                "Dash Shift/C · Parry K/V/RMB · Focus (hold) F/Q\n" +
                                "Down+Attack in air = pogo. Parry white-flash attacks; dodge red ones.</color></size>", style);
            GUILayout.EndArea();

            messages.RemoveAll(m => Time.unscaledTime > m.until);
            float y = Screen.height * 0.25f;
            var center = new GUIStyle(style) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            foreach (var m in messages)
            {
                GUI.Label(new Rect(0, y, Screen.width, 30), m.text, center);
                y += 30;
            }

            if (showMinimap && run && run.Generator && run.Generator.AllRooms.Count > 0) DrawMinimap(run.Generator);
        }

        private void DrawMinimap(FloorGenerator gen)
        {
            // Smaller cells for V2's finer grid.
            float cell = gen.LayoutV2 != null ? 14f : 18f, gap = gen.LayoutV2 != null ? 4f : 4f;
            float w = gen.GridWidth * (cell + gap);
            float x0 = Screen.width - w - 16f, y0 = 16f;

            foreach (Room room in gen.AllRooms)
            {
                if (!room.Visited && room != gen.CurrentRoom) continue;
                CellRect c = room.Cells;
                var rect = new Rect(x0 + c.x * (cell + gap), y0 + c.y * (cell + gap),
                                    c.w * (cell + gap) - gap, c.h * (cell + gap) - gap);
                Color col = room.Type switch
                {
                    RoomType.Start => new Color(0.5f, 0.5f, 0.5f),
                    RoomType.Exit => new Color(0.3f, 1f, 0.5f),
                    RoomType.Treasure => new Color(1f, 0.85f, 0.2f),
                    RoomType.Shop => new Color(0.4f, 0.7f, 1f),
                    RoomType.Bath => new Color(0.55f, 0.95f, 0.9f),
                    RoomType.Challenge when room.State != Room.RoomState.Cleared => new Color(1f, 0.45f, 0.15f),
                    RoomType.Traversal => new Color(0.75f, 0.65f, 0.35f),
                    RoomType.Secret => new Color(0.85f, 0.6f, 1f),
                    RoomType.Boss => new Color(0.8f, 0.2f, 0.8f),
                    RoomType.Shaft when room.State != Room.RoomState.Cleared => new Color(0.85f, 0.5f, 0.25f),
                    _ => room.State == Room.RoomState.Cleared ? new Color(0.35f, 0.35f, 0.4f) : new Color(0.8f, 0.3f, 0.3f),
                };
                if (room.Zone == RoomZone.Outside)
                    Fill(new Rect(rect.x - 2, rect.y - 2, rect.width + 4, rect.height + 4), new Color(0.35f, 0.9f, 0.35f));
                Fill(rect, col);
                if (room == gen.CurrentRoom) Fill(new Rect(rect.center.x - 3, rect.center.y - 3, 6, 6), Color.white);

                // V2: mark each open door where it really is on the room's edge (bridging the gap to the neighbor).
                foreach (DoorInfo d in room.OpenDoors) DrawDoor(rect, c, d, cell, gap, DoorMarkColor);
                if (room.ExitDoor != null) DrawDoor(rect, c, room.ExitDoor, cell, gap, new Color(0.3f, 1f, 0.5f));

                // V1: draw connections as small bars between cells.
                if (room.Node != null)
                {
                    if ((room.Node.Connections & Side.Right) != 0) Fill(new Rect(rect.xMax, rect.center.y - 2, gap, 4), Color.white);
                    if ((room.Node.Connections & Side.Down) != 0) Fill(new Rect(rect.center.x - 2, rect.yMax, 4, gap), Color.white);
                }
            }
        }

        private static readonly Color DoorMarkColor = new(1f, 0.92f, 0.45f);

        /// <summary>Small bar on the room's edge at the door's slot position, poking into the gap toward the neighbor.</summary>
        private void DrawDoor(Rect roomRect, CellRect cells, DoorInfo d, float cell, float gap, Color color)
        {
            float step = cell + gap;
            float cellLeft = roomRect.x + d.Cell.x * step, cellTop = roomRect.y + d.Cell.y * step;
            const float thick = 3f, length = 5f;
            Rect bar;
            switch (d.Side)
            {
                case Side.Left:
                case Side.Right:
                {
                    // slot 0 = low (near the cell's bottom), 2 = high
                    float frac = (DoorGeometry.SideDoorBottom(d.Slot) + DoorGeometry.SideDoorHeight * 0.5f) / DoorGeometry.CellSize.y;
                    float y = cellTop + cell * (1f - frac) - thick * 0.5f;
                    float x = d.Side == Side.Left ? roomRect.xMin - gap - 1f : roomRect.xMax - 1f;
                    bar = new Rect(x, y, gap + 2f, thick);
                    break;
                }
                default:
                {
                    float frac = (DoorGeometry.VerticalDoorLeft(d.Slot) + DoorGeometry.VerticalDoorWidth * 0.5f) / DoorGeometry.CellSize.x;
                    float x = cellLeft + cell * frac - length * 0.5f;
                    float y = d.Side == Side.Up ? roomRect.yMin - gap - 1f : roomRect.yMax - 1f;
                    bar = new Rect(x, y, length, gap + 2f);
                    break;
                }
            }
            Fill(bar, color);
        }

        private void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, pixel ? pixel : Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
