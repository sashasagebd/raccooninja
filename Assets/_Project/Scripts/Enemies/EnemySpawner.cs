using System;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Keeps one enemy alive at this position: spawns on start and respawns after it dies.
    /// Used by the dev sandbox; also handy for arena/challenge rooms later.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private float respawnDelay = 1.5f;
        [SerializeField] private bool spawnOnStart = true;

        public GameObject Current { get; private set; }
        public string EnemyName => enemyPrefab ? enemyPrefab.name.Replace("Enemy_", "") : "(none)";
        public float RespawnDelay { get => respawnDelay; set => respawnDelay = Mathf.Max(0f, value); }
        public int Kills { get; private set; }

        /// <summary>Applied to every spawned enemy (false = training dummy).</summary>
        public bool AIEnabled
        {
            get => aiEnabled;
            set
            {
                aiEnabled = value;
                if (Current && Current.TryGetComponent(out EnemyBase m)) m.AIEnabled = value;
            }
        }

        public event Action<GameObject> Spawned;

        private bool aiEnabled = true;
        private float respawnAt = float.PositiveInfinity;

        private void Start()
        {
            if (spawnOnStart) Spawn();
        }

        private void Update()
        {
            if (Current == null && Time.time >= respawnAt) Spawn();
        }

        /// <summary>Destroys the current enemy (if any) and spawns a fresh one immediately.</summary>
        public void Spawn()
        {
            if (Current) Destroy(Current);
            respawnAt = float.PositiveInfinity;
            if (enemyPrefab == null) return;

            Current = Instantiate(enemyPrefab, transform.position, Quaternion.identity);
            if (Current.TryGetComponent(out EnemyBase m)) m.AIEnabled = aiEnabled;
            if (Current.TryGetComponent(out Health h)) h.Died += OnDied;
            Spawned?.Invoke(Current);
        }

        private void OnDied(DamageInfo _)
        {
            Kills++;
            Current = null;
            respawnAt = Time.time + respawnDelay;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(transform.position, Vector3.one);
        }
    }
}
