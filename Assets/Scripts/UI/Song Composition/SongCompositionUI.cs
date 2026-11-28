using ALWTTT.Cards;
using ALWTTT.Characters.Band;
using ALWTTT.Data;
using ALWTTT.Enums;
using ALWTTT.Managers;
using ALWTTT.Tooltips;                               // [SONG-PANEL-1]
using Melanchall.DryWetMidi.MusicTheory;
using MidiGenPlay;
using MidiGenPlay.Composition;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using static MidiGenPlay.MusicTheory.MusicTheory;
using static ALWTTT.Tooltips.GameTextTemplateIds;    // [SONG-PANEL-1]

namespace ALWTTT.UI
{
    public class SongCompositionUI : MonoBehaviour
    {
        private const string DebugTag = "<color=green>[SongCompositionUI]</color>:";

        [Header("Labels")]
        [SerializeField] private TextMeshProUGUI songTitleText;
        [SerializeField] private TextMeshProUGUI songThemeText;

        [Header("Controls")]
        [SerializeField] private Button playButton;
        // [GIG-UI-1] Optional label on the play button; text from the glossary (ui_gig_play_button),
        // so the button says what pressing it does. Null = icon only, as before.
        [SerializeField] private TextMeshProUGUI playButtonLabel;

        [Header("Layouts")]
        [SerializeField] private SongPartsLayoutUI partsLayout;

        [Header("Prefabs")]
        [SerializeField] private GameObject partElementPrefab;
        [SerializeField] private Image musicianIconTemplateFromScene;      // optional override

        [Header("Visual Defaults")]
        // [SONG-PANEL-1 / D-SP1-3=B] The three serialized English defaults are GONE: their
        // inspector values were monolingual player data, the same failure shape as population 8
        // (F-T6-9). Player text now comes from the glossary. Part labels are LETTERS everywhere
        // ("Part B", not "Part 2"): the old code mixed both schemes, and SongPartElementUI
        // already speaks of "the part letter".
        private static string DefaultSongTitle => GameText.Format(UiSongTitleDefault);
        private static string DefaultTheme => GameText.Format(UiSongThemeDefault);
        private static string ThemeLine(string theme) => GameText.Format(UiSongTheme, theme);
        private static string PartLabelFor(int index)
            => GameText.Format(UiPartLabel, (char)('A' + Mathf.Clamp(index, 0, 25)));

        [Header("Inspiration")]
        [SerializeField] private GameObject inspirationRoot;
        [SerializeField] private TextMeshProUGUI inspirationText;
        [SerializeField] private TextMeshProUGUI plusInspirationText;

        [Header("Inspiration Pulse [B2 / #4]")]
        [SerializeField, Tooltip("Optional pulse animator attached to the Inspiration value text. " +
            "Pops on every SetInspiration value change. Tint reflects sign of delta.")]
        private UIPulseAnimator inspirationValuePulse;
        [SerializeField, Tooltip("Optional pulse animator attached to the +N inspiration badge. " +
            "Pops when transitioning into a non-empty value (i.e. a new positive +N appears).")]
        private UIPulseAnimator plusInspirationPulse;
        [SerializeField] private Color inspirationGainColor = new Color(0.4f, 1.0f, 0.4f);
        [SerializeField] private Color inspirationLossColor = new Color(1.0f, 0.35f, 0.35f);
        [SerializeField] private Color plusInspirationFlashColor = new Color(0.55f, 0.95f, 1.0f);

        [Header("Composition Floating Text [B2 / #3]")]
        [SerializeField, Tooltip("Optional anchor for floating-text spawned on successful card apply " +
            "(TEMPO! / METER! / KEY! / RHYTHM! / etc). Leave null to skip composition floating text.")]
        private Transform compositionFxAnchor;
        [SerializeField] private Vector2 compositionFxDir = new Vector2(0f, 1.2f);
        [SerializeField, Tooltip("Per-category enabled/label/color config. " +
            "Leave null to skip composition floating text (same effect as null anchor).")]
        private CompositionFxConfigSO fxConfig;

        [Header("[HUD-COMP-1] Composition strip")]
        [SerializeField, Tooltip("Optional. Refreshes the strip's context row " +
    "(loop pips) at loop boundaries. Leave null to skip — the strip still " +
    "renders, it just stops updating the loop counter between binds.")]
        private CompositionStripDriver stripDriver;

        [Header("Dev")]
        [SerializeField] private bool useLogs = false;

        #region Model Data
        [Serializable]
        public class TrackEntry
        {
            public string musicianId;
            public TrackRole role;                 // Rhythm / Backing / Melody / Harmony
            public string info;                 // “Funk Groove”, “Pentatonic”, card name, etc
            public int inspirationGenerated;    // per-loop gain contributed by this track

            public CardType synergyType;

            public TrackStyleBundleSO styleBundle;

            // TODO: Maybe some sort of PartEffectBundle/Context?
            // Instrument overrides written by InstrumentEffect
            public MIDIInstrumentSO overrideMelodicInstrument;
            public MIDIPercussionInstrumentSO overridePercussionInstrument;
            // Type-level override (Bass / Guitar / etc.)
            public bool hasOverrideInstrumentType;
            public InstrumentType overrideInstrumentType;

            // [B2 / #3] Source card definition for hover-tooltip minicard preview.
            // Non-serialized: TrackEntry is a runtime-only struct, never written to
            // asset; we don't need Unity to persist this reference.
            [NonSerialized] public CardDefinition sourceCardDefinition;
        }

        [Serializable]
        public class PartEntry
        {
            public string label;   // [SONG-PANEL-1] set by every creator; GetPartLabel() covers null/empty
            public string tempo = "Slow";

            public int measures = 8;
            public List<TrackEntry> tracks = new();
            public bool isFinal = false;

            // Tonality
            public Tonality tonality = Tonality.Ionian;

            // Key root
            public NoteName rootNote = NoteName.C;
            public bool hasExplicitRootNote = false;

            // Time Signature
            public TimeSignature timeSignature;

            // Tempo
            public TempoRange tempoRangeOverride = TempoRange.Moderate;
            public int? absoluteBpmOverride = null;
            public float tempoScale = 1f;

            // ---- One-shot modulation direction staging (ALWTTT-MOD-DIR-2) ----------
            // Written by ApplyEffectToModel when a ModulationEffect is applied.
            // Consumed and cleared by SongConfigBuilder.Build on the next render.
            // Default Auto + null preserves current voice-leading behavior bit-identically.
            //
            // See: MidiGenPlay.Composition.ModulationOctaveHint and
            //      SongConfig.PartConfig.{ModulationOctaveHint, PreviousRootNote}.
            [NonSerialized]
            public MidiGenPlay.Composition.ModulationOctaveHint pendingModulationOctaveHint
                = MidiGenPlay.Composition.ModulationOctaveHint.Auto;

            [NonSerialized]
            public NoteName? pendingPreviousRootNote = null;
            // ------------------------------------------------------------------------
        }

        [Serializable]
        public class SongModel
        {
            public string title = "";
            public string theme = "";
            public readonly List<PartEntry> parts = new();

            public int CurrentPartIndex =>
                Mathf.Clamp(parts.Count - 1, 0, Mathf.Max(parts.Count - 1, 0));

            public PartEntry CurrentPart =>
                parts.Count == 0 ? null : parts[CurrentPartIndex];
        }
        #endregion

        private SongModel model = new();
        private readonly List<SongPartElementUI> partUIs = new();

        // [B1 / #1+#2 / D-H1+H4=α] Pending-track state per partIndex.
        // Populated by MarkTrackPending / MarkAllTracksPending (called by
        // CompositionSession when a sound-affecting card is played during
        // an active loop). Cleared by OnRenderCompleted when a fresh render
        // succeeds for that part.
        private readonly Dictionary<int, HashSet<string>> _pendingByPart = new();
        private List<string> rosterOrder = new();
        private readonly Dictionary<string, Image> iconById = new();
        private int iconReferencePartIndex = 0;

        #region Encapsulation
        public SongModel Model => model;
        public event Action<SongModel> OnChanged; // any change
        public event Action<PartEntry> OnPartChanged; // current part changes
        #endregion

        #region Lifecycle
        // [SONG-PANEL-1] Start, not Awake: these lines now read the glossary through
        // TooltipManager.Instance, and Awake order across scene objects is undefined.
        // Start runs after every Awake and still before the first rendered frame.
        private void Start()
        {
            if (songTitleText) songTitleText.text = DefaultSongTitle;
            if (songThemeText) songThemeText.text = ThemeLine(DefaultTheme);
        }
        #endregion

        #region Public API

