// Place at: Assets/Scripts/DevMode/DevRunTelemetryLogger.cs
#if ALWTTT_DEV
using System;
using System.Collections.Generic;
using System.IO;
using ALWTTT.Managers;
using ALWTTT.Sensory;
using UnityEngine;

namespace ALWTTT.DevMode
{
    /// <summary>
    /// [TLM-1 / BR-D2=A] ALWTTT_DEV-gated run telemetry logger. Subscribes to the
    /// sensory bus (read-only — publishes nothing, mutates no game state) and writes
    /// ONE JSON-Lines record per gig on <see cref="GigOutcomeEvent"/>.
    ///
    /// Purpose: give S5i (and every later playtest) recorded fact for the two
    /// primary balance metrics — pick rate and appearance-in-winning-runs — with
    /// the mandatory confound guard: song-index-at-play-time per played card
    /// (the "Madness"/SFX late-run confound, BALANCE-XREF).
    ///
    /// Lifecycle: Initialize()/Shutdown() called from DevModeController
    /// Awake/OnDestroy (sibling pattern to DevGigOutcomeTracker).
    ///
    /// Coverage (D-TLM-3=A — documented gap, mirrors the existing tally):
    ///   - Logged: normal-flow outcomes via ResolveGigOutcomeAndEnd (the only
    ///     GigOutcomeEvent publish site). lossCause is therefore always
    ///     "unconvinced_after_final_song" for logged losses. cohesion-collapse losses.
    ///   - NOT logged: and editor Debug context-menu
    ///     Win/Lose (bypass by design). Partial gigs (retry/quit mid-gig)
    ///     produce no record; accumulators reset on the next GigStartedEvent.
    ///
    /// Output: JSON Lines, append-per-gig.
    ///   Editor:       &lt;projectRoot&gt;/DevTelemetry/gig_runs_YYYY-MM-DD.jsonl
    ///   Dev player:   Application.persistentDataPath/DevTelemetry/…
    /// Never under Assets/ or Resources/ (no importer churn, never shipped).
    ///
    /// [BAL-1] v4: cada registro lleva «balance» (BalanceTrace: loops, Big Num previsto/real,
    /// combos, Finishers, público al empezar y acabar cada canción) y cada jugada su loop.
    /// Además, DevTelemetry/ultimo_gig.json se reescribe al cerrar cada canción (gig en curso,
    /// también si se abandona) y al acabar el gig. Los indicadores se calculan fuera del juego:
    /// Tools/telemetria/resumen.py.
    /// </summary>
    public static class DevRunTelemetryLogger
    {
        private const string Tag = "[DevRunTelemetryLogger]";
        private const int SchemaVersion = 6; // [S6] v2: lineupId · [DEV-TUNING-1] v3: factory, tuning · [BAL-1] v4: balance · [ETEREA-1] v5: fades · [ETEREA-2] v6: received

        // ---------------------------------------------------------------
        // Record DTOs (JsonUtility-serializable)
        // ---------------------------------------------------------------

        [Serializable]
        private class GigRecord
        {
            public int schemaVersion;
            public string timestampUtc;
            public string sessionId;        // groups one play-session sitting
            public string encounterLabel;   // GigEncounter.GetLabel()
            public int requiredSongCount;
            public bool won;
            public string lossCause;        // "unconvinced_after_final_song" | "" on win
            public int songsCompleted;      // PD.CurrentSongIndex at outcome
            public int loopsPlayed;         // LoopResolvedEvent count this gig
            public string lineupId;         // [S6] "duo" | "trio" | "cuarteto" | "libre" | "config"
            public bool factory;            // [DEV-TUNING-1] true = sin ajustes de F5/F12 encima de los assets
            public string tuning;           // [DEV-TUNING-1] "clave=valor;…" ("" = de fábrica)
            public List<string> roster = new List<string>();
            public List<AudienceRecord> audience = new List<AudienceRecord>();
            public List<PlayRecord> plays = new List<PlayRecord>();       // ordered
            public List<PlayCountRecord> playCounts = new List<PlayCountRecord>();
            public ALWTTT.Data.BalanceTrace.GigTrace balance;               // [BAL-1] v4: loops, canciones, Finishers
            public List<FadeRecord> fades = new List<FadeRecord>();       // [ETEREA-1] v5: cartas etéreas desvanecidas
            public List<ReceivedRecord> received = new List<ReceivedRecord>();   // [ETEREA-2] v6: cartas que metió el público
        }

