using ALWTTT.Cards;
using ALWTTT.Cards.Effects;
using ALWTTT.Characters.Band;
using ALWTTT.Enums;
using ALWTTT.Interfaces;
using ALWTTT.Managers;
using ALWTTT.UI;
using Melanchall.DryWetMidi.MusicTheory;
using MidiGenPlay;
using MidiGenPlay.Composition;
using MidiGenPlay.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;

namespace ALWTTT.Music
{
    public class CompositionSession
    {
        public enum CompositionState
        {
            Idle,                   // Not in a jam session
            BuildingCurrentPart,    // Player is building the first (or current) part before any playback
            PlayingCurrentPart,     // A confirmed part is currently playing in loop
            BuildingNextPart,       // While the current part is looping, player is drafting the next part
            Ended                   // Jam is over
        }
        private CompositionState _state = CompositionState.Idle;
        public CompositionState State => _state;

        private ICompositionContext _ctx;
        private JamRules _rules;
        private MidiGenPlayConfig _settings;
        private System.Random _rng;

        // [S5g / MGP-ALWTTT-SEED-1 / D-S5gb-2=B] Per-song render seed. Run-entropy:
        // each song (Begin→End) gets one seed; every render within the song reuses
        // it (same seed ⇒ same palette picks ⇒ mid-song re-renders stay harmonically
        // stable, replacing the accidental stability the constant defaultSeed gave).
        private int? _songSeed;

#if ALWTTT_DEV
        // Dev pin for reproducible songs / ST-S5gb-1 fixed-seed runs. Set before
        // Begin(); null = normal run entropy. Dev-tab wiring deferred (SSoT_Dev_Mode).
        public static int? DevPinnedSongSeed = null;
        // [MGP-REPRO-1] Pin from GigDevSettings (set by GigManager before Begin).
        // Lower precedence than the F12 field.
        public static int? DevAssetPinnedSongSeed = null;
#endif

        private bool _isPlaying;
        private int _currentPartIndex = -1;
        private int _loopsTotalForPart;
        private int _loopsRemainingForPart;

        // ─── [R5-d] Bonus loops ──────────────────────────────────────────
        // _bonusLoopsPendingForPart: granted but NOT yet started. It is the
        // term that keeps IsFinalLoopRunning from flipping mid-loop (D-R5-23=A):
        // a grant raises _loopsRemainingForPart and this counter together, so
        // their difference — the count of ordinary loops left — is unchanged.
        private int _bonusLoopsPendingForPart;
        private int _bonusLoopsGrantedForPart;   // cap bookkeeping, per part
        private bool _currentLoopIsBonus;        // the loop now playing
        private bool _lastFinishedLoopWasBonus;  // frozen for LoopFinished subscribers
        private bool _bonusSoloRequested;        // solo asked for on the pending loop(s)
        private float _bonusSoloDuck01 = 1f;     // duck level carried from the grant

        // ─── [ECON-2] Finisher ───────────────────────────────────────────
        // Los Finisher jugados en el último loop esperan aquí. Todos suenan en el
        // MISMO loop final: el primero lo concede, los demás se suman como solistas.
        // El render del loop final los lee (solos); GigManager los recoge en
        // LoopStarted para disparar sus efectos (TakeFinishersForFinalLoop).
        public readonly struct PendingFinisher
        {
            public readonly ALWTTT.Cards.CardDefinition Def;
            public readonly MusicianBase Musician;
            public PendingFinisher(ALWTTT.Cards.CardDefinition def, MusicianBase musician)
            { Def = def; Musician = musician; }
        }
        private readonly List<PendingFinisher> _pendingFinishers = new();
        private readonly Dictionary<MusicianTrackKey, string> _soloStyleByKey = new();
        private int _finishersPlayedThisSong;
        private bool _finisherGrantedBonusThisPart;

        /// <summary>[ECON-2] Finisher en cola para el loop final (solo lectura).</summary>
        public IReadOnlyList<PendingFinisher> PendingFinishers => _pendingFinishers;
        public int FinishersPlayedThisSong => _finishersPlayedThisSong;

        /// <summary>[R5-d] True while the loop currently playing is a bonus loop.</summary>
        public bool CurrentLoopIsBonus => _currentLoopIsBonus;

        /// <summary>[R5-d] Whether the loop that JUST finished was a bonus loop.
        /// Frozen at the top of HandleLoopFinished, so it is stable for every
        /// LoopFinished subscriber (GigManager's Seam-C suppression reads it).</summary>
        public bool LastFinishedLoopWasBonus => _lastFinishedLoopWasBonus;


        private int _currentInspiration;
        private int _perLoopInspirationCurrentPart;
        private int _buildingPartInspirationPerLoop;

        private float _loopStartTime;
        private float _loopDurationSeconds;

        public event Action<LoopFeedbackContext> LoopFinished;
        /// <summary>[LEGIB-1a / D6=A] A loop just started playing (after the loop-start
        /// track keys were captured). GigManager re-forecasts the Big Num here.</summary>
        public event Action LoopStarted;
        // [SINGER-1] Raised once per loop, immediately before PlayRaw, carrying the
        // loop's stems + musical context so the singer can arm from the melody stem.
        public event Action<ALWTTT.Music.Voice.SingerLoopContext> LoopPlaybackStarting;

        // [VOZ-2 / D6 = B] Voice palettes of the part's melody cards, by musician (the card
        // that produced each Melody/Lead track). Null when no melody card carries one.
        private Dictionary<string, ALWTTT.Music.Voice.VoiceStylePaletteSO> CollectVoicePalettes(int partIndex)
        {
            var parts = _ctx?.CompositionUI?.Model?.parts;
            if (parts == null || partIndex < 0 || partIndex >= parts.Count || parts[partIndex] == null) return null;
            Dictionary<string, ALWTTT.Music.Voice.VoiceStylePaletteSO> map = null;
            foreach (var tr in parts[partIndex].tracks)
            {
                if (tr == null || string.IsNullOrEmpty(tr.musicianId)) continue;
                if (tr.role != TrackRole.Melody && tr.role != TrackRole.Lead) continue;
                var card = tr.sourceCardDefinition;
                var pal = card != null ? card.CompositionPayload?.TrackAction?.voicePalette : null;
                if (pal == null) continue;
                map ??= new Dictionary<string, ALWTTT.Music.Voice.VoiceStylePaletteSO>();
                map[tr.musicianId] = pal;
            }
            return map;
        }
        public event Action<PartFeedbackContext> PartFinished;
        public event Action<SongFeedbackContext> SongFinished;

        public class PartCache
        {
            public byte[] mergedBytes;
            public float seconds;
            public int resolvedBpm;
            // [S11 / D20=C] BPM before a tempo card invalidated the entry; the
            // next render steps from it instead of re-rolling freely.
            public int stepFromBpm;
            // [DBG-C1] Re-keyed on (musicianId, TrackRole) end-to-end. A
            // musician holding two role-tracks holds two independent entries.
            public Dictionary<MusicianTrackKey, byte[]> stemsByTrack = new();
            public Dictionary<MusicianTrackKey, MIDIInstrumentSO> resolvedMelInstByTrack = new();
            public Dictionary<MusicianTrackKey, MIDIPercussionInstrumentSO>
                resolvedPercInstByTrack = new();
            // [JAM-3 / D3] Tonality/root THESE bytes rendered in (post-adoption,
            // post-JAM-2). A session-cache hit replays them without rendering, and the
            // per-loop cfg is rebuilt from the model, so only the entry knows the
            // sounding mode. False on a fresh/invalidated entry ⇒ fall back to cfg.
            public bool hasRenderedTonality;
            public Tonality renderedTonality;
            public NoteName renderedRoot;
#if ALWTTT_DEV
            // [DBG-C2] DevOverrideStamp captured when this entry was rendered.
            // Compared at loop start; mismatch ⇒ invalidate + re-render.
            public int devOverrideStamp;
#endif
        }

        private readonly Dictionary<int, PartCache> _partCache = new();

        // [JAM-1 / MGP-MEL-1b P7 / D-R3C-2=A] Per-part shared harmony carried
        // forward so a card joining an ongoing jam ACCOMPANIES it instead of
        // rewriting it. Values are runtime SO clones from MidiMusicManager —
        // never assets, never serialized, never written to disk. Per-song
        // lifetime: cleared in Begin()/End() alongside _partCache.
        private readonly Dictionary<int, ChordProgressionData> _jamProgressionByPart = new();

        // [JAM-1] Tonality/root at the moment each progression was captured.
        // Comparing this against the CURRENT model is how we detect "the
        // incoming card moved the tonality" without enumerating effect types.
        private readonly Dictionary<int, (Tonality ton, NoteName root)> _jamTonalitySnapByPart = new();

        // [JAM-2 / F-JAM-SCALE-SPLIT] Tonality/root the captured harmony ACTUALLY
        // RENDERED IN. Deliberately a SECOND field, not a replacement for the
        // snapshot above: that one tracks the MODEL and answers "did the player
        // move the key since we captured?"; this one tracks the RENDER and answers
        // "what mode did these chords sound in?". The two diverge whenever a
        // Backing card adopts — adoption mutates the per-render PartConfig and
        // never the model (verified O1), so the model reads Ionian while the
        // chords are Lydian. Collapsing them into one field would break the
        // move-detection guard.
        private readonly Dictionary<int, (Tonality ton, NoteName root)> _jamRenderedTonalityByPart = new();
        // [JAM-3 / D2] WHERE the jam's harmony came from: the Backing bundle's
        // progressionOverride, else its progressionPalette, else null (host
        // default / procedural). Decides WHETHER a new Backing card accompanies
        // (no source of its own, or the SAME source: "same card, same
        // progression") or leads (a DIFFERENT source). A third axis, separate
        // from the two tonality maps on purpose: they answer "did the key move?"
        // and "what mode did it sound in?"; this answers "is it the same music?".
        // Carried forward unchanged across imposed (RenderOverride) renders.
        private readonly Dictionary<int, UnityEngine.Object> _jamHarmonySourceByPart = new();

        // [B1 / #7.1 / D-F=γ] Session-level instrument pin maps. Keyed on
        // "musicianId|role". Populated after each successful render with the
        // resolved Instrument / PercussionInstrument. Consumed before each
        // render to keep the same musician's voice consistent across style
        // changes (Major → Minor, Waltz → some other Rhythm style, etc.)
        // within the same song. Per-song lifetime: reset in Begin() / End().
        //
        // Skipped when the UI TrackEntry has an explicit instrument override
        // (overrideMelodicInstrument / overridePercussionInstrument != null);
        // those cards honor the explicit SO. Type-override cards
        // (hasOverrideInstrumentType=true) do pin the random pick within the
        // type, so re-renders stay consistent.
        private readonly Dictionary<string, MIDIInstrumentSO> _sessionMelodicPin = new();
        private readonly Dictionary<string, MIDIPercussionInstrumentSO> _sessionPercussionPin = new();

#if ALWTTT_DEV
        // [DBG-C1 / D2=A, D3] Infinite composition-loop dev toggle. Owned by
        // DevCompositionDebugTab; consumed by HandleLoopFinished. When ON, the
        // loop countdown resets instead of advancing part / ending the song;
        // per-loop host hooks (LoopFinished subscribers: draw, inspiration)
        // keep firing. Reset at song boundary in Begin()/End() — never leaks
        // across songs; the field itself does not exist in production builds.
        public static bool DevInfiniteCompositionLoop;

        // [DBG-C2 / D-C2-1..4=A] Per-render pattern-override map, owned by
        // DevCompositionDebugTab. Keyed (musicianId, TrackRole). Passed to
        // RenderSinglePart only when non-empty (null when idle — BC gate).
        // Overrides are deliberately NOT part of any cache key: MMM bypasses
        // its stem/bundle caches when the map is supplied (D-C2-4=A), and the
        // stamp below invalidates this session's PartCache on change. Reset
        // at song boundary in Begin()/End(); does not exist in production.
        public static readonly System.Collections.Generic.Dictionary<
            MusicianTrackKey, PatternDataSO> DevPatternOverrides = new();

#if ALWTTT_DEV
        // [D-CSV-24=B] Tracks added via DevInjectCompositionCard are audition-
        // only: excluded from per-loop inspiration so R2a is economy-neutral
        // (parity with "no cost, no effects"). Keyed (musicianId, role).
        // Cleared at song boundary; a genuine card play on the same track
        // reclaims it into the economy (see TryPlayCompositionCard).
        private static readonly HashSet<MusicianTrackKey> _devInjectedTrackKeys = new();
#endif

        // [DBG-C2] Monotonic stamp, bumped on every override mutation and by
        // the R2a "Re-render part now" button (D-C2-3=A). PlaySinglePartLoop
        // compares it with the value stamped on the PartCache entry at render
        // time; a mismatch invalidates the entry (keepTempo+keepInstruments)
        // so the next loop renders fresh through the normal seeded path.
        public static int DevOverrideStamp;
        public static void DevBumpOverrideStamp() => DevOverrideStamp++;

        // [DBG-C2] The tab needs the same MidiGenPlayConfig this session uses
        // so its PatternRepositoryResources scans the same Resources roots.
        public MidiGenPlayConfig DevMidiConfig => _settings;

        // [DBG-C1] Read-only dev accessors for the composition-debug tab.
        public int DevCurrentPartIndex => _currentPartIndex;
        public int DevLoopsRemainingForPart => _loopsRemainingForPart;
        public int DevLoopsTotalForPart => _loopsTotalForPart;
        public int? DevSongSeed => _songSeed;
        public ALWTTT.UI.SongCompositionUI DevCompositionUI => _ctx?.CompositionUI;

        // [CSV-2] Musician lookup for the dev tab's permitted-set annotation
        // (InstrumentRules.GetPermittedMelodic needs the MusicianBase).
        public ALWTTT.Characters.Band.MusicianBase DevResolveMusicianById(string id)
            => _ctx?.ResolveMusicianById(id);

        // [CSV-2 / D-CSV-5=A refined] Dev instrument overrides write
        // TrackEntry.override*Instrument directly (hash-participating,
        // card-identical). This helper mirrors the INSTRUMENT-CARD
        // invalidation path, NOT the pattern-stamp path: the stamp path
        // invalidates with keepInstruments=TRUE, which preserves
        // cache.resolvedMelInstByTrack and re-feeds it into RenderSinglePart
        // as instrumentOverrides — that stale map must be dropped when the
        // instrument itself changes. keepTempo stays true (instrument changes
        // don't retune). Other tracks keep their voices via the session pin
        // maps (_sessionMelodicPin / _sessionPercussionPin), which this does
        // not touch; the overridden track's pin is skipped while the explicit
        // override is set (BuildMelodicPinKey/PercussionPinKey return null)
        // and re-applies on Clear — which is what makes clear/restore
        // byte-identical under a pinned seed.
        public void DevInvalidateForInstrumentOverride(int partIndex)
        {
            InvalidatePartCache(partIndex, keepTempo: true,
                keepInstrumentsOverride: false);
            DevBumpOverrideStamp();
        }

        /// <summary>[CSV-3] Band exposure for the dev tab's target picker.</summary>
        public System.Collections.Generic.IReadOnlyList<MusicianBase> DevBand => _ctx?.Band;

        /// <summary>
        /// [CSV-3 / R2a / D-CSV-8=A] Debug-play a catalogue card's MUSICAL side on the
        /// LIVE session model. Applies: ApplyCardDefinitionToPart (primary action +
        /// CompositionCardPayload.modifierEffects), the production invalidation +
        /// pending path. Skips: inspiration check/spend, InspirationGenerated one-shot,
        /// CardPayload.effects.
        /// [D-CSV-24=B] Economy-neutral: an injected TRACK is marked audition-only and
        /// excluded from EvalPerLoopInsp, so its per-loop inspiration bonus does NOT
        /// enter the run economy. The track still renders. A genuine play on the same
        /// (musicianId, role) reclaims it.
        /// NOTE (SINGER-1): renders through the normal loop path, so the singer sings
        /// the auditioned melody at the next loop start — intended.
        /// Not present in production builds.
        /// </summary>
        public bool DevInjectCompositionCard(
            CardDefinition def, string targetMusicianId, out string reason)
        {
            reason = null;
            var ui = _ctx?.CompositionUI;
            if (ui == null) { reason = "CompositionUI is null"; return false; }
            if (def == null || !def.IsComposition || def.CompositionPayload == null)
            { reason = "Not a composition card"; return false; }
            var comp = def.CompositionPayload;

            if (IsCompositionLocked)
            { reason = "Final loop running — enable Infinite loop to audition"; return false; }

            MusicianBase target = !string.IsNullOrEmpty(targetMusicianId)
                ? _ctx.ResolveMusicianById(targetMusicianId) : null;
            if (comp.RequiresMusicianTarget && target == null && def.RequiresFixedPerformer)
                target = _ctx.ResolveMusicianByType(def.FixedPerformerType);
            if (comp.RequiresMusicianTarget && target == null)
            { reason = "Card requires a musician target"; return false; }

            // [R6 / F-R6-2] Route first, then judge. Same reason as the CardBase path.
            bool loopIsRunning = _isPlaying &&
                (_state == CompositionState.BuildingNextPart
                 || _state == CompositionState.PlayingCurrentPart);
            int partIdx = loopIsRunning ? _currentPartIndex : ui.Model.CurrentPartIndex;

            if (!ui.CanApplyDefinition(def, target, out var canReason, partIdx))
            { reason = $"CanApply refused: {canReason}"; return false; }

            if (!ui.ApplyCardDefinitionToPart(def, target, partIdx))
            { reason = "ApplyCardDefinitionToPart returned false"; return false; }

            bool isTrack = comp.PrimaryKind == CardPrimaryKind.Track;

            // [D-CSV-24=B] Mark the injected track as audition-only BEFORE the resync
            // below, so EvalPerLoopInsp already excludes it and the badge stays put.
            if (isTrack && comp.TrackAction != null
                && target?.MusicianCharacterData != null
                && !string.IsNullOrEmpty(target.MusicianCharacterData.CharacterId))
            {
                _devInjectedTrackKeys.Add(new MusicianTrackKey(
                    target.MusicianCharacterData.CharacterId, comp.TrackAction.role));
            }

            bool affectsSound = CompositionCardClassifier.AffectsSound(comp);
            bool affectsPartMeter =
                CompositionCardClassifier.IsTempoCard(comp)
                || CompositionCardClassifier.IsTimeSignatureCard(comp)
                || CompositionCardClassifier.IsTonalityCard(comp)
                || CompositionCardClassifier.IsModulationCard(comp);

            if (loopIsRunning && affectsSound)
            {
                InvalidatePartCache(_currentPartIndex, ShouldKeepTempo(def), ShouldKeepInstruments(def));
                if (affectsPartMeter)
                    ui.MarkAllTracksPending(_currentPartIndex);
                else if (isTrack && target?.MusicianCharacterData != null
                         && !string.IsNullOrEmpty(target.MusicianCharacterData.CharacterId))
                    ui.MarkTrackPending(_currentPartIndex, target.MusicianCharacterData.CharacterId);
                else
                    ui.MarkAllTracksPending(_currentPartIndex);
            }

            // Derived per-loop-inspiration resync. With the key marked above, the
            // injected track contributes 0 — so the badge does NOT jump (D-CSV-24=B).
            if (isTrack && _state != CompositionState.BuildingCurrentPart
                && _currentPartIndex >= 0 && _currentPartIndex < ui.Model.parts.Count)
            {
                _perLoopInspirationCurrentPart = EvalPerLoopInsp(ui.Model.parts[_currentPartIndex]);
                ui.SetPlusInspiration(GlobalPerLoopBadgeValue);
            }

            Debug.Log($"<color=lime>[CSV-3][R2a]</color> Injected musical side of " +
                $"'{def.DisplayName}' → part {partIdx} " +
                $"(no cost, no effects, economy-neutral; renders next loop).");
            return true;
        }
#endif

