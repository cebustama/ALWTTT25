using MidiGenPlay;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ALWTTT.Characters.Band
{
    public class BandCharacterCanvas : CharacterCanvas
    {
        [Header("Character")]
        [SerializeField] private CanvasGroup statsCanvasGroup;

        [Tooltip("Optional: the StatsRoot GameObject that hosts the stat text fields. " +
                 "If assigned, its active state is toggled alongside the CanvasGroup alpha " +
                 "in ShowContextual/HideContextual. Useful when stat text fields may not " +
                 "all sit under the same CanvasGroup.")]
        [SerializeField] private GameObject statsRoot;

        [SerializeField] private TextMeshProUGUI chrTextField;
        [SerializeField] private TextMeshProUGUI tchTextField;
        [SerializeField] private TextMeshProUGUI emtTextField;

        [Header("Per-Turn Play Budget (ECON-1)")]
        [SerializeField, Tooltip("Pip lit while ≥1 ACTION play remains this period.")]
        private Image actionPlayPip;

        [SerializeField, Tooltip("Pip lit while ≥1 COMPOSITION play remains this period.")]
        private Image compositionPlayPip;

        [SerializeField, Range(0f, 1f), Tooltip("Alpha of a consumed (off) pip. " +
            "Dim-not-hide: the slot stays legible so 'spent' reads differently " +
            "from 'doesn't exist'.")]
        private float consumedPipAlpha = 0.2f;

        [Header("Dev")]
        [SerializeField] private TMP_Dropdown instrumentDebugDropdown;
        [SerializeField] private Slider volumeDebugSlider;

        // [DEMO-FIXES-A / DF-ECONTIP] Lazy-attached hover tooltips on the pips.
        private ALWTTT.Tooltips.EconPipTooltipTarget _actionPipTooltip;
        private ALWTTT.Tooltips.EconPipTooltipTarget _compositionPipTooltip;

        public void UpdateTurnPlayBudget(int actionRemaining, int compositionRemaining)
        {
            SetPipLit(actionPlayPip, actionRemaining > 0);
            SetPipLit(compositionPlayPip, compositionRemaining > 0);

            PushPipTooltip(ref _actionPipTooltip, actionPlayPip,
                ALWTTT.Tooltips.EconPipTooltipTarget.PipKind.Action, actionRemaining);
            PushPipTooltip(ref _compositionPipTooltip, compositionPlayPip,
                ALWTTT.Tooltips.EconPipTooltipTarget.PipKind.Composition, compositionRemaining);
        }

        private static void PushPipTooltip(
            ref ALWTTT.Tooltips.EconPipTooltipTarget cache, Image pip,
            ALWTTT.Tooltips.EconPipTooltipTarget.PipKind kind, int remaining)
        {
            if (pip == null) return;
            if (cache == null)
            {
                cache = pip.GetComponent<ALWTTT.Tooltips.EconPipTooltipTarget>();
                if (cache == null)
                    cache = pip.gameObject.AddComponent<ALWTTT.Tooltips.EconPipTooltipTarget>();
                cache.Init(kind);
            }
            cache.SetRemaining(remaining);
        }

        /// <summary>
        /// Defensive initialization: force stats to hidden before BuildCharacter runs
        /// (which also calls HideContextual). Prevents a single-frame flicker where
        /// stats are visible at scene load before the character is built.
        /// </summary>
        private void Awake()
        {
            ApplyStatsVisibility(visible: false);

            // [LEGIB-1b / view 3] Fortitude bar reads as "health": final value green,
            // projected loss red (Claudio's sketch, 2026-11-09). Set here, not in the
            // prefab, so the colours live next to the rule; tune them on the prefab.
            healthBar?.SetFillColor(fortitudeFillColor);
            healthBar?.SetPredictedColor(incomingStressColor);
        }

        [Header("Incoming stress (LEGIB-1b)")]
        [SerializeField] private Color fortitudeFillColor = new Color(0.33f, 0.72f, 0.36f, 1f);
        [SerializeField] private Color incomingStressColor = new Color(0.90f, 0.16f, 0.16f, 1f);

        private int _incomingStress;

        /// <summary>
        /// [LEGIB-1b / view 3] Show <paramref name="loss"/> points of fortitude the audience
        /// turn is projected to take: red segment on the bar, projected value in red in the
        /// text ("12/20"), and the bar stays visible even when full. 0 clears all three.
        /// Called every frame by GigManager; returns early when unchanged.
        /// </summary>
        public void SetIncomingStress(int loss)
        {
            loss = Mathf.Max(0, loss);
            if (loss == _incomingStress) return;
            _incomingStress = loss;

            healthBar?.SetPredictedLoss(loss);
            SetPredictionVisible(loss > 0);
            RefreshHealthText();
        }

        protected override string FormatHealthText(int current, int max)
        {
            if (_incomingStress <= 0) return base.FormatHealthText(current, max);
            int projected = Mathf.Max(0, current - _incomingStress);
            return $"<color=#{ColorUtility.ToHtmlStringRGB(incomingStressColor)}>{projected}</color>/{max}";
        }

        public void UpdateStats(int chr, int tch, int emt)
        {
            if (chrTextField != null) chrTextField.text = $"CHR: {chr}";
            if (tchTextField != null) tchTextField.text = $"TCH: {tch}";
            if (emtTextField != null) emtTextField.text = $"EMT: {emt}";
        }

        private void SetPipLit(Image pip, bool lit)
        {
            if (pip == null) return;
            var c = pip.color;
            c.a = lit ? 1f : consumedPipAlpha;
            pip.color = c;
        }

        public override void ShowContextual()
        {
            base.ShowContextual();
            ApplyStatsVisibility(visible: true);
        }

        public override void HideContextual()
        {
            base.HideContextual();
            ApplyStatsVisibility(visible: false);
        }

        /// <summary>
        /// Single code path for stats visibility. Toggles CanvasGroup alpha and,
        /// if assigned, the statsRoot GameObject active state.
        /// </summary>
        private void ApplyStatsVisibility(bool visible)
        {
            if (statsCanvasGroup != null)
                statsCanvasGroup.alpha = visible ? 1f : 0f;

            if (statsRoot != null)
                statsRoot.SetActive(visible);
        }

        /// <summary>
        /// [GIG-UI-1] Hover on the musician canvas: a first panel with the meter, Composure and the
        /// breakdown rule. Values are the last ones pushed through SetCurrentStress, so the panel and
        /// the bar cannot disagree. S5e: the meter is remaining fortitude; Breakdown fires at 0.
        /// Status icons keep their own tooltip (StatusIconBase) and stack under this one.
        /// </summary>
        // [S4b] Same pattern as AudienceCharacterCanvas (GIG-UI-1): two hover sources, the
        // canvas (icon) and the body (MusicianBase physics hover), feed ONE column, so the
        // name, the meter and every status read the same whichever the player points at.
        // The status panels used to come only from hovering each status icon; now the
        // column lists them and the icons stay quiet (ListsStatusesInHoverColumn).
        private bool _iconHovered;
        private bool _bodyHovered;

        public override bool ListsStatusesInHoverColumn => true;
        protected override bool S11BarAboveHead => true;   // [S11] off the face (Ziggy, Conito)

        /// <summary>[S4b] Called by MusicianBase on sprite hover enter/exit.</summary>
        public void SetBodyHover(bool hovered)
        {
            if (_bodyHovered == hovered) return;
            _bodyHovered = hovered;
            RefreshHoverTooltip();
        }

        protected override void ShowTooltipInfo()
        {
            base.ShowTooltipInfo();
            _iconHovered = true;
            RefreshHoverTooltip();
        }

        protected override void OnCanvasPointerExit()
        {
            _iconHovered = false;
            RefreshHoverTooltip();
        }

        private void RefreshHoverTooltip()
        {
            var tm = ALWTTT.Tooltips.TooltipManager.Instance;
            HideTooltipInfo(tm);
            if (!_iconHovered && !_bodyHovered) return;

            ShowMusicianPanel();
            foreach (var icon in ActiveStatusIcons)
                if (icon != null && icon.TryGetTooltipText(out var h, out var b))
                    ShowTooltipInfo(tm, b, h, descriptionRoot, null, 0f,
                        ALWTTT.Tooltips.TooltipKind.Status);
        }

        private void ShowMusicianPanel()
        {
            if (MeterMax <= 0) return;

            int composure = BoundContainer != null
                ? BoundContainer.GetStacks(ALWTTT.Status.CharacterStatusId.TempShieldTurn)
                : 0;
            string header = characterNameText != null ? characterNameText.text : string.Empty;
            string body = composure > 0
                ? ALWTTT.Tooltips.GameText.Format(
                    ALWTTT.Tooltips.GameTextTemplateIds.UiMusMeterShield, MeterCurrent, MeterMax, composure)
                : ALWTTT.Tooltips.GameText.Format(
                    ALWTTT.Tooltips.GameTextTemplateIds.UiMusMeter, MeterCurrent, MeterMax);
            // [KO-1] Knocked out: say it first, with the loops left (playtest 2026-12-01: the
            // cards said it, the musician's own hover did not).
            var koMusician = GetComponentInParent<ALWTTT.Characters.Band.MusicianBase>();
            if (koMusician != null && koMusician.IsKo)
                body = ALWTTT.Tooltips.GameText.Format(
                    ALWTTT.Tooltips.GameTextTemplateIds.UiMusKo, koMusician.KoLoopsLeft) + "\n" + body;
            body += "\n" + ALWTTT.Tooltips.GameText.Format(
                ALWTTT.Tooltips.GameTextTemplateIds.UiMusBreakdownRule);

            ShowTooltipInfo(ALWTTT.Tooltips.TooltipManager.Instance, body, header, descriptionRoot,
                null, 0f, ALWTTT.Tooltips.TooltipKind.Musician);
        }

        public void SetCurrentStress(int current, int max, float duration)
        {
            CacheMeterValue(current, max); // [S5e-ext]
            healthBar?.SetCurrentValue(current, max, duration);
        }

        #region Debug
        public void SetupInstrumentDebugDropdown(
            bool debugEnabled,
            IReadOnlyList<MIDIInstrumentSO> options,
            Action<MIDIInstrumentSO> onSelected)
        {
            if (!instrumentDebugDropdown) return;

            instrumentDebugDropdown.onValueChanged.RemoveAllListeners();
            instrumentDebugDropdown.gameObject.SetActive(debugEnabled);

            // Backing list to map indices → instruments
            var backing = new List<MIDIInstrumentSO>();

            var uiOptions = new List<TMP_Dropdown.OptionData>();

            // Index 0 = "None" → no override → use normal random system
            uiOptions.Add(new TMP_Dropdown.OptionData("— None —"));
            backing.Add(null);

            if (options != null)
            {
                foreach (var inst in options)
                {
                    if (!inst) continue;

                    string label = !string.IsNullOrEmpty(inst.InstrumentName)
                        ? inst.InstrumentName
                        : inst.name;

                    uiOptions.Add(new TMP_Dropdown.OptionData(label));
                    backing.Add(inst);
                }
            }

            instrumentDebugDropdown.options = uiOptions;
            instrumentDebugDropdown.value = 0;
            instrumentDebugDropdown.RefreshShownValue();

            if (!debugEnabled) return;

            instrumentDebugDropdown.onValueChanged.AddListener(idx =>
            {
                MIDIInstrumentSO chosen = null;
                if (idx >= 0 && idx < backing.Count)
                    chosen = backing[idx];

                onSelected?.Invoke(chosen);
            });
        }

        public void SetupPercussionInstrumentDebugDropdown(
            bool debugEnabled,
            IReadOnlyList<MIDIPercussionInstrumentSO> options,
            Action<MIDIPercussionInstrumentSO> onSelected)
        {
            if (!instrumentDebugDropdown) return;

            instrumentDebugDropdown.onValueChanged.RemoveAllListeners();
            instrumentDebugDropdown.gameObject.SetActive(debugEnabled);

            var backing = new List<MIDIPercussionInstrumentSO>();
            var uiOptions = new List<TMP_Dropdown.OptionData>();

            // Index 0 = "None" → no override
            uiOptions.Add(new TMP_Dropdown.OptionData("— Drums: None —"));
            backing.Add(null);

            if (options != null)
            {
                foreach (var inst in options)
                {
                    if (!inst) continue;

                    string label = !string.IsNullOrEmpty(inst.InstrumentName)
                        ? inst.InstrumentName
                        : inst.name;

                    uiOptions.Add(new TMP_Dropdown.OptionData(label));
                    backing.Add(inst);
                }
            }

            instrumentDebugDropdown.options = uiOptions;
            instrumentDebugDropdown.value = 0;
            instrumentDebugDropdown.RefreshShownValue();

            if (!debugEnabled) return;

            instrumentDebugDropdown.onValueChanged.AddListener(idx =>
            {
                MIDIPercussionInstrumentSO chosen = null;
                if (idx >= 0 && idx < backing.Count)
                    chosen = backing[idx];

                onSelected?.Invoke(chosen);
            });
        }

        public void SetupVolumeDebugSlider(
            bool enabled,
            Action<float> onValueChanged,
            float initialValue = 1f)
        {
            if (!volumeDebugSlider) return;

            volumeDebugSlider.onValueChanged.RemoveAllListeners();
            volumeDebugSlider.minValue = 0f;
            volumeDebugSlider.maxValue = 1f;
            volumeDebugSlider.wholeNumbers = false;

            volumeDebugSlider.gameObject.SetActive(enabled);

            if (!enabled)
                return;

            // Avoid feedback-loop on first frame
            volumeDebugSlider.SetValueWithoutNotify(initialValue);

            volumeDebugSlider.onValueChanged.AddListener(v =>
            {
                onValueChanged?.Invoke(v);
            });
        }
        #endregion
    }
}