using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Raccooninja
{
    /// <summary>
    /// The shop's keeper (Nov 29): a big firefly that hovers over the shop floor. Walk up and press Up: its wares open
    /// as item cards with prices (click or confirm to buy, Leave to close). Shinies are its food: every purchase
    /// streams your shinies into its lantern, which glows a bit brighter for the rest of the floor.
    /// Art: Resources/Props/Shopkeep.png (+ Shopkeep_Glow.png, the lit lantern), from Tools/Art/Props/shopkeep.py.
    /// </summary>
    public class Shopkeep : MonoBehaviour
    {
        private const float HoverHeight = 0.5f;
        private const float BaseGlow = 0.3f;

        private readonly List<Upgrade> stock = new();
        private Func<Upgrade, int> priceOf;
        private SpriteRenderer body, lantern, halo;
        private Light2D lamp;
        private Vector3 home;
        private float glow = BaseGlow, shownGlow = BaseGlow, flash;
        private bool inside, upWasHeld;
        private PlayerInputReader input;
        private PlayerStats stats;
        private GUIStyle promptStyle;

        /// <summary>Hovering above the floor below <paramref name="near"/>, selling <paramref name="items"/>.</summary>
        public static Shopkeep Spawn(Vector2 near, Transform parent, IEnumerable<Upgrade> items, Func<Upgrade, int> priceOf)
        {
            Physics2D.SyncTransforms();
            var hit = Physics2D.Raycast(near, Vector2.down, 8f, LayerMask.GetMask("Ground"));
            Vector2 feet = hit ? hit.point : near + Vector2.down * 1.2f;

            var go = new GameObject("Shopkeep (firefly)");
            go.transform.SetParent(parent, true);
            go.transform.position = feet + Vector2.up * HoverHeight;
            var k = go.AddComponent<Shopkeep>();
            k.home = go.transform.position;
            k.stock.AddRange(items.Where(u => u));
            k.priceOf = priceOf;
            k.Build();

            var col = go.AddComponent<BoxCollider2D>(); // "close enough to talk"
            col.isTrigger = true;
            col.size = new Vector2(4.5f, 3f);
            col.offset = new Vector2(0f, 1f);
            return k;
        }

        private void Build()
        {
            halo = Child("Halo", ProceduralSprites.SoftCircle, 1);              // soft light around the lantern
            body = Child("Body", Resources.Load<Sprite>("Props/Shopkeep"), 2);
            lantern = Child("Lantern", Resources.Load<Sprite>("Props/Shopkeep_Glow"), 3);
            if (body.sprite == null)
            {
                // placeholder if the art is missing: a dark body over a lantern blob
                body.sprite = ProceduralSprites.SoftCircle;
                body.color = new Color(0.17f, 0.16f, 0.22f);
                body.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
                body.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                lantern.sprite = ProceduralSprites.SoftCircle;
                lantern.transform.localScale = new Vector3(1.5f, 1f, 1f);
                lantern.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            }
            halo.transform.localPosition = new Vector3(0f, 0.55f, 0f);

            // a real light too (lit sprites pick it up; harmless otherwise)
            var lightGo = new GameObject("Lamp");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            lamp = lightGo.AddComponent<Light2D>();
            lamp.lightType = Light2D.LightType.Point;
            lamp.color = new Color(1f, 0.95f, 0.55f);
            lamp.pointLightInnerRadius = 0.5f;
            ApplyGlow(0f);
        }

        private SpriteRenderer Child(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order; // behind the player's front layers, like other props
            return sr;
        }

        // ------------------------------------------------------------------ talking

        private void OnTriggerEnter2D(Collider2D other)
        {
            var reader = other.GetComponentInParent<PlayerInputReader>();
            if (reader == null) return;
            input = reader;
            stats = reader.GetComponent<PlayerStats>();
            inside = true;
            upWasHeld = reader.Move.y > 0f; // press Up after walking up
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerInputReader>() != null) inside = false;
        }

        /// <summary>Still for sale: not bought, and not picked up elsewhere since (one of each item per run).</summary>
        private List<Upgrade> Wares => stock.Where(u => u && !(stats && stats.Count(u) > 0)).ToList();

        private void Update()
        {
            // hover, a slow blink of the lantern, the purchase flash fading
            float t = Time.time;
            transform.position = home + Vector3.up * (Mathf.Sin(t * 2.2f) * 0.12f);
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 1.5f);
            shownGlow = Mathf.MoveTowards(shownGlow, glow, Time.deltaTime * 0.8f);
            ApplyGlow(t);

            if (!inside || input == null || !input.enabled || CardPicker.IsOpen || GameMenus.IsOpen) return;
            bool up = input.Move.y > 0f;
            if (up && !upWasHeld) OpenShop();
            upWasHeld = up;
        }

        private void ApplyGlow(float t)
        {
            float pulse = 0.85f + 0.15f * Mathf.Sin(t * 3.1f);       // fireflies blink
            float g = Mathf.Clamp01(shownGlow * pulse + flash);
            if (lantern) lantern.color = new Color(1f, 1f, 1f, g);
            if (halo)
            {
                halo.color = new Color(1f, 0.95f, 0.5f, 0.12f + 0.45f * g);
                float size = 1.8f + 2.6f * g;
                halo.transform.localScale = new Vector3(size, size, 1f);
            }
            if (lamp)
            {
                lamp.intensity = 0.3f + 1.2f * g;
                lamp.pointLightOuterRadius = 2.5f + 4.5f * g;
            }
        }

        private void OpenShop()
        {
            var wares = Wares;
            if (wares.Count == 0)
            {
                DebugHUD.Message("The firefly has nothing left to sell. It glows contentedly.");
                Sfx.Play("deny", 0.5f);
                return;
            }
            Sfx.Play("ui_open", 1f, 0f);
            bool family = Discount > 0f;
            CardPicker.Open(wares, stats, Buy, null, family ? "The firefly's wares (family discount!)" : "The firefly's wares",
                            "Leave", Price, onRerolled: rolled => { stock.Clear(); stock.AddRange(rolled); });
        }

        /// <summary>Firefly Jar: the shopkeep's family gets a discount.</summary>
        private float Discount => stats ? Mathf.Clamp01(stats.Get(StatType.ShopDiscount)) : 0f;
        private int Price(Upgrade u) => Mathf.Max(1, Mathf.CeilToInt(priceOf(u) * (1f - Discount)));

        private void Buy(Upgrade u)
        {
            int price = Price(u);
            var run = RunManager.Instance;
            if (run == null || !run.TrySpendShinies(price)) { Sfx.Play("deny"); return; } // (the cards already checked)
            stock.Remove(u);
            if (stats) stats.Apply(u);
            Sfx.Play("buy", 1f, 0f);
            DebugHUD.Message($"Got {u.displayName}: {u.description}");
            StartCoroutine(FeedShinies(price));
        }

        /// <summary>Your shinies fly into its lantern; it glows a bit brighter with each one.</summary>
        private IEnumerator FeedShinies(int price)
        {
            float target = Mathf.Min(1f, glow + 0.12f + price * 0.004f);
            int n = Mathf.Clamp(price / 3, 5, 14);
            Vector2 from = stats ? (Vector2)stats.transform.position + Vector2.up * 0.8f : (Vector2)transform.position;
            for (int i = 0; i < n; i++)
            {
                StartCoroutine(Fly(from + UnityEngine.Random.insideUnitCircle * 0.4f, i == n - 1, target, n));
                yield return new WaitForSeconds(0.05f);
            }
        }

        private IEnumerator Fly(Vector2 from, bool last, float target, int count)
        {
            var go = new GameObject("Shiny");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            sr.color = new Color(1f, 0.87f, 0.35f, 0.95f);
            sr.sortingOrder = 20;
            go.transform.localScale = Vector3.one * 0.35f;
            Vector2 mid = Vector2.Lerp(from, (Vector2)lantern.transform.position, 0.5f) + Vector2.up * 1.2f;
            float start = Time.time, dur = 0.45f;
            while (Time.time - start < dur)
            {
                float k = (Time.time - start) / dur, e = k * k;
                Vector2 to = lantern.transform.position;                   // it bobs: follow it
                Vector2 a = Vector2.Lerp(from, mid, e), b = Vector2.Lerp(mid, to, e);
                go.transform.position = Vector2.Lerp(a, b, e);
                yield return null;
            }
            Destroy(go);
            glow = Mathf.MoveTowards(glow, target, (target - BaseGlow) / count + 0.01f); // each shiny adds a little
            flash = Mathf.Min(0.5f, flash + 0.08f);
            Sfx.Play("shiny", 0.35f, 0.08f);
            if (last)
            {
                glow = target;
                flash = 0.6f;
                FxSprite.Ring(lantern.transform.position, 1.6f, new Color(1f, 0.95f, 0.55f, 0.9f), 0.3f);
            }
        }

        private void OnGUI()
        {
            if (!inside || Camera.main == null || CardPicker.IsOpen || GameMenus.IsOpen) return;
            float s = Screen.height / 540f;
            promptStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            promptStyle.fontSize = Mathf.RoundToInt(14 * s);
            Vector3 sp = Camera.main.WorldToScreenPoint(home + Vector3.up * 2.9f);
            var r = new Rect(sp.x - 150f * s, Screen.height - sp.y - 14f * s, 300f * s, 28f * s);
            string text = Wares.Count > 0 ? "[Up]  Shop" : "Sold out";
            promptStyle.normal.textColor = promptStyle.hover.textColor = new Color(0, 0, 0, 0.7f);
            GUI.Label(new Rect(r.x + 1.5f * s, r.y + 1.5f * s, r.width, r.height), text, promptStyle);
            promptStyle.normal.textColor = promptStyle.hover.textColor = new Color(1f, 0.93f, 0.6f);
            GUI.Label(r, text, promptStyle);
        }
    }
}