        /// <summary>
        /// [R6 / D-R6-7] The log line is written for a developer ("UI.CanApply
        /// refused: Needs your own melody…"); the player only needs the sentence.
        /// Strips the diagnostic prefix when present, leaves anything else alone.
        /// </summary>
        private static string StripDenialPrefix(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return msg;
            const string k = "CanApply refused: ";
            int i = msg.IndexOf(k, System.StringComparison.Ordinal);
            return i >= 0 ? msg.Substring(i + k.Length) : msg;
        }

        public bool TryGetPartCache(int partIndex, out PartCache cache) =>
            _partCache.TryGetValue(partIndex, out cache);

        public PartCache GetOrCreatePartCache(int partIndex)
            => _partCache.TryGetValue(partIndex, out var c)
            ? c : (_partCache[partIndex] = new PartCache());

        private readonly Dictionary<int, List<LoopFeedbackContext>> _loopHistoryByPart
            = new Dictionary<int, List<LoopFeedbackContext>>();
        private readonly List<PartFeedbackContext> _finishedParts
            = new List<PartFeedbackContext>();

        private readonly Dictionary<int, bool> _keepInstrumentByPart = new();

        /// <summary>
        /// Sets whether instrument choices for a given part should be reused
        /// when regenerating that part.
        /// </summary>
        public void SetKeepInstrumentForPart(int partIndex, bool keep)
        {
            _keepInstrumentByPart[partIndex] = keep;
        }

        /// <summary>
        /// Returns whether the part should preserve its cached instrument choices.
        /// Defaults to true when not explicitly set.
        /// </summary>
        private bool GetKeepInstrumentForPart(int partIndex)
        {
            return !_keepInstrumentByPart.TryGetValue(partIndex, out var keep) || keep;
        }

        /// <summary>
        /// True while any part/loop is currently playing through MidiMusicManager.
        /// </summary>
        public bool IsLoopPlaying => _isPlaying;

        /// <summary>
        /// [CARD-UX-1 / D2=A] True while a performance loop is running AND it is the
        /// part's final loop: a composition change applied now lands on the CURRENTLY
        /// LOOPING part (D-D=β: every drop routes to _currentPartIndex) and renders on
        /// the NEXT loop of that part — which does not exist. Pure waste ⇒ deny.
        ///
        /// EXEMPT while TutorialLoopHoldGate is armed: the held loop REPLAYS, so the
        /// pending change would in fact render. (TutorialModalGate is NOT exempt —
        /// modals suspend audience turns and dragging, they do NOT replay the loop.)
        ///
        /// Demo-cut note: parts-per-song=1, so "final loop" == the beat-8 held loop.
        /// Inside the tutorial the composition gate at that moment is
        /// TutorialInputGate.SingleCardOnly (finisher-only), not this lock.
        /// </summary>
        public bool IsFinalLoopRunning =>
            _isPlaying &&
            (_state == CompositionState.BuildingNextPart ||
             _state == CompositionState.PlayingCurrentPart) &&
            // [R5-d / D-R5-23=A] "Final loop" means the last ORDINARY loop, and
            // stays true across the whole bonus tail. Two consequences, both
            // wanted: (1) granting a bonus loop mid-loop does NOT flip the lock
            // while a render is already sounding; (2) a bonus loop is a payoff,
            // not a second authoring window (coherent with D-R5-6=B: Overload
            // buys music, not card tempo). Revert = drop the second term.
            _loopsRemainingForPart - _bonusLoopsPendingForPart == 1 &&
#if ALWTTT_DEV

            // [DBG-C1 / D2=A] Under infinite loop, "final loop" never
            // finalizes — a next render always exists, so the CARD-UX-1
            // waste-deny does not apply. Dev-only branch; production
            // predicate is byte-identical.
            !DevInfiniteCompositionLoop &&
#endif
            !ALWTTT.Tutorial.TutorialLoopHoldGate.IsArmed;

        /// <summary>[S10] IsFinalLoopRunning without the tutorial-hold and dev terms.</summary>
        private bool IsLastOrdinaryLoopSounding =>
            _isPlaying &&
            (_state == CompositionState.BuildingNextPart ||
             _state == CompositionState.PlayingCurrentPart) &&
            _loopsRemainingForPart - _bonusLoopsPendingForPart == 1;

        // ─── [ECON-3] El loop del solo es un loop más de la canción ─────────────
        /// <summary>[ECON-3 / D40] Interruptor de F5 (apagado de fábrica): cada Solo añade su
        /// propio loop y se puede encadenar otro mientras suena uno. Apagado, todos los
        /// Finisher comparten un único loop final (ECON-2).</summary>
        public static bool SoloExtendsSong =>
            ALWTTT.Data.DevTuning.Int(ALWTTT.Data.DevTuning.Keys.SoloExtends, 0) == 1;

        /// <summary>[ECON-3 / D61] El candado de composición: solo cuando de verdad no hay
        /// loop siguiente donde sonar. Antes (D-R5-23) el candado duraba todo el último loop
        /// y la cola de loops extra; ahora, si un Solo ya añadió un loop, se puede componer
        /// y lo jugado entra en ese loop.</summary>
        public bool IsCompositionLocked => IsFinalLoopRunning && _loopsRemainingForPart <= 1;

        /// <summary>[ECON-3] ¿El loop que viene después del que suena es un loop extra?</summary>
        private bool NextLoopIsBonus =>
            _bonusLoopsPendingForPart > 0 && _loopsRemainingForPart > 1 &&
            _loopsRemainingForPart - 1 <= _bonusLoopsPendingForPart;

        /// <summary>[ECON-3] El loop que se está puntuando (el que suena, o el siguiente dentro
        /// del marco de previsión) es un loop extra. Previsión y pago leen lo mismo.</summary>
        public bool EvaluatedLoopIsBonus => _previewNextLoop ? NextLoopIsBonus : _currentLoopIsBonus;

        /// <summary>[ECON-3 / D40] Los Finisher que suenan en el próximo loop extra: todos
        /// (ECON-2), o solo el primero de la cola si cada Solo tiene su loop.</summary>
        private List<PendingFinisher> FinishersForBonusLoop()
        {
            if (SoloExtendsSong && _pendingFinishers.Count > 1)
                return new List<PendingFinisher> { _pendingFinishers[0] };
            return new List<PendingFinisher>(_pendingFinishers);
        }

        /// <summary>[ECON-3 / D60] El solista que no tenía pista SUENA en el loop del solo:
        /// se añade a lo que suena con el rol principal de su músico, así cuenta como entrada
        /// (combo, Capas, suelo). No toca el modelo: vale solo para puntuar ese loop.</summary>
        private void AppendSoloTracks(List<LoopTrackSnapshot> tracks)
        {
            if (tracks == null) return;
            foreach (var f in FinishersForBonusLoop())
            {
                string id = f.Musician != null && f.Musician.MusicianCharacterData != null
                    ? f.Musician.MusicianCharacterData.CharacterId : null;
                if (string.IsNullOrEmpty(id) || f.Def == null) continue;
                if (tracks.Exists(t => t.MusicianId == id)) continue;
                var gm = ALWTTT.Managers.GigManager.Instance;
                var role = gm != null ? gm.MainRoleOf(f.Musician) : TrackRole.Melody;
                tracks.Add(new LoopTrackSnapshot(
                    musicianId: id, role: role, synergyType: f.Def.CardType,
                    inspirationGenerated: 0, info: f.Def.DisplayName));
            }
        }

        private void ResetBonusLoopState()
        {
            _bonusLoopsPendingForPart = 0;
            _bonusLoopsGrantedForPart = 0;
            _currentLoopIsBonus = false;
            _lastFinishedLoopWasBonus = false;
            _bonusSoloRequested = false;
            _bonusSoloDuck01 = 1f;
            _pendingFinishers.Clear();          // [ECON-2]
            _finisherGrantedBonusThisPart = false;
        }

        /// <summary>
        /// True while the session is active (after Begin and before End).
        /// </summary>
        public bool IsActive =>
            _state != CompositionState.Idle &&
            _state != CompositionState.Ended;

        /// <summary>
        /// [S5b / D-S5b-QUERY-HOME=A] Musician IDs (== MusicianCharacterData.CharacterId)
        /// that own a track in <paramref name="partIndex"/> of the live UI model — i.e.
        /// the musicians whose stems play in that part's current loop. Returns an empty
        /// set when the part is out of range or the UI model is unavailable.
        ///
        /// Read-through accessor: the authority for "which musicians have a track" is the
        /// SongCompositionUI model (PartEntry.tracks); this method only enumerates it.
        /// Consumed by GigManager.ApplyBpmToStage to gate band beat-animation to
        /// performing musicians. The set is recomputed every loop, so a track added
        /// mid-loop animates on the same loop its stem is re-rendered.
        /// </summary>
        /// <summary>[S10] Musicians with a track in the part a card played NOW would land in
        /// (same routing as the play path: the sounding part while a loop runs).</summary>
        public HashSet<string> GetMusicianIdsWithTrackNow()
        {
            var model = _ctx?.CompositionUI?.Model;
            if (model == null) return new HashSet<string>();
            bool loopIsRunning = _isPlaying &&
                (_state == CompositionState.BuildingNextPart
                 || _state == CompositionState.PlayingCurrentPart);
            return GetMusicianIdsWithTrackInPart(loopIsRunning ? _currentPartIndex : model.CurrentPartIndex);
        }

        public HashSet<string> GetMusicianIdsWithTrackInPart(int partIndex)
        {
            var set = new HashSet<string>();
            var parts = _ctx?.CompositionUI?.Model?.parts;
            if (parts == null || partIndex < 0 || partIndex >= parts.Count) return set;

            var tracks = parts[partIndex]?.tracks;
            if (tracks == null) return set;

            foreach (var t in tracks)
                if (t != null && !string.IsNullOrEmpty(t.musicianId))
                    set.Add(t.musicianId);

            return set;
        }

        // ----- Public API -----
        public void Begin(
            ICompositionContext ctx, JamRules rules, MidiGenPlayConfig settings, System.Random rng)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
            _rules = rules ?? new JamRules();
            _settings = settings ?? new MidiGenPlayConfig();
            _rng = rng ?? new System.Random();

            _state = CompositionState.BuildingCurrentPart;
            _currentPartIndex = -1;
            _isPlaying = false;
            _partCache.Clear();
            _jamProgressionByPart.Clear();      // [JAM-1] runtime clones die with the song
            _jamTonalitySnapByPart.Clear();     // [JAM-1]
            _jamRenderedTonalityByPart.Clear(); // [JAM-2]
            _jamHarmonySourceByPart.Clear();    // [JAM-3]
            _ctx.Music?.ResetStemCache(); // [B1 / D7=B] Per-song stem cache reset.
            _sessionMelodicPin.Clear();   // [B1 / #7.1 / D-F=γ]
#if ALWTTT_DEV
            DevInfiniteCompositionLoop = false; // [DBG-C1] song-boundary reset
            DevPatternOverrides.Clear();        // [DBG-C2] never leaks across songs
            _devInjectedTrackKeys.Clear();
#endif
            _sessionPercussionPin.Clear(); // [B1 / #7.1 / D-F=γ]
            _loopHistoryByPart.Clear();
            _finishedParts.Clear();
            _buildingPartInspirationPerLoop = 0;
            _perLoopInspirationCurrentPart = 0; // [DF-INSPLOOP-badge/ST-2] limpia valor stale entre canciones
            ResetBonusLoopState();              // [R5-d] never leaks across songs
            _finishersPlayedThisSong = 0;       // [ECON-2]

            // [S5g / D-S5gb-2=B] One seed per song, stable until End().
#if ALWTTT_DEV
            _songSeed = DevPinnedSongSeed
                        ?? DevAssetPinnedSongSeed              // [MGP-REPRO-1]
                        ?? unchecked((int)System.DateTime.UtcNow.Ticks);
            string seedSource = DevPinnedSongSeed.HasValue ? "F12 pin"
                              : DevAssetPinnedSongSeed.HasValue ? "GigDevSettings pin"
                              : "clock";
#else
            _songSeed = unchecked((int)System.DateTime.UtcNow.Ticks);
            string seedSource = "clock";
#endif
            _ctx.Log($"[Session] SongSeed={_songSeed} ({seedSource})", true); // quote-able for repro
            ALWTTT.Music.Diagnostics.CompositionTrace.BeginSong(_songSeed ?? 0, seedSource);   // [COMP-LOG-1]

            _keepInstrumentByPart.Clear();

            _ctx.ShowCompositionUI(true);
            _ctx.ShowHand(true);

            var ui = _ctx.CompositionUI;
            ui?.ResetSession();
            ui?.PopulateMusicianIcons(_ctx.Band);
            ui?.SetIconReferencePartIndex(0);

            _currentInspiration = ResolveSessionStartInspiration();
            ui?.SetInspirationVisible(true);
            ui?.SetInspiration(_currentInspiration);
            ui?.SetPlusInspiration(GlobalPerLoopBadgeValue);

            _ctx.LoopsTimerUI?.ClearProgress();
            _ctx.LoopsTimerUI?.SetBarsVisible(false);

            _ctx.OnSessionStarted();
            _ctx.Log("[Session] Begin → BuildingCurrentPart", true);
        }

        public void End()
        {
            ALWTTT.Tutorial.TutorialLoopHoldGate.Release(); // [TUT-R2] defensive

            var songCtx = new SongFeedbackContext(_finishedParts);
            SongFinished?.Invoke(songCtx);
            ALWTTT.Music.Diagnostics.CompositionTrace.EndSong($"{_finishedParts?.Count ?? 0} parte(s)");   // [COMP-LOG-1]

            _ctx?.CompositionUI?.ClearRenderOnlyTracks();   // [ECON-2 fix] solo rows die with the song


            _state = CompositionState.Ended;
            _isPlaying = false;
            _partCache.Clear();
            _jamProgressionByPart.Clear();      // [JAM-1] runtime clones die with the song
            _jamTonalitySnapByPart.Clear();     // [JAM-1]
            _jamRenderedTonalityByPart.Clear(); // [JAM-2]
            _jamHarmonySourceByPart.Clear();    // [JAM-3]
            _ctx.Music?.ResetStemCache(); // [B1 / D7=B] Per-song stem cache reset.
#if ALWTTT_DEV
            DevInfiniteCompositionLoop = false; // [DBG-C1] song-boundary reset
            DevPatternOverrides.Clear();        // [DBG-C2] never leaks across songs
            _devInjectedTrackKeys.Clear();
#endif
            _sessionMelodicPin.Clear();   // [B1 / #7.1 / D-F=γ]
            _sessionPercussionPin.Clear(); // [B1 / #7.1 / D-F=γ]
            _loopHistoryByPart.Clear();
            _finishedParts.Clear();
            _keepInstrumentByPart.Clear();
            _songSeed = null; // [S5g] seed dies with the song

            ResetBonusLoopState();
            _ctx?.Music?.ClearSoloDuck();      // [R5-d] never leave the mix ducked

            _ctx.LoopsTimerUI?.ClearProgress();
            _ctx.ShowHand(false);
            _ctx.ShowCompositionUI(false);
            _ctx.OnSessionEnded();

            _ctx.Log("[Session] End", true);
        }

#if ALWTTT_DEV
        /// <summary>Dev Mode: current live inspiration budget for this session.</summary>
        public int CurrentInspiration => _currentInspiration;

        /// <summary>
        /// Dev Mode: set live session inspiration and refresh the composition UI.
        /// Does NOT write back to PersistentGameplayData — caller is responsible
        /// (GigManager.DevSetInspiration). See SSoT_Dev_Mode §13.2.
        /// </summary>
        public void DevSetCurrentInspiration(int value)
        {
            int before = _currentInspiration;
            _currentInspiration = Math.Max(0, value);
            _ctx?.CompositionUI?.SetInspiration(_currentInspiration);
            Debug.Log($"<color=lime>[DevMode] CompositionSession.DevSetCurrentInspiration " +
                $"before={before} → after={_currentInspiration}</color>");
        }
#endif

        // -----------------------------------------------------------
        // [B2 / #4] Inspiration cost API (shared by comp + action cards)
        // -----------------------------------------------------------

        /// <summary>True if the current session has at least <paramref name="cost"/> inspiration.</summary>
        public bool CanAffordInspiration(int cost)
        {
            return Math.Max(0, cost) <= _currentInspiration;
        }

        /// <summary>[R5-d] Parameters of a bonus-loop grant. Passed in by the
        /// host so the session keeps its settings-free contract (it holds
        /// JamRules only, never a GigFlowSettingsSO).</summary>
        public readonly struct BonusLoopRequest
        {
            public readonly int MaxLoopsPerPart;
            public readonly bool WithSolo;
            public readonly float Duck01;

            public BonusLoopRequest(int maxLoopsPerPart, bool withSolo, float duck01)
            {
                MaxLoopsPerPart = maxLoopsPerPart;
                WithSolo = withSolo;
                Duck01 = duck01;
            }
        }

        /// <summary>[R5-d] Non-mutating check: is there a running part that can
        /// still take a bonus loop? Consumed by the playability overlay.</summary>
        public bool CanGrantBonusLoop(int maxLoopsPerPart)
        {
            if (!_isPlaying) return false;
            if (_state != CompositionState.BuildingNextPart &&
                _state != CompositionState.PlayingCurrentPart) return false;
            return _bonusLoopsGrantedForPart < Mathf.Max(0, maxLoopsPerPart);
        }

