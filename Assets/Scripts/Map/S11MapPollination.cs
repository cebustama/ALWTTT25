using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ALWTTT.Map
{
    /// <summary>
    /// [S11 / D5=B] The map after the Queen is won: Asteroide City blooms. Provisional, all
    /// by code except the map itself: Matías's pollinated map (Resources/Sprites/Map/
    /// mapa-polen) fades in over the normal one (Claudio 26-nov: «transición de alpha»),
    /// flowers pop up along the travelled path and around the nodes, pollen drifts up, and
    /// a banner offers «Volver al menú». Without that sprite, a warm tint stands in.
    /// Everything lives in the map scene (own canvas included), so it dies with it.
    /// </summary>
    public class S11MapPollination : MonoBehaviour
    {
        private static Sprite s_flower, s_dot;

        private readonly List<(Transform t, float target)> _pop = new List<(Transform, float)>();
        private readonly List<(Transform t, Vector3 v, float phase)> _pollen = new List<(Transform, Vector3, float)>();
        private Rect _view;
        private int _minOrder = int.MinValue;   // flowers and pollen stay above the new map

        [SerializeField] private float fadeDelay = 0.3f;
        [SerializeField] private float fadeSeconds = 2.5f;

        public void Play(IList<Transform> pathPoints, SpriteRenderer reference, Camera cam, System.Action toMenu)
        {
            cam = cam != null ? cam : Camera.main;
            if (cam == null) return;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            var c = cam.transform.position;
            _view = new Rect(c.x - w / 2f, c.y - h / 2f, w, h);

            if (!FadeInPollinatedArt()) Tint();
            var rng = new System.Random(1211);
            int flowers = 0;
            var root = new GameObject("S11_Polinizado").transform;
            root.SetParent(transform, false);

            // Flowers: clusters on every point of the path (past gigs, nodes), more along
            // the segments between them, and a scatter over the whole view.
            for (int i = 0; i < pathPoints.Count; i++)
            {
                if (pathPoints[i] == null) continue;
                Vector3 p = pathPoints[i].position;
                for (int k = 0; k < 6; k++) flowers += Flower(root, p + Jitter(rng, 1.6f), reference, rng, 0.08f * flowers);
                if (i + 1 < pathPoints.Count && pathPoints[i + 1] != null)
                {
                    Vector3 q = pathPoints[i + 1].position;
                    for (int k = 1; k < 6; k++)
                        flowers += Flower(root, Vector3.Lerp(p, q, k / 6f) + Jitter(rng, 0.9f), reference, rng, 0.08f * flowers);
                }
            }
            for (int k = 0; k < 40; k++)
                flowers += Flower(root, new Vector3(_view.x + (float)rng.NextDouble() * _view.width,
                    _view.y + (float)rng.NextDouble() * _view.height, 0f), reference, rng, 0.6f + 0.05f * k);

            for (int k = 0; k < 45; k++) Pollen(root, reference, rng);

            Banner(toMenu);
            Debug.Log($"[S11] Mapa polinizado: {flowers} flores, {_pollen.Count} granos de polen.");
        }

        private static Vector3 Jitter(System.Random r, float radius) =>
            new Vector3(((float)r.NextDouble() * 2f - 1f) * radius, ((float)r.NextDouble() * 2f - 1f) * radius * 0.6f, 0f);

        /// <summary>The pollinated map over MapArt, same bounds, alpha 0 → 1.</summary>
        private bool FadeInPollinatedArt()
        {
            var art = GameObject.Find("MapArt");
            var baseSr = art != null ? art.GetComponent<SpriteRenderer>() : null;
            var sprite = Resources.Load<Sprite>("Sprites/Map/mapa-polen");
            if (baseSr == null || sprite == null)
            {
                Debug.LogWarning("[S11] Mapa polinizado: falta MapArt o el sprite «mapa-polen»; uso el tinte.");
                return false;
            }
            var sr = new GameObject("S11_MapaPolen").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            var b = baseSr.bounds; var s = sprite.bounds.size;
            sr.transform.position = new Vector3(b.center.x, b.center.y, baseSr.transform.position.z);
            sr.transform.localScale = new Vector3(b.size.x / s.x, b.size.y / s.y, 1f);
            sr.sprite = sprite;
            sr.sharedMaterial = baseSr.sharedMaterial;
            sr.sortingLayerID = baseSr.sortingLayerID;
            sr.sortingOrder = baseSr.sortingOrder + 1;
            sr.color = new Color(1f, 1f, 1f, 0f);
            _minOrder = sr.sortingOrder + 1;
            StartCoroutine(Fade(sr));
            Debug.Log($"[S11] Mapa polinizado: fundido del arte de Matías ({fadeSeconds:0.0} s).");
            return true;
        }

        private IEnumerator Fade(SpriteRenderer sr)
        {
            yield return new WaitForSeconds(fadeDelay);
            for (float t = 0f; t < fadeSeconds && sr != null; t += Time.deltaTime)
            {
                sr.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, t / fadeSeconds));
                yield return null;
            }
            if (sr != null) sr.color = Color.white;
        }

        private static void Tint()
        {
            var art = GameObject.Find("MapArt");
            if (art == null) return;
            foreach (var sr in art.GetComponentsInChildren<SpriteRenderer>())
                sr.color = new Color(1f, 0.9f, 0.95f, sr.color.a);   // a touch warmer and pinker
        }

        private static readonly Color[] Petals =
        {
            new Color(1f, 0.55f, 0.78f), new Color(1f, 0.85f, 0.35f), new Color(0.75f, 0.6f, 1f),
            new Color(1f, 1f, 1f), new Color(0.55f, 0.95f, 0.75f),
        };

        private int Flower(Transform root, Vector3 pos, SpriteRenderer reference, System.Random r, float delay)
        {
            var sr = new GameObject("Flor").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, (float)r.NextDouble() * 360f);
            sr.transform.localScale = Vector3.zero;
            sr.sprite = FlowerSprite();
            sr.color = Petals[r.Next(Petals.Length)];
            Match(sr, reference, -2);
            float size = 0.35f + (float)r.NextDouble() * 0.45f;
            _pop.Add((sr.transform, size));
            StartCoroutine(PopIn(sr.transform, size, delay));
            return 1;
        }

        private void Pollen(Transform root, SpriteRenderer reference, System.Random r)
        {
            var sr = new GameObject("Polen").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.transform.position = new Vector3(_view.x + (float)r.NextDouble() * _view.width,
                _view.y + (float)r.NextDouble() * _view.height, 0f);
            float s = 0.12f + (float)r.NextDouble() * 0.18f;
            sr.transform.localScale = Vector3.one * s;
            sr.sprite = DotSprite();
            sr.color = new Color(1f, 0.92f, 0.45f, 0.75f);
            Match(sr, reference, +5);
            _pollen.Add((sr.transform, new Vector3(0f, 0.25f + (float)r.NextDouble() * 0.35f, 0f), (float)r.NextDouble() * 6.28f));
        }

        private void Match(SpriteRenderer sr, SpriteRenderer reference, int orderOffset)
        {
            if (reference == null) return;
            // Same material as the nodes: the default sprite material is lit by 2D lights
            // and renders black on this map (same fix as the path dots).
            sr.sharedMaterial = reference.sharedMaterial;
            sr.sortingLayerID = reference.sortingLayerID;
            sr.sortingOrder = Mathf.Max(reference.sortingOrder + orderOffset, _minOrder);
        }

        private static IEnumerator PopIn(Transform t, float size, float delay)
        {
            yield return new WaitForSeconds(delay);
            for (float u = 0f; u < 1f && t != null; u += Time.deltaTime / 0.35f)
            {
                // Overshoot a little, then settle.
                float k = 1f + 0.35f * Mathf.Sin(u * Mathf.PI) * (1f - u);
                t.localScale = Vector3.one * size * Mathf.SmoothStep(0f, 1f, u) * k;
                yield return null;
            }
            if (t != null) t.localScale = Vector3.one * size;
        }

        private void Update()
        {
            for (int i = 0; i < _pollen.Count; i++)
            {
                var (t, v, phase) = _pollen[i];
                if (t == null) continue;
                var p = t.position + (v + new Vector3(Mathf.Sin(Time.time + phase) * 0.15f, 0f, 0f)) * Time.deltaTime;
                if (p.y > _view.yMax + 0.5f) p.y = _view.yMin - 0.5f;   // wrap: endless drift
                t.position = p;
            }
            // Flowers sway a little.
            for (int i = 0; i < _pop.Count; i++)
            {
                var t = _pop[i].t;
                if (t == null) continue;
                t.Rotate(0f, 0f, Mathf.Sin(Time.time * 1.3f + i) * 8f * Time.deltaTime);
            }
        }

        // ── banner ────────────────────────────────────────────────────────────
        private void Banner(System.Action toMenu)
        {
            // [S11] Smoke 7: the first Canvas found was the UI one that survives scene loads,
            // so the banner followed to the menu. Its own canvas, child of this map object,
            // dies with the map.
            var cgo = new GameObject("S11_BannerCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // The ship button of this scene makes no sense once the tour is over.
            foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (b.gameObject.scene != gameObject.scene) continue;
                var label = b.GetComponentInChildren<TMP_Text>(true);
                var legacy = b.GetComponentInChildren<Text>(true);
                string txt = label != null ? label.text : legacy != null ? legacy.text : "";
                if (txt.Contains("nave")) { b.gameObject.SetActive(false); Debug.Log("[S11] Mapa polinizado: oculto «Volver a la nave»."); }
            }

            var panel = new GameObject("S11_Banner", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)panel.transform;
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.86f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(760f, 190f);
            panel.GetComponent<Image>().color = new Color(0.10f, 0.05f, 0.18f, 0.82f);

            var title = Text(rt, "Asteroide City florece", 54f, new Color(1f, 0.84f, 0.29f), new Vector2(0.5f, 0.70f));   // ✦ IA
            title.fontStyle = FontStyles.Bold;
            Text(rt, "La Reina quedó encantada: su colmena poliniza el lugar.", 26f, Color.white, new Vector2(0.5f, 0.42f)); // ✦ IA

            var bgo = new GameObject("Volver al menú", typeof(RectTransform), typeof(Image), typeof(Button));
            var brt = (RectTransform)bgo.transform;
            brt.SetParent(rt, false);
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.14f);
            brt.sizeDelta = new Vector2(300f, 52f);
            bgo.GetComponent<Image>().color = new Color(1f, 0.84f, 0.29f);
            var bl = Text(brt, "Volver al menú", 28f, new Color(0.10f, 0.05f, 0.18f), new Vector2(0.5f, 0.5f));   // ✦ IA
            bl.fontStyle = FontStyles.Bold;
            ((RectTransform)bl.transform).sizeDelta = brt.sizeDelta;
            bgo.GetComponent<Button>().onClick.AddListener(() => { Debug.Log("[S11] Mapa polinizado: volver al menú."); toMenu?.Invoke(); });
        }

        private static TextMeshProUGUI Text(RectTransform parent, string s, float size, Color c, Vector2 anchor)
        {
            var go = new GameObject("Texto", typeof(RectTransform));
            var t = go.AddComponent<TextMeshProUGUI>();
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(parent.sizeDelta.x - 40f, size * 1.4f);
            t.text = s; t.fontSize = size; t.color = c;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        // ── generated sprites (no texture assets) ─────────────────────────────
        private static Sprite FlowerSprite()
        {
            if (s_flower != null) return s_flower;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            Vector2 c = new Vector2(n / 2f, n / 2f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float a = 0f;
                    for (int k = 0; k < 5; k++)   // five round petals
                    {
                        float ang = k * Mathf.PI * 2f / 5f;
                        Vector2 pc = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 15f;
                        a = Mathf.Max(a, Mathf.Clamp01(12.5f - Vector2.Distance(p, pc)));
                    }
                    float centre = Mathf.Clamp01(8.5f - Vector2.Distance(p, c));
                    // White petals (tinted by the renderer) with a golden centre.
                    Color col = Color.Lerp(Color.white, new Color(1f, 0.78f, 0.2f), centre);
                    col.a = Mathf.Max(a, centre);
                    px[y * n + x] = col;
                }
            tex.SetPixels(px); tex.Apply();
            s_flower = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return s_flower;
        }

        private static Sprite DotSprite()
        {
            if (s_dot != null) return s_dot;
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)))));
            tex.Apply();
            s_dot = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return s_dot;
        }
    }
}
