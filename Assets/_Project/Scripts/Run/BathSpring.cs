using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// A hot-spring bath (one per level). Stand in it and press Up to pay <see cref="Cost"/> shinies and heal half
    /// your missing masks, rounded up. One soak per bath; it won't charge you at full health.
    /// </summary>
    public class BathSpring : MonoBehaviour
    {
        public const int Cost = 10;

        private SpriteRenderer sprite;
        private Sprite spentSprite;
        private bool used, inside, upWasHeld;
        private PlayerInputReader input;
        private Health health;
        private float nextSteam;
        private GUIStyle promptStyle;

        public static BathSpring Spawn(Vector2 near, Transform parent)
        {
            Physics2D.SyncTransforms();
            var hit = Physics2D.Raycast(near, Vector2.down, 8f, LayerMask.GetMask("Ground"));
            Vector2 feet = hit ? hit.point : near + Vector2.down * 1.2f;

            var go = new GameObject("Bath");
            go.transform.SetParent(parent, true);
            go.transform.position = feet;
            var bath = go.AddComponent<BathSpring>();

            var art = new GameObject("Art");
            art.transform.SetParent(go.transform, false);
            bath.sprite = art.AddComponent<SpriteRenderer>();
            bath.sprite.sprite = Resources.Load<Sprite>("Props/Bath");
            bath.spentSprite = Resources.Load<Sprite>("Props/Bath_Spent");
            bath.sprite.sortingOrder = 4; // in front of the player's feet: you sit IN the water
            if (bath.sprite.sprite)
                art.transform.localPosition = new Vector3(0f, -bath.sprite.sprite.bounds.min.y, 0f); // bottom on the floor
            else
            {
                bath.sprite.sprite = ProceduralSprites.Square;
                art.transform.localScale = new Vector3(3f, 0.6f, 1f);
                art.transform.localPosition = new Vector3(0f, 0.3f, 0f);
                bath.sprite.color = new Color(0.35f, 0.7f, 0.85f);
            }

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.4f, 1.6f);
            col.offset = new Vector2(0f, 0.8f);
            return bath;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var reader = other.GetComponentInParent<PlayerInputReader>();
            if (reader == null) return;
            input = reader;
            health = reader.GetComponent<Health>();
            inside = true;
            upWasHeld = reader.Move.y > 0f; // must press Up after stepping in
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerInputReader>() != null) inside = false;
        }

        private void Update()
        {
            if (!used && Time.time >= nextSteam)
            {
                nextSteam = Time.time + 0.25f;
                Vector2 p = (Vector2)transform.position + new Vector2(Random.Range(-1.1f, 1.1f), 0.6f);
                var fx = FxSprite.Spawn(ProceduralSprites.SoftCircle, p, Vector2.one * 0.4f, Vector2.one * 1.1f,
                                        new Color(1f, 1f, 1f, 0.22f), 1.2f);
                StartCoroutineSafe(fx);
            }

            if (!inside || used || input == null || !input.enabled || CardPicker.IsOpen || GameMenus.IsOpen) return;
            bool up = input.Move.y > 0f;
            if (up && !upWasHeld) TrySoak();
            upWasHeld = up;
        }

        // Steam puffs rise a little (FxSprite only scales/fades).
        private void StartCoroutineSafe(FxSprite fx)
        {
            if (fx) StartCoroutine(Rise(fx.transform));
        }

        private static System.Collections.IEnumerator Rise(Transform t)
        {
            float end = Time.time + 1.2f;
            while (t && Time.time < end)
            {
                t.position += Vector3.up * (0.8f * Time.deltaTime);
                yield return null;
            }
        }

        private void TrySoak()
        {
            if (health == null) return;
            int missing = health.Max - health.Current;
            if (missing <= 0)
            {
                DebugHUD.Message("You're already at full health.");
                Sfx.Play("deny", 0.6f);
                return;
            }
            var run = RunManager.Instance;
            if (run == null || !run.TrySpendShinies(Cost))
            {
                DebugHUD.Message($"A soak costs {Cost} shinies.");
                Sfx.Play("deny");
                return;
            }
            int heal = (missing + 1) / 2; // half the missing masks, rounded up
            health.Heal(heal);
            used = true;
            if (spentSprite) sprite.sprite = spentSprite;
            Sfx.Play("bath", 1f, 0f);
            FxSprite.Ring((Vector2)transform.position + Vector2.up * 0.8f, 2f, new Color(0.7f, 0.95f, 1f, 0.9f), 0.35f);
            DebugHUD.Message($"The warm water restores {heal} mask{(heal == 1 ? "" : "s")}.");
        }

        private void OnGUI()
        {
            if (!inside || used || Camera.main == null || CardPicker.IsOpen || GameMenus.IsOpen) return;
            float s = Screen.height / 540f;
            promptStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            promptStyle.fontSize = Mathf.RoundToInt(14 * s);
            Vector3 sp = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2.6f);
            var r = new Rect(sp.x - 150f * s, Screen.height - sp.y - 14f * s, 300f * s, 28f * s);
            bool afford = RunManager.Instance && RunManager.Instance.Shinies >= Cost;
            promptStyle.normal.textColor = new Color(0, 0, 0, 0.7f);
            GUI.Label(new Rect(r.x + 1.5f * s, r.y + 1.5f * s, r.width, r.height), $"[Up]  Soak  ·  {Cost} shinies", promptStyle);
            promptStyle.normal.textColor = afford ? new Color(0.75f, 0.95f, 1f) : new Color(0.75f, 0.75f, 0.8f);
            GUI.Label(r, $"[Up]  Soak  ·  {Cost} shinies", promptStyle);
        }
    }
}