        /// <summary>
        /// [R5-d] Extend the running part by one loop.
        ///
        /// Both counters move together and BOTH matter:
        ///  - _loopsTotalForPart keeps loopIndex0 and IsLastLoopOfPart coherent
        ///    (the bonus loop becomes the part's last loop, and only it — the
        ///    ordinary final loop stops being last the moment we grant).
        ///  - _bonusLoopsPendingForPart holds the composition lock (D-R5-23=A).
        /// </summary>
        public bool TryGrantBonusLoop(in BonusLoopRequest req, out string reason)
        {
            if (!_isPlaying)
            { reason = "no loop is running"; return false; }

            if (_state != CompositionState.BuildingNextPart &&
                _state != CompositionState.PlayingCurrentPart)
            { reason = $"session state {_state} cannot take a bonus loop"; return false; }

            if (_bonusLoopsGrantedForPart >= Mathf.Max(0, req.MaxLoopsPerPart))
            { reason = $"part already took {_bonusLoopsGrantedForPart} bonus loop(s)"; return false; }

            _loopsTotalForPart++;
            _loopsRemainingForPart++;
            _bonusLoopsPendingForPart++;
            _bonusLoopsGrantedForPart++;

            if (req.WithSolo)
            {
                _bonusSoloRequested = true;
                _bonusSoloDuck01 = Mathf.Clamp01(req.Duck01);
            }

            // [D-R5-25=A] The strip is rebuilt, not appended to: BuildBars
            // destroys and re-instantiates. Repaint immediately so the extra
            // bar does not show one blank frame before Tick catches up.
            var l = _ctx?.LoopsTimerUI;
            if (l != null)
            {
                l.BuildBars(_loopsTotalForPart);
                int loopsCompleted = Math.Max(0, _loopsTotalForPart - _loopsRemainingForPart);
                float pct = _loopDurationSeconds > 0f
                    ? Mathf.Clamp01((Time.time - _loopStartTime) / _loopDurationSeconds)
                    : 0f;
                l.SetProgress(loopsCompleted, pct);
                l.SetBarsVisible(true);
            }

            _ctx?.Log($"[R5-d] Bonus loop granted — part {_currentPartIndex} now " +
                      $"{_loopsTotalForPart} loops ({_loopsRemainingForPart} left, " +
                      $"{_bonusLoopsPendingForPart} pending bonus, " +
                      $"solo={(req.WithSolo ? "yes" : "no")}).", true);

            reason = null;
            return true;
        }

        /// <summary>
        /// Deduct <paramref name="cost"/> from session inspiration and refresh the UI.
        /// Caller must check <see cref="CanAffordInspiration"/> first; this method
        /// clamps to zero on underflow but won't refuse.
        /// </summary>
        public void SpendInspiration(int cost)
        {
            cost = Math.Max(0, cost);
            if (cost == 0) return;
            _currentInspiration = Math.Max(0, _currentInspiration - cost);
            _ctx?.CompositionUI?.SetInspiration(_currentInspiration);
        }

        /// <summary>
        /// [B2 / #4] Flash the inspiration value text in the loss color without
        /// changing the underlying value. Used as a "denied — not enough" signal.
        /// Safe to call when no UI is wired.
        /// </summary>
        public void FlashInspirationDenied()
        {
            _ctx?.CompositionUI?.FlashInspirationDenied();
        }

        public void ConfirmCurrentPartAndStart()
        {
            if (_state != CompositionState.BuildingCurrentPart) return;

            _currentPartIndex = 0;
            _loopsTotalForPart = _rules.loopsPerPart;
            _loopsRemainingForPart = _rules.loopsPerPart;

            ResetBonusLoopState();             // [R5-d] first loop of a part is never bonus
            // [BAL-1 / D45=B] Lo montado antes de Play suena en el loop 1: es lo audible
            // de ese loop, y como antes no sonaba nada, todo ello «entra» en el loop 1.
            _prevLoopTrackKeys.Clear();
            CaptureLoopStartTracks();
            _entryLoopsThisSong = 0;           // [COMBOS-1] la cadena de Capas es por canción
            _comboHandCounts.Clear();          // [COMBOS-1] y la tabla cuenta por canción

            float secs = PlaySinglePartLoop(_currentPartIndex);
            if (secs <= 0f) { _ctx.Log("[Session] Failed to start first loop"); return; }

            _loopDurationSeconds = secs;
            _loopStartTime = Time.time;
            _ctx.CompositionUI?.SetIconReferencePartIndex(_currentPartIndex);

            var l = _ctx.LoopsTimerUI;
            if (l != null)
            {
                l.BuildBars(_loopsTotalForPart);
                l.SetProgress(0, 0f);
                l.SetBarsVisible(true);
            }

            _perLoopInspirationCurrentPart =
                EvalPerLoopInsp(_ctx.CompositionUI.Model.parts[_currentPartIndex]);
            _ctx.CompositionUI?.SetPlusInspiration(GlobalPerLoopBadgeValue);

            _state = CompositionState.BuildingNextPart;
            _currentInspiration = ResolveSessionStartInspiration();
            _ctx.CompositionUI?.SetInspiration(_currentInspiration);

            _ctx.CompositionUI?.BeginDraftNextPart("Part B");
            _ctx.Log("[Session] Now looping Part A and drafting Part B");
        }

        // Llamar en Update del host (opcional) para barra de progreso + fin de loop
        public void Tick(float dt)
        {
            if (_state != CompositionState.BuildingNextPart && _state != CompositionState.PlayingCurrentPart) return;

            var mm = _ctx.Music;
            if (mm == null) return;

            bool midiIsPlaying = mm.IsAnySongPlaying();

            if (!midiIsPlaying && _isPlaying)
                HandleLoopFinished();

            if (midiIsPlaying && _isPlaying && _loopDurationSeconds > 0f)
            {
                float elapsed = Time.time - _loopStartTime;
                float pct = Mathf.Clamp01(elapsed / _loopDurationSeconds);

                int loopsCompleted = _loopsTotalForPart - _loopsRemainingForPart;
                int loopIdx0 = Math.Max(0, loopsCompleted);
                _ctx.LoopsTimerUI?.SetProgress(loopIdx0, pct);
            }
        }
        // [LEGIB-1a / D4=A, D5=A] Track keys (musicianId, role) present when the loop
        // NOW PLAYING started. A track whose key is not here entered during this loop:
        // it earns the +1 Big Num floor, and it may complete the full band. Captured
        // after each loop is scored, on part advance, and cleared at song start (so
        // tracks laid down before the first loop count as new in that loop).
        private readonly HashSet<(string, TrackRole)> _loopStartTrackKeys = new();

        // [BAL-1 / D45=B] «Entras cuando suenas». Un loop se rinde al empezar, así que una
        // carta jugada a mitad del loop N no se oye hasta el N+1. El pago del loop N puntúa
        // lo que SUENA en él (_audibleTracks, capturado al empezar) y una entrada es lo que
        // suena en este loop y no sonaba en el anterior (_prevLoopTrackKeys).
        private readonly HashSet<(string, TrackRole)> _prevLoopTrackKeys = new();
        private static readonly HashSet<(string, TrackRole)> _noTrackKeys = new();
        private List<LoopTrackSnapshot> _audibleTracks = new();
        private bool _previewNextLoop;
        private int _previewChainBase;   // [ECON-3] cadena de Capas que deja el loop que suena

        // Contra qué se compara para saber quién entra: antes de Play, contra nada; en la
        // previsión del loop siguiente, contra lo que suena ahora; si no, contra el loop anterior.
        private HashSet<(string, TrackRole)> EntryBaseline =>
            IsBuildingBeforePlay ? _noTrackKeys
            : _previewNextLoop ? _loopStartTrackKeys : _prevLoopTrackKeys;

        /// <summary>[BAL-1 / D45=B] Con un loop sonando, una carta jugada ahora suena y paga en el siguiente.</summary>
        public bool CardPreviewIsNextLoop => !IsBuildingBeforePlay;

        /// <summary>[BAL-1 / D45=B] Abre el marco «loop siguiente» para la previsión de una carta:
        /// las entradas se miden contra lo que suena ahora y la cadena de Capas ya cuenta este loop.
        /// Cerrar siempre con <see cref="EndNextLoopPreview"/>.</summary>
        public void BeginNextLoopPreview()
        {
            // [ECON-3 / D53=B] La cadena que dejará el loop que suena. Se calcula ANTES de
            // abrir el marco (mide contra el loop anterior).
            _previewChainBase = LayerChainForLoop(_audibleTracks);
            _previewNextLoop = true;
        }

        public void EndNextLoopPreview()
        {
            _previewNextLoop = false;
            _previewChainBase = 0;
        }

        private void CaptureLoopStartTracks()
        {
            _loopStartTrackKeys.Clear();
            _audibleTracks = new List<LoopTrackSnapshot>();
            var model = _ctx?.CompositionUI?.Model;
            if (model == null || _currentPartIndex < 0 || _currentPartIndex >= model.parts.Count)
                return;
            var tracks = model.parts[_currentPartIndex].tracks;
            if (tracks == null) return;
            foreach (var t in tracks)
                if (t != null) _loopStartTrackKeys.Add((t.musicianId ?? string.Empty, t.role));
            _audibleTracks = SnapshotTracks(tracks);
        }

        /// <summary>[LEGIB-1a] How many of <paramref name="tracks"/> entered during the loop now playing.
        /// A replacement keeps its key, so it never counts.</summary>
        public int CountTracksNewThisLoop(IReadOnlyList<LoopTrackSnapshot> tracks)
        {
            if (tracks == null) return 0;
            int n = 0;
            foreach (var t in tracks)
                if (!EntryBaseline.Contains((t.MusicianId ?? string.Empty, t.Role))) n++;
            return n;
        }

        /// <summary>
        /// [LEGIB-1a] True when every band musician has at least one track in
        /// <paramref name="tracks"/> and that was NOT already true when the loop started:
        /// the loop where the whole band comes in together. Any band size (2, 3, 4…);
        /// a band of one never qualifies.
        /// </summary>
        public bool FullBandEnteredThisLoop(IReadOnlyList<LoopTrackSnapshot> tracks, out int bandSize)
        {
            bandSize = 0;
            var band = _ctx?.Band;
            if (band == null || tracks == null) return false;

            bool allNow = true, allAtStart = true;
            foreach (var m in band)
            {
                string id = m != null && m.MusicianCharacterData != null
                    ? m.MusicianCharacterData.CharacterId : null;
                if (string.IsNullOrEmpty(id)) continue;
                bandSize++;

                bool now = false;
                foreach (var t in tracks) if (t.MusicianId == id) { now = true; break; }
                bool atStart = false;
                foreach (var k in EntryBaseline) if (k.Item1 == id) { atStart = true; break; }

                allNow &= now;
                allAtStart &= atStart;
            }
            return bandSize >= 2 && allNow && !allAtStart;
        }

        // ── [COMBOS-1] Quién ENTRA en el loop (no quién termina tocando) ─────────
        // Un músico entra en este loop si tiene pista en <tracks> y ninguna al empezar
        // el loop. Los combos de mano y la cadena de Capas se leen de aquí, en el pago
        // y en la previsión, con las mismas claves de inicio de loop (previsto = real).
        private int _entryLoopsThisSong;

        private readonly Dictionary<string, int> _comboHandCounts = new Dictionary<string, int>();

        /// <summary>[COMBOS-1] Anota una mano cobrada en esta canción (para la tabla de combos).</summary>
        public void RecordComboHand(string hand)
        {
            if (string.IsNullOrEmpty(hand)) return;
            _comboHandCounts.TryGetValue(hand, out int c);
            _comboHandCounts[hand] = c + 1;
        }

        /// <summary>[COMBOS-1] Veces que se cobró la mano en esta canción.</summary>
        public int ComboHandCount(string hand) =>
            hand != null && _comboHandCounts.TryGetValue(hand, out int c) ? c : 0;

        /// <summary>[COMBOS-1] Cadena de Capas: loops SEGUIDOS (ya cobrados) que la alimentaron.
        /// [ECON-3 / D53=B] Un loop que no la alimenta la devuelve a 0. En la previsión del loop
        /// siguiente, la cadena que dejará el loop que suena.</summary>
        public int EntryLoopsThisSong => _previewNextLoop ? _previewChainBase : _entryLoopsThisSong;

        /// <summary>[ECON-3 / D53=B, D55=A] La cadena de Capas con la que cobra este loop.
        /// Entra al menos un músico: un eslabón más. No entra nadie: 0 (la cadena se rompe),
        /// salvo en el loop final, donde el solo del Finisher la MANTIENE sin alargarla (el
        /// Gran Cierre vale lo mismo que antes de ECON-3, y nada si el loop anterior fue vacío).
        /// Una sola fuente para el pago, la previsión y el contador (previsto = real).
        /// Hueco declarado: en la previsión del loop siguiente no se sabe si será el final; no
        /// afecta hoy porque en el último loop no hay previsión de carta.</summary>
        public int LayerChainForLoop(IReadOnlyList<LoopTrackSnapshot> tracks)
        {
            int before = EntryLoopsThisSong;
            if (CountMusiciansEnteringThisLoop(tracks) > 0) return before + 1;
            return EvaluatedLoopIsBonus ? before : 0;
        }

        private bool MusicianWasPlayingAtLoopStart(string id)
        {
            foreach (var k in EntryBaseline) if (k.Item1 == id) return true;
            return false;
        }

        /// <summary>[COMBOS-1] Cuántos músicos entran en este loop (los que no tenían pista al empezarlo).</summary>
        public int CountMusiciansEnteringThisLoop(IReadOnlyList<LoopTrackSnapshot> tracks)
        {
            if (tracks == null) return 0;
            var seen = new HashSet<string>();
            foreach (var t in tracks)
            {
                string id = t.MusicianId ?? string.Empty;
                if (id.Length > 0 && !MusicianWasPlayingAtLoopStart(id)) seen.Add(id);
            }
            return seen.Count;
        }

        /// <summary>
        /// [COMBOS-1] Los músicos que entran en este loop y los roles de sus pistas.
        /// <paramref name="wholeBandTogether"/>: la banda entera (2 o más) entra a la vez en este loop.
        /// </summary>
        public void GetLoopEntries(IReadOnlyList<LoopTrackSnapshot> tracks,
            List<string> enteringIds, List<TrackRole> enteringRoles,
            out bool wholeBandTogether, out int bandSize)
        {
            enteringIds.Clear();
            enteringRoles.Clear();
            wholeBandTogether = false;
            bandSize = 0;
            if (tracks == null) return;

            foreach (var t in tracks)
            {
                string id = t.MusicianId ?? string.Empty;
                if (id.Length == 0 || MusicianWasPlayingAtLoopStart(id)) continue;
                if (!enteringIds.Contains(id)) enteringIds.Add(id);
                if (!enteringRoles.Contains(t.Role)) enteringRoles.Add(t.Role);
            }

            var band = _ctx?.Band;
            if (band == null) return;
            bool all = true;
            foreach (var m in band)
            {
                string id = m != null && m.MusicianCharacterData != null
                    ? m.MusicianCharacterData.CharacterId : null;
                if (string.IsNullOrEmpty(id)) continue;
                bandSize++;
                if (!enteringIds.Contains(id)) all = false;
            }
            wholeBandTogether = bandSize >= 2 && all;
        }

        // [LEGIB-1a] One snapshot routine for the payout (loop end) and the preview.
        private static List<LoopTrackSnapshot> SnapshotTracks(
            IEnumerable<SongCompositionUI.TrackEntry> tracks)
        {
            var list = new List<LoopTrackSnapshot>();
            if (tracks == null) return list;
            foreach (var t in tracks)
            {
                list.Add(new LoopTrackSnapshot(
                    musicianId: t.musicianId,
                    role: t.role,
                    synergyType: t.synergyType,
                    inspirationGenerated: t.inspirationGenerated,
                    info: t.info
                ));
            }
            return list;
        }

        /// <summary>
        /// [LEGIB-1a] Builds the context the loop NOW PLAYING will be scored with
        /// when it ends, twice: without the card (<paramref name="withoutCard"/>) and
        /// as if <paramref name="def"/> had been played by <paramref name="target"/>
        /// (<paramref name="withCard"/>). Pure: mutates nothing.
        ///
        /// Mirrors three things from the real paths, and only these, because they
        /// are the only inputs of LoopScoreCalculator.ComputeLoopScore:
        ///  - routing: a running loop plays on _currentPartIndex (NextPart is
        ///    redirected to CurrentPart in TryPlayCompositionCard);
        ///  - the track rule of SongCompositionUI.TryAddOrReplaceTrackOnPart:
        ///    same (musicianId, role) replaces with the card's InspirationGenerated;
        ///    a new key adds a track, unless the card carries no style bundle;
        ///  - loopIndex0 as the loop-end code will stamp it (after its decrement).
        /// Part cards and modifier effects do not change tracks, so they score the
        /// same as "without".
        ///
        /// Returns false when there is no preview to show: no loop running, the
        /// final-loop lock is on (the card cannot be played), or the play would be
        /// refused by the same CanApplyDefinition pre-flight the drop uses.
        /// </summary>
        public bool TryBuildCurrentLoopContext(out LoopFeedbackContext ctx)
        {
            // [LEGIB-1a / D6=A] The resting forecast: the loop now playing, scored with
            // what is already played. Unlike the card preview, it also runs in the
            // final loop (no card can be played there, but the loop still pays).
            ctx = default;
            var ui = _ctx?.CompositionUI;
            var model = ui?.Model;
            if (model == null) return false;
            // Any live state: LoopStarted fires from PlaySinglePartLoop BEFORE
            // ConfirmCurrentPartAndStart / AdvanceToNextPart set the new state.
            bool loopIsRunning = _isPlaying &&
                _state != CompositionState.Idle && _state != CompositionState.Ended;
            if (!loopIsRunning && !IsBuildingBeforePlay) return false;   // [COMBOS-1] también antes de Play
            int pIdx = PreviewPartIndex;
            if (pIdx < 0 || pIdx >= model.parts.Count) return false;

            var part = model.parts[pIdx];
            // [BAL-1 / D45=B] Con un loop sonando, lo que este loop pagará es lo que suena.
            ctx = MakePreviewContext(ui, part,
                IsBuildingBeforePlay ? SnapshotTracks(part.tracks) : new List<LoopTrackSnapshot>(_audibleTracks));
            return true;
        }

        /// <summary>
        /// [COMBOS-1] Antes de pulsar Play: la mesa se está montando y lo que se juega
        /// sonará en el loop 1. La previsión puntúa ese loop 1 tal como lo pagará el
        /// final del loop (nadie suena todavía, así que todos «entran»; cadena 1).
        /// </summary>
        public bool IsBuildingBeforePlay => !_isPlaying && _state == CompositionState.BuildingCurrentPart;

        // La parte que mira la previsión: la que suena o, antes de Play, la que se monta.
        private int PreviewPartIndex => IsBuildingBeforePlay
            ? (_ctx?.CompositionUI?.Model?.CurrentPartIndex ?? 0) : _currentPartIndex;

        // [LEGIB-1a] The context the loop-end code will build, minus inspiration
        // (not a ComputeLoopScore input). loopIndex0 as stamped after its decrement.
        private LoopFeedbackContext MakePreviewContext(
            SongCompositionUI ui, SongCompositionUI.PartEntry part,
            IReadOnlyList<LoopTrackSnapshot> tracks, int loopOffset = 0)
        {
            // [COMBOS-1] Antes de Play: el loop 1 de la parte que se monta, con los
            // valores que ConfirmCurrentPartAndStart pondrá al pulsar Play.
            bool prePlay = IsBuildingBeforePlay;
            int pIdx = PreviewPartIndex;
            int loopsTotal = prePlay ? _rules.loopsPerPart : _loopsTotalForPart;
            int loopIndex0 = prePlay ? 0 : _loopsTotalForPart - (_loopsRemainingForPart - 1) - 1;
            loopIndex0 = Mathf.Min(loopIndex0 + loopOffset, Mathf.Max(0, loopsTotal - 1));   // [BAL-1 / D45=B]
            string label = ui.GetPartLabel(pIdx) ?? $"Part {pIdx}";
            return new LoopFeedbackContext(
                partIndex: pIdx, loopIndexWithinPart: loopIndex0,
                loopsInPart: loopsTotal, partLabel: label,
                inspirationGainedThisLoop: 0, inspirationAfterLoop: _currentInspiration,
                tracks: tracks, tempoScale: part.tempoScale,
                timeSignature: part.timeSignature, rootNote: part.rootNote,
                tonality: part.tonality);
        }

