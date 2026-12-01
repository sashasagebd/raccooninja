using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Raccooninja
{
    /// <summary>
    /// Temporary IMGUI HUD: masks, Ki, floor, shinies, messages and a minimap of the current floor.
    /// Dev info (seed, item list, control hints) is off by default: F2 in the editor / dev builds, and the pause
    /// menu shows it too. Also hides the mouse cursor during play. Replace with a real UI later.
    /// </summary>
    public class DebugHUD : MonoBehaviour
    {
        [SerializeField] private bool showControls = true;
        [SerializeField] private bool showMinimap = true;

        private static readonly List<(string text, float until)> messages = new();
        private PlayerCombat combat;
        private Health health;
        private PlayerStats stats;
        private PlayerController player;
        private PlayerEffects effects;
        private GUIStyle style, shadowStyle;
        private bool sandbox; // the dev sandbox has clickable panels: keep the cursor
        private Texture2D pixel;

        public static void Message(string text, float duration = 3f)
        {
            messages.Add((text, Time.unscaledTime + duration));
            Debug.Log(text);
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player == null) return;
            combat = player.GetComponent<PlayerCombat>();
            health = player.GetComponent<Health>();
            stats = player.GetComponent<PlayerStats>();
            effects = player.GetComponent<PlayerEffects>();
            pixel = Texture2D.whiteTexture;
            sandbox = FindAnyObjectByType<DevSandbox>() != null;
        }

        private void OnDisable() => Cursor.visible = true;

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
            if (kb != null && kb.f2Key.wasPressedThisFrame)
                DevSettings.ShowDevHud = !DevSettings.ShowDevHud;
#endif
            // Cursor only where you can click: menus, card picks (and the dev sandbox's panels).
            Cursor.visible = sandbox || GameMenus.IsOpen || CardPicker.IsOpen;
            if (health) health.InfiniteHealth = DevSettings.InfiniteHealth;
        }

        private void OnGUI()
        {
            if (ColdOpen.Playing) return; // a clean screen for the cutscene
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
            if (!effects && player) effects = player.GetComponent<PlayerEffects>(); // added by PlayerStats at runtime
            if (effects)
                foreach (string line in effects.HudLines())
                    GUILayout.Label($"<size=14><color=#ffe6a0>{line}</color></size>", style);
            if (DevSettings.InfiniteHealth)
                GUILayout.Label("<size=13><color=#7fffb0>INFINITE HEALTH (F1 / `)</color></size>", style);
            if (run && run.InHub)
            {
                GUILayout.Label("The Crown Nest   <size=14><color=#aaaaaa>(walk off the edge to start)</color></size>", style);
                GUILayout.Label($"<color=#8fe0c8>Trash Tokens {SaveFile.Data.trashTokens}</color>", style);
            }
            else if (run)
                GUILayout.Label($"Floor {run.FloorIndex + 1}/{run.FloorCount}   Shinies {run.Shinies}" +
                                (DevSettings.ShowDevHud ? $"   Seed {run.Seed}" : "") +
                                (run.TokensThisRun > 0 ? $"   <color=#8fe0c8>Tokens +{run.TokensThisRun}</color>" : ""), style);
            if (DevSettings.ShowDevHud && stats && stats.Owned.Count > 0)
            {
                var names = new StringBuilder();
                foreach (var u in stats.Owned) names.Append(u.displayName).Append(", ");
                GUILayout.Label($"<size=14>{names.ToString().TrimEnd(',', ' ')}</size>", style);
            }
            if (showControls && DevSettings.ShowDevHud)
                GUILayout.Label($"<size=13><color=#aaaaaa>{ControlsHint}</color></size>", style);
            GUILayout.EndArea();

            messages.RemoveAll(m => Time.unscaledTime > m.until);
            float y = Screen.height * 0.25f;
            var center = new GUIStyle(style) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            if (shadowStyle == null)
            {
                shadowStyle = new GUIStyle(center) { richText = false };
                shadowStyle.normal.textColor = new Color(0.05f, 0.06f, 0.05f, 0.9f);
            }
            foreach (var m in messages)
            {
                // Dark outline so white text reads on the light-green canopy.
                string plain = System.Text.RegularExpressions.Regex.Replace(m.text, "<[^>]*>", "");
                var r = new Rect(0, y, Screen.width, 30);
                for (int dx = -2; dx <= 2; dx += 2)
                    for (int dy = -2; dy <= 2; dy += 2)
                        if (dx != 0 || dy != 0) GUI.Label(new Rect(r.x + dx, r.y + dy, r.width, r.height), plain, shadowStyle);
                GUI.Label(r, m.text, center);
                y += 30;
            }

            if (showMinimap && run && run.Generator && run.Generator.AllRooms.Count > 0) DrawMinimap(run.Generator);
        }

        /// <summary>Control hints (dev HUD and the pause menu).</summary>
        public const string ControlsHint = "Move WASD/Arrows · Jump Space/Z · Attack J/X/LMB · " +
                                           "Dash Shift/C · Parry K/V/RMB · Focus (hold) F/Q · Item E/B\n" +
                                           "Down+Attack in air = pogo. Parry white-flash attacks; dodge red ones.";

        private void DrawMinimap(FloorGenerator gen)
        {
            if (gen.LayoutV3 != null) { DrawMinimapV3(gen); return; }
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

        /// <summary>V3: real room shapes (scaled to fit), corridors in a lighter shade. Only places you've visited.</summary>
        /// <summary>Scout's Map: the whole floor is on the minimap (unvisited places dimmer).</summary>
        private bool RevealMap => player && player.TryGetComponent(out PlayerStats ps) && ps.Get(StatType.RevealMap) > 0f;

        private static Color Dim(Color c, bool known) => known ? c : new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, 0.7f);

        private void DrawMinimapV3(FloorGenerator gen)
        {
            bool reveal = RevealMap;
            IRect b = gen.LayoutV3.Bounds;
            float scale = Mathf.Min(300f / Mathf.Max(1, b.w), 200f / Mathf.Max(1, b.h));
            float w = b.w * scale, h = b.h * scale;
            float x0 = Screen.width - w - 16f, y0 = 16f;
            Fill(new Rect(x0 - 4, y0 - 4, w + 8, h + 8), new Color(0f, 0f, 0f, 0.35f));
            Rect ToScreen(Rect r) => new(x0 + (r.xMin - b.x) * scale, y0 + (b.yMax - r.yMax) * scale,
                                         Mathf.Max(2f, r.width * scale), Mathf.Max(2f, r.height * scale));
            // corridors first (under the rooms)
            foreach (Room room in gen.AllRooms)
            {
                bool known = room.Visited || room == gen.CurrentRoom;
                if (room.Type != RoomType.Corridor || (!known && !reveal)) continue;
                Fill(ToScreen(room.Bounds), Dim(room == gen.CurrentRoom ? new Color(0.75f, 0.75f, 0.7f) : new Color(0.5f, 0.52f, 0.5f), known));
            }
            foreach (Room room in gen.AllRooms)
            {
                bool known = room.Visited || room == gen.CurrentRoom;
                if (room.Type == RoomType.Corridor || (!known && !reveal)) continue;
                Rect rect = ToScreen(room.Bounds);
                Color col = Dim(RoomColor(room), known);
                if (room.Zone == RoomZone.Outside)
                    Fill(new Rect(rect.x - 2, rect.y - 2, rect.width + 4, rect.height + 4), new Color(0.35f, 0.9f, 0.35f));
                Fill(rect, col);
                if (room.ExitDoor != null) Fill(new Rect(rect.center.x - 3, rect.yMax - 2, 6, 3), new Color(0.3f, 1f, 0.5f));

                // Once a room is clear, show its doors: bright = leads somewhere you haven't been, dim = explored.
                if (room.State == Room.RoomState.Cleared)
                    foreach (var (side, local) in room.OpenExits)
                    {
                        Rect world = new(room.Bounds.position + local.position, local.size);
                        Vector2 outward = side switch
                        {
                            Side.Left => Vector2.left, Side.Right => Vector2.right, Side.Up => Vector2.up, _ => Vector2.down,
                        };
                        bool explored = gen.AllRooms.Any(r => r != room && r.Visited && r.Contains(world.center + outward * 1.5f));
                        Rect s = ToScreen(world);
                        const float poke = 4f, thick = 3f;
                        Rect mark = side switch
                        {
                            Side.Left => new Rect(s.xMin - poke, s.center.y - thick * 0.5f, poke + 2f, thick),
                            Side.Right => new Rect(s.xMax - 2f, s.center.y - thick * 0.5f, poke + 2f, thick),
                            Side.Up => new Rect(s.center.x - thick * 0.5f, s.yMin - poke, thick, poke + 2f),
                            _ => new Rect(s.center.x - thick * 0.5f, s.yMax - 2f, thick, poke + 2f),
                        };
                        Fill(mark, explored ? new Color(0.75f, 0.7f, 0.5f, 0.8f) : DoorMarkColor);
                    }
            }
            // you are here
            if (player)
            {
                Vector2 p = player.transform.position;
                Fill(new Rect(x0 + (p.x - b.x) * scale - 3, y0 + (b.yMax - p.y) * scale - 3, 6, 6), Color.white);
            }
        }

        private static Color RoomColor(Room room) => room.Type switch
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
            _ => room.State == Room.RoomState.Cleared ? new Color(0.35f, 0.35f, 0.4f) : new Color(0.8f, 0.3f, 0.3f),
        };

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
