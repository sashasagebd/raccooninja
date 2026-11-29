using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Raccooninja
{
    /// <summary>
    /// "Play This Room": runs one room on its own (Assets/Scenes/RoomTest.unity). All doors are closed, the room
    /// locks when you walk in and spawns a fight like in a run. R = restart with a new fight. Dying restarts too.
    /// Set up by Raccooninja ▸ Room Tools ▸ Play This Room.
    /// </summary>
    public class RoomTester : MonoBehaviour
    {
        public GameObject roomPrefab;
        public FloorConfig floor;
        [SerializeField] private PlayerController player;

        private GameObject current;
        private Room room;
        private Health playerHealth;
        private float reviveAt = -1f;
        private GUIStyle style;

        private void Start()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (player) playerHealth = player.GetComponent<Health>();
            Build();
        }

        private void Build()
        {
            if (current) Destroy(current);
            if (roomPrefab == null || player == null) { Debug.LogWarning("RoomTester: no room to test."); return; }
            current = Instantiate(roomPrefab, Vector3.zero, Quaternion.identity);
            var template = current.GetComponent<RoomTemplate2>();
            var doors = new List<(GameObject, bool)>();
            foreach (var d in template.doors) doors.Add((d.blocker, false)); // every door closed
            room = current.AddComponent<Room>();
            room.Init(new RoomSetup
            {
                Type = RoomType.Combat,
                Zone = current.GetComponent<HandRoom>() is HandRoom h && h.biome == RoomBiome.TrunkOutcrop ? RoomZone.Outside : RoomZone.Inside,
                Cells = new CellRect(0, 0, template.sizeInCells.x, template.sizeInCells.y),
                Bounds = new Rect(Vector2.zero, template.SizeInUnits),
                Doors = doors,
                EnemySpawns = template.enemySpawnPoints,
                RewardSpawn = template.rewardSpawn,
                PlayerSpawn = template.playerSpawn,
                OpenDoors = new List<DoorInfo>(),
            }, floor, new System.Random(Random.Range(1, int.MaxValue)));
            Vector2 spawn = template.playerSpawn ? (Vector2)template.playerSpawn.position : new Vector2(3f, 3f);
            player.Teleport(spawn);
        }

        private void Update()
        {
            if (room && player) room.TickPlayerInside(player.transform.position);
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame && !GameMenus.IsOpen && !CardPicker.IsOpen) Restart();
            if (playerHealth && playerHealth.IsDead && reviveAt < 0f) reviveAt = Time.unscaledTime + 1.5f;
            if (reviveAt > 0f && Time.unscaledTime >= reviveAt) Restart();
        }

        private void Restart()
        {
            reviveAt = -1f;
            if (playerHealth && playerHealth.IsDead)
            {
                playerHealth.Revive();
                var reader = player.GetComponent<PlayerInputReader>();
                if (reader) reader.enabled = true;
            }
            Build();
        }

        private void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true };
            string name = roomPrefab ? roomPrefab.name : "(none)";
            GUI.Label(new Rect(16, Screen.height - 34, 900, 26),
                $"<color=#ffd34d>Room test:</color> {name}   ·   <b>R</b> new fight   ·   walk in to start   ·   ` infinite health", style);
        }
    }
}