        public bool TryBuildCardPreviewLoopContexts(
            CardDefinition def, MusicianBase target,
            out LoopFeedbackContext withoutCard, out LoopFeedbackContext withCard,
            out string changeNote)
        {
            withoutCard = default;
            withCard = default;
            changeNote = null;

            var ui = _ctx?.CompositionUI;
            var model = ui?.Model;
            var comp = def != null ? def.CompositionPayload : null;
            if (model == null || comp == null) return false;

            bool loopIsRunning = _isPlaying &&
                (_state == CompositionState.BuildingNextPart
                 || _state == CompositionState.PlayingCurrentPart);
            if (!(loopIsRunning || IsBuildingBeforePlay) || IsCompositionLocked) return false;   // [COMBOS-1]
            if (def.IsFinisher) return false;   // [ECON-3] un Solo no abre pista: sin previsión de carta
            int pIdx = PreviewPartIndex;
            if (pIdx < 0 || pIdx >= model.parts.Count) return false;

            if (comp.RequiresMusicianTarget && target == null && def.RequiresFixedPerformer)
                target = _ctx.ResolveMusicianByType(def.FixedPerformerType);
            if (def.RequiresMusicianTarget && target == null) return false;
            if (!ui.CanApplyDefinition(def, target, out _, pIdx)) return false;

            var part = model.parts[pIdx];
            var baseTracks = SnapshotTracks(part.tracks);
            var withTracks = new List<LoopTrackSnapshot>(baseTracks);

            if (comp.PrimaryKind == CardPrimaryKind.Track && comp.TrackAction != null)
            {
                string musicianId = target != null && target.MusicianCharacterData != null
                    ? target.MusicianCharacterData.CharacterId : null;
                if (string.IsNullOrEmpty(musicianId)) return false;

                var role = comp.TrackAction.role;
                int complexity = 0; // [ECON-2] la ★ ya no vive en la pista
                int idx = withTracks.FindIndex(t => t.MusicianId == musicianId && t.Role == role);

                if (idx >= 0)
                {
                    var old = withTracks[idx];
                    withTracks[idx] = new LoopTrackSnapshot(
                        musicianId: old.MusicianId, role: old.Role,
                        synergyType: def.CardType, inspirationGenerated: complexity,
                        info: old.Info);
                    changeNote = $"sustituye pista {role}";
                }
                else if (comp.TrackAction.styleBundle != null)
                {
                    withTracks.Add(new LoopTrackSnapshot(
                        musicianId: musicianId, role: role,
                        synergyType: def.CardType, inspirationGenerated: complexity,
                        info: def.DisplayName));
                    changeNote = $"pista nueva {role}";
                }
                else
                {
                    changeNote = $"sin pista nueva ({role} sin estilo)";
                }
            }

            // [LEGIB-1a] What the card does to the part, by category (the same
            // categories as the floating text). Category, not diff: a key card that
            // lands on the key already playing still reads as a key change here.
            var effects = new List<string>();
            if (CompositionCardClassifier.IsModulationCard(comp)) effects.Add("cambio de tonalidad");
            else if (CompositionCardClassifier.IsTonalityCard(comp)) effects.Add("tonalidad");
            if (CompositionCardClassifier.IsTempoCard(comp)) effects.Add("tempo");
            if (CompositionCardClassifier.IsTimeSignatureCard(comp)) effects.Add("compás");
            if (CompositionCardClassifier.IsInstrumentCard(comp)) effects.Add("instrumento");
            if (effects.Count > 0)
                changeNote = (changeNote != null ? changeNote + "; " : "") + string.Join(", ", effects);

            // [BAL-1 / D45=B] Con un loop sonando, la carta suena (y paga) en el siguiente.
            int off = CardPreviewIsNextLoop ? 1 : 0;
            // [ECON-3 / D60] Si el loop siguiente es el del solo, el solista también suena en él.
            if (loopIsRunning && NextLoopIsBonus)
            {
                AppendSoloTracks(baseTracks);
                AppendSoloTracks(withTracks);
            }
            withoutCard = MakePreviewContext(ui, part, baseTracks, off);
            withCard = MakePreviewContext(ui, part, withTracks, off);
            return true;
        }

        public bool TryPlayCompositionCard(
            CardBase card, MusicianBase target, CardDropZone zone)
        {
            // ----- helpers -----
            void Info(string msg) => _ctx?.Log($"[TryPlay] {msg}");
            // [R6 / D-R6-7] Single funnel: every internal denial of a composition
            // play passes through here, including "CanApply refused: <reason>".
            // [TUT-REDESIGN-B / D-TUTB-1=A] The funnel now routes through
            // GigManager.ReportPlayDenied (message + typed PlayDeniedEvent).
            // `why` defaults to Other; the four semantic sites pass their reason.
            bool Fail(string msg,
                ALWTTT.Sensory.PlayDenyReason why = ALWTTT.Sensory.PlayDenyReason.Other)
            {
                _ctx?.Log($"[TryPlay][FAIL] {msg}", true);
                ALWTTT.Managers.GigManager.ReportPlayDenied(
                    why, StripDenialPrefix(msg),
                    card != null ? card.CardDefinition : null, target);
                return false;
            }

            // [LOG-1 / D-LOG-3=B] Verbose tier for the INTERIOR of a card play.
            // `enter`, `SUCCESS` and every Fail stay on Info: those three
            // delimit the play and are what you read when a card misbehaves.
            // The intermediate bookkeeping below is derivable from them.
            void InfoV(string msg)
            {
                // [SONG-PANEL-1 / F-SP1-5] DevSettings is compiled out of player builds
                // (DBG-C1); the log gate is not dev-only. BEHAVIOUR NOTE: the old expression
                // failed CLOSED on a missing dev asset, VerboseLogsEnabled fails OPEN. Inside
                // a composition session GigManager always has its dev asset assigned, so the
                // difference is unreachable in practice; the two other consumers of this gate
                // (HandController, DeckManager) already failed open, and LOG-1 doctrine is that
                // an unconfigured asset must not silence diagnostics. Unified deliberately.
                var gm = ALWTTT.Managers.GigManager.Instance;
                if (gm != null && gm.VerboseLogsEnabled) Info(msg);
            }

            var ui = _ctx?.CompositionUI;
            if (ui == null) return Fail("UI is null");
            if (card == null || card.CardDefinition == null) return Fail("Card or CardData is null");

            var def = card.CardDefinition;
            var comp = def?.CompositionPayload;

            bool isComp = comp != null;
            bool isTrack = comp != null && comp.PrimaryKind == CardPrimaryKind.Track;
            bool isTempo = comp != null &&
                CompositionCardClassifier.IsTempoCard(comp);
            bool isTimeSig = comp != null &&
                CompositionCardClassifier.IsTimeSignatureCard(comp);
            bool isTonality = comp != null &&
                CompositionCardClassifier.IsTonalityCard(comp);
            bool isModulation = comp != null &&
                CompositionCardClassifier.IsModulationCard(comp);
            bool requiresTarget = comp != null && comp.RequiresMusicianTarget;
            bool affectsSound = comp != null && CompositionCardClassifier.AffectsSound(comp);

            // [JAM-1 / MGP-MEL-1b §2.6 / D4=A] Runtime belt for hand-edited
            // assets that bypassed the editor check. The composer cannot tell
            // "default tonality" from "effect-pinned tonality", so adoption
            // wins SILENTLY at compose time and the TonalityEffect is a lie.
            // Warn only — never block a play mid-gig.
            if (isTonality
                && comp.TrackAction?.styleBundle is BackingCardConfigSO bkAdopt
                && bkAdopt.adoptProgressionTonality)
            {
                Debug.LogWarning($"[CARD-VALIDATION] '{def.DisplayName}': TonalityEffect + " +
                    $"adoptProgressionTonality — adoption wins, the effect is inert.");
            }

            // [B1 / #1+#2 / D-H1=α] A card "affects part meter" when it
            // mutates any field that goes into partMeterHash (TS, tonality,
            // root note, tempo). Such cards force every stem in the part to
            // regenerate next loop — even if the card ALSO replaces a single
            // track (e.g. Pentameter is a Rhythm-track card that ALSO sets
            // TS=5/4). Pending visualization must reflect that all tracks
            // will change.
            bool affectsPartMeter = isTempo || isTimeSig || isTonality || isModulation;

            Info($"enter name='{def?.DisplayName}' zone={zone} state={_state} " +
                 $"isComp={isComp} isTrack={isTrack} isTempo={isTempo} " +
                 $"isTimeSig={isTimeSig} requiresTarget={requiresTarget}");


            // 0b) [CARD-UX-1 / D2=A] Final-loop lock. Deny BEFORE any spend so
            // neither inspiration (step 1/8) nor the ECON budget burns (budget
            // burns only on played==true, upstream in GigManager).
            // [ECON-2] El Finisher invierte este bloqueo: se juega justo aquí.
            if (def.IsComposition && !def.IsFinisher && IsCompositionLocked)
                return Fail("Final-loop lock: no next loop would render this change", ALWTTT.Sensory.PlayDenyReason.FinalLoopLock);

            // [ECON-2] Finisher: no toca pistas. Comprueba, paga su ★, concede (o
            // se suma a) el loop final y queda en cola. Sus efectos y su solo
            // llegan al empezar ese loop (GigManager.OnCompositionLoopStarted).
            if (def.IsFinisher)
            {
                if (!CanAcceptFinisher(def, out var finWhy, out var finText))
                    return Fail($"{ALWTTT.Data.InspirationRules.Tag} {finText}", finWhy);

                int finCost = ALWTTT.Data.InspirationRules.EffectiveCost(def);
                if (finCost > _currentInspiration)
                {
                    _ctx?.CompositionUI?.FlashInspirationDenied();
                    return Fail("Not enough inspiration", ALWTTT.Sensory.PlayDenyReason.InspirationCost);
                }

                var performer = target;
                if (performer == null && def.RequiresFixedPerformer)
                    performer = _ctx.ResolveMusicianByType(def.FixedPerformerType);
                if (performer == null)
                    return Fail("Finisher sin músico en la banda", ALWTTT.Sensory.PlayDenyReason.NoTarget);

                // [ECON-3 / D40] Con el interruptor, cada Solo concede su propio loop.
                bool first = !_finisherGrantedBonusThisPart || SoloExtendsSong;
                if (first)
                {
                    var gmF = ALWTTT.Managers.GigManager.Instance;
                    if (gmF == null || !gmF.TryGrantBonusLoop(withSolo: true))
                        return Fail("No se pudo añadir el loop final", ALWTTT.Sensory.PlayDenyReason.BonusLoopPrecondition);
                    _finisherGrantedBonusThisPart = true;
                }

                if (finCost > 0) AddCurrentInspiration(-finCost);
                _pendingFinishers.Add(new PendingFinisher(def, performer));
                _finishersPlayedThisSong++;

                Debug.Log($"{ALWTTT.Data.InspirationRules.Tag} Finisher '{def.DisplayName}' de " +
                    $"{performer.MusicianCharacterData?.CharacterName} jugado: −{finCost}★ " +
                    $"(quedan {_currentInspiration}) · {(first ? "concede el loop final" : "se suma al loop final")} · " +
                    $"en cola {_pendingFinishers.Count} · esta canción {_finishersPlayedThisSong}.");
                Info("SUCCESS (finisher)");
                return true;
            }

            // 1) Inspiration cost (only for composition cards)
            if (def.IsComposition)
            {
                int cost = ALWTTT.Data.InspirationRules.EffectiveCost(def);
                InfoV($"inspiration: have={_currentInspiration} " +
                    $"cost={cost} gen={def.InspirationGenerated}");
                if (cost > _currentInspiration)
                {
                    _ctx?.CompositionUI?.FlashInspirationDenied(); // [B2 / #4]
                    return Fail("Not enough inspiration", ALWTTT.Sensory.PlayDenyReason.InspirationCost);
                }
            }

            // 2) Resolve target (only for track cards)
            if (requiresTarget)
            {
                if (target == null && def.RequiresFixedPerformer)
                {
                    target = _ctx.ResolveMusicianByType(def.FixedPerformerType);
                    Info($"fixed target resolver → " +
                        $"{(target != null ? target.MusicianCharacterData.CharacterName : "null")}");
                }
                if (def.RequiresMusicianTarget && target == null)
                    return Fail("Card requires musician target but none resolved", ALWTTT.Sensory.PlayDenyReason.NoTarget);
            }

            // [R6 / F-R6-2] Zone normalization + part routing MOVED ABOVE the
            // business-rule gate. Rules that depend on part CONTENT (Harmony,
            // D-R6-4=A) must judge the part the play lands on, not the part the
            // UI happens to have last in its list. Steps 4/5 below are pure
            // computation, so hoisting them has no other effect.
            if (zone == CardDropZone.NextPart)
            {
                Info("[B1/D-D=β] redirecting NextPart → CurrentPart (dormant gesture)");
                zone = CardDropZone.CurrentPart;
            }

            bool loopIsRunning =
                _isPlaying &&
                (_state == CompositionState.BuildingNextPart
                || _state == CompositionState.PlayingCurrentPart);

            int partIdx = loopIsRunning
                ? ((zone == CardDropZone.NextPart)
                    ? ui.Model.CurrentPartIndex : _currentPartIndex)
                : ui.Model.CurrentPartIndex;

            InfoV($"routing: loopRunning={loopIsRunning} zone={zone} -> partIdx={partIdx} " +
                 $"(ui.CurrentPartIndex={ui.Model.CurrentPartIndex} " +
                 $"currentPartIndex={_currentPartIndex})");

            // 3) Business rules (centralized in UI), now judged on partIdx.
            if (card == null || card.CardDefinition == null)
                return Fail("UI.CanApply refused: Not a composition card.");
            if (!ui.CanApplyDefinition(card.CardDefinition, target, out var reason, partIdx))
                // [TUT-REDESIGN-B] Harmony is the only CanApply rule in v1
                // (D-R6-4). Classifying by the card's role rather than by the
                // reason string keeps the beat off the copy. If a second
                // CanApply rule for Harmony ever appears, split here.
                return Fail($"UI.CanApply refused: {reason}",
                    comp != null && comp.TrackAction != null &&
                    comp.TrackAction.role == TrackRole.Harmony
                        ? ALWTTT.Sensory.PlayDenyReason.HarmonyPrecondition
                        : ALWTTT.Sensory.PlayDenyReason.Other);

            // 6) Apply to model
            if (!ui.ApplyCardToPart(card, target, partIdx))
                return Fail("ui.ApplyCardToPart returned false");

#if ALWTTT_DEV
            // [D-CSV-24=B] A genuine play on a previously dev-injected track
            // reclaims it into the per-loop economy.
            if (isTrack && comp?.TrackAction != null
                && target?.MusicianCharacterData != null
                && !string.IsNullOrEmpty(target.MusicianCharacterData.CharacterId))
                _devInjectedTrackKeys.Remove(new MusicianTrackKey(
                    target.MusicianCharacterData.CharacterId, comp.TrackAction.role));
#endif

            // Apply Effects (status effects) immediately
            ApplyStatusActionsFromCard(def, target);

            // 7) Invalidate cache + mark pending UI if the card affects sound
            if (loopIsRunning && affectsSound)
            {
                bool keepTempo = ShouldKeepTempo(def);
                bool keepInstruments = ShouldKeepInstruments(def);

                int invalidateIdx = (zone == CardDropZone.NextPart) ?
                    partIdx : _currentPartIndex;

                Info($"invalidating cache part={invalidateIdx} keepTempo={keepTempo} " +
                    $"keepInstruments={keepInstruments} affectsSound={affectsSound}");

                InvalidatePartCache(invalidateIdx, keepTempo, keepInstruments);

                // [B1 / #1+#2 / D-H1=α] Mark pending visualization on UI.
                //
                // Priority order:
                // 1. If the card affects part-level meter (TS, tonality, root,
                //    tempo) → mark ALL tracks pending. The partMeterHash will
                //    change, so every stem regenerates next loop, even if the
                //    card also has a track effect (e.g. Pentameter sets TS=5/4
                //    AND replaces the Rhythm track).
                // 2. Else if it's a pure track card with a resolved target →
                //    mark only the target's track.
                // 3. Else (catch-all for non-track sound-affecting cards
                //    without explicit meter change) → mark all tracks.
                if (affectsPartMeter)
                {
                    Info($"[Pending] part-meter card → MarkAllTracksPending " +
                        $"partIdx={invalidateIdx} " +
                        $"(isTempo={isTempo} isTimeSig={isTimeSig} " +
                        $"isTonality={isTonality} isModulation={isModulation})");
                    ui.MarkAllTracksPending(invalidateIdx);
                }
                else if (isTrack
                    && target?.MusicianCharacterData != null
                    && !string.IsNullOrEmpty(target.MusicianCharacterData.CharacterId))
                {
                    Info($"[Pending] track-card → MarkTrackPending " +
                        $"partIdx={invalidateIdx} mus='{target.MusicianCharacterData.CharacterId}' " +
                        $"name='{target.MusicianCharacterData.CharacterName}'");
                    ui.MarkTrackPending(invalidateIdx, target.MusicianCharacterData.CharacterId);
                }
                else
                {
                    Info($"[Pending] other → MarkAllTracksPending " +
                        $"partIdx={invalidateIdx} isTrack={isTrack} " +
                        $"target='{(target?.MusicianCharacterData?.CharacterName ?? "null")}'");
                    ui.MarkAllTracksPending(invalidateIdx);
                }
            }

            // 8) Spend / preview inspiration
            if (def.IsComposition)
            {
                int cost = ALWTTT.Data.InspirationRules.EffectiveCost(def);
                if (cost > 0) AddCurrentInspiration(-cost);

                // [ECON-2 / D5=A] La ★ de una composición se da UNA vez, al jugarla.
                // Antes iba a la pista y se cobraba cada loop (y alimentaba la
                // complejidad del LoopScore); ahora la pista guarda 0 y la ★ por
                // loop solo la da AddInspirationPerLoopSpec.
                int gen = ALWTTT.Data.InspirationRules.EffectiveGenerated(def);
                if (gen > 0)
                {
                    int applied = AddCurrentInspiration(gen);
                    ui.PopInspirationGain(gen, applied);
                    ALWTTT.Managers.GigManager.Instance?.ShowInspirationGainFloater(target, gen);
                    Debug.Log($"{ALWTTT.Data.InspirationRules.Tag} '{def.DisplayName}' da +{gen}★ " +
                        $"(aplicado +{applied}, ahora {_currentInspiration}" +
                        $"{(applied < gen ? ", tope alcanzado" : "")}).");
                }
            }

            // 9) Refresh per-loop inspiration for the currently looping part if we changed tracks
            if (isTrack && _state != CompositionState.BuildingCurrentPart)
            {
                if (_currentPartIndex >= 0 && _currentPartIndex < ui.Model.parts.Count)
                {
                    _perLoopInspirationCurrentPart =
                        EvalPerLoopInsp(ui.Model.parts[_currentPartIndex]);

                    ui.SetPlusInspiration(GlobalPerLoopBadgeValue);
                    Info($"recalc per-loop inspiration for " +
                        $"currentPart={_currentPartIndex} → {_perLoopInspirationCurrentPart}");
                }
            }

            Info("SUCCESS");
            return true;
        }


