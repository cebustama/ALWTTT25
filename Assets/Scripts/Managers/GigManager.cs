using ALWTTT.Backgrounds;
using ALWTTT.Cards;
using ALWTTT.Characters.Audience;
using ALWTTT.Characters.Band;
using ALWTTT.Data;
using ALWTTT.Encounters;
using ALWTTT.Enums;
using ALWTTT.Interfaces;
using ALWTTT.Music;
using ALWTTT.UI;
using ALWTTT.Utils;
using ALWTTT.Status;
using ALWTTT.Sensory;
using ALWTTT.Tooltips;                               // [CARD-FACE-1] GameText
using static ALWTTT.Tooltips.GameTextTemplateIds;    // [CARD-FACE-1] ui_fx_vibe_bonus
using ALWTTT.Characters; // [S5a] VibeEffectiveness + AudienceCharacterCanvas telegraph

using MidiGenPlay;
using MidiGenPlay.Services;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ALWTTT.Tutorial;
using MidiGenPlay.Composition;
using static MidiGenPlay.MusicTheory.MusicTheory;

#if ALWTTT_DEV
using ALWTTT.DevMode;
#endif

namespace ALWTTT.Managers
{
    /// <summary>[CARD-UX-1] Display taxonomy for the unplayable-card red overlay.
    /// None = playable. Produced only by GigManager.EvaluateCardPlayability.</summary>
    public enum UnplayableReason
    {
        None = 0,
        TutorialGate = 1,   // TutorialInputGate beats 3/5 (+ beat-3 allow-list)
        ActionTiming = 2,   // CanPlayActionCard window
        Inspiration = 3,    // session cost gate (2a.5 / session step 1)
        Budget = 4,         // ECON-1, statically-resolvable payer only (D5)
        FinalLoopLock = 5,  // D2=A: no next loop would render the change

        // [R5-d] Not enough of the card's authored resource (Voltage today).
        Resource = 6,

        // [R5-d] Bonus-loop card played with no part looping.
        NoRunningLoop = 7,

        // [ECON-2] Finisher fuera de su momento (último loop), tope por canción
        // o la canción ya tiene su loop extra.
        FinisherTiming = 8,

        // [S10] Tutorial, song 2: one composition per loop, already used this loop.
        OnePerLoop = 9,

        // [ETEREA-2 / D1=A] The card carries the Unplayable keyword: never playable.
        KeywordUnplayable = 10,

        // [KO-1] The card's musician collapsed and is KO for a few loops.
        PerformerKo = 11
    }

    public class GigManager : MonoBehaviour
    {
        public const string DebugTag = "<color=magenta>GigManager:</color>";

        public static GigManager Instance;

        /// <summary>[TUT-R2] Read-only flow settings (token resolver, driver checks).</summary>
        public GigFlowSettingsSO Flow => flow;
        /// <summary>[DEV-TUNING-1] Read-only meter tuning (asset values for F5 ▸ Ajustes).</summary>
        public MeterTuningSO Meters => meters;
        /// <summary>[TUT-R2 / D9] Read-only presentation (tutorial auto-gates).</summary>
        public GigPresentationSO Presentation => presentation;
        /// <summary>[TUT-R2] Beat-5 degrade check (Play availability proxy).</summary>
        public bool IsSongPlayingNow => _isSongPlaying;

        // ─── Settings (M4.6F-2: split into 4 SOs) ─────────────────────────
        // All gameplay-tuning, presentation, and dev toggles formerly authored
        // as inline [SerializeField] fields now live on dedicated SOs. Each
        // GigManager scene still serializes references to one asset per SO.
        // Scene refs (cameras, hand, UI, scene changer, MidiGenPlayConfig,
        // songHypeDebugSlider) remain inline below.

        [Header("Settings (assets)")]
        [SerializeField, Tooltip("Composition rules + Action card gating + " +
            "Gig End behavior + setup-screen defaults.")]
        private GigFlowSettingsSO flow;

        [SerializeField, Tooltip("SongHype caps/seed, Vibe/Hype balance, " +
            "Flow→Vibe bifurcation, Loop scoring, Breakdown reset.")]
        private MeterTuningSO meters;

        [SerializeField, Tooltip("Audience beat curve/threshold, idle BPM, " +
            "sequence pacing values.")]
        private GigPresentationSO presentation;

        [SerializeField, Tooltip("Inspector-time dev toggles (logs + debug surfaces).")]
        private GigDevSettingsSO dev;

        [SerializeField] private AudioMixSettingsSO audioMix;   // M-AUDIO-MIX (D-MIX-HOME=B)
        // [BAL-1] Bytes-plane ensemble gains (D-BAL-1=C..D-BAL-5=A). Optional;
        // null ⇒ no CC7 emitted anywhere (byte-identity).
        [SerializeField] private MixGainProfileSO mixGainProfile;

        // Public façade properties — preserved for callers written before F-2.
        public bool FlowActionFlatBonus => meters != null && meters.FlowActionFlatBonus;
        public int FlowActionVibeBonusPerStack => meters != null ? meters.FlowActionVibeBonusPerStack : 0;
        public float FlowVibeMultiplier => meters != null ? meters.FlowVibeMultiplier : 0f;

        // [R1] Captivated tuning surface (MeterTuningSO-backed, Flow-pattern
        // mirror). Read by AudienceCharacterStats.ApplyIncomingVibe.
        public float CaptivatedVibeBonusPerStack => meters != null
            ? meters.CaptivatedVibeBonusPerStack
            : AudienceCharacterStats.DefaultCaptivatedBonusPerStack;

        public float BreakdownStressResetFraction => Mathf.Clamp01(DevTuning.Float(DevTuning.Keys.CollapseStress,
            meters != null ? meters.BreakdownStressResetFraction : 0.5f));   // [DEV-TUNING-1]
        // [KO-1] Loops a musician is KO (no cards) after a collapse. 0 = off. F5 «colapso.ko».
        [SerializeField, Min(0), Tooltip("[KO-1] Loops KO tras un colapso: ese músico no puede jugar cartas. 0 = sin KO.")]
        private int collapseKoLoops = 3;
        public int CollapseKoLoops => Mathf.Max(0, DevTuning.Int(DevTuning.Keys.CollapseKo, collapseKoLoops));
        public int CollapseKoLoopsAsset => collapseKoLoops;
        // [S4b] Status left by a breakdown (was hardcoded "shaken").
        public string BreakdownStatusKey => meters != null && !string.IsNullOrEmpty(meters.BreakdownStatusKey) ? meters.BreakdownStatusKey : "exposed";
        public int BreakdownStatusStacks => meters != null ? meters.BreakdownStatusStacks : 1;

        // ─── Scene refs (kept inline) ─────────────────────────────────────

        [Header("Cards / Hand")]
        [SerializeField] private HandController gigHand;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Camera handCamera;

        [Header("Composition UI")]
        [SerializeField] private SongCompositionUI compositionUI;
        [SerializeField] private LoopsTimerUI loopsTimerUI;
        [SerializeField] private MidiGenPlayConfig midiGenPlayConfig;

        [Header("Tutorial opt-in [DEMO-FIXES-A / DEMO-TUT-TOGGLE]")]
        [SerializeField, Tooltip("Gig-open tutorial prompt. Lives in THIS (Gig) " +
            "scene, so it's a normal serialized ref. If unwired/null, the gig " +
            "starts immediately with the current PD.TutorialEnabled value.")]
        private ALWTTT.Tutorial.TutorialOptInPrompt tutorialOptInPrompt;
        // NOTE: no tutorialRoot field. TutorialController/Driver live on GigCanvas
        // in the ALWTTTCore scene — a cross-scene serialized ref is impossible.
        // The driver is resolved at runtime via UIManager.GigCanvas below.

        [Header("S11: zoom de cámara (D3=B)")]
        [SerializeField] private S11ZoomSettings zoomSettings = new S11ZoomSettings();
        private S11CameraZoom _zoom;
        /// <summary>[KO-1] A dramatic zoom is on screen: feedback about someone else can wait for it.</summary>
        public bool ZoomBusy => _zoom != null && _zoom.Busy;

        /// <summary>[S11 / D3=B] Pull the gig camera onto <paramref name="target"/> for a
        /// key moment, if that moment and the F12 master switch are on.</summary>
        public void RequestZoom(Transform target, S11ZoomMoment moment)
        {
            if (!S11CameraZoom.Enabled || zoomSettings == null || !zoomSettings.Wants(moment)) return;
            var cam = mainCamera != null ? mainCamera : Camera.main;
            if (cam == null || target == null) return;
            if (_zoom == null)
            {
                // Not «??»: in the editor GetComponent can return Unity's fake null.
                _zoom = cam.GetComponent<S11CameraZoom>();
                if (_zoom == null) _zoom = cam.gameObject.AddComponent<S11CameraZoom>();
            }
            _zoom.Play(target, moment, zoomSettings);
        }

        [Header("References")]
        [SerializeField] private BackgroundContainer backgroundContainer;
        [SerializeField] private List<Transform> musicianPosList;
        [SerializeField, Tooltip("[S7 / D5=A] Formations by band size (2/3/4) + automatic line. " +
            "When null, the band uses musicianPosList in roster order.")]
        private BandStageLayout bandStageLayout;
        [SerializeField] private List<Transform> audienceMemberPosList;
        [SerializeField] private SceneChanger sceneChanger;

        [SerializeField, Tooltip("[§5.3.5] Single spawn anchor for the " +
            "'+N Vibe!' floating text shown when SFX→FlatVibe fires on a " +
            "SongHype stage crossing. DC-SFX-Route=A: one band-canvas " +
            "floater, not per-audience. If unset, falls back to the first " +
            "band musician's TextSpawnRoot.")]
        private Transform sfxBonusVibeTextSpawnRoot;

        [Header("Dev Slider (scene UI)")]
        [SerializeField] private Slider songHypeDebugSlider;

        private GigPhase currentGigPhase;
        private List<SongData> playedSongs = new List<SongData>();

        private readonly List<MusicianBase> _spawned = new();

        private System.Random _rng = new System.Random();

        private bool _isSongPlaying;
        private bool _isBetweenSongs;
        private bool _openingHandDealt;   // [DEV-TUNING-1] el primer turno del gig roba la mano inicial
        private bool _actionWindowOpen = true;
        private bool _returningToMap = false;
        private bool _lossShown = false; // [COH-1]

        private int _currentBpm;


        /// <summary>[BIGNUM-1r45 / D-BN-3c] Last BPM resolved for the part being played.
        /// Read-only surface for presentation that needs the tempo but not the beat grid.
        /// [BEAT-1] The C1 readout pulse no longer reads it (tempo now comes from the
        /// grid). 0 until the first part resolves.</summary>
        public int CurrentBpm => _currentBpm;

        // PartIndex -> (AudienceIndex -> List of impressions per loop)
        private readonly Dictionary<int, Dictionary<int, List<int>>>
            _audienceLoopImpressionsByPart = new();

        // Enriched part feedback (with audience data) for the current song
        private readonly List<PartFeedbackContext> _gigPartsForCurrentSong =
            new List<PartFeedbackContext>();

        private int _requiredSongCount = 1;

        private float _songHype;

        // [B2 / #6] Monotonic SongHype stage tracker (0..3). Reset on each new song
        // via ResetSongHype. Used by AddSongHype to fire venue SFX exactly once on
        // upward threshold crossings.
        private int _songHypeStage;

        // [S5a/T1] Song-scoped SFX Vibe accumulator (D-S5-VIBE=B refined). Stage
        // crossings bank their flat bonus here instead of applying mid-song; paid
        // out once at song end in RunSongVibeResolution. Reset alongside
        // _songHypeStage in ResetSongHype (covers song-start prep + post-payout).
        private int _pendingSfxVibe;


        // [BIGNUM-1 / D-BN-12=A] True while the C1/C2/C3 projection is on screen
        // (song start → HideVibeProjection). Gates the status-change refresh so a
        // status landing during the audience turn (Cool Dude's Indifference) cannot
        // resurrect the telegraph mid-turn.
        private bool _vibeProjectionActive;
        private bool _statusHookSubscribed;

        private SongFeedbackContext? _lastSongFeedback;

        private InstrumentRepositoryResources _instrumentRepo;

        private readonly Dictionary<string, float> _musicianVolume01
            = new Dictionary<string, float>();
        private float _globalMusicVolume01 = 1f;   // M-AUDIO-MIX: runtime global; SO is persistence/default

        #region Encapsulation / Cache
        public GigEncounter CurrentGigEncounter { get; private set; }

        public List<MusicianBase> CurrentMusicianCharacterList
        {
            get;
            private set;
        } = new List<MusicianBase>();

        public List<AudienceCharacterBase> CurrentAudienceCharacterList
        {
            get;
            private set;
        } = new List<AudienceCharacterBase>();

        private GameManager GameManager => GameManager.Instance;
        private DeckManager DeckManager => DeckManager.Instance;
        private UIManager UIManager => UIManager.Instance;
        private MidiMusicManager MidiMusicManager => MidiMusicManager.Instance;
        // ── [SONG-TAIL-1] ──────────────────────────────────────────────────────────
        // Set in OnCompositionSongFinished (which runs inside CompositionSession.End,
        // BEFORE OnCompositionSessionEnded), consumed in OnCompositionSessionEnded.
        private bool _songTailPendingFromSongFinish;

#if ALWTTT_DEV
        // D-ST6=A: session-only overrides from Dev Mode > Audio Mix; never written to
        // GigFlowSettingsSO. Die with this GigManager.
        private bool? _devSongTailEnabledOverride;
        private float? _devSongTailLevel01Override;

        public bool DevSongTailEnabled
        {
            get => SongTailEnabledEffective;
            set => _devSongTailEnabledOverride = value;
        }

        public float DevSongTailLevel01
        {
            get => SongTailLevelEffective;
            set
            {
                _devSongTailLevel01Override = Mathf.Clamp01(value);
                MidiMusicManager.Instance?.SetSongTailLevel(_devSongTailLevel01Override.Value);
            }
        }
#endif

        private bool SongTailEnabledEffective
        {
            get
            {
#if ALWTTT_DEV
                if (_devSongTailEnabledOverride.HasValue) return _devSongTailEnabledOverride.Value;
#endif
                return flow != null && flow.SongTailEnabled;
            }
        }

        private float SongTailLevelEffective
        {
            get
            {
#if ALWTTT_DEV
                if (_devSongTailLevel01Override.HasValue) return _devSongTailLevel01Override.Value;
#endif
                return flow != null ? flow.SongTailLevel01 : 1f;
            }
        }

        /// <summary>[SONG-TAIL-1] Stop the tail (fade per GigFlowSettingsSO, or cut) and
        /// return the band to idle - the reset OnCompositionSongFinished skipped (D-ST4=A).
        /// No-op when no tail is playing, so every stop site can call it blindly. The
        /// normal end of a tail is the handoff to the next song, which needs no reset.</summary>
        private void StopSongTail(bool fade, string why)
        {
            var mm = MidiMusicManager.Instance;
            if (mm == null || !mm.IsSongTailActive) return;
            mm.StopSongTail(fade && flow != null ? flow.SongTailFadeSeconds : 0f);
            ResetStageToIdle();
            Debug.Log($"{DebugTag} [SONG-TAIL-1] stop requested: {why} (fade={fade})");
        }

        private bool IsGigComplete
        {
            get
            {
#if ALWTTT_DEV
                if (DevModeController.InfiniteTurnsEnabled) return false;
#endif
                return GameManager.PersistentGameplayData.CurrentSongIndex >= _requiredSongCount;
            }
        }

        public List<Transform> MusicianPosList => musicianPosList;
        // [S9] A venue with its own audience slots (the Colmena: the Reina on the right) wins.
        public List<Transform> AudienceMemberPosList
        {
            get
            {
                var venue = backgroundContainer != null ? backgroundContainer.Current : null;
                return venue != null && venue.HasAudiencePositions ? venue.AudiencePositions : audienceMemberPosList;
            }
        }

        // TODO: Implement dual target cards Musician -> Audience Character
        public MusicianBase SelectedMusician =>
            CurrentMusicianCharacterList.Count > 0 ?
            CurrentMusicianCharacterList[0] : null;

        public GigPhase CurrentGigPhase
        {
            get => currentGigPhase;
            private set
            {
                ExecuteGigPhase(value);
                currentGigPhase = value;
            }
        }

        public float SongHype => _songHype;
        public float SongHype01
        {
            get
            {
                float max = meters != null ? meters.MaxSongHype : 0f;
                return max <= 0f ? 0f : Mathf.Clamp01(_songHype / max);
            }
        }
        public int RequiredSongCount => _requiredSongCount;

        public int SongsLeft
        {
            get
            {
                var pd = GameManager.PersistentGameplayData;
                return Mathf.Max(0, _requiredSongCount - pd.CurrentSongIndex);
            }
        }
        #endregion

        #region Callbacks

        public Action OnPlayerTurnStarted;
        public Action OnSongPerformanceStarted;
        public Action OnEnemyTurnStarted;

        public event Action<float> OnSongHypeChanged01;
        public event Action<int, int> OnSongsLeftChanged; // (songsLeft, requiredSongCount)

        // Gig-level events that expose *enriched* contexts
        public event Action<PartFeedbackContext> OnGigPartFeedbackReady;
        public event Action<SongFeedbackContext> OnGigSongFeedbackReady;

        #endregion

        #region Composition
        private CompositionSession _session;
        // [B2 / #4] Read-only accessor for HandController + dev tooling. Null between
        // songs and before the first composition session of the gig.
        public CompositionSession CompositionSession => _session;

#if ALWTTT_DEV
        /// <summary>[DBG-C1] Dev-only accessor for the composition-debug tab
        /// (Compact/Full flag lives on GigDevSettingsSO). Not compiled in
        /// production.</summary>
        public GigDevSettingsSO DevSettings => dev;
#endif

        // [SONG-PANEL-1 / F-SP1-5] The LOG-GATE contract, compiled in EVERY build.
        //
        // WHY THIS EXISTS: HandController, DeckManager and CompositionSession gate their
        // Debug.Log calls on UseLogs / LogVerbose (LOG-1). Until now they reached for
        // `DevSettings` - an accessor deliberately compiled out of production by DBG-C1 -
        // so removing ALWTTT_DEV broke five call sites in three files. The callers never
        // needed the ScriptableObject: they needed two booleans. Handing them the booleans
        // keeps the dev-tooling SURFACE dev-only (DBG-C1 intact) while making the log gate
        // a first-class, always-available question.
        //
        // FAIL-OPEN, on purpose: no dev asset means "nobody configured logging", not
        // "logging is off". This mirrors what every caller already did with a null check,
        // so behaviour is preserved for HandController and DeckManager.
        //
        // NOTE the deliberate asymmetry with GigManager's own Log()/UseVerboseLogs below,
        // which fail CLOSED (`dev != null && dev.UseLogs`). Internal gig logging without a
        // configured dev asset stays silent; EXTERNAL callers, which also run outside a gig,
        // do not. Both semantics are intentional; neither was changed by this batch.
        /// <summary>[LOG-1] Master log gate for callers outside GigManager. True when no dev asset.</summary>
        public bool LogsEnabled => dev == null || dev.UseLogs;

        /// <summary>[LOG-1] Verbose log gate for callers outside GigManager. True when no dev asset.</summary>
        public bool VerboseLogsEnabled => dev == null || (dev.UseLogs && dev.LogVerbose);

        private class GigContext : ICompositionContext
        {
            private readonly GigManager _host;
            public GigContext(GigManager host) { _host = host; }

            public SongCompositionUI CompositionUI => _host?.compositionUI;
            public LoopsTimerUI LoopsTimerUI => _host?.loopsTimerUI;
            public DeckManager Deck => DeckManager.Instance;
            public MidiMusicManager Music => MidiMusicManager.Instance;
            public IReadOnlyList<MusicianBase> Band => _host.CurrentMusicianCharacterList;

            public void ShowCompositionUI(bool visible) =>
                _host?.compositionUI?.gameObject.SetActive(visible);

            public void ShowHand(bool visible) => _host?.SetHandVisible(visible);

            public MusicianBase ResolveMusicianByType(MusicianCharacterType type) =>
                _host.ResolveMusicianByType(type);

            public MusicianBase ResolveMusicianById(string id) =>
                _host.CurrentMusicianCharacterList.FirstOrDefault(m =>
                    m && m.MusicianCharacterData.CharacterId == id);

            public bool TryGetPartCache(
                int partIndex, out CompositionSession.PartCache cache)
            {
                cache = null;
                if (_host._session == null) return false;
                return _host._session.TryGetPartCache(partIndex, out cache);
            }

            public CompositionSession.PartCache GetOrCreatePartCache(int partIndex)
            {
                if (_host._session == null)
                    return new CompositionSession.PartCache();

                return _host._session.GetOrCreatePartCache(partIndex);
            }

            public void OnSessionStarted()
            {
                _host.Log($"[GigContext] Session started.");
            }

            public void OnSessionEnded()
            {
                _host.OnCompositionSessionEnded();
            }

            public void Log(string msg, bool highlight = false) =>
                _host.Log(msg, highlight);

            public void OnPartBpmResolved(int partIndex, int bpm)
            {
                _host.ApplyBpmToStage(partIndex, bpm);
            }
        }

        #endregion

        private void Log(string log, bool highlight = false, string customColor = "")
        {
            if (dev != null && dev.UseLogs)
            {
                if (highlight)
                    Debug.Log($"{DebugTag} <color=yellow>{log}</color>");
                else if (!string.IsNullOrWhiteSpace(customColor))
                    Debug.Log($"{DebugTag} <color={customColor}>{log}</color>");
                else
                    Debug.Log($"{DebugTag} {log}");
            }
        }

        private bool UseLogs => dev != null && dev.UseLogs;

        /// <summary>[LOG-1 / D-LOG-3=B] Verbose tier. A line is verbose-visible
        /// only when BOTH UseLogs and LogVerbose are on. Used for the smoke
        /// readouts of closed milestones (S5a) and for per-play bookkeeping.
        /// The protected lines — [JAM-1] and [JAM-2], which reach here through
        /// GigContext.Log — must NEVER be routed through this.</summary>
        private bool UseVerboseLogs =>
            dev != null && dev.UseLogs && dev.LogVerbose;

        private void LogVerbose(string log, string customColor = "")
        {
            if (UseVerboseLogs) Log(log, false, customColor);
        }

#if ALWTTT_DEV
        public void DevWinNormalFlow() => WinGig();   // abre RewardCanvas → BuildReward(Card)
        public void DevLoseNormalFlow() => LoseGig();
        public void DevForceWinImmediate() => ReturnToMap(true);
        public void DevForceLoseImmediate() => ReturnToMap(false);
#endif

        #region Setup
        private void Awake()
        {
            if (Instance)
            {
                Destroy(gameObject);
                return;
            }
            else
            {
                Instance = this;
                currentGigPhase = GigPhase.PrepareGig;
            }

            // Init repositories
            if (midiGenPlayConfig != null)
            {
                _instrumentRepo = new InstrumentRepositoryResources(midiGenPlayConfig);
            }

            // [LOG-1 / D-LOG-3=B] SongConfigBuilder is a static class with no
            // settings reference of its own, so the host pushes the two log
            // levels in once, here. `dev` is [SerializeField] and therefore
            // already resolved at Awake time. If dev is missing we deliberately
            // leave the builder permissive rather than silent.
            Music.SongConfigBuilder.LogEnabled = dev == null || dev.UseLogs;
            Music.SongConfigBuilder.LogVerbose = dev != null && dev.UseLogs
                                                 && dev.LogVerbose;
        }

        private void Start()
        {
            // [DEMO-FIXES-A / DEMO-TUT-TOGGLE] StartGig is DEFERRED until the
            // opt-in answer, then the driver is PREPARED (forced-hand fill or
            // stand-down) BEFORE StartGig runs its initial draw in SetupDeck.
            var pd = GameManager.PersistentGameplayData;

            // [S9] Show this gig's venue now, not after the prompt (it used to sit over
            // the previous venue until answered). StartGig opens it again; idempotent.
            PreOpenBackground(pd);

            // [S9] The tutorial is off for now: GigDevSettings.askTutorialOptIn = false skips the
            // prompt and plays without it. Turn it back on when the tutorial is ready.
            bool ask = dev == null || dev.AskTutorialOptIn;
            if (!ask && pd != null && !pd.TutorialOptInAnswered)
            {
                pd.TutorialEnabled = false;
                pd.TutorialOptInAnswered = true;
                Debug.Log("[S9] Tutorial | sin pregunta (askTutorialOptIn=false) → apagado");
            }

            // [MAP-DEMO-1] Asked once per run: later map nodes and Retry reuse
            // the answer (falls through to the no-popup path below).
            if (ask && tutorialOptInPrompt != null && tutorialOptInPrompt.IsWired && pd != null
                && !pd.TutorialOptInAnswered)
            {
                tutorialOptInPrompt.Show(pd.TutorialEnabled, enabled =>
                {
                    pd.TutorialEnabled = enabled;
                    pd.TutorialOptInAnswered = true;
                    ResolveTutorialDriver()?.PrepareForGig(enabled);
                    StartGig();
                    SetupSongHypeDebugUI();
                });
                return;
            }

            bool en = pd == null || pd.TutorialEnabled;
            ResolveTutorialDriver()?.PrepareForGig(en);   // dev / no-popup path
            StartGig();
            SetupSongHypeDebugUI();
        }

        // [DEMO-FIXES-A / D-DF-8=A] Cross-scene-safe runtime resolution. GigCanvas
        // is core-instantiated (ALWTTTCore) and reachable via the UIManager
        // singleton; includeInactive covers the case where GigCanvas hasn't been
        // activated yet (StartGig activates it later). Null-safe: if resolution
        // fails, the belt guards (PD.TutorialEnabled) still make the driver inert
        // on "No", and a "Yes" merely skips the forced-hand nicety once — the
        // reactive tutorial still runs and the M4.5 draw guarantee covers the hand.
        private ALWTTT.Tutorial.TutorialGuidedDriver ResolveTutorialDriver()
        {
            var canvas = UIManager != null ? UIManager.GigCanvas : null;
            if (canvas == null)
            {
                Debug.LogWarning($"{DebugTag} [DEMO-FIXES-A] Tutorial driver unresolved: " +
                    "UIManager.GigCanvas is null at gig open. Proceeding without pre-arm.");
                return null;
            }
            return canvas.GetComponentInChildren<ALWTTT.Tutorial.TutorialGuidedDriver>(
                includeInactive: true);
        }

        private void OnDestroy()
        {
            // AUDIO-AMBIENCE: stop the crowd bed on gig teardown so it doesn't bleed into
            // the reward/menu scene. The fade runs on the DontDestroyOnLoad AudioManager,
            // so it completes across the scene unload.
            AudioManager.Instance?.StopAmbience();
            // [SONG-TAIL-1] MidiMusicManager is DontDestroyOnLoad: the tail must never
            // outlive the gig (scene change, retry, exit). Cut, no fade.
            MidiMusicManager.Instance?.StopSongTail(0f);


            // [BIGNUM-1 / D-BN-12=A] Mirror of the lazy subscribe at song start.
            if (_statusHookSubscribed && SensoryEventBus.Instance != null)
                SensoryEventBus.Instance.Unsubscribe<StatusAppliedEvent>(OnStatusAppliedForProjection);
            _statusHookSubscribed = false;

            foreach (var m in _spawned)
            {
                if (m != null) m.UnbindFromGigContext();
            }
        }

        private void StartGig()
        {
            if (UseLogs) Debug.Log($"{DebugTag} Starting gig...");

            SetupEncounter();

            _requiredSongCount = ResolveRequiredSongCount();
            BalanceTrace.BeginGig(CurrentGigEncounter != null ? CurrentGigEncounter.GetLabel() : "(sin encuentro)",
                _requiredSongCount);   // [BAL-1]

            // [S4 D-S4-SRC=A] Lifecycle moment on the bus (tutorial welcome).
            StartCoroutine(PublishGigStartedDeferred());

            var pd = GameManager.PersistentGameplayData;
            // [DEV-TUNING-1] ★ al empezar el gig: el asset o el ajuste F5.
            pd.CurrentInspiration = DevTuning.Int(DevTuning.Keys.InspStart, pd.InitialGigInspiration);

            // [ECON-2] Reglas de la Inspiración: asset (GigFlowSettings) + ajustes de F12.
            InspirationRules.Reload(flow != null ? flow.InspirationRulesDefaults : null);
            ApplyInspirationRulesToRun();

            Debug.Log($"{DebugTag} StartGig Inspiration init → " +
                $"TurnStartingInspiration={pd.TurnStartingInspiration}, " +
                $"CurrentInspiration={pd.CurrentInspiration}, " +
                $"KeepBetweenTurns={pd.KeepInspirationBetweenTurns}");

            Debug.Log($"{DebugTag} RequiredSongCount resolved = {_requiredSongCount} " +
                $"(PD.CurrentEncounter.NumberOfSongs=" +
                $"{GameManager.PersistentGameplayData.CurrentEncounter?.NumberOfSongs ?? -1}, " +
                $"PD.CurrentSongIndex={GameManager.PersistentGameplayData.CurrentSongIndex})");

            OnSongsLeftChanged?.Invoke(SongsLeft, _requiredSongCount);

            BuildBackground();
            BuildBand();
            BuildAudience();
            ApplyPersistedAudioMix();
            // [BAL-1] Resolve bytes-plane gains once for this gig.
            MidiMusicManager?.SetGigMixGains(
                mixGainProfile != null ? mixGainProfile.BuildGainMap() : null);
            // AUDIO-AMBIENCE: crowd present from gig open — fade the looping bed in.
            AudioManager.Instance?.FadeInAmbience();

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.gameObject.SetActive(true);

            // Deck + hand binding
            SetupDeck();
            InitLoopScoringConfig();
#if ALWTTT_DEV
            _devTestCardsGivenThisGig = false; // [DEV-TEST-1]
            ApplyDevFixedDeckIfConfigured();    // [DEV-HAND-1]
#endif

            // MVP: initial planning window is open.
            _actionWindowOpen = true;
            _isSongPlaying = false;
            _isBetweenSongs = true;

            // IMPORTANT: Do NOT set the gig phase for now
            CurrentGigPhase = GigPhase.PlayerTurn;

            //_isSongPlaying = false;
            //_isBetweenSongs = _session != null;
        }

        private System.Collections.IEnumerator PublishGigStartedDeferred()
        {
            // One-shot lifecycle event: defer a frame so late-activated UI
            // (GigCanvas / TutorialController) is subscribed before it fires.
            yield return null;
            SensoryEventBus.Instance?.Publish(new GigStartedEvent(_requiredSongCount));
        }
        private enum DeckSetupSource
        {
            Auto = 0,
            PersistentGameplayData = 1,
            GameplayDataInitialDeck = 2,
            RunContextBandDeck = 3,
            OverrideList = 4
        }

