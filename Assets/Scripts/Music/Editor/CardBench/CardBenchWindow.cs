// [MGP-BENCH-1] Card bench: hear card combinations without playing a gig.
//
// Two columns (A/B). Each holds a seed, a lineup and an ordered list of
// cards with who plays each one. Render runs the gig's own chain, outside
// Play:  cards → CardBenchModel (mirror of the composition UI's model
// mutation) → SongConfigBuilder.FromModel (the gig's builder) →
// MidiMusicManager.RenderSinglePart (the gig's render, on an offline
// instance wired from the Core prefabs) → PlayRaw's metronome transform.
// The bytes are what the gig plays on the first loop of part A with the same
// seed and the same plays; "Comparar con volcado" checks it against a
// DevDumpMidi file.
//
// Plays MIDI in the editor with Maestro's MidiEditorLib (MidiFileEditorPlayer).
//
// [VOZ-3 / D4 = B] «▶ con voz»: Zig's melody stem is sung offline by the gig's own path
// (SingerVoice.PrepareV8 + VoiceRenderer, D-VOZ-6 = A) and played as an AudioClip that starts
// with Maestro (its melody channel removed, as the Director mutes it in the gig). Approximate
// sync (one editor frame). «.wav» saves the voice alone. The voice is the gig's choice (the
// melody card's palette, else Zig's profile on the prefab) unless «Voz» picks a profile.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ALWTTT.Cards;
using ALWTTT.Data;
using ALWTTT.Managers;
using ALWTTT.Musicians;
using ALWTTT.Tooltips;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using MidiGenPlay.Services;
using MidiPlayerTK;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.Music.EditorTools
{
    public partial class CardBenchWindow : EditorWindow   // + CardBenchBattery.cs (test battery)
    {
        private const string Tag = "<color=#7fd7ff>[CardBench]</color>";
        private const string PrefsKey = "ALWTTT.CardBench.State.v1";
        private const string MusicManagerPrefab = "Assets/Prefabs/Core/MidiMusicManager.prefab";
        private const string GigManagerPrefab = "Assets/Prefabs/Core/GigManager.prefab";
        private const string TooltipManagerPrefab = "Assets/Prefabs/UI/TooltipManager.prefab";

        // ── Persisted state (JSON in EditorPrefs; asset refs by GUID) ─────────
        [Serializable]
        private class Slot
        {
            public string cardGuid; public string musicianId = "";
            // [PATRON-BPM-1, Claudio 2026-11-17] Drum pattern forced for this card's
            // rhythm track (RenderSinglePart patternOverrides). "" = the palette draws.
            public string forcedPatternGuid = "";
            // [MGP-COMP-ACCENT-2, Claudio 2026-11-20] Per-slot overrides of the
            // card's bundle for this render (A on, B off, compare). -1 = the card.
            public int accentMode = -1;          // BasslineCardConfigSO.AccentFollowMode
            public int chordExpression = -1;     // ChordExpressionType (chord cards)
            public string forcedProgressionGuid = "";   // chord cards: progression forced
            // [Claudio 2026-11-20] Arpeggio Rate (only with an arpeggio figure) and
            // the rest of the accent block, folded; accentCustom = use accentBlock.
            public int arpeggioRate = -1;        // ArpeggioRate
            public int bassTone = -1;            // BassArpeggioToneMode (bass cards)
            // [MUSICA-1b, MGP-ARTIC-SCHED-1] Bar-plan schedule of the Random figure
            // (chord cards). -1 / 0 = the card's value.
            public int articSchedule = -1;       // ArticulationSchedule
            public int articPhraseBars;          // HoldThenTurn N (≥ 2)
            public int articAlternateEvery;      // AlternateBars block (≥ 1)
            // [MUSICA-1b, MGP-BASS-PHRASE-SLAP-1] Phrases fields (bass cards,
            // recipe only: pstyle / ptech / psnare / pdead / pseed). -1 = the card.
            public int phraseStyle = -1;         // PhraseStyle
            public int phraseTechnique = -1;     // PhraseTechnique
            public int phraseSnare = -1;         // 0 / 1
            public int phraseDead = -1;          // PhraseDeadNotes
            public int phraseSeed = -1;          // ≥ 0
            // [MUSICA-1b, MGP-BASS-PALETTE-1] force one palette variant (recipe
            // «variant=RootFive»: label or config name, spaces ignored). "" = the draw.
            public string paletteVariant = "";
            // [MUSICA-1c] recipe «inst=Acoustic Bass»: the track's instrument for this
            // render (MIDIInstrumentSO asset name, spaces ignored). "" = the card's.
            public string forcedInstrument = "";
            // [WH-1a, MidiGenPlay line planner] chord cards: the line planner for this
            // render, on a copy of the card's VoiceLeadingConfig (recipe «lines=on»).
            // -1 = the card; 0 off; 1 on; 2 on + anchor on top; 3 on + doubled anchor;
            // 4 on, no seconds; 5 on + root kept.
            public int lineMode = -1;
            // [WH-1b, MidiGenPlay harmonic rhythm] chord cards: the harmonic-rhythm
            // block for this render (recipe «push=8 restrike=on breath=16 pushdens=0.5»).
            // -1 = the card. hrPush / hrBreath: HarmonicRhythmSettings enum values.
            public int hrPush = -1;              // Anticipation: 0 Off, 1 Eighth, 2 Sixteenth
            public int hrRestrike = -1;          // 0 / 1
            public int hrBreath = -1;            // Breath: 0 Off, 1 Sixteenth, 2 Eighth
            public float hrDensity = -1f;        // 0..1
            // bass cards: followHarmonicRhythm (recipe «hrfollow=on|off»). -1 = the card.
            public int hrFollow = -1;
            // [V7x, MGP-BASS-ANSWER-1] bass cards: the "answer the voice" block for this render
            // (recipe «ans.phrase=Walk ans.fills=Pedal»), validated "field=value" tokens
            // (BassAnswerSettings). "" = the card.
            public string bassAns = "";
            // [WH-1d] chord cards: the plan's lead-in (recipe «lead=off|a|b|c leadevery=1|2»).
            public int hrLead = -1;              // Lead: 0 Off, 1 OnBeat (a), 2 BeatBefore (b), 3 Sixteenth (c)
            public int hrLeadEvery = -1;         // LeadEvery: 0 every change, 1 every other
            // [WH-1d] drum cards: how the drums mark the plan (recipe line «drums …»). -1 = the card.
            public int drKick = -1;              // Kick: 0 off, 1 move, 2 add
            public int drCrash = -1;             // Crash: 0 off, 1 all, 2 alt, 3 phrase
            public int drHat = -1;               // HatOnOne: 0 keep, 1 mute
            public int drSnare = -1;             // 0 / 1
            public int drOpenHat = -1;           // 0 / 1
            public int drSetup = -1;             // 0 / 1
            public int drLeadIn = -1;            // 0 / 1
            public int drFills = -1;             // fillEveryNMeasures for this render (recipe «fills=4»; 0 = none)
            // [MEL-FIG-BENCH] melody cards: figure overrides for this render (recipe line
            // «melody fig.density=0.45 fig.figure=ZigZag figseed=3 figvary=0 figbase=defaults»),
            // applied to a copy of the card's MelodyCardConfigSO. Every melody line replaces them.
            public string melFig = "";           // validated "field=value" tokens (MelodyFigurePlanner.Settings), space-separated
            public bool melFigDefaults;          // figbase=defaults: start from new Settings() instead of the card's
            public bool melFigSeedSet;           // figseed= given
            public int melFigSeed;               // figureSeed
            public int melFigVary = -1;          // figureVaryPerSong: -1 = the card; 0 / 1
            // [V7, MGP-MEL-LISTEN-1] melody listens to the band: «listen=on lis.bandHits=Double
            // lis.pushWithBand=PushLeadBreath», validated "field=value" tokens (MelodyListenSettings).
            public string melLis = "";
            public bool showAccentBlock;
            public bool accentCustom;
            public AccentFollowSettings accentBlock;
        }
        // [WH-1a] Slot.lineMode + 1 → popup label and recipe token (lines=…).
        // «on» = defaults (no seconds since 2026-11-27); «seconds» allows them; «low» plans an octave lower.
        // [WH-1b] recipe tokens: push=off|8|16 (Anticipation order), breath=off|16|8 (Breath order).
        private static readonly string[] PushTokens = { "off", "8", "16", "swing" };   // [WH-1d] swing = SwingEighth
        // [WH-1d] lead=off|a|b|c (Lead order) · leadevery=1|2 · drums kick= crash= hat=
        private static readonly string[] LeadTokens = { "off", "a", "b", "c" };
        private static readonly string[] LeadEveryTokens = { "1", "2" };
        private static readonly string[] KickTokens = { "off", "move", "add" };
        private static readonly string[] CrashTokens = { "off", "all", "alt", "phrase" };
        private static readonly string[] HatTokens = { "keep", "mute" };
        private static readonly string[] BreathTokens = { "off", "16", "8" };
        private static readonly string[] OnOff = { "off", "on" };
        private static readonly string[] LineNames = { "(card)", "off", "on", "top", "double", "seconds", "root", "low" };

        [Serializable]
        private class Column
        {
            public string label;
            public int seed = 12345;
            public List<string> lineup = new();      // musician CharacterIds
            public List<Slot> slots = new();
            public string deckJson = "";
            // [BATERIA-SOLO-1] Render the rhythm tracks as a drum solo (A/B sheet).
            public bool drumSolo;
            public int drumSoloShape = -1;    // -1 by seed, 0 groove+fills, 1 chained, 2 trading
            public int drumSoloVariant = -1;  // -1 = by seed
            public int drumSoloHalfTimeAboveBpm = 150; // [D-SOLO-BPM] 0 = never
            public int bpm;                   // 0 = el que da la semilla (como el gig)
            // [MGP-BAND-CONNECTION-1] the part's connection level for this render
            // (BandConnection: 0 = the cards rule; 1..4 = levels 0..3). Recipe «bench conn=cards|0|1|2|3».
            public int connection;
        }
        private static readonly string[] ConnectionLabels =
        {
            "By cards", "0 · Independent", "1 · Listening", "2 · Conversation (own phrases)", "3 · Conversation (echo)",
        };
        [Serializable]
        private class State
        {
            public Column a = new() { label = "A" };
            public Column b = new() { label = "B" };
            public bool metronome;
            public string configGuid, paletteGuid, mixGuid, glossaryGuid;
            public bool followSeed = true;            // B uses A's seed
            public bool showDrumLanes = true;         // [Claudio 2026-11-20] tabla de batería plegable
            // [Claudio 2026-11-28] open card-row categories («Backing/hr» …), shared by A and B.
            public List<string> openGroups = new();
        }

        private State _s;

        // ── Render results (not persisted) ───────────────────────────────────
        private class Result
        {
            public byte[] bytes;
            public float seconds;
            public int bpm;
            public string ts, key, harmony, hash;
            public List<(string mus, string role, string card, string bundle, string inst, string why, string listen, string recipe)> tracks = new();
            public Dictionary<string, List<string>> drumLanes = new();   // [Claudio] mus → one line per drum
            public List<string> notes = new();
            public List<string> info = new();   // [BATERIA-SOLO-1] notes that are not warnings
            public string error;
            // [VOZ-3] what «▶ con voz» needs
            public Dictionary<MusicianTrackKey, byte[]> stems;
            public MidiGenPlay.MusicTheory.MusicTheory.TimeSignature timeSig;
            public int seed;
            public ALWTTT.Music.Voice.VoiceStylePaletteSO singerPalette;
            public AudioClip voiceClip;
            public float[] voiceSamples;
            public ALWTTT.Music.Voice.VoiceProfileSO voiceProfile;
            public string voiceInfo;
            public int melodyChannel = -1;
        }
        private Result _ra, _rb;

        // ── Resolved assets ─────────────────────────────────────────────────
        private MidiGenPlayConfig _config;
        private ChordProgressionPaletteSO _palette;
        private MixGainProfileSO _mix;
        private ConceptGlossarySO _glossary;
        private List<MusicianCharacterData> _musicians = new();

        // ── Playback ────────────────────────────────────────────────────────
        private MidiEditorLib _lib;
        private char _playing;   // 'A', 'B' or '\0'
        private double _pendingSeekMs;   // applied once Maestro has loaded the bytes
        private double _playStartedAt;
        private Vector2 _scroll;

        // ── [VOZ-3] Voice ───────────────────────────────────────────────────
        private const string SingerPrefab = "Assets/Prefabs/Core/Zig_SingerVoice.prefab";
        private static ALWTTT.Music.Voice.VoiceProfileSO _voiceOverride;   // null = the gig's choice
        private bool _withVoice;
        private bool _voicePending;
        private GameObject _voiceGo;
        private AudioSource _voiceSrc;
        private string _singerId;
        private ALWTTT.Music.Voice.VoiceProfileSO _singerProfile;

        /// <summary>[VOZ-3] Opens the bench with this profile as the voice of «▶ con voz» (importer).</summary>
        public static void OpenWithVoice(ALWTTT.Music.Voice.VoiceProfileSO profile)
        {
            _voiceOverride = profile;
            var w = GetWindow<CardBenchWindow>("Card Bench");
            if (w._ra != null) { w._ra.voiceClip = null; w._ra.voiceSamples = null; }
            if (w._rb != null) { w._rb.voiceClip = null; w._rb.voiceSamples = null; }
            w.Repaint();
        }

        [MenuItem("ALWTTT/Card Bench")]
        public static void Open() => GetWindow<CardBenchWindow>("Card Bench");

        private void OnEnable()
        {
            LoadState();
            ResolveAssets();
            BatteryOnEnable();
        }

        private void OnDisable()
        {
            SaveState();
            StopPlayback();
            if (_lib != null) { _lib.DestroyMidiObject(); _lib = null; }
            if (_voiceGo != null) { DestroyImmediate(_voiceGo); _voiceGo = null; _voiceSrc = null; }
        }

        private void Update()
        {
            // Maestro's own editor windows re-kick the AudioSource: it can stop by itself.
            if (_playing != '\0' && _lib?.MidiPlayer != null)
            {
                _lib.PlayAudioSource();
                if (_pendingSeekMs > 0 && _lib.MidiPlayer.MPTK_IsPlaying)
                {
                    _lib.MidiPlayer.MPTK_Position = _pendingSeekMs;
                    _pendingSeekMs = 0;
                }
                else if (_voicePending && _lib.MidiPlayer.MPTK_IsPlaying)
                {
                    // [VOZ-3] start the voice where Maestro is now (approximate sync)
                    _voicePending = false;
                    var vr = _playing == 'A' ? _ra : _rb;
                    if (vr?.voiceClip != null && _voiceSrc != null)
                    {
                        _voiceSrc.clip = vr.voiceClip;
                        _voiceSrc.time = Mathf.Clamp((float)(_lib.MidiPlayer.MPTK_Position / 1000.0), 0f, vr.voiceClip.length - 0.01f);
                        _voiceSrc.Play();
                    }
                }
                else if (_pendingSeekMs <= 0 && !_lib.MidiPlayer.MPTK_IsPlaying
                         && EditorApplication.timeSinceStartup - _playStartedAt > 1.0)
                { _playing = '\0'; Repaint(); }
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // GUI
        // ════════════════════════════════════════════════════════════════════
        private void OnGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("The bench works outside Play mode. Exit Play to use it.",
                    MessageType.Info);
                return;
            }

            BatteryKeys();
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUI.BeginChangeCheck();

            DrawBattery();
            EditorGUILayout.Space(4);
            DrawShared();
            EditorGUILayout.Space(6);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(position.width / 2 - 8)))
                    DrawColumn(_s.a, ref _ra, _rb, 'A');
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(position.width / 2 - 8)))
                    DrawColumn(_s.b, ref _rb, _ra, 'B');
            }

            if (EditorGUI.EndChangeCheck()) SaveState();
            EditorGUILayout.EndScrollView();
        }

        private void DrawShared()
        {
            EditorGUILayout.LabelField("Card Bench", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Renders part A through the gig's own chain (model → SongConfigBuilder → " +
                "RenderSinglePart) without entering Play. Same cards, same order, same " +
                "musicians and same seed = the bytes of the gig's first loop.", MessageType.None);

            _config = (MidiGenPlayConfig)EditorGUILayout.ObjectField("MGP Config", _config, typeof(MidiGenPlayConfig), false);
            _palette = (ChordProgressionPaletteSO)EditorGUILayout.ObjectField(
                new GUIContent("Default palette", "MidiMusicManager's: harmony for parts without Backing."),
                _palette, typeof(ChordProgressionPaletteSO), false);
            _mix = (MixGainProfileSO)EditorGUILayout.ObjectField(
                new GUIContent("Mix (BAL-1)", "GigManager's: gains baked into the bytes."),
                _mix, typeof(MixGainProfileSO), false);
            _glossary = (ConceptGlossarySO)EditorGUILayout.ObjectField(
                new GUIContent("Glossary", "Game language: the part name goes into the bytes."),
                _glossary, typeof(ConceptGlossarySO), false);
            _s.metronome = EditorGUILayout.Toggle("Metronome", _s.metronome);
            _s.followSeed = EditorGUILayout.Toggle(
                new GUIContent("B uses A's seed", "To compare only the cards."), _s.followSeed);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Game values"))
                    ResolveAssets(fromPrefabs: true);
                if (GUILayout.Button("Copy A → B")) { _s.b = Clone(_s.a, "B"); _rb = null; }
                if (GUILayout.Button("Copy B → A")) { _s.a = Clone(_s.b, "A"); _ra = null; }
                if (GUILayout.Button("Render both"))
                    RenderBoth();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = _ra?.bytes != null && _rb?.bytes != null;
                if (GUILayout.Button(new GUIContent("⇄ Toggle A/B",
                        "Switches to the other column at the same point in the song.")))
                    Toggle();
                GUI.enabled = true;
                if (GUILayout.Button("■ Stop")) StopPlayback();
                if (GUILayout.Button(new GUIContent("Clear both", "Cards, deck, solo and result of A and B; " +
                        "seeds and lineups stay.")))
                {
                    StopPlayback();
                    ClearColumn(_s.a); ClearColumn(_s.b);
                    _ra = null; _rb = null;
                    GUI.changed = true;
                }
            }

            // [VOZ-3] Voice for «▶ con voz»
            var prevVoice = _voiceOverride;
            _voiceOverride = (ALWTTT.Music.Voice.VoiceProfileSO)EditorGUILayout.ObjectField(
                new GUIContent("Voice (▶ with voice)", "Empty = the gig's: the melody card's palette if it has one, else Zig's profile on the prefab."),
                _voiceOverride, typeof(ALWTTT.Music.Voice.VoiceProfileSO), false);
            if (_voiceOverride != prevVoice)
            {
                if (_ra != null) { _ra.voiceClip = null; _ra.voiceSamples = null; }
                if (_rb != null) { _rb.voiceClip = null; _rb.voiceSamples = null; }
            }

            if (_ra?.hash != null && _rb?.hash != null)
            {
                bool same = _ra.hash == _rb.hash;
                EditorGUILayout.HelpBox(same
                        ? "A and B give exactly the same bytes."
                        : "A and B sound different. What changes is in yellow in the columns.",
                    same ? MessageType.Info : MessageType.None);
            }
        }

        private int SeedOf(Column c) => (c == _s.b && _s.followSeed) ? _s.a.seed : c.seed;

        private void DrawColumn(Column c, ref Result r, Result other, char id)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"Column {id}", EditorStyles.boldLabel);
                // [BATERIA-SOLO-1, pedido de Claudio] Limpiar: cartas, mazo, solo y resultado.
                if (GUILayout.Button(new GUIContent("Clear", "Removes the cards, the JSON deck, the drum solo " +
                        "and the result. Seed and lineup stay."), GUILayout.Width(70)))
                {
                    if (_playing == id) StopPlayback();
                    ClearColumn(c);
                    r = null;
                    GUI.changed = true;
                }
            }

            using (new EditorGUI.DisabledScope(c == _s.b && _s.followSeed))
                c.seed = EditorGUILayout.IntField("Seed", SeedOf(c));
            // [Claudio, 2026-11-17] BPM forzado (RenderSinglePart bpmOverride). 0 = el del gig.
            c.bpm = Mathf.Clamp(EditorGUILayout.IntField(new GUIContent("BPM (0 = seed)",
                "0: the tempo the seed draws, as in the gig. Any other value forces it " +
                "(then the bytes no longer match the gig dump)."), c.bpm), 0, 300);
            // [MGP-BAND-CONNECTION-1] how much the voice and the bass interact, over the cards.
            c.connection = EditorGUILayout.Popup(new GUIContent("Connection",
                "How much the voice and the bass interact in this render. By cards = each card's own " +
                "blocks. Any level overrides the melody card's «Listen to the band» mode and turns, and " +
                "the bass card's «Answer the voice» mode and echo; every other field stays the card's."),
                Mathf.Clamp(c.connection, 0, ConnectionLabels.Length - 1), ConnectionLabels);

            // [BATERIA-SOLO-1] ▶ Solo: the rhythm tracks play as a drum solo.
            c.drumSolo = EditorGUILayout.ToggleLeft(
                new GUIContent("Drum solo", "The rhythm tracks play as C2's Finisher solo " +
                    "(chained fills and cadence). The band doesn't duck here: the gig does that."), c.drumSolo);
            if (c.drumSolo)
            {
                c.drumSoloShape = GUILayout.Toolbar(c.drumSoloShape + 1, new[] { "Seed", "Groove + fills", "Chained", "Trading" }) - 1;
                c.drumSoloVariant = GUILayout.Toolbar(c.drumSoloVariant + 1,
                    new[] { "Seed", "Toms 3", "Cascade", "Rudim.", "Ritual", "Machine" }) - 1;
                c.drumSoloHalfTimeAboveBpm = Mathf.Clamp(EditorGUILayout.IntField(new GUIContent(
                    "Half time above (BPM)", "Above this tempo the solo plays at half resolution " +
                    "(16ths → 8ths, sextuplets → triplets). 0 = never."), c.drumSoloHalfTimeAboveBpm), 0, 300);
            }

            // Lineup
            EditorGUILayout.LabelField("Lineup", EditorStyles.miniBoldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (var m in _musicians)
                {
                    bool on = c.lineup.Contains(m.CharacterId);
                    bool now = GUILayout.Toggle(on, m.CharacterName, "Button");
                    if (now != on)
                    {
                        if (now) c.lineup.Add(m.CharacterId);
                        else c.lineup.Remove(m.CharacterId);
                    }
                }
            }

            // Cards
            EditorGUILayout.LabelField("Cards, in play order", EditorStyles.miniBoldLabel);
            var lineup = _musicians.Where(m => c.lineup.Contains(m.CharacterId)).ToList();
            var options = new[] { "(auto)" }.Concat(lineup.Select(m => m.CharacterName)).ToArray();
            for (int i = 0; i < c.slots.Count; i++)
            {
                var slot = c.slots[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    int sel = Mathf.Max(0, lineup.FindIndex(m => m.CharacterId == slot.musicianId) + 1);
                    int newSel = EditorGUILayout.Popup(sel, options, GUILayout.Width(90));
                    slot.musicianId = newSel == 0 ? "" : lineup[newSel - 1].CharacterId;

                    // [MGP-BENCH-1] With a musician chosen: a labelled popup of the
                    // cards that musician can play. "(auto)": any card asset.
                    var card = LoadCard(slot.cardGuid);
                    var who = newSel == 0 ? null : lineup[newSel - 1];
                    if (who != null)
                    {
                        var pool = PoolFor(who);
                        var list = card != null && !pool.Contains(card)
                            ? new List<CardDefinition>(pool) { card } : pool;
                        var labels = new[] { "(pick a card)" }
                            .Concat(list.Select(cd => CardMenuPath(cd, !pool.Contains(cd)))).ToArray();
                        int ci = card == null ? 0 : list.IndexOf(card) + 1;
                        int nci = EditorGUILayout.Popup(ci, labels);
                        if (nci != ci) slot.cardGuid = nci == 0 ? "" : GuidOf(list[nci - 1]);
                        var picked = (CardDefinition)EditorGUILayout.ObjectField(
                            LoadCard(slot.cardGuid), typeof(CardDefinition), false, GUILayout.Width(24));
                        if (picked != LoadCard(slot.cardGuid)) slot.cardGuid = GuidOf(picked);
                    }
                    else
                    {
                        var newCard = (CardDefinition)EditorGUILayout.ObjectField(card, typeof(CardDefinition), false);
                        if (newCard != card) slot.cardGuid = GuidOf(newCard);
                    }

                    if (GUILayout.Button("↑", GUILayout.Width(22)) && i > 0)
                    { (c.slots[i - 1], c.slots[i]) = (c.slots[i], c.slots[i - 1]); GUIUtility.ExitGUI(); }
                    if (GUILayout.Button("✕", GUILayout.Width(22)))
                    { c.slots.RemoveAt(i); GUIUtility.ExitGUI(); }
                }
                DrawPatternRow(c, slot);
                DrawDrumMarkRows(c, i, slot);   // [WH-1d]
                DrawMelodyFigRow(slot);         // [MEL-FIG-BENCH]
                DrawFollowerRows(c, i, slot);   // [MGP-COMP-ACCENT-2]
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("+ Card")) c.slots.Add(new Slot());
                if (GUILayout.Button(new GUIContent("🎲 Random cards",
                        "One random composition card per lineup musician, no role repeated.")))
                    RandomizeCards(c, lineup);
                using (new EditorGUI.DisabledScope(c == _s.b && _s.followSeed))
                    if (GUILayout.Button(new GUIContent("🎲 Seed", "New random seed."), GUILayout.Width(80)))
                        c.seed = UnityEngine.Random.Range(1, 1_000_000);
            }

            // Fixed deck JSON (DEV-HAND-1 format)
            EditorGUILayout.LabelField("JSON deck (DEV-HAND-1 format)", EditorStyles.miniBoldLabel);
            c.deckJson = EditorGUILayout.TextArea(c.deckJson ?? "", GUILayout.MinHeight(34));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Load deck")) LoadDeck(c);
                if (GUILayout.Button("GigDevSettings deck")) LoadDeckFromDevSettings(c);
            }
            // [Claudio 2026-11-20] Receta de prueba desde el portapapeles (líneas bench / chords / bass).
            if (GUILayout.Button(new GUIContent("📥 Paste recipe",
                    "Applies the clipboard recipe to this column: forced BPM, pattern and progression, " +
                    "and the chord and bass cards' overrides (Accent Follow, Chord Expression, Arpeggio Rate, schedule, lines, harmonic rhythm…) " +
                    "(this render only; the cards are not touched).")))
                PasteRecipe(c, GUIUtility.systemCopyBuffer);
            if (_pasteMsgs.TryGetValue(c.label, out var pm))
                EditorGUILayout.HelpBox(pm, pm.Contains("⚠") ? MessageType.Warning : MessageType.Info);

            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Render", GUILayout.Height(24)))
                    r = Render(c, SeedOf(c));
                GUI.enabled = r?.bytes != null;
                if (GUILayout.Button("▶", GUILayout.Width(36), GUILayout.Height(24)))
                { _withVoice = false; Play(id, 0); }
                if (GUILayout.Button(new GUIContent("▶ with voice", "Zig sings the melody with the v8 singer (offline render)."), GUILayout.Width(80), GUILayout.Height(24)))
                { _withVoice = true; Play(id, 0); }
                if (GUILayout.Button(new GUIContent(".wav", "The voice alone, rendered offline."), GUILayout.Width(44), GUILayout.Height(24)))
                    ExportVoiceWav(r, id);
                if (GUILayout.Button("Export .mid", GUILayout.Height(24)))
                    Export(r, id, SeedOf(c));
                GUI.enabled = true;
            }
            GUI.enabled = r?.bytes != null;
            if (GUILayout.Button("Compare with gig dump…")) CompareWithDump(r);
            GUI.enabled = true;

            DrawResult(r, other);
        }

        private void DrawResult(Result r, Result other)
        {
            if (r == null) return;
            if (r.error != null) { EditorGUILayout.HelpBox(r.error, MessageType.Error); return; }

            var warn = new GUIStyle(EditorStyles.label) { normal = { textColor = new Color(1f, .8f, .2f) } };
            GUIStyle St(bool differs) => differs ? warn : EditorStyles.label;
            bool cmp = other?.bytes != null;

            EditorGUILayout.LabelField($"{r.bpm} BPM · {r.ts} · {r.seconds:0.0} s",
                St(cmp && (other.bpm != r.bpm || other.ts != r.ts)));
            EditorGUILayout.LabelField($"Key: {r.key}", St(cmp && other.key != r.key));
            EditorGUILayout.LabelField($"Harmony: {(r.harmony == "None" ? "none (nobody plays chords or bass)" : r.harmony)}", St(cmp && other.harmony != r.harmony));
            EditorGUILayout.LabelField($"Hash: {r.hash}", EditorStyles.miniLabel);
            if (r.voiceInfo != null) EditorGUILayout.LabelField($"Voice: {r.voiceInfo}", EditorStyles.wordWrappedMiniLabel);

            foreach (var t in r.tracks)
            {
                bool differs = cmp && !other.tracks.Contains(t);
                EditorGUILayout.LabelField($"{t.role} · {t.mus}", St(differs), GUILayout.Height(16));
                EditorGUILayout.LabelField($"    {t.card}  [{t.bundle}]  → {t.inst}",
                    differs ? warn : EditorStyles.miniLabel);
                // [Claudio, 2026-11-17] Por qué suena así: lo que el compositor eligió.
                if (!string.IsNullOrEmpty(t.why))
                    EditorGUILayout.LabelField($"    ↳ {t.why}",
                        differs ? warn : EditorStyles.wordWrappedMiniLabel);
                // [MGP-COMP-ACCENT-2 / D12] Lo que la escucha de acentos hizo, con 📋 para apuntarlo.
                if (!string.IsNullOrEmpty(t.listen))
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField($"    ↳ {t.listen}",
                            differs ? warn : EditorStyles.wordWrappedMiniLabel);
                        if (!string.IsNullOrEmpty(t.recipe) &&
                            GUILayout.Button(new GUIContent("📋", "Copies the accent-follow recipe:\n" + t.recipe),
                                GUILayout.Width(26)))
                        {
                            GUIUtility.systemCopyBuffer = t.recipe;
                            Debug.Log($"{Tag} recipe copied: {t.recipe}");
                        }
                    }
                // [Claudio, 2026-11-17] Each drum of the rhythm stem: hits and velocity.
                if (t.role == nameof(TrackRole.Rhythm) && r.drumLanes.TryGetValue(t.mus, out var lanes) &&
                    (_s.showDrumLanes = EditorGUILayout.Foldout(_s.showDrumLanes,
                        $"drum table ({lanes.Count} lines)", true)))
                    foreach (var l in lanes)
                        EditorGUILayout.LabelField("        " + l, _mono ??= new GUIStyle(EditorStyles.miniLabel) { font = Font.CreateDynamicFontFromOSFont("Consolas", 10) });
            }
            foreach (var n in r.info)
                EditorGUILayout.HelpBox(n, MessageType.Info);
            foreach (var n in r.notes)
                EditorGUILayout.HelpBox(n, MessageType.Warning);
        }

        // ════════════════════════════════════════════════════════════════════
        // Render
        // ════════════════════════════════════════════════════════════════════
        private Result Render(Column c, int seed)
        {
            var res = new Result();
            if (_config == null) ResolveAssets();
            var plays = ResolvePlays(c, res.notes);
            if (plays.Count == 0) { res.error = "No cards to play."; return res; }

            var prevGlossary = GameText.Glossary;
            bool prevLog = SongConfigBuilder.LogEnabled;
            GameObject go = null;
            var clones = new List<UnityEngine.Object>();   // [MGP-COMP-ACCENT-2] bundle copies
            try
            {
                if (_glossary != null) GameText.SetEditorFallback(_glossary);
                SongConfigBuilder.LogEnabled = false;

                var model = CardBenchModel.Build(plays, res.notes);
                var part0 = model.parts[0];
                if (part0.tracks.Count == 0)
                { res.error = "Part A has no tracks: nothing to play."; return res; }
                ApplyBundleOverrides(c, plays, part0, clones, res.info);   // [MGP-COMP-ACCENT-2]

                var instruments = new InstrumentRepositoryResources(_config);
                instruments.Refresh();
                var byId = _musicians.ToDictionary(m => m.CharacterId);
                MusicianCharacterData Mus(string id) => byId.TryGetValue(id, out var m) ? m : null;

                var cfg = SongConfigBuilder.FromModel(
                    model, instruments,
                    resolvePermittedMelodic: (id, role) =>
                        InstrumentRules.GetPermittedMelodic(Mus(id), role, instruments),
                    resolvePermittedPercussion: id =>
                        InstrumentRules.GetPermittedPercussion(Mus(id), instruments),
                    // A fresh run seeds each musician's gameplay data with the
                    // profile's default melodic leading and no harmonic one
                    // (PersistentGameplayData.SetMusicianGameplayData).
                    resolveLeading: id => (Mus(id)?.Profile?.defaultMelodicLeading, null),
                    resolvePinned: null,   // first loop: nothing pinned yet
                    log: null,
                    rng: new System.Random(seed),
                    songSeed: seed);
                if (cfg == null) { res.error = "SongConfigBuilder returned no config."; return res; }
                // [MGP-BAND-CONNECTION-1] the column's connection level (0 = the cards rule).
                if (c.connection > 0)
                {
                    cfg.Parts[0].Connection = (BandConnection)c.connection;
                    res.info.Add($"connection: {ConnectionLabels[Mathf.Clamp(c.connection, 0, ConnectionLabels.Length - 1)]}");
                    Debug.Log($"{Tag} {c.label}: connection={(BandConnection)c.connection}");
                }

                go = new GameObject("CardBench_OfflineRender") { hideFlags = HideFlags.HideAndDontSave };
                var mm = go.AddComponent<MidiMusicManager>();
                mm.InitForOfflineRender(_config, _palette, _mix != null ? _mix.BuildGainMap() : null);

                // [BATERIA-SOLO-1] Same request the gig makes, on every rhythm track.
                if (c.drumSolo)
                    foreach (var t in cfg.Parts[0].Tracks)
                        if (t != null && t.Role == TrackRole.Rhythm)
                        {
                            t.Parameters ??= new TrackParameters();
                            t.Parameters.DrumSolo = new DrumSoloRequest
                            {
                                shape = (DrumSoloShape)Mathf.Clamp(c.drumSoloShape, 0, 2),
                                shapeFromSeed = c.drumSoloShape < 0,
                                variant = c.drumSoloVariant,
                                halfTimeAboveBpm = c.drumSoloHalfTimeAboveBpm,
                            };
                            res.info.Add($"Drum solo (rhythm track): {t.Parameters.DrumSolo}");
                        }

                var forcedPatterns = ForcedPatterns(c, plays, res.info); // [PATRON-BPM-1]
                var (merged, stems, seconds, bpm, _) = mm.RenderSinglePart(cfg, 0,
                    bpmOverride: c.bpm > 0 ? c.bpm : (int?)null, seedOverride: seed,
                    patternOverrides: forcedPatterns.Count > 0 ? forcedPatterns : null);
                if (merged == null || merged.Length == 0)
                { res.error = "Render failed: see the console."; return res; }

                res.bytes = MidiMusicManager.ApplyMetronomeVolumeForPlayback(merged, _s.metronome);
                res.seconds = seconds;
                res.bpm = bpm;
                var p = cfg.Parts[0];
                res.ts = p.TimeSignature.ToString();
                res.key = $"{p.RootNote} {p.Tonality}";
                res.harmony = $"{mm.LastSharedProgressionSource} {mm.LastSharedProgressionAssetName ?? ""}".Trim();
                res.hash = Fnv(res.bytes);
                res.stems = stems;                       // [VOZ-3]
                res.timeSig = cfg.Parts[0].TimeSignature;
                res.seed = seed;
                res.singerPalette = SingerPalette(part0);

                foreach (var t in p.Tracks)
                {
                    var entry = part0.tracks.FirstOrDefault(e => e.musicianId == t.MusicianId && e.role == t.Role);
                    var inst = t.PercussionInstrument != null ? t.PercussionInstrument.InstrumentName
                             : t.Instrument != null ? t.Instrument.InstrumentName : "—";
                    if (t.Role == TrackRole.Rhythm && stems != null &&
                        stems.TryGetValue(new MusicianTrackKey(t.MusicianId, t.Role), out var stem))
                        res.drumLanes[Mus(t.MusicianId)?.CharacterName ?? t.MusicianId] =
                            DrumLanes(stem, t.PercussionInstrument);
                    ResolvedTrackChoice choice = null;
                    mm.LastResolvedByTrack?.TryGetValue(new MusicianTrackKey(t.MusicianId, t.Role), out choice);
                    string cardName = entry?.sourceCardDefinition != null ? entry.sourceCardDefinition.DisplayName : "—";
                    res.tracks.Add((Mus(t.MusicianId)?.CharacterName ?? t.MusicianId, t.Role.ToString(),
                        cardName,
                        t.Parameters?.Style != null ? t.Parameters.Style.name : "no bundle", inst,
                        Why(t.Role, choice),
                        ListenLine(choice?.accentFollow),
                        Recipe(choice?.accentFollow, t.Role, t.Parameters?.Style, cardName, seed, c.bpm)));
                    // [PATRON-BPM-1] Avisa si el patrón de batería quedó fuera de su tempo cómodo.
                    if (t.Role == TrackRole.Rhythm && choice != null)
                    {
                        var who = Mus(t.MusicianId)?.CharacterName ?? t.MusicianId;
                        if (choice.tempoFilter.status == TempoFilterStatus.FellBack)
                            res.notes.Add($"{who}: no pattern in palette «{choice.paletteName}» " +
                                          $"fits {choice.tempoFilter.partBpm} BPM; drew from all of them " +
                                          $"({choice.sourceAssetName}, {BpmRange(choice.patternBpmMin, choice.patternBpmMax)}).");
                        else if (choice.patternOutOfRange)
                            res.notes.Add($"{who}: {choice.sourceAssetName} is outside its comfortable tempo " +
                                          $"({BpmRange(choice.patternBpmMin, choice.patternBpmMax)}) at {res.bpm} BPM; " +
                                          "it's a fixed pattern, not filtered.");
                    }
                }

                Debug.Log($"{Tag} {c.label}: seed={seed} {res.bpm} BPM {res.key} {res.ts} " +
                          $"tracks={res.tracks.Count} hash={res.hash}");
            }
            catch (Exception ex)
            {
                res.error = $"{ex.GetType().Name}: {ex.Message}";
                Debug.LogException(ex);
            }
            finally
            {
                GameText.SetEditorFallback(prevGlossary);
                SongConfigBuilder.LogEnabled = prevLog;
                if (go != null) DestroyImmediate(go);
                foreach (var o in clones) if (o != null) DestroyImmediate(o);
            }
            return res;
        }

        /// <summary>Card + target, with the gig's target rules: a fixed-performer
        /// card goes to that musician (must be in the lineup); a card that needs
        /// a target and has none chosen goes to the first musician of the lineup.</summary>
        // ── [PATRON-BPM-1, Claudio 2026-11-17] Second row under a rhythm card ──
        // Shows the card's palette (or fixed pattern) and lets one pattern be
        // forced for this render. Each option shows its comfortable tempo and
        // whether it fits the column's forced BPM.
        private static RhythmCardConfigSO RhythmBundleOf(CardDefinition card)
        {
            var comp = card != null ? card.CompositionPayload : null;
            if (comp == null || comp.PrimaryKind != CardPrimaryKind.Track) return null;
            var desc = comp.TrackAction;
            return desc != null && desc.role == TrackRole.Rhythm
                ? desc.styleBundle as RhythmCardConfigSO : null;
        }

        private static List<(DrumPatternData p, float w)> PatternsOf(RhythmCardConfigSO r)
        {
            var list = new List<(DrumPatternData, float)>();
            if (r.patternOverride != null) list.Add((r.patternOverride, -1f)); // -1 = fixed on the card
            if (r.patternPalette?.entries != null)
                foreach (var e in r.patternPalette.entries)
                    if (e?.pattern != null && !list.Any(x => x.Item1 == e.pattern)) list.Add((e.pattern, e.weight));
            // [Claudio 2026-11-20] Any other pattern of the project, under «otros/» (-2).
            foreach (var p in AllAssets<DrumPatternData>())
                if (!list.Any(x => x.Item1 == p)) list.Add((p, -2f));
            return list;
        }

        // Every asset of a type, by path; cached until the project changes.
        private static readonly Dictionary<Type, List<UnityEngine.Object>> _allAssets = new();
        private static List<T> AllAssets<T>() where T : UnityEngine.Object
        {
            if (!_allAssets.TryGetValue(typeof(T), out var list))
            {
                list = AssetDatabase.FindAssets("t:" + typeof(T).Name)
                    .Select(AssetDatabase.GUIDToAssetPath).OrderBy(x => x)
                    .Select(AssetDatabase.LoadAssetAtPath<T>).Where(x => x != null)
                    .Cast<UnityEngine.Object>().ToList();
                _allAssets[typeof(T)] = list;
            }
            return list.Cast<T>().ToList();
        }

        private void OnProjectChange() => _allAssets.Clear();

        private void DrawPatternRow(Column c, Slot slot)
        {
            var r = RhythmBundleOf(LoadCard(slot.cardGuid));
            if (r == null) { slot.forcedPatternGuid = ""; return; }
            var pats = PatternsOf(r);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(94);
                string src = r.patternOverride != null ? "card's fixed pattern"
                           : r.patternPalette != null ? $"palette «{r.patternPalette.GetDisplayName()}»"
                           : "no palette (procedural)";
                if (r.patternPalette != null)
                {
                    if (GUILayout.Button(new GUIContent(src, "Selects the palette in the Project."),
                            EditorStyles.linkLabel, GUILayout.ExpandWidth(false)))
                        EditorGUIUtility.PingObject(r.patternPalette);
                }
                else EditorGUILayout.LabelField(src, EditorStyles.miniLabel, GUILayout.ExpandWidth(false));

                if (pats.Count == 0) return;
                var labels = new List<string> { c.bpm > 0 ? $"(draw at {c.bpm} BPM)" : "(draw)" };
                foreach (var (p, w) in pats)
                {
                    string range = p.HasBpmRange ? $" · {BpmRange(p.bpmMin, p.bpmMax)}" : "";
                    string fit = c.bpm > 0 && p.HasBpmRange ? (p.FitsBpm(c.bpm) ? " ✓" : " ✗") : "";
                    string weight = w == -1f ? " · fixed" : w < 0 ? "" : w <= 0f ? " · weight 0" : "";
                    labels.Add($"{(w == -2f ? "others/" : "")}{p.name}{range}{fit}{weight}");
                }
                var forced = Load<DrumPatternData>(slot.forcedPatternGuid);
                int sel = forced == null ? 0 : pats.FindIndex(x => x.p == forced) + 1;
                if (forced != null && sel == 0) { slot.forcedPatternGuid = ""; }
                int nsel = EditorGUILayout.Popup(new GUIContent("", "Forces a pattern for this render " +
                    "(✓/✗ = fits the column's BPM or not)."), sel, labels.ToArray());
                if (nsel != sel) slot.forcedPatternGuid = nsel == 0 ? "" : GuidOf(pats[nsel - 1].p);
                using (new EditorGUI.DisabledScope(nsel == 0))
                    if (GUILayout.Button(new GUIContent("◎", "Selects the pattern in the Project."), GUILayout.Width(24)))
                        EditorGUIUtility.PingObject(pats[nsel - 1].p);
            }
        }

        // ── [MGP-COMP-ACCENT-2, Claudio 2026-11-20] Rows under a chord / bass card ──
        // Accent-follow mode, chord expression and a forced progression, per
        // slot, so column A and B can differ only in that. The bundle is
        // copied for the render (never written); "(la carta)" = untouched.
        private static T BundleOf<T>(CardDefinition card, TrackRole role) where T : UnityEngine.Object
        {
            var comp = card != null ? card.CompositionPayload : null;
            if (comp == null || comp.PrimaryKind != CardPrimaryKind.Track) return null;
            var desc = comp.TrackAction;
            return desc != null && desc.role == role ? desc.styleBundle as T : null;
        }

        private static readonly (BasslineCardConfigSO.AccentFollowMode m, string name)[] FollowModes =
        {
            (BasslineCardConfigSO.AccentFollowMode.Off, "Off"),
            (BasslineCardConfigSO.AccentFollowMode.Reinforce, "Reinforce"),
            (BasslineCardConfigSO.AccentFollowMode.Attacks, "Attacks"),
            (BasslineCardConfigSO.AccentFollowMode.AttacksAndGaps, "Attacks And Gaps"),
            (BasslineCardConfigSO.AccentFollowMode.Random, "🎲 Random"),
            (BasslineCardConfigSO.AccentFollowMode.Phrases, "Phrases (bass only)"),
        };

        private static string ModeName(BasslineCardConfigSO.AccentFollowMode m)
        {
            foreach (var f in FollowModes) if (f.m == m) return f.name;
            return m.ToString();
        }

        // [Claudio 2026-11-28] The rows under a chord / bass card, in collapsible categories
        // (Accent Follow, Figure, Lines, Harmonic Rhythm; Progression stays visible). The open
        // state is window-level, keyed by role and category, so A and B open and close together.
        // A header shows what this render overrides ("(card)" = nothing) and turns yellow when
        // the other column's matching card differs in that category. Folded rows still
        // normalize the slot exactly as the drawn rows do, so folding never changes a render.
        private static GUIStyle _groupStyle, _groupDiffStyle;
        private static readonly System.Globalization.CultureInfo InvC = System.Globalization.CultureInfo.InvariantCulture;

        private bool Group(string key, string title, string summary, bool differs)
        {
            _s.openGroups ??= new List<string>();
            if (_groupStyle == null || _groupDiffStyle == null)
            {
                _groupStyle = new GUIStyle(EditorStyles.foldout);
                _groupDiffStyle = new GUIStyle(EditorStyles.foldout);
                var y = new Color(1f, .8f, .2f);
                foreach (var st in new[] { _groupDiffStyle.normal, _groupDiffStyle.onNormal, _groupDiffStyle.hover,
                             _groupDiffStyle.onHover, _groupDiffStyle.focused, _groupDiffStyle.onFocused,
                             _groupDiffStyle.active, _groupDiffStyle.onActive })
                    st.textColor = y;
            }
            bool open = _s.openGroups.Contains(key);
            bool now;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(94);
                now = EditorGUILayout.Foldout(open,
                    new GUIContent(string.IsNullOrEmpty(summary) ? $"{title}  (card)" : $"{title} · {summary}",
                        differs ? "Differs from the other column." : ""),
                    true, differs ? _groupDiffStyle : _groupStyle);
            }
            if (now != open)
            {
                if (now) _s.openGroups.Add(key);
                else _s.openGroups.Remove(key);
            }
            return now;
        }

        // Header summaries: only what the slot overrides, in recipe tokens.
        private static string AccentSummary(Slot s, bool full)
        {
            var p = new List<string>();
            if (s.accentMode >= 0) p.Add("mode=" + (BasslineCardConfigSO.AccentFollowMode)s.accentMode);
            if (s.accentCustom)
                p.Add(full && s.accentBlock != null ? BlockTokens(s.accentBlock, InvC) : "settings changed");
            return string.Join(" ", p);
        }

        private static string FigureSummary(Slot s, bool bass)
        {
            var p = new List<string>();
            if (s.chordExpression >= 0) p.Add("expr=" + (ChordExpressionType)s.chordExpression);
            if (!bass && s.arpeggioRate >= 0) p.Add("rate=" + (ArpeggioRate)s.arpeggioRate);
            if (bass && s.bassTone >= 0) p.Add("tone=" + (BasslineCardConfigSO.BassArpeggioToneMode)s.bassTone);
            if (s.articSchedule >= 0) p.Add("sched=" + (ArticulationSchedule)s.articSchedule);
            if (s.articPhraseBars > 0) p.Add("phrase=" + s.articPhraseBars);
            if (s.articAlternateEvery > 0) p.Add("every=" + s.articAlternateEvery);
            return string.Join(" ", p);
        }

        private static string LinesSummary(Slot s) =>
            s.lineMode >= 0 ? "lines=" + LineNames[Mathf.Clamp(s.lineMode + 1, 0, LineNames.Length - 1)] : "";

        private static string HrSummary(Slot s, bool bass)
        {
            var p = new List<string>();
            if (bass)
            {
                if (s.hrFollow >= 0) p.Add("hrfollow=" + OnOff[Mathf.Clamp(s.hrFollow, 0, 1)]);
                if (!string.IsNullOrEmpty(s.bassAns))
                    p.AddRange(s.bassAns.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(t => "ans." + t));
                return string.Join(" ", p);
            }
            if (s.hrPush >= 0) p.Add("push=" + PushTokens[Mathf.Clamp(s.hrPush, 0, PushTokens.Length - 1)]);
            if (s.hrRestrike >= 0) p.Add("restrike=" + OnOff[Mathf.Clamp(s.hrRestrike, 0, 1)]);
            if (s.hrBreath >= 0) p.Add("breath=" + BreathTokens[Mathf.Clamp(s.hrBreath, 0, BreathTokens.Length - 1)]);
            if (s.hrDensity >= 0f) p.Add("pushdens=" + s.hrDensity.ToString("0.##", InvC));
            if (s.hrLead >= 0) p.Add("lead=" + LeadTokens[Mathf.Clamp(s.hrLead, 0, LeadTokens.Length - 1)]);
            if (s.hrLeadEvery >= 0) p.Add("leadevery=" + LeadEveryTokens[Mathf.Clamp(s.hrLeadEvery, 0, 1)]);
            return string.Join(" ", p);
        }

        // [WH-1d] the drum card's mark overrides, in recipe tokens.
        private static string DrumMarkSummary(Slot s)
        {
            var p = new List<string>();
            if (s.drKick >= 0) p.Add("kick=" + KickTokens[Mathf.Clamp(s.drKick, 0, KickTokens.Length - 1)]);
            if (s.drCrash >= 0) p.Add("crash=" + CrashTokens[Mathf.Clamp(s.drCrash, 0, CrashTokens.Length - 1)]);
            if (s.drHat >= 0) p.Add("hat=" + HatTokens[Mathf.Clamp(s.drHat, 0, 1)]);
            if (s.drSnare >= 0) p.Add("snare=" + OnOff[Mathf.Clamp(s.drSnare, 0, 1)]);
            if (s.drOpenHat >= 0) p.Add("openhat=" + OnOff[Mathf.Clamp(s.drOpenHat, 0, 1)]);
            if (s.drSetup >= 0) p.Add("setup=" + OnOff[Mathf.Clamp(s.drSetup, 0, 1)]);
            if (s.drLeadIn >= 0) p.Add("leadin=" + OnOff[Mathf.Clamp(s.drLeadIn, 0, 1)]);
            if (s.drFills >= 0) p.Add("fills=" + s.drFills);
            return string.Join(" ", p);
        }

        private static bool DrumMarkOverridden(Slot s) =>
            s.drKick >= 0 || s.drCrash >= 0 || s.drHat >= 0 || s.drSnare >= 0 ||
            s.drOpenHat >= 0 || s.drSetup >= 0 || s.drLeadIn >= 0 || s.drFills >= 0;

        // [MEL-FIG-BENCH] melody figure overrides (recipe only).
        private static bool MelodyFigOverridden(Slot s) =>
            !string.IsNullOrEmpty(s.melFig) || s.melFigDefaults || s.melFigSeedSet || s.melFigVary >= 0 ||
            !string.IsNullOrEmpty(s.melLis);

        private static void ClearMelodyOverrides(Slot s)
        { s.melFig = ""; s.melFigDefaults = false; s.melFigSeedSet = false; s.melFigVary = -1; s.melLis = ""; }

        private static string MelodyFigSummary(Slot s)
        {
            var p = new List<string>();
            if (s.melFigDefaults) p.Add("figbase=defaults");
            if (!string.IsNullOrEmpty(s.melFig))
                p.AddRange(s.melFig.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(t => "fig." + t));
            if (s.melFigSeedSet) p.Add("figseed=" + s.melFigSeed);
            if (s.melFigVary >= 0) p.Add("figvary=" + s.melFigVary);
            if (!string.IsNullOrEmpty(s.melLis))
                p.AddRange(s.melLis.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(t => "lis." + t));
            return string.Join(" ", p);
        }

        // [MEL-FIG-BENCH] Sets one MelodyFigurePlanner.Settings field by its C# name
        // (case-insensitive). int / double / float: InvariantCulture; bool: 1|0|true|false|on|off;
        // enum: name or number. False + why when the field is unknown or the value doesn't parse.
        private static bool TrySetFigField(MelodyFigurePlanner.Settings st, string name, string value, out string why)
            => TrySetField(st, "fig", name, value, out why);

        // [V7] the same for MelodyListenSettings («lis.<field>=<value>»).
        private static bool TrySetLisField(MelodyListenSettings ls, string name, string value, out string why)
            => TrySetField(ls, "lis", name, value, out why);

        private static bool TrySetField(object st, string prefix, string name, string value, out string why)
        {
            why = null;
            var f = st.GetType().GetField(name ?? "",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.IgnoreCase);
            if (f == null) { why = $"{prefix}.{name}: unknown field"; return false; }
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var ft = f.FieldType;
            object v = null;
            string hint;
            if (ft == typeof(int))
            {
                hint = "an integer";
                if (int.TryParse(value, System.Globalization.NumberStyles.Integer, inv, out var i)) v = i;
            }
            else if (ft == typeof(double))
            {
                hint = "a number (dot decimal)";
                if (double.TryParse(value, System.Globalization.NumberStyles.Float, inv, out var d)) v = d;
            }
            else if (ft == typeof(float))
            {
                hint = "a number (dot decimal)";
                if (float.TryParse(value, System.Globalization.NumberStyles.Float, inv, out var fl)) v = fl;
            }
            else if (ft == typeof(bool))
            {
                hint = "1|0|true|false|on|off";
                if (value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)) v = true;
                else if (value == "0" || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(value, "off", StringComparison.OrdinalIgnoreCase)) v = false;
            }
            else if (ft.IsEnum)
            {
                hint = string.Join("|", Enum.GetNames(ft)) + " or its number";
                if (int.TryParse(value, System.Globalization.NumberStyles.Integer, inv, out var e))
                { if (Enum.IsDefined(ft, e)) v = Enum.ToObject(ft, e); }
                else
                {
                    var match = Enum.GetNames(ft).FirstOrDefault(n => n.Equals(value, StringComparison.OrdinalIgnoreCase));
                    if (match != null) v = Enum.Parse(ft, match);
                }
            }
            else { why = $"{prefix}.{f.Name}: type {ft.Name} not supported by the bench"; return false; }
            if (v == null) { why = $"{prefix}.{f.Name}={value}: expected {hint}"; return false; }
            f.SetValue(st, v);
            return true;
        }

        // The other column's card of the same role: same position first, else the first one.
        private Slot Counterpart(Column c, int index, TrackRole role)
        {
            var o = c == _s.a ? _s.b : _s.a;
            bool Is(Slot sl)
            {
                var cd = LoadCard(sl.cardGuid);
                return role == TrackRole.Backing
                    ? BundleOf<BackingCardConfigSO>(cd, TrackRole.Backing) != null
                    : role == TrackRole.Rhythm ? RhythmBundleOf(cd) != null      // [WH-1d]
                    : BundleOf<BasslineCardConfigSO>(cd, TrackRole.Bassline) != null;
            }
            if (index < o.slots.Count && Is(o.slots[index])) return o.slots[index];
            return o.slots.FirstOrDefault(Is);
        }

        // What DrawScheduleRows does to the slot, without drawing (folded category or no Random figure).
        private static void NormalizeSchedule(Slot slot, ChordExpressionType figure, ArticulationSchedule cardSched)
        {
            if (figure != ChordExpressionType.Random)
            { slot.articSchedule = -1; slot.articPhraseBars = 0; slot.articAlternateEvery = 0; return; }
            var sched = slot.articSchedule >= 0 ? (ArticulationSchedule)slot.articSchedule : cardSched;
            switch (sched)
            {
                case ArticulationSchedule.Random:
                case ArticulationSchedule.HoldThenTurn:
                    slot.articAlternateEvery = 0;
                    break;
                case ArticulationSchedule.AlternateBars:
                    slot.articPhraseBars = 0;
                    break;
                default:
                    slot.articPhraseBars = 0; slot.articAlternateEvery = 0;
                    break;
            }
        }

        private void DrawFollowerRows(Column c, int index, Slot slot)
        {
            var card = LoadCard(slot.cardGuid);
            var backing = BundleOf<BackingCardConfigSO>(card, TrackRole.Backing);
            var bass = backing == null ? BundleOf<BasslineCardConfigSO>(card, TrackRole.Bassline) : null;
            if (backing == null && bass == null)
            { slot.accentMode = -1; slot.chordExpression = -1; slot.forcedProgressionGuid = ""; slot.lineMode = -1; return; }
            bool isBass = backing == null;
            var role = isBass ? TrackRole.Bassline : TrackRole.Backing;
            var other = Counterpart(c, index, role);
            bool Differs(Func<Slot, string> key) => other != null && key(slot) != key(other);

            // Accent Follow: the mode, then the rest of the block (folded inside).
            var cardBlock = isBass ? bass.accentFollowSettings : backing.accentFollowSettings;
            var cardMode = cardBlock?.mode ?? BasslineCardConfigSO.AccentFollowMode.Off;
            var modes = FollowModes.Where(f => isBass || f.m != BasslineCardConfigSO.AccentFollowMode.Phrases).ToList();
            if (Group($"{role}/accent", "Accent Follow", AccentSummary(slot, false), Differs(s => AccentSummary(s, true))))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(94);
                    EditorGUILayout.LabelField("Mode", EditorStyles.miniLabel, GUILayout.Width(100));
                    var labels = new List<string> { $"(card: {ModeName(cardMode)})" };
                    labels.AddRange(modes.Select(f => f.name));
                    int sel = slot.accentMode < 0 ? 0
                        : modes.FindIndex(f => (int)f.m == slot.accentMode) + 1;
                    int nsel = EditorGUILayout.Popup(new GUIContent("", "Accent-follow mode for this render only; " +
                        "the rest of the block comes from the card."), Mathf.Max(0, sel), labels.ToArray());
                    slot.accentMode = nsel == 0 ? -1 : (int)modes[nsel - 1].m;
                }
                DrawAccentBlock(slot, cardBlock);
            }
            else if (slot.accentMode >= 0 && !modes.Any(f => (int)f.m == slot.accentMode))
                slot.accentMode = -1;

            if (isBass)
            {
                // [Claudio 2026-11-20] bass: Chord Expression and Arpeggio Tone Mode too.
                slot.arpeggioRate = -1; slot.forcedProgressionGuid = ""; slot.lineMode = -1;
                slot.hrPush = -1; slot.hrRestrike = -1; slot.hrBreath = -1; slot.hrDensity = -1f;
                slot.hrLead = -1; slot.hrLeadEvery = -1;
                if (Group($"{role}/figure", "Figure", FigureSummary(slot, true), Differs(s => FigureSummary(s, true))))
                {
                    slot.chordExpression = EnumRow("Chord Expression", slot.chordExpression, bass.chordExpression);
                    slot.bassTone = EnumRow("Arpeggio Tone Mode", slot.bassTone, bass.arpeggioToneMode);
                    // [MUSICA-1b, MGP-ARTIC-SCHED-3] the bass reads the same schedule.
                    var bassFigure = slot.chordExpression >= 0 ? (ChordExpressionType)slot.chordExpression : bass.chordExpression;
                    if (bassFigure == ChordExpressionType.Random)
                        DrawScheduleRows(slot, bass.articulationSchedule, bass.articulationPhraseBars,
                                         bass.articulationAlternateEvery, bass.randomRerollChance);
                    else NormalizeSchedule(slot, bassFigure, bass.articulationSchedule);
                }
                else NormalizeSchedule(slot,
                    slot.chordExpression >= 0 ? (ChordExpressionType)slot.chordExpression : bass.chordExpression,
                    bass.articulationSchedule);
                // [WH-1b] follow the chords' harmonic-rhythm plan (recipe hrfollow=on|off).
                if (Group($"{role}/hr", "Harmonic Rhythm", HrSummary(slot, true), Differs(s => HrSummary(s, true))))
                    slot.hrFollow = TokenRow("Follow", slot.hrFollow, OnOff, bass.followHarmonicRhythm ? 1 : 0,
                        "Follows the chord card's harmonic-rhythm plan (WH-1b). off = the bass stays on the beat while the chords push. Recipe: hrfollow=on|off.");
                // [V7x] the answer block set by a recipe (ans.<field>=<value>), with a way back to the card.
                if (!string.IsNullOrEmpty(slot.bassAns))
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(94);
                        EditorGUILayout.LabelField(new GUIContent("Answer (recipe): " +
                            string.Join(" ", slot.bassAns.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(t => "ans." + t)),
                            "Answer-the-voice overrides for this render only (V7x), on a copy of the card's BasslineCardConfigSO. " +
                            "The bass answers in bars 3-4 when the melody has lis.turnsWithBass=1. Recipe: bass ans.<field>=<value> (BassAnswerSettings)."),
                            EditorStyles.miniLabel);
                        if (GUILayout.Button(new GUIContent("clear", "Back to the card's answer block."), GUILayout.Width(50)))
                            slot.bassAns = "";
                    }
                return;
            }
            slot.bassTone = -1;
            slot.hrFollow = -1;
            slot.bassAns = "";

            // Figure: Chord Expression, Arpeggio Rate, and the schedule (Random only).
            var figure = slot.chordExpression >= 0 ? (ChordExpressionType)slot.chordExpression : backing.chordExpression;
            if (Group($"{role}/figure", "Figure", FigureSummary(slot, false), Differs(s => FigureSummary(s, false))))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(94);
                    EditorGUILayout.LabelField("Chord Expression", EditorStyles.miniLabel, GUILayout.Width(100));
                    var names = Enum.GetNames(typeof(ChordExpressionType));
                    var values = (int[])Enum.GetValues(typeof(ChordExpressionType));
                    var labels = new List<string> { $"(card: {backing.chordExpression})" };
                    labels.AddRange(names);
                    int sel = slot.chordExpression < 0 ? 0 : Array.IndexOf(values, slot.chordExpression) + 1;
                    int nsel = EditorGUILayout.Popup(new GUIContent("", "Chord Expression for this render only."),
                        Mathf.Max(0, sel), labels.ToArray());
                    slot.chordExpression = nsel == 0 ? -1 : values[nsel - 1];
                }
                figure = slot.chordExpression >= 0 ? (ChordExpressionType)slot.chordExpression : backing.chordExpression;
                if (figure.ToString().StartsWith("Arpeggio"))
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(94);
                        EditorGUILayout.LabelField("Arpeggio Rate", EditorStyles.miniLabel, GUILayout.Width(100));
                        var names = Enum.GetNames(typeof(ArpeggioRate));
                        var values = (int[])Enum.GetValues(typeof(ArpeggioRate));
                        var labels = new List<string> { $"(card: {backing.arpeggioRate})" };
                        labels.AddRange(names);
                        int sel = slot.arpeggioRate < 0 ? 0 : Array.IndexOf(values, slot.arpeggioRate) + 1;
                        int nsel = EditorGUILayout.Popup(new GUIContent("", "Arpeggio Rate for this render only."),
                            Mathf.Max(0, sel), labels.ToArray());
                        slot.arpeggioRate = nsel == 0 ? -1 : values[nsel - 1];
                    }
                else slot.arpeggioRate = -1;
                // [MUSICA-1b] Articulation Schedule: only the Random figure reads it.
                if (figure == ChordExpressionType.Random)
                    DrawScheduleRows(slot, backing.articulationSchedule, backing.articulationPhraseBars,
                                     backing.articulationAlternateEvery, backing.randomRerollChance);
                else NormalizeSchedule(slot, figure, backing.articulationSchedule);
            }
            else
            {
                if (!figure.ToString().StartsWith("Arpeggio")) slot.arpeggioRate = -1;
                NormalizeSchedule(slot, figure, backing.articulationSchedule);
            }

            // [WH-1a] Line Planner (MidiGenPlay): off / on / variants, only for this render.
            if (Group($"{role}/lines", "Lines", LinesSummary(slot), Differs(LinesSummary)))
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(94);
                    EditorGUILayout.LabelField("Line Planner", EditorStyles.miniLabel, GUILayout.Width(100));
                    var cardVl = backing.voiceLeadingOverride != null ? backing.voiceLeadingOverride
                               : _config != null ? _config.voiceLeading : null;
                    var labels = LineNames.ToArray();
                    labels[0] = $"(card: {(cardVl != null && cardVl.enableVoiceLeading && cardVl.lineMode ? "on" : "off")})";
                    int nsel = EditorGUILayout.Popup(new GUIContent("", "Line planner (WH-1a) for this render only. " +
                        "Recipe: lines=off | on | top | double | seconds | root | low."), slot.lineMode + 1, labels);
                    slot.lineMode = nsel - 1;
                }

            // [WH-1b] Harmonic rhythm: push / re-strike / breath / density.
            if (Group($"{role}/hr", "Harmonic Rhythm", HrSummary(slot, false), Differs(s => HrSummary(s, false))))
                DrawHarmonicRhythmRows(slot, backing.harmonicRhythm);

            // Forced progression (D13): the card's and its palette's. Always visible.
            var progs = new List<(ChordProgressionData p, float w)>();
            if (backing.progressionOverride != null) progs.Add((backing.progressionOverride, -1f));
            if (backing.progressionPalette?.entries != null)
                foreach (var e in backing.progressionPalette.entries)
                    if (e?.progression != null && !progs.Any(x => x.p == e.progression)) progs.Add((e.progression, e.weight));
            foreach (var p in AllAssets<ChordProgressionData>())
                if (!progs.Any(x => x.p == p)) progs.Add((p, -2f));   // [Claudio 2026-11-20] «others/»
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(94);
                EditorGUILayout.LabelField("Progression", EditorStyles.miniLabel, GUILayout.Width(100));
                if (progs.Count == 0)
                {
                    slot.forcedProgressionGuid = "";
                    EditorGUILayout.LabelField("no progression or palette (procedural)", EditorStyles.miniLabel);
                    return;
                }
                string src = backing.progressionOverride != null ? "card's fixed one"
                           : backing.progressionPalette != null
                               ? $"draw from «{backing.progressionPalette.GetDisplayName()}»"
                               : "procedural or shared";
                var labels = new List<string> { $"({src})" };
                foreach (var (p, w) in progs)
                    labels.Add($"{(w == -2f ? "others/" : "")}{p.name}{(w == -1f ? " · fixed" : w < 0 ? "" : w <= 0f ? " · weight 0" : "")}");
                var forced = Load<ChordProgressionData>(slot.forcedProgressionGuid);
                int sel = forced == null ? 0 : progs.FindIndex(x => x.p == forced) + 1;
                if (forced != null && sel == 0) slot.forcedProgressionGuid = "";
                int nsel = EditorGUILayout.Popup(new GUIContent("", "Forces a progression for this render."),
                    Mathf.Max(0, sel), labels.ToArray());
                if (nsel != sel) slot.forcedProgressionGuid = nsel == 0 ? "" : GuidOf(progs[nsel - 1].p);
                using (new EditorGUI.DisabledScope(nsel == 0))
                    if (GUILayout.Button(new GUIContent("◎", "Selects the progression in the Project."), GUILayout.Width(24)))
                        EditorGUIUtility.PingObject(progs[nsel - 1].p);
            }
        }

        // [MUSICA-1b, MGP-ARTIC-SCHED-1] Schedule + its bar count, per render.
        // MidiGenPlay SSoT_Composer_Backing_Track.md §8.5 «Bar-plan schedules».
        private static void DrawScheduleRows(Slot slot, ArticulationSchedule cardSched, int cardPhrase,
            int cardAlternate, float cardReroll)
        {
            slot.articSchedule = EnumRow("Artic. Schedule", slot.articSchedule, cardSched);
            var sched = slot.articSchedule >= 0 ? (ArticulationSchedule)slot.articSchedule : cardSched;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(94);
                switch (sched)
                {
                    case ArticulationSchedule.Random:
                        slot.articAlternateEvery = 0;
                        slot.articPhraseBars = IntRow("Phrase Bars", slot.articPhraseBars, cardPhrase, 2,
                            "🎲 Each render draws PerEvent or HoldThenTurn (50/50). This N is HoldThenTurn's.");
                        break;
                    case ArticulationSchedule.HoldThenTurn:
                        slot.articAlternateEvery = 0;
                        slot.articPhraseBars = IntRow("Phrase Bars", slot.articPhraseBars, cardPhrase, 2,
                            "Figure A for the first N−1 bars of each phrase and B on the last. " +
                            "Equal to the rhythm's Fill Every N Measures = the turn lands on the fill.");
                        break;
                    case ArticulationSchedule.AlternateBars:
                        slot.articPhraseBars = 0;
                        slot.articAlternateEvery = IntRow("Alternate Every", slot.articAlternateEvery, cardAlternate, 1,
                            "1 = ABAB, 2 = AABB.");
                        break;
                    default:
                        slot.articPhraseBars = 0; slot.articAlternateEvery = 0;
                        EditorGUILayout.LabelField("", $"per chord, Reroll Chance {cardReroll:0.##} (card)",
                            EditorStyles.miniLabel);
                        break;
                }
            }
        }

        // «0 = the card» int field; returns 0 for the card's value.
        private static int IntRow(string label, int current, int cardValue, int min, string tip)
        {
            EditorGUILayout.LabelField(label, EditorStyles.miniLabel, GUILayout.Width(100));
            bool custom = current > 0;
            bool nc = EditorGUILayout.ToggleLeft(new GUIContent(custom ? "override:" : $"(card: {cardValue})", tip),
                custom, GUILayout.Width(custom ? 70 : 140));
            if (!nc) return 0;
            int v = custom ? current : Mathf.Max(min, cardValue);
            return Mathf.Max(min, EditorGUILayout.IntField(v, GUILayout.Width(50)));
        }

        // [WH-1b] one popup over recipe tokens; -1 = the card.
        private static int TokenRow(string label, int current, string[] tokens, int cardIndex, string tip)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(94);
                EditorGUILayout.LabelField(label, EditorStyles.miniLabel, GUILayout.Width(100));
                var labels = new List<string> { $"(card: {tokens[Mathf.Clamp(cardIndex, 0, tokens.Length - 1)]})" };
                labels.AddRange(tokens);
                int nsel = EditorGUILayout.Popup(new GUIContent("", tip), current + 1, labels.ToArray());
                return nsel - 1;
            }
        }

        // [MEL-FIG-BENCH] Read-only line with the melody figure overrides (set by the recipe), and a clear button.
        private void DrawMelodyFigRow(Slot slot)
        {
            if (!MelodyFigOverridden(slot)) return;
            if (BundleOf<MelodyCardConfigSO>(LoadCard(slot.cardGuid), TrackRole.Melody) == null)
            {
                ClearMelodyOverrides(slot);
                return;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(94);
                EditorGUILayout.LabelField(new GUIContent("Figure (recipe): " + MelodyFigSummary(slot),
                    "Melody figure overrides for this render only, on a copy of the card's MelodyCardConfigSO. " +
                    "Recipe: melody fig.<field>=<value> figseed=N figvary=0|1 figbase=card|defaults " +
                    "listen=on|off lis.<field>=<value> (MelodyListenSettings)."),
                    EditorStyles.miniLabel);
                if (GUILayout.Button(new GUIContent("clear", "Back to the card's figure settings."), GUILayout.Width(50)))
                ClearMelodyOverrides(slot);
            }
        }

        // [WH-1b] Harmonic rhythm (MidiGenPlay): push / re-strike / breath / density, only for this render.
        // [WH-1d] drum cards: how the drums mark the chord card's harmonic-rhythm plan.
        private void DrawDrumMarkRows(Column c, int index, Slot slot)
        {
            var r = RhythmBundleOf(LoadCard(slot.cardGuid));
            if (r == null)
            {
                slot.drKick = slot.drCrash = slot.drHat = slot.drSnare = -1;
                slot.drOpenHat = slot.drSetup = slot.drLeadIn = slot.drFills = -1;
                return;
            }
            var other = Counterpart(c, index, TrackRole.Rhythm);
            if (!Group("Rhythm/hr", "Harmonic Rhythm", DrumMarkSummary(slot),
                    other != null && DrumMarkSummary(slot) != DrumMarkSummary(other)))
                return;
            var m = r.harmonicRhythmMark ?? new HarmonicRhythmMarkSettings();
            slot.drKick = TokenRow("Kick", slot.drKick, KickTokens, (int)m.kick,
                "WH-1d: the kick on a pushed change. add = a kick on the push, the one on the beat stays; move = it moves to the push. " +
                "Only acts when the chord card has a plan. Recipe: drums kick=off|move|add.");
            slot.drCrash = TokenRow("Crash", slot.drCrash, CrashTokens, (int)m.crash,
                "WH-1d: crash on the push — every change, every other one, or the first of each phrase (level 2). Recipe: drums crash=off|all|alt|phrase.");
            slot.drHat = TokenRow("Hat on the 1", slot.drHat, HatTokens, (int)m.hatOnOne,
                "WH-1d: mute the hi-hat / ride on the beat after the push. Recipe: drums hat=keep|mute.");
            slot.drSnare = TokenRow("Snare unison", slot.drSnare, OnOff, m.snareUnison ? 1 : 0,
                "WH-1d: snare with the kick on the push (the short band hit). Recipe: drums snare=on|off.");
            slot.drOpenHat = TokenRow("Open hat prep", slot.drOpenHat, OnOff, m.openHatPrep ? 1 : 0,
                "WH-1d: open hi-hat one beat before the push (rock). Recipe: drums openhat=on|off.");
            slot.drSetup = TokenRow("Snare set-up", slot.drSetup, OnOff, m.setupSnare ? 1 : 0,
                "WH-1d: snare on the two eighths before the push (big band). Recipe: drums setup=on|off.");
            slot.drLeadIn = TokenRow("Ghost lead-in", slot.drLeadIn, OnOff, m.leadIn ? 1 : 0,
                "WH-1d: ghost kick on the chord card's lead-in point (lead=a|b|c). Recipe: drums leadin=on|off.");
        }

        private static void DrawHarmonicRhythmRows(Slot slot, HarmonicRhythmSettings card)
        {
            card ??= new HarmonicRhythmSettings();
            slot.hrPush = TokenRow("Push", slot.hrPush, PushTokens, (int)card.anticipation,
                "Harmonic rhythm (WH-1b): every change but the first sounds an eighth (8) or sixteenth (16) early; swing = a third of a beat (WH-1d). Recipe: push=off|8|16|swing.");
            slot.hrLead = TokenRow("Lead-in", slot.hrLead, LeadTokens, (int)card.lead,
                "WH-1d: a bass dead note and a ghost kick before each push. a = on the beat before (the 4), b = one beat before, c = a sixteenth before. Recipe: lead=off|a|b|c.");
            slot.hrLeadEvery = TokenRow("Lead-in every", slot.hrLeadEvery, LeadEveryTokens, (int)card.leadEvery,
                "WH-1d: lead-in on every pushed change (1) or every other one (2). Recipe: leadevery=1|2.");
            slot.hrRestrike = TokenRow("Re-strike", slot.hrRestrike, OnOff, card.restrike ? 1 : 0,
                "Re-strike on the & of 3 (WH-1b). Recipe: restrike=on|off.");
            slot.hrBreath = TokenRow("Breath", slot.hrBreath, BreathTokens, (int)card.breath,
                "Silence just before the change (WH-1b). Recipe: breath=off|16|8.");
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(94);
                EditorGUILayout.LabelField("Push density", EditorStyles.miniLabel, GUILayout.Width(100));
                bool own = slot.hrDensity >= 0f;
                bool nown = EditorGUILayout.ToggleLeft(own ? "" : $"(card: {card.density:0.##})", own, GUILayout.Width(own ? 18 : 120));
                if (nown && !own) slot.hrDensity = card.density;
                if (!nown) slot.hrDensity = -1f;
                else slot.hrDensity = EditorGUILayout.Slider(slot.hrDensity, 0f, 1f);
            }
        }

        // One "(card: X)" + enum popup row; returns -1 for the card's value.
        private static int EnumRow<TEnum>(string label, int current, TEnum cardValue) where TEnum : struct, Enum
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(94);
                EditorGUILayout.LabelField(label, EditorStyles.miniLabel, GUILayout.Width(100));
                var names = Enum.GetNames(typeof(TEnum));
                var values = (int[])Enum.GetValues(typeof(TEnum));
                var labels = new List<string> { $"(card: {cardValue})" };
                labels.AddRange(names);
                int sel = current < 0 ? 0 : Array.IndexOf(values, current) + 1;
                int nsel = EditorGUILayout.Popup(new GUIContent("", label + " for this render only."),
                    Mathf.Max(0, sel), labels.ToArray());
                return nsel == 0 ? -1 : values[nsel - 1];
            }
        }

        private static readonly float[] StabValues = { 0f, .25f, .5f, 1f };
        private static readonly string[] StabLabels = { "0 (until the next hit)", "0.25", "0.5", "1" };

        // [Claudio 2026-11-20] The rest of the accent block, folded. «Override for this
        // render» copies the card's block into the slot; the mode stays on the Mode row.
        private static void DrawAccentBlock(Slot slot, AccentFollowSettings card)
        {
            card ??= new AccentFollowSettings();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(94);
                slot.showAccentBlock = EditorGUILayout.Foldout(slot.showAccentBlock,
                    slot.accentCustom ? "Accent Follow Settings (changed for this render)"
                                      : "Accent Follow Settings (card's)", true);
            }
            if (!slot.showAccentBlock) return;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(108);
                bool custom = EditorGUILayout.ToggleLeft("override for this render", slot.accentCustom);
                if (custom && (!slot.accentCustom || slot.accentBlock == null)) slot.accentBlock = card.Clone();
                slot.accentCustom = custom;
                using (new EditorGUI.DisabledScope(!custom))
                    if (GUILayout.Button("reset to card", GUILayout.Width(110))) slot.accentBlock = card.Clone();
            }
            var b = slot.accentCustom && slot.accentBlock != null ? slot.accentBlock : card;
            using (new EditorGUI.DisabledScope(!slot.accentCustom))
            using (new EditorGUI.IndentLevelScope(7))
            {
                float lw = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 250;
                b.threshold = EditorGUILayout.Slider(new GUIContent("Threshold",
                    "Weight from which an accent counts as strong. Soft bossa ≈ 0.35."), b.threshold, .05f, 1f);
                b.maxAttacksPerBar = EditorGUILayout.IntSlider(new GUIContent("Max Attacks Per Bar", "New hits per bar."), b.maxAttacksPerBar, 0, 16);
                int si = Array.FindIndex(StabValues, v => Mathf.Approximately(v, b.stabBeats));
                var stabLabels = si >= 0 ? StabLabels : StabLabels.Append($"{b.stabBeats:0.##} (card's)").ToArray();
                int ns = EditorGUILayout.Popup(new GUIContent("Stab Beats", "Length of each new hit."), si >= 0 ? si : StabLabels.Length, stabLabels);
                if (ns < StabValues.Length) b.stabBeats = StabValues[ns];
                b.lanes = (AccentLanes)EditorGUILayout.EnumFlagsField(new GUIContent("Lanes", "Which drum parts it listens to."), b.lanes);
                b.velocityBoost = EditorGUILayout.IntSlider(new GUIContent("Velocity Boost", "+velocity on the accent."), b.velocityBoost, 0, 64);
                b.offVelocityCut = EditorGUILayout.IntSlider(new GUIContent("Off Velocity Cut", "−velocity off the accent."), b.offVelocityCut, 0, 64);
                b.fillMode = (BasslineCardConfigSO.AccentFillMode)EditorGUILayout.EnumPopup(new GUIContent("Fill Mode", "What it does inside a fill."), b.fillMode);
                b.fillEntryHit = EditorGUILayout.Toggle(new GUIContent("Fill Entry Hit", "Hit where the fill starts."), b.fillEntryHit);
                b.fillCloseHit = EditorGUILayout.Toggle(new GUIContent("Fill Close Hit", "Hit with the fill's last hit."), b.fillCloseHit);
                b.fullChordOnAccent = EditorGUILayout.Toggle(new GUIContent("Full Chord On Accent", "Arpeggios: full chord on the accent."), b.fullChordOnAccent);
                b.fullChordBoost = EditorGUILayout.IntSlider(new GUIContent("Full Chord Boost", "Boost for those full chords."), b.fullChordBoost, 0, 64);
                b.avoidClaimedAccents = EditorGUILayout.Toggle(new GUIContent("Avoid Claimed Accents", "Don't step on another track that already listens."), b.avoidClaimedAccents);
                EditorGUIUtility.labelWidth = lw;
            }
        }

        // Swaps the bundle of the slot's track for a copy with the overrides.
        // The copy keeps the asset's name; it is destroyed after the render.
        private void ApplyBundleOverrides(Column c, List<CardBenchModel.Play> plays,
            ALWTTT.UI.SongCompositionUI.PartEntry part0, List<UnityEngine.Object> clones, List<string> info)
        {
            int pi = 0;
            foreach (var slot in c.slots)
            {
                var card = LoadCard(slot.cardGuid);
                if (card == null) continue;
                while (pi < plays.Count && plays[pi].card != card) pi++;
                if (pi >= plays.Count) break;
                var target = plays[pi].target;
                pi++;
                if (target == null || (slot.accentMode < 0 && slot.chordExpression < 0 &&
                                       slot.arpeggioRate < 0 && slot.bassTone < 0 && !slot.accentCustom &&
                                       slot.articSchedule < 0 && slot.articPhraseBars <= 0 &&
                                       slot.articAlternateEvery <= 0 && slot.phraseStyle < 0 &&
                                       slot.phraseTechnique < 0 && slot.phraseSnare < 0 &&
                                       slot.phraseDead < 0 && slot.phraseSeed < 0 &&
                                       string.IsNullOrEmpty(slot.paletteVariant) &&
                                       string.IsNullOrEmpty(slot.forcedInstrument) &&
                                       slot.lineMode < 0 && slot.hrPush < 0 && slot.hrRestrike < 0 &&
                                       slot.hrBreath < 0 && slot.hrDensity < 0f && slot.hrFollow < 0 &&
                                       string.IsNullOrEmpty(slot.bassAns) &&
                                       slot.hrLead < 0 && slot.hrLeadEvery < 0 && !DrumMarkOverridden(slot) &&
                                       !MelodyFigOverridden(slot))) continue;

                TrackRole role;
                if (BundleOf<BackingCardConfigSO>(card, TrackRole.Backing) != null) role = TrackRole.Backing;
                else if (BundleOf<BasslineCardConfigSO>(card, TrackRole.Bassline) != null) role = TrackRole.Bassline;
                else if (RhythmBundleOf(card) != null) role = TrackRole.Rhythm;   // [WH-1d] the drum mark
                else if (BundleOf<MelodyCardConfigSO>(card, TrackRole.Melody) != null) role = TrackRole.Melody;   // [MEL-FIG-BENCH]
                else continue;
                var bundle = card.CompositionPayload.TrackAction.styleBundle;
                var entry = part0.tracks.FirstOrDefault(e => e != null && e.musicianId == target.CharacterId &&
                                                             e.role == role && e.styleBundle == bundle);
                if (entry == null) continue;   // a later card replaced this track

                // [MUSICA-1c] forced instrument (recipe inst=)
                if (!string.IsNullOrEmpty(slot.forcedInstrument))
                {
                    string want = slot.forcedInstrument.Replace(" ", "").ToLowerInvariant();
                    var fi = AllAssets<MIDIInstrumentSO>().FirstOrDefault(x =>
                        x.name.Replace(" ", "").ToLowerInvariant() == want);
                    if (fi != null)
                    {
                        entry.overrideMelodicInstrument = fi;
                        info.Add($"{target.CharacterName}: «{card.DisplayName}» with {fi.name} (this render only).");
                        Debug.Log($"[MUSICA-1] Bench: «{card.DisplayName}» with instrument {fi.name}.");
                    }
                    else info.Add($"⚠ instrument «{slot.forcedInstrument}» not found.");
                }

                var copy = UnityEngine.Object.Instantiate(bundle);
                copy.name = bundle.name;
                copy.hideFlags = HideFlags.HideAndDontSave;
                clones.Add(copy);
                var parts = new List<string>();
                // [Claudio 2026-11-20] the folded block first; the «escucha» mode on top.
                if (slot.accentCustom && slot.accentBlock != null)
                {
                    var blk = slot.accentBlock.Clone();
                    if (copy is BackingCardConfigSO b1)
                    { blk.mode = b1.accentFollowSettings?.mode ?? blk.mode; b1.accentFollowSettings = blk; }
                    else if (copy is BasslineCardConfigSO b2)
                    { blk.mode = b2.accentFollowSettings?.mode ?? blk.mode; b2.accentFollowSettings = blk; }
                    parts.Add("accent settings changed");
                }
                if (copy is BackingCardConfigSO bc)
                {
                    if (slot.arpeggioRate >= 0)
                    {
                        bc.arpeggioRate = (ArpeggioRate)slot.arpeggioRate;
                        parts.Add($"arpeggio {bc.arpeggioRate}");
                    }
                    if (slot.accentMode >= 0)
                    {
                        bc.accentFollowSettings ??= new AccentFollowSettings();
                        bc.accentFollowSettings.mode = (BasslineCardConfigSO.AccentFollowMode)slot.accentMode;
                        parts.Add($"accent follow {ModeName(bc.accentFollowSettings.mode)}");
                    }
                    if (slot.chordExpression >= 0)
                    {
                        bc.chordExpression = (ChordExpressionType)slot.chordExpression;
                        parts.Add($"figure {bc.chordExpression}");
                    }
                    // [WH-1a] line planner on a copy of the card's voicing preset
                    // (or the MGP Config's when the card has none).
                    if (slot.lineMode >= 0)
                    {
                        var baseVl = bc.voiceLeadingOverride != null ? bc.voiceLeadingOverride
                                   : _config != null ? _config.voiceLeading : null;
                        if (baseVl == null) info.Add($"⚠ «{card.DisplayName}»: no VoiceLeadingConfig, Line Planner ignored.");
                        else
                        {
                            var vl = UnityEngine.Object.Instantiate(baseVl);
                            vl.name = baseVl.name;
                            vl.hideFlags = HideFlags.HideAndDontSave;
                            clones.Add(vl);
                            if (slot.lineMode > 0) vl.enableVoiceLeading = true;
                            vl.lineMode = slot.lineMode > 0;
                            vl.lineAnchorOnTop = slot.lineMode == 2;
                            vl.lineDoubleAnchor = slot.lineMode == 3;
                            vl.lineAllowSeconds = slot.lineMode == 4;
                            vl.lineKeepRoot = slot.lineMode == 5;
                            vl.lineLowRegister = slot.lineMode == 6;
                            bc.voiceLeadingOverride = vl;
                            parts.Add($"lines {LineNames[slot.lineMode + 1]}");
                        }
                    }
                    // [WH-1b] harmonic rhythm on a fresh copy of the card's block.
                    if (slot.hrPush >= 0 || slot.hrRestrike >= 0 || slot.hrBreath >= 0 || slot.hrDensity >= 0f ||
                        slot.hrLead >= 0 || slot.hrLeadEvery >= 0)
                    {
                        var src = bc.harmonicRhythm ?? new HarmonicRhythmSettings();
                        var hr = new HarmonicRhythmSettings
                        {
                            anticipation = slot.hrPush >= 0 ? (HarmonicRhythmSettings.Anticipation)slot.hrPush : src.anticipation,
                            restrike = slot.hrRestrike >= 0 ? slot.hrRestrike == 1 : src.restrike,
                            breath = slot.hrBreath >= 0 ? (HarmonicRhythmSettings.Breath)slot.hrBreath : src.breath,
                            density = slot.hrDensity >= 0f ? Mathf.Clamp01(slot.hrDensity) : src.density,
                            lead = slot.hrLead >= 0 ? (HarmonicRhythmSettings.Lead)slot.hrLead : src.lead,
                            leadEvery = slot.hrLeadEvery >= 0 ? (HarmonicRhythmSettings.LeadEvery)slot.hrLeadEvery : src.leadEvery,
                        };
                        bc.harmonicRhythm = hr;
                        parts.Add($"harmonic rhythm push={PushTokens[(int)hr.anticipation]} restrike={OnOff[hr.restrike ? 1 : 0]} " +
                                  $"breath={BreathTokens[(int)hr.breath]} pushdens={hr.density:0.##} " +
                                  $"lead={LeadTokens[(int)hr.lead]} leadevery={LeadEveryTokens[(int)hr.leadEvery]}");
                    }
                    // [MUSICA-1b] bar-plan schedule (the package only reads it under Random)
                    if (slot.articSchedule >= 0)
                    {
                        bc.articulationSchedule = (ArticulationSchedule)slot.articSchedule;
                        parts.Add($"schedule {bc.articulationSchedule}");
                    }
                    if (slot.articPhraseBars > 0)
                    {
                        bc.articulationPhraseBars = slot.articPhraseBars;
                        parts.Add($"phrase of {bc.articulationPhraseBars} bars");
                    }
                    if (slot.articAlternateEvery > 0)
                    {
                        bc.articulationAlternateEvery = slot.articAlternateEvery;
                        parts.Add($"alternate every {bc.articulationAlternateEvery}");
                    }
                    if (bc.articulationSchedule != ArticulationSchedule.PerEvent)
                        Debug.Log($"[MUSICA-1] Bench: «{card.DisplayName}» {bc.articulationSchedule} " +
                                  (bc.articulationSchedule == ArticulationSchedule.HoldThenTurn
                                      ? $"N={bc.articulationPhraseBars}" : $"every {bc.articulationAlternateEvery}") +
                                  $", figure {bc.chordExpression}" +
                                  (bc.chordExpression != ChordExpressionType.Random ? " (fixed: the schedule does nothing)" : ""));
                }
                // [WH-1d] drum cards: the harmonic-rhythm mark, on a fresh copy of the card's block.
                if (copy is RhythmCardConfigSO rcm && DrumMarkOverridden(slot))
                {
                    var src = rcm.harmonicRhythmMark ?? new HarmonicRhythmMarkSettings();
                    var mk = new HarmonicRhythmMarkSettings
                    {
                        kick = slot.drKick >= 0 ? (HarmonicRhythmMarkSettings.Kick)slot.drKick : src.kick,
                        crash = slot.drCrash >= 0 ? (HarmonicRhythmMarkSettings.Crash)slot.drCrash : src.crash,
                        hatOnOne = slot.drHat >= 0 ? (HarmonicRhythmMarkSettings.HatOnOne)slot.drHat : src.hatOnOne,
                        snareUnison = slot.drSnare >= 0 ? slot.drSnare == 1 : src.snareUnison,
                        openHatPrep = slot.drOpenHat >= 0 ? slot.drOpenHat == 1 : src.openHatPrep,
                        setupSnare = slot.drSetup >= 0 ? slot.drSetup == 1 : src.setupSnare,
                        leadIn = slot.drLeadIn >= 0 ? slot.drLeadIn == 1 : src.leadIn,
                    };
                    rcm.harmonicRhythmMark = mk;
                    if (slot.drFills >= 0) { rcm.fillEveryNMeasures = slot.drFills; parts.Add($"fills every {slot.drFills}"); }
                    parts.Add($"drums mark kick={KickTokens[(int)mk.kick]} crash={CrashTokens[(int)mk.crash]} " +
                              $"hat={HatTokens[(int)mk.hatOnOne]} snare={OnOff[mk.snareUnison ? 1 : 0]} " +
                              $"openhat={OnOff[mk.openHatPrep ? 1 : 0]} setup={OnOff[mk.setupSnare ? 1 : 0]} " +
                              $"leadin={OnOff[mk.leadIn ? 1 : 0]}");
                }
                if (copy is BasslineCardConfigSO bt)
                {
                    if (slot.chordExpression >= 0)
                    {
                        bt.chordExpression = (ChordExpressionType)slot.chordExpression;
                        parts.Add($"Chord Expression {bt.chordExpression}");
                    }
                    if (slot.bassTone >= 0)
                    {
                        bt.arpeggioToneMode = (BasslineCardConfigSO.BassArpeggioToneMode)slot.bassTone;
                        parts.Add($"Arpeggio Tone Mode {bt.arpeggioToneMode}");
                    }
                    // [WH-1b] follow the chords' harmonic-rhythm plan or not.
                    if (slot.hrFollow >= 0)
                    {
                        bt.followHarmonicRhythm = slot.hrFollow == 1;
                        parts.Add($"hrfollow={OnOff[slot.hrFollow]}");
                    }
                    // [V7x] answer the voice: a copy of the card's block, then the recipe's fields.
                    if (!string.IsNullOrEmpty(slot.bassAns))
                    {
                        var ab = bt.answer != null
                            ? JsonUtility.FromJson<BassAnswerSettings>(JsonUtility.ToJson(bt.answer))
                            : new BassAnswerSettings();
                        foreach (var tok in slot.bassAns.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            int eq = tok.IndexOf('=');
                            string why = eq <= 0 ? $"ans.{tok}: no value"
                                       : TrySetField(ab, "ans", tok.Substring(0, eq), tok.Substring(eq + 1), out var w) ? null : w;
                            if (why != null) info.Add($"⚠ «{card.DisplayName}»: {why} (ignored).");
                        }
                        bt.answer = ab;
                        parts.Add($"answer {ab.mode} {ab.phrase} {ab.length} octave={ab.octave} fills={ab.fills}");
                        Debug.Log($"[V7X-ANSWER] Bench: «{card.DisplayName}» answer={ab.mode} phrase={ab.phrase} length={ab.length} " +
                                  $"octave={ab.octave} fills={ab.fills} velocity={ab.velocity}");
                    }
                    // [MUSICA-1b, MGP-ARTIC-SCHED-3] the bass's bar-plan schedule
                    if (slot.articSchedule >= 0)
                    {
                        bt.articulationSchedule = (ArticulationSchedule)slot.articSchedule;
                        parts.Add($"schedule {bt.articulationSchedule}");
                    }
                    if (slot.articPhraseBars > 0)
                    {
                        bt.articulationPhraseBars = slot.articPhraseBars;
                        parts.Add($"phrase of {bt.articulationPhraseBars} bars");
                    }
                    if (slot.articAlternateEvery > 0)
                    {
                        bt.articulationAlternateEvery = slot.articAlternateEvery;
                        parts.Add($"alternate every {bt.articulationAlternateEvery}");
                    }
                    // [MUSICA-1b, MGP-BASS-PALETTE-1] keep only the forced variant
                    if (!string.IsNullOrEmpty(slot.paletteVariant) && bt.variants != null && bt.variants.Count > 0)
                    {
                        static string Key(string x) => (x ?? "").Replace(" ", "").ToLowerInvariant();
                        string want = Key(slot.paletteVariant);
                        var keep = bt.variants.Where(v => v?.config != null &&
                            (Key(v.label) == want || Key(v.config.name) == want)).ToList();
                        if (keep.Count > 0)
                        {
                            // [MUSICA-1c] a test variant sits in the palette at weight 0
                            // (out of the game's draw); forced here it must play.
                            foreach (var v in keep) if (v.weight <= 0f) v.weight = 1f;
                            bt.variants = keep;
                            parts.Add($"forced variant {keep[0].label}");
                        }
                        else info.Add($"⚠ «{card.DisplayName}» has no variant «{slot.paletteVariant}». " +
                                      $"Available: {string.Join(", ", bt.variants.Where(v => v != null).Select(v => Key(v.label)))}.");
                    }
                    // [MUSICA-1b, PHRASE-SLAP-1] Phrases fields
                    if (slot.phraseStyle >= 0)
                    { bt.phraseStyle = (BasslineCardConfigSO.PhraseStyle)slot.phraseStyle; parts.Add($"phrases {bt.phraseStyle}"); }
                    if (slot.phraseTechnique >= 0)
                    { bt.phraseTechnique = (BasslineCardConfigSO.PhraseTechnique)slot.phraseTechnique; parts.Add($"technique {bt.phraseTechnique}"); }
                    if (slot.phraseSnare >= 0)
                    { bt.phraseFollowSnare = slot.phraseSnare == 1; parts.Add(bt.phraseFollowSnare ? "follows the snare" : "ignores the snare"); }
                    if (slot.phraseDead >= 0)
                    { bt.phraseDeadNotes = (BasslineCardConfigSO.PhraseDeadNotes)slot.phraseDead; parts.Add($"dead notes {bt.phraseDeadNotes}"); }
                    if (slot.phraseSeed >= 0)
                    { bt.phraseSeed = slot.phraseSeed; parts.Add($"phrase seed {bt.phraseSeed}"); }
                    if (bt.accentFollowSettings?.mode == BasslineCardConfigSO.AccentFollowMode.Phrases ||
                        slot.accentMode == (int)BasslineCardConfigSO.AccentFollowMode.Phrases)
                        Debug.Log($"[MUSICA-1] Bench: «{card.DisplayName}» (bass) phrases {bt.phraseStyle}, " +
                                  $"technique {bt.phraseTechnique}, snare {(bt.phraseFollowSnare ? "yes" : "no")}, " +
                                  $"dead {bt.phraseDeadNotes}, seed {bt.phraseSeed}");
                    if (bt.articulationSchedule != ArticulationSchedule.PerEvent)
                        Debug.Log($"[MUSICA-1] Bench: «{card.DisplayName}» (bass) {bt.articulationSchedule} " +
                                  $"N={bt.articulationPhraseBars}, figure {bt.chordExpression}" +
                                  (bt.chordExpression != ChordExpressionType.Random ? " (fixed: the schedule does nothing)" : ""));
                }
                // [MEL-FIG-BENCH] melody figure: a fresh Settings on the copy (the asset is never touched).
                if (copy is MelodyCardConfigSO mc && MelodyFigOverridden(slot))
                {
                    var st = slot.melFigDefaults ? new MelodyFigurePlanner.Settings()
                           : (mc.figureSettings ?? new MelodyFigurePlanner.Settings()).Clone();
                    foreach (var tok in (slot.melFig ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        int eq = tok.IndexOf('=');
                        string why = eq <= 0 ? $"fig.{tok}: no value"
                                   : TrySetFigField(st, tok.Substring(0, eq), tok.Substring(eq + 1), out var w) ? null : w;
                        if (why != null) info.Add($"⚠ «{card.DisplayName}»: {why} (ignored).");
                    }
                    mc.figureSettings = st;
                    // [V7] listen to the band: a copy of the card's block, then the recipe's fields.
                    if (!string.IsNullOrEmpty(slot.melLis))
                    {
                        var ls = mc.listen != null
                            ? JsonUtility.FromJson<MelodyListenSettings>(JsonUtility.ToJson(mc.listen))
                            : new MelodyListenSettings();
                        foreach (var tok in slot.melLis.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            int eq = tok.IndexOf('=');
                            string why = eq <= 0 ? $"lis.{tok}: no value"
                                       : TrySetLisField(ls, tok.Substring(0, eq), tok.Substring(eq + 1), out var w) ? null : w;
                            if (why != null) info.Add($"⚠ «{card.DisplayName}»: {why} (ignored).");
                        }
                        mc.listen = ls;
                        Debug.Log($"[V7-LISTEN] Bench: «{card.DisplayName}» listen={ls.mode} push={ls.pushWithBand} " +
                                  $"band={ls.bandHits} breathe={ls.breatheInFills}@{ls.breatheChance} turns={ls.turnsWithBass} " +
                                  $"magnet={ls.magnet} hold={ls.holdOnCrash} kick={ls.anticipateKick} snare={ls.dodgeSnare}");
                    }
                    if (slot.melFigSeedSet) mc.figureSeed = slot.melFigSeed;
                    if (slot.melFigVary >= 0) mc.figureVaryPerSong = slot.melFigVary == 1;
                    if (mc.melodyMode != MelodyCardConfigSO.MelodyMode.Figure)
                    {
                        mc.melodyMode = MelodyCardConfigSO.MelodyMode.Figure;
                        parts.Add("Figure mode (the card is Procedural)");
                    }
                    if (mc.patternOverride != null)
                        info.Add($"⚠ «{card.DisplayName}» has a patternOverride ({mc.patternOverride.name}): it wins, the figure overrides are not heard.");
                    parts.Add("figure " + MelodyFigSummary(slot));
                    Debug.Log($"[MEL-FIG-BENCH] Bench: «{card.DisplayName}» figure={st.figure} density={st.density} " +
                              $"seed={mc.figureSeed} varyPerSong={mc.figureVaryPerSong} · {MelodyFigSummary(slot)}");
                }
                if (copy is BasslineCardConfigSO bs && slot.accentMode >= 0)
                {
                    bs.accentFollowSettings ??= new AccentFollowSettings();
                    bs.accentFollowSettings.mode = (BasslineCardConfigSO.AccentFollowMode)slot.accentMode;
                    parts.Add($"accent follow {ModeName(bs.accentFollowSettings.mode)}");
                }
                entry.styleBundle = copy;
                if (parts.Count > 0)
                    info.Add($"{target.CharacterName}: «{card.DisplayName}» with {string.Join(" and ", parts)} (this render only).");
            }
        }

        // [D12] La escucha en palabras.
        private static string ListenLine(AccentFollowReadback r)
        {
            if (r == null || r.settings == null) return null;
            var s = r.settings;
            var sb = new StringBuilder("accent follow: ");
            if (r.fromRandom) sb.Append("🎲 ");
            sb.Append(ModeName(s.mode));
            if (!r.heard) return sb.Append(", but the drums publish no accents (sounds like Off)").ToString();
            if (s.stabBeats > 0f) sb.Append($" · stab {Beats(s.stabBeats)}");
            if ((s.lanes & AccentLanes.All) != AccentLanes.All) sb.Append($" · {LanesName(s.lanes)}");
            if (s.fullChordOnAccent) sb.Append(" · full chord");
            if (s.fillEntryHit || s.fillCloseHit)
                sb.Append(" · fill: ").Append(s.fillEntryHit && s.fillCloseHit ? "entry + close"
                                               : s.fillEntryHit ? "entry" : "close");
            sb.Append($" · {r.accents} accents → {r.attacks} new hits");
            if (r.gapHits > 0) sb.Append($" ({r.gapHits} in gaps)");
            sb.Append($", {r.reinforced} reinforced");
            if (r.claimed > 0) sb.Append($" · {r.claimed} already claimed by another track");
            return sb.ToString();
        }

        private static string Beats(float b) =>
            Mathf.Approximately(b, .5f) ? "½" : Mathf.Approximately(b, .25f) ? "¼" : b.ToString("0.##");

        private static string LanesName(AccentLanes l)
        {
            var n = new List<string>();
            if ((l & AccentLanes.Kick) != 0) n.Add("kick");
            if ((l & AccentLanes.Snare) != 0) n.Add("snare");
            if ((l & AccentLanes.Toms) != 0) n.Add("toms");
            if ((l & AccentLanes.Cymbals) != 0) n.Add("cymbals");
            if ((l & AccentLanes.HiHat) != 0) n.Add("hi-hat");
            if ((l & AccentLanes.Percussion) != 0) n.Add("percussion");
            return n.Count == 0 ? "no lane" : string.Join(" + ", n);
        }

        // [D12] Receta para apuntar, en el mismo formato que «📥 Pegar receta» lee:
        //   chords expr=Bossa mode=Attacks thr=0.35 ...   # TEST Chords · semilla 885861 · 126 BPM
        private static string Recipe(AccentFollowReadback r, TrackRole role, TrackStyleBundleSO style,
            string card, int seed, int bpm)
        {
            if (r == null || r.settings == null || !r.heard) return null;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new StringBuilder(role == TrackRole.Bassline ? "bass" : "chords");
            if (style is BackingCardConfigSO bc)
            {
                sb.Append($" expr={bc.chordExpression}");
                if (bc.chordExpression.ToString().StartsWith("Arpeggio")) sb.Append($" rate={bc.arpeggioRate}");
                // [WH-1a] only when the line planner is on (older recipes stay identical).
                var vl = bc.voiceLeadingOverride;
                if (vl != null && vl.enableVoiceLeading && vl.lineMode)
                    sb.Append(" lines=").Append(vl.lineAnchorOnTop ? "top" : vl.lineDoubleAnchor ? "double"
                        : vl.lineAllowSeconds ? "seconds" : vl.lineKeepRoot ? "root"
                        : vl.lineLowRegister ? "low" : "on");
                // [WH-1b] only when the harmonic-rhythm block is on.
                var hrc = bc.harmonicRhythm;
                if (hrc != null && hrc.IsActive)
                {
                    sb.Append(string.Format(inv, " push={0} restrike={1} breath={2} pushdens={3:0.##}",
                        PushTokens[(int)hrc.anticipation], OnOff[hrc.restrike ? 1 : 0],
                        BreathTokens[(int)hrc.breath], hrc.density));
                    if (hrc.lead != HarmonicRhythmSettings.Lead.Off)   // [WH-1d]
                        sb.Append($" lead={LeadTokens[(int)hrc.lead]} leadevery={LeadEveryTokens[(int)hrc.leadEvery]}");
                }
                if (bc.chordExpression == ChordExpressionType.Random)
                {
                    sb.Append($" sched={bc.articulationSchedule}");
                    if (bc.articulationSchedule == ArticulationSchedule.HoldThenTurn ||
                        bc.articulationSchedule == ArticulationSchedule.Random) sb.Append($" phrase={bc.articulationPhraseBars}");
                    else if (bc.articulationSchedule == ArticulationSchedule.AlternateBars) sb.Append($" every={bc.articulationAlternateEvery}");
                }
            }
            else if (style is BasslineCardConfigSO bb)
            {
                sb.Append($" expr={bb.chordExpression} tone={bb.arpeggioToneMode}");
                if (!bb.followHarmonicRhythm) sb.Append(" hrfollow=off");   // [WH-1b]
                if (bb.answer != null)                                        // [V7x] only what differs from the defaults
                {
                    var ad = new BassAnswerSettings();
                    if (bb.answer.mode != ad.mode) sb.Append($" ans.mode={bb.answer.mode}");
                    if (bb.answer.phrase != ad.phrase) sb.Append($" ans.phrase={bb.answer.phrase}");
                    if (bb.answer.length != ad.length) sb.Append($" ans.length={bb.answer.length}");
                    if (bb.answer.octave != ad.octave) sb.Append($" ans.octave={bb.answer.octave}");
                    if (bb.answer.fills != ad.fills) sb.Append($" ans.fills={bb.answer.fills}");
                    if (bb.answer.velocity != ad.velocity) sb.Append($" ans.velocity={bb.answer.velocity}");
                }
                if (bb.chordExpression == ChordExpressionType.Random)
                {
                    sb.Append($" sched={bb.articulationSchedule}");
                    if (bb.articulationSchedule == ArticulationSchedule.HoldThenTurn ||
                        bb.articulationSchedule == ArticulationSchedule.Random) sb.Append($" phrase={bb.articulationPhraseBars}");
                    else if (bb.articulationSchedule == ArticulationSchedule.AlternateBars) sb.Append($" every={bb.articulationAlternateEvery}");
                }
            }
            sb.Append(" ").Append(BlockTokens(r.settings, inv));
            sb.Append($"   # {card} · seed {seed}{(bpm > 0 ? $" · {bpm} BPM" : "")}{(r.fromRandom ? " · drawn by Random" : "")}");
            return sb.ToString();
        }

        private static string BlockTokens(AccentFollowSettings s, IFormatProvider inv) =>
            string.Format(inv, "mode={0} thr={1:0.##} max={2} stab={3:0.##} lanes={4} boost={5} cut={6} " +
                "fill={7} entry={8} close={9} fullChord={10} fullBoost={11} avoid={12}",
                s.mode, s.threshold, s.maxAttacksPerBar, s.stabBeats,
                (s.lanes & AccentLanes.All) == AccentLanes.All ? "Everything" : s.lanes.ToString().Replace(", ", "+"),
                s.velocityBoost, s.offVelocityCut, s.fillMode,
                s.fillEntryHit ? 1 : 0, s.fillCloseHit ? 1 : 0, s.fullChordOnAccent ? 1 : 0,
                s.fullChordBoost, s.avoidClaimedAccents ? 1 : 0);

        // ── [Claudio 2026-11-20] «📥 Pegar receta»: applies a recipe to the column.
        // Lines (any order, # = comment):
        //   bench  bpm=126 pattern=V4_Bossa progression=V4_Imaj7_vim7
        //   chords expr=Bossa rate=Eighth mode=Attacks thr=0.35 max=2 stab=0 lanes=All ...
        //   bass   mode=Attacks lanes=Kick avoid=1 ...
        // The cards must already be in the column; the recipe only sets the
        // per-render overrides (nothing is written to the cards).
        private readonly Dictionary<string, string> _pasteMsgs = new();

        // [Claudio 2026-11-20] The column's card of that role, or — when there is
        // none — the named card (asset name, default the TEST card) added at the
        // end for the named musician (added to the formation if missing).
        private Slot EnsureSlot(Column c, Func<CardDefinition, bool> isRole, string cardAsset,
            string musicianName, List<string> log)
        {
            var found = c.slots.FirstOrDefault(sl => { var cd = LoadCard(sl.cardGuid); return cd != null && isRole(cd); });
            if (found != null) return found;
            var card = AssetDatabase.FindAssets(cardAsset + " t:CardDefinition")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<CardDefinition>)
                .FirstOrDefault(cd => cd != null && cd.name == cardAsset && isRole(cd));
            if (card == null) { log.Add($"⚠ card «{cardAsset}» not found"); return null; }
            var who = _musicians.FirstOrDefault(m => m.CharacterName == musicianName)
                   ?? _musicians.FirstOrDefault(m => c.lineup.Contains(m.CharacterId) &&
                          c.slots.All(sl => sl.musicianId != m.CharacterId));
            if (who != null && !c.lineup.Contains(who.CharacterId))
            { c.lineup.Add(who.CharacterId); log.Add($"{who.CharacterName} joins the lineup"); }
            var slot = new Slot { cardGuid = GuidOf(card), musicianId = who != null ? who.CharacterId : "" };
            c.slots.Add(slot);
            log.Add($"card «{card.DisplayName}» added{(who != null ? $" to {who.CharacterName}" : "")}");
            return slot;
        }

        private void PasteRecipe(Column c, string text)
        {
            var log = new List<string>();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            // [MUSICA-1b] a terminal copy may wrap a long line: a line that starts
            // with key=value continues the previous one.
            var joined = new List<string>();
            foreach (var raw0 in (text ?? "").Split('\n'))
            {
                var l0 = raw0.Split('#')[0].Trim();
                if (l0.Length == 0) continue;
                var first = l0.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)[0];
                if (first.IndexOf('=') > 0 && joined.Count > 0) joined[joined.Count - 1] += " " + l0;
                else joined.Add(l0);
            }
            foreach (var raw in joined)
            {
                var line = raw.Split('#')[0].Trim();
                if (line.Length == 0) continue;
                var parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                var kind = parts[0].ToLowerInvariant();
                var kv = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var t in parts.Skip(1))
                {
                    int i = t.IndexOf('=');
                    if (i > 0) kv[t.Substring(0, i)] = t.Substring(i + 1);
                }
                string Get(string k) => kv.TryGetValue(k, out var v) ? v : null;

                // [MUSICA-1c] «clear»: the column starts empty (a pasted card= is
                // otherwise ignored when a card of the same role is already there).
                if (kind == "clear")
                {
                    c.slots.Clear(); c.lineup.Clear(); c.bpm = 0; c.connection = 0;
                    log.Add("column cleared");
                    continue;
                }
                if (kind == "bench")
                {
                    if (Get("bpm") is string bpm && int.TryParse(bpm, out var b)) { c.bpm = b; log.Add($"BPM {b}"); }
                    // [MUSICA-1c] «seed=N»: the column's seed (with «B usa la semilla de A», B follows A).
                    if (Get("seed") is string sd && int.TryParse(sd, out var sv)) { c.seed = sv; log.Add($"seed {sv}"); }
                    // [MGP-BAND-CONNECTION-1] «conn=cards|0|1|2|3»: the connection level of this render.
                    if (Get("conn") is string cn)
                    {
                        if (cn.Equals("cards", StringComparison.OrdinalIgnoreCase)) { c.connection = 0; log.Add("connection by cards"); }
                        else if (int.TryParse(cn, out var cl) && cl >= 0 && cl <= 3) { c.connection = cl + 1; log.Add($"connection {cl}"); }
                        else log.Add($"⚠ conn «{cn}» not understood (cards, 0, 1, 2, 3)");
                    }
                    if (Get("pattern") is string pn)
                    {
                        var slot = EnsureSlot(c, cd => RhythmBundleOf(cd) != null, Get("card") ?? "TEST_Rhythm", "Robot C2", log);
                        var pat = pn == "-" ? null : AllAssets<DrumPatternData>().FirstOrDefault(x => x.name == pn);
                        if (slot == null) log.Add("⚠ no rhythm card in the column");
                        else if (pn != "-" && pat == null) log.Add($"⚠ pattern «{pn}» not found");
                        else { slot.forcedPatternGuid = pat == null ? "" : GuidOf(pat); log.Add($"pattern {pn}"); }
                    }
                    if (Get("progression") is string gn)
                    {
                        var slot = EnsureSlot(c, cd => BundleOf<BackingCardConfigSO>(cd, TrackRole.Backing) != null, "TEST_Chords", "Sibi", log);
                        var prog = gn == "-" ? null : AllAssets<ChordProgressionData>().FirstOrDefault(x => x.name == gn);
                        if (slot == null) log.Add("⚠ no chord card in the column");
                        else if (gn != "-" && prog == null) log.Add($"⚠ progression «{gn}» not found (run its ALWTTT ▸ Sesiones tool?)");
                        else { slot.forcedProgressionGuid = prog == null ? "" : GuidOf(prog); log.Add($"progression {gn}"); }
                    }
                    continue;
                }
                // [MUSICA-1c, Claudio 2026-11-22] «melody card=starter_rise_up who=Ziggy»:
                // the melody card enters the column (no per-render overrides yet).
                // [MEL-FIG-BENCH] «melody fig.density=0.45 fig.figure=ZigZag figseed=3 figvary=0
                // figbase=defaults»: the card's figure settings for this render (a copy; the asset
                // is never touched). With fig keys and no card=, the base is TEST_MelodyFigure.
                if (kind == "melody")
                {
                    bool figKeys = kv.Keys.Any(k => k.StartsWith("fig", StringComparison.OrdinalIgnoreCase) ||
                                                    k.StartsWith("lis", StringComparison.OrdinalIgnoreCase));
                    var ms = EnsureSlot(c, cd => BundleOf<MelodyCardConfigSO>(cd, TrackRole.Melody) != null,
                        Get("card") ?? (figKeys ? "TEST_MelodyFigure" : "starter_rise_up"),
                        (Get("who") ?? "Ziggy").Replace("_", " "), log);
                    if (ms == null) { log.Add("⚠ no melody card in the column"); continue; }
                    ClearMelodyOverrides(ms);
                    var mbad = new List<string>();
                    var good = new List<string>();
                    var lgood = new List<string>();
                    var probe = new MelodyFigurePlanner.Settings();
                    var lprobe = new MelodyListenSettings();
                    foreach (var pair in kv)
                    {
                        var k = pair.Key;
                        if (k.StartsWith("fig.", StringComparison.OrdinalIgnoreCase))
                        {
                            var fname = k.Substring(4);
                            if (TrySetFigField(probe, fname, pair.Value, out var why)) good.Add(fname + "=" + pair.Value);
                            else mbad.Add(why);
                        }
                        // [V7] «listen=on|off» and «lis.<field>=<value>» (MelodyListenSettings).
                        else if (k.Equals("listen", StringComparison.OrdinalIgnoreCase))
                        {
                            var lv = pair.Value.ToLowerInvariant();
                            if (lv == "1" || lv == "on" || lv == "true") lgood.Insert(0, "mode=On");
                            else if (lv == "0" || lv == "off" || lv == "false") lgood.Insert(0, "mode=Off");
                            else mbad.Add($"listen={pair.Value}: expected on|off");
                        }
                        else if (k.StartsWith("lis.", StringComparison.OrdinalIgnoreCase))
                        {
                            var lname = k.Substring(4);
                            if (TrySetLisField(lprobe, lname, pair.Value, out var lwhy)) lgood.Add(lname + "=" + pair.Value);
                            else mbad.Add(lwhy);
                        }
                        else if (k.Equals("figseed", StringComparison.OrdinalIgnoreCase))
                        {
                            if (int.TryParse(pair.Value, System.Globalization.NumberStyles.Integer, inv, out var fs))
                            { ms.melFigSeedSet = true; ms.melFigSeed = fs; }
                            else mbad.Add($"figseed={pair.Value}: expected an integer");
                        }
                        else if (k.Equals("figvary", StringComparison.OrdinalIgnoreCase))
                        {
                            var fv = pair.Value.ToLowerInvariant();
                            if (fv == "1" || fv == "on" || fv == "true") ms.melFigVary = 1;
                            else if (fv == "0" || fv == "off" || fv == "false") ms.melFigVary = 0;
                            else if (fv != "card") mbad.Add($"figvary={pair.Value}: expected 0|1");
                        }
                        else if (k.Equals("figbase", StringComparison.OrdinalIgnoreCase))
                        {
                            if (pair.Value.Equals("defaults", StringComparison.OrdinalIgnoreCase)) ms.melFigDefaults = true;
                            else if (!pair.Value.Equals("card", StringComparison.OrdinalIgnoreCase))
                                mbad.Add($"figbase={pair.Value}: expected card|defaults");
                        }
                        else if (!k.Equals("card", StringComparison.OrdinalIgnoreCase) &&
                                 !k.Equals("who", StringComparison.OrdinalIgnoreCase))
                            mbad.Add($"{k}: unknown key");
                    }
                    ms.melFig = string.Join(" ", good);
                    ms.melLis = string.Join(" ", lgood);
                    var msum = MelodyFigSummary(ms);
                    log.Add("melody " + (msum.Length > 0 ? msum : "(card)") +
                            (mbad.Count > 0 ? $" — ⚠ not understood: {string.Join("; ", mbad)}" : ""));
                    continue;
                }
                // [WH-1d] «drums card=TEST_Rhythm who=Robot_C2 pattern=FF_Rock8c kick=add crash=alt hat=mute
                // snare=on openhat=on setup=on leadin=on»: the drum card and how it marks the plan.
                if (kind == "drums")
                {
                    var ds = EnsureSlot(c, cd => RhythmBundleOf(cd) != null,
                        Get("card") ?? "TEST_Rhythm", (Get("who") ?? "Robot C2").Replace("_", " "), log);
                    if (ds == null) { log.Add("⚠ no rhythm card in the column"); continue; }
                    var dbad = new List<string>();
                    void DTok(string k, string[] toks, ref int field)
                    {
                        if (!(Get(k) is string tv)) return;
                        if (tv.Equals("card", StringComparison.OrdinalIgnoreCase)) { field = -1; return; }
                        int ix = Array.FindIndex(toks, tx => tx.Equals(tv, StringComparison.OrdinalIgnoreCase));
                        if (ix < 0) dbad.Add(k); else field = ix;
                    }
                    if (Get("pattern") is string dpn)
                    {
                        var pat = dpn == "-" ? null : AllAssets<DrumPatternData>().FirstOrDefault(x => x.name == dpn);
                        if (dpn != "-" && pat == null) log.Add($"⚠ pattern «{dpn}» not found");
                        else { ds.forcedPatternGuid = pat == null ? "" : GuidOf(pat); log.Add($"pattern {dpn}"); }
                    }
                    DTok("kick", KickTokens, ref ds.drKick);
                    DTok("crash", CrashTokens, ref ds.drCrash);
                    DTok("hat", HatTokens, ref ds.drHat);
                    DTok("snare", OnOff, ref ds.drSnare);
                    DTok("openhat", OnOff, ref ds.drOpenHat);
                    DTok("setup", OnOff, ref ds.drSetup);
                    DTok("leadin", OnOff, ref ds.drLeadIn);
                    if (Get("fills") is string dfi)
                    {
                        if (dfi.Equals("card", StringComparison.OrdinalIgnoreCase)) ds.drFills = -1;
                        else if (int.TryParse(dfi, out var fv) && fv >= 0) ds.drFills = fv;
                        else dbad.Add("fills");
                    }
                    var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                        { "card", "who", "pattern", "kick", "crash", "hat", "snare", "openhat", "setup", "leadin", "fills" };
                    dbad.AddRange(kv.Keys.Where(k => !known.Contains(k)));
                    log.Add("drums " + (DrumMarkSummary(ds).Length > 0 ? DrumMarkSummary(ds) : "(card)") +
                            (dbad.Count > 0 ? $" — ⚠ not understood: {string.Join(", ", dbad)}" : ""));
                    continue;
                }
                if (kind != "chords" && kind != "bass") { log.Add($"⚠ unknown line: «{parts[0]}»"); continue; }

                bool chords = kind == "chords";
                var target = chords
                    ? EnsureSlot(c, cd => BundleOf<BackingCardConfigSO>(cd, TrackRole.Backing) != null,
                        Get("card") ?? "TEST_Chords", Get("who") ?? "Sibi", log)
                    : EnsureSlot(c, cd => BundleOf<BasslineCardConfigSO>(cd, TrackRole.Bassline) != null,
                        Get("card") ?? "TEST_Bass", Get("who") ?? "Conito", log);
                if (target == null) { log.Add($"⚠ no {(chords ? "chord" : "bass")} card in the column"); continue; }
                var card = LoadCard(target.cardGuid);
                var cardBlock = chords
                    ? BundleOf<BackingCardConfigSO>(card, TrackRole.Backing).accentFollowSettings
                    : BundleOf<BasslineCardConfigSO>(card, TrackRole.Bassline).accentFollowSettings;
                var blk = (cardBlock ?? new AccentFollowSettings()).Clone();
                var bad = new List<string>();

                // [MUSICA-1b, PHRASE-SLAP-1] bass Phrases fields
                if (!chords)
                {
                    if (Get("pstyle") is string pst)
                    { if (Enum.TryParse<BasslineCardConfigSO.PhraseStyle>(pst, true, out var v)) target.phraseStyle = (int)v; else bad.Add("pstyle"); }
                    if (Get("ptech") is string pte)
                    { if (Enum.TryParse<BasslineCardConfigSO.PhraseTechnique>(pte, true, out var v)) target.phraseTechnique = (int)v; else bad.Add("ptech"); }
                    if (Get("psnare") is string psn) target.phraseSnare = psn == "1" || psn.Equals("true", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                    if (Get("pdead") is string pde)
                    { if (Enum.TryParse<BasslineCardConfigSO.PhraseDeadNotes>(pde, true, out var v)) target.phraseDead = (int)v; else bad.Add("pdead"); }
                    if (Get("variant") is string pva) target.paletteVariant = pva;
                    if (Get("pseed") is string pse)
                    { if (int.TryParse(pse, out var v) && v >= 0) target.phraseSeed = v; else bad.Add("pseed"); }
                }
                if (Get("inst") is string ins) target.forcedInstrument = ins.Replace("_", " ");
                if (!chords && Get("tone") is string to)
                { if (Enum.TryParse<BasslineCardConfigSO.BassArpeggioToneMode>(to, true, out var tm)) target.bassTone = (int)tm; else bad.Add("tone"); }
                if (Get("expr") is string ex)
                { if (Enum.TryParse<ChordExpressionType>(ex, true, out var e)) target.chordExpression = (int)e; else bad.Add("expr"); }
                // [WH-1a] lines=off | on | top | double | seconds | root | low | card
                // (noseconds = on: no seconds is the default since 2026-11-27; old recipes keep working)
                if (chords && Get("lines") is string li)
                {
                    int k = Array.FindIndex(LineNames, n => n.Equals(li, StringComparison.OrdinalIgnoreCase));
                    if (li.Equals("card", StringComparison.OrdinalIgnoreCase)) target.lineMode = -1;
                    else if (li.Equals("noseconds", StringComparison.OrdinalIgnoreCase)) target.lineMode = 1;
                    else if (k > 0) target.lineMode = k - 1;
                    else bad.Add("lines");
                }
                // [WH-1b] push=off|8|16 restrike=on|off breath=off|16|8 pushdens=0..1 (chords) · hrfollow=on|off (bass); «card» = the card's value
                int Tok(string k, string[] toks, ref int field)
                {
                    if (!(Get(k) is string tv)) return 0;
                    if (tv.Equals("card", StringComparison.OrdinalIgnoreCase)) { field = -1; return 0; }
                    int ix = Array.FindIndex(toks, tx => tx.Equals(tv, StringComparison.OrdinalIgnoreCase));
                    if (ix < 0) { bad.Add(k); return 0; }
                    field = ix; return 1;
                }
                if (chords)
                {
                    Tok("push", PushTokens, ref target.hrPush);
                    Tok("restrike", OnOff, ref target.hrRestrike);
                    Tok("breath", BreathTokens, ref target.hrBreath);
                    Tok("lead", LeadTokens, ref target.hrLead);              // [WH-1d]
                    Tok("leadevery", LeadEveryTokens, ref target.hrLeadEvery);
                    if (Get("pushdens") is string pd)
                    {
                        if (pd.Equals("card", StringComparison.OrdinalIgnoreCase)) target.hrDensity = -1f;
                        else if (float.TryParse(pd, System.Globalization.NumberStyles.Float, inv, out var dv) && dv >= 0f && dv <= 1f) target.hrDensity = dv;
                        else bad.Add("pushdens");
                    }
                }
                else
                {
                    Tok("hrfollow", OnOff, ref target.hrFollow);
                    // [V7x] «ans.<field>=<value>» (BassAnswerSettings); a bass line without them goes back to the card.
                    var agood = new List<string>();
                    var aprobe = new BassAnswerSettings();
                    foreach (var pair in kv)
                    {
                        if (!pair.Key.StartsWith("ans.", StringComparison.OrdinalIgnoreCase)) continue;
                        var aname = pair.Key.Substring(4);
                        if (TrySetField(aprobe, "ans", aname, pair.Value, out var awhy)) agood.Add(aname + "=" + pair.Value);
                        else bad.Add(awhy);
                    }
                    target.bassAns = string.Join(" ", agood);
                }
                if (chords && Get("rate") is string ra)
                { if (Enum.TryParse<ArpeggioRate>(ra, true, out var r)) target.arpeggioRate = (int)r; else bad.Add("rate"); }
                // [MUSICA-1b] sched=HoldThenTurn phrase=4 | sched=AlternateBars every=2
                if (Get("sched") is string sc)
                { if (Enum.TryParse<ArticulationSchedule>(sc, true, out var s)) target.articSchedule = (int)s; else bad.Add("sched"); }
                if (Get("phrase") is string ph)
                { if (int.TryParse(ph, out var n) && n >= 2) target.articPhraseBars = n; else bad.Add("phrase"); }
                if (Get("every") is string ev)
                { if (int.TryParse(ev, out var n) && n >= 1) target.articAlternateEvery = n; else bad.Add("every"); }
                if (Get("mode") is string mo)
                {
                    if (Enum.TryParse<BasslineCardConfigSO.AccentFollowMode>(mo, true, out var m)) { target.accentMode = (int)m; blk.mode = m; }
                    else bad.Add("mode");
                }
                float F(string k, float d) => Get(k) is string v && float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out var f) ? f : d;
                int I(string k, int d) => Get(k) is string v && int.TryParse(v, out var n) ? n : d;
                bool B(string k, bool d) => Get(k) is string v ? v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase) : d;
                blk.threshold = Mathf.Clamp(F("thr", blk.threshold), .05f, 1f);
                blk.maxAttacksPerBar = I("max", blk.maxAttacksPerBar);
                blk.stabBeats = F("stab", blk.stabBeats);
                blk.velocityBoost = I("boost", blk.velocityBoost);
                blk.offVelocityCut = I("cut", blk.offVelocityCut);
                blk.fillEntryHit = B("entry", blk.fillEntryHit);
                blk.fillCloseHit = B("close", blk.fillCloseHit);
                blk.fullChordOnAccent = B("fullChord", blk.fullChordOnAccent);
                blk.fullChordBoost = I("fullBoost", blk.fullChordBoost);
                blk.avoidClaimedAccents = B("avoid", blk.avoidClaimedAccents);
                if (Get("fill") is string fi)
                { if (Enum.TryParse<BasslineCardConfigSO.AccentFillMode>(fi, true, out var f)) blk.fillMode = f; else bad.Add("fill"); }
                if (Get("lanes") is string la)
                {
                    var name = la.Equals("Everything", StringComparison.OrdinalIgnoreCase) ? "All" : la.Replace("+", ",");
                    if (Enum.TryParse<AccentLanes>(name, true, out var l)) blk.lanes = l; else bad.Add("lanes");
                }
                // [MUSICA-1b] only «cambiados» when the recipe carries block tokens.
                string[] blockKeys = { "thr", "max", "stab", "boost", "cut", "entry", "close",
                                       "fullChord", "fullBoost", "avoid", "fill", "lanes" };
                if (blockKeys.Any(k => kv.ContainsKey(k)))
                {
                    target.accentBlock = blk;
                    target.accentCustom = true;
                }
                log.Add($"{(chords ? "chords" : "bass")} «{card.DisplayName}»" +
                        (bad.Count > 0 ? $" (⚠ not understood: {string.Join(", ", bad)})" : ""));
            }
            var msg = log.Count == 0 ? "The clipboard holds no recipe (bench / chords / bass lines)."
                                       : "Recipe applied: " + string.Join(" · ", log);
            _pasteMsgs[c.label] = msg;
            Debug.Log($"{Tag} {c.label}: {msg}");
        }

        // Forced patterns keyed like the gig's tracks. A later card that replaces
        // the same musician's rhythm track replaces (or clears) its override.
        private Dictionary<MusicianTrackKey, PatternDataSO> ForcedPatterns(
            Column c, List<CardBenchModel.Play> plays, List<string> info)
        {
            var dict = new Dictionary<MusicianTrackKey, PatternDataSO>();
            int pi = 0;
            foreach (var slot in c.slots)
            {
                var card = LoadCard(slot.cardGuid);
                if (card == null) continue;
                // ResolvePlays keeps slot order and skips only cards it rejects.
                while (pi < plays.Count && plays[pi].card != card) pi++;
                if (pi >= plays.Count) break;
                var target = plays[pi].target;
                pi++;
                if (target == null) continue;
                if (BundleOf<BackingCardConfigSO>(card, TrackRole.Backing) != null)
                {
                    // [MGP-COMP-ACCENT-2 / D13] progresión forzada para una carta de acordes.
                    var bkey = new MusicianTrackKey(target.CharacterId, TrackRole.Backing);
                    var prog = Load<ChordProgressionData>(slot.forcedProgressionGuid);
                    if (prog != null)
                    {
                        dict[bkey] = prog;
                        info.Add($"{target.CharacterName}: forced progression {prog.name} (no draw).");
                    }
                    else dict.Remove(bkey);
                    continue;
                }
                if (RhythmBundleOf(card) == null) continue;
                var key = new MusicianTrackKey(target.CharacterId, TrackRole.Rhythm);
                var forced = Load<DrumPatternData>(slot.forcedPatternGuid);
                if (forced != null)
                {
                    dict[key] = forced;
                    info.Add($"{target.CharacterName}: forced pattern {forced.name} (no draw).");
                }
                else dict.Remove(key);
            }
            return dict;
        }

        private List<CardBenchModel.Play> ResolvePlays(Column c, List<string> notes)
        {
            var lineup = _musicians.Where(m => c.lineup.Contains(m.CharacterId)).ToList();
            var plays = new List<CardBenchModel.Play>();
            foreach (var slot in c.slots)
            {
                var card = LoadCard(slot.cardGuid);
                if (card == null) continue;
                var comp = card.CompositionPayload;
                MusicianCharacterData target = null;

                if (card.RequiresFixedPerformer)
                {
                    target = lineup.FirstOrDefault(m => m.CharacterType == card.FixedPerformerType);
                    if (target == null)
                    {
                        notes.Add($"«{card.DisplayName}»: played by {card.FixedPerformerType}, who is not " +
                                  "in the lineup (unplayable in the gig).");
                        continue;
                    }
                    if (!string.IsNullOrEmpty(slot.musicianId) && slot.musicianId != target.CharacterId)
                        notes.Add($"«{card.DisplayName}»: has a fixed performer, {target.CharacterName}.");
                }
                else if (comp != null && comp.RequiresMusicianTarget)
                {
                    target = lineup.FirstOrDefault(m => m.CharacterId == slot.musicianId);
                    if (target == null)
                    {
                        target = lineup.FirstOrDefault();
                        if (target != null)
                            notes.Add($"«{card.DisplayName}»: no musician chosen; {target.CharacterName} plays it.");
                    }
                }
                plays.Add(new CardBenchModel.Play(card, target));
            }
            return plays;
        }

        // ════════════════════════════════════════════════════════════════════
        // Playback (Maestro, edit mode)
        // ════════════════════════════════════════════════════════════════════
        private void Play(char id, double positionMs)
        {
            var r = id == 'A' ? _ra : _rb;
            if (r?.bytes == null) return;
            StopVoice();
            byte[] bytes = r.bytes;
            // [BATERIA-SOLO-1] Maestro in edit mode ignores the CC7 = 0 that silences the
            // metronome (the gig mutes it through MPTK_Channels instead), so the bench played
            // its D5/D#5 clicks. Playback only: r.bytes (hash, .mid, gig comparison) keep it.
            if (!_s.metronome) bytes = WithoutChannel(bytes, MidiGenerator.MetronomeChannel);
            if (_withVoice)
            {
                if (r.voiceClip == null) RenderVoice(r);
                if (r.voiceClip == null)
                {
                    ShowNotification(new GUIContent("No voice: " + (r.voiceInfo ?? "see the console")));
                    _withVoice = false;
                }
                else
                {
                    // [MUSICA-1c] From `bytes`, not r.bytes: starting again from r.bytes put the
                    // metronome back, and its D5/D#5 clicks sounded only with the voice.
                    bytes = WithoutChannel(bytes, r.melodyChannel);
                    EnsureVoiceSource();
                    _voicePending = true;
                }
            }
            try
            {
                _lib ??= new MidiEditorLib("CardBench_MidiPlayer");
                var mp = _lib.MidiPlayer;
                if (!mp.MPTK_SoundFont.IsReady)
                {
                    ShowNotification(new GUIContent("Loading the soundfont… press ▶ again in a moment."));
                    return;
                }
                mp.MPTK_Stop();
                _lib.PlayAudioSource();
                // [MGP-BENCH-1] MPTK_Play(byte[]) schedules its coroutine on
                // Segment.RealtimeUpdate, which never ticks outside Play mode
                // (silence in the editor). Same steps, on EditorUpdate — the
                // segment Maestro's own MPTK_Play() uses when !isPlaying.
                mp.MPTK_InitSynth();
                mp.MPTK_StartSequencerMidi();
                Routine.RunCoroutine(mp.ThreadCorePlay(bytes), Segment.EditorUpdate);
                _pendingSeekMs = positionMs;
                _playStartedAt = EditorApplication.timeSinceStartup;
                _playing = id;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Card Bench",
                    "Maestro couldn't play in the editor. Use «Export .mid».\n\n" + ex.Message, "OK");
            }
        }

        private void Toggle()
        {
            double pos = 0;
            if (_playing != '\0' && _lib?.MidiPlayer != null) pos = _lib.MidiPlayer.MPTK_Position;
            Play(_playing == 'A' ? 'B' : 'A', pos);
        }

        private void StopPlayback()
        {
            if (_lib?.MidiPlayer != null) _lib.MidiPlayer.MPTK_Stop();
            _playing = '\0';
            StopVoice();
        }

        // ════════════════════════════════════════════════════════════════════
        // [VOZ-3] Voice: offline render of the singer v8, played next to Maestro
        // ════════════════════════════════════════════════════════════════════
        private void StopVoice()
        {
            _voicePending = false;
            if (_voiceSrc != null) _voiceSrc.Stop();
        }

        private void EnsureVoiceSource()
        {
            if (_voiceSrc != null) return;
            _voiceGo = new GameObject("CardBench_Voice") { hideFlags = HideFlags.HideAndDontSave };
            _voiceSrc = _voiceGo.AddComponent<AudioSource>();
            _voiceSrc.playOnAwake = false; _voiceSrc.spatialBlend = 0f;
        }

        private void LoadSinger()
        {
            if (_singerProfile != null && !string.IsNullOrEmpty(_singerId)) return;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(SingerPrefab);
            var dir = go != null ? go.GetComponentInChildren<ALWTTT.Music.Voice.SingerVoiceDirector>(true) : null;
            if (dir == null) return;
            var so = new SerializedObject(dir);
            _singerId = so.FindProperty("musicianId")?.stringValue;
            _singerProfile = so.FindProperty("profile")?.objectReferenceValue as ALWTTT.Music.Voice.VoiceProfileSO;
        }

        /// <summary>The voice palette of the singer's melody card in part A (CompositionSession.CollectVoicePalettes).</summary>
        private ALWTTT.Music.Voice.VoiceStylePaletteSO SingerPalette(ALWTTT.UI.SongCompositionUI.PartEntry part0)
        {
            LoadSinger();
            if (part0 == null || string.IsNullOrEmpty(_singerId)) return null;
            foreach (var tr in part0.tracks)
            {
                if (tr == null || tr.musicianId != _singerId) continue;
                if (tr.role != TrackRole.Melody && tr.role != TrackRole.Lead) continue;
                var pal = tr.sourceCardDefinition != null ? tr.sourceCardDefinition.CompositionPayload?.TrackAction?.voicePalette : null;
                if (pal != null) return pal;
            }
            return null;
        }

        private void RenderVoice(Result r)
        {
            LoadSinger();
            r.voiceClip = null; r.voiceSamples = null;
            if (string.IsNullOrEmpty(_singerId)) { r.voiceInfo = $"SingerVoiceDirector not found in {SingerPrefab}."; return; }
            byte[] stem = null;
            if (r.stems != null)
                foreach (var wanted in new[] { TrackRole.Melody, TrackRole.Lead })
                {
                    foreach (var kv in r.stems)
                        if (kv.Key.MusicianId == _singerId && kv.Key.Role == wanted && kv.Value != null && kv.Value.Length > 0)
                        { stem = kv.Value; break; }
                    if (stem != null) break;
                }
            if (stem == null) { r.voiceInfo = $"part A has no melody from the singer (musicianId {_singerId})."; return; }

            string source;
            ALWTTT.Music.Voice.VoiceProfileSO profile;
            var picked = r.singerPalette != null ? r.singerPalette.Pick(r.seed, 0) : null;
            if (_voiceOverride != null) { profile = _voiceOverride; source = "picked in the bench"; }
            else if (picked != null) { profile = picked; source = "palette " + r.singerPalette.name; }
            else { profile = _singerProfile; source = "prefab profile"; }
            if (profile == null) { r.voiceInfo = "no voice profile."; return; }
            if (profile.engine != ALWTTT.Music.Voice.VoiceProfileSO.SingerEngine.V8_Workshop)
            { r.voiceInfo = $"{profile.name} uses the V7 engine: the bench only sings V8."; return; }

            int sr = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var samples = ALWTTT.Music.Voice.SingerVoice.RenderV8Offline(stem, r.bpm, r.timeSig, profile, r.seed, 0, sr,
                out var prep, out string err);
            sw.Stop();
            if (samples == null) { r.voiceInfo = "render failed: " + err; Debug.LogWarning($"[VOZ-3] Bench: {err}"); return; }
            float peak = 0f; foreach (var x in samples) peak = Mathf.Max(peak, Mathf.Abs(x));
            var clip = AudioClip.Create($"voice_{profile.name}", samples.Length, 1, sr, false);
            clip.SetData(samples, 0);
            r.voiceClip = clip; r.voiceSamples = samples; r.voiceProfile = profile;
            r.melodyChannel = FirstNoteChannel(stem);
            double audioSec = (double)samples.Length / sr;
            r.voiceInfo = $"{profile.name} [{source}] · {prep.Notes.Length} notes · {audioSec:0.0} s in {sw.ElapsedMilliseconds} ms";
            Debug.Log($"[VOZ-3] Bench ▶ with voice: profile={profile.name} [{source}], bank={prep.BankInfo}, seed={r.seed}, " +
                      $"bpm={r.bpm}, notes={prep.Notes.Length}, phraseEnds={prep.PhraseEnds}, sr={sr}, " +
                      $"render {sw.ElapsedMilliseconds} ms for {audioSec:0.0} s ({100.0 * sw.Elapsed.TotalSeconds / audioSec:0.0} % of real time), " +
                      $"peak {peak:0.000}, muted channel {r.melodyChannel}" +
                      (prep.OctaveShift != 0 ? $", range {(prep.OctaveShift > 0 ? "+" : "")}{12 * prep.OctaveShift}" : "") +
                      (prep.Lexicon != null ? $", lexicon=[{string.Join(" ", prep.Lexicon)}]" : "") + $"\n  sings: {prep.Sung()}");
        }

        private static int FirstNoteChannel(byte[] stem)
        {
            try
            {
                using var ms = new MemoryStream(stem);
                foreach (var tc in MidiFile.Read(ms).GetTrackChunks())
                    foreach (var e in tc.Events)
                        if (e is NoteOnEvent on && on.Velocity > 0) return on.Channel;
            }
            catch (Exception ex) { Debug.LogWarning("[VOZ-3] Bench: couldn't read the melody channel: " + ex.Message); }
            return -1;
        }

        /// <summary>The merged bytes without the singer's channel notes (the gig mutes that channel).</summary>
        private static byte[] WithoutChannel(byte[] bytes, int channel)
        {
            if (channel < 0) return bytes;
            try
            {
                using var ms = new MemoryStream(bytes);
                var f = MidiFile.Read(ms);
                foreach (var tc in f.GetTrackChunks())
                    tc.Events.RemoveNotes(n => n.Channel == channel);   // keeps the other events' timing
                using var o = new MemoryStream();
                f.Write(o);
                return o.ToArray();
            }
            catch (Exception ex) { Debug.LogWarning($"[VOZ-3] Bench: couldn't remove channel {channel}: " + ex.Message); return bytes; }
        }

        private void ExportVoiceWav(Result r, char id)
        {
            if (r?.bytes == null) return;
            if (r.voiceSamples == null) RenderVoice(r);
            if (r.voiceSamples == null) { ShowNotification(new GUIContent("No voice: " + (r.voiceInfo ?? "see the console"))); return; }
            var dir = Path.Combine(Application.persistentDataPath, "CardBench");
            Directory.CreateDirectory(dir);
            var path = EditorUtility.SaveFilePanel("Export the voice (.wav)", dir,
                $"voice_{id}_{r.voiceProfile.name}_s{r.seed}.wav", "wav");
            if (string.IsNullOrEmpty(path)) return;
            WriteWav(path, r.voiceSamples, r.voiceClip.frequency);
            Debug.Log($"[VOZ-3] Bench: voice exported {path} ({r.voiceSamples.Length} samples @ {r.voiceClip.frequency} Hz, {r.voiceProfile.name}).");
            EditorUtility.RevealInFinder(path);
        }

        /// <summary>32-bit float mono WAV (format 3): the samples exactly, for parity checks.</summary>
        private static void WriteWav(string path, float[] samples, int sr)
        {
            using var fs = new FileStream(path, FileMode.Create);
            using var w = new BinaryWriter(fs);
            int dataBytes = samples.Length * 4;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + dataBytes); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)3); w.Write((short)1);
            w.Write(sr); w.Write(sr * 4); w.Write((short)4); w.Write((short)32);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(dataBytes);
            foreach (var x in samples) w.Write(x);
        }

        // ════════════════════════════════════════════════════════════════════
        // Export and parity
        // ════════════════════════════════════════════════════════════════════
        private void Export(Result r, char id, int seed)
        {
            if (r?.bytes == null) return;
            var dir = Path.Combine(Application.persistentDataPath, "CardBench");
            Directory.CreateDirectory(dir);
            var path = EditorUtility.SaveFilePanel("Export .mid", dir,
                $"bench_{id}_s{seed}_{r.hash}.mid", "mid");
            if (string.IsNullOrEmpty(path)) return;
            File.WriteAllBytes(path, r.bytes);
            Debug.Log($"{Tag} Exported {path}");
            EditorUtility.RevealInFinder(path);
        }

        private void CompareWithDump(Result r)
        {
            var dir = Path.Combine(Application.persistentDataPath, "MidiDumps");
            var path = EditorUtility.OpenFilePanel("Gig dump (DevDumpMidi)",
                Directory.Exists(dir) ? dir : Application.persistentDataPath, "mid");
            if (string.IsNullOrEmpty(path)) return;
            var dump = File.ReadAllBytes(path);
            string msg = r.bytes.SequenceEqual(dump)
                ? "IDENTICAL: the bench gives the same bytes as the gig."
                : "DIFFERENT.\n\n" + DescribeDiff(r.bytes, dump);
            Debug.Log($"{Tag} Parity with {Path.GetFileName(path)}: {msg}");
            EditorUtility.DisplayDialog("Parity with the gig", msg, "OK");
        }

        /// <summary>Per-chunk comparison of timed events: where the two files part ways.</summary>
        private static string DescribeDiff(byte[] bench, byte[] gig)
        {
            try
            {
                List<List<string>> Events(byte[] b)
                {
                    using var ms = new MemoryStream(b);
                    return MidiFile.Read(ms).GetTrackChunks()
                        .Select(ch => ch.GetTimedEvents().Select(e => $"{e.Time}: {e.Event}").ToList())
                        .ToList();
                }
                var a = Events(bench); var g = Events(gig);
                var sb = new StringBuilder();
                sb.AppendLine($"Tracks: bench {a.Count}, gig {g.Count}.");
                int lines = 0;
                for (int i = 0; i < Math.Max(a.Count, g.Count) && lines < 8; i++)
                {
                    var ea = i < a.Count ? a[i] : new List<string>();
                    var eg = i < g.Count ? g[i] : new List<string>();
                    if (ea.SequenceEqual(eg)) continue;
                    int k = 0;
                    while (k < ea.Count && k < eg.Count && ea[k] == eg[k]) k++;
                    sb.AppendLine($"Track {i}: {ea.Count} vs {eg.Count} events; first difference at {k}:");
                    sb.AppendLine($"  bench: {(k < ea.Count ? ea[k] : "(end)")}");
                    sb.AppendLine($"  gig:   {(k < eg.Count ? eg[k] : "(end)")}");
                    lines++;
                }
                if (lines == 0) sb.AppendLine("The events match; only the header or the track order differs.");
                return sb.ToString();
            }
            catch (Exception ex) { return $"Couldn't read a file: {ex.Message}"; }
        }

        // ════════════════════════════════════════════════════════════════════
        // Decks
        // ════════════════════════════════════════════════════════════════════
        [Serializable] private class DeckJson { public string name; public string[] cards; }

        private void LoadDeck(Column c)
        {
            DeckJson parsed = null;
            try { parsed = JsonUtility.FromJson<DeckJson>(c.deckJson ?? ""); } catch { }
            if (parsed?.cards == null || parsed.cards.Length == 0)
            { EditorUtility.DisplayDialog("Card Bench", "The JSON has no cards.", "OK"); return; }

            // Same lookup as GigManager.ApplyDevFixedDeckIfConfigured: Id first, then name.
            var all = AssetDatabase.FindAssets("t:CardDefinition")
                .Select(g => AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(d => d != null).ToList();
            var skipped = new List<string>();
            c.slots.Clear();
            foreach (var raw in parsed.cards)
            {
                var key = (raw ?? "").Trim();
                if (key.Length == 0) continue;
                var def = all.FirstOrDefault(d => d.Id == key)
                       ?? all.FirstOrDefault(d => string.Equals(d.DisplayName, key, StringComparison.OrdinalIgnoreCase));
                if (def == null) { skipped.Add(key); continue; }
                c.slots.Add(new Slot { cardGuid = GuidOf(def) });
            }
            SaveState();
            if (skipped.Count > 0)
                EditorUtility.DisplayDialog("Card Bench",
                    "Not found: " + string.Join(", ", skipped), "OK");
        }

        // ── Card pools and labels ─────────────────────────────────────────
        private List<CardDefinition> _allCards = new();
        private readonly Dictionary<string, List<CardDefinition>> _poolCache = new();

        /// <summary>Cards this musician can play: fixed to its type, any-musician
        /// cards, and its catalog entries.</summary>
        private List<CardDefinition> PoolFor(MusicianCharacterData m)
        {
            if (_poolCache.TryGetValue(m.CharacterId, out var cached)) return cached;
            var catalog = new HashSet<CardDefinition>(
                m.CardCatalog?.Entries?.Where(e => e?.card != null).Select(e => e.card)
                ?? Enumerable.Empty<CardDefinition>());
            var pool = _allCards.Where(cd =>
                    catalog.Contains(cd)
                    || cd.CanBePlayedByAnyMusician
                    || (cd.RequiresFixedPerformer && cd.FixedPerformerType == m.CharacterType))
                .ToList();
            _poolCache[m.CharacterId] = pool;
            return pool;
        }

        private static string CardName(CardDefinition cd)
            => string.IsNullOrEmpty(cd.DisplayName) ? cd.name : cd.DisplayName;

        private static string RoleLabel(TrackRole r) => r switch
        {
            TrackRole.Rhythm => "Rhythm",
            TrackRole.Bassline => "Bass",
            TrackRole.Backing => "Chords",
            TrackRole.Melody => "Melody",
            TrackRole.Harmony => "Harmony",
            _ => r.ToString()
        };

        /// <summary>"[C·Bajo] Nombre  −1★ +2★". Finisher: no such flag in the
        /// card data yet (COMBOS-1); add the tag when it exists.</summary>
        private static string CardLabel(CardDefinition cd)
        {
            string tag;
            if (cd.IsComposition)
            {
                var cp = cd.CompositionPayload;
                tag = cp.PrimaryKind == CardPrimaryKind.Track && cp.TrackAction != null
                    ? "C·" + RoleLabel(cp.TrackAction.role)
                    : cp.PrimaryKind == CardPrimaryKind.Part ? "C·Part" : "C";
            }
            else tag = cd.IsAction ? "A" : "?";
            var sb = new StringBuilder($"[{tag}] {CardName(cd)}");
            if (cd.InspirationCost > 0) sb.Append($"  −{cd.InspirationCost}★");
            if (cd.InspirationGenerated > 0) sb.Append($"  +{cd.InspirationGenerated}★");
            return sb.ToString();
        }

        /// <summary>Popup path: submenu by kind ('/' in names would open submenus).</summary>
        private static string CardMenuPath(CardDefinition cd, bool foreign)
        {
            string group = cd.IsComposition ? "Composition" : cd.IsAction ? "Action" : "Other";
            string label = CardLabel(cd).Replace('/', '∕');
            return foreign ? $"(not this musician's) {label}" : $"{group}/{label}";
        }

        /// <summary>One random Track composition card per lineup musician, with
        /// no role repeated, musician set explicitly.</summary>
        private void RandomizeCards(Column c, List<MusicianCharacterData> lineup)
        {
            var rng = new System.Random();
            var usedRoles = new HashSet<TrackRole>();
            c.slots.Clear();
            foreach (var m in lineup.OrderBy(_ => rng.Next()))
            {
                var options = PoolFor(m).Where(cd => cd.IsComposition
                        && cd.CompositionPayload.PrimaryKind == CardPrimaryKind.Track
                        && cd.CompositionPayload.TrackAction != null
                        && !usedRoles.Contains(cd.CompositionPayload.TrackAction.role))
                    .ToList();
                if (options.Count == 0) continue;
                var pick = options[rng.Next(options.Count)];
                usedRoles.Add(pick.CompositionPayload.TrackAction.role);
                c.slots.Add(new Slot { cardGuid = GuidOf(pick), musicianId = m.CharacterId });
            }
            // Play order: rhythm first, like a band counting in.
            c.slots = c.slots.OrderBy(s => (int)LoadCard(s.cardGuid).CompositionPayload.TrackAction.role).ToList();
            GUIUtility.ExitGUI();
        }

        private void LoadDeckFromDevSettings(Column c)
        {
            var guid = AssetDatabase.FindAssets("t:GigDevSettingsSO").FirstOrDefault();
            var dev = guid != null
                ? AssetDatabase.LoadAssetAtPath<GigDevSettingsSO>(AssetDatabase.GUIDToAssetPath(guid)) : null;
            if (dev == null) { EditorUtility.DisplayDialog("Card Bench", "No GigDevSettings found.", "OK"); return; }
            c.deckJson = dev.FixedDeckJson;
            if (dev.UsePinnedSongSeed) c.seed = dev.PinnedSongSeed;
            LoadDeck(c);
        }

        // ════════════════════════════════════════════════════════════════════
        // Assets and state
        // ════════════════════════════════════════════════════════════════════
        private void ResolveAssets(bool fromPrefabs = false)
        {
            _musicians = AssetDatabase.FindAssets("t:MusicianCharacterData")
                .Select(g => AssetDatabase.LoadAssetAtPath<MusicianCharacterData>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(m => m != null && !string.IsNullOrEmpty(m.CharacterId))
                .GroupBy(m => m.CharacterId).Select(g => g.First())
                .OrderBy(m => m.CharacterName, StringComparer.Ordinal).ToList();

            _allCards = AssetDatabase.FindAssets("t:CardDefinition")
                .Select(g => AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(cd => cd != null)
                .OrderBy(cd => cd.IsComposition ? 0 : 1)
                .ThenBy(cd => CardName(cd), StringComparer.Ordinal).ToList();
            _poolCache.Clear();

            if (!fromPrefabs)
            {
                _config = Load<MidiGenPlayConfig>(_s.configGuid);
                _palette = Load<ChordProgressionPaletteSO>(_s.paletteGuid);
                _mix = Load<MixGainProfileSO>(_s.mixGuid);
                _glossary = Load<ConceptGlossarySO>(_s.glossaryGuid);
            }
            if (fromPrefabs || _config == null)
            {
                _config = PrefabField<MidiGenPlayConfig>(MusicManagerPrefab, typeof(MidiMusicManager), "settings");
                _palette = PrefabField<ChordProgressionPaletteSO>(MusicManagerPrefab, typeof(MidiMusicManager), "defaultProgressionPalette");
                _mix = PrefabField<MixGainProfileSO>(GigManagerPrefab, typeof(GigManager), "mixGainProfile");
                _glossary = PrefabField<ConceptGlossarySO>(TooltipManagerPrefab, typeof(TooltipManager), "conceptGlossary");
            }
            if (_s.a.lineup.Count == 0) _s.a.lineup = _musicians.Select(m => m.CharacterId).ToList();
            if (_s.b.lineup.Count == 0) _s.b.lineup = _musicians.Select(m => m.CharacterId).ToList();
            SaveState();
        }

        /// <summary>Reads a serialized field of a component on a prefab, so the bench
        /// follows whatever the game's Core prefabs are wired to.</summary>
        private static T PrefabField<T>(string prefabPath, Type owner, string field) where T : UnityEngine.Object
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (root == null) return null;
            foreach (var comp in root.GetComponentsInChildren(owner, true))
            {
                if (comp == null) continue;
                var prop = new SerializedObject(comp).FindProperty(field);
                if (prop != null && prop.propertyType == SerializedPropertyType.ObjectReference)
                    return prop.objectReferenceValue as T;
            }
            return null;
        }

        private void LoadState()
        {
            try { _s = JsonUtility.FromJson<State>(EditorPrefs.GetString(PrefsKey, "")); } catch { }
            _s ??= new State();
            _s.a ??= new Column { label = "A" };
            _s.b ??= new Column { label = "B" };
            _s.openGroups ??= new List<string>();
        }

        private void SaveState()
        {
            if (_s == null) return;
            _s.configGuid = GuidOf(_config);
            _s.paletteGuid = GuidOf(_palette);
            _s.mixGuid = GuidOf(_mix);
            _s.glossaryGuid = GuidOf(_glossary);
            EditorPrefs.SetString(PrefsKey, JsonUtility.ToJson(_s));
        }

        // [Claudio, 2026-11-17] The composer's own readback (MGP-ALWTTT-DBG-1), in words:
        // where the pattern / progression / melody of each track came from.
        private static string Why(TrackRole role, ResolvedTrackChoice c)
        {
            if (c == null) return "the engine didn't report its choice";
            string a = c.sourceAssetName;
            string s = c.source switch
            {
                ResolvedSource.CardPalette => $"from palette «{c.paletteName}»: {a}",
                ResolvedSource.CardOverride => $"card's fixed pattern: {a}",
                ResolvedSource.TrackParameters => $"track pattern (no palette on the card): {a}",
                ResolvedSource.RenderOverride => $"pattern forced for this render: {a}",
                ResolvedSource.SharedProgression => "the part's shared progression",
                ResolvedSource.HostDefault => "the game's default progression",
                ResolvedSource.CardFigure => $"card figure mode {a}",
                ResolvedSource.Procedural => role == TrackRole.Rhythm && !string.IsNullOrEmpty(c.proceduralStyleId)
                    ? $"procedural, style «{c.proceduralStyleId}» (the card has no pattern or palette)"
                    : "procedural",
                _ => "nothing resolved",
            };
            // [PATRON-BPM-1] Rango cómodo del patrón y qué hizo el filtro de tempo.
            if (role == TrackRole.Rhythm)
            {
                if (c.patternBpmMin > 0 || c.patternBpmMax > 0)
                    s += $" · {BpmRange(c.patternBpmMin, c.patternBpmMax)} BPM";
                var tf = c.tempoFilter;
                if (tf.status == TempoFilterStatus.Filtered)
                    s += $" · {tf.fitCount} of {tf.totalCount} fit at {tf.partBpm} BPM";
                else if (tf.status == TempoFilterStatus.FellBack)
                    s += $" · ⚠ nothing fits at {tf.partBpm} BPM: drew from all";
                else if (c.patternOutOfRange)
                    s += " · ⚠ outside its tempo";
            }
            if (!string.IsNullOrEmpty(c.progressionRoman)) s += $" · {c.progressionRoman}";
            if (role == TrackRole.Bassline) s += c.usesSharedProgression ? " · over the shared progression" : "";
            if (c.resolvedFigures != null && c.resolvedFigures.Count > 0)
                s += $" · figures: {string.Join(", ", c.resolvedFigures.Distinct())}";
            // [MUSICA-1b, MGP-ARTIC-SCHED-3] which bar plan this render used.
            if (c.articulationSchedule.HasValue && c.articulationSchedule.Value != ArticulationSchedule.PerEvent ||
                c.articulationScheduleFromRandom)
                s += $" · schedule: {(c.articulationScheduleFromRandom ? "🎲 " : "")}{c.articulationSchedule}";
            // [MUSICA-1b, MGP-BASS-PALETTE-1] the palette variant this bass played
            if (!string.IsNullOrEmpty(c.paletteVariant))
                s += $" · variant: {c.paletteVariant} (" +
                     (c.paletteLevel == 0 ? "basic" : c.paletteLevel == 1 ? "medium" : c.paletteLevel == 2 ? "advanced" : "?") +
                     $", {(c.palettePerSong ? "one per song" : "one per loop")})";
            if (c.melodyArchetypesBySpan != null && c.melodyArchetypesBySpan.Count > 0)
                s += $" · archetypes: {string.Join(", ", c.melodyArchetypesBySpan.Select(x => x ?? "—").Distinct())}";
            return s;
        }

        private static string BpmRange(int min, int max) =>
            min > 0 && max > 0 ? $"{min}–{max}" : min > 0 ? $"≥ {min}" : max > 0 ? $"≤ {max}" : "no range";

        private static GUIStyle _mono;

        private static readonly Dictionary<Melanchall.DryWetMidi.Standards.GeneralMidiPercussion, string> DrumNames = new()
        {
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.AcousticBassDrum, "kick" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.BassDrum1, "kick 2" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.AcousticSnare, "snare" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.ElectricSnare, "snare 2" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.SideStick, "side stick" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.HandClap, "clap" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.ClosedHiHat, "closed hi-hat" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.PedalHiHat, "pedal hi-hat" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.OpenHiHat, "open hi-hat" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.CrashCymbal1, "crash" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.RideCymbal1, "ride" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.RideBell, "ride bell" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.LowFloorTom, "low floor tom" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.HighFloorTom, "floor tom" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.LowTom, "low tom" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.LowMidTom, "low-mid tom" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.HiMidTom, "hi-mid tom" },
            { Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.HighTom, "high tom" },
        };

        // [Claudio, 2026-11-17] One line per drum of a rhythm stem: hits, velocity min / mean / max.
        // The key is named through the kit's own mapping (what the composer asked for).
        private static List<string> DrumLanes(byte[] stem, MIDIPercussionInstrumentSO kit)
        {
            var lines = new List<string>();
            try
            {
                using var ms = new MemoryStream(stem);
                var notes = MidiFile.Read(ms).GetNotes();
                var byKey = notes.GroupBy(n => (int)n.NoteNumber).OrderBy(g => g.Key);
                lines.Add($"{"instrument",-18} {"key",5} {"hits",6}  {"vel min",7} {"mean",5} {"max",4}");
                foreach (var g in byKey)
                {
                    string name = $"key {g.Key}";
                    if (kit != null)
                        foreach (var m in kit.percussionMappings)
                            if (m.ToNote().NoteNumber == g.Key)
                            { name = DrumNames.TryGetValue(m.percussionType, out var es) ? es : m.percussionType.ToString(); break; }
                    var v = g.Select(n => (int)n.Velocity).ToList();
                    lines.Add($"{name,-18} {g.Key,5} {v.Count,6}  {v.Min(),7} {v.Average(),5:0} {v.Max(),4}");
                }
            }
            catch (Exception ex) { lines.Add("couldn't read the stem: " + ex.Message); }
            return lines;
        }

        private static void ClearColumn(Column c)
        {
            c.slots.Clear();
            c.deckJson = "";
            c.drumSolo = false;
            c.drumSoloShape = -1;
            c.drumSoloVariant = -1;
            c.drumSoloHalfTimeAboveBpm = 150;
        }

        private static Column Clone(Column c, string label)
        {
            var copy = JsonUtility.FromJson<Column>(JsonUtility.ToJson(c));
            copy.label = label;
            return copy;
        }

        private static string GuidOf(UnityEngine.Object o)
            => o == null ? "" : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(o));

        private static T Load<T>(string guid) where T : UnityEngine.Object
            => string.IsNullOrEmpty(guid) ? null
             : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));

        private static CardDefinition LoadCard(string guid) => Load<CardDefinition>(guid);

        private static string Fnv(byte[] data)
        {
            uint h = 2166136261;
            foreach (var b in data) { h ^= b; h *= 16777619; }
            return h.ToString("x8");
        }
    }
}