        /// <summary>
        /// [ECON-2] ¿Se puede jugar este Finisher ahora? Una sola fuente para la
        /// jugada (TryPlayCompositionCard) y para el rojo de la mano
        /// (GigManager.EvaluateCardPlayability). No mira el coste: ese es el gate
        /// de Inspiración de siempre.
        /// </summary>
        public bool CanAcceptFinisher(ALWTTT.Cards.CardDefinition def,
            out ALWTTT.Sensory.PlayDenyReason why, out string text)
        {
            var rules = ALWTTT.Data.InspirationRules.Active;
            why = ALWTTT.Sensory.PlayDenyReason.FinisherTiming;
            text = null;

            bool loopRunning = _isPlaying &&
                (_state == CompositionState.BuildingNextPart ||
                 _state == CompositionState.PlayingCurrentPart);
            if (!loopRunning)
            { text = "El Finisher se juega mientras suena la canción."; return false; }

            // [ECON-3 / D40] Con el interruptor, se puede encadenar otro Solo mientras suena uno.
            if (_currentLoopIsBonus && !SoloExtendsSong)
            { text = "El loop final ya empezó."; return false; }

            // [S10] The tutorial's hold (beat 8) keeps IsFinalLoopRunning false on purpose
            // (CARD-UX-1 waste-deny), but it holds the last loop precisely so the finisher
            // can be played: under the hold, the last ordinary loop counts as final.
            bool finalForFinisher = IsFinalLoopRunning ||
                (ALWTTT.Tutorial.TutorialLoopHoldGate.IsArmed && IsLastOrdinaryLoopSounding);
            if (rules.finisherOnlyFinalLoop && !finalForFinisher)
            { text = "El Finisher solo se juega en el último loop."; return false; }

            if (rules.maxFinishersPerSong > 0 && _finishersPlayedThisSong >= rules.maxFinishersPerSong)
            {
                why = ALWTTT.Sensory.PlayDenyReason.FinisherLimit;
                text = $"Ya se jugaron {_finishersPlayedThisSong} Finisher en esta canción.";
                return false;
            }

            if (!_finisherGrantedBonusThisPart || SoloExtendsSong)
            {
                var gm = ALWTTT.Managers.GigManager.Instance;
                if (gm == null || !gm.CanGrantBonusLoop())
                {
                    why = ALWTTT.Sensory.PlayDenyReason.BonusLoopPrecondition;
                    text = "Esta canción ya tiene un loop extra.";
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// [ECON-2] GigManager recoge los Finisher al empezar el loop final para
        /// disparar sus efectos. Devuelve la cola y la vacía (los solos ya se
        /// renderizaron antes de LoopStarted).
        /// </summary>
        public List<PendingFinisher> TakeFinishersForFinalLoop()
        {
            var list = FinishersForBonusLoop();   // [ECON-3 / D40] uno por loop con el interruptor
            _pendingFinishers.RemoveRange(0, Mathf.Min(list.Count, _pendingFinishers.Count));
            return list;
        }

        // ----- Private methods -----

        private void ApplyStatusActionsFromCard(CardDefinition def, MusicianBase target)
        {
            var payload = def != null ? def.Payload : null;
            var effects = payload != null ? payload.Effects : null;
            if (effects == null || effects.Count == 0) return;

            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] is not ApplyStatusEffectSpec ase)
                    continue;

                if (ase.stacksDelta == 0) continue;

                if (ase.status == null)
                {
                    _ctx?.Log($"[Effects][WARN] Card '{def?.DisplayName}' has ApplyStatusEffectSpec with null status.", true);
                    continue;
                }

                // Composition session no es coroutine -> ignorar delay por ahora (igual que antes)
                // Si quieres: loggear cuando delay > 0.
                if (ase.delay > 0f)
                    _ctx?.Log($"[Effects][INFO] Ignoring delay={ase.delay} on '{def?.DisplayName}' (CompositionSession).", false);

                switch (ase.targetType)
                {
                    case ActionTargetType.Self:
                    case ActionTargetType.Musician:
                        if (target == null)
                        {
                            _ctx?.Log($"[Effects][WARN] '{def?.DisplayName}' targets musician/self but target is null.", true);
                            break;
                        }
                        if (target.Statuses == null)
                        {
                            _ctx?.Log($"[Effects][WARN] Target '{target.name}' has no Statuses container.", true);
                            break;
                        }
                        target.Statuses.Apply(ase.status, ase.stacksDelta);
                        break;

                    case ActionTargetType.AllMusicians:
                        if (_ctx?.Band == null) break;
                        for (int m = 0; m < _ctx.Band.Count; m++)
                        {
                            var mus = _ctx.Band[m];
                            if (mus == null || mus.Statuses == null) continue;
                            mus.Statuses.Apply(ase.status, ase.stacksDelta);
                        }
                        break;

                    // MVP: ignora audiencia en CompositionSession, como antes
                    case ActionTargetType.AudienceCharacter:
                    case ActionTargetType.AllAudienceCharacters:
                    case ActionTargetType.RandomAudienceCharacter:
                        _ctx?.Log($"[Effects][INFO] Ignoring audience-targeted effect '{ase.status.EffectId}' in CompositionSession (MVP).", false);
                        break;

                    case ActionTargetType.RandomMusician:
                        if (_ctx?.Band == null || _ctx.Band.Count == 0) break;
                        var idx = _rng.Next(0, _ctx.Band.Count);
                        var rand = _ctx.Band[idx];
                        if (rand != null && rand.Statuses != null)
                            rand.Statuses.Apply(ase.status, ase.stacksDelta);
                        break;

                    default:
                        _ctx?.Log($"[Effects][WARN] Unhandled ActionTargetType '{ase.targetType}' in CompositionSession.", true);
                        break;
                }
            }
        }

        [Obsolete("Deck/hand lifecycle is owned by GigManager/DeckManager. CompositionSession must not mutate piles.")]
        private void PrepareDeck()
        {
            // Intentionally empty. Any future deck refresh must be requested via the host (GigManager),
            // not performed here (otherwise we risk wiping the player's hand).
        }

