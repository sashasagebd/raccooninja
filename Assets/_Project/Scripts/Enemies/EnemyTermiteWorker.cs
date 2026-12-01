using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// TERMITE WORKER (Nov 30): the Termite Queen's minion, never in a spawn list. Marches along the floor toward one spot
    /// and ignores you: from the wall tunnels toward the Queen (it rejoins her there), or out from the Queen toward a wall (it
    /// burrows in there). Contact damage only; one slash kills it and you can pogo off it. Joins the fight (the room
    /// clears when they're gone too), costs no budget and drops no shinies.
    /// </summary>
    public class EnemyTermiteWorker : EnemyBase
    {
        public override SpawnSpot PreferredSpawn => SpawnSpot.Floor;
        public override EnemyRole Role => EnemyRole.Filler;
        public override int ThreatCost => 0;

        [SerializeField] private float marchSpeed = 3.2f;

        private float targetX;
        private bool marching;

        protected override bool IsHunting => true;

        protected override void Awake()
        {
            base.Awake();
            ignoresAttackLimit = true;
        }

        /// <summary>Set by the Queen when it spawns: march to <paramref name="x"/>, then leave (burrow / rejoin her).</summary>
        public void March(float x, float speedScale = 1f)
        {
            targetX = x;
            marchSpeed *= speedScale;
            marching = true;
            Face(x >= transform.position.x ? 1 : -1);
            AlertNow(); // no sneak attacks on a marching column
        }

        protected override Vector2 Think(Vector2 v, float now)
        {
            if (!marching) return new Vector2(0f, v.y);
            float dx = targetX - transform.position.x;
            if (Mathf.Abs(dx) < 0.25f) { Leave(); return Vector2.zero; }
            Face(dx > 0f ? 1 : -1);
            PlayAnim("walk", 1.4f);
            return new Vector2(Mathf.Sign(dx) * marchSpeed, v.y);
        }

        /// <summary>Reached its spot: burrows away (no death, no shinies, no kill credit).</summary>
        private void Leave()
        {
            marching = false;
            FxSprite.Spawn(ProceduralSprites.SoftCircle, Feet + Vector2.up * 0.2f, new Vector2(0.6f, 0.3f), new Vector2(1.2f, 0.4f),
                           new Color(0.55f, 0.4f, 0.25f, 0.8f), 0.3f);
            if (room) room.LeaveFight(gameObject);
            Destroy(gameObject);
        }

        /// <summary>Removed without a fight (the Queen died): a puff, no shinies.</summary>
        public void Scatter()
        {
            if (IsDead) return;
            Leave();
        }
    }
}
