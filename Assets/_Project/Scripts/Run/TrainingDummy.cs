using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// The Badger Sensei's straw dummy (hub slot "TrainingDummy", unlocked with him). Slash it, pogo off it, build Ki on
    /// it: it never breaks. Each hit wobbles it and floats the damage up; it shows your damage over the last few seconds.
    /// On the Enemy layer with a Health (infinite), so the slash treats it like any target (but it isn't an enemy:
    /// on-kill items and enemy counts ignore it).
    /// </summary>
    public class TrainingDummy : MonoBehaviour
    {
        private const float DpsWindow = 3f;

        private Transform pivot;
        private float wobble, wobbleVel;
        private readonly List<(float time, int amount)> hits = new();
        private readonly List<(Vector3 pos, int amount, float time)> numbers = new();
        private GUIStyle style;

        public static TrainingDummy Spawn(Transform slot)
        {
            var go = new GameObject("Training Dummy");
            int layer = LayerMask.NameToLayer("Enemy");
            if (layer >= 0) go.layer = layer;
            go.transform.SetParent(slot, false);
            var d = go.AddComponent<TrainingDummy>();
            d.Build();
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; // you walk through it; the slash still finds it
            col.size = new Vector2(1f, 2.2f);
            col.offset = new Vector2(0f, 1.1f);
            var health = go.AddComponent<Health>();
            health.InfiniteHealth = true;
            health.Damaged += d.OnHit;
            return d;
        }

        private void Build()
        {
            pivot = new GameObject("Pivot").transform; // wobbles around the base
            pivot.SetParent(transform, false);
            var wood = new Color(0.42f, 0.29f, 0.17f);
            var straw = new Color(0.85f, 0.72f, 0.4f);
            Part("Base", ProceduralSprites.Square, new Vector2(0f, 0.08f), new Vector2(0.9f, 0.16f), wood, 1, transform);
            Part("Post", ProceduralSprites.Square, new Vector2(0f, 0.95f), new Vector2(0.16f, 1.8f), wood, 1, pivot);
            Part("Arms", ProceduralSprites.Square, new Vector2(0f, 1.5f), new Vector2(1.4f, 0.14f), wood, 2, pivot);
            Part("Body", ProceduralSprites.SoftCircle, new Vector2(0f, 1.25f), new Vector2(0.85f, 1.05f), straw, 3, pivot);
            Part("Rope", ProceduralSprites.Square, new Vector2(0f, 1.25f), new Vector2(0.86f, 0.08f), wood, 4, pivot);
            Part("Head", ProceduralSprites.SoftCircle, new Vector2(0f, 2.05f), new Vector2(0.62f, 0.62f), straw, 3, pivot);
            Part("Target", ProceduralSprites.SoftCircle, new Vector2(0f, 1.3f), new Vector2(0.3f, 0.3f), new Color(0.75f, 0.25f, 0.2f), 4, pivot);
        }

        private void Part(string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, int order, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Vector2 unit = sprite.bounds.size;
            go.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
        }

        private void OnHit(DamageInfo info)
        {
            float side = Mathf.Sign(transform.position.x - info.SourcePosition.x);
            if (side == 0f) side = 1f;
            wobbleVel += -side * (180f + info.Amount * 6f); // tips away from the hit
            hits.Add((Time.time, info.Amount));
            numbers.Add((transform.position + new Vector3(Random.Range(-0.3f, 0.3f), 2.5f, 0f), info.Amount, Time.time));
            Sfx.Play("hit", 0.6f);
        }

        private void Update()
        {
            // a springy wobble back to upright
            wobbleVel += -wobble * 120f * Time.deltaTime;
            wobbleVel *= Mathf.Exp(-6f * Time.deltaTime);
            wobble += wobbleVel * Time.deltaTime;
            wobble = Mathf.Clamp(wobble, -35f, 35f);
            pivot.localRotation = Quaternion.Euler(0f, 0f, wobble);
            hits.RemoveAll(h => Time.time - h.time > DpsWindow);
            numbers.RemoveAll(n => Time.time - n.time > 0.9f);
        }

        private void OnGUI()
        {
            var cam = Camera.main;
            if (cam == null || GameMenus.IsOpen || ColdOpen.Playing) return;
            float s = Screen.height / 540f;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            foreach (var n in numbers)
            {
                float age = Time.time - n.time;
                Vector3 sp = cam.WorldToScreenPoint(n.pos + Vector3.up * age * 1.2f);
                style.fontSize = Mathf.RoundToInt(15 * s);
                style.normal.textColor = style.hover.textColor = new Color(1f, 0.95f, 0.7f, 1f - age / 0.9f);
                GUI.Label(new Rect(sp.x - 40f * s, Screen.height - sp.y - 12f * s, 80f * s, 24f * s), n.amount.ToString(), style);
            }
            if (hits.Count == 0) return;
            int total = 0;
            foreach (var h in hits) total += h.amount;
            Vector3 p = cam.WorldToScreenPoint(transform.position + Vector3.up * 3.2f);
            style.fontSize = Mathf.RoundToInt(11 * s);
            style.normal.textColor = style.hover.textColor = new Color(1f, 1f, 1f, 0.8f);
            GUI.Label(new Rect(p.x - 80f * s, Screen.height - p.y - 10f * s, 160f * s, 20f * s),
                      $"{total / DpsWindow:0.#} dmg/s", style);
        }
    }
}