        private float PlaySinglePartLoop(int partIndex)
        {
            var mm = _ctx.Music;
            if (mm == null) return 0f;

            var cfg = BuildSongConfigFromUI();
            if (cfg == null) return 0f;

            if (partIndex < 0 || partIndex >= cfg.Parts.Count) return 0f;

            // ─── [R5-d / D-R5-4=A] One-loop solo, RENDER SCOPE ───────────
            // The composition model is never touched. BuildSongConfigFromUI
            // rebuilds `cfg` every loop, so an injection here lives exactly one
            // render: there is no revert API and nothing to unwind.
            // [ECON-2] Varios solistas: uno por Finisher en cola (cada uno con su
            // estrategia y su leading). Sin Finisher, el solo de siempre (R5-d).
            var soloKeys = new List<MusicianTrackKey>();
            var soloLevels = new List<float>();
            var soloCards = new List<CardDefinition>();   // [ECON-2 fix] for the strip label
            // [ECON-2] Músicos sin instrumento melódico (C2, batería): no hay solo que
            // inyectar, así que SUS pistas de siempre toman el foco (un «break»).
            var spotlightKeys = new List<MusicianTrackKey>();
            // [BATERIA-SOLO-1] Pistas de ritmo que este render toca en modo solo.
            var drumSoloKeys = new List<MusicianTrackKey>();
            var loopFinishers = _currentLoopIsBonus ? FinishersForBonusLoop() : null;   // [ECON-3 / D40]
            if (_currentLoopIsBonus)
            {
                if (loopFinishers.Count > 0)
                {
                    var rules = ALWTTT.Data.InspirationRules.Active;
                    if (rules.finisherSolo)
                    {
                        var seen = new HashSet<MusicianBase>();
                        foreach (var f in loopFinishers)
                        {
                            if (f.Musician == null || !seen.Add(f.Musician)) continue;
                            // [BATERIA-SOLO-1] A drummer never gets a melodic solo. C2's profile
                            // only allows «Drums» for lead roles; no melodic instrument has that
                            // type, so InstrumentRules fell back to «any» and C2 soloed on an
                            // Acoustic Bass, which skipped the drum solo (and the break).
                            bool drummer = f.Musician.MusicianCharacterData?.Profile?.IsPercussionist() == true;
                            // [MUSICA-1 / D-GF = A] Opt-in por carta: el solo ocupa la Melody
                            // del solista en ESTE render. La voz canta la Melody del cantante,
                            // así que con Zig canta el solo en vez de sonar bajo un soundfont.
                            if (!drummer && f.Def.FinisherSoloReplacesMelody)
                                DropOwnMelodyForSolo(cfg, partIndex, f.Musician, f.Def);
                            if (!drummer && TryInjectBonusSoloTrack(cfg, partIndex, f.Musician,
                                    f.Def.FinisherSoloStrategy, f.Def.FinisherSoloLeading,
                                    out var k, f.Def.FinisherSoloInstrument))
                            {
                                soloKeys.Add(k);
                                soloCards.Add(f.Def);                                soloLevels.Add(soloKeys.Count == 1 ? 1f : rules.extraSoloistVolume01);
                            }
                            else
                            {
                                string mid = f.Musician.MusicianCharacterData?.CharacterId;
                                var own = cfg.Parts[partIndex].Tracks
                                    .Where(t => t != null && string.Equals(t.MusicianId, mid, StringComparison.Ordinal))
                                    .Select(t => new MusicianTrackKey(t.MusicianId, t.Role)).ToList();
                                spotlightKeys.AddRange(own);

                                // [BATERIA-SOLO-1] Si es batería, su pista de ritmo se
                                // re-renderiza como solo en ESTE render (cfg se reconstruye
                                // cada loop: no toca el modelo). El duck del break se queda.
                                // [ECON-3 / D62] Un baterista sin pista no tenía nada que tocar
                                // en modo solo: se le da una pista de ritmo SOLO en este render,
                                // con el estilo de una de sus cartas. Así suena lo que D60 cobra.
                                if (rules.drumSolo && drummer && own.Count == 0
                                    && TryInjectDrumTrackForSolo(cfg, partIndex, f.Musician, out var drumKey))
                                    spotlightKeys.Add(drumKey);
                                if (rules.drumSolo)
                                    TryRequestDrumSolo(cfg, partIndex, mid, rules, drumSoloKeys);
                                Debug.Log($"{ALWTTT.Data.InspirationRules.Tag} {mid} no puede solear: " +
                                    $"{(own.Count > 0 ? $"sus pistas toman el foco ({string.Join(", ", own.Select(o => o.Role))})" : "no tiene pistas en esta parte, no suena nada distinto")}.");
                            }
                        }
                    }
                    Debug.Log($"{ALWTTT.Data.InspirationRules.Tag} Loop final: " +
                        $"{_pendingFinishers.Count} Finisher, {soloKeys.Count} solista(s) " +
                        $"[{string.Join(", ", soloKeys.Select(sk => sk.MusicianId + "/" + sk.Role))}]" +
                        (rules.finisherSolo ? "" : " (solos apagados en las reglas)"));
                }
                else if (_bonusSoloRequested)
                {
                    var conito = _ctx?.ResolveMusicianByType(MusicianCharacterType.Conito);
                    if (TryInjectBonusSoloTrack(cfg, partIndex, conito,
                            MelodyStrategyId.ScaleFlow, null, out var k))
                    { soloKeys.Add(k); soloLevels.Add(1f); soloCards.Add(null); }
                }
            }
            bool soloThisLoop = soloKeys.Count > 0;
            // [BATERIA-SOLO-1] Un solo de batería también es un render transitorio:
            // no sale de la caché de partes ni se guarda en ella, ni fija instrumentos.
            bool transientRender = soloThisLoop || drumSoloKeys.Count > 0;

            // [ECON-2 fix, 2026-11-16] The solo is render-only: tell the strip, or the
            // soloist's row stays empty while his solo sounds (Overload with no Conito track).
            var stripUi = _ctx?.CompositionUI;
            if (stripUi != null)
            {
                var rows = new List<ALWTTT.UI.SongCompositionUI.RenderOnlyTrack>();
                for (int i = 0; i < soloKeys.Count; i++)
                {
                    var card = i < soloCards.Count ? soloCards[i] : null;
                    rows.Add(new ALWTTT.UI.SongCompositionUI.RenderOnlyTrack(soloKeys[i].MusicianId, soloKeys[i].Role,
                        card != null ? $"Solo · {card.DisplayName}" : "Solo", card));
                }
                // [ECON-3 / D62=A] El solista sin pista y sin solo inyectado (el baterista) también
                // sale en la tira durante su loop: cuenta como entrada (D60), así que se tiene que ver.
                if (loopFinishers != null)
                    foreach (var f in loopFinishers)
                    {
                        string sid = f.Musician != null && f.Musician.MusicianCharacterData != null
                            ? f.Musician.MusicianCharacterData.CharacterId : null;
                        if (string.IsNullOrEmpty(sid) || f.Def == null) continue;
                        if (rows.Exists(r => r.musicianId == sid)) continue;
                        // Contra el MODELO (lo que la tira ya dibuja), no contra el cfg: el
                        // baterista puede llevar una pista temporal en este render (D62).
                        var modelParts = stripUi.Model != null ? stripUi.Model.parts : null;
                        var modelTracks = modelParts != null && partIndex < modelParts.Count
                            ? modelParts[partIndex].tracks : null;
                        if (modelTracks != null && modelTracks.Exists(t => t != null && t.musicianId == sid)) continue;
                        var gmRow = ALWTTT.Managers.GigManager.Instance;
                        rows.Add(new ALWTTT.UI.SongCompositionUI.RenderOnlyTrack(sid,
                            gmRow != null ? gmRow.MainRoleOf(f.Musician) : TrackRole.Melody,
                            $"Solo · {f.Def.DisplayName}", f.Def));
                        Debug.Log($"[ECON-3] Tira: fila temporal «Solo · {f.Def.DisplayName}» para {sid} (sin pista).");
                    }
                if (rows.Count > 0) stripUi.ShowRenderOnlyTracks(partIndex, rows);
                else stripUi.ClearRenderOnlyTracks();
            }

            // Owners must be published AFTER the injection, or the solo's
            // channel has no owner and the mix / floaters / beat animation
            // cannot attribute it.
            var ownerIds = mm.GetChannelOwnerIdsFor(cfg);
            mm.SetChannelOwners(ownerIds?.ToList());

#if ALWTTT_DEV
            // [DBG-C2 / D-C2-3=A, D-C2-4=A] Override state changed since this
            // part was last rendered (assign/clear/Roman/R2a) → invalidate so
            // the miss branch below re-renders with the current overrides.
            // keepTempo+keepInstruments: overrides change patterns, not the
            // part's BPM or the musicians' voices.
            if (_partCache.TryGetValue(partIndex, out var devEntry)
                && devEntry != null
                && devEntry.devOverrideStamp != DevOverrideStamp)
            {
                Debug.Log($"<color=lime>[DBG-C2]</color> Override stamp " +
                    $"{devEntry.devOverrideStamp}→{DevOverrideStamp} — invalidating " +
                    $"part {partIndex} cache (keepTempo, keepInstruments).");
                InvalidatePartCache(partIndex, keepTempo: true,
                    keepInstrumentsOverride: true);
            }
#endif

            // [R5-d] `stored` is the PERSISTENT entry; `cache` is what THIS
            // render writes into. On a solo loop they must not be the same
            // object: the pre-R5-d code reused the cached instance by
            // reference, so writing the solo bytes into it would make the solo
            // replay on every later loop of the part.
            _partCache.TryGetValue(partIndex, out var stored);

            bool cacheHit = !transientRender
                && stored?.mergedBytes != null
                && stored.mergedBytes.Length > 0;

            var cache = transientRender ? null : stored;

            if (!cacheHit)
            {
                // [R5-d] BPM and the resolved-instrument readback still come
                // from the STORED entry even on a solo loop: a bonus loop must
                // not re-roll the part's tempo, nor let the base tracks land on
                // different instruments than the loop before it.
                int? bpmOverride = (stored != null && stored.resolvedBpm > 0)
                    ? stored.resolvedBpm : (int?)null;

                // [LOG-1] The F-4 boundary-call shape dump was removed at F-4
                // closure. It fired on every render that missed the cache and
                // had no error-path counterpart, so nothing is lost by taking
                // it out. Its two locals went with it.

                // [B1 / D-E=α'] Compute UI-stable input hashes per musician
                // for this part. Passed to RenderSinglePart so the stem cache
                // keys on player-controlled inputs (not the random instrument
                // resolution that happens inside FromUI).
                var trackInputsHashes =
                    Music.SongConfigBuilder.ComputeTrackInputsHashesForPart(
                        _ctx, partIndex,
                        mm.GigMixGains); // [BAL-1] gain enters the hash (D-BAL-3=A)

                // [R5-d] The hash map is built from the UI MODEL, which knows
                // nothing about the injected solo. Without an entry for it,
                // RenderSinglePart sets cacheEnabled = false and regenerates
                // EVERY track — the base would stop being byte-identical, which
                // is the one thing the solo must not do. A synthetic, stable
                // entry keeps the stem cache serving the base verbatim; only
                // the bundle key changes, so only the new stem is generated.
                if (soloThisLoop && trackInputsHashes != null)
                    foreach (var sk in soloKeys)
                        trackInputsHashes[sk] = BuildBonusSoloHash(cfg, partIndex, sk);

                // [BATERIA-SOLO-1] Same idea for the drum solo: salt ONLY that
                // track's hash so its stem is regenerated with the solo while the
                // rest of the band is served verbatim from the stem cache.
                if (drumSoloKeys.Count > 0 && trackInputsHashes != null)
                {
                    var dr = ALWTTT.Data.InspirationRules.Active;
                    foreach (var dk in drumSoloKeys)
                    {
                        trackInputsHashes.TryGetValue(dk, out var baseHash);
                        trackInputsHashes[dk] = $"{baseHash ?? "_"}|drumsolo|{dr.drumSoloShape}|{dr.drumSoloVariant}|{dr.drumSoloHalfTimeAboveBpm}";
                    }
                }

                // [B1 / #7.1 / D-F=γ] Apply session-level instrument pins to
                // cfg before the render. Keeps the same musician's voice
                // consistent when only style/role-style changes. Respects
                // explicit instrument overrides from cards (skipped per-track
                // when UI TrackEntry has overrideMelodicInstrument /
                // overridePercussionInstrument set).
                //
                // [R5-d] The injected solo track carries an instrument chosen
                // in TryInjectBonusSoloTrack and has no pin, so this pass
                // leaves it alone.
                ApplyInstrumentPins(cfg, partIndex);

                // [DBG-C1] instrumentOverrides is composite-keyed: one entry
                // per (musician, role). [JAM-1] The override map now carries a
                // second, production-live source: the stored shared harmony,
                // imposed when this render should ACCOMPANY rather than lead.
                // NOTE: any non-empty map makes MMM bypass its stem/bundle
                // caches (D-C2-4=A, MidiMusicManager.cs:961). Accepted cost.
                Dictionary<MusicianTrackKey, PatternDataSO> overrides = null;

                if (_jamProgressionByPart.TryGetValue(partIndex, out var jamProg)
                    && jamProg != null
                    && !JamTonalityMovedSinceCapture(partIndex)
                    && !JamHarmonySourceChanged(partIndex)          // [JAM-3 / D2]
                    && TryGetBackingJamTarget(partIndex, out var backingKey, out var adopts)
                    && !adopts)
                {
                    overrides = new Dictionary<MusicianTrackKey, PatternDataSO>
                    { [backingKey] = jamProg };
                    _ctx?.Log($"[JAM-1] part={partIndex} imposing shared progression " +
                              $"'{jamProg.name}' on Backing (accompany policy, D-R3C-2=A)", true);

                    // [JAM-2 / F-JAM-SCALE-SPLIT] Impose the MODE as well as the
                    // chords. Without this the part renders every OTHER track
                    // (melody, lead) against the model's scale while the Backing
                    // plays chords authored in a different mode — e.g. B major
                    // (with D#) over an Ionian A scale (with D natural). Chords
                    // survive because the package renders them AsAuthored; the
                    // scale does not, because nothing carried it across.
                    //
                    // Scope is the per-render cfg, which BuildSongConfigFromUI
                    // rebuilds every loop. The model is NOT touched, so D-R3C-3=A'
                    // holds: the mode lives exactly as long as the jam entry does.
                    if (_jamRenderedTonalityByPart.TryGetValue(partIndex, out var jamRen)
                        && cfg?.Parts != null
                        && partIndex >= 0 && partIndex < cfg.Parts.Count
                        && cfg.Parts[partIndex] != null)
                    {
                        var jamCfgPart = cfg.Parts[partIndex];
                        if (jamCfgPart.Tonality != jamRen.ton || jamCfgPart.RootNote != jamRen.root)
                        {
                            _ctx?.Log($"[JAM-2] part={partIndex} aligning render tonality " +
                                      $"{jamCfgPart.Tonality}/{jamCfgPart.RootNote} -> " +
                                      $"{jamRen.ton}/{jamRen.root} (mode of the imposed harmony)", true);
                            jamCfgPart.Tonality = jamRen.ton;
                            jamCfgPart.RootNote = jamRen.root;
                        }
                    }
                }
#if ALWTTT_DEV
                // [DBG-C2] Dev overrides deliberately win over JAM-1: the dev
                // tab exists precisely to force a pattern regardless of policy.
                if (DevPatternOverrides.Count > 0)
                {
                    overrides ??= new Dictionary<MusicianTrackKey, PatternDataSO>();
                    foreach (var kv in DevPatternOverrides)
                        overrides[kv.Key] = kv.Value;
                }
#endif
                var (merged, stems, seconds, bpmChosen, instByTrack) =
                    mm.RenderSinglePart(cfg, partIndex, bpmOverride,
                        stored?.resolvedMelInstByTrack,   // [R5-d] STORED, not `cache`
                        trackInputsHashes,
                        seedOverride: _songSeed,      // [S5g / MGP-ALWTTT-SEED-1]
                        patternOverrides: overrides,  // [DBG-C2 + JAM-1]
                        stepFromBpm: (stored != null && stored.stepFromBpm > 0)
                            ? stored.stepFromBpm : (int?)null);   // [S11 / D20=C]

                if (merged == null || merged.Length == 0 || seconds <= 0f) return 0f;

                // [B1 / #7.1 / D-F=γ] Record resolved instruments into the
                // session-level pin map for future renders to reuse.
                //
                // [R5-d] SKIPPED on a solo loop. Pinning here would bind the
                // solo's guitar to (soloist, Melody) for the rest of the
                // session, and a later genuine Melody card on that musician
                // would silently inherit it.
                if (!transientRender)
                    UpdateInstrumentPins(cfg, partIndex);

                // [JAM-1 / D-R3C-4=B′] Capture AFTER the render — adoption mutates
                // the PartConfig in place during compose, so the post-render
                // tonality is the mode this progression actually rendered in.
                //
                // But capture ONLY when the harmony came from somewhere OTHER than
                // the Backing card's own fixed override. Rationale: JAM-1 exists to
                // carry forward harmony a LATER card would otherwise overwrite. A
                // card's own progressionOverride cannot drift between renders, so
                // re-imposing it on itself buys nothing and costs the stem/bundle
                // cache (D-C2-4=A bypasses on any override). Procedural and palette
                // sources DO drift, so those still get pinned.
                //
                // On the CardOverride path we CLEAR rather than leave stale: that
                // card's fixed harmony is now the part's truth, and a leftover entry
                // would keep the tonality snapshot frozen at an older render.
                //
                // [R5-d] The solo loop runs this unchanged and that is correct:
                // the injected track is appended LAST and is Melody/Harmony, so
                // the Backing track still resolves the shared progression first
                // and the capture writes back the same value it already held.
                var jamSrc = mm.LastSharedProgressionSource;
                bool jamCaptureable =
                    jamSrc != ResolvedSource.CardOverride
                    && mm.LastSharedProgressionData != null;

                if (jamCaptureable)
                {
                    _jamProgressionByPart[partIndex] = mm.LastSharedProgressionData;
                    // [JAM-3 / D2] Record WHERE this harmony came from. On an imposed
                    // render the package republishes it as RenderOverride and the Backing
                    // row may be an articulation-only card with no source of its own —
                    // so carry the origin forward instead of overwriting it, or one
                    // articulation card mid-chain would erase it and the next
                    // same-palette card would wrongly start over.
                    if (jamSrc != ResolvedSource.RenderOverride)
                        _jamHarmonySourceByPart[partIndex] = GetBackingDeclaredHarmonySource(partIndex);
                    var jamPart = _ctx?.CompositionUI?.Model?.parts?[partIndex];
                    if (jamPart != null)
                        _jamTonalitySnapByPart[partIndex] = (jamPart.tonality, jamPart.rootNote);

                    // [JAM-2] The package mutates cfg.Parts[partIndex] IN PLACE when
                    // the Backing card adopts, so after the render this reads the mode
                    // the chords actually sounded in — Lydian where the model still
                    // says Ionian. No new package readback is needed: cfg is ours.
                    // Captured post-render for the same reason B' captures late.
                    if (cfg?.Parts != null
                        && partIndex >= 0 && partIndex < cfg.Parts.Count
                        && cfg.Parts[partIndex] != null)
                    {
                        var jamRenPart = cfg.Parts[partIndex];
                        _jamRenderedTonalityByPart[partIndex] =
                            (jamRenPart.Tonality, jamRenPart.RootNote);
                    }
                }
                else
                {
                    _jamProgressionByPart.Remove(partIndex);
                    _jamTonalitySnapByPart.Remove(partIndex);
                    _jamRenderedTonalityByPart.Remove(partIndex);   // [JAM-2]
                    _jamHarmonySourceByPart.Remove(partIndex);      // [JAM-3]
                }

                // [B1 / #1+#2 / D-H4=α] Fresh render succeeded for this part —
                // clear pending visualization on its tracks.
                _ctx?.CompositionUI?.OnRenderCompleted(partIndex);

                if (cache == null) cache = new PartCache();
                cache.mergedBytes = merged;
                if (cfg?.Parts != null && partIndex >= 0 && partIndex < cfg.Parts.Count
                    && cfg.Parts[partIndex] != null)
                {
                    // [JAM-3 / D3] What these bytes sound in (cfg is post-render here).
                    cache.hasRenderedTonality = true;
                    cache.renderedTonality = cfg.Parts[partIndex].Tonality;
                    cache.renderedRoot = cfg.Parts[partIndex].RootNote;
                }
                cache.seconds = seconds;
                cache.stemsByTrack = stems ?? new Dictionary<MusicianTrackKey, byte[]>();
                int s11PrevBpm = cache.resolvedBpm > 0 ? cache.resolvedBpm : cache.stepFromBpm;
                if (s11PrevBpm != bpmChosen && !transientRender)
                    Debug.Log(s11PrevBpm > 0
                        ? $"[S11] Tempo: la canción pasa de {s11PrevBpm} a {bpmChosen} BPM."
                        : $"[S11] Tempo: la canción suena a {bpmChosen} BPM.");
                cache.resolvedBpm = bpmChosen;
                cache.stepFromBpm = 0;   // [S11 / D20=C] step consumed
                // [DBG-C1] Readback is (musician, role)-keyed — unambiguous for
                // every musician; the BASS-1 single-track guard is retired.
                if (instByTrack != null)
                    foreach (var kv in instByTrack)
                        cache.resolvedMelInstByTrack[kv.Key] = kv.Value;

                // [R5-d] The solo render is TRANSIENT: never persisted, so the
                // next loop finds the base-only entry untouched and replays it.
                if (!transientRender)
                {
                    _partCache[partIndex] = cache;
#if ALWTTT_DEV
                    cache.devOverrideStamp = DevOverrideStamp; // [DBG-C2]
#endif
                }
            }

            if (cache.resolvedBpm > 0)
            {
                _ctx?.OnPartBpmResolved(partIndex, cache.resolvedBpm);
            }

            var partName = _ctx.CompositionUI.Model.parts[partIndex].label;

            // [S10] Tell the transport whether this loop carries a solo BEFORE the singer
            // is armed: the song tail replays the last loop WITHOUT a solo, so the solo
            // stays special (the singer reads the same flag for what it re-sings).
            mm.MarkNextPlayAsSolo(transientRender);

            // [SINGER-1] Announce before PlayRaw so the singer is armed when
            // OnSongStarted fires. Subscriber failures must never kill the loop.
            try
            {
                var pcfg = cfg.Parts[partIndex];
                LoopPlaybackStarting?.Invoke(new ALWTTT.Music.Voice.SingerLoopContext
                {
                    partIndex = partIndex,
                    stemsByTrack = cache.stemsByTrack,
                    // [JAM-3 / D3] The bytes' own tonality wins over the model-built cfg
                    // (they differ only on a session-cache hit after adoption).
                    tonality = cache.hasRenderedTonality ? cache.renderedTonality : pcfg.Tonality,
                    rootNote = cache.hasRenderedTonality ? cache.renderedRoot : pcfg.RootNote,
                    timeSignature = pcfg.TimeSignature,
                    bpm = cache.resolvedBpm,
                    seconds = cache.seconds,
                    songSeed = _songSeed ?? 0,                               // [VOZ-2]
                    voicePaletteByMusician = CollectVoicePalettes(partIndex)  // [VOZ-2 / D6 = B]
                });
            }
            catch (Exception ex)
            {
                Debug.Log($"[SINGER-1] LoopPlaybackStarting part={partIndex} " +
                  $"subs={LoopPlaybackStarting?.GetInvocationList().Length ?? 0} " +
                  $"stems={cache.stemsByTrack?.Count ?? -1} bpm={cache.resolvedBpm}");
            }

            var duration =
                mm.PlayRaw(cache.mergedBytes, cache.seconds,
                $"Part {partIndex} ({(soloThisLoop ? "BONUS+solo" : drumSoloKeys.Count > 0 ? "BONUS+drumsolo" : "cached")}:{partName})");
            if (duration <= 0f) return 0f;

            // [R5-d] Duck the rest of the band for this loop only. Applied
            // AFTER PlayRaw so the playback preamble's own volume writes cannot
            // undo it. Cleared at the loop boundary (HandleLoopFinished),
            // AdvanceToNextPart and End().
            if (soloThisLoop || spotlightKeys.Count > 0)
            {
                // [ECON-2] Varios solistas: cada canal solista a su nivel, el
                // resto de la banda agachado. Un solista = el SetSoloDuck de R5-d.
                // Las pistas en foco (músicos sin solo) van a 1 y, si las hay, el
                // resto baja más (regla breakDuck01): suena a «break».
                var soloLevelByCh = new Dictionary<int, float>();
                for (int i = 0; i < soloKeys.Count; i++)
                {
                    int ch = mm.GetChannelForTrack(cfg, soloKeys[i].MusicianId, soloKeys[i].Role);
                    if (ch >= 0) soloLevelByCh[ch] = soloLevels[i];
                }
                foreach (var sk in spotlightKeys)
                {
                    int ch = mm.GetChannelForTrack(cfg, sk.MusicianId, sk.Role);
                    if (ch >= 0) soloLevelByCh[ch] = 1f;
                }
                if (soloLevelByCh.Count > 0)
                {
                    float duck = spotlightKeys.Count > 0
                        ? Mathf.Min(_bonusSoloDuck01, ALWTTT.Data.InspirationRules.Active.breakDuck01)
                        : _bonusSoloDuck01;
                    mm.SetSoloDuck(soloLevelByCh, duck);
                }
                else _ctx?.Log("[R5-d] Solo channel unresolved — playing unducked.", true);
            }

            _isPlaying = true;
            _loopStartTime = Time.time;
            _loopDurationSeconds = duration;

            // [COMP-LOG-1] What this loop asks for (cards, tracks, stems, channels); the
            // matching «what sounded» block is written at the loop boundary.
            ALWTTT.Music.Diagnostics.CompositionTrace.LoopStart(cfg, partIndex, partName,
                _loopsTotalForPart - _loopsRemainingForPart + 1, _loopsTotalForPart, _currentLoopIsBonus,
                cache.resolvedBpm, cache.seconds, cache.stemsByTrack,
                _ctx?.CompositionUI?.Model?.parts != null && partIndex < _ctx.CompositionUI.Model.parts.Count
                    ? _ctx.CompositionUI.Model.parts[partIndex].tracks : null,
                soloKeys);

            // [LEGIB-1a / D6=A] Subscriber failures must never kill the loop.
            try { LoopStarted?.Invoke(); }
            catch (Exception ex) { Debug.LogException(ex); }
            return duration;
        }

        // ─── [R5-d / D-R5-24=A] Bonus-loop solo injection ────────────────
        // Track identity is (musicianId, role). MidiMusicManager's
        // BuildChannelOwnerLookups keys "{id}|{role}" and StampChannel falls
        // back to byMusician on a miss, so injecting a role the soloist ALREADY
        // holds makes both tracks stamp the SAME midi channel: one program
        // change wins and the duck silences the base track too. Hence the
        // preference chain, and the honest give-up when both roles are taken.
        // [MUSICA-1 / D-GF = A] Render-only: cfg is rebuilt every loop, so removing the
        // soloist's Melody here lives exactly one render. TryInjectBonusSoloTrack then finds
        // Melody free and the solo takes it (its instrument channel is what the voice mutes).
        private const string MusicaTag = "[MUSICA-1]";

        private static void DropOwnMelodyForSolo(SongConfig cfg, int partIndex,
            MusicianBase soloist, CardDefinition card)
        {
            string mid = soloist?.MusicianCharacterData?.CharacterId;
            var tracks = cfg?.Parts?[partIndex]?.Tracks;
            if (string.IsNullOrEmpty(mid) || tracks == null) return;
            int removed = tracks.RemoveAll(t => t != null && t.Role == TrackRole.Melody
                && string.Equals(t.MusicianId, mid, StringComparison.Ordinal));
            Debug.Log(removed > 0
                ? $"{MusicaTag} {card?.DisplayName}: el solo sustituye la Melody de {mid} en el loop final (voz canta el solo)."
                : $"{MusicaTag} {card?.DisplayName}: {mid} no tenía Melody en esta parte; el solo entra como Melody igual.");
        }

        private static readonly TrackRole[] BonusSoloRolePreference =
            { TrackRole.Melody, TrackRole.Harmony };

        private bool TryInjectBonusSoloTrack(
            SongConfig cfg, int partIndex, MusicianBase soloist,
            MelodyStrategyId soloStrategy, MelodicLeadingConfig soloLeading,
            out MusicianTrackKey soloKey,
            MIDIInstrumentSO instrumentOverride = null)
        {
            soloKey = default;

            // [ECON-2] El solista llega de fuera: el músico del Finisher (antes,
            // siempre Conito). El camino sin Finisher sigue pasando a Conito.
            var mcd = soloist != null ? soloist.MusicianCharacterData : null;
            if (mcd == null || string.IsNullOrEmpty(mcd.CharacterId))
            {
                _ctx?.Log("[R5-d] Bonus solo skipped — soloist not in this band.", true);
                return false;
            }

            string musicianId = mcd.CharacterId;
            var part = cfg.Parts[partIndex];
            if (part?.Tracks == null) return false;

            TrackRole role = TrackRole.Melody;
            bool found = false;
            for (int i = 0; i < BonusSoloRolePreference.Length && !found; i++)
            {
                var candidate = BonusSoloRolePreference[i];
                bool taken = part.Tracks.Any(t =>
                    t != null && t.Role == candidate &&
                    string.Equals(t.MusicianId, musicianId, StringComparison.Ordinal));
                if (!taken) { role = candidate; found = true; }
            }

            if (!found)
            {
                _ctx?.Log($"[R5-d] Bonus solo skipped — {musicianId} already holds " +
                          "Melody and Harmony in this part. The bonus loop plays " +
                          "without a solo (D-R5-24=A).", true);
                return false;
            }

            var instruments = new InstrumentRepositoryResources(_settings);
            instruments.Refresh();
            var instrument = instrumentOverride != null
                ? instrumentOverride
                : InstrumentRules
                    .GetPermittedMelodic(soloist, role, instruments)
                    .FirstOrDefault(i => i != null);
            Debug.Log($"{MusicaTag} Solo de {musicianId} ({role}) con {(instrument != null ? instrument.name : "ninguno")}" +
                $" [{(instrumentOverride != null ? "carta" : "perfil")}].");

            if (instrument == null)
            {
                _ctx?.Log($"[R5-d] Bonus solo skipped — no permitted melodic " +
                          $"instrument for {musicianId} in role {role}. Check the " +
                          "profile's leadInstruments.", true);
                return false;
            }

            var pd = GameManager.Instance != null
                ? GameManager.Instance.PersistentGameplayData : null;
            var mgd = pd != null ? pd.GetMusicianGameplayData(musicianId) : null;

            part.Tracks.Add(new SongConfig.PartConfig.TrackConfig
            {
                Role = role,
                MusicianId = musicianId,
                Instrument = instrument,
                Parameters = new TrackParameters
                {
                    melodyStrategyId = soloStrategy,
                    melodicLeadingOverride = soloLeading != null
                        ? soloLeading : mgd?.CurrentMelodicLeading,
                    harmonyStrategyId = HarmonyStrategyId.NearestChordTone,
                    harmonicLeadingOverride = mgd?.CurrentHarmonicLeading,
                }
            });

            // Channel layout. SongConfigBuilder seeds ChannelRoles /
            // ChannelMusicianOrder from PART 0 only; BuildChannelMap allocates
            // sequentially over that list, so APPENDING cannot move a channel
            // an existing track already owns — the solo takes the next free one.
            cfg.ChannelRoles ??= new List<TrackRole>();
            cfg.ChannelMusicianOrder ??= new List<string>();
            cfg.ChannelRoles.Add(role);
            cfg.ChannelMusicianOrder.Add(musicianId);

            soloKey = new MusicianTrackKey(musicianId, role);
            _soloStyleByKey[soloKey] = $"{soloStrategy}|{(soloLeading != null ? soloLeading.name : "_")}";

            _ctx?.Log($"[R5-d] Bonus solo injected — {musicianId} / {role} / " +
                      $"'{instrument.InstrumentName}' (render scope, part {partIndex}).", true);
            return true;
        }