        // [S10] Play (and its «Tocar» label) only between songs: hidden while a song plays
        // and during the audience turn (playtest 25-nov).
        private void Update()
        {
            if (!playButton) return;
            var gig = GigManager.Instance;
            if (gig == null) return;   // ship jam: untouched
            bool show = gig.CurrentGigPhase == GigPhase.PlayerTurn && !gig.IsSongPlayingNow;
            if (playButton.gameObject.activeSelf != show) playButton.gameObject.SetActive(show);
            if (playButtonLabel != null && playButtonLabel.gameObject.activeSelf != show)
                playButtonLabel.gameObject.SetActive(show);

            // [S10] Play pulses whenever it shows: each turn a NEW song starts there, and with
            // the previous song still ringing players missed it (playtest 26-nov).
            if (show && _playOutline == null)
            {
                var rects = new System.Collections.Generic.List<RectTransform> { (RectTransform)playButton.transform };
                if (playButtonLabel != null) rects.Add(playButtonLabel.rectTransform);
                _playOutline = ALWTTT.Tutorial.TutorialTracksOutline.Build("S10 Contorno de Tocar", rects, false, 8f);
            }
            else if (!show && _playOutline != null)
            {
                Destroy(_playOutline);
                _playOutline = null;
            }
        }

        private GameObject _playOutline;

        public void HookPlayButton(Action onPlay)
        {
            if (!playButton) return;

            if (playButtonLabel != null)
                playButtonLabel.text = GameText.Format(UiGigPlayButton);

            // [PLAY-TIMING-0 / D-PT4=B] onClick fires on RELEASE; the probe records the
            // pointer-DOWN on the same button. Added by code, so no prefab edit is needed.
            if (playButton.GetComponent<PlayPressTimingProbe>() == null)
                playButton.gameObject.AddComponent<PlayPressTimingProbe>();
            playButton.onClick.RemoveAllListeners();
            if (onPlay != null)
                playButton.onClick.AddListener(() => onPlay());
        }

        public void ResetSession()
        {
            model = new SongModel
            {
                title = DefaultSongTitle,
                theme = DefaultTheme
            };
            RedrawAll();
            RaiseChanged();
        }

        public void SetTheme(string theme)
        {
            model.theme = string.IsNullOrWhiteSpace(theme) ? DefaultTheme : theme;
            if (songThemeText) songThemeText.text = ThemeLine(model.theme);
            RaiseChanged();
        }

        /// <summary>
        /// Apply a Composition card to the current song model and update UI.
        /// Returns true if the card was applied.
        /// </summary>
        public bool ApplyCard(CardBase card, MusicianBase target)
        {
            return ApplyCardToPart(card, target, model.CurrentPartIndex);
        }

        /// <summary>
        /// Applies a Composition card to a specific part in the current song,
        /// using the NEW data-driven model (PrimaryKind + TrackAction / PartAction + ModifierEffects).
        ///
        /// HOW THE METHOD WORKS:
        /// ---------------------------------------------------------
        /// 1. Validates the card and ensures a PartEntry exists at partIndex.
        /// 2. Resolves the target musician (when required).
        ///
        /// 3. PRIMARY ACTION:
        ///    - If PrimaryKind == Track:
        ///         • Adds or replaces a TrackEntry for the given musician.
        ///         • Copies all style overrides from the TrackActionDescriptor.
        ///         • Stores the StyleBundle (MelodyCardConfigSO, RhythmConfigSO, etc.).
        ///
        ///    - If PrimaryKind == Part:
        ///         • Executes structural actions (Create Part, Intro, Solo, Outro, Bridge, Final).
        ///         • Uses existing helpers: BeginDraftNextPart, TryAddIntro, TryAddSolo, etc.
        ///
        /// 4. SECONDARY EFFECTS:
        ///    - Applies all ModifierEffects (Tempo, Meter, Tonality, Feel, Density)
        ///      via ApplyEffectToModel(fx, partIndex, target).
        ///
        /// 5. UI + EVENTS:
        ///    - Rebinds the updated PartEntry to the UI widget.
        ///    - Raises 'PartChanged' events so other systems (e.g. MIDI) refresh their state.
        ///
        /// Returns:
        ///     true  -> card successfully applied
        ///     false -> invalid card, missing target, invalid part, or failed helper action
        /// </summary>
        public bool ApplyCardToPart(CardBase card, MusicianBase target, int partIndex)
        {
            if (card == null || card.CardDefinition == null) return false;
            return ApplyCardDefinitionToPart(card.CardDefinition, target, partIndex);
        }

        /// <summary>[CSV-3] CardDefinition-level core of ApplyCardToPart. Body is the
        /// original verbatim with 'data' replacing 'card.CardDefinition'.</summary>
        public bool ApplyCardDefinitionToPart(CardDefinition data, MusicianBase target, int partIndex)
        {
            if (data == null || !data.IsComposition) return false;
            var comp = data.CompositionPayload;
            if (comp == null)
            {
                Log("ApplyCardDefinitionToPart: Composition card with no CompositionPayload.");
                return false;
            }

            // ---------------------------------------------------------
            // 1) ENSURE PART EXISTS
            // ---------------------------------------------------------
            var part = EnsurePartAt(partIndex);
            if (part == null)
            {
                Log($"ApplyCardToPart: could not ensure part at index={partIndex}");
                return false;
            }

            // [B2 / #3] Capture pre-apply state for diff-driven fx classification.
            // Must run BEFORE any mutation (sections 3-5 below). Cheap copy of
            // ~10 value-typed fields; not a perf concern.
            var snapshot = CaptureSnapshot(part, target,
                comp.PrimaryKind == CardPrimaryKind.Track
                    ? comp.TrackAction?.role : (TrackRole?)null);

            // ---------------------------------------------------------
            // 2) RESOLVE TARGET MUSICIAN (IF REQUIRED)
            // ---------------------------------------------------------
            string tgtId = target != null ? target.MusicianCharacterData.CharacterId : null;
            string tgtName = target != null ? target.MusicianCharacterData.CharacterName : null;

            // If this composition card requires a musician (track targeting / TrackOnly fx), enforce it here.
            if (comp.RequiresMusicianTarget && target == null)
            {
                Log("ApplyCardToPart: composition card requires a musician target, but none was provided.");
                return false;
            }

            // ---------------------------------------------------------
            // 3) PRIMARY ACTION: TRACK
            // ---------------------------------------------------------
            if (comp.PrimaryKind == CardPrimaryKind.Track)
            {
                var desc = comp.TrackAction;
                if (desc == null)
                {
                    Log("ApplyCardToPart: Track card has no TrackAction descriptor.");
                    return false;
                }

                // Track primary always requires a musician target (redundant with RequiresMusicianTarget, but clearer)
                if (target == null)
                {
                    Log("Track card requires a musician target (new model).");
                    return false;
                }

                TrackRole role = desc.role;

                // [R6 / D-R6-4=A] Authoritative Harmony gate on the EXACT part.
                // Mirrors the pre-flight so the dev debug-play path and any
                // caller that skips CanApply still cannot land a Harmony row
                // without an own Melody row. Note: EnsurePartAt has already run,
                // so an empty part may exist after this denial — same shape as
                // the existing "requires a musician target" denials above.
                if (TryGetHarmonyDenial(part, tgtId, role, out var harmonyDeny))
                {
                    Log($"[R6] Harmony play denied for '{tgtName}' ({tgtId}) on " +
                        $"partIndex={partIndex}: {harmonyDeny}", true);
                    return false;
                }

                bool ok = TryAddOrReplaceTrackOnPart(
                    part,
                    partIndex,
                    tgtId,
                    tgtName,
                    role,
                    ALWTTT.Tooltips.GameText.CardName(data),   // [TEXT-5 / F-TXT4-3] row label; tracks are keyed by (musicianId, role), never by this string
                    data,
                    desc.styleBundle);

                if (!ok) return false;
            }

            // ---------------------------------------------------------
            // 4) PRIMARY ACTION: PART
            // ---------------------------------------------------------
            else if (comp.PrimaryKind == CardPrimaryKind.Part)
            {
                var pa = comp.PartAction;
                if (pa == null)
                {
                    Log("ApplyCardToPart: Part card has no PartAction descriptor.");
                    return false;
                }

                switch (pa.action)
                {
                    case PartActionKind.CreatePart:
                        BeginDraftNextPart(
                                                        null);   // [CARD-FACE-2] letter label (PartLabelFor); customLabel deleted
                        break;

                    case PartActionKind.MarkIntro:
                        if (!TryAddIntro(pa.musicianId, null)) return false;
                        break;

                    case PartActionKind.MarkSolo:
                        if (!TryAddSolo(pa.musicianId, null)) return false;
                        break;

                    case PartActionKind.MarkOutro:
                        if (!TryAddOutro(pa.musicianId, null)) return false;
                        break;

                    case PartActionKind.MarkBridge:
                        BeginDraftNextPart(
                                                        GameText.Format(UiPartBridge));   // [CARD-FACE-2 / D-CF-21] was the literal "Bridge"
                        break;

                    case PartActionKind.MarkFinal:
                        SetPartFinal(partIndex, true);
                        break;
                }
            }
            else
            {
                Log($"ApplyCardToPart: unsupported PrimaryKind '{comp.PrimaryKind}'");
                return false;
            }

            // ---------------------------------------------------------
            // 5) SECONDARY MODIFIER EFFECTS
            // ---------------------------------------------------------
            var effects = comp.ModifierEffects;
            if (effects != null)
            {
                foreach (var fx in effects)
                    ApplyEffectToModel(fx, partIndex, target);
            }

            // ---------------------------------------------------------
            // 6) REFRESH UI + TRIGGER EVENTS
            // ---------------------------------------------------------
            RefreshPartUI(partIndex);

            // [B2 / #3] Composition floating text on successful apply.
            // Diff-driven: spawns at most one label, based on what actually
            // changed between snapshot and current part state.
            SpawnCompositionFx(data, comp, snapshot, partIndex, target);

            RaisePartChanged();
            return true;
        }