        /// <summary>[ETEREA-2] A card an audience member slipped into the hand or the piles.</summary>
        [Serializable]
        private class ReceivedRecord
        {
            public string cardId;
            public int songIndex;        // PD.CurrentSongIndex when it arrived (songs already played)
            public string from;          // audience CharacterId
            public string destination;   // "hand" | "draw" | "discard" (a full hand lands in "discard")
        }

        /// <summary>[ETEREA-1 / 3f] An Ethereal card that was still in hand when its song ended.</summary>
        [Serializable]
        private class FadeRecord
        {
            public string cardId;
            public int songIndex;        // PD.CurrentSongIndex when it faded
            public int fadeEffects;      // how many "on fade" effects it fired (0 = it only vanished)
        }

        [Serializable]
        private class AudienceRecord
        {
            public string name;     // authored CharacterName (stable across sessions)
            public int index;       // spawn index (disambiguates duplicates)
            public int endVibe;     // remaining persuasion resistance at outcome
            public int maxVibe;
            public bool convinced;
        }

        [Serializable]
        private class PlayRecord
        {
            public string cardId;        // CardDefinition.Id
            public int songIndex;        // PD.CurrentSongIndex AT PLAY TIME (confound guard)
            public bool isComposition;
            public int inspirationCost;  // authored cost
            public int loop;             // [BAL-1] v4: loop en que se jugó (1-based); 0 = antes de Tocar
        }

        [Serializable]
        private class PlayCountRecord
        {
            public string cardId;
            public int count;
        }

        // ---------------------------------------------------------------
        // State
        // ---------------------------------------------------------------

        private static readonly string SessionId =
            Guid.NewGuid().ToString("N").Substring(0, 8);

        private static bool _initialized;
        private static int _requiredSongCount;
        private static int _loopsThisGig;
        private static readonly List<PlayRecord> _plays = new List<PlayRecord>();
        private static readonly List<FadeRecord> _fades = new List<FadeRecord>();   // [ETEREA-1]
        private static readonly List<ReceivedRecord> _received = new List<ReceivedRecord>();   // [ETEREA-2]

        /// <summary>Full path of the most recent record write (empty until the
        /// first gig resolves). Surfaced by the Dev Stats tab.</summary>
        public static string LastWritePath { get; private set; } = string.Empty;

        // ---------------------------------------------------------------
        // Lifecycle (called by DevModeController)
        // ---------------------------------------------------------------

        public static void Initialize()
        {
            if (_initialized) return;
            var bus = SensoryEventBus.Instance;
            if (bus == null)
            {
                Debug.LogWarning($"{Tag} No SensoryEventBus at init — logger inactive.");
                return;
            }

            bus.Subscribe<GigStartedEvent>(OnGigStarted);
            bus.Subscribe<CardPlayedEvent>(OnCardPlayed);
            bus.Subscribe<LoopResolvedEvent>(OnLoopResolved);
            bus.Subscribe<GigOutcomeEvent>(OnGigOutcome);
            ALWTTT.Data.BalanceTrace.Changed += OnBalanceChanged;   // [BAL-1]
            DeckManager.EtherealFaded += OnEtherealFaded;           // [ETEREA-1]
            DeckManager.AudienceCardAdded += OnAudienceCardAdded;   // [ETEREA-2]
            _initialized = true;
            Debug.Log($"{Tag} Initialized (session {SessionId}). Records → {OutputDirectory()}");
        }

        public static void Shutdown()
        {
            if (!_initialized) return;
            var bus = SensoryEventBus.Instance;
            if (bus != null)
            {
                bus.Unsubscribe<GigStartedEvent>(OnGigStarted);
                bus.Unsubscribe<CardPlayedEvent>(OnCardPlayed);
                bus.Unsubscribe<LoopResolvedEvent>(OnLoopResolved);
                bus.Unsubscribe<GigOutcomeEvent>(OnGigOutcome);
            }
            ALWTTT.Data.BalanceTrace.Changed -= OnBalanceChanged;
            DeckManager.EtherealFaded -= OnEtherealFaded;
            DeckManager.AudienceCardAdded -= OnAudienceCardAdded;
            _initialized = false;
        }

        // ---------------------------------------------------------------
        // Handlers (read-only; every handler is exception-safe by bus contract,
        // but WriteRecord additionally try/catches so IO can never leak upward)
        // ---------------------------------------------------------------

        private static void OnGigStarted(GigStartedEvent e)
        {
            _plays.Clear();
            _fades.Clear();
            _received.Clear();
            _loopsThisGig = 0;
            _requiredSongCount = e.RequiredSongCount;
        }