        /// <summary>
        /// [R5-d] Synthetic, stable stem-cache identity for the injected solo
        /// track. Stable across repeats of the same bonus loop within a song,
        /// and distinct from any authored track hash — the "r5dsolo|" prefix
        /// cannot be produced by ComputeTrackInputsHashesForPart.
        /// </summary>
        // ─── [BATERIA-SOLO-1] Drum solo request, RENDER SCOPE ────────────
        // Marks the musician's Rhythm track(s) in THIS cfg as a drum solo. The
        // package (DrumFillPlanner) plays it as fills + a closing cadence,
        // deterministic by the track seed. Grid patterns only: a procedural
        // rhythm logs a [BATERIA-SOLO] warning in the package and sounds as before.
        /// <summary>
        /// [ECON-3 / D62] Pista de ritmo temporal para el solo de un baterista que no tenía
        /// pista. Vive en este cfg (se reconstruye cada loop), no en el modelo: al acabar el
        /// loop del solo, el baterista vuelve a callar. Estilo: la primera carta de ritmo
        /// suya en el mazo. Kit: el primero permitido por nombre (estable entre renders).
        /// </summary>
        private bool TryInjectDrumTrackForSolo(
            SongConfig cfg, int partIndex, MusicianBase drummer, out MusicianTrackKey key)
        {
            key = default;
            var mcd = drummer != null ? drummer.MusicianCharacterData : null;
            var part = cfg?.Parts != null && partIndex >= 0 && partIndex < cfg.Parts.Count
                ? cfg.Parts[partIndex] : null;
            if (mcd == null || string.IsNullOrEmpty(mcd.CharacterId) || part?.Tracks == null) return false;

            var deck = GameManager.Instance != null
                ? GameManager.Instance.PersistentGameplayData?.CurrentCompositionCards : null;
            CardDefinition source = null;
            if (deck != null)
                foreach (var card in deck)
                {
                    if (card == null || card.IsFinisher || !card.RequiresFixedPerformer) continue;
                    if (card.FixedPerformerType != mcd.CharacterType) continue;
                    var ta = card.CompositionPayload?.TrackAction;
                    if (ta == null || ta.role != TrackRole.Rhythm || ta.styleBundle == null) continue;
                    source = card;
                    break;
                }
            if (source == null)
            {
                Debug.Log($"[ECON-3] Solo de batería: {mcd.CharacterId} no tiene carta de ritmo en el mazo; no suena.");
                return false;
            }

            var instruments = new InstrumentRepositoryResources(_settings);
            instruments.Refresh();
            var kit = InstrumentRules.GetPermittedPercussion(drummer, instruments)
                .Where(i => i != null)
                .OrderBy(i => i.InstrumentName, StringComparer.Ordinal)
                .FirstOrDefault();
            if (kit == null)
            {
                Debug.Log($"[ECON-3] Solo de batería: {mcd.CharacterId} no tiene kit de percusión permitido; no suena.");
                return false;
            }

            part.Tracks.Add(new SongConfig.PartConfig.TrackConfig
            {
                Role = TrackRole.Rhythm,
                MusicianId = mcd.CharacterId,
                PercussionInstrument = kit,
                Parameters = new TrackParameters
                {
                    RhythmRecipe = new RhythmRecipe
                    {
                        HatDensity = RhythmRecipe.HiHatDensity.From_Style,
                        HatMode = RhythmRecipe.HatDensityMode.Fixed
                    },
                    Style = source.CompositionPayload.TrackAction.styleBundle,
                }
            });
            cfg.ChannelRoles ??= new List<TrackRole>();
            cfg.ChannelMusicianOrder ??= new List<string>();
            cfg.ChannelRoles.Add(TrackRole.Rhythm);
            cfg.ChannelMusicianOrder.Add(mcd.CharacterId);

            key = new MusicianTrackKey(mcd.CharacterId, TrackRole.Rhythm);
            Debug.Log($"[ECON-3] Solo de batería: pista temporal para {mcd.CharacterId} con el estilo de " +
                      $"«{source.DisplayName}» y el kit '{kit.InstrumentName}' (solo este loop).");
            return true;
        }

        private void TryRequestDrumSolo(
            SongConfig cfg, int partIndex, string musicianId,
            ALWTTT.Data.InspirationRules rules, List<MusicianTrackKey> drumSoloKeys)
        {
            var tracks = cfg.Parts[partIndex].Tracks
                .Where(t => t != null && t.Role == TrackRole.Rhythm
                    && string.Equals(t.MusicianId, musicianId, StringComparison.Ordinal))
                .ToList();
            if (tracks.Count == 0)
            {
                Debug.Log($"[BATERIA-SOLO] {musicianId}: sin pista de ritmo en la parte {partIndex}, " +
                          "queda el break de volumen.");
                return;
            }

            foreach (var t in tracks)
            {
                t.Parameters ??= new TrackParameters();
                t.Parameters.DrumSolo = new DrumSoloRequest
                {
                    shape = (DrumSoloShape)Mathf.Clamp(rules.drumSoloShape, 0, 2),
                    shapeFromSeed = rules.drumSoloShape < 0,
                    variant = rules.drumSoloVariant,
                    halfTimeAboveBpm = Mathf.Max(0, rules.drumSoloHalfTimeAboveBpm),
                };
                drumSoloKeys.Add(new MusicianTrackKey(t.MusicianId, t.Role));
                Debug.Log($"[BATERIA-SOLO] Pedido: part={partIndex} mus={musicianId} " +
                          $"songSeed={(_songSeed.HasValue ? _songSeed.Value.ToString() : "-")} {t.Parameters.DrumSolo} " +
                          $"bundle='{(t.Parameters.Style != null ? t.Parameters.Style.name : "sin bundle")}' " +
                          $"duck={rules.breakDuck01:0.##}");
            }
        }

        private string BuildBonusSoloHash(
            SongConfig cfg, int partIndex, MusicianTrackKey key)
        {
            var track = cfg.Parts[partIndex].Tracks
                .LastOrDefault(t => t != null && t.Role == key.Role
                    && string.Equals(t.MusicianId, key.MusicianId, StringComparison.Ordinal));

            string instId = track?.Instrument != null
                ? track.Instrument.GetInstanceID().ToString(
                    System.Globalization.CultureInfo.InvariantCulture)
                : "_";

            // [ECON-2] La estrategia y el leading del solo entran en la identidad:
            // dos Finisher con solos distintos no comparten stem.
            _soloStyleByKey.TryGetValue(key, out var style);
            return $"r5dsolo|{key.Role}|{instId}|{style ?? "_"}";
        }

        private SongConfig BuildSongConfigFromUI()
        {
            var ui = _ctx.CompositionUI; if (ui == null) return null;

            var instruments = new InstrumentRepositoryResources(_settings);
            var patterns = new PatternRepositoryResources(_settings);
            instruments.Refresh();
            patterns.Refresh();

            return SongConfigBuilder.FromUI(
                ctx: _ctx,
                instruments: instruments,
                patterns: patterns,
                getPermittedMelodic: (mus, role) =>
                    InstrumentRules.GetPermittedMelodic(mus, role, instruments),
                _rng,
                songSeed: _songSeed // [MGP-REPRO-1 / D2=A] root, kit, instruments from the song seed
            );
        }

        #region [HUD-COMP-1] Read-only UI seams

        /// <summary>
        /// Loop progress for the composition strip. `current` is 1-based.
        /// `finalLoopLocks` mirrors IsFinalLoopRunning — the strip must warn
        /// about the composition lock BEFORE the player is denied a play.
        /// Returns false when no song is running (strip shows no pips).
        /// </summary>
        public bool TryGetLoopProgressForUI(
            out int current, out int total, out bool finalLoopLocks)
        {
            current = 0; total = 0; finalLoopLocks = false;
            if (!_isPlaying || _loopsTotalForPart <= 0) return false;
            total = _loopsTotalForPart;
            current = Mathf.Clamp(
                _loopsTotalForPart - _loopsRemainingForPart + 1, 1, _loopsTotalForPart);
            finalLoopLocks = IsCompositionLocked;
            return true;
        }

        /// <summary>
        /// Tonality the part's harmony ACTUALLY RENDERED IN (JAM-2 capture),
        /// not the model's. The two legitimately diverge when a Backing card
        /// adopts: the model still reads Ionian while the chords sound Lydian.
        /// The strip must show what is audible, so it reads this — never
        /// PartEntry.tonality — once a render exists.
        /// Returns false before the first render of that part.
        /// </summary>
        public bool TryGetRenderedTonality(
            int partIndex, out Tonality tonality, out string rootLabel)
        {
            tonality = default; rootLabel = null;
            if (!_jamRenderedTonalityByPart.TryGetValue(partIndex, out var v)) return false;
            tonality = v.ton;
            // "FSharp" is an enum name, not a note. Format at the seam so no
            // UI file needs the DryWetMidi MusicTheory using (which would drag
            // in an ambiguous TimeSignature symbol).
            rootLabel = v.root.ToString().Replace("Sharp", "#").Replace("Flat", "b");
            return true;
        }

        /// <summary>
        /// [HUD-COMP-1] Instrument shown in the strip's hover.
        ///
        /// Mirrors BuildMelodicPinKey / BuildPercussionPinKey exactly: the key is
        /// "musicianId|role|NONE" or "...|TYPE:<x>", never "musicianId|role".
        /// An explicit SO override stores NO pin (the override IS the pick), so
        /// that case is answered from the model instead of the pin map.
        /// Returns false only when the track has not rendered yet.
        /// </summary>
        public bool TryGetResolvedInstrumentName(
            int partIndex, string musicianId, TrackRole role, out string instrumentName)
        {
            instrumentName = null;
            if (string.IsNullOrEmpty(musicianId)) return false;

            var parts = _ctx?.CompositionUI?.Model?.parts;
            if (parts == null || partIndex < 0 || partIndex >= parts.Count) return false;

            var tr = parts[partIndex]?.tracks?
                .Find(t => t.musicianId == musicianId && t.role == role);
            if (tr == null) return false;

            // Explicit overrides: no pin is ever written for these.
            if (tr.overrideMelodicInstrument != null)
            {
                instrumentName = tr.overrideMelodicInstrument.name;
                return true;
            }
            if (tr.overridePercussionInstrument != null)
            {
                instrumentName = tr.overridePercussionInstrument.name;
                return true;
            }

            var melKey = tr.hasOverrideInstrumentType
                ? $"{musicianId}|{role}|TYPE:{tr.overrideInstrumentType}"
                : $"{musicianId}|{role}|NONE";
            if (_sessionMelodicPin.TryGetValue(melKey, out var mel) && mel != null)
            {
                instrumentName = mel.name;
                return true;
            }

            var percKey = $"{musicianId}|{role}|NONE";
            if (_sessionPercussionPin.TryGetValue(percKey, out var perc) && perc != null)
            {
                instrumentName = perc.name;
                return true;
            }

            return false;
        }

        #endregion

        private static int EvalPerLoopInsp(SongCompositionUI.PartEntry part)
        {
            if (part == null || part.tracks == null) return 0;
            int sum = 0;
            foreach (var t in part.tracks)
            {
#if ALWTTT_DEV
                // [D-CSV-24=B] Audition-only tracks contribute no per-loop
                // inspiration — R2a is economy-neutral.
                if (t != null && !string.IsNullOrEmpty(t.musicianId)
                    && _devInjectedTrackKeys.Contains(new MusicianTrackKey(t.musicianId, t.role)))
                    continue;
#endif
                sum += Math.Max(0, t.inspirationGenerated);
                // [DF-INSPLOOP / D-INSP-1=D] Card-gated per-loop bonus, derived
                // from the track's source card. Track replaced/removed → bonus
                // gone with it. Never touches inspirationGenerated, so
                // LoopTrackSnapshot / TotalComplexity stay inert (D-INSP-4).
                sum += ALWTTT.Cards.Effects.AddInspirationPerLoopSpec.SumFor(
                    t.sourceCardDefinition);
            }
            return sum;
        }

        /// <summary>
        /// Canonical session-budget inspiration mutator. Clamps to
        /// PersistentGameplayData.MaxInspiration, refreshes the composition UI,
        /// and mirrors the result to PersistentGameplayData.CurrentInspiration
        /// so in-session and persistent fields stay in sync.
        ///
        /// Returns the actual delta applied (post-clamp). Returns 0 when
        /// already at cap or when delta=0.
        ///
        /// Used by:
        /// - track-derived per-loop gain (HandleLoopFinished)
        /// - host hooks via _session.AddCurrentInspiration (M4.6F-3
        ///   OnCompositionLoopFinished)
        /// </summary>
        public int AddCurrentInspiration(int delta)
        {
            if (delta == 0) return 0;

            var pd = GameManager.Instance != null
                ? GameManager.Instance.PersistentGameplayData
                : null;
            int max = pd != null ? pd.MaxInspiration : int.MaxValue;

            int before = _currentInspiration;
            int after = Mathf.Clamp(before + delta, 0, max);
            if (after == before) return 0;

            _currentInspiration = after;
            _ctx?.CompositionUI?.SetInspiration(_currentInspiration);

            if (pd != null) pd.CurrentInspiration = after;

            return after - before;
        }

        // [DF-INSPLOOP-badge/ST-2] El badge global +INS muestra el TOTAL por loop =
        // grant plano (pd.InspirationPerLoop, lo aplica GigManager.OnCompositionLoopFinished)
        // + derivado de pistas/carta (EvalPerLoopInsp, se aplica aquí). Nominal/un-clamped (S5e).
        private int FlatPerLoopGrant
        {
            get
            {
                var pd = GameManager.Instance != null ? GameManager.Instance.PersistentGameplayData : null;
                return pd != null ? Math.Max(0, pd.InspirationPerLoop) : 0;
            }
        }
        private int GlobalPerLoopBadgeValue => FlatPerLoopGrant + _perLoopInspirationCurrentPart;

