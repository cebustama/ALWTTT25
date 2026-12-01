using ALWTTT.Music;
using UnityEngine;

namespace ALWTTT.Data
{
    /// <summary>
    /// Meter-math and scoring tuning consumed by GigManager. Owns SongHype
    /// caps/seed, Vibe/Hype balancing, Flow→Vibe (bifurcated MVP), loop
    /// scoring config, hype thresholds, and Breakdown reset fraction.
    ///
    /// Authority: SSoT_Scoring_and_Meters (semantic) + SSoT_Gig_Combat_Core
    /// (combat economy). The inner LoopScoringConfig / HypeThresholds structs
    /// remain owned by ALWTTT.Music.LoopScoreCalculator — this SO hosts an
    /// instance of each.
    /// </summary>
    [CreateAssetMenu(
        fileName = "MeterTuning",
        menuName = "ALWTTT/Gig/MeterTuning",
        order = 11)]
    public sealed class MeterTuningSO : ScriptableObject
    {
        // --- SongHype ---

        [Header("SongHype")]
        [SerializeField] private float maxSongHype = 100f;
        [SerializeField, Tooltip("Raw starting SongHype points for each new song.")]
        private float startingSongHype = 10f;

        // [ECON-3 / D54=B] El tope del Big Num es un ajuste de F5 (bignum.tope). El Hype máximo
        // escala con él para que 1 Big Num siga valiendo el mismo Hype (5 con 100/20): subir el
        // tope da más recorrido, no cambia lo que suma cada loop. Sin ajuste, los valores del asset.
        public float MaxSongHype =>
            maxVibeFromSongHype > 0 ? maxSongHype * MaxVibeFromSongHype / maxVibeFromSongHype : maxSongHype;
        public float StartingSongHype => startingSongHype;

        // --- Vibe / Hype balancing ---

        [Header("Vibe / Hype Balancing")]
        [SerializeField] private int maxVibeFromSongHype = 20;
        [SerializeField] private float songHypeDeltaMultiplier = 1f;

        public int MaxVibeFromSongHype => maxVibeFromSongHype <= 0
            ? maxVibeFromSongHype
            : Mathf.Max(1, DevTuning.Int(DevTuning.Keys.BigNumCap, maxVibeFromSongHype));
        /// <summary>[ECON-3] El tope del asset, sin el ajuste de F5 (para mostrarlo en la pestaña).</summary>
        public int AssetMaxVibeFromSongHype => maxVibeFromSongHype;
        public float SongHypeDeltaMultiplier => songHypeDeltaMultiplier;

        // --- Loop bonuses in Big Num units (LEGIB-1a, D4=A / D5=A) ---

        [Header("Loop Bonuses (Big Num units)")]
        [SerializeField, Tooltip("Floor: each track that ENTERS during a loop (new " +
            "musician+role) guarantees at least this many Big Num points at loop end. " +
            "A floor, not an add-on: a loop that already rises more is untouched. " +
            "Replacements do not count. 0 = off.")]
        private int minBigNumPerNewTrack = 1;

        [SerializeField, Tooltip("Bonus added (on top of the floor) in the loop where " +
            "every band musician has a track for the first time in the part — whatever " +
            "the band size (2, 3, 4…). 0 = off.")]
        private int fullBandBonusBigNum = 2;

        public int MinBigNumPerNewTrack => minBigNumPerNewTrack;
        public int FullBandBonusBigNum => fullBandBonusBigNum;

        // --- [COMBOS-1] Combos de banda ---

        [Header("COMBOS-1: combos de banda (Big Num)")]
        [SerializeField, Tooltip("[COMBOS-1] Bonus de una pareja con nombre que ENTRA a la vez " +
            "(Sección rítmica: ritmo + bajo; A media luz: acordes + melodía). Si entra la banda " +
            "entera de golpe, la mano es «Toda la banda» y las parejas no cuentan. 0 = apagado.")]
        private int comboPairBonusBigNum = 2;

        [SerializeField, Tooltip("[COMBOS-1] Capas: cada loop de la canción en el que entra al " +
            "menos un músico nuevo multiplica lo que suma el loop por este factor (acumulado: " +
            "1.º ×1, 2.º ×f, 3.º ×f²…). Solo en loops que suben. 1 = apagado.")]
        private float layersMultiplierStep = 1.5f;

        public int ComboPairBonusBigNum => comboPairBonusBigNum;
        public float LayersMultiplierStep => layersMultiplierStep;

        // --- Flow → Vibe (bifurcated MVP, M4.2) ---

        [Header("Flow → Vibe (Bifurcated MVP)")]
        [SerializeField, Tooltip("Action cards: each Flow stack adds this flat " +
            "Vibe bonus to positive Vibe gains.")]
        private int flowActionVibeBonusPerStack = 1;

        [SerializeField, Tooltip("If enabled, Action cards get flat Flow→Vibe " +
            "bonus (original MVP path).")]
        private bool flowActionFlatBonus = true;

        [SerializeField, Tooltip("Composition cards + Song End: Vibe multiplier " +
            "per Flow stack. finalVibe = base × (1 + flowStacks × this).")]
        private float flowVibeMultiplier = 0.08f;

        public int FlowActionVibeBonusPerStack => flowActionVibeBonusPerStack;
        public bool FlowActionFlatBonus => flowActionFlatBonus;
        public float FlowVibeMultiplier => flowVibeMultiplier;

        // --- Captivated (audience-side incoming-Vibe amplifier, R1) ---

        [Header("Captivated (Audience)")]
        [SerializeField, Range(0f, 1f), Tooltip("Per-stack bonus on incoming " +
            "positive Vibe for audience members holding Captivated. " +
            "finalVibe = round(incoming × (1 + stacks × this)). " +
            "0.25 → 2 stacks = ×1.5.")]
        private float captivatedVibeBonusPerStack = 0.25f;

        public float CaptivatedVibeBonusPerStack => captivatedVibeBonusPerStack;

        // --- Loop scoring + hype thresholds ---

        [Header("Loop Scoring")]
        [SerializeField] private LoopScoringConfig loopScoringConfig = LoopScoringConfig.Default;
        [SerializeField] private HypeThresholds hypeThresholds = HypeThresholds.Default;

        /// <summary>
        /// Live reference. GigManager.InitLoopScoringConfig writes
        /// possibleRoleCount / totalMusicians at gig start. Returning a
        /// readonly copy would force authors to roundtrip through the SO
        /// to mutate gig-time context — keep direct access.
        /// </summary>
        public ref LoopScoringConfig LoopScoringConfigRef => ref loopScoringConfig;
        public LoopScoringConfig LoopScoringConfig => loopScoringConfig;
        public HypeThresholds HypeThresholds => hypeThresholds;

        // --- Breakdown ---

        [Header("Breakdown")]
        [SerializeField, Range(0f, 1f)] private float breakdownStressResetFraction = 0.5f;
        public float BreakdownStressResetFraction => breakdownStressResetFraction;

        [Tooltip("[S4b] StatusKey applied to a musician when they break down (catalogue key). " +
                 "Was hardcoded 'shaken' until S4b; Claudio's call: a breakdown leaves the musician Exposed.")]
        [SerializeField] private string breakdownStatusKey = "exposed";
        [SerializeField, Min(1)] private int breakdownStatusStacks = 1;
        public string BreakdownStatusKey => breakdownStatusKey;
        public int BreakdownStatusStacks => breakdownStatusStacks;
    }
}