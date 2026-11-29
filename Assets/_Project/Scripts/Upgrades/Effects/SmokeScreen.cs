using System.Collections.Generic;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>
    /// The smoke cloud: billowing grey puffs. Every 0.2 s, enemies inside are blinded (lose track of you) and exposed
    /// (+damage). Fades out at the end.
    /// </summary>
    public class SmokeScreen : MonoBehaviour
    {
        private SmokeBombEffect effect;
        private EffectContext ctx;
        private float until, nextTick, nextPuff, radius;
        private readonly List<SpriteRenderer> puffs = new();

        public static void Create(Vector2 at, SmokeBombEffect effect, EffectContext ctx)
        {
            var go = new GameObject("SmokeScreen");
            go.transform.position = at;
            var s = go.AddComponent<SmokeScreen>();
            s.effect = effect;
            s.ctx = ctx;
            s.radius = effect ? effect.radius : 3f;
            s.until = Time.time + (effect ? effect.cloudSeconds : 3f);
            Sfx.Play("explode", 0.6f, 0.05f, 1.3f);
            CameraShake.Add(0.15f);
            FxSprite.Ring(at, s.radius, new Color(0.8f, 0.8f, 0.85f, 0.8f), 0.25f);
            // everyone caught in the burst loses you for the cloud's whole life
            if (ctx != null)
                foreach (var h in ctx.EnemiesInCircle(at, s.radius))
                {
                    if (h.GetComponentInParent<EnemyBase>() is EnemyBase e) e.Blind(s.until - Time.time);
                    if (effect) effect.Expose(ctx, h, s.until - Time.time + 0.5f);
                }
            for (int i = 0; i < 14; i++) s.AddPuff(true);
        }

        private void AddPuff(bool burst)
        {
            var go = new GameObject("Puff");
            go.transform.SetParent(transform, false);
            Vector2 off = Random.insideUnitCircle * radius * (burst ? 0.75f : 0.9f);
            go.transform.localPosition = off;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.SoftCircle;
            float g = Random.Range(0.55f, 0.75f);
            sr.color = new Color(g, g, g + 0.05f, 0f);
            sr.sortingOrder = 30; // drawn over everyone inside: the smoke hides them
            go.transform.localScale = Vector3.one * Random.Range(1.6f, 2.6f);
            puffs.Add(sr);
        }

        private void Update()
        {
            float now = Time.time;
            bool live = now < until;
            float fade = live ? 0.75f : 0f;
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var sr = puffs[i];
                if (!sr) { puffs.RemoveAt(i); continue; }
                sr.transform.localPosition += (Vector3)(new Vector2(Mathf.Sin(now * 0.8f + i), 0.6f) * (0.25f * Time.deltaTime));
                sr.transform.localScale *= 1f + 0.05f * Time.deltaTime;
                var c = sr.color;
                c.a = Mathf.MoveTowards(c.a, fade, Time.deltaTime * (live ? 3f : 0.8f));
                sr.color = c;
            }
            if (live && now >= nextPuff) { nextPuff = now + 0.15f; if (puffs.Count < 22) AddPuff(false); }
            if (live && now >= nextTick && ctx != null)
            {
                nextTick = now + 0.2f;
                foreach (var h in ctx.EnemiesInCircle(transform.position, radius))
                {
                    if (h.GetComponentInParent<EnemyBase>() is EnemyBase e) e.Blind(1.2f); // lost while inside, a beat after
                    if (effect) effect.Expose(ctx, h, 1f);
                }
            }
            if (!live && puffs.TrueForAll(p => !p || p.color.a <= 0.01f)) Destroy(gameObject);
        }
    }
}