        private void HandleLoopFinished()
        {
            _isPlaying = false;
            ALWTTT.Music.Diagnostics.CompositionTrace.LoopEnd();   // [COMP-LOG-1]

            // [TUT-R2b / D-TUT-R2b-1=B] El loop repite en CUALQUIER frontera
            // mientras haya un diálogo en pantalla (TutorialModalGate), no solo
            // en el hold dirigido del beat 8. La música sigue sonando (sin
            // freeze de timeScale, precedente S4 intacto); lo que se detiene es
            // la PROGRESIÓN: sin decremento, sin inspiración, sin
            // LoopResolvedEvent, sin snapshots. Al cerrar el diálogo, el
            // siguiente fin de loop resuelve con normalidad.
            if (ALWTTT.Tutorial.TutorialModalGate.IsActive ||
                (_loopsRemainingForPart == 1 &&
                 ALWTTT.Tutorial.TutorialLoopHoldGate.IsArmed))
            {
                float heldSecs = PlaySinglePartLoop(_currentPartIndex);
                if (heldSecs <= 0f)
                {
                    ALWTTT.Tutorial.TutorialLoopHoldGate.Release();
                    End();
                    return;
                }
                return;
            }

            // [R5-d] Freeze the just-finished loop's bonus flag BEFORE the
            // countdown moves. Every LoopFinished subscriber reads
            // LastFinishedLoopWasBonus, and GigManager's Seam-C suppression
            // depends on it being about the loop that ENDED, not the next one.
            _lastFinishedLoopWasBonus = _currentLoopIsBonus;
            _loopsRemainingForPart--;

            int inspirationGainedThisLoop = _perLoopInspirationCurrentPart;
            if (inspirationGainedThisLoop > 0)
            {
                int appliedLoopInsp = AddCurrentInspiration(inspirationGainedThisLoop);
                // [ECON-2] La ★ por loop de las pistas (AddInspirationPerLoopSpec) también avisa.
                _ctx.CompositionUI?.PopInspirationGain(inspirationGainedThisLoop, appliedLoopInsp);
                // Badge shows un-clamped per-loop track contribution: the
                // player's signal of next-loop potential, independent of cap.
                _ctx.CompositionUI?.SetPlusInspiration(GlobalPerLoopBadgeValue);
            }

            var model = _ctx.CompositionUI?.Model;
            SongCompositionUI.PartEntry partEntry = null;

            if (model != null &&
                _currentPartIndex >= 0 &&
                _currentPartIndex < model.parts.Count)
            {
                partEntry = model.parts[_currentPartIndex];
            }

            // [LEGIB-1a] Shared with TryBuildCardPreviewLoopContexts so the
            // preview snapshots the part exactly the way the payout does.
            // [BAL-1 / D45=B] Se paga lo que sonó en este loop, no lo que hay en la mesa ahora.
            var trackSnapshots = new List<LoopTrackSnapshot>(_audibleTracks);

            int loopIndex0 = _loopsTotalForPart - _loopsRemainingForPart - 1;
            string partLabel = _ctx.CompositionUI?.GetPartLabel(_currentPartIndex) ??
                $"Part {_currentPartIndex}";

            // [B3] Read musical identity from the active PartEntry so audience
            // taste preferences (B3-code-F) can react to what actually played.
            // Defaults match "song-authored default" when no PartEntry data is
            // available — TempoScale=1.0, and the enum defaults (typically 4/4,
            // C, Ionian) — so the ctx is always sane.
            float tempoScale = partEntry?.tempoScale ?? 1f;
            TimeSignature timeSignature = partEntry?.timeSignature ?? default;
            NoteName rootNote = partEntry?.rootNote ?? default;
            Tonality tonality = partEntry?.tonality ?? default;

            var ctx = new LoopFeedbackContext(
                partIndex: _currentPartIndex,
                loopIndexWithinPart: loopIndex0,
                loopsInPart: _loopsTotalForPart,
                partLabel: partLabel,
                inspirationGainedThisLoop: inspirationGainedThisLoop,
                inspirationAfterLoop: _currentInspiration,
                tracks: trackSnapshots,
                tempoScale: tempoScale,
                timeSignature: timeSignature,
                rootNote: rootNote,
                tonality: tonality
            );

#if UNITY_EDITOR
            // [B3 / ST-B3b-CTX1] Diagnostic — verify musical identity surfaces
            // correctly. Strip at B3 closure if log noise becomes friction.
            // [LOG-1] B3 is closed and the noise became friction: demoted to
            // the verbose tier rather than stripped, so the identity readout is
            // still one toggle away.
            // [SONG-PANEL-1 / F-SP1-5] See InfoV above; same substitution, same note.
            var gmLoopCtx = ALWTTT.Managers.GigManager.Instance;
            if (gmLoopCtx != null && gmLoopCtx.VerboseLogsEnabled)
                Debug.Log(
                    $"<color=cyan>[LoopCtx] Part={_currentPartIndex} " +
                    $"Loop={loopIndex0 + 1}/{_loopsTotalForPart} " +
                    $"TempoScale={tempoScale:0.##} TS={timeSignature} " +
                    $"Root={rootNote} Tonality={tonality}</color>");
#endif

            // Store in per-part history
            if (!_loopHistoryByPart.TryGetValue(_currentPartIndex, out var list))
            {
                list = new List<LoopFeedbackContext>();
                _loopHistoryByPart[_currentPartIndex] = list;
            }
            list.Add(ctx);

            LoopFinished?.Invoke(ctx);

            // [COMBOS-1] Los suscriptores de arriba cobraron este loop con la cadena de
            // antes (y + 1 si en él entró alguien, igual que la previsión). Ahora cuenta.
            // [ECON-3 / D53=B] Un loop que no alimenta la cadena la devuelve a 0.
            int chainAfter = LayerChainForLoop(ctx.Tracks);
            if (chainAfter > _entryLoopsThisSong)
                Debug.Log($"[ECON-3] Capas: loop con entrada nueva, cadena = {chainAfter}");
            else if (chainAfter < _entryLoopsThisSong)
                Debug.Log($"[ECON-3] Capas: loop sin entradas, la cadena se rompe ({_entryLoopsThisSong} -> 0)");
            else if (_currentLoopIsBonus)
                Debug.Log($"[ECON-3] Capas: loop final, el solo mantiene la cadena = {chainAfter}");
            _entryLoopsThisSong = chainAfter;

            // [BAL-1 / D45=B] Lo que sonó en este loop pasa a ser «el loop anterior».
            _prevLoopTrackKeys.Clear();
            _prevLoopTrackKeys.UnionWith(_loopStartTrackKeys);

            // [LEGIB-1a] Subscribers above scored this loop against the old keys;
            // from here on, the next loop's "start" is what the part holds now.
            // AdvanceToNextPart (below) re-captures for the new part.
            CaptureLoopStartTracks();

#if ALWTTT_DEV
            // [DBG-C1 / D2=A] Infinite composition loop: when the countdown
            // would exhaust, reset it to the full per-part value instead of
            // reaching the part-advance / song-end branch. Everything above —
            // decrement, per-loop inspiration, LoopFeedbackContext, history,
            // LoopFinished subscribers (host draw hooks) — already ran for
            // this loop, exactly as in normal flow. Toggling OFF simply lets
            // the restored countdown run out normally.
            if (DevInfiniteCompositionLoop && _loopsRemainingForPart <= 0)
            {
                _loopsRemainingForPart = _loopsTotalForPart;
                Debug.Log(
                    "<color=lime>[DevMode][InfLoop]</color> Countdown exhausted → " +
                    $"reset to {_loopsTotalForPart}. Part {_currentPartIndex} keeps looping.");
            }
#endif

            if (_loopsRemainingForPart > 0)
            {
                // [R5-d] Classify the loop we are ABOUT to start. Bonus loops
                // are the last ones of the part, so "remaining <= pending" is
                // exactly the bonus tail. Must run before PlaySinglePartLoop —
                // the solo injection reads _currentLoopIsBonus.
                // Dev note: under DevInfiniteCompositionLoop the countdown is
                // restored above, which can re-classify a loop as ordinary.
                // Accepted: the dev toggle already suspends part progression.
                _currentLoopIsBonus =
                    _bonusLoopsPendingForPart > 0 &&
                    _loopsRemainingForPart <= _bonusLoopsPendingForPart;

                if (_currentLoopIsBonus)
                {
                    _bonusLoopsPendingForPart--;
                    // [TUT-REDESIGN-B] Semantic start-of-bonus-loop for consumers
                    // (tutorial tut_bonus_loop). Before the render call on purpose.
                    ALWTTT.Sensory.SensoryEventBus.Instance?.Publish(
                        new ALWTTT.Sensory.BonusLoopStartedEvent(_currentPartIndex));

                    // [ECON-3 / D60] El solista sin pista entra en este loop.
                    int audibleBefore = _audibleTracks.Count;
                    AppendSoloTracks(_audibleTracks);
                    Debug.Log($"[ECON-3] Loop del solo: {FinishersForBonusLoop().Count} Solo(s) en este loop, " +
                              $"{_audibleTracks.Count - audibleBefore} solista(s) que no sonaban cuentan como entrada, " +
                              $"quedan {_loopsRemainingForPart - 1} loop(s) después.");
                }
                else if (_lastFinishedLoopWasBonus) _ctx?.Music?.ClearSoloDuck();

                // F-4 D3-B (Stage A, production-quality): mirror AdvanceToNextPart's
                // graceful-end pattern when PlaySinglePartLoop returns 0f. Without
                // this guard, a render failure mid-part leaves _loopStartTime /
                // _loopDurationSeconds stale (PlaySinglePartLoop only updates them
                // on success at lines 532-533) and the Update tick spins re-firing
                // HandleLoopFinished. End the session cleanly instead. NOT [F-4]-
                // tagged for revert — the underlying invariant (capture-and-gate
                // PlaySinglePartLoop's return) is permanent.
                float secs = PlaySinglePartLoop(_currentPartIndex);
                if (secs <= 0f) { End(); return; }
                return;
            }

            EmitPartFinishedForCurrentPart();

            if (ComputeNextPartIsReady())
            {
                AdvanceToNextPart();
                return;
            }

            End();
        }

        private void EmitPartFinishedForCurrentPart()
        {
            int partIndex = _currentPartIndex;

            _loopHistoryByPart.TryGetValue(partIndex, out var loops);
            loops ??= new List<LoopFeedbackContext>();

            string partLabel = null;
            var ui = _ctx.CompositionUI;
            if (ui != null &&
                ui.Model != null &&
                ui.Model.parts != null &&
                partIndex >= 0 &&
                partIndex < ui.Model.parts.Count)
            {
                partLabel = ui.Model.parts[partIndex].label;
            }

            var partCtx = new PartFeedbackContext(
                partIndex: partIndex,
                partLabel: partLabel,
                loops: loops,
                audienceLoopImpressions: null // to be filled later by GigManager
            );

            PartFinished?.Invoke(partCtx);
            _finishedParts.Add(partCtx);

            // we don't need to keep per-loop history for this part anymore
            _loopHistoryByPart.Remove(partIndex);

            _ctx.Log(partCtx.ToString());
        }

        private bool ComputeNextPartIsReady() =>
            _ctx.CompositionUI != null
            && _ctx.CompositionUI.HasPlayableNextPart(_currentPartIndex);

        private void AdvanceToNextPart()
        {
            var ui = _ctx.CompositionUI;
            int nextIdx = _currentPartIndex + 1;
            if (ui == null || nextIdx >= ui.Model.parts.Count) { End(); return; }

            _currentPartIndex = nextIdx;
            ui.SetIconReferencePartIndex(_currentPartIndex);

            _loopsTotalForPart = _rules.loopsPerPart;
            _loopsRemainingForPart = _rules.loopsPerPart;

            ResetBonusLoopState();             // [R5-d] the cap is per PART
            _ctx?.Music?.ClearSoloDuck();      // [R5-d] safety: no duck across parts
            CaptureLoopStartTracks();          // [LEGIB-1a] a cloned part (solo) starts "full"
            _prevLoopTrackKeys.Clear();        // [BAL-1 / D45=B] y nadie «entra» en su primer loop
            _prevLoopTrackKeys.UnionWith(_loopStartTrackKeys);

            float secs = PlaySinglePartLoop(_currentPartIndex);
            if (secs <= 0f) { End(); return; }

            _loopDurationSeconds = secs;
            _loopStartTime = Time.time;

            _ctx.LoopsTimerUI?.BuildBars(_loopsTotalForPart);
            _ctx.LoopsTimerUI?.SetProgress(0, 0f);
            _ctx.LoopsTimerUI?.SetBarsVisible(true);

            _perLoopInspirationCurrentPart = EvalPerLoopInsp(ui.Model.parts[_currentPartIndex]);
            ui.SetPlusInspiration(GlobalPerLoopBadgeValue);

            bool final = ui.IsPartFinal(_currentPartIndex);
            if (!final)
            {
                _state = CompositionState.BuildingNextPart;
                _currentInspiration = ResolveSessionStartInspiration();
                ui.SetInspiration(_currentInspiration);
                ui.BeginDraftNextPart($"Part {_currentPartIndex + 2}");
            }
            else
            {
                _state = CompositionState.PlayingCurrentPart; // solo reproduce y termina
            }
        }

        /// <summary>
        /// MB3 D3: session-start inspiration semantic.
        /// inspirationPerPart == 0 → carry-over from PersistentGameplayData.CurrentInspiration.
        /// inspirationPerPart != 0 → reset to rules value (existing behavior).
        /// Applied symmetrically by Begin, ConfirmCurrentPartAndStart, AdvanceToNextPart.
        /// </summary>
        private int ResolveSessionStartInspiration()
        {
            if (_rules.inspirationPerPart != 0)
                return _rules.inspirationPerPart;

            var pd = GameManager.Instance != null
                ? GameManager.Instance.PersistentGameplayData
                : null;
            return pd != null ? pd.CurrentInspiration : 0;
        }

        private bool ShouldKeepTempo(CardDefinition c)
        {
            // Keep current tempo unless the played card explicitly changes tempo/time signature.
            if (c == null) return true;

            var comp = c.CompositionPayload;
            if (comp == null) return true;

            // Tempo cards force a tempo re-resolve.
            if (CompositionCardClassifier.IsTempoCard(comp))
                return false;

            // Time signature cards: keep tempo (tempo stays, grid changes).
            if (CompositionCardClassifier.IsTimeSignatureCard(comp))
                return true;

            // Track cards / tonality cards: keep tempo.
            // (We don't have a Tonality classifier yet; default keep.)
            return true;
        }

        private bool ShouldKeepInstruments(CardDefinition c)
        {
            if (c == null) return true;

            var comp = c.CompositionPayload;
            if (comp == null) return true;

            // Only cards that are clearly "instrument changing"
            // should force a re-roll of instruments.
            // Everything else keeps pinned instruments.
            if (CompositionCardClassifier.IsInstrumentCard(comp))
                return false;

            return true;
        }

        private void InvalidatePartCache(
            int partIndex,
            bool keepTempo,
            bool? keepInstrumentsOverride = null)
        {
            if (!_partCache.TryGetValue(partIndex, out var cache) || cache == null) return;

            int preservedBpm = keepTempo ? cache.resolvedBpm : 0;
            // [S11 / D20=C] A later keep-tempo invalidation (a bass card played right after the
            // tempo card, before the loop renders) must not drop the pending step: carry it over.
            int stepFrom = keepTempo ? cache.stepFromBpm
                                     : (cache.resolvedBpm > 0 ? cache.resolvedBpm : cache.stepFromBpm);

            bool keepInstruments = keepInstrumentsOverride ??
                GetKeepInstrumentForPart(partIndex);

            _partCache[partIndex] = new PartCache
            {
                mergedBytes = null,
                seconds = 0f,
                resolvedBpm = preservedBpm,
                stepFromBpm = stepFrom,
                stemsByTrack = new Dictionary<MusicianTrackKey, byte[]>(),
                resolvedMelInstByTrack = keepInstruments
                    ? cache.resolvedMelInstByTrack
                    : new Dictionary<MusicianTrackKey, MIDIInstrumentSO>(),
                resolvedPercInstByTrack = new()
            };
        }

        // [JAM-1] Did the part's tonality move since we captured the harmony?
        // Any effect that changes tonality (TonalityEffect, ModulationEffect)
        // mutates the UI model BEFORE the render, so one comparison catches
        // them all — no coupling to the effect taxonomy.
        private bool JamTonalityMovedSinceCapture(int partIndex)
        {
            if (!_jamTonalitySnapByPart.TryGetValue(partIndex, out var snap)) return true;
            var p = _ctx?.CompositionUI?.Model?.parts;
            if (p == null || partIndex < 0 || partIndex >= p.Count) return true;
            return p[partIndex].tonality != snap.ton || p[partIndex].rootNote != snap.root;
        }

        // [JAM-1] Does the Backing card on this part opt into compose-time
        // tonality adoption? That mutation happens DURING the render, so the
        // comparison above cannot see it — hence this explicit flag check.
        // Returns the Backing track key as a by-product (that is the key the
        // override must be filed under).
        private bool TryGetBackingJamTarget(int partIndex, out MusicianTrackKey key, out bool adopts)
        {
            key = default; adopts = false;
            var p = _ctx?.CompositionUI?.Model?.parts;
            if (p == null || partIndex < 0 || partIndex >= p.Count) return false;
            var tr = p[partIndex].tracks?.FirstOrDefault(t => t.role == TrackRole.Backing);
            if (tr == null || string.IsNullOrEmpty(tr.musicianId)) return false;
            key = new MusicianTrackKey(tr.musicianId, TrackRole.Backing);
            adopts = (tr.styleBundle as BackingCardConfigSO)?.adoptProgressionTonality == true;
            return true;
        }

        // [JAM-3 / D2] The harmony source the Backing card on this part DECLARES:
        // its fixed progressionOverride, else its palette, else null. Same
        // precedence as the package's PickProgressionOverride. Null = the card
        // brings no harmony of its own (articulation-only) — exactly the card
        // JAM-1 exists to let ACCOMPANY.
        private UnityEngine.Object GetBackingDeclaredHarmonySource(int partIndex)
        {
            var p = _ctx?.CompositionUI?.Model?.parts;
            if (p == null || partIndex < 0 || partIndex >= p.Count) return null;
            var tr = p[partIndex].tracks?.FirstOrDefault(t => t.role == TrackRole.Backing);
            if (!(tr?.styleBundle is BackingCardConfigSO bk)) return null;
            if (bk.progressionOverride != null) return bk.progressionOverride;
            if (bk.progressionPalette != null) return bk.progressionPalette;
            return null;
        }

        // [JAM-3 / D2 / H1] Does the incoming Backing card bring a DIFFERENT harmony
        // source than the one the jam came from? Same override or same palette ⇒
        // same music: keep the jam. No source of its own ⇒ accompany. Different
        // source ⇒ the new card leads, and the post-render capture re-pins the part
        // to it. Evaluated after the existing guards, so it logs only on renders
        // that WOULD have imposed.
        private bool JamHarmonySourceChanged(int partIndex)
        {
            var incoming = GetBackingDeclaredHarmonySource(partIndex);
            if (incoming == null) return false;
            _jamHarmonySourceByPart.TryGetValue(partIndex, out var origin);
            if (incoming == origin) return false;
            _ctx?.Log($"[JAM-3] part={partIndex} new harmony source '{incoming.name}' " +
                      $"(jam came from '{(origin != null ? origin.name : "_")}') " +
                      $"-> not imposing; the new card leads", true);
            return true;
        }

        private void ApplyInstrumentPins(SongConfig cfg, int partIndex)
        {
            if (cfg == null) return;
            if (partIndex < 0 || partIndex >= cfg.Parts.Count) return;
            var cfgPart = cfg.Parts[partIndex];
            if (cfgPart?.Tracks == null) return;

            var ui = _ctx?.CompositionUI;
            if (ui?.Model?.parts == null) return;
            if (partIndex >= ui.Model.parts.Count) return;
            var uiPart = ui.Model.parts[partIndex];
            if (uiPart?.tracks == null) return;

            foreach (var tcfg in cfgPart.Tracks)
            {
                if (tcfg == null || string.IsNullOrEmpty(tcfg.MusicianId)) continue;
                // [BASS-1 / R11] Role-scoped: a musician may hold multiple
                // role-tracks; a musician-only Find would match the wrong
                // TrackEntry. The pin keys were ALREADY mus|role — only this
                // lookup was musician-only.
                var trModel = uiPart.tracks.Find(t =>
                    t.musicianId == tcfg.MusicianId && t.role == tcfg.Role);
                if (trModel == null) continue;

                var melKey = BuildMelodicPinKey(tcfg, trModel);
                if (melKey != null
                    && _sessionMelodicPin.TryGetValue(melKey, out var melPin)
                    && melPin != null)
                {
                    tcfg.Instrument = melPin;
                }

                var percKey = BuildPercussionPinKey(tcfg, trModel);
                if (percKey != null
                    && _sessionPercussionPin.TryGetValue(percKey, out var percPin)
                    && percPin != null)
                {
                    tcfg.PercussionInstrument = percPin;
                }
            }
        }

        private void UpdateInstrumentPins(SongConfig cfg, int partIndex)
        {
            if (cfg == null) return;
            if (partIndex < 0 || partIndex >= cfg.Parts.Count) return;
            var cfgPart = cfg.Parts[partIndex];
            if (cfgPart?.Tracks == null) return;

            var ui = _ctx?.CompositionUI;
            if (ui?.Model?.parts == null) return;
            if (partIndex >= ui.Model.parts.Count) return;
            var uiPart = ui.Model.parts[partIndex];
            if (uiPart?.tracks == null) return;

            foreach (var tcfg in cfgPart.Tracks)
            {
                if (tcfg == null || string.IsNullOrEmpty(tcfg.MusicianId)) continue;
                // [BASS-1 / R11] Role-scoped (see ApplyInstrumentPins).
                var trModel = uiPart.tracks.Find(t =>
                    t.musicianId == tcfg.MusicianId && t.role == tcfg.Role);
                if (trModel == null) continue;

                var melKey = BuildMelodicPinKey(tcfg, trModel);
                if (melKey != null && tcfg.Instrument != null)
                    _sessionMelodicPin[melKey] = tcfg.Instrument;

                var percKey = BuildPercussionPinKey(tcfg, trModel);
                if (percKey != null && tcfg.PercussionInstrument != null)
                    _sessionPercussionPin[percKey] = tcfg.PercussionInstrument;
            }
        }

        // SO-specific override → pin skipped (deterministic; FromUI's pick IS the override).
        // Type override → pin key includes TYPE:<value> so changing types refreshes the pick.
        // No override → pin key uses |NONE so it persists across style changes.
        private static string BuildMelodicPinKey(
            SongConfig.PartConfig.TrackConfig tcfg,
            SongCompositionUI.TrackEntry trModel)
        {
            if (trModel == null) return null;
            if (trModel.overrideMelodicInstrument != null) return null;
            if (trModel.hasOverrideInstrumentType)
                return $"{tcfg.MusicianId}|{tcfg.Role}|TYPE:{trModel.overrideInstrumentType}";
            return $"{tcfg.MusicianId}|{tcfg.Role}|NONE";
        }

        private static string BuildPercussionPinKey(
            SongConfig.PartConfig.TrackConfig tcfg,
            SongCompositionUI.TrackEntry trModel)
        {
            if (trModel == null) return null;
            if (trModel.overridePercussionInstrument != null) return null;
            return $"{tcfg.MusicianId}|{tcfg.Role}|NONE";
        }
    }
}