        private void SetupDeck(
    DeckSetupSource source = DeckSetupSource.Auto,
    IReadOnlyList<CardDefinition> overrideActionCards = null,
    IReadOnlyList<CardDefinition> overrideCompositionCards = null)
        {
            if (GameManager == null || DeckManager == null)
            {
                Debug.LogError($"{DebugTag} SetupDeck failed: missing GameManager or DeckManager.");
                return;
            }

            var pd = GameManager.PersistentGameplayData;
            if (pd == null)
            {
                Debug.LogError($"{DebugTag} SetupDeck failed: PersistentGameplayData is null.");
                return;
            }

            // Ensure the hand is enabled BEFORE any card objects are instantiated by DrawCards.
            SetHandVisible(true);
            RebindDeckToGigHand();

            var resolvedActions = new List<CardDefinition>(16);
            var resolvedCompositions = new List<CardDefinition>(16);

            void AddValid(IEnumerable<CardDefinition> src)
            {
                if (src == null) return;

                foreach (var c in src)
                {
                    if (c == null) continue;

                    if (c.IsAction) resolvedActions.Add(c);
                    else if (c.IsComposition) resolvedCompositions.Add(c);
                }
            }

            switch (source)
            {
                case DeckSetupSource.OverrideList:
                    AddValid(overrideActionCards);
                    AddValid(overrideCompositionCards);
                    break;

                case DeckSetupSource.RunContextBandDeck:
                    if (GigRunContext.Instance != null &&
                        GigRunContext.Instance.TryGetBandDeck(out var runDeck) &&
                        runDeck != null)
                    {
                        AddValid(runDeck.EnumerateCards());
                    }
                    break;

                case DeckSetupSource.GameplayDataInitialDeck:
                    {
                        var a = GameManager.GameplayData?.InitialActionDeck;
                        var c = GameManager.GameplayData?.InitialCompositionDeck;

                        if (a != null) AddValid(a.GetValidCards());
                        if (c != null) AddValid(c.GetValidCards());
                    }
                    break;

                case DeckSetupSource.PersistentGameplayData:
                    AddValid(pd.CurrentActionCards);
                    AddValid(pd.CurrentCompositionCards);
                    break;

                default:
                    // Auto: prefer PD (already populated by GameManager.SetInitialDeck() or GigSetup)
                    AddValid(pd.CurrentActionCards);
                    AddValid(pd.CurrentCompositionCards);

                    // Fallback: GigSetupScene run deck
                    if (resolvedActions.Count == 0 && resolvedCompositions.Count == 0 &&
                        GigRunContext.Instance != null &&
                        GigRunContext.Instance.TryGetBandDeck(out var ctxDeck) &&
                        ctxDeck != null)
                    {
                        AddValid(ctxDeck.EnumerateCards());
                    }

                    // Fallback: GameplayData initial decks
                    if (resolvedActions.Count == 0 && resolvedCompositions.Count == 0)
                    {
                        var a = GameManager.GameplayData?.InitialActionDeck;
                        var c = GameManager.GameplayData?.InitialCompositionDeck;

                        if (a != null) AddValid(a.GetValidCards());
                        if (c != null) AddValid(c.GetValidCards());
                    }
                    break;
            }

            int total = resolvedActions.Count + resolvedCompositions.Count;
            if (total == 0)
            {
                Debug.LogError($"{DebugTag} SetupDeck failed: resolved deck is empty. Source={source}");
                return;
            }

            // Keep PersistentGameplayData as the single source of truth for runtime decks.
            pd.CurrentActionCards ??= new List<CardDefinition>();
            pd.CurrentCompositionCards ??= new List<CardDefinition>();

            pd.CurrentActionCards.Clear();
            pd.CurrentActionCards.AddRange(resolvedActions);

            pd.CurrentCompositionCards.Clear();
            pd.CurrentCompositionCards.AddRange(resolvedCompositions);

            Debug.Log(
                $"{DebugTag} SetupDeck resolved Action={pd.CurrentActionCards.Count}, " +
                $"Composition={pd.CurrentCompositionCards.Count}, Total={total} " +
                $"(Source={source}, InitialActionDeck='{GameManager.GameplayData?.InitialActionDeck?.name}', " +
                $"InitialCompositionDeck='{GameManager.GameplayData?.InitialCompositionDeck?.name}')");

            DeckManager.ClearAll();
            DeckManager.SetGameDeck();
        }

        private void SetupEncounter()
        {
            if (UseLogs) Debug.Log($"{DebugTag} Setting up gig encounter...");

            var pd = GameManager.PersistentGameplayData;

            // 1) GigSetupScene / dev run
            if (GigRunContext.Instance != null &&
                GigRunContext.Instance.TryGetEncounter(out var ctxEncounter))
            {
                CurrentGigEncounter = ctxEncounter;
            }
            // 2) PersistentGameplayData
            else if (pd.CurrentEncounter != null)
            {
                CurrentGigEncounter = pd.CurrentEncounter;
            }
            // 3) Mapa/sector (normal flow)
            else
            {
                CurrentGigEncounter = GameManager.EncounterData
                    .GetGigEncounterByIndex(
                        pd.CurrentSectorId,
                        pd.CurrentEncounterId,
                        pd.IsFinalEncounter
                    );
            }

            pd.CurrentEncounter = CurrentGigEncounter;

            UIManager.SetupEncounterUI(CurrentGigEncounter);
        }

        /// <summary>[S9] Same lookup as SetupEncounter, without its side effects.</summary>
        private void PreOpenBackground(PersistentGameplayData pd)
        {
            if (backgroundContainer == null) return;
            ALWTTT.Encounters.GigEncounter enc = null;
            if (GigRunContext.Instance != null && GigRunContext.Instance.TryGetEncounter(out var ctxEncounter))
                enc = ctxEncounter;
            else if (pd != null && pd.CurrentEncounter != null)
                enc = pd.CurrentEncounter;
            if (enc != null) backgroundContainer.OpenSelectedBackground(enc);
        }

        private void BuildBackground()
        {
            if (UseLogs) Debug.Log($"{DebugTag} Building background...");
            backgroundContainer.OpenSelectedBackground();
            backgroundContainer.SetBPM(0);
        }

        private void BuildBand()
        {
            if (UseLogs) Debug.Log($"{DebugTag} Building band and musicians...");

            int bandSize = GameManager.PersistentGameplayData.MusicianList.Count;

            // [S7 / D5=A] Slots by band size. Source: hand-made formation → automatic
            // line → legacy musicianPosList (index fixed: was `Count >= i`, which let
            // i == Count through and threw on a 5th musician).
            // [S9] The venue may bring its own slots (smaller band in the Colmena).
            var venue = backgroundContainer != null ? backgroundContainer.Current : null;
            var bandStageLayout = venue != null && venue.BandStageLayout != null
                ? venue.BandStageLayout : this.bandStageLayout;
            Debug.Log($"[S9] Colocación | banda={(bandStageLayout != this.bandStageLayout ? "local " + venue.name : "escena")} | " +
                      $"público={(venue != null && venue.HasAudiencePositions ? "local " + venue.name : "escena")}");

            List<Transform> slots = null;
            string slotSource;
            if (bandStageLayout != null && bandStageLayout.HasFormation(bandSize))
            {
                slots = bandStageLayout.GetSlots(bandSize);
                slotSource = "formation";
            }
            else if (bandStageLayout != null && (slots = bandStageLayout.GetSlots(bandSize)).Count >= bandSize)
            {
                slotSource = "auto";
            }
            else
            {
                slots = new List<Transform>(bandSize);
                for (int i = 0; i < bandSize; i++)
                    slots.Add(i < MusicianPosList.Count ? MusicianPosList[i] : MusicianPosList[0]);
                slotSource = bandStageLayout == null ? "legacy (no layout)" : "legacy (layout incomplete)";
            }
            int[] sortingOrders = bandStageLayout != null
                ? bandStageLayout.GetSortingOrders(slots)
                : null;
            Debug.Log($"[S7] Band layout | size={bandSize} | source={slotSource}");

            for (var i = 0; i < bandSize; i++)
            {
                MusicianBase clone = Instantiate(
                    GameManager.PersistentGameplayData.MusicianList[i],
                    slots[i]
                );

                clone.BuildCharacter();

                var responder = clone.gameObject.GetComponent<MusicianMidiResponder>();
                if (responder == null) responder =
                        clone.gameObject.AddComponent<MusicianMidiResponder>();
                responder.Init(clone);

                clone.BindToGigContext();

                // [ECON-1 / D-ECON-5=A] Seed per-turn play budget maxima from
                // GigFlowSettingsSO defaults. Runs before the first PlayerTurn
                // (StartGig: BuildBand @380 precedes phase set @399), so
                // Seam A's first reset finds initialized pools.
                // [DEV-TUNING-1] Maxima pass through the F5 plays mode.
                GetEffectivePlayMaxima(out int maxA, out int maxC);
                clone.Stats.InitTurnPlayBudget(maxA, maxC);

                _spawned.Add(clone);

                // [CARD-UX-1 / D1=C] Tutorial highlight (musician_stress_bar).
                ALWTTT.Tutorial.TutorialHighlightSpawnHook.AttachToMusician(clone);

                MidiMusicManager?.RegisterMusicianAnchor(
                    clone.MusicianCharacterData.CharacterId, clone.transform);

                // Front or Back of the Stage. [S7] With a layout, depth follows the
                // slot's height (closest to the audience on top); legacy keeps i < 2.
                if (sortingOrders != null) clone.SetSpriteLayerOrder(sortingOrders[i]);
                else if (i < 2) clone.SetSpriteLayerOrder(10);
                else clone.SetSpriteLayerOrder(0);
            }

            CurrentMusicianCharacterList = _spawned;

            SetupBandDebugElements();
        }

        private void BuildAudience()
        {
            if (UseLogs) Debug.Log($"{DebugTag} Building audience...");
            var audienceMemberList = CurrentGigEncounter.AudienceMemberList;
            for (var i = 0; i < audienceMemberList.Count; i++)
            {
                var clone = Instantiate(
                    audienceMemberList[i].CharacterPrefab,
                    i < AudienceMemberPosList.Count ? // [S7] was `Count >= i` (off by one)
                        AudienceMemberPosList[i] :
                        AudienceMemberPosList[0]
                );

                clone.BuildCharacter();

                // [CARD-UX-1 / D1=C] Tutorial highlights (audience_vibe_bars + blocked).
                ALWTTT.Tutorial.TutorialHighlightSpawnHook.AttachToAudience(clone);

                clone.ColumnIndex = Mathf.Min(i, AudienceMemberPosList.Count - 1);

                if (clone.IsTall) clone.AudienceStats.ApplyStatus(StatusType.Tall, 1);

                CurrentAudienceCharacterList.Add(clone);
            }

            RecalculateAudienceObstructions();
        }
        #endregion

        // [LEGIB-1b / D5=A] Stress projection for the coming audience turn. Rebuilt every
        // frame of the player turn and the song, because anything can move it (a card
        // granting Composure, Spotlight retargeting, a heal, Exposed) and a dry run over
        // four musicians and a handful of members costs less than wiring every source.
        // Canvases return early when their value did not change.
        private readonly StressProjection _stressProjection = new StressProjection();
        private bool _stressProjectionShown;

        // [S4b] Hover views (lines, identity outlines, red damage aura) over this projection.
        // Optional in the scene: created on first use if not wired.
        [SerializeField] private IntentLinesView intentLinesView;

        private void RefreshIntentViews(bool active)
        {
            if (intentLinesView == null)
                intentLinesView = gameObject.AddComponent<IntentLinesView>();
            intentLinesView.Refresh(_stressProjection, active, CurrentMusicianCharacterList,
                CurrentAudienceCharacterList, gigHand != null && gigHand.IsHoldingCard);
        }

        public StressProjection CurrentStressProjection => _stressProjection;

        private void LateUpdate()
        {
            RefreshStressProjection();
        }

        private void RefreshStressProjection()
        {
            bool active = CurrentGigPhase == GigPhase.PlayerTurn ||
                          CurrentGigPhase == GigPhase.SongPerformance;

            if (!active)
            {
                // Audience turn: the hits are landing for real; the red segment would
                // double-count them. Members that have not acted keep their icons.
                if (_stressProjectionShown) ClearMusicianStressProjection();
                RefreshIntentViews(false);
                return;
            }

            StressProjector.Build(CurrentMusicianCharacterList, CurrentAudienceCharacterList,
                _stressProjection);

            if (CurrentMusicianCharacterList != null)
                foreach (var m in CurrentMusicianCharacterList)
                {
                    if (m == null || m.BandCharacterCanvas == null) continue;
                    _stressProjection.IncomingByMusician.TryGetValue(m, out int loss);
                    m.BandCharacterCanvas.SetIncomingStress(loss);
                }

            if (CurrentAudienceCharacterList != null)
                foreach (var a in CurrentAudienceCharacterList)
                {
                    if (a == null || a.AudienceCharacterCanvas == null) continue;
                    _stressProjection.ByAudience.TryGetValue(a, out var s);
                    a.AudienceCharacterCanvas.SetIntentSummary(s);
                }

            _stressProjectionShown = true;
            RefreshIntentViews(true);
        }

        private void ClearMusicianStressProjection()
        {
            _stressProjectionShown = false;
            if (CurrentMusicianCharacterList == null) return;
            foreach (var m in CurrentMusicianCharacterList)
                if (m != null && m.BandCharacterCanvas != null)
                    m.BandCharacterCanvas.SetIncomingStress(0);
        }

#if ALWTTT_DEV
        // [DEV-TUNING-1 / D4=C] Avance rápido: corta cada loop en cuanto suena, así la
        // sesión lo cierra por su camino normal (HandleLoopFinished: Big Num, ★, robo,
        // Finisher) y la canción llega al turno del público con su puntuación real.
        // Se arma con F6 o con el botón de F5 ▸ Ajustes; se desarma al terminar la canción.
        public bool DevFastForwardSong { get; private set; }
        private int _devFastForwardLoopsCut;

        public void DevToggleFastForwardSong()
        {
            DevFastForwardSong = !DevFastForwardSong;
            _devFastForwardLoopsCut = 0;
            Debug.Log($"{DevTuning.Tag} Saltar canción → {(DevFastForwardSong ? "ARMADO (cada loop se corta al sonar)" : "desarmado")} " +
                      $"· sonando={_isSongPlaying} · canción {GameManager.PersistentGameplayData.CurrentSongIndex + 1}/{_requiredSongCount}");
        }

        private void DevTickFastForward()
        {
            if (Input.GetKeyDown(KeyCode.F6)) DevToggleFastForwardSong();
            if (!DevFastForwardSong || _session == null || !_session.IsLoopPlaying) return;
            var mm = MidiMusicManager;
            if (mm == null || !mm.IsAnySongPlaying()) return;
            mm.Stop();
            _devFastForwardLoopsCut++;
        }
#endif

        private void Update()
        {
#if ALWTTT_DEV
            DevTickFastForward();
#endif
            if (_session != null)
            {
                _session.Tick(Time.deltaTime);

                // Session might have ended inside Tick()
                if (_session == null)
                {
                    _isSongPlaying = false;
                    _isBetweenSongs = false;
                    return;
                }

                bool playingNow = _session.IsLoopPlaying;
                bool betweenNow = _session.IsActive && !playingNow;

                if (playingNow != _isSongPlaying || betweenNow != _isBetweenSongs)
                {
                    _isSongPlaying = playingNow;
                    _isBetweenSongs = betweenNow;

                    Log($"[Gig] isSongPlaying={_isSongPlaying}, " +
                        $"isBetweenSongs={_isBetweenSongs}", customColor: "cyan");
                }
            }
            else
            {
                _isSongPlaying = false;
                _isBetweenSongs = false;
            }

            // Keep debug slider visibility in sync with the flag
            bool debugHypeOn = dev != null && dev.DebugSongHype;
            if (songHypeDebugSlider != null &&
                songHypeDebugSlider.gameObject.activeSelf != debugHypeOn)
            {
                songHypeDebugSlider.gameObject.SetActive(debugHypeOn);

                if (debugHypeOn)
                    songHypeDebugSlider.SetValueWithoutNotify(_songHype);
            }

            TickComboTable();   // [COMBOS-1] C abre la tabla de combos

            // toggle instrument picker + volume debug with D
            // [S11] Hotkey removed at Claudio's request (28-nov): it wrote the GigDevSettings asset at
            // runtime, so the pickers stayed on. Toggle «Debug Instrument Picker» / «Debug Musician
            // Volume» in the asset instead.
            if (false && Input.GetKeyDown(KeyCode.D) && dev != null && !ALWTTT.UI.TextEntryGate.IsTyping) // [FEEDBACK-2]
            {
                dev.DebugInstrumentPicker = !dev.DebugInstrumentPicker;
                dev.DebugMusicianVolume = !dev.DebugMusicianVolume;

                if (UseLogs)
                {
                    Debug.Log($"{DebugTag} [Dev] Toggled debug UI → " +
                              $"Instruments={dev.DebugInstrumentPicker}, " +
                              $"Volume={dev.DebugMusicianVolume}");
                }

                SetupBandDebugElements();
            }
        }

        private void OnPlayPressed()
        {
            // [TUT-R2 / D4] Directive input gate: beat 3 blocks Play; beat 5
            // requires it. Notify AFTER the block check so subscribers only see
            // real presses.
            if (ALWTTT.Tutorial.TutorialInputGate.BlocksPlay) return;
            ALWTTT.Tutorial.TutorialInputGate.NotifyPlayPressed();
            // [PLAY-TIMING-0] Log-only timing probe. Here: after the tutorial gate (real
            // presses only) and BEFORE the synchronous render below. The measurement itself
            // was taken at pointer-down (D-PT4=B); this call only grades and logs it.
            ALWTTT.UI.PlayPressTimingProbe.LogForPlay(flow);

            // MVP: once Play is pressed, action cards are no longer usable.
            _actionWindowOpen = false;

            // [ECON-1] Seam B — pressing Play opens the loop-1 performance
            // period; pre-song consumption must not eat loop 1's allowance
            // (pre-song window and each loop are DISTINCT periods).
            // CODE-TRUTH CORRECTION vs plan anchor (:774/:941): the
            // GigPhase.SongPerformance case is bypassed while _session != null
            // (ExecuteGigPhase TEMP guard at ~:813), so the live-path song-start
            // reset lives HERE, not in the phase case.
            ResetAllTurnPlayBudgets("song-start");

            // [B1 / #8] Honor `flow.DiscardActionCardsOnPlay` from
            // GigFlowSettingsSO. Configurability lives in the SO inspector
            // ("Action Card Gating (MVP)" header). Default is true → Action
            // cards discard at Play so they don't add noise during loop play.
            // Set to false on the SO to keep them in hand (combined with
            // flow.AllowActionCardsDuringPerformance for playability gating).
            bool shouldDiscardActions = flow != null && flow.DiscardActionCardsOnPlay;
            if (shouldDiscardActions && DeckManager != null)
            {
                DeckManager.DiscardHandWhere(card =>
                    card != null &&
                    card.CardDefinition != null &&
                    card.CardDefinition.IsAction);
            }

            // [B1 / D-J] Draw N cards when Play is pressed. Mirrors the
            // DrawPerLoop pattern. Configurable via GigFlowSettings SO
            // ("Composition" header → "Draw Cards On Play").
            int drawOnPlay = DevTuning.Int(DevTuning.Keys.DrawOnPlay, flow != null ? flow.DrawCardsOnPlay : 0);   // [DEV-TUNING-1]
            if (drawOnPlay > 0 && DeckManager.Instance != null)
            {
                DeckManager.Instance.DrawRefill(drawOnPlay, "al darle a Tocar");   // [S10]
            }

            // Inject dev overrides into the UI model before building the SongConfig
            ApplyDebugInstrumentOverridesToCompositionModel();

            _session?.ConfirmCurrentPartAndStart();

            // AUDIO-AMBIENCE: the band starts the song → duck the crowd bed under the music.
            AudioManager.Instance?.FadeOutAmbience();

            // [S5h] The bar also activates once any venue SFX is unlocked (#6b-lite):
            // effective visibility = S5f presentation toggle OR AnySfxUnlocked. The
            // demo asset keeps ShowSongHypeBar=false, so gig 1 stays bar-less and the
            // first unlock turns the bar on from the next gig.
            bool sfxEquipped = GameManager != null
                && GameManager.PersistentGameplayData != null
                && GameManager.PersistentGameplayData.AnySfxUnlocked;
            if (UIManager != null && UIManager.GigCanvas != null &&
                (presentation == null || presentation.ShowSongHypeBar)) // [S11] no longer «|| sfxEquipped»: Claudio 26-nov, the bar is a plain colour block; the asset switch alone decides
            {
                UIManager.GigCanvas.SetSongHypeVisible(true);
                UIManager.GigCanvas.SetSongHype(SongHype01);
            }

            // [BIGNUM-1 / D-BN-7=A] The Vibe readout has its own switch. It no longer
            // rides on the SongHype bar, so gig 1 keeps the bar OFF (D-S5f-6=B) and
            // still shows the number.
            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetVibeReadoutVisible(
                    presentation == null || presentation.ShowVibeReadout);

            // [BIGNUM-1 / D-BN-12=A] Arm the status-change refresh. Subscribed lazily
            // here (not in Awake) so bus availability order cannot silently skip it.
            _vibeProjectionActive = true;
            if (!_statusHookSubscribed && SensoryEventBus.Instance != null)
            {
                SensoryEventBus.Instance.Subscribe<StatusAppliedEvent>(OnStatusAppliedForProjection);
                _statusHookSubscribed = true;
            }

            // [S5a/T8+T11] Seed the projection (C1 readout + C2/C3 telegraph) now;
            // refreshed thereafter at each loop boundary and SFX stage crossing.
            if (UseVerboseLogs)   // [LOG-1] verbose: S5a is a closed milestone
            {
                Debug.Log($"{DebugTag} [S5a-SMOKE] SONG-START pendingVibe(SFX)={_pendingSfxVibe} " +
                    $"(expect 0) SongHype01={SongHype01:F3}");
                if (CurrentAudienceCharacterList != null)
                    foreach (var a in CurrentAudienceCharacterList)
                        if (a != null)
                            Debug.Log($"{DebugTag} [S5a-SMOKE] WIRING '{a.CharacterId}' " +
                                $"canvas={(a.AudienceCharacterCanvas != null)} telegraphWired=" +
                                $"{(a.AudienceCharacterCanvas != null && a.AudienceCharacterCanvas.IsVibeTelegraphWired)}");
            }
            RefreshVibeProjection("song-start");
        }

        public void EndTurn()
        {
            if (ALWTTT.Tutorial.TutorialInputGate.BlocksEndTurn) return; // [TUT-R2 / D4]

            if (UseLogs) Debug.Log($"{DebugTag} Ending turn...");

            CurrentGigPhase = GigPhase.SongPerformance;
        }

        public void HighlightCardTarget(ActionTargetType targetType)
        {
            // TODO
            switch (targetType)
            {
                case ActionTargetType.AudienceCharacter:

                    break;
                case ActionTargetType.Musician:

                    break;
                case ActionTargetType.AllAudienceCharacters:

                    break;
                case ActionTargetType.AllMusicians:

                    break;
                case ActionTargetType.RandomAudienceCharacter:

                    break;
                case ActionTargetType.RandomMusician:

                    break;
            }
        }

        public void DeactivateCardHighlights()
        {
            // TODO
            // Foreach enemy canvas SetHighlight(false)
            // Foreach ally canvas SetHighlight(false)
        }

        private void ExecuteGigPhase(GigPhase targetGigPhase)
        {
            // TEMP: while porting composition, we ignore the gig state machine.
            if (_session != null)
                return;

            if (UseLogs)
                Debug.Log($"{DebugTag} Executing gig phase: {targetGigPhase}");

            switch (targetGigPhase)
            {
                case GigPhase.PrepareGig:
                    break;

                case GigPhase.PlayerTurn:

#if ALWTTT_DEV
                    Debug.Log($"{DebugTag} <color=lime>[DevMode] Entering PlayerTurn. " +
                              $"CurrentSongIndex={GameManager.PersistentGameplayData.CurrentSongIndex} " +
                              $"RequiredSongCount={_requiredSongCount} " +
                              $"InfiniteTurnsEnabled={DevModeController.InfiniteTurnsEnabled} " +
                              $"_session null? {_session == null} " +
                              $"_isSongPlaying={_isSongPlaying} " +
                              $"_isBetweenSongs={_isBetweenSongs}</color>");
#endif

                    if (GameManager.PersistentGameplayData.CurrentSongIndex >=
                        _requiredSongCount
#if ALWTTT_DEV
                        && !DevModeController.InfiniteTurnsEnabled
#endif
                        )
                    {
                        bool win = true;
                        foreach (var audienceCharacter in CurrentAudienceCharacterList)
                        {
                            if (!audienceCharacter.Stats.IsConvinced)
                            {
                                win = false;
                                break;
                            }
                        }

                        if (win)
                        {
                            WinGig();
                        }
                        else
                        {
                            LoseGig();
                        }

                        return;
                    }

#if ALWTTT_DEV
                    Debug.Log($"{DebugTag} <color=lime>[DevMode] PlayerTurn completion check passed (not ending). Continuing to turn init.</color>");
#endif

                    // Reset per-turn flags for this PlayerTurn. Without these resets,
                    // _actionWindowOpen stays false after the first OnPlayPressed in a
                    // multi-song gig, blocking ALL action cards for song 2+. Pre-existing
                    // latent bug; surfaced 2026-04-20 by M1.5 Phase 2 Feedback smoke test.
                    _actionWindowOpen = true;
                    _isBetweenSongs = true;

                    // Decision B: tick musician statuses at PlayerTurn start
#if ALWTTT_DEV
                    // Dev Mode: reset convinced audience so they keep acting in infinite mode
                    if (DevModeController.InfiniteTurnsEnabled &&
                        DevModeController.Instance != null)
                    {
                        DevModeController.Instance.OnPlayerTurnStartInfiniteMode();
                    }
#endif

                    foreach (var m in CurrentMusicianCharacterList)
                    {
                        m?.Statuses?.Tick(TickTiming.PlayerTurnStart);
                    }

                    // [B3] Audience containers also tick on PlayerTurnStart. First user:
                    // Indifference (NegateIncomingPositive), which decays here so its
                    // gate weakens one stack per player turn. Pre-B3 the audience side
                    // only ticked on AudienceTurnStart (Earworm decay site); this loop
                    // closes the symmetry. Safe for existing audience statuses — Earworm
                    // uses AudienceTurnStart tick timing, so its decay path is unchanged.
                    foreach (var a in CurrentAudienceCharacterList)
                    {
                        a?.Statuses?.Tick(TickTiming.PlayerTurnStart);
                    }

                    // Decision A: Composure is turn-scoped — clear at each PlayerTurn start
                    foreach (var m in CurrentMusicianCharacterList)
                    {
                        m?.Statuses?.Clear(CharacterStatusId.TempShieldTurn);
                    }

                    // [ECON-1] Seam A — refill every musician's per-period
                    // play budget at PlayerTurn open. Covers gig start and
                    // every between-songs turn (ST-ECON-7).
                    ResetAllTurnPlayBudgets("player-turn");

                    OnPlayerTurnStarted?.Invoke();
                    GameManager.PersistentGameplayData.SongModifierCardsList.Clear();

                    // --- Inspiration + Draw Logic ---
                    var pd = GameManager.PersistentGameplayData;

                    if (!pd.KeepInspirationBetweenTurns)
                        pd.CurrentInspiration = pd.TurnStartingInspiration;

                    if (_s11InspirationDrain > 0 && pd.CurrentInspiration > 0)   // [S11 / Trompa]
                    {
                        int before = pd.CurrentInspiration;
                        int eaten = Mathf.Min(before, _s11InspirationDrain);
                        pd.CurrentInspiration = before - eaten;
                        _s11InspirationDrain -= eaten;
                        Debug.Log($"[S11] Inspiración: el turno empieza con {pd.CurrentInspiration} " +
                                  $"en vez de {before} (aspirada {eaten}; quedan {_s11InspirationDrain} por aspirar).");
                    }

#if ALWTTT_DEV
                    // [DEV-TEST-1] Test cards go in BEFORE the turn draw, so
                    // they always fit under the hand cap.
                    GiveDevTestCardsIfConfigured();
#endif

                    // M4.5: bidirectional guaranteed draws (subtractive). Total drawn ≤ DrawCount.
                    // Guarantees ≥1 Composition and ≥1 Action in hand when piles allow.
                    // See SSoT_Runtime_Flow §4.2 and DeckManager.DrawCardsForPlayerTurn.
                    // [DEV-TUNING-1] Mano inicial en el primer turno del gig; después, el robo
                    // de cada turno. Los dos se ajustan por separado en F5 ▸ Robo.
                    int turnDraw = _openingHandDealt
                        ? DevTuning.Int(DevTuning.Keys.DrawTurn, GameManager.PersistentGameplayData.DrawCount)
                        : DevTuning.Int(DevTuning.Keys.DrawOpening, GameManager.GameplayData.InitialHandCount);
                    Debug.Log($"{DebugTag} [DEV-TUNING-1] Robo al empezar el turno: {turnDraw} " +
                              $"({(_openingHandDealt ? "robo del turno" : "mano inicial")})");
                    _openingHandDealt = true;
                    DeckManager.DrawCardsForPlayerTurn(turnDraw);
                    GameManager.PersistentGameplayData.CanSelectCards = true;
                    // ---

                    if (_session == null)
                    {
                        Log($"{DebugTag} [Gig] Starting new live " +
                            $"composition session for next song.");

                        StartCompositionSession();

                        if (compositionUI != null)
                        {
                            compositionUI.HookPlayButton(OnPlayPressed);
                        }

                        _isSongPlaying = false;
                        _isBetweenSongs = _session != null; // true once session is created
                    }

                    break;
                case GigPhase.SongPerformance:

                    OnSongPerformanceStarted?.Invoke();

                    GameManager.PersistentGameplayData.CurrentSongIndex++;
                    OnSongsLeftChanged?.Invoke(SongsLeft, _requiredSongCount);

                    if (GameManager.PersistentGameplayData.DiscardHandBetweenTurns)
                    {
                        DeckManager.DiscardHand();
                    }

                    StartCoroutine(SongPerformanceRoutine());

                    GameManager.PersistentGameplayData.CanSelectCards = false;
                    break;
                case GigPhase.AudienceTurn:

                    OnEnemyTurnStarted?.Invoke();

                    // [S4 D-S4-SRC=A] Bridge OnEnemyTurnStarted onto the bus.
                    SensoryEventBus.Instance?.Publish(new AudienceTurnStartedEvent());

                    StartCoroutine(AudienceTurnRoutine());
                    break;
                case GigPhase.EndGig:

                    GameManager.PersistentGameplayData.CanSelectCards = false;
                    break;
            }
        }

        private int ResolveRequiredSongCount()
        {
            int fallback = GameManager.PersistentGameplayData.CurrentEncounter != null
                ? GameManager.PersistentGameplayData.CurrentEncounter.NumberOfSongs
                : 2;

            var ctx = GigRunContext.Instance;
            if (ctx != null && ctx.HasActiveRun)
                return ctx.ResolveRequiredSongCount(fallback);

            return fallback;
        }

        private IEnumerator SongPerformanceRoutine()
        {
            // Activate SFX cards
            foreach (var smCard in
                GameManager.PersistentGameplayData.SongModifierCardsList)
            {
                if (smCard.CardType == CardType.SFX)
                {
                    // TODO: Generalize
                    backgroundContainer.ActivateSFX("lights");
                }
            }

            var song = GameManager.PersistentGameplayData.CurrentSong;

            playedSongs.Add(song);
            backgroundContainer.SetBPM(song.BPM);

            // TODO: Playing Musician Animator Settings
            foreach (var musician in CurrentMusicianCharacterList)
            {
                // [B2.5 / #3] BPM broadcasts to body + any sub-animators (instrument, etc.).
                musician.BroadcastBPM(song.BPM);
                musician.CharacterAnimator.SkipEveryNBeats = 1;
                musician.CharacterAnimator.BeatOffsetBeats =
                    UnityEngine.Random.Range(0f, 0.15f);
                musician.CharacterAnimator.JumpOnBeat = true;
                musician.CharacterAnimator.RotateOnBeat = false;
                musician.CharacterAnimator.EmitOnBeat = true;
            }

            // Set mapping so live MIDI events can be routed to the right musician
            var owners = MidiMusicManager.GetChannelOwnerIdsFor(song);
            MidiMusicManager.SetChannelOwners(owners?.ToList());

            var songDuration = MidiMusicManager.Play(song);

            ReapplyMusicianMix();

            Debug.Log($"Playing {song.SongTitle} for {songDuration}[s]");

            yield return MidiMusicManager.WaitForEnd();

            backgroundContainer.SetBPM(0);
            foreach (var musician in CurrentMusicianCharacterList)
            {
                // [B2.5 / #3] BPM broadcasts to body + any sub-animators.
                musician.BroadcastBPM(120);
                musician.CharacterAnimator.SkipEveryNBeats = 2;
                musician.CharacterAnimator.BeatOffsetBeats =
                    UnityEngine.Random.Range(0.45f, 0.55f);
                musician.CharacterAnimator.JumpOnBeat = false;
                musician.CharacterAnimator.RotateOnBeat = true;
                musician.CharacterAnimator.EmitOnBeat = false;
            }

            var reactionDuration = 5f;

            Debug.Log("Audience Reaction");

            // TODO: Apply equipped SongModifier Effects
            foreach (var smCard in
                GameManager.PersistentGameplayData.SongModifierCardsList)
            {

            }

            // TODO: Apply Vibe to enemies
            yield return new WaitForSeconds(reactionDuration);

            if (CurrentGigPhase == GigPhase.EndGig)
                yield break;

            if (IsGigComplete && flow != null && flow.SkipAudienceActionsAfterFinalSong)
            {
                // [B3-demo-polish / F4] Run final-song Vibe conversion before
                // ending. The reaction wait above is the "audience reacts to song"
                // animation; this is the actual Vibe delta application.
                if (_lastSongFeedback.HasValue)
                {
                    Debug.Log($"{DebugTag} <color=lime>[F4] Running final-song Vibe " +
                              $"conversion before gig outcome resolution (site 1).</color>");
                    yield return RunSongVibeResolution(_lastSongFeedback.Value);
                    _lastSongFeedback = null;
                }

                ResolveGigOutcomeAndEnd();
                yield break;
            }

            CurrentGigPhase = GigPhase.AudienceTurn;
        }