        // [ETEREA-2] One record per card the audience adds (DeckManager.AddAudienceCard).
        private static void OnAudienceCardAdded(ALWTTT.Cards.CardDefinition def, string from, string destination)
        {
            if (def == null) return;
            var pd = GameManager.Instance != null ? GameManager.Instance.PersistentGameplayData : null;
            _received.Add(new ReceivedRecord
            {
                cardId = def.Id,
                songIndex = pd != null ? pd.CurrentSongIndex : -1,
                from = from,
                destination = destination
            });
        }

        // [ETEREA-1 / 3f] Fades fire on OnGigSongFeedbackReady, before GigManager advances
        // CurrentSongIndex: songIndex is the song that just ended, the same index its plays carry.
        private static void OnEtherealFaded(IReadOnlyList<ALWTTT.Cards.CardDefinition> faded)
        {
            var pd = GameManager.Instance != null ? GameManager.Instance.PersistentGameplayData : null;
            foreach (var def in faded)
            {
                if (def == null) continue;
                var fx = def.Payload != null ? def.Payload.FadeEffects : null;
                _fades.Add(new FadeRecord
                {
                    cardId = def.Id,
                    songIndex = pd != null ? pd.CurrentSongIndex : -1,
                    fadeEffects = fx != null ? fx.Count : 0
                });
            }
        }

        private static void OnCardPlayed(CardPlayedEvent e)
        {
            var pd = GameManager.Instance.PersistentGameplayData;
            _plays.Add(new PlayRecord
            {
                cardId = e.Definition != null ? e.Definition.Id : "(null-definition)",
                songIndex = pd != null ? pd.CurrentSongIndex : -1,
                isComposition = e.IsComposition,
                inspirationCost = e.InspirationCost,
                loop = PlayLoop()
            });
        }

        private static void OnLoopResolved(LoopResolvedEvent e) => _loopsThisGig++;

        private static int PlayLoop()
        {
            var session = ALWTTT.Managers.GigManager.Instance != null ? ALWTTT.Managers.GigManager.Instance.CompositionSession : null;
            if (session == null || session.IsBuildingBeforePlay) return 0;
            var songs = ALWTTT.Data.BalanceTrace.Current?.songs;
            int paid = songs != null && songs.Count > 0 ? songs[songs.Count - 1].loops.Count : 0;
            return paid + 1;   // el loop que está sonando
        }

        /// <summary>[BAL-1] Foto del gig en curso al cerrar cada canción: aunque se abandone
        /// la partida, queda en DevTelemetry/ultimo_gig.json.</summary>
        private static void OnBalanceChanged()
        {
            try
            {
                var trace = ALWTTT.Data.BalanceTrace.Current;
                bool done = trace != null && trace.state != "en curso";
                if (done) return;   // el resultado final lo escribe OnGigOutcome
                WriteSnapshot(BuildRecord(false, GigLossCause.None, inProgress: true));
            }
            catch (Exception ex) { Debug.LogError($"{Tag} Failed to write snapshot: {ex}"); }
        }

        private static void WriteSnapshot(GigRecord rec)
        {
            string dir = OutputDirectory();
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "ultimo_gig.json");
            File.WriteAllText(path, JsonUtility.ToJson(rec, true));
            LastSnapshotPath = path;
        }

        /// <summary>[BAL-1] Ruta de la última foto del gig (ultimo_gig.json).</summary>
        public static string LastSnapshotPath { get; private set; } = string.Empty;

        private static void OnGigOutcome(GigOutcomeEvent e)
        {
            try { WriteRecord(e.Won, e.Cause); }
            catch (Exception ex)
            {
                Debug.LogError($"{Tag} Failed to write gig record: {ex}");
            }
            finally
            {
                _plays.Clear();
                _fades.Clear();
                _received.Clear();
                _loopsThisGig = 0;
            }
        }

        // ---------------------------------------------------------------
        // Record assembly + IO
        // ---------------------------------------------------------------

        private static void WriteRecord(bool won, GigLossCause cause)
        {
            var rec = BuildRecord(won, cause, inProgress: false);

            string dir = OutputDirectory();
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir,
                $"gig_runs_{DateTime.Now:yyyy-MM-dd}.jsonl");
            File.AppendAllText(path, JsonUtility.ToJson(rec) + Environment.NewLine);
            WriteSnapshot(rec);   // [BAL-1] la foto queda con el resultado final

