using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// Raccoon's Rummage: a heap of junk left after a fight (one per floor). A glint twinkles in it and a couple of flies
    /// buzz around. Stand in it and press Up: junk flies everywhere and a random Common item you don't own pops out
    /// (touch it to take it); the heap slumps flat.
    /// </summary>
    public class TrashPile : MonoBehaviour
    {
        private EffectContext ctx;
        private PlayerInputReader input;
        private bool inside, used, upWasHeld;
        private SpriteRenderer glint;
        private Transform heap, flyA, flyB;
        private GUIStyle promptStyle;

        public static TrashPile Spawn(Vector2 feet, Transform parent, EffectContext ctx)
        {
            var go = new GameObject("TrashPile");
            go.transform.SetParent(parent, true);
            go.transform.position = feet;
            var pile = go.AddComponent<TrashPile>();
            pile.ctx = ctx;
            pile.heap = new GameObject("Heap").transform;
            pile.heap.SetParent(go.transform, false);
            var rnd = new System.Random(Mathf.RoundToInt(feet.x * 31f + feet.y * 17f));
            Color[] junk = { new(0.45f, 0.36f, 0.28f), new(0.36f, 0.38f, 0.42f), new(0.55f, 0.5f, 0.42f), new(0.3f, 0.42f, 0.32f) };
            for (int i = 0; i < 12; i++)
            {
                float x = (float)(rnd.NextDouble() - 0.5) * 1.8f * (1f - i / 16f);
                float y = 0.15f + (float)rnd.NextDouble() * 0.7f * (1f - Mathf.Abs(x) / 1.2f);
                Piece(pile.heap, ProceduralSprites.Square, new Vector2(x, y), Vector2.one * (0.3f + (float)rnd.NextDouble() * 0.3f),
                      junk[i % junk.Length], 3, (float)rnd.NextDouble() * 80f - 40f);
            }
            pile.glint = Piece(pile.heap, ProceduralSprites.SoftCircle, new Vector2(0.25f, 0.6f), Vector2.one * 0.25f, new Color(1f, 0.9f, 0.4f), 4, 0f);
            pile.flyA = Piece(go.transform, ProceduralSprites.SoftCircle, Vector2.zero, Vector2.one * 0.1f, new Color(0.1f, 0.1f, 0.1f), 5, 0f).transform;
            pile.flyB = Piece(go.transform, ProceduralSprites.SoftCircle, Vector2.zero, Vector2.one * 0.1f, new Color(0.1f, 0.1f, 0.1f), 5, 0f).transform;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2f, 1.6f);
            col.offset = new Vector2(0f, 0.8f);
            return pile;
        }

        private static SpriteRenderer Piece(Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color c, int order, float rot)
        {
            var go = new GameObject("Junk");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, 0, rot);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = c;
            sr.sortingOrder = order;
            return sr;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var reader = other.GetComponentInParent<PlayerInputReader>();
            if (reader == null) return;
            input = reader;
            inside = true;
            upWasHeld = reader.Move.y > 0f;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerInputReader>() != null) inside = false;
        }

        private void Update()
        {
            float t = Time.time;
            if (!used)
            {
                glint.color = new Color(1f, 0.9f, 0.4f, Mathf.Repeat(t * 0.7f, 1f) < 0.12f ? 1f : 0.25f); // twinkle
                flyA.localPosition = new Vector3(Mathf.Sin(t * 5f) * 0.8f, 1.1f + Mathf.Sin(t * 9f) * 0.25f, 0f);
                flyB.localPosition = new Vector3(Mathf.Cos(t * 6f) * 0.6f, 1.3f + Mathf.Cos(t * 8f) * 0.2f, 0f);
            }
            if (!inside || used || input == null || !input.enabled || CardPicker.IsOpen || GameMenus.IsOpen) return;
            bool up = input.Move.y > 0f;
            if (up && !upWasHeld) Rummage();
            upWasHeld = up;
        }

        private void Rummage()
        {
            used = true;
            Vector2 p = transform.position;
            for (int i = 0; i < 14; i++)
                FxSprite.Spawn(ProceduralSprites.Square, p + Random.insideUnitCircle * 1.1f + Vector2.up * 0.6f,
                               Vector2.one * 0.3f, Vector2.one * 0.05f, new Color(0.5f, 0.42f, 0.33f, 1f), 0.45f, Random.Range(0f, 90f));
            heap.localScale = new Vector3(1.2f, 0.4f, 1f); // slumps flat
            glint.enabled = false;
            flyA.gameObject.SetActive(false);
            flyB.gameObject.SetActive(false);
            Sfx.Play("break", 0.6f, 0.1f, 1.4f);

            var run = RunManager.Instance;
            var stats = ctx != null ? ctx.Stats : null;
            Upgrade pick = null;
            if (run && stats)
            {
                var commons = new System.Collections.Generic.List<Upgrade>();
                foreach (var u in run.UpgradePool)
                    if (u && u.rarity == Rarity.Common && stats.Count(u) == 0 && !(u.effect is ActiveItemEffect)) commons.Add(u);
                if (commons.Count > 0) pick = commons[Random.Range(0, commons.Count)];
            }
            if (pick && run.PickupPrefab)
            {
                var go = Instantiate(run.PickupPrefab, p + Vector2.up * 1.8f, Quaternion.identity, transform.parent);
                if (go.TryGetComponent(out UpgradePickup up)) { up.Setup(pick, 0); up.ignoreUntil = Time.time + 0.4f; }
                FxSprite.Ring(p + Vector2.up * 1.8f, 1.2f, new Color(1f, 0.9f, 0.5f, 0.9f), 0.3f);
                Sfx.Play("totem_open", 0.8f);
                DebugHUD.Message($"You dug out {pick.displayName}!");
            }
            else
            {
                // nothing left to find: a handful of shinies instead
                for (int i = 0; i < 4; i++) ShinyPickup.Spawn(p + new Vector2((i - 1.5f) * 0.5f, 0.8f), transform.parent, 2);
                DebugHUD.Message("Just shinies in this one.");
            }
        }

        private void OnGUI()
        {
            if (!inside || used || Camera.main == null || CardPicker.IsOpen || GameMenus.IsOpen) return;
            float s = Screen.height / 540f;
            promptStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            promptStyle.fontSize = Mathf.RoundToInt(14 * s);
            Vector3 sp = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2.4f);
            var r = new Rect(sp.x - 120f * s, Screen.height - sp.y - 14f * s, 240f * s, 28f * s);
            promptStyle.normal.textColor = new Color(0, 0, 0, 0.7f);
            GUI.Label(new Rect(r.x + 1.5f * s, r.y + 1.5f * s, r.width, r.height), "[Up]  Rummage", promptStyle);
            promptStyle.normal.textColor = new Color(1f, 0.9f, 0.6f);
            GUI.Label(r, "[Up]  Rummage", promptStyle);
        }
    }
}
