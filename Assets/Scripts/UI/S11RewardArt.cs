using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ALWTTT.UI
{
    /// <summary>
    /// [S11] «Escoge tu carta»: Matías's full-screen art (premio.png) as the reward screen.
    /// The art already paints the three card slots and the OMITIR / CONTINUAR buttons, so
    /// this component lays its live pieces over the painted ones using normalized rects
    /// (0..1 of the screen, origin bottom-left, as RectTransform anchors). Edit the rects in
    /// the Inspector if the art changes; no layout lives in the prefab.
    ///
    /// Built lazily on first Show as the last child of the RewardCanvas, so it draws above
    /// GigRewardPanel and ChoicePanel. RewardCanvas decides when to use it (Active).
    /// </summary>
    public class S11RewardArt : MonoBehaviour
    {
        [SerializeField] private bool useArt = true;
        [SerializeField] private Sprite art;

        [Header("Normalized rects over premio.png (x, y from bottom-left, width, height)")]
        [SerializeField] private Rect[] cardSlots =
        {
            new Rect(0.299f, 0.398f, 0.114f, 0.317f),
            new Rect(0.436f, 0.398f, 0.112f, 0.317f),
            new Rect(0.566f, 0.398f, 0.118f, 0.317f),
        };
        [SerializeField] private Rect skipButton = new Rect(0.4425f, 0.263f, 0.111f, 0.064f);
        [SerializeField] private Rect continueButton = new Rect(0.8625f, 0.080f, 0.114f, 0.078f);
        [SerializeField] private Rect noteArea = new Rect(0.02f, 0.015f, 0.42f, 0.06f);

        [Header("Feel")]
        [SerializeField, Tooltip("Card height as a fraction of its painted slot (1.25 = x1.3 over " +
            "the first fit, Claudio 26-nov: readable beats tidy, it may overflow the slot).")]
        private float slotFill = 1.25f;
        [SerializeField] private float noteFontSize = 30f;

        private RectTransform root;
        private readonly List<RectTransform> slots = new List<RectTransform>();
        private TextMeshProUGUI note;
        private GameObject noteBox;

        public bool Active => useArt && art != null;

        public event Action OnSkip;
        public event Action OnContinue;

        public void Show()
        {
            Build();
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            SetNote(null);
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        /// <summary>[S11] The note's box, so the caller can hang a hover tooltip on it.</summary>
        public GameObject NoteBox { get { Build(); return noteBox; } }

        public void SetNote(string text)
        {
            if (note == null) return;
            note.text = text ?? "";
            noteBox.SetActive(!string.IsNullOrEmpty(text));
        }

        /// <summary>Which painted slots to use for <paramref name="count"/> cards, left to right.</summary>
        public static int[] SlotOrder(int count)
        {
            switch (count)
            {
                case 1: return new[] { 1 };
                case 2: return new[] { 0, 2 };
                default: return new[] { 0, 1, 2 };
            }
        }

        /// <summary>Puts a spawned ChoiceCard inside painted slot <paramref name="slotIndex"/>,
        /// centered and scaled to the slot's height. The card keeps its own size.</summary>
        public void PlaceCard(RectTransform card, int slotIndex)
        {
            Build();
            Canvas.ForceUpdateCanvases();
            var slot = slots[Mathf.Clamp(slotIndex, 0, slots.Count - 1)];

            // Same size the GridLayout gave it in the old panel (cell 300×450).
            var size = new Vector2(300f, 450f);

            card.SetParent(slot, false);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = size;
            card.anchoredPosition = Vector2.zero;
            float scale = slot.rect.height * slotFill / size.y;
            card.localScale = Vector3.one * scale;

            Debug.Log($"[S11] Recompensa: carta en el hueco {slotIndex + 1} (escala {scale:0.00}, hueco {slot.rect.width:0}×{slot.rect.height:0}).");
        }

        private void Build()
        {
            if (root != null) return;

            var go = new GameObject("S11_PremioArt", typeof(RectTransform));
            root = (RectTransform)go.transform;
            root.SetParent(transform, false);
            Stretch(root, new Rect(0, 0, 1, 1));

            var bg = go.AddComponent<Image>();
            bg.sprite = art;
            bg.preserveAspect = false;
            bg.raycastTarget = true; // blocks clicks to the old panels underneath

            for (int i = 0; i < cardSlots.Length; i++)
            {
                var s = new GameObject($"Slot{i + 1}", typeof(RectTransform));
                var rt = (RectTransform)s.transform;
                rt.SetParent(root, false);
                Stretch(rt, cardSlots[i]);
                slots.Add(rt);
            }

            MakeHotspot("Omitir", skipButton, () =>
            {
                Debug.Log("[S11] Recompensa: OMITIR (sin carta).");
                OnSkip?.Invoke();
            });
            MakeHotspot("Continuar", continueButton, () =>
            {
                Debug.Log("[S11] Recompensa: CONTINUAR.");
                OnContinue?.Invoke();
            });

            // Semi-transparent box that hugs the text (Claudio 26-nov: white on the art did
            // not read). Anchored at the bottom-left corner of noteArea, sized by its content.
            noteBox = new GameObject("NoteBox", typeof(RectTransform));
            var brt = (RectTransform)noteBox.transform;
            brt.SetParent(root, false);
            brt.anchorMin = brt.anchorMax = new Vector2(noteArea.xMin, noteArea.yMin);
            brt.pivot = Vector2.zero;
            brt.anchoredPosition = Vector2.zero;
            var bgImg = noteBox.AddComponent<Image>();
            bgImg.color = new Color(0.10f, 0.05f, 0.18f, 0.72f);
            bgImg.raycastTarget = true; // hover shows what the unlocked effect is
            var hl = noteBox.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(18, 18, 8, 10);
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            var fit = noteBox.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var n = new GameObject("Note", typeof(RectTransform));
            ((RectTransform)n.transform).SetParent(brt, false);
            note = n.AddComponent<TextMeshProUGUI>();
            note.fontSize = noteFontSize;
            note.enableWordWrapping = false;
            note.alignment = TextAlignmentOptions.Left;
            note.color = Color.white;
            note.raycastTarget = false;
            noteBox.SetActive(false);
        }

        private void MakeHotspot(string name, Rect r, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            Stretch(rt, r);
            // Invisible but clickable: the button is painted in the art.
            var img = go.AddComponent<Image>();
            img.color = new Color(1, 1, 1, 0);
            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick());
            go.AddComponent<S11HoverGrow>();
        }

        private static void Stretch(RectTransform rt, Rect r)
        {
            rt.anchorMin = new Vector2(r.xMin, r.yMin);
            rt.anchorMax = new Vector2(r.xMax, r.yMax);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
