using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ALWTTT.UI
{
    /// <summary>
    /// [S11] Game Over dressed by code, without hand-editing the scene (Claudio 26-nov:
    /// «la pantalla de GameOver está feísima»): the title screen's cover art darkened behind
    /// everything, the title in the Big Num's yellow with a blue outline, the stats in a dark
    /// box with Matías's digits, and the button under them instead of on top of the text.
    /// Finds the scene's own objects by name; whatever is missing is skipped with a warning.
    /// Better stats (Vibe dealt, biggest combo…) are POST-DEMO.
    /// </summary>
    public static class S11GameOverStyle
    {
        private static readonly Color Yellow = new Color(1f, 0.84f, 0.29f, 1f);
        private static readonly Color Blue = new Color(0.05f, 0.25f, 0.55f, 1f);
        private static readonly Color Box = new Color(0.08f, 0.04f, 0.14f, 0.82f);

        public static void Apply(Transform root)
        {
            int done = 0;

            // 1. The canvas was Constant Pixel Size at 800×600: everything jumped with the window.
            var scaler = root.GetComponentInParent<CanvasScaler>();
            if (scaler == null) scaler = root.GetComponentInChildren<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                done++;
            }

            // 2. Background: the cover art (title screen), darkened.
            var bg = Find(root, "Background")?.GetComponent<Image>();
            if (bg != null)
            {
                var cover = Resources.LoadAll<Sprite>("Sprites/3portada");
                if (cover != null && cover.Length > 0) bg.sprite = cover[0];
                bg.color = new Color(0.42f, 0.38f, 0.52f, 1f);
                bg.preserveAspect = false;
                Stretch((RectTransform)bg.transform);
                done++;
            }

            // 3. Title.
            var title = Find(root, "GameOverText")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                var rt = title.rectTransform;
                Place(rt, new Vector2(0.5f, 0.76f), new Vector2(1400f, 220f));
                rt.localRotation = Quaternion.Euler(0f, 0f, 3f);
                title.enableAutoSizing = false;
                title.fontSize = 170f;
                title.fontStyle = FontStyles.Bold;
                title.alignment = TextAlignmentOptions.Center;
                title.color = Yellow;
                title.outlineColor = Blue;
                title.outlineWidth = 0.28f;
                done++;
            }

            // 4. Stats in a dark box under the title.
            var stats = Find(root, "GameplayInfoText")?.GetComponent<TMP_Text>();
            if (stats != null)
            {
                var rt = stats.rectTransform;
                Place(rt, new Vector2(0.5f, 0.44f), new Vector2(900f, 260f));
                stats.enableAutoSizing = false;
                stats.fontSize = 52f;
                stats.alignment = TextAlignmentOptions.Center;
                stats.color = Color.white;
                stats.lineSpacing = 12f;

                var boxGo = new GameObject("S11_StatsBox", typeof(RectTransform), typeof(Image));
                var brt = (RectTransform)boxGo.transform;
                brt.SetParent(rt.parent, false);
                brt.SetSiblingIndex(rt.GetSiblingIndex());          // drawn just behind the text
                Place(brt, new Vector2(0.5f, 0.44f), new Vector2(980f, 300f));
                var img = boxGo.GetComponent<Image>();
                img.color = Box;
                img.raycastTarget = false;
                done++;
            }

            // 5. Button: under the box, bigger, in the game's yellow.
            var button = Find(root, "BackToTitleButton");
            if (button != null)
            {
                Place((RectTransform)button.transform, new Vector2(0.5f, 0.17f), new Vector2(520f, 110f));
                var bimg = button.GetComponent<Image>();
                if (bimg != null) bimg.color = Yellow;
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = "Volver al menú";                 // ✦ IA, pending review
                    label.enableAutoSizing = false;
                    label.fontSize = 48f;
                    label.fontStyle = FontStyles.Bold;
                    label.color = new Color(0.10f, 0.05f, 0.18f, 1f);
                    label.alignment = TextAlignmentOptions.Center;
                }
                done++;
            }

            Debug.Log($"[S11] Game Over: estilo aplicado ({done}/5 piezas).");
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            // The canvas may be a sibling of the GameOverCanvas object.
            var go = GameObject.Find(name);
            if (go != null) return go.transform;
            Debug.LogWarning($"[S11] Game Over: no encuentro «{name}».");
            return null;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }
    }
}
