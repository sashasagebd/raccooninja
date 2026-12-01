using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Raccooninja
{
    /// <summary>
    /// The bird-snatch cold open (GameDesign §3): plays on the first launch, then you're in the Crown Nest.
    /// No dialogue, in-engine, greybox set dressing:
    ///   1. high on a branch, the raccoon tiptoes up to the Nest Mother's nest and grabs an egg;
    ///   2. a shadow, a screech: she swoops down, snatches it by the scruff and carries it off;
    ///   3. over the Crown Nest, the raccoon wriggles, swipes at her and drops free: the real player falls into the hub.
    /// Puppets (copies of the raccoon's and the Nest Mother's art) act it out, so no AI or physics runs; the real
    /// player is hidden and frozen until the drop. Skippable only once it's been seen (or in the editor).
    /// Started by the RunManager; the stage is built 200 units above the hub and torn down at the end.
    /// </summary>
    public class ColdOpen : MonoBehaviour
    {
        /// <summary>The cold open is running (the HUD hides and the pause menu stays shut).</summary>
        public static bool Playing { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Playing = false;

        private Hub hub;
        private PlayerController player;
        private Rigidbody2D playerBody;
        private PlayerInputReader input;
        private Camera cam;
        private RoomCamera roomCam;
        private GameObject birdPrefab;
        private bool skippable, finished, camOwned, carrying;
        private float wriggle, carryDrop = 1.4f, startedAt;
        private Vector3 camBase;
        private Action done;
        private readonly List<SpriteRenderer> hiddenPlayerRenderers = new();
        private readonly List<GameObject> spawned = new();
        private Transform raccoon, bird;
        private Animator raccoonAnim, birdAnim;
        private Vector3 raccoonScale, birdScale;
        private GUIStyle hintStyle;

        public static ColdOpen Play(Hub hub, PlayerController player, GameObject birdPrefab, bool skippable, Action done)
        {
            var c = new GameObject("ColdOpen").AddComponent<ColdOpen>();
            c.hub = hub;
            c.player = player;
            c.birdPrefab = birdPrefab;
            c.skippable = skippable;
            c.done = done;
            c.startedAt = Time.unscaledTime;
            c.StartCoroutine(c.Run());
            return c;
        }

        // ================================================================== the sequence

        private IEnumerator Run()
        {
            Playing = true;
            Setup();
            ScreenFade.Set(1f);

            // ---- 1. the branch and the nest
            Vector2 a = (Vector2)hub.transform.position + new Vector2(24f, 200f); // feet level on the branch
            float nestX = a.x + 6f;
            var eggs = BuildBranch(a, nestX);
            SetCamera(new Vector3(a.x - 1f, a.y + 4f, cam.transform.position.z));
            ScreenFade.To(0f, 1.2f);

            raccoon.position = new Vector3(a.x - 15f, a.y, 0f);
            Face(raccoon, raccoonScale, 1);
            yield return Walk(a.x - 4f, 3f);
            Anim(raccoonAnim, "idle");
            yield return new WaitForSeconds(0.5f);
            Face(raccoon, raccoonScale, -1); // a look back: nobody around?
            yield return new WaitForSeconds(0.55f);
            Face(raccoon, raccoonScale, 1);
            yield return new WaitForSeconds(0.3f);
            yield return Walk(nestX - 2.4f, 3f);
            Anim(raccoonAnim, "idle");
            yield return new WaitForSeconds(0.35f);

            // grab the nearest egg, a happy little hop
            Anim(raccoonAnim, "attack");
            Transform egg = eggs[0];
            Vector3 eggHome = egg.position;
            var eggSr = egg.GetComponent<SpriteRenderer>();
            eggSr.sortingOrder = 11; // in its paws, in front
            yield return Lerp(0.18f, k => egg.position = Vector3.Lerp(eggHome, HandPos(), k));
            Sfx.Play("pickup", 0.6f);
            Anim(raccoonAnim, "jump");
            float y0 = raccoon.position.y;
            yield return Lerp(0.4f, k =>
            {
                raccoon.position = new Vector3(raccoon.position.x, y0 + Mathf.Sin(k * Mathf.PI) * 0.6f, 0f);
                egg.position = HandPos();
            });
            Anim(raccoonAnim, "idle");
            yield return new WaitForSeconds(0.45f);

            // a shadow grows over it… a screech
            Vector2 at = raccoon.position;
            var shadow = Box("Shadow", ProceduralSprites.SoftCircle, at + new Vector2(0f, 0.05f), new Vector2(0.5f, 0.2f),
                             new Color(0f, 0f, 0f, 0f), 9); // on the branch, behind the raccoon
            Sfx.Play("boss_screech", 0.9f, 0f);
            yield return Lerp(0.8f, k =>
            {
                shadow.transform.localScale = Scale(shadow.sprite, Vector2.Lerp(new Vector2(0.5f, 0.2f), new Vector2(3.4f, 0.7f), k));
                shadow.color = new Color(0f, 0f, 0f, 0.5f * k);
            });
            Anim(raccoonAnim, "hurt"); // startled: the egg rolls back into the nest
            Face(raccoon, raccoonScale, 1);
            Vector3 eggFrom = egg.position;
            eggSr.sortingOrder = 3;
            StartCoroutine(Lerp(0.35f, k => egg.position = Vector3.Lerp(eggFrom, eggHome, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.5f));

            // the swoop
            Vector2 talons = at + Vector2.up * carryDrop;
            bird.position = new Vector3(a.x + 17f, a.y + 13f, 0f);
            Face(bird, birdScale, -1);
            Anim(birdAnim, "air");
            Vector2 b0 = bird.position;
            yield return Lerp(0.55f, k => bird.position = Bezier(b0, new Vector2(at.x + 6f, at.y + 1f), talons, k * k));
            Sfx.Play("hit", 1f, 0f);
            CameraShake.Add(0.45f);
            FxSprite.Ring(at + Vector2.up * 0.8f, 1.8f, new Color(1f, 0.95f, 0.85f, 0.9f), 0.25f);
            Destroy(shadow.gameObject);
            carrying = true;
            Anim(raccoonAnim, "fall");
            Sfx.Play("boss_screech", 0.7f, 0f, 1.15f);

            // carried off, up and out of sight
            Vector2 c0 = bird.position, c2 = new(a.x - 9f, a.y + 17f);
            StartCoroutine(FadeAfter(0.75f, 1f, 0.6f));
            yield return Lerp(1.4f, k =>
            {
                wriggle = 0.4f;
                bird.position = Bezier(c0, new Vector2(c0.x - 1f, c0.y + 6f), c2, k * k);
            });
            while (ScreenFade.Busy) yield return null;
            ClearSet();

            // ---- 2. over the Crown Nest
            Rect h = hub.Bounds;
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            float dropX = h.x + 14.5f; // a clear column: lands on the floor between the ledges
            float camX = Mathf.Clamp(dropX + 3f, h.xMin + halfW, h.xMax - halfW);
            float camY = h.yMax - halfH;
            SetCamera(new Vector3(camX, camY, cam.transform.position.z));
            float flyY = h.yMax - 0.8f;
            bird.position = new Vector3(camX - halfW - 5f, flyY, 0f);
            Face(bird, birdScale, 1);
            Anim(raccoonAnim, "fall");
            ScreenFade.To(0f, 0.7f);

            Vector2 f0 = bird.position, f1 = new(dropX, flyY);
            yield return Lerp(2.4f, k =>
            {
                float e = 1f - (1f - k) * (1f - k); // slows as it arrives
                bird.position = (Vector3)Vector2.Lerp(f0, f1, e) + Vector3.up * (Mathf.Sin(Time.time * 6f) * 0.15f);
                wriggle = 0.2f;
            });

            // the wriggle
            float wStart = Time.time;
            bool hurtPose = false;
            while (Time.time - wStart < 1.3f)
            {
                wriggle = 1f;
                bird.position = (Vector3)f1 + Vector3.up * (Mathf.Sin(Time.time * 6f) * 0.15f);
                bool pose = Mathf.Repeat((Time.time - wStart) * 5f, 1f) < 0.5f;
                if (pose != hurtPose) { hurtPose = pose; Anim(raccoonAnim, pose ? "hurt" : "fall"); }
                yield return null;
            }

            // a swipe, she shrieks and lets go
            wriggle = 0f;
            Anim(raccoonAnim, "attack_up");
            Sfx.Play("slash", 1f);
            yield return new WaitForSeconds(0.12f);
            Sfx.Play("hit", 0.8f);
            Sfx.Play("boss_screech", 0.8f, 0f, 1.25f);
            FxSprite.Ring((Vector2)bird.position + Vector2.up * 0.5f, 1.6f, new Color(1f, 0.9f, 0.6f, 0.9f), 0.25f);
            CameraShake.Add(0.3f);
            Anim(birdAnim, "screech");
            carrying = false;
            ReleasePlayer(raccoon.position);
            StartCoroutine(BirdFlees());

            // fall into the nest
            yield return new WaitForSeconds(0.25f);
            float fallStart = Time.time;
            while (!player.IsGrounded && Time.time - fallStart < 5f) yield return null;
            CameraShake.Add(0.25f);
            yield return new WaitForSeconds(0.9f);
            Finish();
        }

        private IEnumerator BirdFlees()
        {
            Vector2 p0 = bird.position;
            Rect h = hub.Bounds;
            Vector2 p2 = new(h.xMax + 8f, h.yMax + 7f);
            yield return new WaitForSeconds(0.3f);
            Anim(birdAnim, "air");
            yield return Lerp(1.4f, k => bird.position = Bezier(p0, new Vector2(p0.x + 3f, p0.y - 1f), p2, k * k));
            bird.gameObject.SetActive(false);
        }

        // ================================================================== setup / teardown

        private void Setup()
        {
            cam = Camera.main;
            input = player.GetComponent<PlayerInputReader>();
            playerBody = player.GetComponent<Rigidbody2D>();
            if (input) input.enabled = false;
            if (playerBody) { playerBody.linearVelocity = Vector2.zero; playerBody.simulated = false; }
            if (cam && cam.TryGetComponent(out roomCam)) roomCam.enabled = false;
            camOwned = true;

            // puppets: copies of the real art (placeholder boxes if there's none). Copied before the player is hidden.
            var pa = player.GetComponent<PlayerAnimator>();
            Animator src = pa ? pa.Animator : null;
            raccoon = Puppet("Raccoon (cold open)", src ? src.gameObject : null, src ? Abs(src.transform.lossyScale) : Vector3.one,
                             new Vector2(0.9f, 1.4f), new Color(0.45f, 0.42f, 0.4f), out raccoonAnim);
            raccoonScale = raccoon.localScale;
            var raccoonSr = raccoon.GetComponentInChildren<SpriteRenderer>();
            if (raccoonSr && raccoonSr.sprite) carryDrop = Mathf.Clamp(raccoonSr.bounds.size.y * 0.85f, 0.8f, 2.2f);

            Transform birdArt = birdPrefab ? birdPrefab.transform.Find("Art") : null;
            Vector3 bScale = birdArt ? Abs(Vector3.Scale(birdArt.localScale, birdPrefab.transform.localScale)) : Vector3.one;
            bird = Puppet("Nest Mother (cold open)", birdArt ? birdArt.gameObject : null, bScale,
                          new Vector2(3f, 2.2f), new Color(0.3f, 0.22f, 0.2f), out birdAnim);
            birdScale = bird.localScale;
            bird.position = new Vector3(0f, -10000f, 0f);

            foreach (var sr in player.GetComponentsInChildren<SpriteRenderer>())
                if (sr.enabled) { sr.enabled = false; hiddenPlayerRenderers.Add(sr); }
        }

        private Transform Puppet(string name, GameObject art, Vector3 scale, Vector2 boxSize, Color boxColor, out Animator anim)
        {
            GameObject go;
            if (art)
            {
                go = Instantiate(art);
                go.name = name;
                go.transform.localScale = scale;
                foreach (var b in go.GetComponentsInChildren<MonoBehaviour>()) b.enabled = false; // art only
                foreach (var col in go.GetComponentsInChildren<Collider2D>()) col.enabled = false;
                foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true)) { sr.enabled = true; sr.color = Color.white; }
            }
            else
            {
                go = new GameObject(name);
                var sr = Box("Body", ProceduralSprites.Square, Vector2.zero, boxSize, boxColor, 10);
                sr.transform.SetParent(go.transform, false);
                sr.transform.localPosition = new Vector3(0f, boxSize.y * 0.5f, 0f); // the transform is the feet
            }
            anim = go.GetComponentInChildren<Animator>();
            if (anim) anim.enabled = true;
            spawned.Add(go);
            return go.transform;
        }

        /// <summary>Hand the scene back to the real player, in the air where the puppet was (feet there).</summary>
        private void ReleasePlayer(Vector3 feet)
        {
            raccoon.gameObject.SetActive(false);
            foreach (var sr in hiddenPlayerRenderers) if (sr) sr.enabled = true;
            hiddenPlayerRenderers.Clear();
            if (playerBody) playerBody.simulated = true;
            player.Teleport((Vector2)feet + Vector2.up * 0.75f); // the player's center is above its feet
            camOwned = false;
            if (roomCam) { roomCam.enabled = true; roomCam.SyncToCurrent(); }
        }

        private void Finish()
        {
            if (finished) return;
            finished = true;
            StopAllCoroutines();
            ClearSet();
            foreach (var go in spawned) if (go) Destroy(go);
            spawned.Clear();
            foreach (var sr in hiddenPlayerRenderers) if (sr) sr.enabled = true;
            hiddenPlayerRenderers.Clear();
            if (playerBody) playerBody.simulated = true;
            if (roomCam && !roomCam.enabled) { roomCam.enabled = true; roomCam.SetFixedBounds(hub.Bounds); }
            camOwned = false;
            if (input && !GameMenus.IsOpen) input.enabled = true;
            Playing = false;
            SaveFile.Data.seenIntro = true;
            SaveFile.Write();
            done?.Invoke();
            Destroy(gameObject);
        }

        private void Skip()
        {
            if (finished) return;
            StopAllCoroutines();
            ScreenFade.FlashIn(0.5f);
            if (playerBody) playerBody.simulated = true;
            player.Teleport(hub.Spawn);
            if (roomCam) { roomCam.enabled = true; roomCam.SetFixedBounds(hub.Bounds); }
            Finish();
        }

        private void OnDestroy()
        {
            if (!finished) Playing = false;
            foreach (var go in spawned) if (go) Destroy(go);
            ClearSet();
        }

        // ================================================================== per frame

        private void Update()
        {
            if (finished || !skippable || GameMenus.IsOpen || Time.unscaledTime - startedAt < 0.4f) return; // not the key that started it
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool skip = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                                        kb.escapeKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame)) ||
                        (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));
            if (skip) Skip();
        }

        private void LateUpdate()
        {
            if (carrying && raccoon && bird)
            {
                Vector3 jitter = wriggle > 0f
                    ? new Vector3(Mathf.Sin(Time.time * 47f) * 0.13f, Mathf.Sin(Time.time * 31f) * 0.05f, 0f) * wriggle
                    : Vector3.zero;
                raccoon.position = bird.position + Vector3.down * carryDrop + jitter;
                raccoon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 23f) * 12f * wriggle);
            }
            if (camOwned && cam) cam.transform.position = camBase + (Vector3)CameraShake.Tick(Time.unscaledDeltaTime);
        }

        private void OnGUI()
        {
            if (finished || !skippable) return;
            float s = Screen.height / 540f;
            hintStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight };
            hintStyle.fontSize = Mathf.RoundToInt(12 * s);
            hintStyle.normal.textColor = hintStyle.hover.textColor = new Color(1f, 1f, 1f, 0.55f);
            GUI.depth = -60; // over the fade
            GUI.Label(new Rect(0, 0, Screen.width - 14f * s, Screen.height - 10f * s), "[Space / A]  skip", hintStyle);
        }

        // ================================================================== the set (greybox)

        /// <summary>A long branch with the Nest Mother's nest (three eggs). Returns the eggs, nearest first.</summary>
        private Transform[] BuildBranch(Vector2 a, float nestX)
        {
            // canopy behind
            var leaf = new Color(0.2f, 0.36f, 0.22f);
            var rng = new System.Random(7);
            for (int i = 0; i < 9; i++)
            {
                float x = a.x - 16f + i * 4f + (float)rng.NextDouble() * 2f, y = a.y + 2f + (float)rng.NextDouble() * 8f;
                float size = 5f + (float)rng.NextDouble() * 4f;
                Box("Leaves", ProceduralSprites.SoftCircle, new Vector2(x, y), new Vector2(size, size * 0.8f),
                    Color.Lerp(leaf, Color.black, (float)rng.NextDouble() * 0.3f), -20);
            }
            // the branch (its top is the feet line)
            Box("Branch", ProceduralSprites.Square, a + new Vector2(0f, -0.8f), new Vector2(46f, 1.6f), new Color(0.36f, 0.24f, 0.16f), 0);
            Box("Bark", ProceduralSprites.Square, a + new Vector2(0f, -1.45f), new Vector2(46f, 0.3f), new Color(0.26f, 0.17f, 0.11f), 1);
            Box("Moss", ProceduralSprites.Square, a + new Vector2(0f, -0.06f), new Vector2(46f, 0.14f), new Color(0.32f, 0.48f, 0.24f), 1);
            // the nest: back of the bowl, eggs, then the front rim over them
            Box("NestBack", ProceduralSprites.SoftCircle, new Vector2(nestX, a.y + 0.6f), new Vector2(5.2f, 2.2f), new Color(0.44f, 0.31f, 0.18f), 2);
            var eggs = new Transform[3];
            float[] ex = { -0.95f, 0f, 0.95f }, ey = { 1.25f, 1.45f, 1.25f };
            for (int i = 0; i < 3; i++)
                eggs[i] = Box("Egg", ProceduralSprites.SoftCircle, new Vector2(nestX + ex[i], a.y + ey[i]), new Vector2(0.75f, 0.95f),
                              new Color(0.94f, 0.91f, 0.8f), 3).transform;
            Box("NestFront", ProceduralSprites.SoftCircle, new Vector2(nestX, a.y + 0.35f), new Vector2(5.6f, 1.5f), new Color(0.35f, 0.24f, 0.13f), 4);
            for (int i = 0; i < 6; i++)
            {
                var twig = Box("Twig", ProceduralSprites.Square, new Vector2(nestX - 2.2f + i * 0.9f, a.y + 0.5f + (i % 2) * 0.25f),
                               new Vector2(1.6f, 0.12f), new Color(0.27f, 0.18f, 0.1f), 5);
                twig.transform.rotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 18f : -14f);
            }
            return eggs;
        }

        private readonly List<GameObject> set = new();

        private void ClearSet()
        {
            foreach (var go in set) if (go) Destroy(go);
            set.Clear();
        }

        private SpriteRenderer Box(string name, Sprite sprite, Vector2 center, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.position = center;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            go.transform.localScale = Scale(sprite, size);
            set.Add(go);
            return sr;
        }

        // ================================================================== helpers

        private IEnumerator Walk(float toX, float speed)
        {
            Face(raccoon, raccoonScale, toX > raccoon.position.x ? 1 : -1);
            Anim(raccoonAnim, "run", 0.6f); // a tiptoe: slow legs
            while (Mathf.Abs(raccoon.position.x - toX) > 0.01f)
            {
                var p = raccoon.position;
                p.x = Mathf.MoveTowards(p.x, toX, speed * Time.deltaTime);
                raccoon.position = p;
                yield return null;
            }
            if (raccoonAnim) raccoonAnim.speed = 1f;
        }

        private static IEnumerator Lerp(float seconds, Action<float> step)
        {
            float start = Time.time;
            while (Time.time - start < seconds)
            {
                step(Mathf.Clamp01((Time.time - start) / seconds));
                yield return null;
            }
            step(1f);
        }

        private IEnumerator FadeAfter(float delay, float alpha, float seconds)
        {
            yield return new WaitForSeconds(delay);
            ScreenFade.To(alpha, seconds);
        }

        private Vector3 HandPos() => raccoon.position + new Vector3(0.45f * Mathf.Sign(raccoon.localScale.x), 0.75f, 0f);

        private void SetCamera(Vector3 p)
        {
            camBase = p;
            if (cam) cam.transform.position = p;
        }

        private static void Anim(Animator a, string tag, float speed = 1f)
        {
            if (a == null || a.runtimeAnimatorController == null) return;
            a.speed = speed;
            int hash = Animator.StringToHash(tag);
            if (a.HasState(0, hash)) a.Play(hash, 0, 0f);
        }

        private static void Face(Transform t, Vector3 baseScale, int dir) =>
            t.localScale = new Vector3(Mathf.Abs(baseScale.x) * dir, baseScale.y, baseScale.z);

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t) =>
            Vector2.Lerp(Vector2.Lerp(a, b, t), Vector2.Lerp(b, c, t), t);

        private static Vector3 Scale(Sprite sprite, Vector2 size)
        {
            Vector2 unit = sprite ? (Vector2)sprite.bounds.size : Vector2.one;
            return new Vector3(size.x / unit.x, size.y / unit.y, 1f);
        }

        private static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