            LastWritePath = path;
            Debug.Log($"{Tag} Gig record appended ({(won ? "WIN" : "LOSS")}, " +
                      $"{_plays.Count} plays, {_loopsThisGig} loops) → {path}");
        }

        private static GigRecord BuildRecord(bool won, GigLossCause cause, bool inProgress)
        {
            var pd = GameManager.Instance.PersistentGameplayData;
            var gm = ALWTTT.Managers.GigManager.Instance;

            var rec = new GigRecord
            {
                schemaVersion = SchemaVersion,
                timestampUtc = DateTime.UtcNow.ToString("o"),
                sessionId = SessionId,
                won = won,
                lossCause = won || inProgress ? string.Empty
                    : cause == GigLossCause.CohesionCollapse ? "cohesion_collapse"
                    : "unconvinced_after_final_song",
                songsCompleted = pd != null ? pd.CurrentSongIndex : -1,
                loopsPlayed = _loopsThisGig,
                requiredSongCount = _requiredSongCount,
                plays = new List<PlayRecord>(_plays),
                fades = new List<FadeRecord>(_fades),
                received = new List<ReceivedRecord>(_received)
            };

            // Encounter label — same fallback chain LoseGig uses.
            var encounter = pd != null && pd.CurrentEncounter != null
                ? pd.CurrentEncounter
                : gm != null ? gm.CurrentGigEncounter : null;
            rec.encounterLabel = encounter != null ? encounter.GetLabel() : "(none)";

            // [S6 NAVE-2] Where the band came from: dormitory pick or config.
            rec.lineupId = pd != null && !string.IsNullOrEmpty(pd.ChosenLineupId)
                ? pd.ChosenLineupId : "config";

            // [DEV-TUNING-1] Si la partida no se jugó con los valores de fábrica, que se sepa:
            // si no, los datos de balance de builds con ajustes distintos se mezclan.
            var tuning = new List<string>();
            string devTuning = ALWTTT.Data.DevTuning.Describe();
            if (!string.IsNullOrEmpty(devTuning)) tuning.Add(devTuning);
            if (ALWTTT.Data.InspirationRules.HasLocalOverrides) tuning.Add("econ2=local");
            if (DevModeController.InfiniteTurnsEnabled) tuning.Add("infiniteTurns=true");
            rec.tuning = string.Join(";", tuning);
            rec.factory = tuning.Count == 0;

            // Roster (stable authored ids).
            if (gm != null && gm.CurrentMusicianCharacterList != null)
                foreach (var m in gm.CurrentMusicianCharacterList)
                    if (m != null && m.MusicianCharacterData != null)
                        rec.roster.Add(m.MusicianCharacterData.CharacterId);

            // Per-audience end state. GigOutcomeEvent publishes BEFORE
            // WinGig()/LoseGig(), so this snapshot precedes any cleanup.
            // NOTE: uses authored CharacterName + spawn index, NOT
            // AudienceCharacterBase.CharacterId (which embeds GetInstanceID and
            // is not stable across sessions).
            if (gm != null && gm.CurrentAudienceCharacterList != null)
            {
                for (int i = 0; i < gm.CurrentAudienceCharacterList.Count; i++)
                {
                    var aud = gm.CurrentAudienceCharacterList[i];
                    if (aud == null || aud.Stats == null) continue;
                    rec.audience.Add(new AudienceRecord
                    {
                        name = aud.AudienceCharacterData != null
                            ? aud.AudienceCharacterData.CharacterName : "(unknown)",
                        index = i,
                        endVibe = aud.Stats.CurrentVibe,
                        maxVibe = aud.Stats.MaxVibe,
                        convinced = aud.Stats.IsConvinced
                    });
                }
            }

            // Per-card counts (aggregate of the ordered play list).
            var counts = new Dictionary<string, int>();
            foreach (var p in _plays)
                counts[p.cardId] = counts.TryGetValue(p.cardId, out var c) ? c + 1 : 1;
            foreach (var kvp in counts)
                rec.playCounts.Add(new PlayCountRecord { cardId = kvp.Key, count = kvp.Value });

            rec.balance = ALWTTT.Data.BalanceTrace.Current;   // [BAL-1]
            return rec;
        }

        /// <summary>[S9c] Folder the JSONL files go to (editor: project root; player: persistentDataPath).</summary>
        public static string OutputFolder => OutputDirectory();

        private static string OutputDirectory()
        {
#if UNITY_EDITOR
            // <projectRoot>/DevTelemetry — outside Assets/, no importer churn.
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "DevTelemetry"));
#else
            return Path.Combine(Application.persistentDataPath, "DevTelemetry");
#endif
        }
    }
}
#endif