        /// <summary>
        /// Ensure there is a part at 'partIndex'. Creates missing parts up to that index,
        /// binds UI, and returns the target part. Returns null if partIndex < 0.
        /// </summary>
        private PartEntry EnsurePartAt(int partIndex)
        {
            if (partIndex < 0) return null;

            while (model.parts.Count <= partIndex)
            {
                var label = PartLabelFor(model.parts.Count);
                var p = new PartEntry
                {
                    label = label,
                    timeSignature = TimeSignature.FourFour,
                    tempo = "Slow",
                    tonality = Tonality.Ionian,
                    measures = 8,
                    tracks = new List<TrackEntry>()
                };
                model.parts.Add(p);
                AddPartUI(p);
                Log($"[EnsurePartAt] Created part '{p.label}' at " +
                    $"index={model.parts.Count - 1}");
            }

            return model.parts[partIndex];
        }

        public void PopulateMusicianIcons(IEnumerable<MusicianBase> band)
        {
            if (partsLayout == null) return;
            var root = partsLayout.MusicianIconsRoot;
            var template = musicianIconTemplateFromScene != null
                ? musicianIconTemplateFromScene
                : partsLayout.MusicianIconTemplate;
            if (root == null || template == null) return;

            // Clear old rows but keep the hidden template
            foreach (Transform c in root)
                if (c != template.transform) Destroy(c.gameObject);

            rosterOrder.Clear();
            iconById.Clear();

            if (band == null) return;

            foreach (var m in band)
            {
                if (m == null || m.MusicianCharacterData == null) continue;

                var id = m.MusicianCharacterData.CharacterId;
                var icon = m.MusicianCharacterData.CharacterIcon;

                var row = Instantiate(template, root);
                row.sprite = icon;

                // Start hidden; we will enable per current-part tracks
                row.gameObject.SetActive(false);

                rosterOrder.Add(id);
                iconById[id] = row;
            }

            // Give order to all existing parts
            foreach (var p in partUIs) p.SetRosterOrder(rosterOrder);

            // Sync icons with the CURRENT part (likely empty → all hidden)
            UpdateIconsForCurrentPart();
        }

        // [B2 / #4] Track previous values so we can detect mutations and pulse.
        private int _lastInspirationValue = int.MinValue;
        private string _lastPlusInspirationText;

        public void SetInspiration(int value)
        {
            if (inspirationText != null)
                inspirationText.text = value.ToString();

            // [B2 / #4] Pulse on change. Skip first-set (no prior baseline).
            if (_lastInspirationValue != int.MinValue
                && value != _lastInspirationValue
                && inspirationValuePulse != null)
            {
                var c = value > _lastInspirationValue
                    ? inspirationGainColor
                    : inspirationLossColor;
                inspirationValuePulse.Pulse(c);
            }
            _lastInspirationValue = value;
        }

        public void SetPlusInspiration(int amount)
        {
            if (plusInspirationText == null) return;

            string newText = amount > 0 ? $"+{amount}" : string.Empty;
            bool changed = !string.Equals(_lastPlusInspirationText, newText);
            plusInspirationText.text = newText;

            // [B2 / #4] Pulse only when the badge transitions into / changes a
            // non-empty +N (e.g. a track is added, or inspirationGenerated changes).
            // Suppressed when the badge clears (avoids a pop on hide).
            if (changed && amount > 0 && plusInspirationPulse != null)
                plusInspirationPulse.Pulse(plusInspirationFlashColor);

            _lastPlusInspirationText = newText;
        }

        /// <summary>
        /// [B2 / #4] Pop the inspiration value text in the loss color without
        /// changing the underlying value. Used as a "denied — not enough" signal
        /// when the player attempts to play a card they can't afford.
        /// </summary>
        public void FlashInspirationDenied()
        {
            if (inspirationValuePulse != null)
                inspirationValuePulse.Pulse(inspirationLossColor);
        }

        // ─── [ECON-2 / D5] Pop-up de ganancia ───────────────────────────
        [Header("ECON-2 · Pop-up de Inspiración")]
        [SerializeField, Tooltip("Color del «+N★» que sale del contador al jugar una composición.")]
        private Color inspirationPopColor = new Color(1f, 0.82f, 0.2f);
        [SerializeField, Tooltip("Color del pop-up cuando el contador ya está al máximo.")]
        private Color inspirationPopCappedColor = new Color(0.75f, 0.75f, 0.75f);
        [SerializeField] private float inspirationPopSeconds = 1.1f;
        [SerializeField] private float inspirationPopRise = 70f;
        [SerializeField] private float inspirationPopScale = 1.6f;

