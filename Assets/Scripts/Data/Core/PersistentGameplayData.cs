using ALWTTT.Cards;
using ALWTTT.Characters.Band;
using ALWTTT.Encounters;
using ALWTTT.Managers;
using ALWTTT.Musicians;
using MidiGenPlay.Composition;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ALWTTT.Data
{
    [Serializable]
    public class PersistentGameplayData
    {
        private readonly GameplayData gameplayData;

        // Band
        [SerializeField] private List<MusicianBase> musicianList;
        [SerializeField] private List<MusicianHealthData> musicianHealthDataList;
        [SerializeField] private List<MusicianGameplayData> musicianGameplayDataList;
        [SerializeField] private List<SongData> currentSongList;

        [Serializable]
        public class BandConflict
        {
            public string id;   // guid
            public string musicianAId;  // required
            public string musicianBId;  // optional (null/empty => internal conflict)
            public int severity;    // 1..5?
            public string type; // enum string or code (creative differences, jealousy, etc.)
        }

        [SerializeField] private List<BandConflict> bandConflicts = new();

        // World
        [SerializeField] private List<MusicianBase> availableMusiciansList;
        [SerializeField] private List<string> usedRandomEventIds;
        // eventId -> sector
        [SerializeField] private SerializableStringIntDictionary eventLastSeenSector;

        // Deckbuilding
        [SerializeField] private List<CardDefinition> currentActionCards = new();
        [SerializeField] private List<CardDefinition> currentCompositionCards = new();

        [SerializeField]
        private SerializableCardInventory musicianGrantedActionCards =
            new SerializableCardInventory();
        [SerializeField]
        private SerializableCardInventory musicianGrantedCompositionCards =
            new SerializableCardInventory();

        // Gig Gameplay
        [SerializeField] private int drawCount;
        [SerializeField] private bool discardHandBetweenTurns;

        // Inspiration
        [SerializeField] private int maxInspiration;
        [SerializeField] private int currentInspiration;
        [SerializeField] private int turnStartingInspiration;
        [SerializeField] private bool keepInspirationBetweenTurns;

        [SerializeField] private int initialGigInspiration;
        [SerializeField] private int inspirationPerLoop;

        [SerializeField] private bool isRandomDeck;
        [SerializeField] private bool canUseCards;
        [SerializeField] private bool canSelectCards;

        [SerializeField] private SongData currentSong;
        [SerializeField] private int currentSongIndex;
        [SerializeField] private List<CardDefinition> songModifierCardsList;


        // Sector Info
        [SerializeField] private int currentSectorId;
        [SerializeField] private int currentEncounterId;
        [SerializeField] private GigEncounter currentEncounter;
        [SerializeField] private bool isFinalEncounter;
        [SerializeField] private int lastMapNodeId;

        // [MAP-DEMO-1] Linear demo map: index of the next playable node.
        // Advanced at launch (a node is consumed win or lose, D-MAP-DEMO-2=A).
        [SerializeField] private int linearMapNextNode;
        // [S11 MAPA-2] Nodes played this run, in order (the map is a graph now: the next
        // node is no longer index + 1). LinearMapNextNode stays = gigs played.
        [SerializeField] private List<int> linearMapPath = new List<int>();
        // [S11 / D5=B] The Queen was won in a map run: the map shows pollinated.
        [SerializeField] private bool mapTourWon;

        // [MAP-DEMO-1] The tutorial opt-in is asked once per run, not per gig.
        [SerializeField] private bool tutorialOptInAnswered;

        // [S10] Run seed: rolled once per run (MainMenu fresh run, or lazily by the map).
        // 0 = not rolled yet. Decides the random map node (D5=A); same seed, same node.
        [SerializeField] private int runSeed;

        // [S10 / D1a=A] True only in the run started by the menu's «Tutorial» button:
        // fixed quartet, guided arc with the minimal dialog allow-list (D1b=A).
        [SerializeField] private bool tutorialRun;

        // [S6 NAVE-2] Band chosen in the dormitory (D2=A). Empty = not chosen:
        // the first map node falls back to the DemoLaunchConfig roster.
        // Applied once, on the first node; locked after it (D3=A).
        [SerializeField] private List<MusicianBase> chosenBandRoster = new List<MusicianBase>();
        // "duo" | "trio" | "cuarteto" | "libre"; empty = not chosen (telemetry: "config").
        [SerializeField] private string chosenLineupId = string.Empty;

        // Sector Map runtime state
        [SerializeField] private SectorMapState currentSectorMapState;

        // Global meta for SectorMap HUD (Fans/Level, Band Cohesion)
        [SerializeField] private int fans;           // total Fans (XP equivalent)
        [SerializeField] private int bandCohesion;   // if <= 0, Game Over

        // Story / Unlock meta
        [SerializeField] private List<string> storyTags = new List<string>();


        // Records
        [SerializeField] private int gigsWon;

        // Tutorial (S4): persisted first-time-tutorial fired ids. List (not HashSet)
        // for Unity serializability; consumed by TutorialController. In-memory across
        // scene loads via the GameManager singleton (no disk save system today).
        [SerializeField] private List<string> firedTutorialDialogs = new List<string>();

        // [DEMO-FIXES-A / DEMO-TUT-TOGGLE / D-DF-1=A] Single source of truth for
        // "tutorial activo". Written ONLY by the gig-open opt-in prompt (via
        // GigManager.Start); read ONE-SHOT at gig open (D-DF-3=A). Persists
        // across gigs within a launch (DontDestroyOnLoad) and serves as the
        // prompt's visual default (D-DF-2=A). No disk save system exists: it
        // never persists across app launches.
        [SerializeField] private bool tutorialEnabled = true;

        #region Encapsulation

        public List<MusicianBase> MusicianList
        {
            get => musicianList;
            set => musicianList = value;
        }

        public List<MusicianHealthData> MusicianHealthDataList
        {
            get => musicianHealthDataList;
            set => musicianHealthDataList = value;
        }

        public List<MusicianGameplayData> MusicianGameplayDataList
        {
            get => musicianGameplayDataList;
            set => musicianGameplayDataList = value;
        }

        public List<SongData> CurrentSongList
        {
            get => currentSongList;
            set => currentSongList = value;
        }

        public List<MusicianBase> AvailableMusiciansList
        {
            get => availableMusiciansList;
            set => availableMusiciansList = value;
        }

        public int DrawCount
        {
            get => drawCount;
            set => drawCount = value;
        }

        public int MaxInspiration
        {
            get => maxInspiration;
            set => maxInspiration = value;
        }

        public int CurrentInspiration
        {
            get => currentInspiration;
            set => currentInspiration = value;
        }

        public int TurnStartingInspiration
        {
            get => turnStartingInspiration;
            set => turnStartingInspiration = value;
        }

        public int InitialGigInspiration
        {
            get => initialGigInspiration;
            set => initialGigInspiration = value;
        }

        public int InspirationPerLoop
        {
            get => inspirationPerLoop;
            set => inspirationPerLoop = value;
        }

        public List<BandConflict> BandConflicts => bandConflicts;

        public List<CardDefinition> CurrentActionCards
        {
            get => currentActionCards;
            set => currentActionCards = value;
        }

        public List<CardDefinition> CurrentCompositionCards
        {
            get => currentCompositionCards;
            set => currentCompositionCards = value;
        }

        public bool IsRandomDeck => isRandomDeck;

        public bool CanUseCards
        {
            get => canUseCards;
            set => canUseCards = value;
        }

        public bool CanSelectCards
        {
            get => canSelectCards;
            set => canSelectCards = value;
        }

        public bool DiscardHandBetweenTurns
        {
            get => discardHandBetweenTurns;
            set => discardHandBetweenTurns = value;
        }

        public bool KeepInspirationBetweenTurns
        {
            get => keepInspirationBetweenTurns;
            set => keepInspirationBetweenTurns = value;
        }

        public int CurrentSectorId
        {
            get => currentSectorId;
            set => currentSectorId = value;
        }

        public int CurrentEncounterId
        {
            get => currentEncounterId;
            set => currentEncounterId = value;
        }

        public bool IsFinalEncounter
        {
            get => isFinalEncounter;
            set => isFinalEncounter = value;
        }

        public int LastMapNodeId
        {
            get => lastMapNodeId;
            set => lastMapNodeId = value;
        }

        public int LinearMapNextNode
        {
            get => linearMapNextNode;
            set => linearMapNextNode = value;
        }

        /// <summary>[S11 MAPA-2] Map nodes played this run, in play order.</summary>
        public List<int> LinearMapPath => linearMapPath ??= new List<int>();

        /// <summary>[S11 / D5=B] The tour ended with the Queen won (map shows pollinated).</summary>
        public bool MapTourWon { get => mapTourWon; set => mapTourWon = value; }

        public bool TutorialOptInAnswered
        {
            get => tutorialOptInAnswered;
            set => tutorialOptInAnswered = value;
        }

        /// <summary>[S10] Run seed (0 = not rolled yet).</summary>
        public int RunSeed
        {
            get => runSeed;
            set => runSeed = value;
        }

        /// <summary>[S10 / D1a=A] The run started by the menu's «Tutorial» button.</summary>
        public bool TutorialRun
        {
            get => tutorialRun;
            set => tutorialRun = value;
        }

        /// <summary>[S6 NAVE-2] Band picked in the dormitory; empty if none.</summary>
        public IReadOnlyList<MusicianBase> ChosenBandRoster => chosenBandRoster;

        /// <summary>[S6 NAVE-2] Lineup id of <see cref="ChosenBandRoster"/>; empty if none.</summary>
        public string ChosenLineupId => chosenLineupId;

        public bool HasChosenBand => chosenBandRoster != null && chosenBandRoster.Count > 0;

        /// <summary>[S6 NAVE-2] Store the dormitory pick (copy, nulls skipped).</summary>
        public void SetChosenBand(IEnumerable<MusicianBase> roster, string lineupId)
        {
            chosenBandRoster = new List<MusicianBase>();
            if (roster != null)
                foreach (var m in roster)
                    if (m != null && !chosenBandRoster.Contains(m)) chosenBandRoster.Add(m);
            chosenLineupId = lineupId ?? string.Empty;
        }



        public SongData CurrentSong
        {
            get => currentSong;
            set => currentSong = value;
        }

        public GigEncounter CurrentEncounter
        {
            get => currentEncounter;
            set => currentEncounter = value;
        }

        public int CurrentSongIndex
        {
            get => currentSongIndex;
            set => currentSongIndex = value;
        }

        public List<CardDefinition> SongModifierCardsList
        {
            get => songModifierCardsList;
            set => songModifierCardsList = value;
        }

        public SectorMapState CurrentSectorMapState
        {
            get => currentSectorMapState;
            set => currentSectorMapState = value;
        }

        public int Fans
        {
            get => fans;
            set => fans = value;
        }

        // [COH-1 / D3] Fired on every change so the gig HUD can show cohesion
        // (breakdowns change it mid-gig). Static: PD is a plain object that is
        // rebuilt by InitGameplayData, listeners must not hold an instance.
        public static event Action<int> BandCohesionChanged;

        public int BandCohesion
        {
            get => bandCohesion;
            set
            {
                if (bandCohesion == value) return;
                bandCohesion = value;
                BandCohesionChanged?.Invoke(value);
            }
        }

        public IReadOnlyList<string> StoryTags => storyTags;

        public int GigsWon
        {
            get => gigsWon;
            set => gigsWon = value;
        }
        #endregion

        public PersistentGameplayData(GameplayData gameplayData)
        {
            this.gameplayData = gameplayData;

            InitData();
        }

        private void InitData()
        {
            Debug.Log("<color=white>Initializing PersistentGameplayData...</color>");

            MusicianList = new List<MusicianBase>(gameplayData.InitialMusicianList);
            AvailableMusiciansList = new List<MusicianBase>();
            foreach (var mus in gameplayData.AllMusiciansList)
            {
                if (MusicianList.Contains(mus)) continue;
                AvailableMusiciansList.Add(mus);
            }

            drawCount = gameplayData.DrawCount;
            maxInspiration = gameplayData.MaxInspiration;
            turnStartingInspiration = 0;
            currentInspiration = turnStartingInspiration;

            CanUseCards = true;
            CanSelectCards = true;
            DiscardHandBetweenTurns = gameplayData.DiscardHandBetweenTurns;
            KeepInspirationBetweenTurns = gameplayData.KeepInspirationBetweenTurns;

            isRandomDeck = gameplayData.IsRandomDeck;

            CurrentActionCards = new List<CardDefinition>();
            CurrentCompositionCards = new List<CardDefinition>();

            CurrentSongList = gameplayData.InitialSongList;
            CurrentSongIndex = 0;
            SongModifierCardsList = new List<CardDefinition>();

            CurrentSectorId = 0;
            CurrentEncounterId = 0;
            IsFinalEncounter = false;
            LinearMapNextNode = 0;          // [MAP-DEMO-1]
            LinearMapPath.Clear();          // [S11 MAPA-2]
            MapTourWon = false;             // [S11 / D5=B]
            TutorialOptInAnswered = false;  // [MAP-DEMO-1]
            RunSeed = 0;                    // [S10]
            TutorialRun = false;            // [S10]
            SetChosenBand(null, string.Empty); // [S6 NAVE-2]

            musicianHealthDataList = new List<MusicianHealthData>();
            musicianGameplayDataList = new List<MusicianGameplayData>();

            CurrentSectorMapState = null; // must be generated on first entry to SectorMap scene
            Fans = 0;
            BandCohesion = gameplayData.InitialCohesion;

            // Records
            GigsWon = 0;
        }

        #region Story / Events
        public bool HasStoryTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return false;
            return storyTags.Contains(tag);
        }

        public void AddStoryTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return;
            if (storyTags == null) storyTags = new List<string>();
            if (!storyTags.Contains(tag)) storyTags.Add(tag);
        }

        public bool RemoveStoryTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag) || storyTags == null) return false;
            return storyTags.Remove(tag);
        }

        public bool HasUsedRandomEvent(string eventId) => usedRandomEventIds.Contains(eventId);

        public void MarkRandomEventUsed(string eventId, int currentSectorId)
        {
            if (string.IsNullOrEmpty(eventId)) return;
            if (!usedRandomEventIds.Contains(eventId)) usedRandomEventIds.Add(eventId);
            eventLastSeenSector[eventId] = currentSectorId;
        }

        public int GetEventLastSeenSector(string eventId)
        {
            return eventLastSeenSector.TryGetValue(eventId, out var s) ? s : -1;
        }
        #endregion

        #region Deck
        public void AddCardToDeck(CardDefinition card)
        {
            if (card == null) return;
            if (card.IsAction) currentActionCards.Add(card);
            else if (card.IsComposition) currentCompositionCards.Add(card);
        }

        // Grants cards to the deck AND records they came from musicianId
        public void GrantCardsToMusician(string musicianId, IEnumerable<CardDefinition> cards)
        {
            if (string.IsNullOrEmpty(musicianId) || cards == null) return;

            foreach (var c in cards)
            {
                if (c == null) continue;
                if (c.IsAction)
                {
                    currentActionCards.Add(c);
                    musicianGrantedActionCards.AddCard(musicianId, c);
                }
                else if (c.IsComposition)
                {
                    currentCompositionCards.Add(c);
                    musicianGrantedCompositionCards.AddCard(musicianId, c);
                }
            }
        }

        // Overload convenience for single card
        public void GrantCardToMusician(string musicianId, CardDefinition card)
        {
            if (string.IsNullOrEmpty(musicianId) || card == null) return;
            if (card.IsAction)
            {
                currentActionCards.Add(card);
                musicianGrantedActionCards.AddCard(musicianId, card);
            }
            else if (card.IsComposition)
            {
                currentCompositionCards.Add(card);
                musicianGrantedCompositionCards.AddCard(musicianId, card);
            }
        }
        #endregion

        #region Venue SFX unlocks (S5h / #6b-lite)
        // Per-threshold venue-SFX unlock state (1=lights, 2=smoke, 3=fire — mirrors
        // GigManager stage indices). Run-scoped (D7): reset in ApplyRunConfig,
        // preserved across Retry (scene reload only) — same lifecycle as reward
        // cards. The future equipment system replaces the bools with per-slot
        // equipment refs; the stage-indexed API below is the stable surface.
        [SerializeField] private bool[] sfxStageUnlocked = new bool[3];

        public bool IsSfxStageUnlocked(int stage) =>
            sfxStageUnlocked != null && stage >= 1 &&
            stage <= sfxStageUnlocked.Length && sfxStageUnlocked[stage - 1];

        public bool AnySfxUnlocked =>
            IsSfxStageUnlocked(1) || IsSfxStageUnlocked(2) || IsSfxStageUnlocked(3);

        public bool AllSfxUnlocked =>
            IsSfxStageUnlocked(1) && IsSfxStageUnlocked(2) && IsSfxStageUnlocked(3);

        /// <summary>[S5h / D6] Sequential unlock: lights → smoke → fire.</summary>
        public bool TryUnlockNextSfxStage(out int unlockedStage)
        {
            if (sfxStageUnlocked == null || sfxStageUnlocked.Length < 3)
                sfxStageUnlocked = new bool[3];

            for (int i = 0; i < sfxStageUnlocked.Length; i++)
            {
                if (sfxStageUnlocked[i]) continue;
                sfxStageUnlocked[i] = true;
                unlockedStage = i + 1;
                return true;
            }
            unlockedStage = -1;
            return false;
        }

        public void ResetSfxUnlocks() => sfxStageUnlocked = new bool[3];
        #endregion

        #region Rewards (S5h)
        /// <summary>
        /// [S5h / D2=B] Flag-sourced reward pool: entries on the current band's
        /// per-musician catalogs with RewardPool + UnlockedByDefault, excluding
        /// cards already in the run deck (D9 — reference identity suffices: deck
        /// copies reference the same CardDefinition asset). Generic-catalog reward
        /// sourcing is deferred to S6 (PD does not retain the GigSetupRosterSO
        /// after launch; no generic reward entries exist today).
        /// </summary>
        public List<CardDefinition> BuildRewardCardPool()
        {
            var pool = new List<CardDefinition>();
            if (MusicianList == null) return pool;

            foreach (var m in MusicianList)
            {
                var data = m != null ? m.MusicianCharacterData : null;
                var catalog = data != null ? data.CardCatalog : null;
                if (catalog == null || catalog.Entries == null) continue;

                foreach (var e in catalog.Entries)
                {
                    if (e?.card == null) continue;
                    if (!e.IsReward || !e.UnlockedByDefault) continue;
                    if (pool.Contains(e.card)) continue;
                    if (CurrentActionCards != null &&
                        CurrentActionCards.Contains(e.card)) continue;        // D9
                    if (CurrentCompositionCards != null &&
                        CurrentCompositionCards.Contains(e.card)) continue;   // D9
                    pool.Add(e.card);
                }
            }
            return pool;
        }

        /// <summary>
        /// [DEMO-FIXES-A / DF-CATALOG / D-DF-7=A] Band-scoped card-catalog
        /// union: every distinct CardDefinition referenced by any entry of any
        /// CURRENT band musician's CardCatalog, regardless of acquisition
        /// flags (a dev spawner wants everything the musician can ever own).
        /// Non-alloc: fills the caller's buffer. Runtime read only — no asset
        /// mutation. Out-of-roster musicians (Conito pre-entry) are excluded
        /// by construction, so out-of-spec catalogs never reach runtime through
        /// this path until their owner joins the band. Generic-catalog entries
        /// are NOT included (PD does not retain the GigSetupRosterSO after
        /// launch — same limitation as BuildRewardCardPool).
        /// </summary>
        public void BuildBandCardCatalog(List<CardDefinition> results)
        {
            if (results == null) return;
            results.Clear();
            if (MusicianList == null) return;

            foreach (var m in MusicianList)
            {
                var data = m != null ? m.MusicianCharacterData : null;
                var catalog = data != null ? data.CardCatalog : null;
                if (catalog == null || catalog.Entries == null) continue;

                foreach (var e in catalog.Entries)
                {
                    if (e?.card == null) continue;
                    if (!results.Contains(e.card)) results.Add(e.card);
                }
            }
        }


        /// <summary>
        /// [S5h / D4] Type-correct, provenance-tracked reward grant. Resolves the
        /// owning musician from the current band by the card's fixed performer
        /// type; falls back to a plain deck add for AnyMusician / unresolvable
        /// cards (mirrors the generic-catalogue provenance rule). Replaces
        /// ChoiceCard's direct CurrentActionCards.Add, which mis-filed
        /// composition cards into the action list.
        /// </summary>
        public void GrantRewardCard(CardDefinition card)
        {
            if (card == null) return;

            string ownerId = null;
            if (card.RequiresFixedPerformer && MusicianList != null)
            {
                foreach (var m in MusicianList)
                {
                    var data = m != null ? m.MusicianCharacterData : null;
                    if (data == null) continue;
                    if (data.CharacterType == card.FixedPerformerType)
                    {
                        ownerId = data.CharacterId;
                        break;
                    }
                }
            }

            if (!string.IsNullOrEmpty(ownerId)) GrantCardToMusician(ownerId, card);
            else AddCardToDeck(card);

            Debug.Log("[PersistentGameplayData] [S5h] Reward card granted: " +
                      $"'{card.name}' owner={(ownerId ?? "<generic>")}");
        }
        #endregion

        #region Band

        public void SetBandDeck(BandDeckData bandDeck)
        {
            // Clear runtime decks
            if (currentActionCards == null)
                currentActionCards = new List<CardDefinition>();

            if (currentCompositionCards == null)
                currentCompositionCards = new List<CardDefinition>();

            currentActionCards.Clear();
            currentCompositionCards.Clear();

            // Reset provenance of granted cards, because this is a full deck replace
            musicianGrantedActionCards = new SerializableCardInventory();
            musicianGrantedCompositionCards = new SerializableCardInventory();

            isRandomDeck = false;

            if (bandDeck == null)
            {
                Debug.LogWarning("[PersistentGameplayData] SetBandDeck called with null deck.");
                return;
            }

            // M4.4 Deck Contract Evolution: deck is a multiset of
            // (card, count) entries. Each entry contributes `count` independent
            // references to the action / composition pile lists. The pre-M4.4
            // dedup-by-reference is gone � multiplicity is now the contract.
            var entries = bandDeck.Entries;
            if (entries == null)
            {
                Debug.LogWarning($"[PersistentGameplayData] " +
                    $"BandDeck '{bandDeck.name}' has null Entries.");
                return;
            }

            int totalAction = 0;
            int totalComposition = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry == null) continue;

                var card = entry.card;
                if (card == null) continue;

                int copies = Mathf.Max(1, entry.count);

                if (card.IsAction)
                {
                    for (int k = 0; k < copies; k++) currentActionCards.Add(card);
                    totalAction += copies;
                }
                else if (card.IsComposition)
                {
                    for (int k = 0; k < copies; k++) currentCompositionCards.Add(card);
                    totalComposition += copies;
                }
                else
                {
                    Debug.LogWarning($"[PersistentGameplayData] " +
                        $"Card '{card.name}' is neither Action nor Composition. Skipped (�{copies}).");
                }
            }

            Debug.Log($"[PersistentGameplayData] SetBandDeck -> " +
                      $"Action={totalAction}, " +
                      $"Composition={totalComposition} " +
                      $"(Deck='{bandDeck.name}', uniqueEntries={entries.Count})");
        }

        /// <summary>
        /// M4.6-prep batch (2): per-musician auto-assembly path. Builds the
        /// runtime deck by reading each musician's <c>CardCatalog</c>
        /// (starter-flagged entries, expanded by <c>starterCopies</c>) and
        /// merging an optional generic catalogue.
        ///
        /// Mirrors <see cref="SetBandDeck"/>'s reset semantics: clears piles,
        /// resets per-musician granted-card inventories, sets
        /// <c>isRandomDeck = false</c>.
        ///
        /// Per-musician contributions populate
        /// <c>musicianGrantedActionCards</c> /
        /// <c>musicianGrantedCompositionCards</c> so
        /// <see cref="RemoveMusicianFromBand"/> can clean up correctly when a
        /// musician departs mid-run. Generic-catalogue contributions are NOT
        /// provenance-tracked — they are not "from" any specific musician,
        /// so they correctly survive a musician removal.
        ///
        /// D2b: an entry with <c>StarterDeck</c> flag and
        /// <c>starterCopies &lt;= 0</c> is an author error. The runtime
        /// warns and skips rather than silently coercing to 1, so
        /// authoring bugs surface in the logs.
        /// </summary>
        public void SetBandDeckFromMusicians(
            IList<MusicianCharacterData> musicians,
            GenericCardCatalogSO genericCatalog)
        {
            // Clear runtime piles
            if (currentActionCards == null)
                currentActionCards = new List<CardDefinition>();
            if (currentCompositionCards == null)
                currentCompositionCards = new List<CardDefinition>();

            currentActionCards.Clear();
            currentCompositionCards.Clear();

            // Reset provenance (full deck replace, mirrors SetBandDeck)
            musicianGrantedActionCards = new SerializableCardInventory();
            musicianGrantedCompositionCards = new SerializableCardInventory();

            isRandomDeck = false;

            if (musicians == null || musicians.Count == 0)
            {
                Debug.LogWarning(
                    "[PersistentGameplayData] SetBandDeckFromMusicians: " +
                    "empty roster. No cards added.");
                return;
            }

            int totalAction = 0;
            int totalComposition = 0;
            int skippedNoCatalog = 0;
            int skippedZeroCopies = 0;
            int skippedNoDomain = 0;

            // [S10 / D2=A] Per-musician tally for the «mazo por alineación» log.
            var s10Tally = new List<string>();

            // --- Per-musician contributions ---
            for (int mi = 0; mi < musicians.Count; mi++)
            {
                var m = musicians[mi];
                if (m == null) continue;
                int s10A0 = currentActionCards.Count, s10C0 = currentCompositionCards.Count;

                var catalog = m.CardCatalog;
                if (catalog == null)
                {
                    Debug.LogWarning(
                        $"[PersistentGameplayData] SetBandDeckFromMusicians: " +
                        $"musician '{m.CharacterName}' (id={m.CharacterId}) " +
                        $"has no CardCatalog. Skipping contribution.");
                    skippedNoCatalog++;
                    continue;
                }

                var entries = catalog.Entries;
                if (entries == null) continue;

                for (int i = 0; i < entries.Count; i++)
                {
                    var entry = entries[i];
                    if (entry?.card == null) continue;
                    if (!entry.IsStarter) continue;

                    // D2b: starterCopies <= 0 with StarterDeck flag set is
                    // an author error. Warn + skip rather than silently
                    // coercing to 1 — the editor service clamps at write
                    // time, so this only happens via direct asset edit.
                    if (entry.starterCopies <= 0)
                    {
                        Debug.LogWarning(
                            $"[PersistentGameplayData] SetBandDeckFromMusicians: " +
                            $"entry '{entry.card.name}' on '{m.CharacterName}' " +
                            $"has StarterDeck flag but " +
                            $"starterCopies={entry.starterCopies}. Skipping.");
                        skippedZeroCopies++;
                        continue;
                    }

                    int copies = entry.starterCopies;
                    var card = entry.card;

                    if (card.IsAction)
                    {
                        for (int k = 0; k < copies; k++)
                        {
                            currentActionCards.Add(card);
                            musicianGrantedActionCards.AddCard(m.CharacterId, card);
                        }
                        totalAction += copies;
                    }
                    else if (card.IsComposition)
                    {
                        for (int k = 0; k < copies; k++)
                        {
                            currentCompositionCards.Add(card);
                            musicianGrantedCompositionCards.AddCard(m.CharacterId, card);
                        }
                        totalComposition += copies;
                    }
                    else
                    {
                        Debug.LogWarning(
                            $"[PersistentGameplayData] SetBandDeckFromMusicians: " +
                            $"card '{card.name}' on '{m.CharacterName}' is " +
                            $"neither Action nor Composition. " +
                            $"Skipping (×{copies}).");
                        skippedNoDomain++;
                    }
                }

                s10Tally.Add($"{m.CharacterName}: {currentCompositionCards.Count - s10C0} comp + " +
                             $"{currentActionCards.Count - s10A0} acc");
            }
            Debug.Log($"[S10] Mazo por músico ({musicians.Count}) | {string.Join(" · ", s10Tally)}");

            // --- Generic catalogue contributions (no provenance) ---
            int genericAction = 0;
            int genericComposition = 0;
            if (genericCatalog != null && genericCatalog.Entries != null)
            {
                var gEntries = genericCatalog.Entries;
                for (int i = 0; i < gEntries.Count; i++)
                {
                    var entry = gEntries[i];
                    if (entry?.card == null) continue;
                    if (!entry.IsStarter) continue;

                    if (entry.starterCopies <= 0)
                    {
                        Debug.LogWarning(
                            $"[PersistentGameplayData] SetBandDeckFromMusicians: " +
                            $"generic entry '{entry.card.name}' has StarterDeck " +
                            $"flag but starterCopies={entry.starterCopies}. " +
                            $"Skipping.");
                        skippedZeroCopies++;
                        continue;
                    }

                    int copies = entry.starterCopies;
                    var card = entry.card;

                    if (card.IsAction)
                    {
                        for (int k = 0; k < copies; k++)
                            currentActionCards.Add(card);
                        genericAction += copies;
                    }
                    else if (card.IsComposition)
                    {
                        for (int k = 0; k < copies; k++)
                            currentCompositionCards.Add(card);
                        genericComposition += copies;
                    }
                    else
                    {
                        Debug.LogWarning(
                            $"[PersistentGameplayData] SetBandDeckFromMusicians: " +
                            $"generic card '{card.name}' is neither Action nor " +
                            $"Composition. Skipping (×{copies}).");
                        skippedNoDomain++;
                    }
                }

                totalAction += genericAction;
                totalComposition += genericComposition;
            }

            Debug.Log(
                $"[PersistentGameplayData] SetBandDeckFromMusicians -> " +
                $"Action={totalAction} " +
                $"(per-musician={totalAction - genericAction}, " +
                $"generic={genericAction}), " +
                $"Composition={totalComposition} " +
                $"(per-musician={totalComposition - genericComposition}, " +
                $"generic={genericComposition}), " +
                $"musicians={musicians.Count}, " +
                $"skippedNoCatalog={skippedNoCatalog}, " +
                $"skippedZeroCopies={skippedZeroCopies}, " +
                $"skippedNoDomain={skippedNoDomain}");
        }


        public void ResetBandForSetup(List<MusicianBase> all)
        {
            MusicianList = new List<MusicianBase>();
            AvailableMusiciansList = new List<MusicianBase>(all);
            musicianHealthDataList = new List<MusicianHealthData>();

            CurrentSongList = new List<SongData>();
            CurrentSongIndex = 0;
            SongModifierCardsList = new List<CardDefinition>();

            CurrentActionCards = new List<CardDefinition>();
            CurrentCompositionCards = new List<CardDefinition>();
            musicianGrantedActionCards = new SerializableCardInventory();
            musicianGrantedCompositionCards = new SerializableCardInventory();
        }

        /// <summary>
        /// M4.6-prep merged (1)/(4): replace the band roster with the picked subset.
        /// Distinct from <see cref="AddMusicianToBand"/> (which also grants base cards
        /// for the recruit/meta path). This method handles roster identity only:
        /// MusicianList, AvailableMusiciansList, MusicianHealthData, MusicianGameplayData.
        /// Cards are owned entirely by the deck path (auto-assembly via
        /// <see cref="SetBandDeckFromMusicians"/>, or legacy via <see cref="SetBandDeck"/>).
        /// Health/gameplay-data entries are preserved if they already exist for a picked
        /// musician (idempotent across re-entries to GigSetupScene).
        /// </summary>
        public void SetBandRoster(IList<MusicianBase> picked)
        {
            if (picked == null)
            {
                Debug.LogWarning(
                    "[PersistentGameplayData] SetBandRoster called with null list. " +
                    "Treating as empty.");
                picked = new List<MusicianBase>();
            }

            // 1) Replace MusicianList (dedupe by reference; skip nulls)
            MusicianList = new List<MusicianBase>(picked.Count);
            for (int i = 0; i < picked.Count; i++)
            {
                var m = picked[i];
                if (m == null) continue;
                if (MusicianList.Contains(m)) continue;
                MusicianList.Add(m);
            }

            // 2) Rebuild AvailableMusiciansList = AllMusiciansList \ MusicianList
            AvailableMusiciansList = new List<MusicianBase>();
            if (gameplayData != null && gameplayData.AllMusiciansList != null)
            {
                foreach (var m in gameplayData.AllMusiciansList)
                {
                    if (m == null) continue;
                    if (MusicianList.Contains(m)) continue;
                    AvailableMusiciansList.Add(m);
                }
            }

            // 3) Ensure health and gameplay data exist for picked musicians (idempotent)
            if (musicianHealthDataList == null)
                musicianHealthDataList = new List<MusicianHealthData>();
            if (musicianGameplayDataList == null)
                musicianGameplayDataList = new List<MusicianGameplayData>();

            for (int i = 0; i < MusicianList.Count; i++)
            {
                var m = MusicianList[i];
                var data = m != null ? m.MusicianCharacterData : null;
                if (data == null) continue;

                if (musicianHealthDataList.Find(h => h.CharacterId == data.CharacterId) == null)
                {
                    // [S5e] Inverted meter: seed at FULL fortitude (Current = Max).
                    // Pre-S5e this seeded 0 (empty-stress convention); under the
                    // inversion 0 = collapsed, so a fresh musician must start at Max.
                    SetMusicianHealthData(data.CharacterId, data.InitialMaxStress, data.InitialMaxStress);
                }

                if (musicianGameplayDataList.Find(g => g.CharacterId == data.CharacterId) == null)
                {
                    var startingMelodicLeading = data.Profile != null
                        ? data.Profile.defaultMelodicLeading
                        : null;
                    SetMusicianGameplayData(data.CharacterId, startingMelodicLeading);
                }
            }

            // 4) Log
            var ids = new List<string>(MusicianList.Count);
            for (int i = 0; i < MusicianList.Count; i++)
            {
                var d = MusicianList[i] != null ? MusicianList[i].MusicianCharacterData : null;
                ids.Add(d != null ? d.CharacterId : "<null>");
            }

            Debug.Log(
                $"[PersistentGameplayData] SetBandRoster -> " +
                $"musicians={MusicianList.Count} " +
                $"(ids=[{string.Join(",", ids)}]), " +
                $"available={AvailableMusiciansList.Count}");
        }

        public MusicianHealthData SetMusicianHealthData(
            string id, int newCurrentStress, int newMaxStress)
        {
            var newData = new MusicianHealthData();
            newData.CharacterId = id;
            newData.CurrentStress = newCurrentStress;
            newData.MaxStress = newMaxStress;

            // Replace old data with new one
            var data = musicianHealthDataList.Find(x => x.CharacterId == id);
            if (data != null)
            {
                musicianHealthDataList.Remove(data);
                musicianHealthDataList.Add(newData);
            }
            else
            {
                musicianHealthDataList.Add(newData);
            }

            return newData;
        }

        public MusicianHealthData GetMusicianHealthData(string id)
        {
            foreach (var data in musicianHealthDataList)
            {
                if (data.CharacterId == id)
                    return data;
            }

            return null;
        }

        public MusicianGameplayData SetMusicianGameplayData(
            string id,
            MelodicLeadingConfig startingMelodicLeading)
        {
            var newData = new MusicianGameplayData
            {
                CharacterId = id,
                CurrentMelodicLeading = startingMelodicLeading,
                UnlockedMelodicLeadings = new List<MelodicLeadingConfig>()
            };

            if (startingMelodicLeading != null)
                newData.UnlockedMelodicLeadings.Add(startingMelodicLeading);

            // Replace if exists
            var existing = musicianGameplayDataList.Find(x => x.CharacterId == id);
            if (existing != null)
            {
                musicianGameplayDataList.Remove(existing);
                musicianGameplayDataList.Add(newData);
            }
            else
            {
                musicianGameplayDataList.Add(newData);
            }

            return newData;
        }

        public MusicianGameplayData GetMusicianGameplayData(string id)
        {
            foreach (var data in musicianGameplayDataList)
                if (data.CharacterId == id)
                    return data;
            return null;
        }

        public void AddMusicianToBand(MusicianCharacterData newMusician)
        {
            var musicianPrefab = newMusician.CharacterPrefab;
            MusicianList.Add(musicianPrefab);

            // Record base cards as coming from this musician
            GrantCardsToMusician(newMusician.CharacterId, newMusician.BaseActionCards);
            GrantCardsToMusician(newMusician.CharacterId, newMusician.BaseCompositionCards);

            AvailableMusiciansList.Remove(musicianPrefab);

            // [S5e] Inverted meter: seed a newly added musician at FULL fortitude.
            SetMusicianHealthData(newMusician.CharacterId, newMusician.InitialMaxStress, newMusician.InitialMaxStress);

            var startingMelodicLeading = newMusician.Profile != null
                ? newMusician.Profile.defaultMelodicLeading
                : null;

            SetMusicianGameplayData(newMusician.CharacterId, startingMelodicLeading);
        }

        public bool RemoveMusicianFromBand(string musicianId)
        {
            if (string.IsNullOrEmpty(musicianId)) return false;

            // Find the musician prefab in the current band by id
            MusicianBase toRemove = null;
            foreach (var mus in MusicianList)
            {
                if (mus != null && mus.CharacterId == musicianId)
                {
                    toRemove = mus;
                    break;
                }
            }

            if (toRemove == null)
            {
                Debug.LogWarning($"[Persistent] RemoveMusicianFromBand: musician id '{musicianId}' not found in band.");
                return false;
            }

            // 1) Remove musician
            MusicianList.Remove(toRemove);
            if (AvailableMusiciansList != null && !AvailableMusiciansList.Contains(toRemove))
                AvailableMusiciansList.Add(toRemove);

            // 2) Remove health entry
            var health = musicianHealthDataList?.Find(h => h.CharacterId == musicianId);
            if (health != null) musicianHealthDataList.Remove(health);

            // 3) Remove their granted cards from the deck
            if (musicianGrantedActionCards.TryRemoveAll(musicianId, out var grantedA))
            {
                foreach (var card in grantedA) currentActionCards.Remove(card);
            }
            if (musicianGrantedCompositionCards.TryRemoveAll(musicianId, out var grantedC))
            {
                foreach (var card in grantedC) currentCompositionCards.Remove(card);
            }

            return true;
        }

        public bool HasActiveConflictBetween(string musicianAId, string musicianBId)
        {
            bool wantInternal = string.IsNullOrEmpty(musicianBId);

            for (int i = 0; i < bandConflicts.Count; i++)
            {
                var c = bandConflicts[i];
                var ca = c.musicianAId;
                var cb = string.IsNullOrEmpty(c.musicianBId) ? null : c.musicianBId;

                if (wantInternal)
                {
                    // Internal conflict: match (A, null)
                    if (cb == null && ca == musicianAId) return true;
                }
                else
                {
                    // Pair conflict: unordered match (A,B) or (B,A)
                    if (cb != null)
                    {
                        if ((ca == musicianAId && cb == musicianBId) ||
                            (ca == musicianBId && cb == musicianAId))
                            return true;
                    }
                }
            }

            return false;
        }

        #endregion

        #region Songs
        public SongData GenerateSong()
        {
            var pool = gameplayData.PossibleSongList;
            if (pool == null || pool.Count == 0) return null;

            var pick = pool[UnityEngine.Random.Range(0, pool.Count)];
            if (currentSongList == null) currentSongList = new List<SongData>();
            currentSongList.Add(pick);
            return pick;
        }

        public void SetNextThemeTag(string theme)
        {

        }
        #endregion

        #region Tutorial

        public bool TutorialEnabled
        {
            get => tutorialEnabled;
            set => tutorialEnabled = value;
        }

        public bool HasFiredTutorial(string id) =>
            !string.IsNullOrEmpty(id) && firedTutorialDialogs.Contains(id);

        public void MarkTutorialFired(string id)
        {
            if (string.IsNullOrEmpty(id) || firedTutorialDialogs.Contains(id)) return;
            firedTutorialDialogs.Add(id);
        }

        public void ClearFiredTutorials() => firedTutorialDialogs.Clear();

        public IReadOnlyList<string> FiredTutorialDialogs => firedTutorialDialogs;
        #endregion

        public void ApplyRunConfig(
            GigRunContext.RunConfig config,
            GigSetupRosterSO roster,
            GigFlowSettingsSO flow)
        {
            if (config == null)
            {
                Debug.LogWarning("[PersistentGameplayData] ApplyRunConfig called with null config.");
                return;
            }

            // --- Reset gig state ---
            CurrentSongIndex = 0;

            // [MAP-DEMO-1 / D-MAP-DEMO-1=A] Mid-run launches (linear map, node > 0)
            // keep the deck and SFX unlocks earned on earlier nodes.
            if (!config.preserveRunState)
                ResetSfxUnlocks(); // [S5h / D7] SFX unlocks are run-scoped, like the deck.

            SongModifierCardsList ??= new List<CardDefinition>();
            SongModifierCardsList.Clear();

            // --- Deck ---
            // M4.6-prep batch (2): branch on useMusicianStarters. When ON,
            // assemble from each musician's CardCatalog + optional generic
            // catalogue. When OFF, legacy BandDeckData asset path runs.
            if (config.preserveRunState)
            {
                Debug.Log("[PersistentGameplayData] ApplyRunConfig: preserveRunState=true → " +
                          "deck and SFX unlocks carried over.");
            }
            else if (config.useMusicianStarters)
            {
                var rosterList = new List<MusicianCharacterData>(MusicianList?.Count ?? 0);
                if (MusicianList != null)
                {
                    for (int i = 0; i < MusicianList.Count; i++)
                    {
                        var m = MusicianList[i];
                        if (m == null) continue;
                        var data = m.MusicianCharacterData;
                        if (data == null) continue;
                        rosterList.Add(data);
                    }
                }
                SetBandDeckFromMusicians(rosterList, roster?.GenericStarterCatalog);
            }
            else
            {
                SetBandDeck(config.bandDeck);
            }

            // --- Encounter ---
            CurrentEncounter = config.encounter;

            // Prevent sector-based re-derivation
            CurrentSectorId = 0;
            CurrentEncounterId = 0;
            IsFinalEncounter = false;

            // --- Inspiration ---

            // 1) Initial Gig Inspiration (applied once at gig start)
            int fallbackInitialGigInspiration =
                flow != null
                    ? flow.DefaultInitialGigInspiration
                    : InitialGigInspiration;

            InitialGigInspiration =
                config.overrideInitialGigInspiration
                    ? Mathf.Max(0, config.initialGigInspiration)
                    : fallbackInitialGigInspiration;

            // Note: do NOT set CurrentInspiration from TurnStartingInspiration anymore.
            // GigManager.StartGig should do: CurrentInspiration = InitialGigInspiration;

            // 2) Turn Starting Inspiration (only used when KeepInspirationBetweenTurns == false)
            int fallbackTurnStartingInspiration =
                flow != null
                    ? flow.DefaultStartingInspiration
                    : TurnStartingInspiration;

            // TODO: Remove this field completely, replaced by InspirationPerLoop
            TurnStartingInspiration = fallbackTurnStartingInspiration;

            // 3) Inspiration Per Loop
            int fallbackInspirationPerLoop =
                flow != null
                    ? flow.DefaultInspirationPerLoop
                    : InspirationPerLoop;

            InspirationPerLoop =
                config.overrideInspirationPerLoop
                    ? Mathf.Max(0, config.inspirationPerLoop)
                    : fallbackInspirationPerLoop;

            // --- Policies ---
            DiscardHandBetweenTurns =
                config.overrideDiscardHandBetweenTurns
                    ? config.discardHandBetweenTurns
                    : (flow != null
                        ? flow.DefaultDiscardHandBetweenTurns
                        : DiscardHandBetweenTurns);

            KeepInspirationBetweenTurns =
                config.overrideKeepInspirationBetweenTurns
                    ? config.keepInspirationBetweenTurns
                    : (flow != null
                        ? flow.DefaultKeepInspirationBetweenTurns
                        : KeepInspirationBetweenTurns);

            Debug.Log(
                $"[PersistentGameplayData] ApplyRunConfig -> " +
                $"Deck={config.deckLabel ?? config.bandDeck?.name ?? "<unset>"}, " +
                $"Encounter={config.encounter?.GetLabel()}, " +
                $"StartInspiration={TurnStartingInspiration}, " +
                $"DiscardBetweenTurns={DiscardHandBetweenTurns}, " +
                $"KeepInspiration={KeepInspirationBetweenTurns}"
            );
        }

    }

    [Serializable]
    public class MusicianHealthData
    {
        [SerializeField] private string characterId;
        [SerializeField] private int maxStress;
        [SerializeField] private int currentStress;

        public int MaxStress
        {
            get => maxStress;
            set => maxStress = value;
        }

        public int CurrentStress
        {
            get => currentStress;
            set => currentStress = value;
        }

        public string CharacterId
        {
            get => characterId;
            set => characterId = value;
        }
    }

    [Serializable]
    public class MusicianGameplayData
    {
        [SerializeField] private string characterId;

        // Default
        [SerializeField] private MelodicLeadingConfig currentMelodicLeading;
        [SerializeField] private HarmonicLeadingConfig currentHarmonicLeading;
        // Progression
        [SerializeField] private List<MelodicLeadingConfig> unlockedMelodicLeadings;
        [SerializeField] private List<HarmonicLeadingConfig> unlockedHarmonicLeadings;

        public string CharacterId
        {
            get => characterId;
            set => characterId = value;
        }

        public MelodicLeadingConfig CurrentMelodicLeading
        {
            get => currentMelodicLeading;
            set => currentMelodicLeading = value;
        }

        public List<MelodicLeadingConfig> UnlockedMelodicLeadings
        {
            get => unlockedMelodicLeadings;
            set => unlockedMelodicLeadings = value;
        }

        public HarmonicLeadingConfig CurrentHarmonicLeading
        {
            get => currentHarmonicLeading;
            set => currentHarmonicLeading = value;
        }

        public List<HarmonicLeadingConfig> UnlockedHarmonicLeadings
        {
            get => unlockedHarmonicLeadings;
            set => unlockedHarmonicLeadings = value;
        }
    }
}