        /// <summary>
        /// [B3-demo-polish / F4] On the final song with SkipAudienceActionsAfterFinalSong,
        /// run the song-end Vibe conversion FIRST (so the just-finished song's
        /// SongHype reaches audience CurrentVibe), THEN resolve the gig outcome.
        /// Without this, AudienceTurnRoutine is bypassed entirely and the final
        /// song's Vibe is never applied — causing premature loss declarations
        /// even when the player would have convinced the audience.
        /// </summary>
        private IEnumerator RunFinalSongVibeThenEnd()
        {
            yield return WaitForFadePresentation();   // [ETEREA-1 / D7=B]
            if (_lastSongFeedback.HasValue)
            {
                Debug.Log($"{DebugTag} <color=lime>[F4] Running final-song Vibe " +
                          $"conversion before gig outcome resolution.</color>");
                yield return RunSongVibeResolution(_lastSongFeedback.Value);
                _lastSongFeedback = null;
            }
            else
            {
                Debug.LogWarning($"{DebugTag} [F4] No _lastSongFeedback at " +
                                 $"final-song outcome resolution — Vibe conversion skipped.");
            }

            ResolveGigOutcomeAndEnd();
        }

        /// <summary>[ETEREA-1 / D7=B] Ethereal cards that faded at song end are shown leaving
        /// (and fire their fade effects) before the song's Vibe and the audience turn. Capped at
        /// 10 s so a broken presentation can never stall the gig.</summary>
        private IEnumerator WaitForFadePresentation()
        {
            var dm = DeckManager.Instance;
            float waited = 0f;
            while (dm != null && dm.IsFadePresenting && waited < 10f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            if (waited >= 10f)
                Debug.LogWarning($"{DebugTag} [ETEREA] La presentación de cartas desvanecidas pasó de 10 s: sigue el turno.");
        }

        private IEnumerator AudienceTurnRoutine()
        {
            // [S4 D-TUT-4] Cooperative suspend: hold the audience turn while a tutorial
            // modal is on screen. Animations/MIDI keep running (no timeScale freeze);
            // only this turn boundary waits.
            yield return new WaitUntil(() => !TutorialModalGate.IsActive);
            yield return WaitForFadePresentation();   // [ETEREA-1 / D7=B]

            var waitDelay = new WaitForSeconds(
                presentation != null ? presentation.PerAudienceActionDelay : 1f);

            if (_lastSongFeedback.HasValue)
            {
                yield return RunSongVibeResolution(_lastSongFeedback.Value);
                _lastSongFeedback = null;

                // [TUT-REDESIGN-B / D-TUTB-7=C] Victoria anticipada. Hasta ahora la
                // condición de victoria SÓLO se evaluaba al agotarse el presupuesto de
                // canciones: convencer a todo el público en la canción 1 no terminaba
                // la gig, se seguía tocando. Con el techo alto de C eso sería una gig
                // que no acaba. El chequeo va aquí, justo después de aplicar el Vibe de
                // fin de canción y ANTES de que el público actúe: si ya están todos
                // convencidos, no tiene sentido que reaccionen a una canción que ya los
                // convenció. Reutiliza ResolveGigOutcomeAndEnd, que recalcula el
                // resultado, publica GigOutcomeEvent y llama a WinGig.
                if (AllAudienceConvinced())
                {
                    Debug.Log($"{DebugTag} [D-TUTB-7] Todo el público convencido tras la " +
                              $"canción {GameManager.PersistentGameplayData.CurrentSongIndex} " +
                              $"de {_requiredSongCount} — victoria anticipada.");
                    ResolveGigOutcomeAndEnd();
                    yield break;
                }

                // [B2.5 / D-8] Numeric + UI + beat intensity reset runs AFTER
                // RunSongVibeResolution has read SongHype01 to compute deltas.
                // The DeactivateAllSFX inside ResetSongHype is idempotent —
                // venue SFX were already cleared at audio-end via
                // OnCompositionSongFinished. The cycle is:
                //   Audio end → DeactivateAllSFX (D-5 intent: lights off now)
                //   AudienceTurn entry → RunSongVibeResolution (reads SongHype)
                //   AudienceTurn entry → ResetSongHype (zero everything else)
                //   AudienceTurn entry → ClearSongHype (UI hide)
                ResetSongHype();

                if (UIManager != null && UIManager.GigCanvas != null)
                {
                    UIManager.GigCanvas.ClearSongHype();
                }

                // [S5a] Hide the per-enemy telegraph too (the C1 readout hides with
                // songHypeRoot via ClearSongHype). Payout already consumed pendingVibe.
                HideVibeProjection();
            }

            // M4.3 (Earworm): apply per-stack Vibe gain to audience members holding Earworm,
            // BEFORE the AudienceTurnStart tick decays the stacks. Order matters here:
            // read stacks → apply Vibe → decay (handled by the existing Tick call below).
            // IsBlocked audiences are skipped per Design_Audience_Status_v1 §3.8 (consistent
            // with ComputeSongVibeDeltas). Convinced audiences tick harmlessly — AddVibe
            // [S5e] clamps at 0 and CheckConvincedThreshold guards re-firing.
            //
            // [B2.5 / #1] Staggered: a yield return waitDelay fires after each holder is
            // processed, so floating texts pace on the same cadence as audience actions
            // instead of piling up in one frame at the top of AudienceTurnRoutine.
            // The deferral hypothesis from B2 closure ("real Earworm tick lives elsewhere
            // in StatusEffectSO") was incorrect on inspection: StatusEffectContainer.Tick
            // only decays stacks; the only Earworm vibe-gain site is this block. The fix
            // was visual pacing, not relocation. See B2.5 D-B2.5-1 = A.
            foreach (var a in CurrentAudienceCharacterList)
            {
                // [TUT-R2b] Pausa cooperativa por-holder: si un diálogo saltó a
                // mitad del turno, no seguir aplicando Earworm por detrás.
                yield return new WaitUntil(() => !TutorialModalGate.IsActive);

                if (a == null || a.Stats == null || a.Statuses == null) continue;
                if (a.IsBlocked) continue;

                if (!a.Statuses.TryGet(CharacterStatusId.DamageOverTime, out var inst)) continue;
                if (inst == null || inst.Stacks <= 0 || inst.Definition == null) continue;

                // Disambiguate from any future DamageOverTime variant on audience.
                if (!string.Equals(inst.Definition.StatusKey, "earworm",
                        System.StringComparison.OrdinalIgnoreCase))
                    continue;

                int beforeVibe = a.Stats.CurrentVibe;
                // [B3] Route through ApplyIncomingVibe canonical path. Indifference
                // (NegateIncomingPositive stacks > 0) blocks the Vibe gain entirely;
                // Earworm stack decay still happens via the container Tick call below
                // (independent of Vibe application — matches IsBlocked precedent per
                // Design_Audience_Status_v1 §3.8).
                int appliedEarworm = a.Stats.ApplyIncomingVibe(a.Statuses, inst.Stacks);
                int afterVibe = a.Stats.CurrentVibe;


                // [TUT-REDESIGN-B] Semantic tick for consumers (tutorial
                // tut_earworm_tick). Stacks read BEFORE the container decay below.
                SensoryEventBus.Instance?.Publish(
                    new EarwormTickEvent(a, appliedEarworm, inst.Stacks));

                // [B2 / #3] Multiplier-with-icon floating text. Magenta tint
                // distinguishes Earworm-sourced Vibe gain from card-sourced
                // Vibe (cyan) and Flow-amplified Vibe (cyan with ×mult).
                // [B3] Branch on applied: blocked → grey INDIFFERENT (EARWORM).
                if (FxManager.Instance != null && a.TextSpawnRoot != null)
                {
                    if (appliedEarworm > 0)
                    {
                        FxManager.Instance.SpawnFloatingText(
                            a.TextSpawnRoot,
                            $"-{appliedEarworm} VIBE (EARWORM)", // [S5e] damage-number convention
                            new Vector2(-0.4f, 1.0f),
                            new Color(0.85f, 0.35f, 1.0f));
                    }
                    else
                    {
                        FxManager.Instance.SpawnFloatingText(
                            a.TextSpawnRoot,
                            "INDIFFERENT (EARWORM)",
                            new Vector2(-0.4f, 1.0f),
                            new Color(0.6f, 0.6f, 0.6f));
                    }
                }

                Debug.Log(
                    $"<color=lime>[Earworm] {a.CharacterId} stacks={inst.Stacks} " +
                    $"→ intended=+{inst.Stacks} applied=+{appliedEarworm} " +
                    $"(Vibe: {beforeVibe}→{afterVibe})</color>");

                // [B2.5 / #1] Pace per holder. Only yields when an Earworm holder was
                // actually processed (continues above skip without delay), so non-holder
                // audiences don't add latency to the turn.
                yield return waitDelay;
            }

            // Decision B: tick audience statuses at AudienceTurn start
            foreach (var a in CurrentAudienceCharacterList)
            {
                a?.Statuses?.Tick(TickTiming.AudienceTurnStart);
            }

            // Decision E: Feedback DoT — applies to musicians only (audience Stress not yet implemented)
            foreach (var m in CurrentMusicianCharacterList)
            {
                if (m?.Statuses == null) continue;
                int feedbackStacks = m.Statuses.GetStacks(CharacterStatusId.DamageOverTime);
                if (feedbackStacks > 0)
                    m.Stats?.ApplyIncomingStressWithComposure(m.Statuses, feedbackStacks);
            }

            // Snapshot so actions can reorder/destroy without breaking enumeration
            var turnOrder =
                new List<AudienceCharacterBase>(CurrentAudienceCharacterList);

            foreach (var currentCharacter in turnOrder)
            {
                // [TUT-R2b] Pausa cooperativa por-personaje: cada habilidad del
                // público espera a que el jugador cierre el diálogo en pantalla.
                yield return new WaitUntil(() => !TutorialModalGate.IsActive);

                if (currentCharacter == null)
                    continue; // might have been destroyed

                if (!currentCharacter.gameObject.activeInHierarchy)
                    continue; // or deactivated

                if (currentCharacter.AudienceStats.IsConvinced)
                    continue; // already convinced

                yield return currentCharacter.StartCoroutine(
                    nameof(AudienceCharacterSimple.AbilityRoutine));

                yield return waitDelay;
            }

            CurrentAudienceCharacterList.Sort((a, b) =>
                a.ColumnIndex.CompareTo(b.ColumnIndex));

            if (CurrentGigPhase != GigPhase.EndGig)
            {
                CurrentGigPhase = GigPhase.PlayerTurn;
            }
        }

        /// <summary>
        /// [TUT-REDESIGN-B / D-TUTB-3=A] Loss entry for paths that do NOT go
        /// through ResolveGigOutcomeAndEnd (today: Cohesion collapse from
        /// MusicianBase.OnBreakdown). Publishes GigOutcomeEvent with the cause,
        /// then runs the ordinary LoseGig(). The parameterless LoseGig() stays
        /// silent on the bus on purpose: Dev/Debug menus use it and D-S4-SRC=A
        /// keeps those out of tutorial and telemetry.
        /// </summary>
        public void LoseGig(GigLossCause cause)
        {
            bool suppressed = false;
#if ALWTTT_DEV
            suppressed = DevModeController.InfiniteTurnsEnabled;
#endif
            BalanceTrace.EndGig(false, cause.ToString());   // [BAL-1]
            if (!suppressed)
                SensoryEventBus.Instance?.Publish(new GigOutcomeEvent(false, cause));
            LoseGig();
        }

        public void LoseGig()
        {
#if ALWTTT_DEV
            if (DevModeController.InfiniteTurnsEnabled)
            {
                Debug.Log($"{DebugTag} <color=lime>[DevMode] LoseGig suppressed (infinite turns).</color>");
                return;
            }
#endif
            // [COH-1] A second breakdown after the collapse (or a song ending
            // behind the open panel) must not reopen or rewire it.
            if (_lossShown)
            {
                Debug.Log($"{DebugTag} [COH-1] LoseGig ignored: loss panel already open.");
                return;
            }
            _lossShown = true;

            var pd = GameManager.PersistentGameplayData;

            StopSongTail(fade: true, why: "lose");  // [SONG-TAIL-1]
            if (CurrentGigPhase != GigPhase.EndGig)
                CurrentGigPhase = GigPhase.EndGig;  // [COH-1] no card plays behind the panel

            var encounter = pd.CurrentEncounter ?? CurrentGigEncounter; // CurrentGigEncounter = your runtime one
            int penalty = encounter != null ? encounter.CohesionPenaltyOnLoss : 0;

            // [COH-1 / D-DIAG-1=A, D1, D4] Cohesion 0 is the only defeat. In a
            // map run (the demo) the panel has one button: "Continuar" → map,
            // or "Fin de la gira" → Game Over (collapse, Queen lost, penalty
            // down to 0). Outside a map run (GigSetup) Retry/Exit stay for testing.
            bool mapRun = IsMapRun;
            var outcome = GigLossOutcome.Resolve(
                pd.BandCohesion, penalty, mapRun, pd.IsFinalEncounter);

            Debug.Log($"{DebugTag} [COH-1] LoseGig | MapRun={mapRun} | " +
                      $"Final={pd.IsFinalEncounter} | Cohesion {outcome.CohesionBefore} → " +
                      $"{outcome.CohesionAfter} | RunOver={outcome.RunOver}");

            UIManager.GigCanvas.OnLossConfirm = () => ReturnToMap(false);

            if (mapRun)
            {
                UIManager.GigCanvas.OnLossRetry = null;
                if (outcome.RunOver)
                {
                    int cohesionAfter = outcome.CohesionAfter;
                    UIManager.GigCanvas.OnLossExit = () => GoToGameOver(cohesionAfter);
                }
                else
                {
                    UIManager.GigCanvas.OnLossExit = () => ReturnToMap(false);
                }
            }
            else
            {
                // [B3-demo-polish / D-UX2] Wire Retry/Exit buttons on loss panel.
                UIManager.GigCanvas.OnLossRetry = HandleRetry;
                UIManager.GigCanvas.OnLossExit = HandleExit;
            }

            UIManager.GigCanvas.ConfigureLossButtons(mapRun, outcome.ButtonLabel);
            UIManager.GigCanvas.ShowLoss(title: outcome.Title, body: outcome.Body);

            foreach (var m in _spawned)
                if (m != null) m.UnbindFromGigContext();
        }

        /// <summary>
        /// [COH-1] True when the gig was launched from the demo map: the
        /// loss/win panels then drop Retry (D-COH-1; D4 = decided by the return
        /// destination, no extra flag). GigSetup launches return to GigSetup
        /// and keep Retry.
        /// </summary>
        private static bool IsMapRun
        {
            get
            {
                var ctx = GigRunContext.Instance;
                // [S5] Ship hub runs are map runs too (launched from the map,
                // return to the ship): anything but GigSetup drops Retry.
                return ctx != null && ctx.HasActiveRun && ctx.Current != null
                    && ctx.Current.returnDestination != GigRunContext.GigReturnDestination.GigSetup;
            }
        }

        /// <summary>
        /// [COH-1 / D-DIAG-1=A] End of the run from inside the gig. Stores the
        /// final cohesion (the Game Over canvas reads PD) and clears the run
        /// pointers like ReturnToMap. The Game Over scene goes back to the menu
        /// through SceneChanger.OpenMainMenuScene, which rebuilds PD.
        /// </summary>
        private void GoToGameOver(int cohesionAfter)
        {
            if (_returningToMap)
            {
                Debug.LogWarning($"{DebugTag} GoToGameOver called after leaving the gig. Ignoring.");
                return;
            }
            _returningToMap = true;

            var pd = GameManager.PersistentGameplayData;
            pd.BandCohesion = Mathf.Max(0, cohesionAfter);
            pd.CurrentEncounter = null;
            var ctx = GigRunContext.Instance;
            if (ctx != null) ctx.Clear();

            Debug.Log($"{DebugTag} [COH-1] Game Over | Cohesion={pd.BandCohesion} | " +
                      $"GigsWon={pd.GigsWon} | Fans={pd.Fans}");

            if (sceneChanger != null) sceneChanger.OpenGameOverScene();
            else SceneManager.LoadScene("Game Over");
        }


        private void WinGig()
        {
#if ALWTTT_DEV
            if (DevModeController.InfiniteTurnsEnabled)
            {
                Debug.Log($"{DebugTag} <color=lime>[DevMode] WinGig suppressed (infinite turns).</color>");
                return;
            }
#endif
            if (CurrentGigPhase == GigPhase.EndGig) return;
            StopSongTail(fade: true, why: "win");   // [SONG-TAIL-1] incl. early win (D-TUTB-7)
            CurrentGigPhase = GigPhase.EndGig;

            // Keep current stress
            foreach (var musicianBase in CurrentMusicianCharacterList)
            {
                GameManager.PersistentGameplayData.SetMusicianHealthData(
                    musicianBase.MusicianCharacterData.CharacterId,
                    musicianBase.MusicianStats.CurrentStress,
                    musicianBase.MusicianStats.MaxStress);
            }

            DeckManager.ClearPiles();

            if (GameManager.PersistentGameplayData.IsFinalEncounter)
            {
                // [S5h / D1=A] De-bypass of the A6 WinPanel-only hack: the final
                // encounter now runs Win → RewardCanvas → WinPanel. Retry/Exit wiring
                // moves into OnRewardFinished so the terminal panel appears after the
                // reward step. Grants live in PD (DontDestroyOnLoad): Retry (scene
                // reload, no ApplyRunConfig) carries them; a fresh launch rebuilds
                // starters and resets SFX unlocks (D7).
                UIManager.GigCanvas.gameObject.SetActive(false);

                UIManager.RewardCanvas.gameObject.SetActive(true);
                UIManager.RewardCanvas.PrepareCanvas();
                UIManager.RewardCanvas.OnRewardFinished = () =>
                {
                    // [S11 / D5=B] Map run: back to the map, which shows Asteroide City
                    // pollinated, with its own «Volver al menú». Other runs keep the WinPanel.
                    if (IsMapRun && sceneChanger != null)
                    {
                        GameManager.PersistentGameplayData.MapTourWon = true;
                        Debug.Log("[S11] Reina vencida en la gira → mapa polinizado.");
                        sceneChanger.OpenMapScene();
                        return;
                    }
                    UIManager.GigCanvas.gameObject.SetActive(true);
                    // [COH-1 / D2] Map run: no Retry after the Queen; Exit
                    // reads "Volver al menú" (HandleExit → menu, where Start
                    // begins a fresh run).
                    bool mapRun = IsMapRun;
                    UIManager.GigCanvas.OnWinRetry = mapRun ? null : (System.Action)HandleRetry;
                    UIManager.GigCanvas.OnWinExit = HandleExit;
                    UIManager.GigCanvas.ConfigureWinButtons(mapRun, "Volver al menú");
                    UIManager.GigCanvas.WinPanel.SetActive(true);
                };

                UIManager.RewardCanvas.BuildReward(RewardType.Card);
                UIManager.RewardCanvas.BuildReward(RewardType.Sfx);   // [S5h / #6b-lite]
                UIManager.RewardCanvas.FinishIfEmpty();

                // [S5h] Sensory + tutorial hook — only if the screen actually opened.
                if (UIManager.RewardCanvas.gameObject.activeSelf)
                    SensoryEventBus.Instance?.Publish(new RewardChoiceOpenedEvent());
            }
            else
            {
                foreach (var musicianBase in CurrentMusicianCharacterList)
                {
                    musicianBase.MusicianStats.ClearAllStatus();
                }

                GameManager.PersistentGameplayData.CurrentEncounterId++;
                UIManager.GigCanvas.gameObject.SetActive(false);

                UIManager.RewardCanvas.gameObject.SetActive(true);
                UIManager.RewardCanvas.PrepareCanvas();
                UIManager.RewardCanvas.OnRewardFinished = () => ReturnToMap(true);

                UIManager.RewardCanvas.BuildReward(RewardType.Card);
                UIManager.RewardCanvas.BuildReward(RewardType.Sfx);
                UIManager.RewardCanvas.FinishIfEmpty();

                if (UIManager.RewardCanvas.gameObject.activeSelf)
                    SensoryEventBus.Instance?.Publish(new RewardChoiceOpenedEvent());
            }

            // Musicians unsubscribe to gig events
            foreach (var m in _spawned)
            {
                if (m != null) m.UnbindFromGigContext();
            }

            GameManager.PersistentGameplayData.GigsWon++;
        }

        // [B3-demo-polish / D-UX2] Routed from GigCanvas.OnWinRetry / OnLossRetry.
        // Full scene reload. GigRunContext + PersistentGameplayData are
        // DontDestroyOnLoad so the same encounter config replays from scratch.
        // [F5] PD.CurrentSongIndex MUST be reset before reload — PD persists
        // across scene reload, and if CurrentSongIndex carries over from the
        // just-finished gig, the next gig instantly registers as IsGigComplete
        // on player turn entry (line 777-803), triggering an auto-loss before
        // the player can play a card. Resetting CurrentSongIndex=0 puts the
        // gig back to "fresh start" state. Other PD fields (Fans, BandCohesion,
        // GigsWon) intentionally NOT reset — Retry preserves earned progress.
        // IsFinalEncounter stays true (set by GigSetupController A6 patch).
        private void HandleRetry()
        {
            var pd = GameManager.PersistentGameplayData;
            int previousSongIndex = pd != null ? pd.CurrentSongIndex : -1;

            if (pd != null)
            {
                pd.CurrentSongIndex = 0;
                // [S10] The menu's tutorial starts over: without this every dialog counted as
                // already seen, so no forced hand and no dialogs (playtest 26-nov: empty hand).
                if (pd.TutorialRun)
                {
                    pd.ClearFiredTutorials();
                    Debug.Log("[S10][TUT] Reintentar: el tutorial empieza de nuevo (diálogos vistos borrados)");
                }
            }

            Debug.Log($"{DebugTag} [B3-demo-polish / F5] HandleRetry → " +
                      $"PD.CurrentSongIndex reset {previousSongIndex} → 0, " +
                      $"IsFinalEncounter={pd?.IsFinalEncounter ?? false}. " +
                      $"Reloading current scene.");

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // [B3-demo-polish / D-UX2] Routed from GigCanvas.OnWinExit / OnLossExit.
        // Returns to the main menu / gig setup scene.
        private void HandleExit()
        {
            Debug.Log($"{DebugTag} [B3-demo-polish] HandleExit → returning to main menu.");
            UIManager.ChangeScene(0); // TODO Use reference id
        }

        public void RecalculateAudienceObstructions()
        {
            // Clear all
            foreach (var c in CurrentAudienceCharacterList)
            {
                c.IsBlocked = false;
            }

            for (int i = 0; i < CurrentAudienceCharacterList.Count; i++)
            {
                var member = CurrentAudienceCharacterList[i];
                if (member.IsTall && !member.Stats.IsConvinced)
                {
                    // Block all non-tall audience members behind tall one
                    for (int j = i + 1; j < CurrentAudienceCharacterList.Count; j++)
                    {
                        var otherMember = CurrentAudienceCharacterList[j];
                        if (!otherMember.IsTall)
                        {
                            otherMember.IsBlocked = true;
                        }
                    }

                    break;
                }
            }
        }

        private void ReturnToMap(bool won)
        {
            if (_returningToMap)
            {
                Debug.LogWarning($"{DebugTag} ReturnToMap called more than once. Ignoring.");
                return;
            }
            _returningToMap = true;

            var pd = GameManager.PersistentGameplayData;

            // Decide where to return BEFORE clearing context
            var returnDest = GigRunContext.GigReturnDestination.Map;

            var ctx = GigRunContext.Instance;

            Debug.Log(
                $"[GigManager] ReturnToMap | " +
                $"ctxNull={ctx == null} | " +
                $"ctxId={(ctx != null ? ctx.GetInstanceID() : -1)} | " +
                $"HasActiveRun={(ctx != null && ctx.HasActiveRun)} | " +
                $"CurrentNull={(ctx != null ? ctx.Current == null : true)} | " +
                $"ReturnDest={(ctx != null && ctx.Current != null ? ctx.Current.returnDestination.ToString() : "N/A")}"
            );

            if (ctx != null && ctx.HasActiveRun && ctx.Current != null)
            {
                returnDest = ctx.Current.returnDestination;
            }

            // If we're in the real map flow, mark the node completed
            var state = pd.CurrentSectorMapState;
            if (state != null)
            {
                var node = state.GetNode(state.CurrentNodeId);
                if (node != null && node.Type == Enums.NodeType.Gig)
                    node.Completed = true;
            }

            // Use whichever encounter we actually have
            var encounter = pd.CurrentEncounter ?? CurrentGigEncounter;

            if (encounter != null)
            {
                if (won)
                {
                    pd.Fans += encounter.FansOnWin;
                }
                else
                {
                    pd.BandCohesion = Mathf.Max(0, pd.BandCohesion - encounter.CohesionPenaltyOnLoss);
                }
            }
            else
            {
                Debug.LogWarning($"{DebugTag} ReturnToMap: Encounter is null, skipping fans/cohesion adjustments.");
            }

            // Clear pointers
            pd.CurrentEncounter = null;
            if (ctx != null) ctx.Clear();

            // Route back
            if (sceneChanger != null)
            {
                Debug.Log($"[S5] Gig → {returnDest} | won={won} | Cohesion={pd.BandCohesion} | " +
                          $"Fans={pd.Fans} | NextNode={pd.LinearMapNextNode}");
                if (returnDest == GigRunContext.GigReturnDestination.GigSetup) sceneChanger.OpenGigSetupScene();
                else if (returnDest == GigRunContext.GigReturnDestination.Ship) sceneChanger.OpenShipScene();
                else sceneChanger.OpenMapScene();
            }
            else
            {
                Debug.LogError($"{DebugTag} ReturnToMap: SceneChanger missing; loading by name.");
                SceneManager.LoadScene(returnDest == GigRunContext.GigReturnDestination.GigSetup ? "GigSetup" : "Map");
            }
        }



        private void SetHandVisible(bool visible)
        {
            if (gigHand != null)
            {
                gigHand.gameObject.SetActive(visible);
                if (visible) gigHand.EnableDragging();
                else gigHand.DisableDragging();
            }
        }

        private void RebindDeckToGigHand()
        {
            if (DeckManager.Instance != null && gigHand != null)
            {
                DeckManager.Instance.SetHandController(gigHand);
                // Same resolver pattern as ShipInteriorManager
                gigHand.SetTargetResolver(ResolveMusicianByType);
            }
        }

        /// <summary>
        /// [S5b / Item 4 / D-S5b-ICON-RESOLVER=A] Owner icon for a card's fixed-performer
        /// type, resolved from the *current band*. Returns null for None / AnyMusician /
        /// any type not present in this gig's band -> the caller shows the no-icon fallback.
        /// In-gig only; outside a gig (no band) this returns null by design. The
        /// registry-backed variant that would also cover the inventory is the
        /// D-S5b-ICON-RESOLVER=B follow-up.
        /// </summary>
        public Sprite TryGetMusicianIcon(MusicianCharacterType type)
        {
            var mus = ResolveMusicianByType(type);
            return mus != null ? mus.MusicianCharacterData?.CharacterIcon : null;
        }

        #region [HUD-COMP-1] Composition-strip seams

        public bool TryGetLoopProgressForUI(
            out int current, out int total, out bool finalLoopLocks)
        {
            current = 0; total = 0; finalLoopLocks = false;
            return _session != null
                && _session.TryGetLoopProgressForUI(out current, out total, out finalLoopLocks);
        }

        public bool TryGetRenderedTonalityForUI(
            int partIndex, out Tonality tonality, out string rootLabel)
        {
            tonality = default; rootLabel = null;
            return _session != null
                && _session.TryGetRenderedTonality(partIndex, out tonality, out rootLabel);
        }

        public bool TryGetResolvedInstrumentNameForUI(
            int partIndex, string musicianId, TrackRole role, out string instrumentName)
        {
            instrumentName = null;
            return _session != null
                && _session.TryGetResolvedInstrumentName(
                       partIndex, musicianId, role, out instrumentName);
        }

        /// <summary>
        /// Icon + display name for a musician by CharacterId. The existing
        /// TryGetMusicianIcon keys on MusicianCharacterType (what card faces
        /// have); the strip keys on the string CharacterId (what TrackEntry
        /// has). Same in-gig-only scope and the same null-means-no-icon rule
        /// as D-S5b-ICON-RESOLVER=A.
        /// </summary>
        public bool TryGetMusicianDisplayById(
            string musicianId, out Sprite icon, out string displayName)
        {
            icon = null; displayName = musicianId;
            if (string.IsNullOrEmpty(musicianId) || CurrentMusicianCharacterList == null)
                return false;

            var mus = CurrentMusicianCharacterList.FirstOrDefault(m =>
                m?.MusicianCharacterData != null &&
                m.MusicianCharacterData.CharacterId == musicianId);
            if (mus == null) return false;

            icon = mus.MusicianCharacterData.CharacterIcon;
            var n = mus.MusicianCharacterData.CharacterName;
            if (!string.IsNullOrWhiteSpace(n)) displayName = n;
            return true;
        }

        #endregion

#if ALWTTT_DEV
        // [DEV-TEST-1] Test cards (GigDevSettingsSO.TestCards) to the hand at a
        // player-turn open: once per gig (GigStart) or every turn (EveryTurn).
        private bool _devTestCardsGivenThisGig;

        private void GiveDevTestCardsIfConfigured()
        {
            if (dev == null || DeckManager == null) return;
            var mode = dev.TestCardsGiveMode;
            if (mode == GigDevSettingsSO.TestCardsMode.Off) return;
            if (dev.TestCards == null || dev.TestCards.Count == 0)
            {
                Debug.LogWarning("<color=lime>[DEV-TEST-1]</color> Test cards mode is " +
                    $"{mode} but the list is empty (ALWTTT ▸ Dev ▸ Create Test Cards).");
                return;
            }
            if (mode == GigDevSettingsSO.TestCardsMode.GigStart && _devTestCardsGivenThisGig) return;
            _devTestCardsGivenThisGig = true;

            DeckManager.DevGiveTestCards(dev.TestCards, def =>
                def != null && (!def.RequiresFixedPerformer ||
                                ResolveMusicianByType(def.FixedPerformerType) != null));
        }

        // [DEV-HAND-1] Fixed deck from GigDevSettings' JSON (D21=B, D22=A).
        [System.Serializable]
        private class DevFixedDeckJson
        {
            public string name;
            public string[] cards;
        }

        private void ApplyDevFixedDeckIfConfigured()
        {
            const string Tag = "<color=lime>[DEV-HAND-1]</color>";
            if (dev == null || !dev.UseFixedDeck || DeckManager == null) return;

            DevFixedDeckJson parsed = null;
            try { parsed = JsonUtility.FromJson<DevFixedDeckJson>(dev.FixedDeckJson ?? ""); }
            catch (System.Exception e) { Debug.LogWarning($"{Tag} Fixed deck JSON does not parse: {e.Message}. Normal deck."); return; }
            if (parsed?.cards == null || parsed.cards.Length == 0)
            {
                Debug.LogWarning($"{Tag} Fixed deck is on but the JSON has no cards. Normal deck.");
                return;
            }

            // Source: every card of the game + the band's catalogs + the test cards.
            var pool = new List<CardDefinition>();
            void AddAll(IEnumerable<CardDefinition> src)
            {
                if (src == null) return;
                foreach (var c in src) if (c != null && !pool.Contains(c)) pool.Add(c);
            }
            AddAll(dev.TestCards);
            AddAll(GameManager?.GameplayData?.AllCardsList);
            var band = new List<CardDefinition>();
            GameManager?.PersistentGameplayData?.BuildBandCardCatalog(band);
            AddAll(band);

            var deck = new List<CardDefinition>();
            var skipped = new List<string>();
            foreach (var raw in parsed.cards)
            {
                var key = (raw ?? "").Trim();
                if (key.Length == 0) continue;
                var def = pool.FirstOrDefault(c => c.Id == key)
                       ?? pool.FirstOrDefault(c => string.Equals(c.DisplayName, key,
                              System.StringComparison.OrdinalIgnoreCase));
                if (def == null) { skipped.Add($"{key} (no such card)"); continue; }
                if (def.RequiresFixedPerformer && ResolveMusicianByType(def.FixedPerformerType) == null)
                { skipped.Add($"{key} ({def.FixedPerformerType} not in band)"); continue; }
                deck.Add(def);
            }

            if (deck.Count == 0)
            {
                Debug.LogWarning($"{Tag} Fixed deck '{parsed.name}': no usable card. Normal deck." +
                    (skipped.Count > 0 ? $" skipped=[{string.Join("; ", skipped)}]" : ""));
                return;
            }

            DeckManager.DevSetFixedDeck(deck);
            Debug.Log($"{Tag} Fixed deck '{parsed.name}' ({deck.Count}): " +
                      string.Join(" → ", deck.Select(c => c.DisplayName)) +
                      (skipped.Count > 0 ? $" | skipped=[{string.Join("; ", skipped)}]" : ""));
        }
#endif

        private MusicianBase ResolveMusicianByType(MusicianCharacterType t)
        {
            if (t == MusicianCharacterType.None || CurrentMusicianCharacterList == null)
                return null;

            return CurrentMusicianCharacterList.FirstOrDefault(m =>
                m?.MusicianCharacterData != null &&
                m.MusicianCharacterData.CharacterType == t);
        }

        public bool TryPlayCompositionCard(
            CardBase card, MusicianBase target, CardDropZone zone)
        {
            if (_session == null)
            {
                Log("No active CompositionSession; cannot play composition card.");
                return false;
            }

            // [ECON-1 / D-ECON-3=A] Budget payer = resolved target, falling
            // back to SelectedMusician — same attribution chain HandController
            // already applies (fixed → hover → SelectedMusician), so in
            // practice `target` is non-null and this fallback is defensive.
            var payer = target != null ? target : SelectedMusician;

            // [ECON-1 / T5] Gate BEFORE the one-shot animation so a denied
            // play neither animates nor reaches the session.
            if (!CanConsumePlay(payer, isComposition: true))
            {
                ReportPlayDenied(PlayDenyReason.EconBudget, "No plays left this loop.",
                    card != null ? card.CardDefinition : null, payer);

                Log($"[ECON-1] Composition play denied — " +
                    $"{(payer != null ? payer.CharacterName : "?")} has no " +
                    "composition plays left this period.");
                return false;
            }

            // [CARD-UX-1 / D2=A] Final-loop lock — presentation-avoidance mirror.
            // Single authority is CompositionSession.IsFinalLoopRunning (the session
            // gate below also denies); this early-out only prevents the one-shot
            // animation from playing on a denied play (same pattern as ECON-1 T5).
            bool isFinisherPlay = card != null && card.CardDefinition != null
                && card.CardDefinition.IsFinisher;                       // [ECON-2]
            if (_session != null && _session.IsCompositionLocked && !isFinisherPlay)
            {
                ReportPlayDenied(PlayDenyReason.FinalLoopLock,
                    "Final loop — this change wouldn't be heard.",
                    card != null ? card.CardDefinition : null, payer);

                Log("[CARD-UX-1] Composition play denied — final-loop lock.");
                return false;
            }

            // [R5-d / D-R5-26=A] Resource cost. CHECKED here — before the
            // one-shot animation, like every other denial on this path — and
            // SPENT below alongside the ECON-1 budget, so a composition card
            // burns nothing until the session accepts the drop.
            var cardDef = card != null ? card.CardDefinition : null;
            if (cardDef != null && cardDef.HasResourceCost &&
                !CanPayResourceCost(cardDef, payer))
            {
                ReportPlayDenied(PlayDenyReason.ResourceCost,
                    "Not enough resources for this card.", cardDef, payer);

                Log($"[R5-d] Composition play denied — "
                    + $"{(payer != null ? payer.CharacterName : "?")} cannot pay "
                    + $"{cardDef.ResourceCostAmount} '{cardDef.ResourceCostStatusKey}'.");
                return false;
            }

            // One-shot composition card animation
            if (target != null && card != null && card.CardDefinition != null)
            {
                target.PlayCardOneShotAnimation(card.CardDefinition);


                // [WINK-1 D-WINK-1=A] Same commit beat as the action path
                // (HandController). Fires even if the session then rejects the
                // drop — mirrors the one-shot animation's existing timing.
                SensoryEventBus.Instance?.Publish(
                    new CardPerformedEvent(target, card.CardDefinition));
            }

            bool played = _session?.TryPlayCompositionCard(card, target, zone) ?? false;

            // [LEGIB-1a] The card is now a track: drop the card preview and
            // re-forecast at rest. The resting Z (which now includes the card) becomes
            // the promise the loop-end CHECK compares against. HandController sets the
            // next hovered card on its next frame.
            if (played)
            {
                _previewDef = null;
                _previewTarget = null;
                _previewShownDef = null;
                ApplyCardPreview();
            }

            // [ECON-1 / T5] Consume ONLY on session-accepted plays — budget
            // must not burn on invalid drops, full parts, or the session's own
            // inspiration denial (batch constraint: burn on success only).
            if (played)
            {
                TryConsumePlay(payer, isComposition: true);

                // [ECON-2] Regla «efectos al jugar»: el Finisher dispara sus efectos ya.
                // Con la regla por defecto esperan al loop final (OnCompositionLoopStarted).
                if (isFinisherPlay &&
                    !InspirationRules.Active.finisherEffectsAtFinalLoopStart)
                    RunFinisherEffects(cardDef, payer, "al jugar");

                // [R5-d] Success-only, exactly like the budget above. Order vs
                // the Voltage generation inside TryConsumePlay is NET-NEUTRAL:
                // both the +1 grant and the -N spend happen either way.
                TryPayResourceCost(cardDef, payer);
            }

            return played;
        }

        private void StartCompositionSession()
        {
            if (_session != null)
            {
                _session.LoopFinished -= OnCompositionLoopFinished;
                _session.LoopStarted -= OnCompositionLoopStarted;   // [LEGIB-1a]
                _session.PartFinished -= OnCompositionPartFinished;
                _session.SongFinished -= OnCompositionSongFinished;
                _session.End();
            }

            // Full reset before a new song
            ResetSongHype();
            ResetSongScopedStatuses();

            _session = new CompositionSession();
            _session.LoopFinished += OnCompositionLoopFinished;
            _session.LoopStarted += OnCompositionLoopStarted;       // [LEGIB-1a]
            _session.PartFinished += OnCompositionPartFinished;
            _session.SongFinished += OnCompositionSongFinished;

            var ctx = new GigContext(this);
#if ALWTTT_DEV
            // [MGP-REPRO-1] Asset-level seed pin (survives Play mode); the F12 field wins.
            CompositionSession.DevAssetPinnedSongSeed =
                (dev != null && dev.UsePinnedSongSeed) ? dev.PinnedSongSeed : (int?)null;
#endif
            _session.Begin(ctx, flow != null ? flow.JamRules : new JamRules(),
                midiGenPlayConfig, _rng);

            // starting hype before the first loop finishes
            // IDEAS
            // PersistentGameplayData.Fans (more fans → higher baseline hype).
            // Venue type / difficulty (small club vs arena).
            // [S3 D-S3-7=A] Seed the per-song baseline silently — must NOT fire
            // stage crossings or the SFX->Vibe bonus during prep (between songs).
            float startHype = meters != null ? meters.StartingSongHype : 0f;
            // [BAL-1] F5 ▸ Balance ▸ Hype al empezar cada canción.
            float assetStartHype = startHype;
            startHype = Mathf.Max(0f, DevTuning.Float(DevTuning.Keys.HypeStart, startHype));
            int startBigNum = Mathf.RoundToInt(Mathf.Clamp01(startHype / Mathf.Max(1f, meters != null ? meters.MaxSongHype : 100f))
                                               * (meters != null ? meters.MaxVibeFromSongHype : 0));
            Debug.Log($"{DevTuning.BalanceTag} Canción nueva: Hype inicial {startHype:0.#}" +
                      (Mathf.Approximately(startHype, assetStartHype) ? " (asset)" : $" (F5; asset {assetStartHype:0.#})") +
                      $" → Big Num de partida {startBigNum}.");
            BalanceTrace.BeginSong(GameManager.PersistentGameplayData.CurrentSongIndex, startHype, startBigNum,
                BalanceMembers());
            if (startHype > 0f)
                SeedSongHype(startHype);

            _isSongPlaying = false;
            _isBetweenSongs = true;
        }

        private void ResetSongHype()
        {
            _songHype = 0f;
            _songHypeStage = 0; // [B2 / #6] reset stage on song boundary
            _pendingSfxVibe = 0; // [S5a/T1] banked SFX is song-scoped; clear with the stage
            _s11VibePaid.Clear(); // [S11 / D23=A] installments are song-scoped too
            _s11LoopsDone = 0; _s11LoopsTotal = 0;   // [INDIF-1]
            UpdateAudienceBeatIntensity();
            OnSongHypeChanged01?.Invoke(SongHype01);

            // [B2.5 / #2] Clear any active venue SFX so the next song starts visually
            // fresh. Lights/smoke/fire only re-fire on the next AddSongHype crossing.
            if (backgroundContainer != null)
                backgroundContainer.DeactivateAllSFX();
        }

        private void OnCompositionLoopFinished(LoopFeedbackContext loopCtx)
        {
            // [KO-1] One loop less for every knocked-out musician.
            if (CurrentMusicianCharacterList != null)
                foreach (var koM in CurrentMusicianCharacterList) koM?.TickKoLoop();

            // [R5-c / D-R5-16=A] MUST run before TriggerAudienceMicroReactions:
            // that call is where ComputeHypeDelta runs and where the factor is
            // read (F-R5b-1). Unconditional call — the reset of the per-loop
            // factor lives inside, ahead of every early-return.
            TryTriggerOverload();

            TriggerAudienceMicroReactions(loopCtx);

            // [S5a/T8+T11] Loop-boundary refresh of the Vibe projection (runs before
            // the F-3 early-return below, so it is independent of per-loop draw config).
            S11TickStatusesAtLoopEnd(loopCtx);   // [S11 / D24] statuses that count loops
            S11PayLoopVibe(loopCtx);   // [S11 / D23=A] before the refresh, so the telegraph shows what is left
            RefreshVibeProjection("loop");

            // [S4 D-S4-BUS=B] beat 3 bridge of CompositionSession.LoopFinished.
            // Carries InspirationGainedThisLoop (track gain); fires before the F-3
            // early-return below so beat 3 is independent of per-loop draw/insp config.
            SensoryEventBus.Instance?.Publish(new LoopResolvedEvent(loopCtx));

            // [ECON-1] Seam C — each finished loop opens the next performance
            // period. Placed BEFORE the F-3 early-return below so the per-loop
            // refill is independent of draw/inspiration config (same rationale
            // as the bus publish above). Firing on the song's LAST loop is
            // inert: Seam A refills again at the next PlayerTurn.
            // [R5-d / D-R5-6=B] A bonus loop is MUSIC, not card tempo: it does
            // not open a new performance period. The suppression is surgical —
            // the bus publish above and the F-3 draw + per-loop inspiration
            // below still fire for this loop. Seam A refills at the next
            // PlayerTurn anyway, so nothing is lost permanently; what the
            // player does NOT get is an extra play window bought with Voltage.
            // [ECON-3 / D40] Con «cada Solo añade un loop» la canción sigue: sí hay jugadas nuevas.
            if (_session == null || !_session.LastFinishedLoopWasBonus || CompositionSession.SoloExtendsSong)
            {
                ResetAllTurnPlayBudgets("loop-boundary");
            }
            else if (UseVerboseLogs)
            {
                Debug.Log($"{DebugTag} [R5-d] Bonus loop boundary — ECON-1 refill "
                    + "SUPPRESSED (D-R5-6=B).");
            }

            // M4.6F-3: per-loop draw + per-loop inspiration consumption.
            // Hook lives here (host-owned subscriber) to respect the
            // CompositionSession deck-mutation invariant ([Obsolete] guards
            // on CompositionSession.PrepareDeck and ICompositionContext.Deck).
            int drawN = DevTuning.Int(DevTuning.Keys.DrawLoop, flow != null ? flow.DrawPerLoop : 0);   // [DEV-TUNING-1]
            var pd = GameManager != null ? GameManager.PersistentGameplayData : null;
            int inspN = pd != null ? pd.InspirationPerLoop : 0;

            // Skip silently when F-3 is fully disabled.
            if (drawN <= 0 && inspN <= 0) return;

            if (drawN > 0 && DeckManager.Instance != null)
            {
                // DeckManager.DrawCards clamps to MaxCardsOnHand internally.
                DeckManager.Instance.DrawRefill(drawN, "fin de loop");   // [S10]
            }

            int inspirationDelta = 0;
            if (inspN > 0 && _session != null)
                inspN = S11EatInspirationGain(inspN, "fin de loop");
            if (inspN > 0 && _session != null)
            {
                // Canonical path: AddCurrentInspiration clamps to MaxInspiration,
                // mirrors to pd.CurrentInspiration, returns the actual delta.
                inspirationDelta = _session.AddCurrentInspiration(inspN);
                // [ECON-2] Mismo pop que al jugar una composición.
                compositionUI?.PopInspirationGain(inspN, inspirationDelta);
            }

            if (dev != null && dev.UseLogs && dev.UseCompositionLogs)
            {
                int handAfter = DeckManager.Instance != null
                    ? DeckManager.Instance.HandPile.Count
                    : -1;
                int currentInsp = pd != null ? pd.CurrentInspiration : -1;
                Debug.Log($"{DebugTag} <color=cyan>[F-3]</color> LoopFinished hook: " +
                    $"drawRequested={drawN}, " +
                    $"inspirationDelta={inspirationDelta}, " +
                    $"hand={handAfter}, " +
                    $"inspiration={currentInsp}");
            }
        }

        private void OnCompositionPartFinished(PartFeedbackContext partCtx)
        {
            Log($"{DebugTag} [Gig] Part finished → {partCtx}", customColor: "orange");

            // Retrieve aggregated impressions for this part (if we have any)
            _audienceLoopImpressionsByPart
                .TryGetValue(partCtx.PartIndex, out var perAudience);

            // Build an enriched PartFeedbackContext that includes audience data
            var enriched = new PartFeedbackContext(
                partIndex: partCtx.PartIndex,
                partLabel: partCtx.PartLabel,
                loops: partCtx.Loops,
                audienceLoopImpressions: perAudience
            );

            // Keep it for song-level aggregation
            _gigPartsForCurrentSong.Add(enriched);

            // No need to keep raw per-loop impressions for this part anymore
            _audienceLoopImpressionsByPart.Remove(partCtx.PartIndex);

            // Notify gig-level listeners with the *enriched* context
            OnGigPartFeedbackReady?.Invoke(enriched);
        }

        /// <summary>
        /// Song finished, store data
        /// </summary>
        /// <param name="songCtx"></param>
        private void OnCompositionSongFinished(SongFeedbackContext songCtx)
        {
#if ALWTTT_DEV
            if (DevFastForwardSong)
            {
                DevFastForwardSong = false;
                Debug.Log($"{DevTuning.Tag} Canción saltada: {_devFastForwardLoopsCut} loops cortados → turno del público.");
            }
#endif
            Log($"{DebugTag} [Gig] Song finished → {songCtx}", customColor: "yellow");

            // Build an enriched SongFeedbackContext using the gig's part list
            var enrichedSong = new SongFeedbackContext(_gigPartsForCurrentSong.ToList());

            // Save for AudienceTurn
            _lastSongFeedback = enrichedSong;

            // Macro reaction – final SongHype +aggregated impressions → Vibe
            //ApplySongHypeToAudience(enrichedSong);

            // Notify gig-level listeners
            OnGigSongFeedbackReady?.Invoke(enrichedSong);

            // Clear per-song state for the next song
            _gigPartsForCurrentSong.Clear();
            _audienceLoopImpressionsByPart.Clear();

            // === END OF SONG: count it ===
            GameManager.PersistentGameplayData.CurrentSongIndex++;
            OnSongsLeftChanged?.Invoke(SongsLeft, _requiredSongCount);

            // === END OF SONG: discard hand between songs (if enabled) ===
            if (GameManager.PersistentGameplayData.DiscardHandBetweenTurns)
            {
                DeckManager.DiscardHand();
            }

            // [B2.5 / D-8] Surgical split of the original D-5 move. Only kill the
            // venue SFX here — preserves the lights-off-at-audio-end UX that D-5
            // was aiming for. The rest of ResetSongHype() (which zeroes _songHype
            // numeric, fires OnSongHypeChanged01, updates audience beat intensity)
            // CANNOT run here: RunSongVibeResolution reads SongHype01 downstream
            // to compute baseVibe for ComputeSongVibeDeltas. Resetting numeric
            // state before that read produced empty deltas (D-5 regression).
            // Full ResetSongHype() now runs in AudienceTurnRoutine AFTER
            // RunSongVibeResolution has consumed the value.
            if (backgroundContainer != null)
                backgroundContainer.DeactivateAllSFX();

            // [SONG-TAIL-1 / D-ST4=A] If the band keeps playing into the audience turn,
            // only the audience goes idle now; the band is reset when the tail stops
            // (StopSongTail) or, if the tail cannot start, in OnCompositionSessionEnded.
            _songTailPendingFromSongFinish = SongTailEnabledEffective;
            if (_songTailPendingFromSongFinish)
            {
                ResetStageToIdle(includeBand: false);
                return;
            }

            // Reset BPM/Animation
            ResetStageToIdle();
        }

        public bool CanPlayActionCard(CardDefinition card)
        {
            if (card == null) return false;
            if (!card.IsAction) return false;

            var actionPayload = card.ActionPayload;
            if (actionPayload == null) return false;

            // During performance we default to disabling action cards in the MVP.
            // [§5.3.5 demo unblock] When AllowActionCardsDuringPerformance is on,
            // ALL action cards are playable during performance — the original
            // Always-tag co-condition is dropped because per-loop-drawn action
            // cards in the starter deck aren't all tagged Always, and the demo
            // needs the broad path to keep DrawPerLoop draws useful. Flag-off
            // semantic unchanged (returns false). Always-specific precision
            // gating is deferred to a post-demo content batch if needed.
            if (_isSongPlaying)
            {
                bool allowDuringPerformance = flow != null && flow.AllowActionCardsDuringPerformance;
                return allowDuringPerformance;
            }

            // If the player already pressed Play, action cards are locked.
            if (!_actionWindowOpen)
                return false;

            if (_isBetweenSongs)
                return true; // (keep your existing logic)

            // No session / no gig context -> no action cards
            return false;
        }

        // ─── [ECON-1 / D-ECON-2=A] Per-turn play economy API ─────────────
        // Central gate used by HandController (Action path, T4) and
        // TryPlayCompositionCard (Composition path, T5). Orthogonal to the
        // Inspiration cost gate — never call in place of it.

        /// <summary>Non-consuming check. Null musician/stats → true
        /// (unattributable play; do not hard-block — logged by TryConsume).</summary>
        public bool CanConsumePlay(MusicianBase musician, bool isComposition)
        {
            if (musician == null || musician.Stats == null) return true;
            if (musician.IsKo) return false;   // [KO-1]
            return musician.Stats.CanConsumePlay(isComposition);
        }

        /// <summary>Consume one play of the given kind from the musician's
        /// budget. Returns false when exhausted. Null musician/stats → true
        /// with a warning (play proceeds un-budgeted rather than soft-locking).</summary>
        public bool TryConsumePlay(MusicianBase musician, bool isComposition)
        {
            if (musician == null || musician.Stats == null)
            {
                Debug.LogWarning($"{DebugTag} [ECON-1] TryConsumePlay with null " +
                    "musician/stats — play not budgeted.");
                return true;
            }

            if (musician.IsKo)   // [KO-1] the one enforcement point of both play paths
            {
                Debug.Log($"[KO-1] Jugada DENEGADA: {musician.CharacterName} está KO ({musician.KoLoopsLeft} loop(s)).");
                return false;
            }

            bool ok = musician.Stats.TryConsumePlay(isComposition);

            // [LOG-1] Split by outcome. A DENIED play is a functional event —
            // it explains why a card did nothing — and stays at the normal
            // level. A consumed play is bookkeeping and goes verbose.
            if (UseLogs && (!ok || UseVerboseLogs))
                Debug.Log($"{DebugTag} [ECON-1] {(ok ? "Consumed" : "DENIED")} " +
                    $"{(isComposition ? "Composition" : "Action")} play — " +
                    $"{musician.CharacterName} " +
                    $"(A:{musician.Stats.ActionPlaysRemaining}/{musician.Stats.MaxActionPlays} " +
                    $"C:{musician.Stats.CompositionPlaysRemaining}/{musician.Stats.MaxCompositionPlays})");

            // [R5-b / D-R5-5=A rider] Generation hangs off the CONSUMED branch,
            // not off the return value. The musician == null path returns true
            // WITHOUT consuming and exits above, so it never reaches here.
            if (ok)
                GrantVoltageOnConsumedPlay(musician);

            // [DEV-TUNING-1] «Una carta en total»: cualquier jugada agota las dos.
            if (ok && DevTuning.Int(DevTuning.Keys.PlaysMode, DevTuning.PlaysModeAsset) == DevTuning.PlaysModeOneTotal)
                musician.Stats.ExhaustTurnPlayBudget();

            return ok;
        }

        /// <summary>[DEV-TUNING-1] Jugadas por músico y periodo: las del asset (ECON-1),
        /// o sin límite si el ajuste F5 lo pide. «Una en total» usa las del asset y
        /// agota las dos al consumir (TryConsumePlay).</summary>
        private void GetEffectivePlayMaxima(out int maxAction, out int maxComposition)
        {
            maxAction = flow != null ? flow.DefaultActionPlaysPerTurn : 1;
            maxComposition = flow != null ? flow.DefaultCompositionPlaysPerTurn : 1;
            if (DevTuning.Int(DevTuning.Keys.PlaysMode, DevTuning.PlaysModeAsset) == DevTuning.PlaysModeUnlimited)
            {
                maxAction = DevTuning.UnlimitedPlays;
                maxComposition = DevTuning.UnlimitedPlays;
            }
        }

        // ─── [R5-b] Voltage generation ───────────────────────────────────
        // +1 Voltage per genuinely consumed play — action or composition, any
        // Inspiration cost including 0 (D-R5-10=A). Conito only, by musician
        // identity (D-R5-9=A); generalizing to an authorable marker is a
        // one-seam swap if a second generator ever exists.
        //
        // Structural exclusions (no extra guard needed, and this is WHY the
        // hook lives inside TryConsumePlay rather than at its call sites):
        //  - denied by budget       → ok == false
        //  - denied by timing/cost/target → never reaches TryConsumePlay
        //  - composition rejected by session → GigManager only calls
        //    TryConsumePlay when played == true
        //  - musician == null       → early-returns true before consuming
        //
        // Resolution is by StatusKey from the BEARER's catalogue (variant is
        // the authority); the primitive check is a defensive authoring-error
        // tripwire, not the guard of record.
        private const string VoltageStatusKey = "voltage";

        private void GrantVoltageOnConsumedPlay(MusicianBase musician)
        {
            // [D-R5-12=A] Null flow → generate (mirrors the SO's default ON).
            if (flow != null && !flow.GenerateVoltageOnConsumedPlay) return;

            if (musician.MusicianCharacterData == null ||
                musician.MusicianCharacterData.CharacterType != MusicianCharacterType.Conito)
                return;

            var catalogue = musician.StatusCatalogue;
            if (catalogue == null ||
                !catalogue.TryGetByKey(VoltageStatusKey, out var voltageSO))
            {
                Debug.LogWarning($"{DebugTag} [R5-b] Voltage SO not resolvable from " +
                    $"{musician.CharacterName}'s catalogue — generation skipped.");
                return;
            }

            if (voltageSO.EffectId != CharacterStatusId.ResourceCounter)
            {
                Debug.LogError($"{DebugTag} [R5-b] '{VoltageStatusKey}' resolves to " +
                    $"primitive {voltageSO.EffectId}, expected ResourceCounter. " +
                    "Generation skipped — fix the StatusEffectSO.");
                return;
            }

            musician.Statuses.Apply(voltageSO, 1);

            if (UseLogs && UseVerboseLogs)
                Debug.Log($"{DebugTag} [R5-b] +1 Voltage → {musician.CharacterName} " +
                    $"(now {musician.Statuses.GetStacks(CharacterStatusId.ResourceCounter)}).");
            // Clamp to MaxStacks (9) is ApplyStackingPolicy's final unconditional
            // clamp — applied even under StackMode.Additive. No local clamp.
        }

        // ─── [R5-d / D-R5-26=A] Resource cost (Voltage today) ────────────
        // Orthogonal to Inspiration and to ECON-1: three independent gates,
        // never substituted for one another. Resolution keeps R5's dual guard —
        // the StatusKey is the authority, the primitive is how the container is
        // keyed — and both are checked on the LIVE instance, because the
        // catalogue says what a bearer COULD hold and the container says what
        // it actually holds right now.
        private bool TryResolveResourceHolding(
            CardDefinition def, MusicianBase payer,
            out CharacterStatusId primitive, out int held)
        {
            primitive = default;
            held = 0;

            if (def == null || !def.HasResourceCost) return false;
            if (payer == null || payer.Statuses == null) return false;

            var catalogue = payer.StatusCatalogue;
            if (catalogue == null ||
                !catalogue.TryGetByKey(def.ResourceCostStatusKey, out var so) || so == null)
                return false;   // this bearer cannot hold the resource at all

            primitive = so.EffectId;

            if (!payer.Statuses.TryGet(primitive, out var inst)
                || inst == null || !inst.IsActive || inst.Definition == null)
                return false;

            if (inst.Definition.StatusKey != def.ResourceCostStatusKey)
            {
                Debug.LogError($"{DebugTag} [R5-d] {payer.CharacterName} carries "
                    + $"primitive {primitive} as variant '{inst.Definition.StatusKey}', "
                    + $"not '{def.ResourceCostStatusKey}'. Card denied — a second "
                    + "variant now collides on this bearer.");
                return false;
            }

            held = inst.Stacks;
            return true;
        }

        /// <summary>[R5-d] Non-consuming check. No authored cost → always true.</summary>
        public bool CanPayResourceCost(CardDefinition def, MusicianBase payer)
        {
            if (def == null || !def.HasResourceCost) return true;
            if (InspirationRules.Active.ignoreResourceCosts) return true;   // [ECON-2]
            return TryResolveResourceHolding(def, payer, out _, out int held)
                   && held >= def.ResourceCostAmount;
        }

        /// <summary>
        /// [R5-d] Spend the authored resource cost. Call only once the play can
        /// no longer fail. Spends via SpendStacks (D-R5-18=C): no
        /// StatusAppliedEvent with a negative delta, and no reliance on
        /// ConsumeOnTrigger (a no-op under DecayMode.None, which Voltage uses).
        /// </summary>
        public bool TryPayResourceCost(CardDefinition def, MusicianBase payer)
        {
            if (def == null || !def.HasResourceCost) return true;
            if (InspirationRules.Active.ignoreResourceCosts) return true;   // [ECON-2] gratis hasta la cara nueva

            if (!TryResolveResourceHolding(def, payer, out var primitive, out int held)
                || held < def.ResourceCostAmount)
                return false;

            int spent = payer.Statuses.SpendStacks(primitive, def.ResourceCostAmount);
            if (spent < def.ResourceCostAmount)
            {
                Debug.LogError($"{DebugTag} [R5-d] Resource spend short: asked "
                    + $"{def.ResourceCostAmount}, spent {spent}. Card '{def.DisplayName}'.");
                return false;
            }

            if (UseLogs)
                Debug.Log($"{DebugTag} <color=#4dd8ff>[R5-d]</color> {payer.CharacterName} "
                    + $"spent {spent} '{def.ResourceCostStatusKey}' for '{def.DisplayName}' "
                    + $"(remaining {payer.Statuses.GetStacks(primitive)}).");

            return true;
        }

        // ─── [R5-d] Bonus loop bridge ────────────────────────────────────
        /// <summary>[R5-d] True when this definition asks for a bonus loop.
        /// Instance method on purpose: every call site reaches GigManager
        /// through an instance reference.</summary>
        public bool CardGrantsBonusLoop(CardDefinition def)
        {
            var effects = def?.Payload?.Effects;
            if (effects == null) return false;
            for (int i = 0; i < effects.Count; i++)
                if (effects[i] is ALWTTT.Cards.Effects.GrantBonusLoopSpec) return true;
            return false;
        }

        /// <summary>[ECON-3 / D40] Loops extra por canción: el del asset, o el límite de
        /// seguridad de F5 cuando cada Solo añade el suyo.</summary>
        private int BonusLoopCap => CompositionSession.SoloExtendsSong
            ? Mathf.Max(1, DevTuning.Int(DevTuning.Keys.SoloMaxLoops, 4))
            : (flow != null ? flow.MaxBonusLoopsPerPart : 1);

        /// <summary>[ECON-3 / D60] El rol principal de un músico: el más repetido entre sus
        /// cartas de composición del mazo (los Finisher no cuentan). Sin cartas: Rhythm si
        /// es percusionista, Melody si no.</summary>
        public TrackRole MainRoleOf(MusicianBase m)
        {
            var data = m != null ? m.MusicianCharacterData : null;
            var counts = new Dictionary<TrackRole, int>();
            var deck = GameManager != null ? GameManager.PersistentGameplayData?.CurrentCompositionCards : null;
            if (data != null && deck != null)
                foreach (var card in deck)
                {
                    if (card == null || card.IsFinisher || !card.RequiresFixedPerformer) continue;
                    if (card.FixedPerformerType != data.CharacterType) continue;
                    var role = card.CompositionPayload?.TrackAction?.role;
                    if (role == null) continue;
                    counts.TryGetValue(role.Value, out int c);
                    counts[role.Value] = c + 1;
                }
            TrackRole best = data != null && data.Profile != null && data.Profile.IsPercussionist()
                ? TrackRole.Rhythm : TrackRole.Melody;
            int bestN = 0;
            foreach (var kv in counts) if (kv.Value > bestN) { best = kv.Key; bestN = kv.Value; }
            return best;
        }

        /// <summary>[R5-d] Is there a running part that can still take one?</summary>
        public bool CanGrantBonusLoop()
        {
            if (_session == null) return false;
            return _session.CanGrantBonusLoop(BonusLoopCap);
        }

        /// <summary>[R5-d] Host bridge: reads the gig rules and hands the session
        /// a settings-free request (the session holds JamRules only, never an SO).</summary>
        public bool TryGrantBonusLoop(bool withSolo)
        {
            if (_session == null)
            {
                Debug.LogWarning($"{DebugTag} [R5-d] Bonus loop requested with no session.");
                return false;
            }

            int cap = BonusLoopCap;
            bool solo = withSolo && (flow == null || flow.BonusSoloEnabled);
            float duck = flow != null ? flow.BonusSoloDuck01 : 1f;

            var req = new CompositionSession.BonusLoopRequest(cap, solo, duck);
            if (_session.TryGrantBonusLoop(req, out var reason)) return true;

            Debug.LogWarning($"{DebugTag} [R5-d] Bonus loop NOT granted — {reason}.");
            return false;
        }

        // ─── [R5-c] Overload — Voltage consumer ──────────────────────────
        // Per-loop transient. Reset FIRST inside TryTriggerOverload, ahead of
        // every early-return, so a discharge can never leak into the next loop.
        // Safe as a field (and not as pending state) because
        // TriggerAudienceMicroReactions has exactly one caller: the read happens
        // in the same synchronous chain as the write, two lines later.
        private float _overloadFactorThisLoop = 1f;

        private void TryTriggerOverload()
        {
            _overloadFactorThisLoop = 1f;

            // Null flow → no Overload. This DIVERGES from R5-b's null policy on
            // purpose: generation needs one bool and can mirror the SO default,
            // consumption needs three authored numbers. Inventing a threshold in
            // code would make the SO stop being the tuning authority.
            if (flow == null || !flow.OverloadConsumerEnabled) return;

            var musicians = CurrentMusicianCharacterList;
            if (musicians == null) return;

            int threshold = flow.OverloadThreshold;
            int cost = flow.OverloadCost;

            for (int i = 0; i < musicians.Count; i++)
            {
                var m = musicians[i];
                if (m == null || m.Statuses == null) continue;

                // Dual guard, checked on the LIVE instance: primitive first
                // (container is keyed by it), then StatusKey (the variant is the
                // authority). Identity is NOT checked here — the resource is the
                // gate, so a future second bearer needs no change at this seam.
                if (!m.Statuses.TryGet(CharacterStatusId.ResourceCounter, out var inst)
                    || inst == null || !inst.IsActive || inst.Definition == null)
                    continue;

                if (inst.Definition.StatusKey != VoltageStatusKey)
                {
                    Debug.LogError($"{DebugTag} [R5-c] {m.CharacterName} carries " +
                        $"ResourceCounter variant '{inst.Definition.StatusKey}', not " +
                        $"'{VoltageStatusKey}'. Overload skipped — a second " +
                        "ResourceCounter variant now collides on this bearer.");
                    continue;
                }

                if (inst.Stacks < threshold) continue;

                int spent = m.Statuses.SpendStacks(CharacterStatusId.ResourceCounter, cost);
                if (spent <= 0) continue;   // nothing spent → no multiplier earned

                _overloadFactorThisLoop = flow.OverloadHypeFactor;
                SpawnOverloadFeedback(m, spent);

                if (UseLogs)
                    Debug.Log($"{DebugTag} <color=yellow>[R5-c] OVERLOAD: " +
                        $"{m.CharacterName} spent {spent} Voltage " +
                        $"(remaining {m.Statuses.GetStacks(CharacterStatusId.ResourceCounter)}), " +
                        $"hype factor x{_overloadFactorThisLoop:0.##} for this loop.</color>");

                // [D-R5-15=A] One discharge per loop boundary. A single loop
                // cannot be multiplied twice, whatever the roster holds.
                return;
            }
        }

        /// <summary>
        /// [R5-c] Visible discharge cue. Reuses the existing FxManager floater
        /// route — no new presentation system. Two floaters, offset from each
        /// other: the reward ("what you got") and the cost ("what it took").
        /// </summary>
        private void SpawnOverloadFeedback(MusicianBase bearer, int spent)
        {
            if (FxManager.Instance == null || bearer == null
                || bearer.TextSpawnRoot == null) return;

            FxManager.Instance.SpawnFloatingText(
                bearer.TextSpawnRoot,
                $"OVERLOAD x{_overloadFactorThisLoop:0.##}!",
                new Vector2(0f, 1.2f),
                new Color(1f, 0.85f, 0.25f));      // warm gold - payoff

            FxManager.Instance.SpawnFloatingText(
                bearer.TextSpawnRoot,
                $"-{spent} VOLTAGE",                // [S5e] damage-number convention
                new Vector2(-0.5f, 0.9f),
                new Color(0.35f, 0.7f, 1f));       // electric blue - resource
        }

        // ─── [CARD-UX-1] Single playability source of truth (display) ─────────// ─── [CARD-UX-1] Single playability source of truth (display) ─────────
        // AGGREGATES the same gates the play paths enforce — it does not duplicate
        // logic. HandController polls this per-frame to drive the red overlay.
        // Invariant (SSoT_Card_System §10.5 at close): no consumer computes
        // playability locally; CardBase/HandController only read this.
        public UnplayableReason EvaluateCardPlayability(CardDefinition def)
        {
            if (def == null) return UnplayableReason.None;

            // 0) [ETEREA-2 / D1=A] Unplayable keyword: first, so the hover names the real
            //    reason instead of a timing or cost gate that happens to be closed too.
            if (def.IsUnplayable) return UnplayableReason.KeywordUnplayable;

            // 1) Tutorial directive gates (beats 3/5, beat-3 allow-list).
            if (ALWTTT.Tutorial.TutorialInputGate.BlocksCardDrag(def))
                return UnplayableReason.TutorialGate;

            // 1b) [KO-1] The card's own musician is knocked out. Statically resolvable payers
            //     only (D5 scoping): an AnyMusician card is denied at the drop, on the KO musician.
            if (def.FixedPerformerType != MusicianCharacterType.None)
            {
                var koPayer = ResolveMusicianByType(def.FixedPerformerType);
                if (koPayer != null && koPayer.IsKo) return UnplayableReason.PerformerKo;
            }

            // [S10] Tutorial, song 2: the other compositions wait for the next loop
            // (playtest 25-nov: they silently refused to play).
            if (def.IsComposition && !def.IsFinisher &&
                ALWTTT.Tutorial.TutorialScriptedDrawQueue.OneCompositionPerLoop &&
                ALWTTT.Tutorial.TutorialScriptedDrawQueue.CompositionUsedThisLoop)
                return UnplayableReason.OnePerLoop;

            // 2) Domain gates.
            if (def.IsAction && !CanPlayActionCard(def))
                return UnplayableReason.ActionTiming;

            // [ECON-2] El Finisher invierte el bloqueo: rojo FUERA de su momento.
            if (def.IsFinisher)
            {
                if (_session == null || !_session.CanAcceptFinisher(def, out _, out _))
                    return UnplayableReason.FinisherTiming;
            }
            else if (def.IsComposition && _session != null && _session.IsCompositionLocked)
                return UnplayableReason.FinalLoopLock; // [D2=A]

            // 2b) [R5-d] A bonus-loop card needs a part actually looping. This is
            //     card-specific, not domain-wide: CanPlayActionCard returns true
            //     in the between-songs action window, where there is nothing to
            //     extend and the resource would burn for nothing.
            if (def.IsAction && CardGrantsBonusLoop(def) && !CanGrantBonusLoop())
                return UnplayableReason.NoRunningLoop;

            // 2c) [R5-d / D-R5-26=A] Resource cost. Same static-payer scoping as
            //     ECON-1 below (D5): only red when the payer is statically
            //     resolvable. AnyMusician cards keep their enforcement at the
            //     play-path denial rather than in the overlay.
            if (def.HasResourceCost &&
                def.FixedPerformerType != MusicianCharacterType.None)
            {
                var resPayer = ResolveMusicianByType(def.FixedPerformerType);
                if (resPayer != null && !CanPayResourceCost(def, resPayer))
                    return UnplayableReason.Resource;
            }

            // 3) Inspiration — orthogonal gate, mirrors HandController 2a.5 /
            //    session step 1 (both read CanAffordInspiration).
            int cost = InspirationRules.EffectiveCost(def);               // [ECON-2]
            if (cost > 0 && (_session == null || !_session.CanAffordInspiration(cost)))
                return UnplayableReason.Inspiration;

            // 4) ECON-1 budget — ONLY when the payer is statically resolvable
            //    (D5 / D-ECON-GENERIC=C scoping). AnyMusician cards and
            //    hover-attributed compositions are EXCLUDED (never red on budget);
            //    their enforcement remains the TryConsumePlay drop-denial.
            if (def.FixedPerformerType != MusicianCharacterType.None)
            {
                var payer = ResolveMusicianByType(def.FixedPerformerType);
                if (payer != null && !CanConsumePlay(payer, def.IsComposition))
                    return UnplayableReason.Budget;
            }

            return UnplayableReason.None;
        }

        /// <summary>
        /// [TUT-REDESIGN-B / D-TUTR-5, D-TUTB-1=A] Single player-facing funnel
        /// for a refused play: shows the message (unless the site already has
        /// its own visual, e.g. the inspiration flash) and publishes the typed
        /// <see cref="PlayDeniedEvent"/>. Every denial gate on both play paths
        /// (composition: this class + CompositionSession; action: HandController)
        /// calls this instead of GigMessageUI directly, so "told the player" and
        /// "told the bus" cannot drift apart. Callers keep their own logs.
        /// </summary>
        public static void ReportPlayDenied(
            PlayDenyReason reason, string displayText,
            CardDefinition card, MusicianBase payer, bool showMessage = true)
        {
            if (showMessage && !string.IsNullOrEmpty(displayText))
                ALWTTT.UI.GigMessageUI.Show(displayText);

            SensoryEventBus.Instance?.Publish(
                new PlayDeniedEvent(reason, displayText, card, payer));
        }

        /// <summary>Refill every live musician's budget. Idempotent; safe to
        /// fire at overlapping seams (player-turn / song-start / loop-boundary).</summary>
        private void ResetAllTurnPlayBudgets(string reason)
        {
            if (CurrentMusicianCharacterList == null) return;

            // [DEV-TUNING-1] Re-seed the maxima on every reset, so a change in F5
            // applies from the next period without restarting the gig.
            GetEffectivePlayMaxima(out int maxA, out int maxC);
            for (int i = 0; i < CurrentMusicianCharacterList.Count; i++)
                CurrentMusicianCharacterList[i]?.Stats?.InitTurnPlayBudget(maxA, maxC);

            if (UseVerboseLogs)   // [LOG-1] verbose: derivable from the next play
                Debug.Log($"{DebugTag} [ECON-1] Play budgets reset ({reason}).");
        }

        private int GetTotalFlowStacks()
        {
            int total = 0;

            if (CurrentMusicianCharacterList == null)
                return 0;

            for (int i = 0; i < CurrentMusicianCharacterList.Count; i++)
            {
                var m = CurrentMusicianCharacterList[i];
                if (m == null || m.Statuses == null) continue;

                total += Mathf.Max(0, m.Statuses.GetStacks(CharacterStatusId.DamageUpFlat));
            }

            return total;
        }

        private void ResetSongScopedStatuses()
        {
            // MVP: we treat these as song-scoped.
            // Flow == CharacterStatusId.DamageUpFlat
            // Composure == CharacterStatusId.TempShieldTurn
            if (CurrentMusicianCharacterList == null)
                return;

            for (int i = 0; i < CurrentMusicianCharacterList.Count; i++)
            {
                var m = CurrentMusicianCharacterList[i];
                if (m == null || m.Statuses == null) continue;

                m.Statuses.Clear(CharacterStatusId.DamageUpFlat);
                m.Statuses.Clear(CharacterStatusId.TempShieldTurn);
            }
        }

        private void InitLoopScoringConfig()
        {
            if (meters == null)
            {
                Debug.LogError($"{DebugTag} InitLoopScoringConfig: MeterTuningSO " +
                    "is unwired; loop scoring will use struct defaults.");
                return;
            }

            // Total musicians
            meters.LoopScoringConfigRef.totalMusicians =
                CurrentMusicianCharacterList?.Count ?? 2;

            // Possible roles: scan composition cards in deck for distinct TrackRoles
            var possibleRoles = new HashSet<TrackRole>();
            var deck = GameManager.PersistentGameplayData?.CurrentCompositionCards;
            if (deck != null)
            {
                foreach (var card in deck)
                {
                    var comp = card?.CompositionPayload;
                    if (comp?.TrackAction != null)
                        possibleRoles.Add(comp.TrackAction.role);
                }
            }

            meters.LoopScoringConfigRef.possibleRoleCount =
                Mathf.Max(1, possibleRoles.Count);

            Debug.Log($"{DebugTag} [Scoring] Init: " +
                $"mode={meters.LoopScoringConfig.mode} " +
                $"possibleRoles={meters.LoopScoringConfig.possibleRoleCount} " +
                $"totalMusicians={meters.LoopScoringConfig.totalMusicians}");
        }

        // [LEGIB-1a] Loop score → SongHype delta, BEFORE Overload. The single
        // implementation behind the loop-end payout and the card preview.
        // [LEGIB-1a / D4=A, D5=A] Score → step delta × multiplier, then two rules
        // in Big Num units (the only unit the player sees):
        //  1. Floor: each track that entered this loop guarantees +MinBigNumPerNewTrack
        //     on the Big Num at loop end. Expressed as the exact Hype that lands the
        //     readout on L_now + n, applied only when it beats the step delta — so it
        //     rescues the «3 → 3» cases without inflating loops that already rise.
        //  2. Full band: +FullBandBonusBigNum, on top, in the loop where every band
        //     musician has a track for the first time (any band size).
        // Shared by payout and preview, so «Y → Z» shows both with no extra code.
        // Overload still multiplies the result afterwards (payout only, declared gap).
        private float ComputeLoopHypeDelta(
            in LoopFeedbackContext loopCtx, out float loopScore, out string bonusNote,
            ComboEval combos = null)
        {
            var ev = combos ?? _comboScratch;   // [COMBOS-1]
            ev.Clear();
            loopScore = LoopScoreCalculator.ComputeLoopScore(
                loopCtx, meters != null ? meters.LoopScoringConfig : LoopScoringConfig.Default);
            float baseHypeDelta = LoopScoreCalculator.ComputeHypeDelta(
                loopScore, meters != null ? meters.HypeThresholds : HypeThresholds.Default);
            float delta = baseHypeDelta * (meters != null ? meters.SongHypeDeltaMultiplier : 1f);
            bonusNote = null;

            if (meters == null || _session == null) return delta;
            float max = meters.MaxSongHype;
            int maxVibe = meters.MaxVibeFromSongHype;
            if (max <= 0f || maxVibe <= 0) return delta;
            float hypePerBigNum = max / maxVibe;

            int newTracks = _session.CountTracksNewThisLoop(loopCtx.Tracks);
            if (newTracks > 0 && meters.MinBigNumPerNewTrack > 0)
            {
                int lNow = Mathf.RoundToInt(Mathf.Clamp01(_songHype / max) * maxVibe);
                int lTarget = Mathf.Min(maxVibe, lNow + newTracks * meters.MinBigNumPerNewTrack);
                float floorDelta = lTarget * hypePerBigNum - _songHype;
                if (floorDelta > delta)
                {
                    bonusNote = $"suelo: {newTracks} pista(s) nueva(s), Big Num al menos {lTarget} " +
                                $"(ΔHype {delta:F1} -> {floorDelta:F1})";
                    delta = floorDelta;
                }
            }

            // [COMBOS-1] Manos (¡Toda la banda! de LEGIB-1a, con el mismo valor, y las
            // parejas que entran a la vez) y después Capas, que multiplica el total del loop.
            EvaluateCombos(loopCtx, ev);
            for (int i = 0; i < ev.HandNames.Count; i++)
            {
                delta += ev.HandBonus[i] * hypePerBigNum;
                bonusNote = (bonusNote != null ? bonusNote + "; " : "") +
                            $"{ev.HandNames[i]} +{ev.HandBonus[i]} Big Num";
            }
            if (ev.Multiplier > 1f && delta > 0f)   // solo loops que suben, como Overload
            {
                bonusNote = (bonusNote != null ? bonusNote + "; " : "") +
                            $"{(ev.FinalLoop ? "GRAN CIERRE" : "CAPAS")} {FormatMult(ev.Multiplier)} " +
                            $"(cadena {ev.ChainLoops}, ΔHype {delta:F1} -> {delta * ev.Multiplier:F1})";
                delta *= ev.Multiplier;
            }

            return delta;
        }

        // Called whenever one full loop finishes (including the last loop of the song)
        private void TriggerAudienceMicroReactions(LoopFeedbackContext loopCtx)
        {
            if (CurrentAudienceCharacterList == null
                || CurrentAudienceCharacterList.Count == 0)
                return;

            // [LEGIB-1a] Shared with PreviewBigNumAtLoopEnd: one implementation.
            float hypeDelta = ComputeLoopHypeDelta(loopCtx, out float loopScore, out string bonusNote, _comboPaid);
            if (bonusNote != null)
                Debug.Log($"{DebugTag} [LEGIB-1a] BONUS al acabar el loop: {bonusNote}");

            // [R5-c / D-R5-17=A] Overload multiplies the DELTA, not the raw
            // loopScore: ComputeHypeDelta is a step function, so scaling its
            // input gives a jumpy, untestable result. Applied in the expression —
            // meters.SongHypeDeltaMultiplier is persistent encounter config and
            // is never mutated.
            // [D-R5-19=B] Positive deltas only: an automatic trigger the player
            // does not choose must never deepen a bad loop.
            bool overloadApplied = _overloadFactorThisLoop > 1f && hypeDelta > 0f;
            if (overloadApplied) hypeDelta *= _overloadFactorThisLoop;

            // Flow → SongHype path RETIRED (M4.2). Removed entirely.

            int balBigNumBefore = CurrentBigNum();               // [BAL-1]
            int balPromised = _previewPromisedBigNum;
            AnnounceCombosAtPayout(_comboPaid, hypeDelta);   // [COMBOS-1] antes de sumar: el Big Num lo absorbe
            AddSongHype(hypeDelta);
            RefreshComboTable();
            BalanceTrace.Loop(new BalanceTrace.LoopTrace
            {
                loop = loopCtx.LoopIndexWithinPart + 1,
                loopsInPart = loopCtx.LoopsInPart,
                bonus = _session != null && _session.LastFinishedLoopWasBonus,
                bigNumBefore = balBigNumBefore,
                bigNumAfter = CurrentBigNum(),
                bigNumPromised = overloadApplied ? -1 : balPromised,
                hypeDelta = hypeDelta,
                combos = BalanceComboText(_comboPaid),
                capas = _comboPaid.Multiplier,
                inspiration = GameManager.PersistentGameplayData.CurrentInspiration,
                overload = overloadApplied ? _overloadFactorThisLoop : 1f
            });

            Log($"{DebugTag} [Gig] Loop finished. " +
                $"Score={loopScore:F1}, ΔHype={hypeDelta:F1}" +
                (overloadApplied ? $" [OVERLOAD x{_overloadFactorThisLoop:0.##}]" : "") +
                $", SongHype={SongHype:F1}");

            // Part index from the loop context
            int partIndex = loopCtx.PartIndex;

            // Ensure per-part map exists
            if (!_audienceLoopImpressionsByPart.TryGetValue(partIndex, out var perAudience))
            {
                perAudience = new Dictionary<int, List<int>>();
                _audienceLoopImpressionsByPart[partIndex] = perAudience;
            }

            AudienceCharacterBase s11Shouter = null;   // [S11]
            int s11ShoutImpression = 0;
            float s11BestScore = float.MinValue;
            for (int i = 0; i < CurrentAudienceCharacterList.Count; i++)
            {
                var audience = CurrentAudienceCharacterList[i];
                if (audience == null) continue;

                // Each audience member resolves the loop into an impression [-2..2]
                int raw = audience.ResolveLoopEffect(loopCtx);
                int clamped = Mathf.Clamp(raw, -2, 2);

                Debug.Log(
                    $"<color=red>{DebugTag} [Gig]   - {audience.CharacterId} " +
                    $"impression={clamped} for {loopCtx}</color>");

                // Aggregate impressions per audience, per loop
                if (!perAudience.TryGetValue(i, out var impressions))
                {
                    impressions = new List<int>();
                    perAudience[i] = impressions;
                }

                impressions.Add(clamped);

                // [S3 D-S3-4=A] Direct FT call deleted; the bus + SensoryFxAdapter
                // (Spawn mode) is now the sole FT source for this surface.
                SensoryEventBus.Instance?.Publish(new AudienceReactionEvent(
                    audience, i, audience.CharacterId, raw, clamped, loopCtx));

                // [S11] The member reacts with its body to every loop.
                audience.S11ReactToLoop(clamped);
                // Strongest opinion wins; whoever shouted last loop yields on a tie, so the
                // same member does not take every loop.
                float s11Score = Mathf.Abs(clamped) - (audience == _s11LastShouter ? 0.5f : 0f)
                                 + UnityEngine.Random.value * 0.1f;
                if (!audience.AudienceStats.IsConvinced && clamped != 0 && s11Score > s11BestScore)
                { s11Shouter = audience; s11ShoutImpression = clamped; s11BestScore = s11Score; }
            }

            // [S11] One member per loop says it out loud (the strongest opinion).
            s11Shouter?.S11LoopShout(s11ShoutImpression);
            if (s11Shouter != null) _s11LastShouter = s11Shouter;
        }

        internal void OnCompositionSessionEnded()
        {
            bool wasPlaying = _isSongPlaying;   // AUDIO-AMBIENCE: was a song performing?

            if (_session != null)
            {
                _session.LoopFinished -= OnCompositionLoopFinished;
                _session.LoopStarted -= OnCompositionLoopStarted;   // [LEGIB-1a]
                _session.PartFinished -= OnCompositionPartFinished;
                _session.SongFinished -= OnCompositionSongFinished;
            }

            Log($"{DebugTag} [Gig] Composition session ended. Starting Audience phase.");

            // Session is done; detach so the gig state machine can run again
            _session = null;
            _isSongPlaying = false;
            _isBetweenSongs = false;

            // AUDIO-AMBIENCE: song ended → return the crowd bed. The session is nulled
            // synchronously inside CompositionSession.Tick, so GigManager.Update takes the
            // `_session == null` early-return and the Update song-edge is bypassed — the
            // return must fire here, the deterministic song-end chokepoint.
            if (wasPlaying) AudioManager.Instance?.FadeInAmbience();
            // [CROWD-SFX-1 / D-CS1=B] The crowd judges the song that just ended. Read
            // _lastSongFeedback NOW: OnCompositionSongFinished set it inside
            // CompositionSession.End, before this callback; the audience turn nulls it
            // later. An aborted song has no feedback → no verdict.
            if (wasPlaying && _lastSongFeedback.HasValue && _lastSongFeedback.Value.PartCount > 0)
                StartCoroutine(PublishSongVerdictDelayed(_lastSongFeedback.Value));

            // [SONG-TAIL-1 / D-ST0] The band keeps playing the last loop, OUTSIDE the
            // session (already nulled above): no LoopFinished, no hype, no impressions.
            // D-ST3=B: the crowd bed still returns; the tail sits under it by its plane.
            // D-ST7=C: it runs through the audience turn AND the next composition phase,
            // until the next song's first loop takes over on a bar line.
            bool tailPending = _songTailPendingFromSongFinish;
            _songTailPendingFromSongFinish = false;
            if (tailPending)
            {
                var mmTail = MidiMusicManager.Instance;
                bool tailStarted = wasPlaying && mmTail != null
                    && mmTail.StartSongTail(SongTailLevelEffective,
                        flow != null ? flow.SongTailHandoffLeadMs : 0f);
                if (!tailStarted) ResetStageToIdle();   // the band reset skipped at song end
            }

#if ALWTTT_DEV
            Debug.Log($"{DebugTag} <color=lime>[DevMode] OnCompositionSessionEnded reached. " +
                      $"InfiniteTurnsEnabled={DevModeController.InfiniteTurnsEnabled}, " +
                      $"DeckManager.Instance null? {DeckManager.Instance == null}, " +
                      $"IsGigComplete={IsGigComplete}, " +
                      $"skipAudienceActionsAfterFinalSong={(flow != null && flow.SkipAudienceActionsAfterFinalSong)}, " +
                      $"gigHand.activeSelf={(gigHand != null ? gigHand.gameObject.activeSelf.ToString() : "n/a")}</color>");

            if (DevModeController.InfiniteTurnsEnabled && DeckManager.Instance != null)
            {
                int destroyed = DeckManager.Instance.DevForceHandResetToDiscard();
                Debug.Log($"{DebugTag} <color=lime>[DevMode] Forced hand reset between song cycles: {destroyed} card(s).</color>");
            }
            else if (DevModeController.InfiniteTurnsEnabled)
            {
                Debug.LogWarning($"{DebugTag} <color=lime>[DevMode] Infinite turns ON but DeckManager.Instance is null — hand NOT reset.</color>");
            }

            // Re-show the hand before the next PlayerTurn draws. The composition session
            // hid it via ShowHand(false); nothing else turns it back on during the gap
            // between song end and the next composition session's Begin(). In normal
            // single-song gigs this gap doesn't exist because the gig ends. Infinite-turns
            // exposes it: cards drawn under an inactive DrawTransform are inactive and
            // produce ghost/untappable cards.
            if (DevModeController.InfiniteTurnsEnabled)
            {
                SetHandVisible(true);
                Debug.Log($"{DebugTag} <color=lime>[DevMode] Re-enabled hand visibility between song cycles. " +
                          $"gigHand.activeSelf now={(gigHand != null ? gigHand.gameObject.activeSelf.ToString() : "n/a")}</color>");
            }
#endif

            if (IsGigComplete && flow != null && flow.SkipAudienceActionsAfterFinalSong)
            {
                // [B3-demo-polish / F4] Run Vibe conversion via coroutine before
                // resolving outcome. Previously called ResolveGigOutcomeAndEnd
                // directly, which bypassed RunSongVibeResolution entirely.
                StartCoroutine(RunFinalSongVibeThenEnd());
                return;
            }

            // Hand control to the existing gig phase system:
            // this will call AudienceTurnRoutine() and run all audience actions.
            CurrentGigPhase = GigPhase.AudienceTurn;
        }

        private void AddSongHype(float delta)
        {
            if (dev != null && dev.DebugSongHype)
                return;
            AddSongHypeCore(delta);
        }

        /// <summary>
        /// Core SongHype mutation: bounds-clamps, syncs UI, fires threshold
        /// detection, raises change event. Bypasses the DebugSongHype guard.
        /// Gameplay path uses <see cref="AddSongHype"/> (which respects the
        /// guard); dev tools use DevAddSongHype / DevResetSongHype
        /// (which bypass it; compile-gated under ALWTTT_DEV per S5f/#15).
        /// </summary>
        private void AddSongHypeCore(float delta)
        {
            float max = meters != null ? meters.MaxSongHype : 0f;
            float beforeNorm = max <= 0f ? 0f : Mathf.Clamp01(_songHype / max);
            _songHype = Mathf.Clamp(_songHype + delta, 0f, max);
            float afterNorm = max <= 0f ? 0f : Mathf.Clamp01(_songHype / max);

            UpdateAudienceBeatIntensity();

            // Keep the slider in sync (even if it's hidden)
            if (songHypeDebugSlider != null)
                songHypeDebugSlider.SetValueWithoutNotify(_songHype);

            // [B2 / #6] Threshold crossings → venue SFX.
            EvaluateSongHypeThresholds(beforeNorm, afterNorm);

            OnSongHypeChanged01?.Invoke(SongHype01);
        }

#if ALWTTT_DEV
        /// <summary>
        /// [B2 / #6] Dev tool: adjust SongHype by an absolute delta, bypassing
        /// the DebugSongHype guard. Routes through threshold detection so
        /// stage SFX fire correctly on upward crossings.
        /// [S5f / #15] Compile-gated: dev-only surface, stripped from
        /// non-dev builds (only caller is DevModeController).
        /// </summary>
        public void DevAddSongHype(float delta) => AddSongHypeCore(delta);

        /// <summary>
        /// [B2 / #6] Dev tool: reset SongHype to 0 and reset the per-song stage
        /// counter, simulating a new-song boundary. Lets devs re-test threshold
        /// crossings without finishing a real song.
        /// [S5f / #15] Compile-gated (see DevAddSongHype).
        /// </summary>
        public void DevResetSongHype() => ResetSongHype();
#endif

        /// <summary>
        /// [S3 D-S3-7=A] Seeds the per-song starting hype WITHOUT firing stage
        /// crossings or the SFX->Vibe bonus, and fast-forwards the stage counter
        /// past any threshold the seed already meets, so only performance-driven
        /// hype beyond the seed triggers venue VFX. Respects the DebugSongHype
        /// guard, matching the AddSongHype path it replaces at the seed site.
        /// </summary>
        private void SeedSongHype(float value)
        {
            if (dev != null && dev.DebugSongHype) return;

            float max = meters != null ? meters.MaxSongHype : 0f;
            _songHype = Mathf.Clamp(value, 0f, max);
            _songHypeStage = StageForNormalized(SongHype01);

            UpdateAudienceBeatIntensity();
            if (songHypeDebugSlider != null)
                songHypeDebugSlider.SetValueWithoutNotify(_songHype);

            OnSongHypeChanged01?.Invoke(SongHype01);
        }

        /// <summary>[S3 D-S3-7=A] Highest stage (0..3) a normalized hype already satisfies.</summary>
        private int StageForNormalized(float norm)
        {
            if (presentation == null) return 0;
            int s = 0;
            if (norm >= presentation.SongHypeStage1Threshold) s = 1;
            if (norm >= presentation.SongHypeStage2Threshold) s = 2;
            if (norm >= presentation.SongHypeStage3Threshold) s = 3;
            return s;
        }

        /// <summary>
        /// [B2 / #6] Fires venue SFX exactly once per upward threshold crossing
        /// (1/3 → lights, 2/3 → smoke, 3/3 → fire). Stage tracker resets per song
        /// via ResetSongHype. Downward motion does not re-trigger.
        /// </summary>
        private void EvaluateSongHypeThresholds(float before, float after)
        {
            if (presentation == null) return;
            if (after <= before) return; // upward only

            float t1 = presentation.SongHypeStage1Threshold;
            float t2 = presentation.SongHypeStage2Threshold;
            float t3 = presentation.SongHypeStage3Threshold;

            if (_songHypeStage < 1 && after >= t1 && before < t1)
            {
                _songHypeStage = 1;
                FireSongHypeStage(1, presentation.SongHypeStage1SfxTag);
            }
            if (_songHypeStage < 2 && after >= t2 && before < t2)
            {
                _songHypeStage = 2;
                FireSongHypeStage(2, presentation.SongHypeStage2SfxTag);
            }
            if (_songHypeStage < 3 && after >= t3 && before < t3)
            {
                _songHypeStage = 3;
                FireSongHypeStage(3, presentation.SongHypeStage3SfxTag);
            }
        }

        private void FireSongHypeStage(int stage, string sfxTag)
        {
            // [S5h / D8] Venue-SFX equipment gate (#6b-lite): a locked threshold
            // produces nothing — no background VFX, no banked Vibe, no readout
            // refresh, no SfxStageCrossedEvent (so tut_first_sfx_stage stays silent
            // too). The stage tracker already advanced upstream, so a stage skipped
            // while locked does not re-fire later in the same song. Gig 1 of a fresh
            // run therefore has no SFX layer; unlocks arrive via gig rewards and
            // apply from the next gig (Retry in the demo).
            var pdSfx = GameManager != null ? GameManager.PersistentGameplayData : null;
            if (pdSfx == null || !pdSfx.IsSfxStageUnlocked(stage))
            {
                Debug.Log($"{DebugTag} [S5h] SongHype stage {stage} crossed but " +
                          "threshold is LOCKED — SFX suppressed (unlock via rewards).");
                return;
            }

            if (backgroundContainer != null && !string.IsNullOrEmpty(sfxTag))
                backgroundContainer.ActivateSFX(sfxTag);

            // [§5.3.5] SFX → FlatVibe bonus. Routes per-audience through
            // ApplyIncomingVibe (DC-SFX-Route=A): Indifference still blocks
            // per member, but the floater is a single band-canvas "+N Vibe!"
            // (not per-audience). Bonus value is flat — bypasses Flow
            // multiplier — and tuned on GigPresentationSO.
            ApplySfxBonusVibe(stage);

            // [S5a/T8+T11] pendingVibe just grew -> refresh the readout/telegraph so
            // the banked SFX shows immediately at the crossing.
            RefreshVibeProjection("stage");

            // [S3-audio D-SA-5]
            SensoryEventBus.Instance?.Publish(new SfxStageCrossedEvent(stage, sfxTag));

            Debug.Log($"{DebugTag} <color=yellow>[B2 / #6] SongHype stage {stage} " +
                $"reached (tag='{sfxTag}'). _songHype={_songHype:F2}, " +
                $"max={(meters != null ? meters.MaxSongHype : 0f):F2}</color>");
        }

        /// <summary>
        /// [§5.3.5] Applies the per-stage SFX bonus Vibe (D-DCP-2=A defaults
        /// 3/6/10). Per DC-SFX-Route=A: each audience member receives +N
        /// via the canonical <see cref="IAudienceStats.ApplyIncomingVibe"/>
        /// path, so Indifference stacks still gate per member (D-DCP-6=A).
        /// A single "+N Vibe!" floating text is spawned at the band-canvas
        /// anchor (or the first valid musician's TextSpawnRoot as fallback)
        /// — and only if at least one audience member accepted the bonus
        /// (avoids a misleading floater when every audience is Indifferent).
        /// </summary>
        private void ApplySfxBonusVibe(int stage)
        {
            if (presentation == null) return;

            float bonus = presentation.GetSfxBonusVibe(stage);
            int bonusInt = Mathf.RoundToInt(bonus);
            if (bonusInt <= 0) return;

            // [S5a/T2] D-S5-VIBE=B refined: do NOT apply Vibe mid-song. Bank the flat
            // per-stage bonus into the song-scoped accumulator and pay it out once at
            // song end (RunSongVibeResolution), gated per-member there. Total is
            // identical to the pre-refactor sum of per-stage applications (regression
            // ST-S5a-1); the only change is WHEN it lands (and no double-application).
            _pendingSfxVibe += bonusInt;

            // Gold "+N Vibe!" floater retained as a "banked" cue - it no longer implies
            // application. Shown whenever the stage fired, regardless of per-member
            // Indifference: banking is global; gating happens at song end.
            Transform spawn = ResolveSfxBonusVibeSpawnRoot();
            if (spawn != null && FxManager.Instance != null)
            {
                FxManager.Instance.SpawnFloatingText(
                    spawn,
                    GameText.Format(UiFxVibeBonus, bonusInt),   // [CARD-FACE-1 / F-TV-4 / D-CF-8]
                    0, 1,
                    new Color(1f, 0.85f, 0.25f)); // warm gold - banked SFX cue
            }

            if (UseVerboseLogs)   // [LOG-1] verbose: S5a is a closed milestone
                Debug.Log($"{DebugTag} <color=yellow>[S5a-SMOKE] BANK stage={stage} +{bonusInt} " +
                    $"pendingVibe={_pendingSfxVibe} (banked, NOT applied this turn)</color>");
        }

        /// <summary>
        /// [§5.3.5] Resolves the spawn root for the SFX→FlatVibe "+N Vibe!"
        /// floater. Prefers the serialized inspector field; otherwise falls
        /// back to the first band musician's <see cref="CharacterBase.TextSpawnRoot"/>.
        /// Returns null if neither is available (caller suppresses the spawn).
        /// </summary>
        private Transform ResolveSfxBonusVibeSpawnRoot()
        {
            if (sfxBonusVibeTextSpawnRoot != null)
                return sfxBonusVibeTextSpawnRoot;

            foreach (var m in CurrentMusicianCharacterList)
            {
                if (m != null && m.TextSpawnRoot != null)
                    return m.TextSpawnRoot;
            }
            return null;
        }

        /// <summary>
        /// Production-path inspiration mutator. Routes through
        /// CompositionSession.AddCurrentInspiration when a session is active so
        /// pd.CurrentInspiration, _session._currentInspiration, and the composition
        /// UI all stay in sync. Falls back to a direct pd write when no session is
        /// active (between gigs / pre-StartGig).
        ///
        /// Returns the actual delta applied (post-clamp). Clamps to
        /// [0, pd.MaxInspiration]. Pass a negative delta to spend, positive to
        /// generate.
        ///
        /// MB4 (2026-05-08) — closes the action-card dual-siting symmetric to F-3's
        /// closure of the comp-card / per-loop-gain dual-siting. See
        /// SSoT_Dev_Mode §13.4.
        /// </summary>
        // [S11 / Trompa] Inspiration the audience sucks away: a debt paid first from what the
        // next PlayerTurn starts with, then from the next Inspiration gained (cards or loops).
        // In the demo formations the turn often starts at 0, so the gain is where it bites.
        private int _s11InspirationDrain;
        private AudienceCharacterBase _s11LastShouter;   // [S11] loop shouts rotate

        // [S11 / D23=A] Vibe per loop as a REDISTRIBUTION of the song-end payout
        // (Claudio, 2026-11-28): after loop k of N the member has received
        // share·k/N of what the song would pay if it ended now; the song end pays
        // the rest. Tracked in pre-gate units (before Indifference/Captivated), so
        // the gate runs once per installment exactly as it runs once at song end.
        [SerializeField, Range(0f, 1f), Tooltip("[S11] Parte de la Vibe de la canción que se paga " +
            "loop a loop (0 = todo al final, como antes; 1 = repartida entre los loops).")]
        private float s11LoopVibeShare = 1f;
        private readonly Dictionary<AudienceCharacterBase, int> _s11VibePaid = new();

        // [S11 / D24] Statuses whose TickTiming is EndOfLoop decay at every loop
        // boundary (bonus loops included: they are song time). With LinearStacks the
        // stack number on the icon is the countdown. Safe for the current catalogue:
        // every status with TickTiming.None also has DecayMode.None (checked 2026-11-28).
        private void S11TickStatusesAtLoopEnd(LoopFeedbackContext loopCtx)
        {
            int n = 0;
            if (CurrentMusicianCharacterList != null)
                foreach (var m in CurrentMusicianCharacterList)
                {
                    if (m?.Statuses == null) continue;
                    n += m.Statuses.CountWithTiming(TickTiming.EndOfLoop);
                    m.Statuses.Tick(TickTiming.EndOfLoop);
                }
            if (CurrentAudienceCharacterList != null)
                foreach (var a in CurrentAudienceCharacterList)
                {
                    if (a?.Statuses == null) continue;
                    n += a.Statuses.CountWithTiming(TickTiming.EndOfLoop);
                    a.Statuses.Tick(TickTiming.EndOfLoop);
                }
            if (n > 0)
                Debug.Log($"[S11] Estados por loop: {n} estado(s) bajan un paso al terminar el loop " +
                          $"{loopCtx.LoopIndexWithinPart + 1}/{loopCtx.LoopsInPart}.");
        }

        private int S11VibePaid(AudienceCharacterBase a)
            => a != null && _s11VibePaid.TryGetValue(a, out var v) ? v : 0;

        // [INDIF-1] Loops finished / loops of the part, as of the last loop end (0 = not yet).
        private int _s11LoopsDone, _s11LoopsTotal;

        /// <summary>
        /// [INDIF-1] How much of what this song still owes a member gets past its Indifference.
        /// Indifference is spent one stack per blocked hit, and the song pays in instalments
        /// (S11PayLoopVibe: one per loop but the last, then the song end pays the rest), so the
        /// first <paramref name="stacks"/> instalments still to come are lost and the others get
        /// through. Same schedule as the payout, read at today's song value. Not counted: hits
        /// nobody can foresee (a Finisher, a Vibe card, Earworm), which spend stacks earlier and
        /// only make the real result better than this number.
        /// </summary>
        private int S11ThroughIndifference(int songTotal, int paid, int stacks, out int lost)
        {
            lost = 0;
            int owed = Mathf.Max(0, songTotal - paid);
            if (stacks <= 0 || owed <= 0) return owed;

            var pd = GameManager != null ? GameManager.PersistentGameplayData : null;
            bool instalments = s11LoopVibeShare > 0f && !(pd != null && pd.TutorialRun);
            int total = _s11LoopsTotal > 0 ? _s11LoopsTotal : 2;   // before the first loop ends: the usual 2
            int done = _s11LoopsTotal > 0 ? _s11LoopsDone : 0;

            int running = paid, through = 0, left = stacks;
            if (instalments)
                for (int k = done + 1; k < total; k++)
                {
                    int chunk = Mathf.FloorToInt(songTotal * s11LoopVibeShare * k / total) - running;
                    if (chunk <= 0) continue;            // an empty instalment is not a hit
                    running += chunk;
                    if (left > 0) { left--; lost += chunk; } else through += chunk;
                }
            int rest = songTotal - running;              // the song-end payout
            if (rest > 0) { if (left > 0) lost += rest; else through += rest; }
            return through;
        }

        private void S11PayLoopVibe(LoopFeedbackContext loopCtx)
        {
            if (s11LoopVibeShare <= 0f || CurrentAudienceCharacterList == null) return;
            if (_session != null && _session.LastFinishedLoopWasBonus) return;
            int total = loopCtx.LoopsInPart;
            int done = loopCtx.LoopIndexWithinPart + 1;
            _s11LoopsDone = done; _s11LoopsTotal = total;   // [INDIF-1] the projection counts the hits left
            if (total <= 1 || done >= total) return;   // last loop: the song end pays the rest
            var pd = GameManager != null ? GameManager.PersistentGameplayData : null;
            if (pd != null && pd.TutorialRun) return;   // the tutorial teaches the song-end payout

            int maxVibeFromHype = meters != null ? meters.MaxVibeFromSongHype : 0;
            float baseVibe = SongHype01 * maxVibeFromHype;
            int sfx = _pendingSfxVibe;
            float frac = s11LoopVibeShare * done / total;
            float flowMult = meters != null ? meters.FlowVibeMultiplier : 0f;

            for (int i = 0; i < CurrentAudienceCharacterList.Count; i++)
            {
                var aud = CurrentAudienceCharacterList[i];
                if (aud == null || aud.AudienceStats == null) continue;
                if (aud.Stats != null && aud.Stats.IsConvinced) continue;
                if (aud.IsBlocked) continue;   // same rule as the payout: a covered member gets nothing

                // Same three steps as the song-end payout (§6.1, §7.1, flat SFX).
                int l = Mathf.Max(0, ComputeLPart(baseVibe, GetLiveAvgImpression(i), out _));
                int flowStacks = l > 0 ? GetTotalFlowStacks() : 0;
                int songSoFar = ApplyFlowToLPart(l) + sfx;
                int paid = S11VibePaid(aud);
                int pay = Mathf.FloorToInt(songSoFar * frac) - paid;
                if (pay <= 0) continue;

                _s11VibePaid[aud] = paid + pay;
                aud.AudienceCharacterCanvas?.ClearPredictedVibe();
                int applied = aud.AudienceStats.ApplyIncomingVibe(aud.Statuses, pay, duration: 0.6f);
                float displayMult = flowStacks > 0 ? 1f + flowStacks * flowMult : 1f;
                SensoryEventBus.Instance?.Publish(new SongEndVibeEvent(
                    aud, i, aud.CharacterId, l, pay, applied, flowStacks, displayMult,
                    blockedByIndifference: applied <= 0 && pay > 0));
                Debug.Log($"[S11] Vibe por loop: '{aud.CharacterId}' recibe {applied} (de {pay}) " +
                          $"al terminar el loop {done}/{total}; lleva {paid + pay} de {songSoFar} " +
                          $"que pagaría la canción ahora.");
            }
        }

        private int S11EatInspirationGain(int gain, string source)
        {
            if (gain <= 0 || _s11InspirationDrain <= 0) return gain;
            int eaten = Mathf.Min(gain, _s11InspirationDrain);
            _s11InspirationDrain -= eaten;
            Debug.Log($"[S11] Inspiración: el público se come {eaten} de {gain} ({source}); " +
                      $"quedan {_s11InspirationDrain} por aspirar.");
            return gain - eaten;
        }

        public void QueueInspirationDrain(int amount, string who)
        {
            if (amount <= 0) return;
            _s11InspirationDrain += amount;
            Debug.Log($"[S11] Inspiración: {who} aspira {amount}; te comerá los próximos " +
                      $"{_s11InspirationDrain} que tengas o ganes.");
        }

        public int AdjustInspiration(int delta)
        {
            if (delta > 0) delta = S11EatInspirationGain(delta, "carta");
            if (delta == 0) return 0;

            if (_session != null && _session.IsActive)
                return _session.AddCurrentInspiration(delta);

            var pd = GameManager.PersistentGameplayData;
            if (pd == null) return 0;

            int before = pd.CurrentInspiration;
            int after = Mathf.Clamp(before + delta, 0, pd.MaxInspiration);
            pd.CurrentInspiration = after;
            return after - before;
        }

#if ALWTTT_DEV
        /// <summary>Dev Mode: expose max for UI slider bounds. Dev-only.</summary>
        public float MaxSongHype => meters != null ? meters.MaxSongHype : 0f;

        /// <summary>
        /// Dev Mode: current authoritative inspiration value for the Stats-tab slider.
        /// Returns the live session budget when a CompositionSession is active,
        /// otherwise the persistent PD value. See SSoT_Dev_Mode §13.2 / §13.4.
        /// </summary>
        public int LiveInspiration =>
            (_session != null && _session.IsActive)
                ? _session.CurrentInspiration
                : (GameManager.PersistentGameplayData?.CurrentInspiration ?? 0);

        /// <summary>
        /// Dev Mode: true when a CompositionSession exists and is between
        /// Begin() and End(). Used by the Stats-tab raw [PD/Session] readout
        /// to decide whether to show a session value at all.
        /// </summary>
        public bool IsCompositionSessionActive => _session != null && _session.IsActive;

        /// <summary>
        /// Dev Mode: set SongHype directly. Bypasses debugSongHype guard (unlike AddSongHype).
        /// Fires OnSongHypeChanged01 so subscribed UI (hype bar, audience beat intensity) repaints.
        /// </summary>
        public void DevSetSongHype(float value) => DevSetSongHypeAbsolute(value);

        // ── M-AUDIO-MIX Dev wrappers (Audio Mix tab) ──────────────────────────
        public float DevGlobalMusicVolume01 => Mathf.Clamp01(_globalMusicVolume01);

        public void DevSetGlobalMusicVolume01(float v)
        {
            _globalMusicVolume01 = Mathf.Clamp01(v);
            ReapplyMusicianMix();                                  // live: folds into every musician (gig music)
            MusicDirector.Instance?.RefreshMusicLevel();          // AUDIO-OST: same Music level scales OST
            if (audioMix != null) audioMix.GlobalMusicVolume01 = _globalMusicVolume01;
            PersistAudioMixInEditor();
        }

        public float DevGetMusicianVolume01(string musicianId) =>
            _musicianVolume01.TryGetValue(musicianId, out var v) ? v : 1f;

        public void DevSetMusicianVolume01(MusicianBase musician, float v)
        {
            if (musician == null) return;
            v = Mathf.Clamp01(v);
            _musicianVolume01[musician.CharacterId] = v;
            if (MidiMusicManager != null)
                MidiMusicManager.SetMusicianVolume01(
                    musician.CharacterId, ComputeEffectiveMusicianVolume01(musician, v));
            if (audioMix != null) audioMix.SetMusicianVolume01(musician.CharacterId, v);
            PersistAudioMixInEditor();
        }

        // [BAL-1 task 4] Dev lever: runtime gain override (bytes plane; takes
        // effect on the NEXT part render — hash covers gains, so the stem/
        // bundle caches re-key and re-render deterministically).
        public void DevSetMixGain(MusicianTrackKey key, float gain)
            => MidiMusicManager?.DevOverrideMixGain(key, gain);

        public System.Collections.Generic.IReadOnlyDictionary<MusicianTrackKey, float>
            DevGetMixGains() => MidiMusicManager?.GigMixGains;

        public System.Collections.Generic.IReadOnlyDictionary<MusicianTrackKey, int>
            DevGetAppliedCc7ByTrack() => MidiMusicManager?.LastAppliedCc7ByTrack;

        // [BAL-1 test 4] Live-composed CC7 last written to a channel
        // (live01 × bakedGain × 100). Proves compose vs stomp numerically.
        public int DevGetLiveComposedCc7(int channel)
            => MidiMusicManager?.GetLiveComposedCc7(channel) ?? -1;

        public float DevMasterSfxVolume01 =>
            AudioManager.Instance != null
                ? AudioManager.Instance.SfxVolume01
                : (audioMix != null ? audioMix.MasterSfxVolume01 : 1f);

        public void DevSetMasterSfxVolume01(float v)
        {
            v = Mathf.Clamp01(v);
            if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume01(v);   // live, SO-independent
            if (audioMix != null) audioMix.MasterSfxVolume01 = v;
            PersistAudioMixInEditor();
        }

        public bool DevHasAudioMixAsset => audioMix != null;

        private void PersistAudioMixInEditor()
        {
#if UNITY_EDITOR
            if (audioMix == null) return;
            UnityEditor.EditorUtility.SetDirty(audioMix);
            UnityEditor.AssetDatabase.SaveAssets();
#endif
        }

        /// <summary>
        /// Dev Mode: set CurrentInspiration, clamped to [0, MaxInspiration].
        /// Always writes to pd.CurrentInspiration. When a CompositionSession is active,
        /// also routes to CompositionSession.DevSetCurrentInspiration so the live
        /// composition budget (read by the card-cost gate and composition UI) reflects
        /// the slider write. See SSoT_Dev_Mode §13.2.
        /// </summary>
        public void DevSetInspiration(int value)
        {
            var pd = GameManager.PersistentGameplayData;
            if (pd == null) return;

            int clamped = Mathf.Clamp(value, 0, pd.MaxInspiration);
            int before = pd.CurrentInspiration;
            pd.CurrentInspiration = clamped;

            bool sessionRouted = _session != null && _session.IsActive;
            if (sessionRouted)
                _session.DevSetCurrentInspiration(clamped);

            Debug.Log($"{DebugTag} <color=lime>[DevMode] DevSetInspiration " +
                $"before={before} → after={clamped} sessionRouted={(sessionRouted ? "Y" : "N")}</color>");
        }

        /// <summary>
        /// Dev Mode: set BandCohesion. No upper cap. Floor at 0.
        /// On reaching 0, dispatches LoseGig() per the symmetric-consequences principle
        /// (SSoT_Dev_Mode §13.2 / §13.3). LoseGig's Infinite-Turns suppression branch applies:
        /// OFF → triggers the loss panel; ON → logs suppression and continues the gig.
        /// Mirrors the natural Breakdown → Cohesion−1 → LoseGig path in MusicianBase.OnBreakdown.
        /// </summary>
        public void DevSetBandCohesion(int value)
        {
            var pd = GameManager.PersistentGameplayData;
            if (pd == null) return;
            pd.BandCohesion = Mathf.Max(0, value);
            if (pd.BandCohesion == 0) LoseGig();
        }

        /// <summary>
        /// Dev Mode: expose aggregate Flow stacks for UI readout.
        /// Sum across all live musicians' DamageUpFlat stacks — identical to the
        /// private GetTotalFlowStacks path used by scoring.
        /// </summary>
        public int TotalFlowStacks => GetTotalFlowStacks();

        /// <summary>
        /// Dev Mode: apply a Flow stack delta to every live musician's status container.
        /// Flow is song/band-scoped in gameplay terms (aggregated via GetTotalFlowStacks,
        /// reset via ResetSongScopedStatuses); editing it gig-wide means applying the
        /// same delta uniformly to each musician. StatusEffectContainer clamps ≤0 by
        /// auto-clearing, so negative deltas below 0 are safe.
        /// Resolves the "flow" SO via the first available StatusCatalogue.
        /// No-op if no musician has a catalogue assigned or the key is missing.
        /// </summary>
        public void DevAddFlowToAllMusicians(int delta)
        {
            if (delta == 0) return;
            if (CurrentMusicianCharacterList == null) return;

            StatusEffectSO flowSO = null;
            for (int i = 0; i < CurrentMusicianCharacterList.Count; i++)
            {
                var m = CurrentMusicianCharacterList[i];
                if (m == null || m.StatusCatalogue == null) continue;
                if (m.StatusCatalogue.TryGetByKey("flow", out flowSO) && flowSO != null)
                    break;
            }
            if (flowSO == null) return;

            for (int i = 0; i < CurrentMusicianCharacterList.Count; i++)
            {
                var m = CurrentMusicianCharacterList[i];
                if (m == null || m.Statuses == null) continue;

                // Pre-guard: skip Apply(-N) when stacks==0 to avoid spurious transient
                // instance creation + immediate clear (fires OnStatusCleared on an
                // entry that never really existed).
                if (delta < 0 && m.Statuses.GetStacks(CharacterStatusId.DamageUpFlat) <= 0)
                    continue;

                m.Statuses.Apply(flowSO, delta);
            }
        }
#endif

        // [SONG-PANEL-1 / F-SP1-6] Moved OUT of the ALWTTT_DEV block.
        //
        // S5f compile-gated the Dev SongHype WRAPPERS (DevAddSongHype / DevResetSongHype)
        // and swept this private helper in with them - but its other caller,
        // OnDebugSongHypeSliderChanged (the in-scene debug slider, guarded at RUNTIME by
        // GigDevSettingsSO.DebugSongHype), was never gated. Non-dev builds therefore had a
        // call to a method that did not exist. The method is PRIVATE: moving it out adds no
        // dev surface to a player build, which is what S5f was protecting. The public
        // wrappers stay inside the #if.
        /// <summary>
        /// [S3 D-S3-8=A] Absolute Dev set that ALSO fires stage-threshold crossings
        /// (venue VFX + SFX->Vibe bonus), restoring parity with the ±10% buttons.
        /// Both Dev SongHype sliders route here; prior to S3 they set the value
        /// directly and skipped crossing detection (Dev regression).
        /// </summary>
        private void DevSetSongHypeAbsolute(float value)
        {
            float max = meters != null ? meters.MaxSongHype : 0f;
            float beforeNorm = max <= 0f ? 0f : Mathf.Clamp01(_songHype / max);
            _songHype = Mathf.Clamp(value, 0f, max);
            float afterNorm = max <= 0f ? 0f : Mathf.Clamp01(_songHype / max);

            UpdateAudienceBeatIntensity();
            if (songHypeDebugSlider != null)
                songHypeDebugSlider.SetValueWithoutNotify(_songHype);

            EvaluateSongHypeThresholds(beforeNorm, afterNorm);
            OnSongHypeChanged01?.Invoke(SongHype01);
        }

        private struct AudienceVibeDelta
        {
            public int AudienceIndex;
            public int Delta;
            // [S10] Behind a tall member when the song ended. Paid anyway if that member
            // falls earlier in the same payout (front to back): see RunSongVibeResolution.
            public bool WasBlocked;
        }

        private List<AudienceVibeDelta> ComputeSongVibeDeltas(
            SongFeedbackContext enrichedSong)
        {
            var result = new List<AudienceVibeDelta>();
            if (CurrentAudienceCharacterList == null ||
                CurrentAudienceCharacterList.Count == 0)
                return result;

            int audienceCount = CurrentAudienceCharacterList.Count;

            // Aggregate impressions per audience member across all parts/loops
            var totalImpression = new float[audienceCount];
            var sampleCounts = new int[audienceCount];

            foreach (var part in enrichedSong.Parts)
            {
                var perAudience = part.AudienceLoopImpressions;
                if (perAudience == null) continue;

                foreach (var kv in perAudience)
                {
                    int index = kv.Key;
                    if (index < 0 || index >= audienceCount) continue;

                    var impressions = kv.Value;
                    if (impressions == null || impressions.Count == 0) continue;

                    foreach (var v in impressions)
                    {
                        totalImpression[index] += v;   // v is in [-2, 2]
                        sampleCounts[index] += 1;
                    }
                }
            }

            // Base vibe from final SongHype (0..maxSongHype → 0..maxVibeFromSongHype)
            int maxVibeFromHype = meters != null ? meters.MaxVibeFromSongHype : 0;
            float baseVibe = SongHype01 * maxVibeFromHype;

            // 3) Convert to per-audience vibe deltas
            for (int i = 0; i < audienceCount; i++)
            {
                var audience = CurrentAudienceCharacterList[i];
                if (audience == null) continue;
                // [S10] Blocked members are no longer dropped here: their delta is
                // computed like everyone's and the payout checks IsBlocked LIVE, so a
                // member uncovered when the tall one in front is convinced gets paid.
                bool wasBlocked = audience.IsBlocked;

                float avgImpression =
                    sampleCounts[i] > 0 ? totalImpression[i] / sampleCounts[i] : 0f; // [-2, 2]

                // [BIGNUM-1 / D-BN-10=A] §6.1 lives in ComputeLPart; the projection
                // calls the same function. Numerics unchanged (ST-BN-1 R1).
                int vibeDelta = ComputeLPart(baseVibe, avgImpression, out _);

                // [S5a/T4] Floor the L-part at 0 (no negative macro Vibe) but KEEP every
                // non-blocked member - even L==0 - so SFX-only members still pay out at
                // song end. Zero-total suppression now lives at the apply site in
                // RunSongVibeResolution (combined L+SFX <= 0 -> no event/FT).
                int lPart = Mathf.Max(0, vibeDelta);

                result.Add(new AudienceVibeDelta
                {
                    AudienceIndex = i,
                    Delta = lPart,
                    WasBlocked = wasBlocked
                });
            }

            return result;
        }

        public void ApplyBpmToStage(int partIndex, int bpm)
        {
            _currentBpm = bpm;

            // [BEAT-1 / D4=A] The C1 readout pulse no longer takes its tempo from here:
            // the beat grid announces tempo AND time signature from the played bytes
            // (MidiMusicManager.RunBeatGrid). The D-BN-3c push is retired.

            if (UseLogs)
                Debug.Log($"{DebugTag} [Gig] Part {partIndex} BPM resolved → {bpm}");

            // 1) Background pulse
            if (backgroundContainer != null)
            {
                backgroundContainer.SetBPM(bpm);
            }

            // 2) Band animators — [S5b / Item 3 / D-S5b-QUERY-HOME=A] gate the "playing"
            // animation to musicians who own a track in the part being played this loop.
            // Non-performers get the idle treatment (gentle sway, no jump, no particles)
            // so a silent musician doesn't read as "playing". The active set is recomputed
            // every loop, so a track added mid-loop animates on the same loop its stem
            // first re-renders.
            var activeMusicianIds = _session != null
                ? _session.GetMusicianIdsWithTrackInPart(partIndex)
                : null;

            foreach (var musician in CurrentMusicianCharacterList)
            {
                if (musician == null || musician.CharacterAnimator == null)
                    continue;

                var anim = musician.CharacterAnimator;
                var musicianId = musician.MusicianCharacterData != null
                    ? musician.MusicianCharacterData.CharacterId : null;

                bool performing = activeMusicianIds != null
                    && !string.IsNullOrEmpty(musicianId)
                    && activeMusicianIds.Contains(musicianId);

                // [B2.5 / #3] BPM broadcasts to body + sub-animators (everyone stays on clock).
                musician.BroadcastBPM(bpm);

                if (performing)
                {
                    anim.SetBeatAnimationEnabled(true);   // [S5b / D-S5b-IDLE] resume if previously stopped
                    anim.SkipEveryNBeats = 1;
                    anim.BeatOffsetBeats = UnityEngine.Random.Range(0f, 0.15f);
                    anim.JumpOnBeat = true;
                    anim.RotateOnBeat = false;
                    anim.EmitOnBeat = true;
                }
                else
                {
                    // [S5b / D-S5b-IDLE] Not performing this loop -> stop all beat motion
                    // and settle to rest pose (no sway, no particles). The master gate
                    // keeps the authored style intact for when this musician plays again.
                    anim.SetBeatAnimationEnabled(false);
                }
            }

            // 3) Audience animators – follow BPM, intensity handled by SongHype
            foreach (var audience in CurrentAudienceCharacterList)
            {
                if (audience == null || audience.CharacterAnimator == null)
                    continue;

                var anim = audience.CharacterAnimator;

                // [B2.5 / #3] BPM broadcasts to body + any sub-animators.
                audience.BroadcastBPM(bpm);
                anim.SkipEveryNBeats = 1;
                anim.BeatOffsetBeats = UnityEngine.Random.Range(0f, 0.15f);
            }
        }

        private void ResetStageToIdle() => ResetStageToIdle(includeBand: true);

        // [SONG-TAIL-1] Split so the tail can keep the band "playing" while the audience
        // goes idle. includeBand:true reproduces the previous body, in the same order.
        private void ResetStageToIdle(bool includeBand)
        {
            if (includeBand) ResetBandToIdle();
            ResetAudienceToIdle();
        }

        private void ResetBandToIdle()
        {
            if (backgroundContainer != null)
                backgroundContainer.SetBPM(0);

            int idleBpmLocal = presentation != null ? presentation.IdleBpm : 120;

            foreach (var musician in CurrentMusicianCharacterList)
            {
                if (musician == null || musician.CharacterAnimator == null)
                    continue;

                var anim = musician.CharacterAnimator;

                // [B2.5 / #3] BPM broadcasts to body + any sub-animators.
                musician.BroadcastBPM(idleBpmLocal);
                anim.SetBeatAnimationEnabled(true);   // [S5b / D-S5b-IDLE] resume idle sway between songs
                anim.SkipEveryNBeats = 2;
                anim.BeatOffsetBeats = UnityEngine.Random.Range(0.45f, 0.55f);
                anim.JumpOnBeat = false;
                anim.RotateOnBeat = true;
                anim.EmitOnBeat = false;
            }

        }

        private void ResetAudienceToIdle()
        {
            int idleBpmLocal = presentation != null ? presentation.IdleBpm : 120;
            // Audience back to their "idle" animation
            foreach (var audience in CurrentAudienceCharacterList)
            {
                if (audience == null || audience.CharacterAnimator == null)
                    continue;

                var anim = audience.CharacterAnimator;

                // [B2.5 / #3] BPM broadcasts to body + any sub-animators.
                audience.BroadcastBPM(idleBpmLocal);
                anim.SkipEveryNBeats = 2;
                anim.BeatOffsetBeats = UnityEngine.Random.Range(0.45f, 0.55f);

                anim.JumpOnBeat = false;   // hype jumping only during composition
                anim.RotateOnBeat = true;    // gentle idle sway
                anim.EmitOnBeat = false;

                // Reset hype multiplier so next song starts from rest
                anim.SetJumpIntensity01(0f);
            }
        }

        private void UpdateAudienceBeatIntensity()
        {
            if (CurrentAudienceCharacterList == null ||
                CurrentAudienceCharacterList.Count == 0)
                return;

            float t = SongHype01; // 0..1 based on current SongHype/maxSongHype
            var curve = presentation != null ? presentation.AudienceJumpIntensityCurve : null;
            float threshold = presentation != null ? presentation.AudienceJumpThreshold : 0.1f;

            float intensity = curve != null && curve.length > 0
                ? Mathf.Clamp01(curve.Evaluate(t))
                : t * t; // fallback: simple ease-in quadratic

            foreach (var audience in CurrentAudienceCharacterList)
            {
                if (audience == null || audience.CharacterAnimator == null)
                    continue;

                var anim = audience.CharacterAnimator;

                // Scale their jump height
                anim.SetJumpIntensity01(intensity);

                // They only actually “jump” when hype passes a threshold
                anim.JumpOnBeat = (intensity >= threshold);

                // Optionally: you could also turn on rotation/particles here
                // anim.RotateOnBeat = false;
                // anim.EmitOnBeat = false;
            }
        }

        // DEBUGGING
        private void SetupSongHypeDebugUI()
        {
            if (songHypeDebugSlider == null) return;

            songHypeDebugSlider.minValue = 0f;
            songHypeDebugSlider.maxValue = meters != null ? meters.MaxSongHype : 0f;
            songHypeDebugSlider.wholeNumbers = false;

            // Start synced to current hype
            songHypeDebugSlider.SetValueWithoutNotify(_songHype);

            // Avoid double-registering
            songHypeDebugSlider.onValueChanged.RemoveListener(OnDebugSongHypeSliderChanged);
            songHypeDebugSlider.onValueChanged.AddListener(OnDebugSongHypeSliderChanged);

            // Only visible when debug mode is ON
            songHypeDebugSlider.gameObject.SetActive(dev != null && dev.DebugSongHype);
        }

        private void OnDebugSongHypeSliderChanged(float value)
        {
            // Only override the game when debug mode is enabled
            if (dev == null || !dev.DebugSongHype) return;

            // [S3 D-S3-8=A] Route through the absolute Dev setter so dragging the
            // slider fires venue VFX crossings (parity with the ±10% buttons).
            DevSetSongHypeAbsolute(value);
        }

        private void SetupBandDebugElements()
        {
            if (CurrentMusicianCharacterList == null ||
                CurrentMusicianCharacterList.Count == 0)
                return;

            // Refresh repo once if we’re going to use it
            if ((dev != null && dev.DebugInstrumentPicker) && _instrumentRepo != null)
                _instrumentRepo.Refresh();

            foreach (var m in CurrentMusicianCharacterList)
            {
                if (m == null) continue;

                var canvas = m.BandCharacterCanvas;
                var profile = m.MusicianCharacterData?.Profile;

                if (canvas == null)
                    continue;

                // ------------------------------------------------------------------
                // 1) INSTRUMENT DEV (dropdowns) – controlled by debugInstrumentPicker
                // ------------------------------------------------------------------
                if ((dev != null && dev.DebugInstrumentPicker) && profile != null && _instrumentRepo != null)
                {
                    Debug.Log("<color=blue> I AM HERE </color>");

                    if (profile.IsPercussionist())
                    {
                        // Drummer: use percussion options
                        var percOptions = profile.GetDebugPercussionInstrumentOptions(_instrumentRepo);

                        canvas.SetupPercussionInstrumentDebugDropdown(
                            true,
                            percOptions,
                            chosen =>
                            {
                                m.DebugOverridePercussionInstrument = chosen;
                                m.DebugOverrideInstrument = null;

                                if (UseLogs)
                                {
                                    var label = chosen != null
                                        ? (!string.IsNullOrEmpty(chosen.InstrumentName)
                                            ? chosen.InstrumentName
                                            : chosen.name)
                                        : "None (random drums)";

                                    Debug.Log($"{DebugTag} [Dev] {m.CharacterName} debug percussion → {label}");
                                }
                            });
                    }
                    else
                    {
                        // Melodic musician: use melodic options
                        var melOptions = profile.GetDebugMelodicInstrumentOptions(m, _instrumentRepo);

                        canvas.SetupInstrumentDebugDropdown(
                            true,
                            melOptions,
                            chosen =>
                            {
                                m.DebugOverrideInstrument = chosen;
                                m.DebugOverridePercussionInstrument = null;

                                if (UseLogs)
                                {
                                    var label = chosen != null
                                        ? (!string.IsNullOrEmpty(chosen.InstrumentName)
                                            ? chosen.InstrumentName
                                            : chosen.name)
                                        : "None (random melodic)";

                                    Debug.Log($"{DebugTag} [Dev] {m.CharacterName} debug melodic → {label}");
                                }
                            });
                    }
                }
                else
                {
                    // Instrument debug OFF → hide dropdowns & clear overrides
                    canvas.SetupInstrumentDebugDropdown(false, null, _ => { });
                    canvas.SetupPercussionInstrumentDebugDropdown(false, null, _ => { });

                    m.DebugOverrideInstrument = null;
                    m.DebugOverridePercussionInstrument = null;
                }

                // ------------------------------------------------------------------
                // 2) VOLUME DEV (slider) – independent flag debugMusicianVolume
                // ------------------------------------------------------------------
                if (dev != null && dev.DebugMusicianVolume)
                {
                    float initial =
                        _musicianVolume01.TryGetValue(m.CharacterId, out var stored)
                            ? stored
                            : 1f;

                    canvas.SetupVolumeDebugSlider(
                        true,
                        v => OnMusicianVolumeSliderChanged(m, v),
                        initial);
                }
                else
                {
                    // Hide slider and detach callbacks
                    canvas.SetupVolumeDebugSlider(false, null, 1f);
                }
            }
        }


        private void ApplyDebugInstrumentOverridesToCompositionModel()
        {
            if (dev == null || !dev.DebugInstrumentPicker) return;
            if (compositionUI == null) return;

            var model = compositionUI.Model;
            if (model == null || model.parts == null) return;

            foreach (var part in model.parts)
            {
                if (part == null || part.tracks == null) continue;

                foreach (var track in part.tracks)
                {
                    if (track == null) continue;

                    var musician = CurrentMusicianCharacterList
                        .FirstOrDefault(m =>
                            m.MusicianCharacterData != null &&
                            m.MusicianCharacterData.CharacterId == track.musicianId);

                    if (musician == null) continue;

                    // Reset both first so we don't leak an old choice
                    track.overrideMelodicInstrument = null;
                    track.overridePercussionInstrument = null;

                    bool isPercTrack =
                        track.role == TrackRole.Rhythm
                        // optionally more roles:
                        // || track.role == TrackRole.Percussion
                        ;

                    if (isPercTrack && musician.DebugOverridePercussionInstrument != null)
                    {
                        track.overridePercussionInstrument =
                            musician.DebugOverridePercussionInstrument;
                    }
                    else if (musician.DebugOverrideInstrument != null)
                    {
                        track.overrideMelodicInstrument =
                            musician.DebugOverrideInstrument;
                    }
                }
            }
        }

        private float ComputeEffectiveMusicianVolume01(
            MusicianBase musician, float musicianVolume01)
        {
            float global = Mathf.Clamp01(_globalMusicVolume01);   // seeded from SO at gig start (§ApplyPersistedAudioMix)

            float instrument = 1f; // TODO: Get instrumentSO volume

            float final = global * musicianVolume01 * instrument;
            return Mathf.Clamp01(final);
        }

        /// <summary>
        /// M-AUDIO-MIX (D-VOL=B): load the persisted balance at gig start. Seeds the
        /// per-musician dict from AudioMixSettingsSO and pushes master SFX to AudioManager.
        /// Global is applied implicitly via ComputeEffectiveMusicianVolume01 (reads the SO).
        /// Per-musician channel CC is deferred to ReapplyMusicianMix at song start (channels
        /// are not owned yet at gig start).
        /// </summary>
        private void ApplyPersistedAudioMix()
        {
            if (audioMix != null)
            {
                _globalMusicVolume01 = audioMix.GlobalMusicVolume01;

                foreach (var m in CurrentMusicianCharacterList)
                {
                    if (m == null) continue;
                    _musicianVolume01[m.CharacterId] = audioMix.GetMusicianVolume01(m.CharacterId);
                }

                if (AudioManager.Instance != null)
                    AudioManager.Instance.SetSfxVolume01(audioMix.MasterSfxVolume01);

                if (UseLogs) Debug.Log(
                    $"{DebugTag} [AudioMix] Loaded balance: global={_globalMusicVolume01:0.00} " +
                    $"sfx={audioMix.MasterSfxVolume01:0.00} musicians={_musicianVolume01.Count}");
            }
            else if (UseLogs)
            {
                Debug.LogWarning(
                    $"{DebugTag} [AudioMix] No AudioMixSettingsSO wired; live mix works but will NOT " +
                    $"persist. global={_globalMusicVolume01:0.00} (default).");
            }
        }

        /// <summary>
        /// M-AUDIO-MIX: re-applies the current per-musician balance to the live channels.
        /// Called right after Play(song) once SetChannelOwners has run, so the
        /// persisted/dev balance lands on each song (the per-musician axis is not otherwise
        /// re-applied across song transitions).
        /// </summary>
        private void ReapplyMusicianMix()
        {
            if (MidiMusicManager == null) return;
            foreach (var m in CurrentMusicianCharacterList)
            {
                if (m == null) continue;
                float stored = _musicianVolume01.TryGetValue(m.CharacterId, out var v) ? v : 1f;
                MidiMusicManager.SetMusicianVolume01(
                    m.CharacterId, ComputeEffectiveMusicianVolume01(m, stored));
            }
        }

        private void OnMusicianVolumeSliderChanged(
            MusicianBase musician, float sliderValue)
        {
            if (musician == null || MidiMusicManager == null)
                return;

            sliderValue = Mathf.Clamp01(sliderValue);
            _musicianVolume01[musician.CharacterId] = sliderValue;

            float finalVol = ComputeEffectiveMusicianVolume01(musician, sliderValue);
            MidiMusicManager.SetMusicianVolume01(musician.CharacterId, finalVol);

            if (UseLogs)
                Debug.Log($"{DebugTag} [Dev] Volume slider for {musician.CharacterId} " +
                    $"slider={sliderValue:0.00} final={finalVol:0.00}");
        }

        // ── [CROWD-SFX-1 / D-CS1=B, D-CS4=A] Song verdict ──────────────────────────
        // The crowd judges the song once, in the SongEndPause gap (before the first
        // per-member +Vibe sting). It waits a short SCALED delay first: the last
        // loop's reactions fire in the same frame with up to sfxMaxJitter of stagger,
        // and a pause must freeze this wait like it freezes those jittered stings.
        private IEnumerator PublishSongVerdictDelayed(SongFeedbackContext songCtx)
        {
            float delay = flow != null ? flow.CrowdVerdictDelaySeconds : 0.35f;
            if (delay > 0f) yield return new WaitForSeconds(delay);

            float mean = ComputeSongMeanImpression(songCtx, out int members);
            float applauseAt = flow != null ? flow.CrowdApplauseAtMean : 0.5f;
            float booAt = flow != null ? flow.CrowdBooAtMean : -0.5f;
            int polarity = members == 0 ? 0
                : mean >= applauseAt ? 1
                : mean <= booAt ? -1
                : 0;

            Debug.Log($"{DebugTag} [CROWD-SFX-1] song verdict mean={mean:0.00} members={members} " +
                      $"polarity={polarity} (applause>={applauseAt:0.##}, boo<={booAt:0.##})");
            SensoryEventBus.Instance?.Publish(new SongVerdictEvent(mean, members, polarity));
        }

        // Mean, over members, of each member's average loop impression for the song:
        // the same per-member aggregation as ComputeSongVibeDeltas. Kept separate on
        // purpose: that function belongs to a closed milestone and drops blocked
        // members; the crowd reacts as a whole, blocked or convinced alike.
        private float ComputeSongMeanImpression(SongFeedbackContext songCtx, out int members)
        {
            members = 0;
            if (songCtx.PartCount == 0 || CurrentAudienceCharacterList == null) return 0f;
            int n = CurrentAudienceCharacterList.Count;
            if (n == 0) return 0f;

            var total = new float[n];
            var count = new int[n];
            foreach (var part in songCtx.Parts)
            {
                var perAudience = part.AudienceLoopImpressions;
                if (perAudience == null) continue;
                foreach (var kv in perAudience)
                {
                    if (kv.Key < 0 || kv.Key >= n || kv.Value == null) continue;
                    foreach (var v in kv.Value) { total[kv.Key] += v; count[kv.Key]++; }
                }
            }

            float sum = 0f;
            for (int i = 0; i < n; i++)
            {
                if (count[i] == 0) continue;
                sum += total[i] / count[i];
                members++;
            }
            return members > 0 ? sum / members : 0f;
        }

        private IEnumerator RunSongVibeResolution(SongFeedbackContext songCtx)
        {
            if (songCtx.PartCount == 0)
                yield break;

            float songEndPauseLocal = presentation != null ? presentation.SongEndPause : 3f;
            float barFillDelayLocal = presentation != null ? presentation.BarFillDelay : 3f;
            float perAudVibeDelayLocal = presentation != null ? presentation.PerAudienceVibeDelay : 1f;
            float flowMult = meters != null ? meters.FlowVibeMultiplier : 0f;

            yield return new WaitForSeconds(songEndPauseLocal);

            var deltas = ComputeSongVibeDeltas(songCtx);

            // [S5a/T3] Capture the banked SFX once; pay it flat per member, added AFTER
            // the Flow multiply (D-S5-SFX-SCALE=A: SFX bypasses Flow).
            int sfx = _pendingSfxVibe;

            if (UseVerboseLogs)   // [LOG-1] verbose: S5a is a closed milestone
                Debug.Log($"{DebugTag} [S5a-SMOKE] SONG-END begin: bankedSFX={sfx} " +
                    $"flowStacks={GetTotalFlowStacks()} SongHype01={SongHype01:F3} members={deltas.Count}");

            foreach (var entry in deltas)
            {
                // [TUT-R2b] El pago de Vibe por-miembro espera al cierre del
                // diálogo en pantalla (beat 9 salta en el primer miembro).
                yield return new WaitUntil(() => !TutorialModalGate.IsActive);

                var audience = CurrentAudienceCharacterList[entry.AudienceIndex];
                if (audience == null) continue;

                // [S10] Tall-member cascade: the payout runs front to back and a convinced
                // member re-runs RecalculateAudienceObstructions (OnConvinced), so a member
                // behind a tall one that just fell is no longer blocked here.
                if (audience.IsBlocked)
                {
                    Debug.Log($"[S10] Fin de canción | '{audience.CharacterId}' sigue tapado por un Alto: 0 Vibe");
                    continue;
                }
                if (entry.WasBlocked)
                    Debug.Log($"[S10] Fin de canción | '{audience.CharacterId}' quedó descubierto (cayó el Alto de delante): cobra su Vibe");

                // L-part (SongHype x impressionFactor), pre-Flow, from ComputeSongVibeDeltas.
                int lPart = entry.Delta;

                // Flow amplifies the L-part only; SFX is flat.
                int flowStacks = lPart > 0 ? GetTotalFlowStacks() : 0;
                int lAfterFlow = ApplyFlowToLPart(lPart);

                // [S5a/T3] Single combined delta = Flow(L) + flat SFX (D1=A: one cyan number).
                int finalDelta = lAfterFlow + sfx;

                // [S11 / D23=A] The loops already paid part of it.
                int s11Paid = S11VibePaid(audience);
                if (s11Paid > 0)
                {
                    Debug.Log($"[S11] Vibe por loop: '{audience.CharacterId}' cobra al final {Mathf.Max(0, finalDelta - s11Paid)} " +
                              $"(la canción paga {finalDelta}; ya recibió {s11Paid} durante los loops).");
                    finalDelta -= s11Paid;
                }

                // [S5a/T4] Zero-total suppression (was inside ComputeSongVibeDeltas).
                // Preserves event<->FT parity: no event/FT when nothing lands.
                if (finalDelta <= 0)
                {
                    if (UseVerboseLogs)   // [LOG-1] verbose: S5a is a closed milestone
                        Debug.Log($"{DebugTag} [S5a-SMOKE] SONG-END   i={entry.AudienceIndex} " +
                            $"'{audience.CharacterId}' L={lPart} +SFX{sfx} = 0 (no Vibe, skipped)");
                    continue;
                }

                // [BIGNUM-1r / D-BN-14=A] Drop this member's ghost segment NOW: the real
                // bar lerps down through it in the next line. Members earlier in the
                // loop have already paid; later ones keep their ghost until their turn.
                audience.AudienceCharacterCanvas?.ClearPredictedVibe();
                // combined delta to 0 (single gate point; L and SFX blocked together).
                int appliedDelta = audience.AudienceStats.ApplyIncomingVibe(
                    audience.Statuses, finalDelta, duration: barFillDelayLocal);

                // FT (D1=A): cyan "+{applied} Vibe" - applied total already includes SFX.
                // The "(Flow xM)" suffix (flowStacks>0) describes the L-part's boost; it
                // slightly over-implies for the SFX portion - accepted for the demo (the
                // readout/telegraph carry the precise L vs SFX split).
                float displayMult = flowStacks > 0 ? 1f + (flowStacks * flowMult) : 0f;
                var vibeEvt = new SongEndVibeEvent(
                    audience, entry.AudienceIndex, audience.CharacterId,
                    lPart, finalDelta, appliedDelta,
                    flowStacks,
                    flowStacks > 0 ? displayMult : 1f,
                    blockedByIndifference: appliedDelta <= 0 && finalDelta > 0);

                SensoryEventBus.Instance?.Publish(vibeEvt);

                if (UseVerboseLogs)   // [LOG-1] verbose: S5a is a closed milestone
                    Debug.Log($"{DebugTag} [S5a-SMOKE] SONG-END   i={entry.AudienceIndex} " +
                        $"'{audience.CharacterId}' L={lPart} " +
                        $"flowx{(flowStacks > 0 ? displayMult : 1f):F2}->{lAfterFlow} " +
                        $"+SFX{sfx} intended={finalDelta} applied={appliedDelta} " +
                        $"indiff={(appliedDelta <= 0 && finalDelta > 0)}");

                yield return new WaitForSeconds(barFillDelayLocal);

                // TODO: Animate Vibe bar, emote, SFX, etc

                yield return new WaitForSeconds(perAudVibeDelayLocal);
            }

            BalanceTrace.EndSong(BalanceMembers());   // [BAL-1]
        }

        // [BAL-1] Foto del público para el registro de balance.
        private List<BalanceTrace.MemberState> BalanceMembers()
        {
            var list = new List<BalanceTrace.MemberState>();
            if (CurrentAudienceCharacterList == null) return list;
            for (int i = 0; i < CurrentAudienceCharacterList.Count; i++)
            {
                var a = CurrentAudienceCharacterList[i];
                if (a == null || a.Stats == null) continue;
                list.Add(new BalanceTrace.MemberState
                {
                    name = a.AudienceCharacterData != null ? a.AudienceCharacterData.CharacterName : a.CharacterId,
                    index = i,
                    remaining = a.Stats.CurrentVibe,
                    max = a.Stats.MaxVibe,
                    convinced = a.Stats.IsConvinced,
                    blocked = a.IsBlocked
                });
            }
            return list;
        }

        // [S5a/T6] Live running average impression for one audience member across the
        // current song: closed parts (_gigPartsForCurrentSong) + the open part
        // (_audienceLoopImpressionsByPart). Mirrors the song-end aggregation in
        // ComputeSongVibeDeltas but reads live state, so the telegraph converges to the
        // song-end delta by the last loop boundary. Neutral (0) when no samples yet.
        public float GetLiveAvgImpression(int audienceIndex)
        {
            float sum = 0f;
            int count = 0;

            foreach (var part in _gigPartsForCurrentSong)
            {
                if (part.AudienceLoopImpressions == null) continue;
                if (part.AudienceLoopImpressions.TryGetValue(audienceIndex, out var list)
                    && list != null)
                {
                    foreach (var v in list) { sum += v; count++; }
                }
            }

            foreach (var kv in _audienceLoopImpressionsByPart)
            {
                if (kv.Value != null
                    && kv.Value.TryGetValue(audienceIndex, out var list)
                    && list != null)
                {
                    foreach (var v in list) { sum += v; count++; }
                }
            }

            return count > 0 ? sum / count : 0f;
        }

        // [BIGNUM-1 / D-BN-10=A] The §6.1 impression step, written ONCE. Song end
        // (ComputeSongVibeDeltas) and the projection (RefreshVibeProjection →
        // BuildVibeProjection) both call this; the two cannot drift. Returns
        // round(baseVibe × factor), NOT floored — callers floor at 0 where §6.1 says so.
        // The clamp is a no-op for song end (a mean of [−2,2] samples is in [−2,2]) and
        // matches what the projection already did in S5a.
        private static int ComputeLPart(float baseVibe, float avgImpression, out float impressionFactor)
        {
            avgImpression = Mathf.Clamp(avgImpression, -2f, 2f);
            impressionFactor = 1f + (avgImpression * 0.25f);   // [-2,2] → [0.5,1.5]
            return Mathf.RoundToInt(baseVibe * impressionFactor);
        }

        // [BIGNUM-1 / D-BN-4] Reference magnitude for the C1 readout: mean MaxVibe of
        // the members still to convince (falls back to all members; 0 with no crowd).
        // Presentation-only; nothing reads it for gameplay.
        private float AverageUnconvincedMaxVibe()
        {
            if (CurrentAudienceCharacterList == null) return 0f;
            float sum = 0f, sumAll = 0f;
            int n = 0, nAll = 0;
            foreach (var a in CurrentAudienceCharacterList)
            {
                if (a == null || a.Stats == null) continue;
                sumAll += a.Stats.MaxVibe; nAll++;
                if (a.Stats.IsConvinced) continue;
                sum += a.Stats.MaxVibe; n++;
            }
            if (n > 0) return sum / n;
            return nAll > 0 ? sumAll / nAll : 0f;
        }

        // [BIGNUM-1 / D-BN-2=A + D-BN-8=B] One member's projected song-end Vibe, walked
        // with the SAME three functions the payout uses: ComputeLPart (§6.1),
        // ApplyFlowToLPart (§7.1) and AudienceCharacterStats.PreviewIncomingVibe (the
        // gate: Indifference → 0, then Captivated). IsBlocked is excluded UPSTREAM at
        // song end (ComputeSongVibeDeltas skips the member), so Final = 0 there whatever
        // the gate says. Nothing here mutates state.
        private VibeProjection BuildVibeProjection(int index, AudienceCharacterBase aud,
            float baseVibe, int sfxPart, bool blocked)
        {
            var p = new VibeProjection();
            p.HypeBase = baseVibe;
            p.Sfx = sfxPart;
            p.Blocked = blocked;
            p.Uncovered = aud.IsBlocked && !blocked;
            p.AvgImpression = Mathf.Clamp(GetLiveAvgImpression(index), -2f, 2f);

            // §6.1 — same function as ComputeSongVibeDeltas, floored at 0 like there.
            p.LAfterImpression = Mathf.Max(0,
                ComputeLPart(baseVibe, p.AvgImpression, out p.ImpressionFactor));

            // §7.1 — same function as RunSongVibeResolution (L only; SFX flat, after).
            p.FlowStacks = p.LAfterImpression > 0 ? GetTotalFlowStacks() : 0;
            p.FlowMult = p.FlowStacks > 0 ? 1f + p.FlowStacks * FlowVibeMultiplier : 1f;
            p.LAfterFlow = ApplyFlowToLPart(p.LAfterImpression);
            p.Subtotal = Mathf.Max(0, p.LAfterFlow + sfxPart - S11VibePaid(aud));   // [S11 / D23=A] what is left

            // The gate — same code path as the payout, minus the AddVibe.
            var stats = aud.Stats;
            var gate = stats != null
                ? stats.PreviewIncomingVibe(aud.Statuses, p.Subtotal)
                : new IncomingVibePreview(p.Subtotal, p.Subtotal, 0, 0, 1f);
            p.IndifferenceStacks = gate.IndifferenceStacks;
            // [INDIF-1] With stacks, the gate's answer for ONE hit is 0, but the song pays in
            // several: count the instalments the stacks will eat and gate the rest.
            if (stats != null && gate.IndifferenceStacks > 0 && p.Subtotal > 0)
            {
                int through = S11ThroughIndifference(p.LAfterFlow + sfxPart, S11VibePaid(aud),
                    gate.IndifferenceStacks, out p.IndifferenceBlocked);
                gate = stats.PreviewIncomingVibe(aud.Statuses, through, ignoreIndifference: true);
            }
            p.CaptivatedStacks = gate.CaptivatedStacks;
            p.CaptivatedMult = gate.CaptivatedMult;
            p.Final = p.Blocked ? 0 : gate.Applied;
            p.Indifferent = p.IndifferenceStacks > 0 && p.Final <= 0;

            p.TargetCurrentVibe = stats != null ? stats.CurrentVibe : 0;
            p.Ko = stats != null && !stats.IsConvinced
                && p.Final > 0 && p.Final >= p.TargetCurrentVibe;
            p.Magnitude01 = p.TargetCurrentVibe > 0
                ? Mathf.Clamp01((float)p.Final / p.TargetCurrentVibe) : 0f;

            p.Tier = (p.Blocked || p.Indifferent) ? VibeEffectiveness.Immune
                   : p.AvgImpression > 0.0001f ? VibeEffectiveness.SuperEffective
                   : p.AvgImpression < -0.0001f ? VibeEffectiveness.NotVeryEffective
                   : VibeEffectiveness.Normal;
            return p;
        }

        // [BIGNUM-1 / D-BN-12=A] A status landing on an audience member (Wink →
        // Captivated, Cool Dude → Indifference, Earworm) refreshes the projection NOW,
        // not one loop late. Owner is set on the container by CharacterBase (TUT-R2).
        private void OnStatusAppliedForProjection(StatusAppliedEvent e)
        {
            if (!_vibeProjectionActive) return;
            if (e.Source == null || !(e.Source.Owner is AudienceCharacterBase)) return;
            RefreshVibeProjection("status");
        }

        // [S5a/T3+T11] Flow amplifies the L-part only (SFX stays flat). Shared by the
        // song-end payout and the C3 projection so the two cannot drift.
        private int ApplyFlowToLPart(int lPart)
        {
            if (lPart <= 0) return lPart;
            int flowStacks = GetTotalFlowStacks();
            if (flowStacks <= 0) return lPart;
            float flowMult = meters != null ? meters.FlowVibeMultiplier : 0f;
            return Mathf.RoundToInt(lPart * (1f + flowStacks * flowMult));
        }

        // [S5a/T8+T11] Loop-boundary projection refresh: C1 global "L + SFX" readout +
        // per-enemy C2 effectiveness / C3 projected number. Called at each loop
        // resolution, at SFX stage crossings, and at song start. Not per-frame.
        private void RefreshVibeProjection(string reason)
        {
            int maxVibeFromHype = meters != null ? meters.MaxVibeFromSongHype : 0;
            float baseVibe = SongHype01 * maxVibeFromHype;   // volatile L (band-wide)
            int lPart = Mathf.RoundToInt(baseVibe);
            int sfxPart = _pendingSfxVibe;                   // banked SFX (monotonic)

            // [BIGNUM-1 / D-BN-4] Magnitude is RELATIVE to the crowd in front of the
            // player: 1.0 = "one average unconvinced member's worth of Vibe this song".
            float avgMaxVibe = AverageUnconvincedMaxVibe();
            float magnitude01 = avgMaxVibe > 0f
                ? Mathf.Clamp01((lPart + sfxPart) / avgMaxVibe) : 0f;
            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetVibeReadout(lPart, sfxPart, magnitude01,
                    SongHype01, avgMaxVibe);

            // [LEGIB-1a] Acceptance check: what the preview promised for the last
            // card played vs what the loop end actually shows.
            if (reason == "loop" && _previewPromisedBigNum >= 0)
            {
                int real = lPart + sfxPart;
                Debug.Log($"{DebugTag} [LEGIB-1a] CHECK prometido={_previewPromisedBigNum} " +
                    $"real={real} -> {(real == _previewPromisedBigNum ? "OK" : "DISTINTO")}" +
                    (_overloadFactorThisLoop > 1f ? " (hubo OVERLOAD: no se previsualiza)" : ""));
                _previewPromisedBigNum = -1;
            }

            // [LEGIB-1a] The readout was just rewritten: re-apply the card preview
            // on top (the card may still be under the pointer as the loop turns).
            _previewShownDef = null;
            ApplyCardPreview();

            if (UseVerboseLogs)   // [LOG-1] verbose: S5a is a closed milestone
                Debug.Log($"{DebugTag} [S5a-SMOKE] PROJ ({reason}) readout L={lPart} " +
                    $"SFX={sfxPart} N={lPart + sfxPart} SongHype01={SongHype01:F3}");

            if (CurrentAudienceCharacterList == null) return;

            // [S10] Blocking is walked front to back like the payout: a tall member
            // projected to fall (Ko) no longer covers the members behind it.
            bool coveredFromHere = false;
            for (int i = 0; i < CurrentAudienceCharacterList.Count; i++)
            {
                var aud = CurrentAudienceCharacterList[i];
                if (aud == null || aud.AudienceCharacterCanvas == null) continue;

                // [BIGNUM-1 / D-BN-2=A, D-BN-8=B] One implementation, two surfaces: the
                // projection walks the SAME steps as the song-end payout, gate included
                // (Indifference → 0, Captivated amplification), via BuildVibeProjection.
                // The S5a "mirrors song-end math" copy of §6.1 is gone (D-BN-10=A).
                bool blockedAtPayout = coveredFromHere && !aud.IsTall;
                var proj = BuildVibeProjection(i, aud, baseVibe, sfxPart, blockedAtPayout);
                if (aud.IsTall && aud.Stats != null && !aud.Stats.IsConvinced && !proj.Ko)
                    coveredFromHere = true;
                if (proj.Uncovered && reason == "loop")
                    Debug.Log($"[S10] Proyección | '{aud.CharacterId}' tapado ahora, pero el Alto de delante cae: proyecta {proj.Final}");

                aud.AudienceCharacterCanvas.SetVibeTelegraph(
                    in proj,
                    showNumber: presentation == null || presentation.ShowVibeProjectedNumbers,
                    showLabel: presentation == null || presentation.ShowVibeEffectivenessLabels);

                if (UseVerboseLogs)   // [LOG-1] verbose: S5a is a closed milestone
                    Debug.Log($"{DebugTag} [S5a-SMOKE] PROJ ({reason})   i={i} " +
                        $"'{aud.CharacterId}' tier={proj.Tier} projected={proj.Final} " +
                        $"avg={proj.AvgImpression:F2} blocked={proj.Blocked} indiff={proj.Indifferent} " +
                        $"capt={proj.CaptivatedStacks} ko={proj.Ko}");
            }
        }

        // [S5a] Hide the per-enemy telegraph between songs / during the audience turn.
        private void HideVibeProjection()
        {
            if (CurrentAudienceCharacterList == null) return;
            foreach (var aud in CurrentAudienceCharacterList)
                if (aud != null && aud.AudienceCharacterCanvas != null)
                    aud.AudienceCharacterCanvas.HideVibeTelegraph();


            // [BIGNUM-1] Readout and status hook go quiet with the telegraph.
            _vibeProjectionActive = false;
            if (UIManager != null && UIManager.GigCanvas != null)
            {
                UIManager.GigCanvas.ClearVibeReadoutPreview();   // [LEGIB-1a]
                UIManager.GigCanvas.SetVibeReadoutVisible(false);
            }
            _previewShownDef = null;
            _previewPromisedBigNum = -1;
            _previewShownCombo = null;
            SetComboOutlines(null, null);   // [COMBOS-1]
            TrackEntryMarks.Clear();        // [S10]
        }

        // ── [COMBOS-1] Combos de banda ───────────────────────────────────────
        // D1: cuenta quién ENTRA a la vez en el loop, no quién termina tocando. Cada
        //     entrada vale su mejor «mano»: si entra la banda entera de golpe, solo
        //     «¡Toda la banda!» (el bonus de LEGIB-1a, mismo valor); si no, las parejas
        //     con nombre que entran juntas.
        // D2: Capas. Cada loop de la canción con al menos una entrada multiplica lo que
        //     suma el loop por f (1.º ×1, 2.º ×f, 3.º ×f²…), acumulado toda la canción;
        //     el loop final del Finisher lo cobra («GRAN CIERRE»).
        //     [ECON-3 / D53=B, D55=A] La cadena es de loops SEGUIDOS: un loop sin entradas
        //     cobra ×1 y la devuelve a 0. El loop final (el solo) la mantiene sin alargarla.
        // Todo se calcula dentro de ComputeLoopHypeDelta: la previsión y el pago son la
        // misma función (LEGIB-1a, previsto = real).
        public const string ComboTag = "[COMBOS-1]";
        private const string ComboFullBand = ComboHands.FullBandName;
        private static readonly Color ComboOutlineColor = new Color(1f, 0.62f, 0.15f, 1f);

        private sealed class ComboEval
        {
            public readonly List<string> HandNames = new List<string>();
            public readonly List<int> HandBonus = new List<int>();
            public readonly List<List<string>> HandMusicians = new List<List<string>>();
            public bool ExtendsChain;     // en este loop entra al menos un músico
            public int ChainLoops;        // loops con entrada en la canción, este incluido
            public float Multiplier = 1f; // Capas
            public bool FinalLoop;        // loop final (Finisher)
            public readonly List<string> Entering = new List<string>(); // [S10] quién entra en el loop

            public int HandBonusBigNum { get { int s = 0; foreach (var b in HandBonus) s += b; return s; } }

            public void Clear()
            {
                HandNames.Clear(); HandBonus.Clear(); HandMusicians.Clear(); Entering.Clear();
                ExtendsChain = false; ChainLoops = 0; Multiplier = 1f; FinalLoop = false;
            }

            public bool HasHand(string name) => HandNames.Contains(name);
        }

        private readonly ComboEval _comboRest = new ComboEval();
        private readonly ComboEval _comboCard = new ComboEval();
        private readonly ComboEval _comboPaid = new ComboEval();
        private readonly ComboEval _comboScratch = new ComboEval();
        private readonly ComboEval _comboNextRest = new ComboEval();   // [BAL-1 / D45=B] loop siguiente, sin la carta
        private readonly List<string> _comboIds = new List<string>();
        private readonly List<TrackRole> _comboRoles = new List<TrackRole>();
        private readonly HashSet<string> _comboOutlined = new HashSet<string>();
        private readonly HashSet<string> _comboOutlineWanted = new HashSet<string>();
        private bool _comboTableOpen;
        private int _comboIconsAsset;   // [ECON-3] 0 sin mirar · 1 hay caras de músicos · -1 no

        private int ComboPairBonus =>
            meters == null ? 0 : DevTuning.Int(DevTuning.Keys.ComboPair, meters.ComboPairBonusBigNum);
        // [ECON-3 / D57] Bases por tamaño de la mano; el nivel de cada mano suma encima.
        private int ComboTrioBase => meters == null ? 0 : DevTuning.Int(DevTuning.Keys.ComboTrio, 3);
        private int ComboFullBandBase =>
            meters == null ? 0 : DevTuning.Int(DevTuning.Keys.ComboFullBand, meters.FullBandBonusBigNum);
        private readonly List<TrackRole> _comboSounding = new List<TrackRole>();
        private float ComboLayersStep =>
            meters == null ? 1f : Mathf.Max(1f, DevTuning.Float(DevTuning.Keys.ComboLayers, meters.LayersMultiplierStep));

        private static string FormatMult(float m) =>
            "×" + m.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        private void EvaluateCombos(in LoopFeedbackContext ctx, ComboEval ev)
        {
            ev.Clear();
            if (_session == null || meters == null) return;

            _session.GetLoopEntries(ctx.Tracks, _comboIds, _comboRoles, out _, out _);
            ev.Entering.AddRange(_comboIds);   // [S10] the track list marks these rows

            // [ECON-3 / D57] Una mano por loop: la combinación EXACTA de quién suena, y solo
            // si en el loop entra alguien. Antes (COMBOS-1 / D46) las parejas se sumaban entre
            // sí y bastaba con que sonaran dentro de un grupo mayor; ahora batería + bajo +
            // acordes es «Instrumental», no «Sección rítmica». Cada mano vale según su nivel,
            // así que una mano mayor puede pagar menos que una menor bien subida: es la
            // decisión que se busca (revierte «jugar más nunca paga menos» de D46).
            if (_comboIds.Count > 0 && ctx.Tracks != null)
            {
                var ids = new List<string>();
                _comboSounding.Clear();
                foreach (var t in ctx.Tracks)
                {
                    if (string.IsNullOrEmpty(t.MusicianId)) continue;
                    if (!ids.Contains(t.MusicianId)) ids.Add(t.MusicianId);
                    if (!_comboSounding.Contains(t.Role)) _comboSounding.Add(t.Role);
                }

                // La banda completa manda, tenga el tamaño que tenga (LEGIB-1a).
                if (ComboFullBandBase > 0 && _session.FullBandEnteredThisLoop(ctx.Tracks, out _))
                    AddHand(ev, ComboFullBand, ComboHands.Bonus(ComboHands.FullBandId, ComboFullBandBase), ids);
                else
                {
                    var hand = ComboHands.Find(_comboSounding);
                    int baseBonus = hand == null ? 0 : (hand.Roles.Length >= 3 ? ComboTrioBase : ComboPairBonus);
                    if (hand != null && baseBonus > 0)
                        AddHand(ev, hand.Name, ComboHands.Bonus(hand.Id, baseBonus), ids);
                }
            }

            // Capas.
            // [ECON-3 / D53=B, D55=A] Solo multiplica el loop donde entra alguien; sin entradas,
            // cadena 0 y ×1. El loop final mantiene la cadena que traía (el solo del Finisher).
            ev.ExtendsChain = _comboIds.Count > 0;
            ev.ChainLoops = _session.LayerChainForLoop(ctx.Tracks);
            ev.Multiplier = ev.ChainLoops <= 1 ? 1f : Mathf.Pow(ComboLayersStep, ev.ChainLoops - 1);
            ev.FinalLoop = _session.EvaluatedLoopIsBonus;   // [ECON-3] también en la previsión del loop siguiente
        }

        private static void AddHand(ComboEval ev, string name, int bonus, List<string> ids)
        {
            ev.HandNames.Add(name);
            ev.HandBonus.Add(bonus);
            ev.HandMusicians.Add(ids);
        }

        // Una línea para la etiqueta del Big Num: las manos y el multiplicador.
        private string ComboLine(ComboEval ev, ComboEval exceptHandsOf)
        {
            var parts = new List<string>();
            for (int i = 0; i < ev.HandNames.Count; i++)
                if (exceptHandsOf == null || !exceptHandsOf.HasHand(ev.HandNames[i]))
                    parts.Add($"{ev.HandNames[i]} +{ev.HandBonus[i]}");
            bool showMult = ev.Multiplier > 1f
                && (exceptHandsOf == null || ev.Multiplier > exceptHandsOf.Multiplier + 1e-4f);
            if (showMult)
                parts.Add(ev.FinalLoop ? $"GRAN CIERRE {FormatMult(ev.Multiplier)}" : $"CAPAS {FormatMult(ev.Multiplier)}");
            // [S10] One row each (playtest 26-nov): the hands with their +X, then the multiplier.
            return parts.Count == 0 ? null : string.Join("\n", parts);
        }

        // [BAL-1] Los combos cobrados, en el idioma de la pantalla.
        private string BalanceComboText(ComboEval ev)
        {
            var parts = new List<string>();
            for (int i = 0; i < ev.HandNames.Count; i++)
                parts.Add($"{ev.HandNames[i]} +{ev.HandBonus[i]}");
            if (ev.Multiplier > 1f)
                parts.Add($"{(ev.FinalLoop ? "GRAN CIERRE" : "CAPAS")} {FormatMult(ev.Multiplier)} (cadena {ev.ChainLoops})");
            return string.Join(" · ", parts);
        }

        private string DescribeCombos(ComboEval ev)
        {
            var hands = new List<string>();
            for (int i = 0; i < ev.HandNames.Count; i++)
                hands.Add($"{ev.HandNames[i]} +{ev.HandBonus[i]} ({string.Join("+", ev.HandMusicians[i])})");
            return $"manos=[{string.Join(", ", hands)}] entra={(ev.ExtendsChain ? "sí" : "no")} " +
                   $"cadena={ev.ChainLoops} mult={FormatMult(ev.Multiplier)}{(ev.FinalLoop ? " LOOP FINAL" : "")}";
        }

        // [COMBOS-1 / D3] Contornos: los músicos de las manos que la carta completaría.
        private void SetComboOutlines(ComboEval cardEv, ComboEval restEv)
        {
            _comboOutlineWanted.Clear();
            if (cardEv != null)
                for (int i = 0; i < cardEv.HandNames.Count; i++)
                    if (restEv == null || !restEv.HasHand(cardEv.HandNames[i]))
                        foreach (var id in cardEv.HandMusicians[i]) _comboOutlineWanted.Add(id);

            if (_comboOutlineWanted.SetEquals(_comboOutlined)) return;
            var band = CurrentMusicianCharacterList;
            if (band != null)
                foreach (var m in band)
                {
                    if (m == null || m.SpriteOutline == null || m.MusicianCharacterData == null) continue;
                    bool on = _comboOutlineWanted.Contains(m.MusicianCharacterData.CharacterId);
                    m.SpriteOutline.SetComboHighlight(on, ComboOutlineColor);
                }
            _comboOutlined.Clear();
            _comboOutlined.UnionWith(_comboOutlineWanted);
            if (_comboOutlined.Count > 0)
                Debug.Log($"{DebugTag} {ComboTag} CONTORNO: {string.Join(", ", _comboOutlined)}");
        }

        private MusicianBase FindMusician(string id)
        {
            var band = CurrentMusicianCharacterList;
            if (band == null || string.IsNullOrEmpty(id)) return null;
            foreach (var m in band)
                if (m != null && m.MusicianCharacterData != null && m.MusicianCharacterData.CharacterId == id) return m;
            return null;
        }

        // [COMBOS-1 / D3] Al cobrar: nombre de cada mano sobre sus músicos y el
        // multiplicador que vuela al Big Num. Llamar ANTES de AddSongHype.
        private void AnnounceCombosAtPayout(ComboEval ev, float hypeDelta)
        {
            Debug.Log($"{DebugTag} {ComboTag} PAGO: {DescribeCombos(ev)} ΔHype={hypeDelta:F1}");

            for (int i = 0; i < ev.HandNames.Count; i++)
            {
                Debug.Log($"[ECON-3] Combo cobrado: {ev.HandNames[i]} +{ev.HandBonus[i]} " +
                          $"({ev.HandMusicians[i].Count} músico(s) sonando)");
                _session?.RecordComboHand(ev.HandNames[i]);
                var m = ev.HandMusicians[i].Count > 0 ? FindMusician(ev.HandMusicians[i][0]) : null;
                if (m != null && m.TextSpawnRoot != null && FxManager.Instance != null)
                    FxManager.Instance.SpawnFloatingText(m.TextSpawnRoot,
                        $"{ev.HandNames[i]} +{ev.HandBonus[i]}", new Vector2(0.4f, 1.4f), ComboOutlineColor);
            }

            // [COMBOS-1] Lo que suma el combo (el «+2» de las manos y el ×N de Capas) vuela
            // al Big Num al cobrarse: así se ve que se suma AL ACABAR EL LOOP, no al jugar.
            int handTotal = 0;
            for (int i = 0; i < ev.HandBonus.Count; i++) handTotal += ev.HandBonus[i];
            bool mult = ev.Multiplier > 1f && hypeDelta > 0f;
            if ((handTotal > 0 || mult) && UIManager != null && UIManager.GigCanvas != null)
            {
                Vector3 from = Vector3.zero;
                int n = 0;
                var band = CurrentMusicianCharacterList;
                if (band != null)
                    foreach (var m in band)
                        if (m != null && m.TextSpawnRoot != null) { from += m.TextSpawnRoot.position; n++; }
                if (n > 0) from /= n;
                string label = handTotal > 0 ? $"+{handTotal}" : "";
                if (mult)
                    label += (label.Length > 0 ? " " : "") +
                             (ev.FinalLoop ? $"GRAN CIERRE {FormatMult(ev.Multiplier)}" : FormatMult(ev.Multiplier));
                UIManager.GigCanvas.PlayComboAbsorb(label, from);
            }
        }

        // ── [COMBOS-1 / D3] Tabla de combos (C), como la de manos de Balatro ──
        private void TickComboTable()
        {
            if (Input.GetKeyDown(KeyCode.C) && !ALWTTT.UI.TextEntryGate.IsTyping)
            {
                _comboTableOpen = !_comboTableOpen;
                Debug.Log($"{DebugTag} {ComboTag} Tabla de combos {(_comboTableOpen ? "abierta" : "cerrada")}");
                RefreshComboTable();
            }
        }

        private void RefreshComboTable()
        {
            var canvas = UIManager != null ? UIManager.GigCanvas : null;
            if (canvas == null) return;
            if (!_comboTableOpen) { canvas.SetComboTable(false, null); return; }

            // Quién toca cada rol en esta banda (por las cartas de composición del mazo).
            // Los Finisher no cuentan: no abren pista y su rol de payload es el de por
            // defecto (Overload de Conito salía como «ritmo»). Si dos músicos tienen
            // cartas del mismo rol (bajo de Conito y de Sibi), salen los dos con «/».
            // [ECON-3 / D57] Se muestran con su cara (sprite asset «musicos», S10); sin él, el nombre.
            if (_comboIconsAsset == 0)
                _comboIconsAsset = Resources.Load<TMPro.TMP_SpriteAsset>(
                    (TMPro.TMP_Settings.defaultSpriteAssetPath ?? "Sprite Assets/") + "musicos") != null ? 1 : -1;
            bool icons = _comboIconsAsset == 1;
            var whoByRoleList = new Dictionary<TrackRole, List<string>>();
            var deck = GameManager.PersistentGameplayData?.CurrentCompositionCards;
            var band = CurrentMusicianCharacterList;
            if (deck != null && band != null)
                foreach (var card in deck)
                {
                    if (card == null || card.IsFinisher || !card.RequiresFixedPerformer) continue;
                    var role = card.CompositionPayload?.TrackAction?.role;
                    if (role == null) continue;
                    foreach (var m in band)
                        if (m != null && m.MusicianCharacterData != null
                            && m.MusicianCharacterData.CharacterType == card.FixedPerformerType)
                        {
                            if (!whoByRoleList.TryGetValue(role.Value, out var names))
                                whoByRoleList[role.Value] = names = new List<string>();
                            string nm = icons
                                ? $"<sprite=\"musicos\" name=\"mus_{m.MusicianCharacterData.CharacterId}\">"
                                : m.MusicianCharacterData.CharacterName;
                            if (!names.Contains(nm)) names.Add(nm);
                            break;
                        }
                }
            var whoByRole = new Dictionary<TrackRole, string>();
            foreach (var kv in whoByRoleList) whoByRole[kv.Key] = string.Join("/", kv.Value);

            float step = ComboLayersStep;
            int chain = _session != null && _session.IsActive ? _session.EntryLoopsThisSong : 0;
            float multNow = chain <= 1 ? 1f : Mathf.Pow(step, chain - 1);

            string Count(string hand)
            {
                int c = _session != null ? _session.ComboHandCount(hand) : 0;
                return c == 0 ? "—" : (c == 1 ? "1 vez" : $"{c} veces");
            }
            string Value(string id, int baseBonus)
            {
                int lv = ComboHands.Level(id);
                return $"+{ComboHands.Bonus(id, baseBonus)}" + (lv > 1 ? $" <size=70%>nv {lv}</size>" : "");
            }
            // [ECON-3 / D57] Dos columnas: parejas a la izquierda; tríos y banda a la derecha.
            // Cada celda: quién (caras), nombre, lo que vale y las veces cobrado en la canción.
            string Cell(int x, string who, string name, string value, string song, bool possible) =>
                (possible ? "" : "<alpha=#55>") +
                $"<pos={x}%>{(icons && who.Length > 0 ? $"<size=55%>{who}</size>" : who)}<pos={x + (x == 0 ? 10 : 13)}%>{name}<pos={x + 32}%>{value}<pos={x + 40}%>{song}" +
                (possible ? "" : "<alpha=#FF>");
            string HandCell(int x, ComboHands.Def hand)
            {
                bool ok = true;
                var who = new List<string>();
                foreach (var r in hand.Roles)
                {
                    if (whoByRole.TryGetValue(r, out var w)) who.Add(w); else ok = false;
                }
                int baseBonus = hand.Roles.Length >= 3 ? ComboTrioBase : ComboPairBonus;
                return Cell(x, ok ? string.Join(icons ? "" : "+", who) : "—", hand.Title,
                    Value(hand.Id, baseBonus), Count(hand.Name), ok && baseBonus > 0);
            }
            const int RightX = 51;
            const string Dim = "<alpha=#99><size=80%>", Undim = "</size><alpha=#FF>";

            var pairs = new List<ComboHands.Def>();
            var trios = new List<ComboHands.Def>();
            foreach (var hand in ComboHands.All) (hand.Roles.Length >= 3 ? trios : pairs).Add(hand);

            var sb = new System.Text.StringBuilder();
            sb.Append("<size=120%><b>COMBOS</b></size>   ").Append(Dim).Append("(C para cerrar)   " +
                      "El combo del loop es quién suena, exactamente. Se cobra cuando entra alguien.").Append(Undim).Append("\n\n");
            sb.Append($"<b>PAREJAS<pos={RightX}%>TRÍOS</b>\n");
            int full = ComboFullBandBase;
            int rows = Mathf.Max(pairs.Count, trios.Count + 2);
            for (int i = 0; i < rows; i++)
            {
                if (i < pairs.Count) sb.Append(HandCell(0, pairs[i]));
                if (i < trios.Count) sb.Append(HandCell(RightX, trios[i]));
                else if (i == trios.Count) sb.Append($"<pos={RightX}%><b>BANDA COMPLETA</b>");
                else if (i == trios.Count + 1)
                    sb.Append(Cell(RightX, "", ComboHands.FullBandTitle, Value(ComboHands.FullBandId, full),
                        Count(ComboFullBand), full > 0));
                sb.Append('\n');
            }
            sb.Append("\n<b>MULTIPLICADORES</b>\n");
            sb.Append(Cell(0, "", "Capas", FormatMult(step),
                chain == 0 ? "—" : $"cadena {chain} · {FormatMult(multNow)}", step > 1f));
            sb.Append(Cell(RightX, "", "Gran cierre", "Capas",
                _session != null && _session.CurrentLoopIsBonus ? FormatMult(multNow) : "—", step > 1f)).Append('\n');
            sb.Append(Dim).Append(
                $"Capas: {FormatMult(step)} en el 2.º loop seguido con alguien nuevo, {FormatMult(step * step)} en el 3.º… " +
                "Un loop sin entradas la corta. El solo del Finisher la mantiene.").Append(Undim);

            canvas.SetComboTable(true, sb.ToString());
        }

        // ── [LEGIB-1a] Big Num forecast: «Y → Z» ────────────────────────────
        // [D6=A] Y = the Big Num now; Z = at the end of THIS loop, at rest or with
        // the hovered/held card (reverses the first cut, where Y was "loop end
        // without the card": with the arrow always on, Y must be the fact on screen).
        // Both run the payout's own steps (ComputeLoopHypeDelta, SongHype clamp,
        // venue-SFX banking). Known gap, declared: Overload is NOT predicted —
        // it is decided at loop end and the play itself can feed it (Voltage).
        private CardDefinition _previewDef;          // card under the pointer (input)
        private MusicianBase _previewTarget;         // who would play it (input)
        private CardDefinition _previewShownDef;     // card whose «Y → Z» is on screen
        private int _previewShownY = -1, _previewShownZ = -1;
        private int _previewPromisedBigNum = -1;     // resting Z in force (loop-end CHECK)
        private string _previewShownCombo;           // [COMBOS-1] combo line on screen

        /// <summary>
        /// [LEGIB-1a] Called by HandController whenever the hovered/held card or its
        /// target changes. Null clears. Cheap when nothing changed.
        /// </summary>
        public void SetCardPreview(CardDefinition def, MusicianBase target)
        {
            if (def == _previewDef && target == _previewTarget) return;
            _previewDef = def;
            _previewTarget = target;
            ApplyCardPreview();
        }

        // [LEGIB-1a / D6=A] A loop just started: the part's loop-start keys are fresh,
        // so the resting forecast can be computed for it.
        private void OnCompositionLoopStarted()
        {
            _previewShownDef = null;
            ApplyCardPreview();
            RefreshComboTable();   // [COMBOS-1]

            // [ECON-2] Empieza el loop final: todos los Finisher en cola estallan a la vez
            // (sus solos ya se renderizaron; aquí van sus efectos y su cartel).
            if (_session != null && _session.CurrentLoopIsBonus)
            {
                var finishers = _session.TakeFinishersForFinalLoop();
                if (finishers.Count > 0)
                {
                    bool atStart = InspirationRules.Active.finisherEffectsAtFinalLoopStart;
                    Debug.Log($"{InspirationRules.Tag} Loop final: estallan {finishers.Count} Finisher " +
                        $"[{string.Join(", ", finishers.Select(f => f.Def != null ? f.Def.DisplayName : "?"))}]" +
                        (atStart ? "" : " (sus efectos ya se aplicaron al jugarlos)"));
                    foreach (var f in finishers)
                    {
                        SpawnFinisherBanner(f.Musician, f.Def);
                        if (atStart) RunFinisherEffects(f.Def, f.Musician, "loop final");
                    }
                    // [S11 / D3=B] The Gran Final's solo starts: the camera goes to its musician.
                    if (finishers[0].Musician != null)
                        RequestZoom(finishers[0].Musician.transform, S11ZoomMoment.GranFinal);
                }
            }
        }

        // ─── [ECON-2] Finisher ───────────────────────────────────────────

        /// <summary>
        /// [ECON-2] Los efectos del Finisher (Vibe, estados, robar...) por el mismo
        /// pipeline que las cartas de acción (CardBase.RunEffects), así publican los
        /// mismos eventos (la onda psíquica de Sibi incluida). El loop extra no: ya
        /// se concedió al jugar la carta.
        /// </summary>
        private void RunFinisherEffects(CardDefinition def, MusicianBase performer, string when)
        {
            if (def == null || def.Payload == null || def.Payload.Effects == null
                || def.Payload.Effects.Count == 0) return;
            Debug.Log($"{InspirationRules.Tag} Efectos de '{def.DisplayName}' ({when}), " +
                $"{def.Payload.Effects.Count} efecto(s).");
            StartCoroutine(CardBase.RunEffects(def, performer, null,
                CurrentAudienceCharacterList, CurrentMusicianCharacterList,
                skipBonusLoop: true));
        }

        private void SpawnFinisherBanner(MusicianBase musician, CardDefinition def)
        {
            if (FxManager.Instance == null || musician == null
                || musician.TextSpawnRoot == null) return;
            FxManager.Instance.SpawnFloatingText(
                musician.TextSpawnRoot,
                $"{GameText.CardName(def)}!",
                new Vector2(0f, 1.3f),
                new Color(0.35f, 0.95f, 1f));     // cian: el marco Finisher de Matías
        }

        /// <summary>[ECON-2 / D5] «+N★» de color sobre el músico que jugó la composición.</summary>
        public void ShowInspirationGainFloater(MusicianBase musician, int amount)
        {
            if (amount <= 0 || FxManager.Instance == null || musician == null
                || musician.TextSpawnRoot == null) return;
            FxManager.Instance.SpawnFloatingText(
                musician.TextSpawnRoot,
                $"+{amount}{ALWTTT.UI.SongCompositionUI.StarGlyph(null)}",
                new Vector2(0.5f, 1.0f),
                new Color(1f, 0.82f, 0.2f));      // dorado: la ★
        }

        /// <summary>
        /// [ECON-2] Aplica a la partida las reglas de Inspiración (máximo, ★ por loop,
        /// guardar entre canciones). Los valores originales del asset se recuerdan la
        /// primera vez, para que «-1 = asset» funcione aunque se cambie en vivo.
        /// </summary>
        public void ApplyInspirationRulesToRun()
        {
            var pd = GameManager != null ? GameManager.PersistentGameplayData : null;
            if (pd == null) return;
            var r = InspirationRules.Active;

            // Foto de los valores del asset, una vez por partida (pd nuevo = run nuevo).
            if (!ReferenceEquals(_rulesSnapshotPd, pd))
            {
                _rulesSnapshotPd = pd;
                _assetMaxInspiration = pd.MaxInspiration;
                _assetInspirationPerLoop = pd.InspirationPerLoop;
                _assetKeepBetween = pd.KeepInspirationBetweenTurns ? 1 : 0;
            }

            pd.MaxInspiration = r.maxInspirationOverride >= 0 ? r.maxInspirationOverride : _assetMaxInspiration;
            pd.InspirationPerLoop = r.inspirationPerLoopOverride >= 0 ? r.inspirationPerLoopOverride : _assetInspirationPerLoop;
            pd.KeepInspirationBetweenTurns =
                (r.keepBetweenSongsOverride >= 0 ? r.keepBetweenSongsOverride : _assetKeepBetween) > 0;

            if (pd.CurrentInspiration > pd.MaxInspiration)
                AdjustInspiration(pd.MaxInspiration - pd.CurrentInspiration);

            Debug.Log($"{InspirationRules.Tag} Reglas aplicadas a la partida: máx={pd.MaxInspiration} " +
                $"porLoop={pd.InspirationPerLoop} guardarEntreCanciones={pd.KeepInspirationBetweenTurns} " +
                $"(asset: {_assetMaxInspiration}/{_assetInspirationPerLoop}/{_assetKeepBetween}).");
        }

        /// <summary>[ECON-2] Línea de estado para F12 ▸ Inspiración.</summary>
        public string FinisherStatusForDev()
        {
            if (_session == null || !_session.IsActive) return "sin canción sonando";
            return $"Finisher esta canción: {_session.FinishersPlayedThisSong} · en cola: " +
                   $"{_session.PendingFinishers.Count} · último loop: {(_session.IsFinalLoopRunning ? "sí" : "no")}" +
                   $"{(_session.CurrentLoopIsBonus ? " · LOOP FINAL" : "")}";
        }

        /// <summary>[ECON-2] Repinta las cartas de la mano (coste y ★ efectivos) tras
        /// cambiar las reglas en F12.</summary>
        public void DevRefreshHandCardFaces()
        {
            var hand = DeckManager != null && DeckManager.HandController != null
                ? DeckManager.HandController.Hand : null;
            if (hand == null) return;
            foreach (var c in hand)
                if (c != null && c.CardDefinition != null) c.SetCard(c.CardDefinition, c.IsPlayable);
        }

        private static object _rulesSnapshotPd;
        private static int _assetMaxInspiration = -1;
        private static int _assetInspirationPerLoop = -1;
        private static int _assetKeepBetween = -1;


        // Big Num as the readout shows it now (same formula as RefreshVibeProjection).
        private int CurrentBigNum()
        {
            int maxVibeFromHype = meters != null ? meters.MaxVibeFromSongHype : 0;
            return Mathf.RoundToInt(SongHype01 * maxVibeFromHype) + _pendingSfxVibe;
        }

        // [LEGIB-1a / D6=A] «Y → Z» is always on while a loop runs. Y = Big Num now.
        // Z = at the end of the loop now playing: at rest, with what is already played
        // (also in the final loop, where no card can be played but the loop still
        // pays); with a playable composition card hovered/held, as if it were played.
        // The resting Z is the promise the loop-end CHECK compares against, every loop.
        private void ApplyCardPreview()
        {
            var canvas = UIManager != null ? UIManager.GigCanvas : null;
            if (canvas == null) return;

            // [COMBOS-1] Antes de Play también: lo que se monta suena en el loop 1 y
            // allí se cobra. Se enseña el Big Num para que la previsión se vea.
            bool prePlay = _session != null && _session.IsBuildingBeforePlay;
            if (prePlay && !_vibeProjectionActive)
                canvas.SetVibeReadoutVisible(presentation == null || presentation.ShowVibeReadout);
            LoopFeedbackContext restCtx = default;
            bool restOk = (_vibeProjectionActive || prePlay) && _session != null
                && _session.TryBuildCurrentLoopContext(out restCtx);
            if (!restOk)
            {
                // Between loops / no song: plain number. The pending promise is kept
                // (the loop-end CHECK reads it right after this, on reason "loop").
                canvas.ClearVibeReadoutPreview();
                _previewShownDef = null;
                _previewShownY = _previewShownZ = -1;
                SetComboOutlines(null, null);   // [COMBOS-1]
                TrackEntryMarks.Clear();        // [S10]
                return;
            }

            int y = CurrentBigNum();
            int zRest = PreviewBigNumAtLoopEnd(restCtx, out string restBonus, _comboRest);
            _previewPromisedBigNum = zRest;
            // [S10] Track list: the rows that enter this loop, and the combo each one completes.
            TrackEntryMarks.Set(_comboRest.Entering, _comboRest.HandNames, _comboRest.HandMusicians);

            var def = _previewDef;
            LoopFeedbackContext withCard = default, withoutCard = default;
            string changeNote = null;
            bool cardOk = def != null && def.IsComposition
                && EvaluateCardPlayability(def) == UnplayableReason.None
                && _session.TryBuildCardPreviewLoopContexts(def, _previewTarget,
                       out withoutCard, out withCard, out changeNote);

            int z = zRest;
            string bonusNote = restBonus;
            // [BAL-1 / D45=B] Con un loop sonando, la carta no cambia este loop: suena y paga
            // en el siguiente. Z sigue siendo la promesa de este loop y debajo se lee lo que la
            // carta sumará al siguiente. Antes de Play no cambia nada: la carta suena en el loop 1.
            bool nextLoop = cardOk && _session.CardPreviewIsNextLoop;
            string comboLine = null;
            if (nextLoop)
            {
                float maxHype = meters != null ? meters.MaxSongHype : 0f;
                float restDelta = (dev != null && dev.DebugSongHype)
                    ? 0f : ComputeLoopHypeDelta(restCtx, out _, out _, _comboScratch);
                float savedHype = _songHype;
                int zWithout, zWith;
                _session.BeginNextLoopPreview();
                try
                {
                    _songHype = Mathf.Clamp(savedHype + restDelta, 0f, maxHype);
                    zWithout = PreviewBigNumAtLoopEnd(withoutCard, out _, _comboNextRest);
                    zWith = PreviewBigNumAtLoopEnd(withCard, out bonusNote, _comboCard);
                }
                finally
                {
                    _songHype = savedHype;
                    _session.EndNextLoopPreview();
                }
                int gain = zWith - zWithout;
                string hands = ComboLine(_comboCard, _comboNextRest);
                comboLine = $"SIGUIENTE LOOP {(gain >= 0 ? "+" : "")}{gain}" + (hands != null ? "\n" + hands : "");
                SetComboOutlines(_comboCard, _comboNextRest);
            }
            else
            {
                if (cardOk) z = PreviewBigNumAtLoopEnd(withCard, out bonusNote, _comboCard);

                // [COMBOS-1 / D3] Lo que la carta añade (manos nuevas, más Capas) y, en reposo,
                // lo que el loop ya tiene. Los músicos de las manos nuevas se encienden.
                comboLine = cardOk ? ComboLine(_comboCard, _comboRest) : null;
                if (comboLine == null) comboLine = ComboLine(_comboRest, null);
                SetComboOutlines(cardOk ? _comboCard : null, _comboRest);
            }

            var shownDef = cardOk ? def : null;
            bool changed = shownDef != _previewShownDef || y != _previewShownY || z != _previewShownZ
                || comboLine != _previewShownCombo;
            _previewShownDef = shownDef;
            _previewShownY = y;
            _previewShownZ = z;
            _previewShownCombo = comboLine;
            canvas.SetVibeReadoutPreview(y, z, cardOk && !nextLoop, comboLine);
            if (changed && comboLine != null)
                Debug.Log($"{DebugTag} {ComboTag} PREVIEW combo: «{comboLine.Replace("\n", " / ")}» | " +
                    $"{(cardOk ? "carta " + DescribeCombos(_comboCard) + " | " : "")}reposo {DescribeCombos(_comboRest)}");

            if (!changed) return;
            if (cardOk)
                Debug.Log($"{DebugTag} [LEGIB-1a]{(nextLoop ? " [BAL-1] SIGUIENTE LOOP" : "")} PREVIEW '{def.DisplayName}' " +
                    $"by '{(_previewTarget != null ? _previewTarget.CharacterName : "-")}': " +
                    $"ahora {y}, al acabar el loop {zRest} -> {z} con la carta" +
                    (changeNote != null ? $" | cambio: {changeNote}" : "") +
                    (bonusNote != null ? $" | bonus: {bonusNote}" : ""));
            else
                Debug.Log($"{DebugTag} [LEGIB-1a] REPOSO: ahora {y}, al acabar el loop {z}" +
                    (bonusNote != null ? $" | bonus: {bonusNote}" : ""));
        }

        // The Big Num the loop-end refresh will show if this loop is scored with
        // ctx: same delta, same clamp, same SFX gate as AddSongHypeCore → readout.
        private int PreviewBigNumAtLoopEnd(in LoopFeedbackContext ctx, out string bonusNote,
            ComboEval combos = null)
        {
            bonusNote = null;
            combos?.Clear();
            float delta = (dev != null && dev.DebugSongHype)
                ? 0f : ComputeLoopHypeDelta(ctx, out _, out bonusNote, combos);   // AddSongHype's guard

            float max = meters != null ? meters.MaxSongHype : 0f;
            float before = max <= 0f ? 0f : Mathf.Clamp01(_songHype / max);
            float afterHype = Mathf.Clamp(_songHype + delta, 0f, max);
            float after = max <= 0f ? 0f : Mathf.Clamp01(afterHype / max);

            int maxVibeFromHype = meters != null ? meters.MaxVibeFromSongHype : 0;
            int lPart = Mathf.RoundToInt(after * maxVibeFromHype);
            return lPart + _pendingSfxVibe + PreviewSfxBankedOnRise(before, after);
        }

        // Mirror of EvaluateSongHypeThresholds + FireSongHypeStage + ApplySfxBonusVibe
        // without side effects: which stages this rise would cross, and how much
        // Vibe the unlocked ones would bank.
        private int PreviewSfxBankedOnRise(float before, float after)
        {
            if (presentation == null || after <= before) return 0;
            var pd = GameManager != null ? GameManager.PersistentGameplayData : null;
            int stage = _songHypeStage, banked = 0;
            for (int s = 1; s <= 3; s++)
            {
                float t = s == 1 ? presentation.SongHypeStage1Threshold
                        : s == 2 ? presentation.SongHypeStage2Threshold
                        : presentation.SongHypeStage3Threshold;
                if (stage < s && after >= t && before < t)
                {
                    stage = s;
                    if (pd != null && pd.IsSfxStageUnlocked(s))
                        banked += Mathf.Max(0, Mathf.RoundToInt(presentation.GetSfxBonusVibe(s)));
                }
            }
            return banked;
        }

        /// <summary>
        /// [TUT-REDESIGN-B / D-TUTB-7=C] True cuando no queda ningún miembro sin
        /// convencer. Lista vacía = false: una gig sin público no es una victoria,
        /// es una escena mal configurada, y declararla ganada escondería el fallo.
        /// </summary>
        private bool AllAudienceConvinced()
        {
            if (CurrentAudienceCharacterList == null ||
                CurrentAudienceCharacterList.Count == 0) return false;

            foreach (var a in CurrentAudienceCharacterList)
            {
                if (a == null || a.Stats == null) return false;
                if (!a.Stats.IsConvinced) return false;
            }
            return true;
        }

        private void ResolveGigOutcomeAndEnd()
        {
            bool win = true;
            foreach (var audienceCharacter in CurrentAudienceCharacterList)
            {
                if (!audienceCharacter.Stats.IsConvinced)
                {
                    win = false;
                    break;
                }
            }

            BalanceTrace.EndGig(win, win ? null : GigLossCause.UnconvincedAfterFinalSong.ToString());   // [BAL-1]
            SensoryEventBus.Instance?.Publish(new GigOutcomeEvent(win,
                win ? GigLossCause.None : GigLossCause.UnconvincedAfterFinalSong));

            if (win) WinGig();
            else LoseGig();
        }

        #region Context Menus

        [ContextMenu("Debug/Force Win (Return Immediately)")]
        private void DebugForceWin_ReturnImmediately()
        {
            ReturnToMap(true);
        }

        [ContextMenu("Debug/Force Lose (Return Immediately)")]
        private void DebugForceLose_ReturnImmediately()
        {
            ReturnToMap(false);
        }

        [ContextMenu("Debug/Win (Normal Flow)")]
        private void DebugWin_NormalFlow()
        {
            WinGig();
        }

        [ContextMenu("Debug/Lose (Normal Flow)")]
        private void DebugLose_NormalFlow()
        {
            LoseGig();
        }

        #endregion
    }
}