        /// <summary>
        /// [ECON-2] Un «+N★» de color que nace en el contador, crece y sube
        /// desvaneciéndose, más el pulso del valor. Se construye en código a partir
        /// del texto del contador: no hace falta cablear nada en el prefab.
        /// </summary>
        public void PopInspirationGain(int amount, int applied)
        {
            if (amount <= 0 || inspirationText == null) return;
            bool capped = applied <= 0;
            var color = capped ? inspirationPopCappedColor : inspirationPopColor;

            if (inspirationValuePulse != null) inspirationValuePulse.Pulse(color);

            var go = new GameObject("ECON2_InspirationPop", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(inspirationText.transform.parent, false);
            var src = inspirationText.rectTransform;
            rt.anchorMin = src.anchorMin; rt.anchorMax = src.anchorMax; rt.pivot = src.pivot;
            rt.anchoredPosition = src.anchoredPosition;
            rt.sizeDelta = new Vector2(Mathf.Max(src.sizeDelta.x, 160f), Mathf.Max(src.sizeDelta.y, 60f));

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = inspirationText.font;
            tmp.fontSize = inspirationText.fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            string star = StarGlyph(tmp.font);
            tmp.text = capped ? $"+{amount}{star} (máx.)" : $"+{amount}{star}";
            tmp.color = color;
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = new Color32(20, 30, 70, 255);

            StartCoroutine(InspirationPopRoutine(rt, tmp));
        }

        /// <summary>[ECON-2] «★» si la fuente lo tiene; si no, « Insp.» (nunca un cuadrado).</summary>
        public static string StarGlyph(TMP_FontAsset font)
        {
            if (font == null) font = TMP_Settings.defaultFontAsset;
            try
            {
                if (font != null && font.HasCharacter('★', true, true)) return "★";
            }
            catch (Exception) { }
            return " Insp.";
        }

        private System.Collections.IEnumerator InspirationPopRoutine(RectTransform rt, TextMeshProUGUI tmp)
        {
            var start = rt.anchoredPosition;
            var baseColor = tmp.color;
            float t = 0f;
            float dur = Mathf.Max(0.1f, inspirationPopSeconds);
            while (t < dur && rt != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                // crece rápido al principio y vuelve a su tamaño mientras sube
                float pop = k < 0.2f ? Mathf.Lerp(0.6f, inspirationPopScale, k / 0.2f)
                                     : Mathf.Lerp(inspirationPopScale, 1f, (k - 0.2f) / 0.8f);
                rt.localScale = Vector3.one * pop;
                rt.anchoredPosition = start + new Vector2(0f, inspirationPopRise * k);
                var c = baseColor; c.a = k < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (k - 0.6f) / 0.4f);
                tmp.color = c;
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }

        public int BeginDraftNextPart(string customLabel = null)
        {
            // The new part index is the current count (append to the end)
            int newIndex = model.parts.Count;

            // Inherit some aspects of the last part
            // TODO: When solo, inherit all other tracks, reduce volume
            var inherit = model.parts.Count > 0 ? model.parts[model.parts.Count - 1] : null;

            var label = !string.IsNullOrWhiteSpace(customLabel)
                ? customLabel
                : PartLabelFor(newIndex);

            var p = new PartEntry
            {
                label = label,
                timeSignature = inherit != null
                    ? inherit.timeSignature : TimeSignature.FourFour,
                tempo = inherit != null ? inherit.tempo : "Slow",
                tonality = inherit != null ? inherit.tonality : Tonality.Ionian,
                measures = inherit != null ? inherit.measures : 8,
                tracks = new List<TrackEntry>(),
                rootNote = inherit != null ? inherit.rootNote : NoteName.C,
                hasExplicitRootNote = inherit != null && inherit.hasExplicitRootNote
            };

            model.parts.Add(p);
            AddPartUI(p);
            SetPartVisible(newIndex, false);
            UpdateIconsForCurrentPart();
            RaisePartChanged();

            Log($"[Draft] Created next draft part '{p.label}' at index={newIndex}", true);

            return newIndex;
        }

        public bool PartHasAnyTrack(int index)
        {
            if (index < 0 || index >= model.parts.Count) return false;
            return model.parts[index].tracks != null && model.parts[index].tracks.Count > 0;
        }

        public string GetPartLabel(int partIndex)
        {
            // Defensive: no model or no parts → default label
            if (model == null || model.parts == null || model.parts.Count == 0)
                return PartLabelFor(0);

            // Clamp index into range so we never blow up on edges
            int clampedIndex = Mathf.Clamp(partIndex, 0, model.parts.Count - 1);

            var part = model.parts[clampedIndex];
            var label = part != null ? part.label : null;

            // Fallbacks if label is empty / null
            if (string.IsNullOrWhiteSpace(label))
            {
                label = PartLabelFor(clampedIndex);
            }

            return label;
        }

        public bool HasPlayableNextPart(int afterIndex)
        {
            int next = afterIndex + 1;
            return next >= 0
                && next < model.parts.Count
                && PartHasAnyTrack(next);
        }

        public bool IsPartFinal(int index)
        {
            if (index < 0 || index >= model.parts.Count) return false;
            return model.parts[index].isFinal;
        }

        public void SetPartFinal(int index, bool value)
        {
            if (index < 0 || index >= model.parts.Count) return;
            model.parts[index].isFinal = value;
            Log($"Marked part[{index}] as Final={value}");
        }

        public void SetIconReferencePartIndex(int partIndex)
        {
            iconReferencePartIndex =
                Mathf.Clamp(partIndex, 0, Mathf.Max(0, model.parts.Count - 1));
            UpdateIconsForCurrentPart();
        }


        #endregion

        #region Rules

        // Rule: Part cards (intro/solo/outro) require an existing part first
        private bool AnyPartExists() => model.parts.Count > 0;

        private bool TryAddIntro(string musicianId, string musicianName)
        {
            if (!AnyPartExists()) return false;

            var intro = new PartEntry
            {
                label = GameText.Format(UiPartIntro),
                timeSignature = model.parts[0].timeSignature,
                tempo = model.parts[0].tempo
            };

            // Single track for intro (musician who played it)
            if (!string.IsNullOrEmpty(musicianId))
            {
                intro.tracks.Add(new TrackEntry
                {
                    musicianId = musicianId,
                    info = GameText.Format(UiTrackLeadIn)
                });
            }

            // Insert at the beginning
            model.parts.Insert(0, intro);
            RedrawAll();
            UpdateIconsForCurrentPart();
            RaisePartChanged();
            return true;
        }

        private bool TryAddOutro(string musicianId, string musicianName)
        {
            if (!AnyPartExists()) return false;

            var outro = new PartEntry
            {
                label = GameText.Format(UiPartOutro),
                timeSignature = model.parts.Last().timeSignature,
                tempo = model.parts.Last().tempo
            };
            if (!string.IsNullOrEmpty(musicianId))
            {
                outro.tracks.Add(new TrackEntry
                {
                    musicianId = musicianId,
                    info = GameText.Format(UiTrackFinale)
                });
            }

            // Append at the end
            model.parts.Add(outro);
            AddPartUI(outro);
            UpdateIconsForCurrentPart();
            RaisePartChanged();
            return true;
        }

        private bool TryAddSolo(string musicianId, string musicianName)
        {
            if (!AnyPartExists()) return false;

            // Clone the current part
            var basePart = model.CurrentPart;
            var solo = new PartEntry
            {
                label = GameText.Format(UiPartSolo),
                timeSignature = basePart.timeSignature,
                tempo = basePart.tempo,
                tracks = basePart.tracks.Select(t => new TrackEntry
                {
                    musicianId = t.musicianId,
                    role = t.role,
                    info = t.info
                }).ToList()
            };

            // Replace (or insert) the selected musician track with a "Solo" entry
            if (!string.IsNullOrEmpty(musicianId))
            {
                // [BASS-1 / R2] A musician may now hold multiple role-tracks.
                // The solo improvisation deterministically targets their Melody
                // track when present (the lead voice), else their first track.
                // Identical to legacy behavior for single-track musicians.
                var existing =
                    solo.tracks.FirstOrDefault(t => t.musicianId == musicianId
                        && t.role == TrackRole.Melody)
                    ?? solo.tracks.FirstOrDefault(t => t.musicianId == musicianId);
                if (existing != null)
                {
                    existing.info = GameText.Format(UiTrackImprovisation);
                }
                else
                {
                    solo.tracks.Add(new TrackEntry
                    {
                        musicianId = musicianId,
                        info = GameText.Format(UiTrackImprovisation)
                    });
                }
            }

            // Insert after the current part
            int insertAt = model.CurrentPartIndex + 1;
            model.parts.Insert(insertAt, solo);
            RedrawAll();
            UpdateIconsForCurrentPart();
            RaisePartChanged();
            return true;
        }

        public bool CanApply(CardBase card, MusicianBase target, out string reason)
        {
            if (card == null || card.CardDefinition == null)
            { reason = "Not a composition card."; return false; }
            return CanApplyDefinition(card.CardDefinition, target, out reason);
        }

        /// <summary>
        /// [R6 / F-R6-2] Overload that names the part the play will actually land on.
        ///
        /// Why this exists: CompositionSession evaluates business rules (CanApply)
        /// BEFORE it computes the routed part index — during a running loop the
        /// drop goes to _currentPartIndex (the LOOPING part), while this class's
        /// Model.CurrentPartIndex is parts.Count-1 (the part being drafted). Any
        /// rule that depends on part CONTENT was therefore reading the wrong part.
        /// Harmony (D-R6-4=A) is the first such rule, which is why it surfaced now.
        ///
        /// Pass -1 to mean "use the model's current part" — the behavior every
        /// caller had before, preserved for the dev debug-play path (CSV-3).
        /// </summary>
        public bool CanApplyDefinition(
            CardDefinition data, MusicianBase target, out string reason, int partIndex)
        {
            _canApplyPartIndexOverride = partIndex;
            try { return CanApplyDefinition(data, target, out reason); }
            finally { _canApplyPartIndexOverride = -1; }
        }

        /// <summary>[R6 / F-R6-2] Set only for the duration of one overloaded call.
        /// -1 = fall back to Model.CurrentPart.</summary>
        private int _canApplyPartIndexOverride = -1;

        /// <summary>[R6 / F-R6-2] The part a content-dependent rule must judge.</summary>
        private PartEntry PartUnderTest =>
            (_canApplyPartIndexOverride >= 0
             && _canApplyPartIndexOverride < model.parts.Count)
                ? model.parts[_canApplyPartIndexOverride]
                : model.CurrentPart;

        public bool CanApplyDefinition(CardDefinition data, MusicianBase target, out string reason)
        {
            reason = null;
            if (data == null || !data.IsComposition)
            { reason = "Not a composition card."; return false; }

            var comp = data.CompositionPayload;
            if (comp == null) { reason = "Missing composition payload."; return false; }

            if (comp.PrimaryKind == CardPrimaryKind.Track && target == null)
            { reason = "Select a musician."; return false; }


            // [R6 / D-R6-4=A] Harmony pre-flight. Uses the CURRENT part because
            // this overload carries no partIndex and ApplyCard() targets
            // model.CurrentPartIndex — the same part the drop will land on.
            // The exact-part check lives in ApplyCardDefinitionToPart.
            if (comp.PrimaryKind == CardPrimaryKind.Track && comp.TrackAction != null)
            {
                string preflightId = target.MusicianCharacterData != null
                    ? target.MusicianCharacterData.CharacterId : null;

                if (TryGetHarmonyDenial(PartUnderTest, preflightId,
                        comp.TrackAction.role, out var harmonyReason))
                { reason = harmonyReason; return false; }
            }

            if (comp.PrimaryKind == CardPrimaryKind.Part && model.parts.Count == 0)
            {
                var pa = comp.PartAction;
                bool createsPart = pa != null && pa.action == PartActionKind.CreatePart;
                if (!createsPart)
                { reason = "Create a part first (play any Track or Part-Create card)."; return false; }
            }
            return true;
        }

        /// <summary>
        /// [R6 / D-R6-4=A] A Harmony-role track is legal on a part ONLY when the
        /// SAME musician already holds a Melody row on that part.
        ///
        /// Why the rule is "row exists" and nothing stronger: the composer
        /// (MidiGenPlay HarmonyTrackComposer, D-H1-5a=B) looks for the harmony
        /// musician's OWN melody first and only then falls back to the first
        /// melody in list order. Denying the play when no own melody exists keeps
        /// the card on its promise ("double YOUR melody"), keeps the diagnostic
        /// log on "self" (the observable the listening validation relies on),
        /// and removes the empty-file / warn path. The row's styleBundle is NOT
        /// required: a Solo-part copy keeps the Melody row without a bundle and
        /// still renders a melody, and the player's truth is the row they see.
        ///
        /// Single authority for the reason text. Called from the pre-flight
        /// (CanApplyDefinition, player-facing) and from the apply path
        /// (ApplyCardDefinitionToPart, exact part). Roles other than Harmony
        /// never deny here.
        /// </summary>
        private static bool TryGetHarmonyDenial(
            PartEntry part, string musicianId, TrackRole role, out string reason)
        {
            reason = null;
            if (role != TrackRole.Harmony) return false;

            bool hasOwnMelody =
                part != null && part.tracks != null && !string.IsNullOrEmpty(musicianId)
                && part.tracks.Any(t => t.musicianId == musicianId
                                     && t.role == TrackRole.Melody);
            if (hasOwnMelody) return false;

            reason = "Needs your own melody on this part first.";
            return true;
        }

        private bool TryAddOrReplaceTrackOnPart(
            PartEntry part, int partIndex,
            string musicianId, string musicianName,
            TrackRole role, string info,
            CardDefinition sourceCard,
            TrackStyleBundleSO styleBundle)
        {
            if (part == null || string.IsNullOrEmpty(musicianId)) return false;

            Log($"[ApplyCardToPart] Track '{role}' for " +
                $"'{musicianName}' ({musicianId}) on partIndex={partIndex}", true);

            int beforeCount = part.tracks != null ? part.tracks.Count : 0;

            // [ECON-2 / D5=A] La ★ se paga una vez al jugar la carta: la pista guarda 0
            // (sin ★ por loop, sin complejidad en el LoopScore, previsto = real).
            int complexity = 0;
            var synergy = sourceCard != null ? sourceCard.CardType : CardType.None;

            // [BASS-1 / D-ALWTTT-FIX=A'] Tracks are keyed by (musicianId, role).
            // Same role → replace that role's track; different role → add a new
            // track alongside. A musician can host multiple role-tracks (e.g.
            // Melody + Bassline). Previously keyed by musicianId only, which
            // RETARGETED the musician's single track instead of adding.
            var existing = part.tracks.FirstOrDefault(
                t => t.musicianId == musicianId && t.role == role);

            if (existing != null)
            {
                existing.role = role;
                existing.info = info;
                existing.inspirationGenerated = complexity;
                existing.synergyType = synergy;

                // [B3-content-cards / D-MOD-FIX=A] Preserve previous styleBundle
                // when the incoming card carries none. Cards with PrimaryKind=Track
                // and styleBundle=null (e.g. Key Lift, Push It, Half Time) act as
                // PartEffect carriers that should augment the existing track without
                // wiping its authored progression / pattern / phrase palette.
                // To explicitly clear a bundle, a dedicated sentinel would be needed
                // (no such use case today).
                if (styleBundle != null)
                    existing.styleBundle = styleBundle;

                // [TUT-REDESIGN-B] Semantic replacement only: a bundle-less
                // PartEffect carrier augments (styleBundle == null) and the same
                // card again is not a swap. Published before the pointer moves.
                if (styleBundle != null && existing.sourceCardDefinition != sourceCard)
                    ALWTTT.Sensory.SensoryEventBus.Instance?.Publish(
                        new ALWTTT.Sensory.TrackReplacedEvent(
                            musicianId, role, existing.sourceCardDefinition, sourceCard));

                existing.sourceCardDefinition = sourceCard; // [B2 / #3]
            }
            else
            {
                // [BASS-1 / D4=A] A bundle-less Track card (PartEffect carrier,
                // e.g. Key Lift) augments an EXISTING track of its role but never
                // creates an empty one: a role-track with no bundle renders as
                // "no card" in the composer and only pollutes the model/UI. The
                // part-level effect (handled upstream in ApplyCardToPart) still
                // applies; only the track mutation is skipped.
                if (styleBundle == null)
                {
                    Log($"[ApplyCardToPart] Bundle-less Track card for role " +
                        $"'{role}' and no existing ({musicianId}, {role}) track " +
                        $"— skipping track creation (D4=A).", false);
                    return true;
                }

                var entry = new TrackEntry
                {
                    musicianId = musicianId,
                    role = role,
                    info = info,
                    inspirationGenerated = complexity,
                    synergyType = synergy,
                    styleBundle = styleBundle,
                    sourceCardDefinition = sourceCard, // [B2 / #3]
                };

                part.tracks.Add(entry);
            }

            if (beforeCount == 0)
                SetPartVisible(partIndex, true);

            partUIs[partIndex].AddOrUpdateTrack(
                // [HUD-COMP-1] role travels as the ENUM now: the row renders an
                // icon, and re-parsing a string back into a TrackRole inside the
                // row would be a lossy round-trip for zero benefit.
                musicianId, role, info,
                // [DF-INSPLOOP] value survives, but it is hover-only now —
                // the +N TMP left the rest state (spec §1.2.8).
                inspirationNext: complexity +
                    ALWTTT.Cards.Effects.AddInspirationPerLoopSpec.SumFor(sourceCard),
                sourceCard: sourceCard, // [B2 / #3]
                pending: false,
                level: 1);              // R7 supplies the real level; Lv1 draws no pips
            UpdateIconsForCurrentPart();
            RaisePartChanged();
            return true;
        }


        #endregion

        #region Rendering
        private void RedrawAll()
        {
            // song title + theme
            if (songTitleText) songTitleText.text = model.title;
            if (songThemeText) songThemeText.text = ThemeLine(model.theme);

            // clear parts UI
            foreach (var p in partUIs) if (p) Destroy(p.gameObject);
            partUIs.Clear();

            if (partsLayout == null || partElementPrefab == null) return;

            for (int i = 0; i < model.parts.Count; i++)
                AddPartUI(model.parts[i]);

            UpdateIconsForCurrentPart();
        }

        // ─────────────────────────────────────────────────────────────
        // [B1 / #1+#2 / D-H1+H4=α] Pending track visualization API.
        // Called by CompositionSession.TryPlayCompositionCard (when a
        // sound-affecting card is played during an active loop) and
        // PlaySinglePartLoop (clears pending after a successful fresh
        // render).
        // ─────────────────────────────────────────────────────────────
        public void MarkTrackPending(int partIndex, string musicianId)
        {
            if (partIndex < 0 || partIndex >= partUIs.Count) return;
            if (string.IsNullOrEmpty(musicianId)) return;

            if (!_pendingByPart.TryGetValue(partIndex, out var set))
            {
                set = new HashSet<string>();
                _pendingByPart[partIndex] = set;
            }
            if (set.Add(musicianId))
                RefreshPartUI(partIndex);
        }

        public void MarkAllTracksPending(int partIndex)
        {
            if (partIndex < 0 || partIndex >= partUIs.Count) return;
            if (partIndex >= model.parts.Count) return;
            var part = model.parts[partIndex];
            if (part?.tracks == null || part.tracks.Count == 0) return;

            if (!_pendingByPart.TryGetValue(partIndex, out var set))
            {
                set = new HashSet<string>();
                _pendingByPart[partIndex] = set;
            }
            bool changed = false;
            foreach (var t in part.tracks)
            {
                if (!string.IsNullOrEmpty(t?.musicianId))
                    changed |= set.Add(t.musicianId);
            }
            Debug.Log($"[B1/Pending] MarkAllTracksPending partIndex={partIndex} " +
                $"trackCount={part.tracks.Count} markedSetSize={set.Count} changed={changed}");

            if (changed) RefreshPartUI(partIndex);
        }

        public void OnRenderCompleted(int partIndex)
        {
            if (_pendingByPart.Remove(partIndex))
                RefreshPartUI(partIndex);
        }

        private void RefreshPartUI(int partIndex)
        {
            if (partIndex < 0 || partIndex >= partUIs.Count) return;
            if (partUIs[partIndex] == null) return;
            if (partIndex >= model.parts.Count) return;
            _pendingByPart.TryGetValue(partIndex, out var pendingSet);
            partUIs[partIndex].Bind(model.parts[partIndex], pendingSet);
            ApplyRenderOnlyTracks(partIndex);
        }

        // [ECON-2 fix, 2026-11-16] Render-scope solos (a Finisher's solo, the R5-d bonus
        // solo) never enter the model: CompositionSession injects them into one render of
        // the bonus loop. The strip still has to say who is playing, or a musician with no
        // track shows an empty row while his solo sounds. Overlay rows, re-applied after
        // every Bind and cleared when the bonus loop ends.
        public readonly struct RenderOnlyTrack
        {
            public readonly string musicianId; public readonly TrackRole role;
            public readonly string info; public readonly ALWTTT.Cards.CardDefinition card;
            public RenderOnlyTrack(string musicianId, TrackRole role, string info, ALWTTT.Cards.CardDefinition card)
            { this.musicianId = musicianId; this.role = role; this.info = info; this.card = card; }
        }
        private readonly Dictionary<int, List<RenderOnlyTrack>> _renderOnlyByPart = new();

        public void ShowRenderOnlyTracks(int partIndex, List<RenderOnlyTrack> tracks)
        {
            if (tracks == null || tracks.Count == 0) { ClearRenderOnlyTracks(); return; }
            _renderOnlyByPart[partIndex] = tracks;
            RefreshPartUI(partIndex);
            Debug.Log($"[ECON-2] Tira: solo en la fila de {string.Join(", ", tracks.Select(t => $"{t.musicianId}/{t.role} «{t.info}»"))} (parte {partIndex}).");
        }

        public void ClearRenderOnlyTracks()
        {
            if (_renderOnlyByPart.Count == 0) return;
            var parts = _renderOnlyByPart.Keys.ToList();
            _renderOnlyByPart.Clear();
            foreach (var p in parts) RefreshPartUI(p);
        }

        private void ApplyRenderOnlyTracks(int partIndex)
        {
            if (!_renderOnlyByPart.TryGetValue(partIndex, out var list)) return;
            foreach (var t in list)
                partUIs[partIndex].AddOrUpdateTrack(t.musicianId, t.role, t.info, sourceCard: t.card);
        }


        private void AddPartUI(PartEntry p)
        {
            if (partsLayout == null || partElementPrefab == null) return;

            var element = Instantiate(partElementPrefab, partsLayout.ContentRoot);
            var ui = element.GetComponent<SongPartElementUI>();
            if (ui == null) return;

            ui.SetRosterOrder(rosterOrder);
            partUIs.Add(ui);

            // [HUD-COMP-1] Re-emit part identity to EVERY part, not just the new
            // one: adding part N changes the total for the N-1 that already
            // exist, and the part letter is suppressed on total == 1. Updating
            // only the newcomer would show the letter on some rows and not
            // others — the exact inconsistency that made "Part A" feel like noise.
            for (int i = 0; i < partUIs.Count; i++)
                if (partUIs[i] != null) partUIs[i].SetPartContext(i, model.parts.Count);

            if (stripDriver != null) stripDriver.Register(ui);

            RefreshPartUI(partUIs.Count - 1);
        }

        public void SetInspirationVisible(bool visible)
        {
            if (inspirationRoot != null)
                inspirationRoot.SetActive(visible);
        }
        #endregion

        #region Helpers
        private void UpdateIconsForCurrentPart()
        {
            if (iconById == null || iconById.Count == 0) return;
            var part = (iconReferencePartIndex >= 0 && iconReferencePartIndex < model.parts.Count)
                ? model.parts[iconReferencePartIndex]
                : null;

            // Always keep icons active; dim/hide according to the referenced part’s tracks.
            // If you really prefer hide/show, flip between SetActive(true/false) below.
            HashSet<string> activeIds = new();
            if (part != null && part.tracks != null)
                foreach (var t in part.tracks)
                    if (!string.IsNullOrEmpty(t.musicianId)) activeIds.Add(t.musicianId);

            foreach (var kv in iconById)
            {
                var img = kv.Value;
                if (!img) continue;

                bool hasTrack = activeIds.Contains(kv.Key);
                img.gameObject.SetActive(true);               // always visible
                var cg = img.GetComponent<CanvasGroup>() ??
                    img.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = hasTrack ? 1f : 0.35f;             // dim if not playing in this part
            }
        }

        private void RaiseChanged() => OnChanged?.Invoke(model);
        private void RaisePartChanged()
        {
            var p = model.CurrentPart;
            if (p != null) OnPartChanged?.Invoke(p);
        }

        private void SetPartVisible(int partIndex, bool visible)
        {
            if (partIndex < 0 || partIndex >= partUIs.Count) return;
            if (partUIs[partIndex] != null)
                partUIs[partIndex].gameObject.SetActive(visible);
        }

        /// <summary>
        /// Applies one effect to the composition model, honoring scope and timing.
        /// For now, we resolve timing as:
        /// - Immediate: apply to 'partIndex'
        /// - OnNextLoop: apply to 'partIndex' (UI-side, loop engine decides when audible)
        /// - OnNextPartStart: apply to 'partIndex+1' (auto-ensure)
        /// In a later pass we can forward 'timing' into ShipInteriorManager's cache invalidation logic.
        /// </summary>
        private bool ApplyEffectToModel(PartEffect fx, int partIndex, MusicianBase target)
        {
            if (fx == null) return false;

            // Resolve target index by timing
            int idx = partIndex;
            if (fx.timing == ApplyTiming.OnNextPartStart)
                idx = partIndex + 1;

            var part = EnsurePartAt(idx);
            if (part == null) return false;

            switch (fx)
            {
                case TempoEffect t:
                    {
                        switch (t.mode)
                        {
                            case TempoEffect.TempoEffectMode.Range:
                                part.tempoRangeOverride = t.tempoRange;
                                part.absoluteBpmOverride = null;
                                // label friendly
                                part.tempo = t.tempoRange.ToString();
                                break;

                            case TempoEffect.TempoEffectMode.AbsoluteBpm:
                                part.absoluteBpmOverride = t.absoluteBpm;
                                part.tempoRangeOverride = TempoRange.Fast;
                                part.tempo = $"{t.absoluteBpm} BPM";
                                break;

                            case TempoEffect.TempoEffectMode.ScaleFactor:
                                // Componer factores si se juegan varias cartas
                                part.tempoScale *= t.tempoScale;
                                part.tempo = $"×{part.tempoScale:0.##}";
                                break;
                        }

                        // [S11 / D28=A] The card may also shorten (or lengthen) the loop.
                        if (!Mathf.Approximately(t.loopMeasuresScale, 1f))
                        {
                            int before = part.measures <= 0 ? 8 : part.measures;
                            part.measures = Mathf.Clamp(Mathf.RoundToInt(before * t.loopMeasuresScale), 2, 16);
                            Debug.Log($"[S11] Loop: {before} → {part.measures} compases ({t.name}).");
                        }

                        RefreshPartUI(partIndex);
                        RaisePartChanged();
                        break;
                    }

                case MeterEffect m:
                    part.timeSignature = m.timeSignature;
                    break;

                case TonalityEffect ton:
                    {
                        Tonality chosen = ton.tonality;

                        switch (ton.mode)
                        {
                            case TonalityEffect.TonalityEffectMode.Explicit:
                                chosen = ton.tonality;
                                break;

                            case TonalityEffect.TonalityEffectMode.RandomAny:
                                chosen = GetRandomAnyTonality();
                                break;

                            case TonalityEffect.TonalityEffectMode.RandomMajorish:
                                chosen = GetRandomMajorishTonality();
                                break;

                            case TonalityEffect.TonalityEffectMode.RandomMinorish:
                                chosen = GetRandomMinorishTonality();
                                break;
                        }

                        part.tonality = chosen;

                        RefreshPartUI(idx);

                        RaisePartChanged();
                        break;
                    }

                case InstrumentEffect instFx:
                    ApplyInstrumentEffect(instFx, target, part, partIndex);
                    break;

                case ModulationEffect mod:
                    {
                        // Current key context
                        var currentMode = part.tonality;
                        var currentRoot = part.rootNote;

                        NoteName newRoot = currentRoot;

                        switch (mod.mode)
                        {
                            case ModulationEffect.ModulationMode.AbsoluteKey:
                                newRoot = mod.absoluteRoot;
                                break;

                            case ModulationEffect.ModulationMode.IntervalWithinScale:
                                {
                                    var scale = GetScaleFromTonality(currentMode, currentRoot);
                                    if (GetNoteFromScale(
                                        scale, mod.targetDegree, currentRoot, 4, out var note))
                                        newRoot = note.NoteName;
                                    break;
                                }

                            case ModulationEffect.ModulationMode.RandomAny:
                                newRoot = GetRandomNote();   // uses MusicTheory helper
                                break;

                            case ModulationEffect.ModulationMode.RandomWithinScale:
                                {
                                    var scale = GetScaleFromTonality(currentMode, currentRoot);
                                    var notes = GetNotesFromScale(scale, currentRoot, 4, 7);
                                    if (notes != null && notes.Count > 0)
                                    {
                                        int startIdx = 0;
                                        int endIdx = notes.Count;

                                        // Optionally avoid staying on tonic
                                        if (mod.excludeTonicOnRandomWithinScale && notes.Count > 1)
                                        {
                                            startIdx = 1; // skip degree 1
                                        }

                                        int idxInScale = UnityEngine.Random.Range(startIdx, endIdx);
                                        newRoot = notes[idxInScale].NoteName;
                                    }
                                    break;
                                }
                        }

                        part.rootNote = newRoot;
                        part.hasExplicitRootNote = true;

                        // ALWTTT-MOD-DIR-2: stage one-shot directional intent for
                        // the upcoming render. currentRoot is the PRE-mutation root
                        // captured at the top of this branch — that is the
                        // "previous root" the package contract requires.
                        // SongConfigBuilder copies these onto PartConfig and clears.
                        part.pendingPreviousRootNote = currentRoot;
                        part.pendingModulationOctaveHint = mod.octaveHint;

                        RefreshPartUI(idx);

                        RaisePartChanged();
                        break;
                    }
            }

            return true;
        }

        private void ApplyInstrumentEffect(
            InstrumentEffect fx,
            MusicianBase target,
            PartEntry part,
            int partIndex)
        {
            if (fx == null) return;

            // For now: we only support TrackOnly and require a target musician
            if (fx.scope == EffectScope.TrackOnly && target != null)
            {
                // [BASS-1 / D2=A] A musician may now hold multiple role-tracks.
                // The override applies to ALL of their tracks whose instrument
                // family matches the effect mode: melodic modes (SpecificMelodic,
                // InstrumentType) target non-Rhythm tracks; SpecificPercussion
                // targets Rhythm tracks. Matches the fiction ("hand this musician
                // a new instrument") and is deterministic. Identical to legacy
                // behavior for single-track musicians.
                var tgtIdFx = target.MusicianCharacterData.CharacterId;
                bool percussionMode =
                    fx.mode == InstrumentEffect.InstrumentTargetMode.SpecificPercussion;

                var matching = part.tracks.Where(t =>
                    t.musicianId == tgtIdFx
                    && (percussionMode
                        ? t.role == TrackRole.Rhythm
                        : t.role != TrackRole.Rhythm)).ToList();

                if (matching.Count == 0)
                {
                    Log($"[InstrumentEffect] No family-matching track found for " +
                        $"target '{target.name}' in part {partIndex}", false);
                    return;
                }

                // [R2c / D-R2-7] RandomFromList is resolved ONCE per
                // application, before the track loop, so a multi-track
                // musician receives a single coherent instrument (same
                // fiction as the other modes: "hand this musician a new
                // instrument"). The pick then persists as a plain
                // overrideMelodicInstrument, which already enters
                // SongConfigBuilder.ComputeHashFromTrackEntry — so caching
                // and downstream determinism are untouched.
                //
                // RNG: UnityEngine.Random on purpose. The roll happens at a
                // player-driven card play, whose ordering is not reproducible
                // from the per-song seed anyway; binding it to _songSeed would
                // imply a reproducibility that does not exist.
                MIDIInstrumentSO randomListPick = null;
                if (fx.mode == InstrumentEffect.InstrumentTargetMode.RandomFromList)
                {
                    var pool = fx.melodicInstrumentPool?
                        .Where(i => i != null)
                        .Distinct()
                        .ToList();

                    if (pool == null || pool.Count == 0)
                    {
                        Log($"[InstrumentEffect] RandomFromList on '{fx.name}' has " +
                            $"an empty pool — no override applied", false);
                        return;
                    }

                    randomListPick = pool[UnityEngine.Random.Range(0, pool.Count)];

                    Log($"[InstrumentEffect] RandomFromList '{fx.name}' picked " +
                        $"'{randomListPick.InstrumentName}' out of {pool.Count} " +
                        $"for '{target.name}' in part {partIndex}", true);
                }

                foreach (var track in matching)
                {
                    // Clear existing overrides
                    track.overrideMelodicInstrument = null;
                    track.overridePercussionInstrument = null;
                    track.hasOverrideInstrumentType = false;

                    switch (fx.mode)
                    {
                        case InstrumentEffect.InstrumentTargetMode.SpecificMelodic:
                            track.overrideMelodicInstrument = fx.melodicInstrument;
                            break;

                        case InstrumentEffect.InstrumentTargetMode.SpecificPercussion:
                            track.overridePercussionInstrument = fx.percussionInstrument;
                            break;

                        case InstrumentEffect.InstrumentTargetMode.InstrumentType:
                            track.hasOverrideInstrumentType = true;
                            track.overrideInstrumentType = fx.instrumentType;
                            break;

                        // [R2c / D-R2-7] Persisted as a specific melodic
                        // override — indistinguishable from SpecificMelodic
                        // downstream, by design.
                        case InstrumentEffect.InstrumentTargetMode.RandomFromList:
                            track.overrideMelodicInstrument = randomListPick;
                            break;
                    }

                    // [SONG-PANEL-1 / F-T6-8 / D-SP1-1=A] The row label is NEVER rewritten here.
                    // track.info is the glossary card name set at creation (TEXT-5); the instrument
                    // actually applied is already carried by overrideMelodicInstrument above and
                    // resolved for the hover by GigManager.TryGetResolvedInstrumentNameForUI.
                    // The previous assignment wrote "{styleBundle.name} - {InstrumentName}" - an
                    // asset name on a player surface, by DATA, invisible to the literal census.
                    // Deleted, not gated: a second InstrumentEffect on the same track must not
                    // re-introduce it either.
                }

                RefreshPartUI(partIndex);

                RaisePartChanged();
            }
            else
            {
                // Later: handle broader scopes if you want
                Log("[InstrumentEffect] Non-TrackOnly scopes not implemented yet.");
            }
        }
        #endregion

        #region [B2 / #3] Composition Floating Text

        /// <summary>
        /// Pre-apply snapshot of the part fields the classifier diffs against.
        /// Captured at the top of <see cref="ApplyCardToPart"/> before any mutation.
        /// </summary>
        private readonly struct PartChangeSnapshot
        {
            public readonly bool valid;

            // Part-level
            public readonly TempoRange prevTempoRange;
            public readonly int? prevAbsoluteBpm;
            public readonly string prevTimeSignatureStr;
            public readonly Tonality prevTonality;
            public readonly NoteName prevRootNote;
            public readonly bool prevHadExplicitRoot;

            // Track-level (for the target musician, when present)
            public readonly bool prevTrackExisted;
            public readonly CardDefinition prevTrackSourceCard;
            public readonly MIDIInstrumentSO prevMelodicInstrument;
            public readonly MIDIPercussionInstrumentSO prevPercussionInstrument;
            public readonly bool prevHadInstrumentTypeOverride;
            public readonly InstrumentType prevInstrumentType;

            public PartChangeSnapshot(
                TempoRange tempoRange, int? absBpm, string tsStr,
                Tonality tonality, NoteName root, bool hadExplicitRoot,
                bool trackExisted,
                CardDefinition trackSource,
                MIDIInstrumentSO melodic, MIDIPercussionInstrumentSO percussion,
                bool hadInstType, InstrumentType instType)
            {
                valid = true;
                prevTempoRange = tempoRange;
                prevAbsoluteBpm = absBpm;
                prevTimeSignatureStr = tsStr;
                prevTonality = tonality;
                prevRootNote = root;
                prevHadExplicitRoot = hadExplicitRoot;
                prevTrackExisted = trackExisted;
                prevTrackSourceCard = trackSource;
                prevMelodicInstrument = melodic;
                prevPercussionInstrument = percussion;
                prevHadInstrumentTypeOverride = hadInstType;
                prevInstrumentType = instType;
            }
        }

        /// <summary>
        /// Capture the diff-relevant pre-apply state for a part + optional target.
        /// Must be called BEFORE any mutation in <see cref="ApplyCardToPart"/>.
        /// </summary>
        private PartChangeSnapshot CaptureSnapshot(
            PartEntry part, MusicianBase target, TrackRole? role = null)
        {
            if (part == null) return default;

            TrackEntry existing = null;
            if (target != null)
            {
                string tgtId = target.MusicianCharacterData.CharacterId;
                // [BASS-1 / R5] Role-scoped when the incoming card is a Track
                // card (the card carries its role). Musician-only fallback for
                // non-Track cards preserves legacy behavior.
                existing = part.tracks?.FirstOrDefault(t =>
                    t.musicianId == tgtId
                    && (role == null || t.role == role.Value));
            }

            return new PartChangeSnapshot(
                tempoRange: part.tempoRangeOverride,
                absBpm: part.absoluteBpmOverride,
                tsStr: part.timeSignature.ToString(),
                tonality: part.tonality,
                root: part.rootNote,
                hadExplicitRoot: part.hasExplicitRootNote,
                trackExisted: existing != null,
                trackSource: existing?.sourceCardDefinition,
                melodic: existing?.overrideMelodicInstrument,
                percussion: existing?.overridePercussionInstrument,
                hadInstType: existing != null && existing.hasOverrideInstrumentType,
                instType: existing != null && existing.hasOverrideInstrumentType
                    ? existing.overrideInstrumentType : default
            );
        }

        /// <summary>
        /// Spawn at most one floating text classifying the change carried by a
        /// successfully-applied composition card. No-op if the anchor or config
        /// is unset, the master toggle is off, or no real diff was detected.
        /// </summary>
        private void SpawnCompositionFx(
            CardDefinition card, CompositionCardPayload comp,
            PartChangeSnapshot before, int partIndex, MusicianBase target)
        {
            if (compositionFxAnchor == null) return;
            if (fxConfig == null || !fxConfig.Enabled) return;
            if (card == null || comp == null) return;
            if (FxManager.Instance == null) return;
            if (!before.valid) return;

            var entry = SelectFxEntry(comp, before, partIndex, target);
            if (entry == null || !entry.enabled) return;

            // [TEXT-VIBE-1 / D-SP1-6=B] The entry carries no text: the id follows from WHICH entry the
            // classifier picked. Null id = an unreachable hook entry (Tonality, Modifier); stays silent.
            string textId = FxTextIdOf(entry);
            if (textId == null) return;

            FxManager.Instance.SpawnFloatingText(
                compositionFxAnchor, GameText.Format(textId), compositionFxDir, entry.color);
        }

        /// <summary>
        /// [TEXT-VIBE-1 / D-SP1-6=B] Population 8: which glossary template a selected FxEntry prints.
        /// Reference comparison against the config's accessors, so the mapping lives in code and the
        /// asset holds toggles and colors only. Returns null for entries no code path selects.
        /// </summary>
        private string FxTextIdOf(CompositionFxConfigSO.FxEntry entry)
        {
            if (entry == null || fxConfig == null) return null;
            if (ReferenceEquals(entry, fxConfig.Tempo)) return UiFxTempo;
            if (ReferenceEquals(entry, fxConfig.Meter)) return UiFxMeter;
            if (ReferenceEquals(entry, fxConfig.Modulation)) return UiFxKey;
            if (ReferenceEquals(entry, fxConfig.Instrument)) return UiFxInstrument;
            if (ReferenceEquals(entry, fxConfig.MajorChange)) return UiFxMajorChange;
            if (ReferenceEquals(entry, fxConfig.Fallback)) return UiFxChange;
            if (ReferenceEquals(entry, fxConfig.Rhythm)) return UiFxTrackRhythm;
            if (ReferenceEquals(entry, fxConfig.Backing)) return UiFxTrackBacking;
            if (ReferenceEquals(entry, fxConfig.Melody)) return UiFxTrackMelody;
            if (ReferenceEquals(entry, fxConfig.Harmony)) return UiFxTrackHarmony;
            return null;   // Tonality, Modifier: design hooks without a text id (see the SO)
        }

        /// <summary>
        /// Diff-driven category selection. Counts how many post-apply fields
        /// actually changed vs <paramref name="before"/>:
        /// - 0 diffs → null (no fx)
        /// - 1 diff  → that category's entry (TEMPO!, METER!, KEY!, RHYTHM!, etc)
        /// - 2+ diffs → MajorChange entry
        ///
        /// Tonality distinguishes first-set ("TONALITY!") from mid-song
        /// modulation ("KEY!") using the <c>prevHadExplicitRoot</c> flag.
        /// </summary>
        private CompositionFxConfigSO.FxEntry SelectFxEntry(
            CompositionCardPayload comp, PartChangeSnapshot before,
            int partIndex, MusicianBase target)
        {
            if (model?.parts == null
                || partIndex < 0 || partIndex >= model.parts.Count)
                return null;

            var part = model.parts[partIndex];

            int diffCount = 0;
            CompositionFxConfigSO.FxEntry single = null;

            // -- Tempo diff --
            bool tempoChanged =
                part.tempoRangeOverride != before.prevTempoRange
                || part.absoluteBpmOverride != before.prevAbsoluteBpm;
            if (tempoChanged)
            {
                diffCount++;
                single = fxConfig.Tempo;
            }

            // -- Meter diff (string compare to avoid TimeSignature equality assumptions) --
            string nowTs = part.timeSignature.ToString();
            if (!string.Equals(nowTs, before.prevTimeSignatureStr,
                StringComparison.Ordinal))
            {
                diffCount++;
                single = fxConfig.Meter;
            }

            // -- Tonality / Modulation diff --
            // [B2 / #3] Refinement: "highlight CHANGES" — a first-time tonality set
            // (no explicit root before) is INITIAL SETUP, not a change. Silent.
            // Only mid-song modulation (explicit → different explicit) reads as a change.
            if (before.prevHadExplicitRoot)
            {
                bool tonalityChanged =
                    part.tonality != before.prevTonality
                    || part.rootNote != before.prevRootNote;
                if (tonalityChanged)
                {
                    diffCount++;
                    single = fxConfig.Modulation;
                }
            }
            // else: first explicit set — silent. fxConfig.Tonality entry is
            // intentionally retained as a design hook for future "first-explicit-set"
            // semantics (e.g. "TONALITY!" label on a never-before-set tonality field).
            // Keep the field and accessor; do not remove the asset reference.
            // See B2.5 D-B2.5-3 = B.

            // -- Track diff (only when comp targets a musician via TrackAction) --
            // [B2 / #3] Refinement: "highlight CHANGES" — a fresh track add to an
            // empty slot is INITIAL SETUP, not a change. Silent. Only firing on
            // REPLACEMENT (slot had a different card before) reads as a change.
            if (target != null && comp.PrimaryKind == CardPrimaryKind.Track)
            {
                string tgtId = target.MusicianCharacterData.CharacterId;
                // [BASS-1 / R5] Diff the track matching the played card's role.
                var cardRole = comp.TrackAction?.role;
                var nowTrack = part.tracks?.FirstOrDefault(t =>
                    t.musicianId == tgtId
                    && (cardRole == null || t.role == cardRole.Value));

                bool isReplacedTrack =
                    before.prevTrackExisted
                    && nowTrack != null
                    && before.prevTrackSourceCard != nowTrack.sourceCardDefinition;

                if (isReplacedTrack)
                {
                    diffCount++;
                    single = nowTrack.role switch
                    {
                        TrackRole.Rhythm => fxConfig.Rhythm,
                        TrackRole.Backing => fxConfig.Backing,
                        TrackRole.Melody => fxConfig.Melody,
                        TrackRole.Harmony => fxConfig.Harmony,
                        _ => fxConfig.Fallback,
                    };
                }
                else if (before.prevTrackExisted && nowTrack != null)
                {
                    // Track unchanged at source-card level — check for instrument-only override change.
                    bool instOverrideChanged =
                        nowTrack.overrideMelodicInstrument != before.prevMelodicInstrument
                        || nowTrack.overridePercussionInstrument != before.prevPercussionInstrument
                        || nowTrack.hasOverrideInstrumentType != before.prevHadInstrumentTypeOverride
                        || (nowTrack.hasOverrideInstrumentType
                            && nowTrack.overrideInstrumentType != before.prevInstrumentType);
                    if (instOverrideChanged)
                    {
                        diffCount++;
                        single = fxConfig.Instrument;
                    }
                }
            }

            if (diffCount == 0) return null;       // no real change → silent
            if (diffCount == 1) return single;     // one diff → its specific entry
            return fxConfig.MajorChange;           // 2+ real diffs → MAJOR CHANGE
        }

        #endregion

        #region Debug
        private void Log(string log, bool highlight = false)
        {
            if (useLogs)
            {
                if (highlight) Debug.Log($"{DebugTag} <color=yellow>{log}</color>");
                else Debug.Log($"{DebugTag} {log}");
            }
        }
        #endregion
    }
}