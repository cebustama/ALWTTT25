#if UNITY_EDITOR
using ALWTTT.Cards.Effects;
using ALWTTT.Enums;
using ALWTTT.Musicians;
using ALWTTT.Status;
using MidiGenPlay;
using MidiGenPlay.Composition;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.Cards.Editor
{
    public sealed partial class CardEditorWindow : EditorWindow
    {
        private const float LeftPanelMinWidth = 340f;
        private const float RightPanelMinWidth = 380f;

        [SerializeField] private ALWTTTProjectRegistriesSO _registries;

        [SerializeField] private MusicianCharacterType _selectedMusician = MusicianCharacterType.None;

        // Filters
        [SerializeField] private bool _filterShowAction = true;
        [SerializeField] private bool _filterShowComposition = true;

        [SerializeField] private bool _filterStarterOnly;
        [SerializeField] private bool _filterRewardOnly;
        [SerializeField] private bool _filterLockedOnly;

        [SerializeField] private bool _filterByStatusId;
        [SerializeField] private CharacterStatusId _filterStatusId = CharacterStatusId.DamageUpFlat;

        // Selection
        [SerializeField] private MusicianCharacterData _loadedMusicianData;
        [SerializeField] private MusicianCardCatalogData _loadedCatalog;
        [SerializeField] private int _selectedEntryIndex = -1;

        // Catalog source — Musician (default) or Generic.
        private enum CatalogSource { Musician, Generic }
        [SerializeField] private CatalogSource _catalogSource = CatalogSource.Musician;
        [SerializeField] private GenericCardCatalogSO _loadedGenericCatalog;

        // Add existing
        [SerializeField] private CardDefinition _cardToAdd;

        // Create wizard
        [SerializeField] private bool _createWizardOpen;
        [SerializeField] private CardAssetFactory.CreateCardKind _newKind = CardAssetFactory.CreateCardKind.Action;
        [SerializeField] private string _newId;
        [SerializeField] private string _newDisplayName;
        [SerializeField] private string _newNameTag = "";
        [SerializeField] private bool _useCompactKindTokens = true;
        [SerializeField] private bool _newIdEditedByUser;
        [SerializeField] private string _lastAutoId;
        [SerializeField] private int _newInspirationCost = 0;
        [SerializeField] private int _newInspirationGenerated = 0;
        [SerializeField] private bool _newIsFinisher;                  // [ECON-2]
        [SerializeField] private CardAssetFactory.CreateCardKind _lastDefaultsKind = (CardAssetFactory.CreateCardKind)(-1);
        [SerializeField] private bool _lastDefaultsFinisher;

        [SerializeField] private CardAcquisitionFlags _newEntryFlags = CardAcquisitionFlags.UnlockedByDefault;
        [SerializeField] private int _newStarterCopies = 1;
        [SerializeField] private string _newUnlockId;

        // CE-E1: role preset for the create wizard. Holds a TrackRole *name* set
        // by the role-specific "New Rhythm/Backing/Melody/Harmony" buttons
        // (null/empty = no role preset). Resolved by name (like
        // ResolveBundleTypeForRole) so it never compile-couples to specific
        // TrackRole members. Consumed by CreateCardFromWizard to set the
        // composition role and auto-mint a typed style bundle.
        [SerializeField] private string _presetRoleName;

        [SerializeField, Range(0.2f, 0.8f)]
        private float _splitRatio = 0.42f; // left panel % of window width

        [SerializeField] private bool _showCardDefinitionCommonFields = true;
        [SerializeField] private bool _showPayloadFields = true;
        [SerializeField] private bool _showActionPayloadFields = true;
        [SerializeField] private bool _showCompositionPayloadFields = true;

        private const float SplitterWidth = 4f;
        private bool _draggingSplitter;

        private Vector2 _leftScroll;
        private Vector2 _rightScroll;



        // Cache musician assets by enum
        private readonly Dictionary<MusicianCharacterType, MusicianCharacterData> _musicianCache = new();

        [MenuItem("ALWTTT/Cards/Card Editor", priority = 10)]
        public static void Open()
        {
            var w = GetWindow<CardEditorWindow>();
            w.titleContent = new GUIContent("Card Editor");
            w.minSize = new Vector2(LeftPanelMinWidth + RightPanelMinWidth, 520f);
            w.Show();
        }

        /// <summary>
        /// Opens the Card Editor and navigates to the given card's musician catalogue entry.
        /// Called from the Deck Editor's Edit button (M1.1b cross-tool integration).
        /// </summary>
        public static void OpenAndSelect(CardDefinition card)
        {
            if (card == null) return;

            var w = GetWindow<CardEditorWindow>();
            w.titleContent = new GUIContent("Card Editor");
            w.minSize = new Vector2(LeftPanelMinWidth + RightPanelMinWidth, 520f);
            w.Show();
            w.NavigateToCard(card);
        }

        private void NavigateToCard(CardDefinition card)
        {
            if (card == null) return;

            RefreshMusicianCache();

            // 1. Try the card's fixed performer type first.
            var targetMusician = card.RequiresFixedPerformer
                ? card.FixedPerformerType
                : MusicianCharacterType.None;

            // 2. If no fixed performer (AnyMusician rule), scan all catalogues.
            if (targetMusician == MusicianCharacterType.None)
            {
                foreach (var kvp in _musicianCache)
                {
                    var data = kvp.Value;
                    if (data?.CardCatalog == null) continue;
                    if (MusicianCatalogService.ContainsCard(data.CardCatalog, card))
                    {
                        targetMusician = kvp.Key;
                        break;
                    }
                }
            }

            // 3. If still not found in any catalogue, just ping the asset.
            if (targetMusician == MusicianCharacterType.None)
            {
                EditorGUIUtility.PingObject(card);
                return;
            }

            // 4. Load the musician's catalogue and find the entry index.
            _selectedMusician = targetMusician;
            TryLoadSelectedMusicianAndCatalog();

            if (_loadedCatalog?.Entries != null)
            {
                for (int i = 0; i < _loadedCatalog.Entries.Count; i++)
                {
                    var entry = _loadedCatalog.Entries[i];
                    if (entry?.card == card)
                    {
                        _selectedEntryIndex = i;
                        break;
                    }
                }
            }

            Repaint();
        }

        private void OnEnable()
        {
            ResolveRegistries();
            RefreshMusicianCache();
        }


        private void OnProjectChange()
        {
            ResolveRegistries();
            RefreshMusicianCache();
            Repaint();
        }

        private void OnGUI()
        {
            DrawToolbar();

            float totalW = position.width;

            // Clamp so both panels respect min widths
            float leftW = Mathf.Clamp(
                totalW * _splitRatio,
                LeftPanelMinWidth,
                totalW - RightPanelMinWidth - SplitterWidth);

            float rightW = Mathf.Max(RightPanelMinWidth, totalW - leftW - SplitterWidth);

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawLeftPanel(leftW);
                DrawSplitter(totalW, leftW);
                DrawRightPanel(rightW);
            }
        }

        private void ResolveRegistries(bool force = false)
        {
            if (!force && _registries != null) return;

            // 1) Preferred: Resources (runtime-safe pattern)
            _registries = ALWTTTProjectRegistriesSO.FindInResources();

            if (_registries != null) return;

            // 2) Editor fallback: locate it once via AssetDatabase (avoids manual wiring)
            string[] guids = AssetDatabase.FindAssets("t:ALWTTTProjectRegistriesSO");

            if (guids != null && guids.Length > 1)
                Debug.LogWarning($"[CardEditorWindow] " +
                    $"Multiple ALWTTTProjectRegistriesSO found ({guids.Length}). " +
                    $"Using the first one.", this);

            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                _registries = AssetDatabase.LoadAssetAtPath<ALWTTTProjectRegistriesSO>(path);
            }
        }

        private void DrawToolbar()
        {
            // Wrap the toolbar row + the warning under it.
            using (new EditorGUILayout.VerticalScope())
            {
                using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                {
                    // ─────────────────────────────────────────────────────────────
                    // Catalog source toggle
                    // ─────────────────────────────────────────────────────────────
                    GUILayout.Label("Source:", GUILayout.Width(50));

                    var newSource = (CatalogSource)EditorGUILayout.EnumPopup(
                        _catalogSource,
                        EditorStyles.toolbarPopup,
                        GUILayout.Width(90));

                    if (newSource != _catalogSource)
                    {
                        _catalogSource = newSource;
                        _selectedEntryIndex = -1;

                        if (_catalogSource == CatalogSource.Generic)
                        {
                            _loadedCatalog = null;
                            _loadedMusicianData = null;
                            EnsureGenericCatalogLoaded();
                        }
                        else
                        {
                            _loadedGenericCatalog = null;
                        }
                        Repaint();
                    }

                    GUILayout.Space(8);

                    // ─────────────────────────────────────────────────────────────
                    // Musician selection (only when Source = Musician)
                    // ─────────────────────────────────────────────────────────────
                    using (new EditorGUI.DisabledScope(_catalogSource == CatalogSource.Generic))
                    {
                        GUILayout.Label("Musician:", GUILayout.Width(62));

                        var newMusician = (MusicianCharacterType)EditorGUILayout.EnumPopup(
                            _selectedMusician,
                            EditorStyles.toolbarPopup,
                            GUILayout.Width(180));

                        if (newMusician != _selectedMusician)
                        {
                            _selectedMusician = newMusician;
                            _loadedMusicianData = null;
                            _loadedCatalog = null;
                            _selectedEntryIndex = -1;
                            _cardToAdd = null;
                            Repaint();
                        }
                    }

                    GUILayout.FlexibleSpace();

                    // ─────────────────────────────────────────────────────────────
                    // Actions
                    // ─────────────────────────────────────────────────────────────
                    using (new EditorGUI.DisabledScope(_selectedMusician ==
                        MusicianCharacterType.None))
                    {
                        if (GUILayout.Button("Load",
                            EditorStyles.toolbarButton, GUILayout.Width(60)))
                            TryLoadSelectedMusicianAndCatalog();
                    }

                    if (GUILayout.Button("Refresh",
                        EditorStyles.toolbarButton, GUILayout.Width(70)))
                        RefreshMusicianCache();

                    // ─────────────────────────────────────────────────────────────
                    // Project Registries (Option 2)
                    // ─────────────────────────────────────────────────────────────
                    GUILayout.Space(10);
                    GUILayout.Label("Registries:", GUILayout.Width(68));

                    _registries = (ALWTTTProjectRegistriesSO)EditorGUILayout.ObjectField(
                        _registries,
                        typeof(ALWTTTProjectRegistriesSO),
                        false,
                        GUILayout.Width(240));

                    using (new EditorGUI.DisabledScope(_registries != null))
                    {
                        if (GUILayout.Button("Find",
                            EditorStyles.toolbarButton, GUILayout.Width(45)))
                        {
                            ResolveRegistries(force: true);
                            Repaint();
                        }
                    }

                    using (new EditorGUI.DisabledScope(_registries == null))
                    {
                        if (GUILayout.Button("Ping",
                            EditorStyles.toolbarButton, GUILayout.Width(45)))
                            EditorGUIUtility.PingObject(_registries);
                    }

                    GUILayout.Space(10);
                    using (new EditorGUI.DisabledScope(_loadedCatalog == null))
                    {
                        if (GUILayout.Button("Print",
                            EditorStyles.toolbarButton, GUILayout.Width(56)))
                            PrintLoadedCatalog();
                    }
                }

                // AUTH-1 (D-AUTH1-3=A): shared card-tooling navigation.
                CardAuthoringNav.DrawNavStrip(CardAuthoringNav.Tool.CardEditor);

                if (_registries != null)
                {
                    var missing = new System.Collections.Generic.List<string>();
                    if (_registries.CSO == null) missing.Add("CSO Primitive Database");
                    if (_registries.StatusCatalogueMusicians == null) missing.Add("StatusEffectCatalogue (Musicians)");
                    if (_registries.StatusCatalogueAudience == null) missing.Add("StatusEffectCatalogue (Audience)");

                    if (missing.Count > 0)
                    {
                        EditorGUILayout.HelpBox(
                            "ALWTTTProjectRegistriesSO is assigned but missing: " +
                            string.Join(", ", missing) + ".\n" +
                            "Open the registries asset and assign the missing fields.",
                            MessageType.Warning);
                    }
                }
            }
        }



        private void DrawLeftPanel(float width)
        {
            using (new EditorGUILayout.VerticalScope(
                GUILayout.Width(width), GUILayout.ExpandHeight(true)))
            {
                DrawFiltersBox();
                EditorGUILayout.Space(6);

                using (var scroll = new EditorGUILayout.ScrollViewScope(_leftScroll))
                {
                    _leftScroll = scroll.scrollPosition;

                    if (_loadedMusicianData == null && _selectedMusician != MusicianCharacterType.None)
                    {
                        EditorGUILayout.HelpBox("No MusicianCharacterData loaded. Click Load.", MessageType.Info);
                        return;
                    }

                    if (_loadedCatalog == null)
                    {
                        DrawNoCatalogLoaded();
                        return;
                    }

                    DrawEntryList();
                }
            }
        }

        private void DrawSplitter(float totalW, float leftW)
        {
            var rect =
                GUILayoutUtility.GetRect(
                    SplitterWidth, SplitterWidth, GUILayout.ExpandHeight(true));
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeHorizontal);

            var e = Event.current;
            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
            {
                _draggingSplitter = true;
                e.Use();
            }

            if (_draggingSplitter && e.type == EventType.MouseDrag)
            {
                _splitRatio = Mathf.Clamp(e.mousePosition.x / totalW, 0.2f, 0.8f);
                Repaint();
                e.Use();
            }

            if (e.type == EventType.MouseUp)
                _draggingSplitter = false;
        }


        private void DrawFiltersBox()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("Filters", EditorStyles.boldLabel);

                using (new EditorGUILayout.HorizontalScope())
                {
                    _filterShowAction = GUILayout.Toggle(_filterShowAction, "Action", "Button");
                    _filterShowComposition = GUILayout.Toggle(_filterShowComposition, "Composition", "Button");
                }

                EditorGUILayout.Space(4);

                using (new EditorGUILayout.HorizontalScope())
                {
                    _filterStarterOnly = GUILayout.Toggle(_filterStarterOnly, "Starter", "Button");
                    _filterRewardOnly = GUILayout.Toggle(_filterRewardOnly, "Rewards", "Button");
                    _filterLockedOnly = GUILayout.Toggle(_filterLockedOnly, "Locked", "Button");
                }

                EditorGUILayout.Space(4);

                using (new EditorGUILayout.HorizontalScope())
                {
                    _filterByStatusId = EditorGUILayout.ToggleLeft("StatusId", _filterByStatusId, GUILayout.Width(80));
                    using (new EditorGUI.DisabledScope(!_filterByStatusId))
                        _filterStatusId = (CharacterStatusId)EditorGUILayout.EnumPopup(_filterStatusId);
                }

                EditorGUILayout.Space(4);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Show Everything", GUILayout.Width(120)))
                    {
                        _filterShowAction = true;
                        _filterShowComposition = true;
                        _filterStarterOnly = false;
                        _filterRewardOnly = false;
                        _filterLockedOnly = false;

                        _filterByStatusId = false;
                        _filterStatusId = CharacterStatusId.DamageUpFlat;

                        Repaint();
                    }

                    if (GUILayout.Button("Clear", GUILayout.Width(60)))
                    {
                        _filterShowAction = false;
                        _filterShowComposition = false;
                        _filterStarterOnly = false;
                        _filterRewardOnly = false;
                        _filterLockedOnly = false;

                        _filterByStatusId = false;
                        _filterStatusId = CharacterStatusId.DamageUpFlat;

                        _selectedEntryIndex = -1;
                        Repaint();
                    }

                    GUILayout.FlexibleSpace();
                }

                EditorGUILayout.Space(4);

                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.ObjectField(
                        new GUIContent("Loaded Musician"),
                        _loadedMusicianData,
                        typeof(MusicianCharacterData),
                        false);

                    EditorGUILayout.ObjectField(
                        new GUIContent("Loaded Catalog"),
                        _loadedCatalog,
                        typeof(MusicianCardCatalogData),
                        false);
                }
            }
        }


        private void DrawNoCatalogLoaded()
        {
            EditorGUILayout.HelpBox(
                "No catalog loaded.\n\nClick 'Create Catalog' to generate one and assign it to the musician.",
                MessageType.Warning);

            using (new EditorGUI.DisabledScope(_loadedMusicianData == null))
            {
                if (GUILayout.Button("Create Catalog", GUILayout.Height(26)))
                    CreateAndAssignCatalog();
            }
        }

        private void DrawEntryList()
        {
            IList<MusicianCardEntry> entries = null;
            ScriptableObject activeCatalog = null;

            if (_catalogSource == CatalogSource.Generic)
            {
                if (_loadedGenericCatalog == null) EnsureGenericCatalogLoaded();
                if (_loadedGenericCatalog != null)
                {
                    entries = _loadedGenericCatalog.Entries;
                    activeCatalog = _loadedGenericCatalog;
                }
            }
            else
            {
                if (_loadedCatalog != null)
                {
                    entries = _loadedCatalog.Entries;
                    activeCatalog = _loadedCatalog;
                }
            }

            if (entries == null) { /* show empty-state helpbox */ return; }

            // Header
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"Entries: {entries.Count}", EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(
    (_catalogSource == CatalogSource.Musician && (_loadedCatalog == null || _loadedMusicianData == null)) ||
    _catalogSource == CatalogSource.Generic))
                {
                    if (GUILayout.Button("Sync From Assets", GUILayout.Width(130)))
                        SyncFromAssets();
                }
            }

            EditorGUILayout.Space(6);

            // Add existing row + Create wizard toggle
            using (new EditorGUILayout.HorizontalScope())
            {
                _cardToAdd = (CardDefinition)EditorGUILayout.ObjectField(_cardToAdd, typeof(CardDefinition), false);

                using (new EditorGUI.DisabledScope(_cardToAdd == null))
                {
                    if (GUILayout.Button("Add", GUILayout.Width(60)))
                    {
                        if (!MusicianCatalogService.TryAddEntry(
                                _loadedCatalog,
                                _cardToAdd,
                                CardAcquisitionFlags.UnlockedByDefault,
                                1,
                                null,
                                out var newIndex,
                                out var err))
                        {
                            EditorUtility.DisplayDialog("Card Editor", err, "OK");
                        }
                        else
                        {
                            _selectedEntryIndex = newIndex;
                            EditorGUIUtility.PingObject(_cardToAdd);
                            Selection.activeObject = _cardToAdd;
                        }

                        _cardToAdd = null;
                    }
                }
            }

            EditorGUILayout.Space(4);

            EditorGUILayout.Space(6);
            DrawJsonImportBlock();
            DrawCardLLMPanel();
            EditorGUILayout.Space(6);

            DrawNewCardPresetButtons();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(_createWizardOpen ? "Hide Create Card" : "Create Card...", GUILayout.Height(22)))
                {
                    _createWizardOpen = !_createWizardOpen;
                    if (_createWizardOpen)
                    {
                        _newKind = CardAssetFactory.CreateCardKind.Action;
                        _presetRoleName = null; // plain wizard: no role preset
                    }
                }

                GUILayout.FlexibleSpace();
            }

            if (_createWizardOpen)
            {
                EditorGUILayout.Space(4);
                DrawCreateWizard();
            }

            EditorGUILayout.Space(8);

            // Entry list
            int shown = 0;

            for (int i = 0; i < entries.Count; i++)
            {
                if (PassesFilters(entries[i])) shown++;
            }

            GUILayout.Label($"Entries (filtered): {shown} / {entries.Count}", EditorStyles.miniBoldLabel);
            EditorGUILayout.Space(4);

            // ─── Entry list (per-row Starter + Copies columns, batch (3.A)) ───
            SerializedObject catSo = null;
            SerializedProperty entriesArrSp = null;
            if (_loadedCatalog != null)
            {
                catSo = new SerializedObject(activeCatalog);
                entriesArrSp = catSo.FindProperty("entries");
                catSo.Update();
            }

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (!PassesFilters(e)) continue;

                using (new EditorGUILayout.HorizontalScope())
                {
                    // Starter checkbox column (~38px) — commits via SerializedProperty for Undo + SetDirty
                    bool isStarter = e.IsStarter;
                    if (catSo != null && entriesArrSp != null && i < entriesArrSp.arraySize)
                    {
                        var entryProp = entriesArrSp.GetArrayElementAtIndex(i);
                        var flagsProp = entryProp.FindPropertyRelative("flags");
                        var copiesProp = entryProp.FindPropertyRelative("starterCopies");

                        EditorGUI.BeginChangeCheck();
                        bool newStarter = EditorGUILayout.ToggleLeft(
                            "S", isStarter, GUILayout.Width(38));
                        if (EditorGUI.EndChangeCheck())
                        {
                            int v = flagsProp.intValue;
                            if (newStarter) v |= (int)CardAcquisitionFlags.StarterDeck;
                            else v &= ~(int)CardAcquisitionFlags.StarterDeck;
                            flagsProp.intValue = v;
                            isStarter = newStarter;
                        }

                        // Copies column (~40px), greyed when not starter
                        using (new EditorGUI.DisabledScope(!isStarter))
                        {
                            EditorGUI.BeginChangeCheck();
                            int newCopies = EditorGUILayout.IntField(
                                copiesProp.intValue, GUILayout.Width(40));
                            if (EditorGUI.EndChangeCheck())
                            {
                                if (newCopies < 1) newCopies = 1;
                                copiesProp.intValue = newCopies;
                            }
                        }
                    }
                    else
                    {
                        // Defensive: no SerializedObject available — show disabled placeholders
                        using (new EditorGUI.DisabledScope(true))
                        {
                            EditorGUILayout.ToggleLeft("S", false, GUILayout.Width(38));
                            EditorGUILayout.IntField(1, GUILayout.Width(40));
                        }
                    }

                    // Selection row button (existing behavior; label rebuilt without [S])
                    bool isSelected = i == _selectedEntryIndex;

                    string flagsStr = "";
                    if (e.IsReward) flagsStr += "R";
                    if (!e.UnlockedByDefault) flagsStr += "L";

                    string domain = (e.card != null && e.card.IsAction) ? "A"
                                  : (e.card != null && e.card.IsComposition) ? "C"
                                  : "?";

                    string nameTxt = e.card != null ? e.card.DisplayName : "<null card>";
                    string label = string.IsNullOrEmpty(flagsStr)
                        ? $"{domain} {nameTxt}"
                        : $"{domain} [{flagsStr}] {nameTxt}";

                    if (GUILayout.Toggle(isSelected, label, "Button"))
                    {
                        if (!isSelected)
                        {
                            _selectedEntryIndex = i;
                            GUI.FocusControl(null);
                            Repaint();
                        }
                    }
                }
            }

            if (catSo != null) catSo.ApplyModifiedProperties();

            if (shown == 0)
                EditorGUILayout.HelpBox("No entries match the current filters.", MessageType.Info);
        }

        private void PrintLoadedCatalog()
        {
            if (_loadedCatalog == null) { Debug.Log("[CardEditor] No catalog loaded."); return; }

            var sb = new StringBuilder();
            sb.AppendLine("=== CARD EDITOR — CATALOG DUMP ===");
            sb.AppendLine($"Musician: {_loadedCatalog.MusicianType}");
            sb.AppendLine($"Catalog: {_loadedCatalog.name} ({AssetDatabase.GetAssetPath(_loadedCatalog)})");

            var es = _loadedCatalog.Entries;
            int entryCount = es?.Count ?? 0;
            int starterCount = 0, starterCopiesTotal = 0;
            if (es != null)
            {
                foreach (var e in es)
                {
                    if (e == null) continue;
                    if (e.IsStarter) { starterCount++; starterCopiesTotal += Mathf.Max(1, e.starterCopies); }
                }
            }
            sb.AppendLine($"Entries: {entryCount} (starter entries: {starterCount}, total starter copies: {starterCopiesTotal})");
            sb.AppendLine();

            if (es != null)
            {
                for (int i = 0; i < es.Count; i++)
                {
                    var e = es[i];
                    if (e == null) { sb.AppendLine($"[{i + 1}] <null entry>"); continue; }

                    string id = e.card != null ? e.card.Id : "<null card>";
                    string kind = e.card == null ? "?" : (e.card.IsAction ? "Action" : (e.card.IsComposition ? "Composition" : "?"));
                    sb.AppendLine($"[{i + 1}] {id} — {kind}, flags=[{e.flags}], copies={e.starterCopies}, unlockId={(string.IsNullOrEmpty(e.unlockId) ? "<none>" : e.unlockId)}");
                }
            }

            Debug.Log(sb.ToString());
        }

        private bool PassesFilters(MusicianCardEntry e)
        {
            if (e == null || e.card == null) return false;

            if (!_filterShowAction && e.card.IsAction) return false;
            if (!_filterShowComposition && e.card.IsComposition) return false;

            if (_filterStarterOnly && !e.IsStarter) return false;
            if (_filterRewardOnly && !e.IsReward) return false;
            if (_filterLockedOnly && e.UnlockedByDefault) return false;

            if (_filterByStatusId)
            {
                var payload = e.card.Payload;
                if (payload == null) return false;

                var effects = payload.Effects;
                bool found = false;

                if (effects != null)
                {
                    for (int i = 0; i < effects.Count; i++)
                    {
                        if (effects[i] is ApplyStatusEffectSpec ase &&
                            ase.status != null &&
                            ase.status.EffectId == _filterStatusId)
                        {
                            found = true;
                            break;
                        }
                    }
                }

                if (!found) return false;
            }

            return true;
        }


        private void DrawCreateWizard()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("Create Card + Payload", EditorStyles.boldLabel);

                using (new EditorGUI.DisabledScope(
    (_catalogSource == CatalogSource.Musician && (_loadedCatalog == null || _loadedMusicianData == null)) ||
    _catalogSource == CatalogSource.Generic))
                {
                    EditorGUI.BeginChangeCheck();

                    _newKind = (CardAssetFactory.CreateCardKind)EditorGUILayout.EnumPopup("Kind", _newKind);

                    string tagLabel = _newKind == CardAssetFactory.CreateCardKind.Composition
                        ? "Role / Tag"
                        : "Tag";

                    _newNameTag = EditorGUILayout.TextField(tagLabel, _newNameTag);
                    _newDisplayName = EditorGUILayout.TextField("Display Name", _newDisplayName);
                    _useCompactKindTokens = EditorGUILayout.ToggleLeft("Use compact kind tokens (A / C)", _useCompactKindTokens);

                    bool namingInputsChanged = EditorGUI.EndChangeCheck();

                    EditorGUILayout.HelpBox(
                        _newKind == CardAssetFactory.CreateCardKind.Composition
                            ? "Naming only. Examples: Rhythm, Backing, Melody, Bass, Harmony, Rth, Bck, Mel."
                            : "Naming only. Examples: Status, Buff, Draw, Utility.",
                        MessageType.None);

                    string suggested = BuildSuggestedId();
                    if (!_newIdEditedByUser)
                    {
                        if (namingInputsChanged || string.IsNullOrWhiteSpace(_newId) || _newId == _lastAutoId)
                        {
                            _newId = suggested ?? _newId;
                            _lastAutoId = _newId;
                        }
                    }

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUI.BeginChangeCheck();
                        _newId = EditorGUILayout.TextField("Id", _newId);
                        if (EditorGUI.EndChangeCheck())
                            _newIdEditedByUser = true;

                        using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(suggested)))
                        {
                            if (GUILayout.Button("Auto", GUILayout.Width(52)))
                            {
                                _newIdEditedByUser = false;
                                _newId = suggested;
                                _lastAutoId = _newId;
                                GUI.FocusControl(null);
                            }
                        }
                    }

                    // [ECON-2] Convención: Composición ★1 al jugarla (coste 0); Finisher
                    // coste ★3; Acción 0/0. Se reaplica al cambiar el tipo o la marca.
                    if (_newKind == CardAssetFactory.CreateCardKind.Composition)
                        _newIsFinisher = EditorGUILayout.Toggle(
                            new GUIContent("Finisher", "Solo en el último loop; gasta ★ y añade un loop final con solo."),
                            _newIsFinisher);
                    else _newIsFinisher = false;
                    if (_newKind != _lastDefaultsKind || _newIsFinisher != _lastDefaultsFinisher)
                    {
                        bool comp = _newKind == CardAssetFactory.CreateCardKind.Composition;
                        _newInspirationCost = comp && _newIsFinisher ? 3 : 0;
                        _newInspirationGenerated = comp && !_newIsFinisher ? 1 : 0;
                        _lastDefaultsKind = _newKind;
                        _lastDefaultsFinisher = _newIsFinisher;
                    }

                    _newInspirationCost = EditorGUILayout.IntField("Inspiration Cost", _newInspirationCost);
                    _newInspirationGenerated = EditorGUILayout.IntField("Inspiration Generated", _newInspirationGenerated);

                    _newInspirationCost = Mathf.Max(0, _newInspirationCost);
                    _newInspirationGenerated = Mathf.Max(0, _newInspirationGenerated);

                    EditorGUILayout.Space(4);
                    GUILayout.Label("Catalog Entry Defaults", EditorStyles.miniBoldLabel);

                    _newEntryFlags = (CardAcquisitionFlags)EditorGUILayout.EnumFlagsField("Flags", _newEntryFlags);

                    using (new EditorGUI.DisabledScope((_newEntryFlags & CardAcquisitionFlags.StarterDeck) == 0))
                    {
                        _newStarterCopies = EditorGUILayout.IntField("Starter Copies", _newStarterCopies);
                        _newStarterCopies = Mathf.Max(1, _newStarterCopies);
                    }

                    using (new EditorGUI.DisabledScope((_newEntryFlags & CardAcquisitionFlags.UnlockedByDefault) != 0))
                        _newUnlockId = EditorGUILayout.TextField("Unlock Id", _newUnlockId);

                    EditorGUILayout.Space(6);

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.FlexibleSpace();

                        if (GUILayout.Button("Cancel", GUILayout.Width(80)))
                        {
                            _createWizardOpen = false;
                            return;
                        }

                        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_newId)))
                        {
                            if (GUILayout.Button("Create", GUILayout.Width(80)))
                            {
                                CreateCardFromWizard();
                            }
                        }
                    }

                    if (_loadedCatalog == null || _loadedMusicianData == null)
                    {
                        EditorGUILayout.HelpBox("Load a musician + catalog first.", MessageType.Info);
                    }
                }
            }
        }

        private void CreateCardFromWizard()
        {
            int inspirationCost = Mathf.Max(0, _newInspirationCost);
            int inspirationGenerated = Mathf.Max(0, _newInspirationGenerated);

            bool starter = (_newEntryFlags & CardAcquisitionFlags.StarterDeck) != 0;
            int starterCopies = starter ? Mathf.Max(1, _newStarterCopies) : 1;

            bool unlockedByDefault = (_newEntryFlags & CardAcquisitionFlags.UnlockedByDefault) != 0;
            string unlockId = unlockedByDefault ? null : (_newUnlockId?.Trim());

            var req = new CardAssetFactory.CreateCardRequest
            {
                musicianType = _selectedMusician,
                musicianData = _loadedMusicianData,
                targetCatalog = _loadedCatalog,

                kind = _newKind,
                id = _newId.Trim(),
                displayName = string.IsNullOrWhiteSpace(_newDisplayName) ? _newId.Trim() : _newDisplayName.Trim(),

                inspirationCost = inspirationCost,
                inspirationGenerated = inspirationGenerated,
                isFinisher = _newIsFinisher,                       // [ECON-2]

                // Let factory derive folder from catalog/musician
                targetFolder = null
            };

            if (!unlockedByDefault && string.IsNullOrWhiteSpace(_newUnlockId))
            {
                EditorUtility.DisplayDialog("Create Card",
                    "This card is not UnlockedByDefault, but Unlock Id is empty.\n\n" +
                    "Either set UnlockedByDefault or provide an Unlock Id.",
                    "OK");
                return;
            }

            if (!CardAssetFactory.TryCreateCard(req, out var created, out var err))
            {
                EditorUtility.DisplayDialog("Create Card", err, "OK");
                return;
            }

            RenameCreatedAssetsToMatchId(created.cardDefinition);

            if (!MusicianCatalogService.TryAddEntry(
                    _loadedCatalog,
                    created.cardDefinition,
                    _newEntryFlags,
                    starterCopies,
                    unlockId,
                    out var newIndex,
                    out var addErr))
            {
                EditorUtility.DisplayDialog("Create Card", addErr, "OK");
                return;
            }

            // CE-E1 role preset: set the composition role + auto-mint a typed
            // style bundle (mirrors the inspector's "Create" style-bundle button).
            if (!string.IsNullOrEmpty(_presetRoleName) && created.cardDefinition.CompositionPayload != null)
                ApplyPresetRoleAndBundle(created.cardDefinition.CompositionPayload, _presetRoleName);

            _selectedEntryIndex = newIndex;
            Selection.activeObject = created.cardDefinition;
            EditorGUIUtility.PingObject(created.cardDefinition);

            // Small QoL: reset id/display name for next creation
            _newId = "";
            _newIdEditedByUser = false;
            _lastAutoId = null;
            _newDisplayName = "";
            _newNameTag = "";
            _newUnlockId = "";
            _newStarterCopies = 1;
            _newEntryFlags = CardAcquisitionFlags.UnlockedByDefault;
            _presetRoleName = null;

            Repaint();
        }

        private void DrawRightPanel(float width)
        {
            using (new EditorGUILayout.VerticalScope(
                GUILayout.Width(width), GUILayout.ExpandHeight(true)))
            {
                using (var scroll = new EditorGUILayout.ScrollViewScope(_rightScroll))
                {
                    _rightScroll = scroll.scrollPosition;

                    DrawEntryPreviewBox();
                    EditorGUILayout.Space(8);
                    DrawCardInspectorBox();
                }
            }
        }

        private void DrawEntryPreviewBox()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("Entry Editor", EditorStyles.boldLabel);

                if (_loadedCatalog == null)
                {
                    EditorGUILayout.HelpBox("No catalog loaded.", MessageType.Info);
                    return;
                }

                if (_selectedEntryIndex < 0)
                {
                    EditorGUILayout.HelpBox(
                        "Select an entry from the left list.", MessageType.Info);
                    return;
                }

                // Serialized editing (Undo-friendly for nested serializable entries)
                var so = new SerializedObject(_loadedCatalog);
                var entriesProp = so.FindProperty("entries");
                if (entriesProp == null || !entriesProp.isArray)
                {
                    EditorGUILayout.HelpBox(
                        "Could not find serialized 'entries' array on catalog.",
                        MessageType.Error);
                    return;
                }

                if (_selectedEntryIndex >= entriesProp.arraySize)
                {
                    EditorGUILayout.HelpBox(
                        "Selected entry index is out of range.", MessageType.Error);
                    return;
                }

                var entryProp = entriesProp.GetArrayElementAtIndex(_selectedEntryIndex);
                var cardProp = entryProp.FindPropertyRelative("card");
                var flagsProp = entryProp.FindPropertyRelative("flags");
                var copiesProp = entryProp.FindPropertyRelative("starterCopies");
                var unlockIdProp = entryProp.FindPropertyRelative("unlockId");

                // Draw the fields
                EditorGUILayout.PropertyField(cardProp);

                EditorGUI.BeginChangeCheck();

                EditorGUILayout.PropertyField(flagsProp); // flags enum (supports [Flags] via EnumFlagsField internally)
                var flags = (CardAcquisitionFlags)flagsProp.intValue;

                using (new EditorGUI.DisabledScope((flags & CardAcquisitionFlags.StarterDeck) == 0))
                {
                    EditorGUILayout.PropertyField(
                        copiesProp, new GUIContent("Starter Copies"));

                    if (copiesProp.intValue < 1) copiesProp.intValue = 1;
                }

                using (new EditorGUI.DisabledScope(
                    (flags & CardAcquisitionFlags.UnlockedByDefault) != 0))
                {
                    EditorGUILayout.PropertyField(unlockIdProp, new GUIContent("Unlock Id"));
                }

                // Validation hints
                bool isLockedByDefault =
                    (flags & CardAcquisitionFlags.UnlockedByDefault) == 0;
                if (isLockedByDefault && string.IsNullOrWhiteSpace(unlockIdProp.stringValue))
                {
                    EditorGUILayout.HelpBox(
                        "This entry is NOT UnlockedByDefault, but Unlock Id is empty.\n" +
                        "Add an Unlock Id or enable UnlockedByDefault.",
                        MessageType.Warning);
                }

                if (EditorGUI.EndChangeCheck())
                {
                    so.ApplyModifiedProperties();          // applies + registers Undo properly
                    EditorUtility.SetDirty(_loadedCatalog);
                    // Optional: Save immediately (safe, but can be noisy). You can remove if you prefer manual saves.
                    AssetDatabase.SaveAssets();
                }
                else
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private void DrawCardInspectorBox()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("Card Inspector", EditorStyles.boldLabel);

                if (!TryGetSelectedEntry(out var entry) || entry.card == null)
                {
                    EditorGUILayout.HelpBox(
                        "Select an entry to preview its CardDefinition.", MessageType.Info);
                    return;
                }

                var card = entry.card;

                // 1) SUMMARY FIRST (read-only)
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.ObjectField(
                        "Card", card, typeof(CardDefinition), false);
                    EditorGUILayout.TextField(
                        "Domain", card.Domain.ToString());
                    EditorGUILayout.ObjectField(
                        "Payload", card.Payload, typeof(CardPayload), false);
                    EditorGUILayout.ObjectField(
                        "Sprite", card.CardSprite, typeof(Sprite), false);
                }

                EditorGUILayout.Space(8);

                // 2) COLLAPSIBLE COMMON FIELDS (editable)
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    _showCardDefinitionCommonFields =
                        EditorGUILayout.BeginFoldoutHeaderGroup(
                            _showCardDefinitionCommonFields,
                            "CardDefinition (Common Fields)");

                    EditorGUILayout.EndFoldoutHeaderGroup();

                    // IMPORTANT: draw contents AFTER the header group is closed
                    // (prevents nesting errors)
                    if (_showCardDefinitionCommonFields)
                    {
                        EditorGUI.indentLevel++;
                        DrawCardDefinitionCommonFields(card);
                        EditorGUI.indentLevel--;
                    }
                }

                EditorGUILayout.Space(8);

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    _showPayloadFields =
                        EditorGUILayout.BeginFoldoutHeaderGroup(
                            _showPayloadFields, "Payload");

                    EditorGUILayout.EndFoldoutHeaderGroup();

                    // IMPORTANT: draw contents AFTER the header group is closed
                    // (prevents nesting errors)
                    if (_showPayloadFields)
                    {
                        EditorGUI.indentLevel++;
                        DrawPayloadEditors(card);
                        EditorGUI.indentLevel--;
                    }
                }

                EditorGUILayout.Space(6);

                // Actions
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Select"))
                        SelectAndPing(card);

                    using (new EditorGUI.DisabledScope(_loadedCatalog == null ||
                        _selectedEntryIndex < 0))
                    {
                        if (GUILayout.Button("Clone"))
                            CloneSelectedCard();
                    }

                    if (GUILayout.Button("Rename Assets From Current Id"))
                        RenameCreatedAssetsToMatchId(card);

                    using (new EditorGUI.DisabledScope(_loadedCatalog == null ||
                        _selectedEntryIndex < 0))
                    {
                        if (GUILayout.Button("Delete"))
                            ConfirmAndDeleteSelectedCard();
                    }
                }
            }
        }


        private static void SelectAndPing(UnityEngine.Object obj)
        {
            if (obj == null) return;
            Selection.activeObject = obj;
            EditorGUIUtility.PingObject(obj);
        }

        private void ConfirmAndDeleteSelectedCard()
        {
            if (!TryGetSelectedEntry(out var entry) || entry == null || entry.card == null)
                return;

            if (_loadedCatalog == null)
                return;

            var card = entry.card;
            var payload = card.Payload;

            string cardPath = AssetDatabase.GetAssetPath(card);
            string payloadPath = payload != null ?
                AssetDatabase.GetAssetPath(payload) : null;

            string msg =
                "This will:\n" +
                $"- Remove the entry from catalog '{_loadedCatalog.name}'\n" +
                "- Optionally delete these assets:\n" +
                $"  • {cardPath}\n" +
                (string.IsNullOrEmpty(payloadPath) ? "" : $"  • {payloadPath}\n") +
                "\n\nContinue?";

            int choice = EditorUtility.DisplayDialogComplex(
                "Remove Card",
                msg + "\nTip: Use 'Remove Only' to avoid breaking references in other assets.",
                "Remove Only",
                "Cancel",
                "Delete Assets");

            if (choice == 1) // Cancel
                return;

            bool deleteAssets = (choice == 2);

            // 1) Remove entry from catalog (Undo supports this part)
            Undo.RecordObject(_loadedCatalog, "Remove Musician Card Entry");
            var entries = _loadedCatalog.Entries;

            if (entries != null && _selectedEntryIndex >= 0 && _selectedEntryIndex < entries.Count)
                entries.RemoveAt(_selectedEntryIndex);

            EditorUtility.SetDirty(_loadedCatalog);
            AssetDatabase.SaveAssets();

            // 2) Delete assets (Unity cannot Undo asset deletion)
            bool payloadOk = true;
            bool cardOk = true;

            if (deleteAssets)
            {
                if (!string.IsNullOrEmpty(payloadPath))
                    payloadOk = AssetDatabase.DeleteAsset(payloadPath);

                if (!string.IsNullOrEmpty(cardPath))
                    cardOk = AssetDatabase.DeleteAsset(cardPath);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                if (!payloadOk || !cardOk)
                {
                    EditorUtility.DisplayDialog(
                        "Delete Card",
                        "Delete completed, but one or more assets could not be deleted.\n" +
                        "Check the Console for details (file may be missing or read-only).",
                        "OK");

                    if (!payloadOk)
                        Debug.LogError($"[CardEditorWindow] " +
                            $"Failed to delete payload asset: {payloadPath}");

                    if (!cardOk)
                        Debug.LogError($"[CardEditorWindow] " +
                            $"Failed to delete card asset: {cardPath}");
                }
            }

            _selectedEntryIndex = -1;
            Repaint();
        }

        private void DrawCardDefinitionCommonFields(CardDefinition card)
        {
            if (card == null) return;

            var so = new SerializedObject(card);
            so.Update();

            // These names must match CardDefinition's private fields.
            var idProp = so.FindProperty("id");
            var displayNameProp = so.FindProperty("displayName");

            var performerRuleProp = so.FindProperty("performerRule");
            var musicianTypeProp = so.FindProperty("musicianCharacterType");

            var spriteProp = so.FindProperty("cardSprite");

            var inspirationCostProp = so.FindProperty("inspirationCost");
            var inspirationGeneratedProp = so.FindProperty("inspirationGenerated");

            // [R5-e / D-R5-26=A] Resource cost pair. Lives on CardDefinition, not on a
            // CardEffectSpec: specs run AFTER the play commits, and a cost must be able
            // to refuse the play. Names must match CardDefinition's private fields.
            var resourceCostKeyProp = so.FindProperty("resourceCostStatusKey");
            var resourceCostAmountProp = so.FindProperty("resourceCostAmount");

            var cardTypeProp = so.FindProperty("cardType");
            var rarityProp = so.FindProperty("rarity");
            var keywordsProp = so.FindProperty("keywords");

            var audioTypeProp = so.FindProperty("audioType");
            var musicianAnimProp = so.FindProperty("musicianAnimation"); // nested CardAnimationData

            var exhaustAfterPlayProp = so.FindProperty("exhaustAfterPlay");
            var overrideReqTargetProp = so.FindProperty("overrideRequiresTargetSelection");
            var reqTargetOverrideValueProp = so.FindProperty("requiresTargetSelectionOverrideValue");

            EditorGUI.BeginChangeCheck();

            // Card profile
            EditorGUILayout.PropertyField(idProp);
            EditorGUILayout.PropertyField(displayNameProp);

            EditorGUILayout.Space(6);

            // Character
            EditorGUILayout.PropertyField(performerRuleProp);

            // Only show fixed performer enum when rule is FixedMusicianType.
            if (performerRuleProp != null &&
                performerRuleProp.enumValueIndex == (int)CardPerformerRule.FixedMusicianType)
            {
                EditorGUILayout.PropertyField(musicianTypeProp, new GUIContent("Fixed Musician"));
            }

            EditorGUILayout.Space(6);

            // Visuals / Economy
            EditorGUILayout.PropertyField(spriteProp);
            EditorGUILayout.PropertyField(inspirationCostProp);
            EditorGUILayout.PropertyField(inspirationGeneratedProp);

            // [ECON-2] Finisher y su solo.
            var isFinisherProp = so.FindProperty("isFinisher");
            if (isFinisherProp != null)
            {
                EditorGUILayout.PropertyField(isFinisherProp, new GUIContent("Finisher"));
                if (isFinisherProp.boolValue)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(so.FindProperty("finisherSoloStrategy"), new GUIContent("Solo: estrategia"));
                    EditorGUILayout.PropertyField(so.FindProperty("finisherSoloLeading"), new GUIContent("Solo: leading"));
                    EditorGUILayout.PropertyField(so.FindProperty("finisherSoloReplacesMelody"),
                        new GUIContent("Solo: sustituye la melodía", "[MUSICA-1] En el loop final el solo ocupa la Melody del solista; con Zig, la voz lo canta."));
                    EditorGUILayout.PropertyField(so.FindProperty("finisherSoloInstrument"),
                        new GUIContent("Solo: instrumento", "[MUSICA-1] Vacío = el primero permitido del perfil del músico."));                    EditorGUI.indentLevel--;
                }
            }

            // clamps
            if (inspirationCostProp != null && inspirationCostProp.intValue < 0) inspirationCostProp.intValue = 0;
            if (inspirationGeneratedProp != null && inspirationGeneratedProp.intValue < 0) inspirationGeneratedProp.intValue = 0;


            EditorGUILayout.Space(6);

            // [R5-e] Resource cost (the Voltage sink shipped in R5-d).
            DrawResourceCostSection(resourceCostKeyProp, resourceCostAmountProp, _registries);

            EditorGUILayout.Space(6);

            // Meta / Synergies
            EditorGUILayout.PropertyField(cardTypeProp);
            EditorGUILayout.PropertyField(rarityProp);
            EditorGUILayout.PropertyField(keywordsProp, includeChildren: true);

            EditorGUILayout.Space(6);

            // FX / Animation
            EditorGUILayout.PropertyField(audioTypeProp);
            EditorGUILayout.PropertyField(musicianAnimProp, includeChildren: true);

            EditorGUILayout.Space(6);

            // Play rules
            EditorGUILayout.PropertyField(exhaustAfterPlayProp);

            EditorGUILayout.PropertyField(overrideReqTargetProp, new GUIContent("Override Requires Target?"));
            if (overrideReqTargetProp != null && overrideReqTargetProp.boolValue)
                EditorGUILayout.PropertyField(reqTargetOverrideValueProp, new GUIContent("Requires Target"));

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(card, "Edit CardDefinition");
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(card);
                AssetDatabase.SaveAssets();
            }
            else
            {
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }


        private void DrawPayloadEditors(CardDefinition card)
        {
            if (card == null) return;

            if (!card.HasPayload || card.Payload == null)
            {
                EditorGUILayout.HelpBox("This card has no payload assigned.", MessageType.Warning);
                return;
            }

            // Action payload
            if (card.ActionPayload != null)
            {
                _showActionPayloadFields = EditorGUILayout.Foldout(
                    _showActionPayloadFields,
                    "ActionCardPayload",
                    toggleOnLabelClick: true);

                if (_showActionPayloadFields)
                {
                    EditorGUI.indentLevel++;
                    DrawActionPayloadEditor(card.ActionPayload, card);
                    EditorGUI.indentLevel--;
                }

                return;
            }

            // Composition payload
            if (card.CompositionPayload != null)
            {
                _showCompositionPayloadFields = EditorGUILayout.Foldout(
                    _showCompositionPayloadFields,
                    "CompositionCardPayload",
                    toggleOnLabelClick: true);

                if (_showCompositionPayloadFields)
                {
                    EditorGUI.indentLevel++;
                    DrawCompositionPayloadEditor(card.CompositionPayload, card);
                    EditorGUI.indentLevel--;
                }

                return;
            }

            EditorGUILayout.HelpBox(
                $"Unknown payload type: {card.Payload.GetType().Name}",
                MessageType.Info);
        }


        private void DrawActionPayloadEditor(ActionCardPayload payload, CardDefinition card)
        {
            if (payload == null) return;

            var so = new SerializedObject(payload);
            so.Update();

            var timingProp = so.FindProperty("actionTiming");
            var conditionsProp = so.FindProperty("conditions");

            // ✅ NEW: polymorphic card effects (SerializeReference list on CardPayload base)
            var effectsProp = so.FindProperty("effects");

            EditorGUI.BeginChangeCheck();

            EditorGUILayout.PropertyField(timingProp);
            EditorGUILayout.PropertyField(conditionsProp, includeChildren: true);

            EditorGUILayout.Space(8);
            DrawEffectsBlock(effectsProp, _registries);

            // [ETEREA-1 / 3b-2] What the card does when it fades unplayed (Ethereal only).
            EditorGUILayout.Space(4);
            DrawEtherealToggle(card);
            DrawEffectsBlock(so.FindProperty("fadeEffects"), _registries, onFade: true, isEthereal: card != null && card.IsEthereal);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(payload, "Edit ActionCardPayload");
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(payload);

                AssetDatabase.SaveAssets();
            }
            else
            {
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private void DrawCompositionPayloadEditor(CompositionCardPayload payload, CardDefinition card)
        {
            if (payload == null) return;

            var so = new SerializedObject(payload);
            so.Update();

            var primaryKindProp = so.FindProperty("primaryKind");
            var trackActionProp = so.FindProperty("trackAction");
            var partActionProp = so.FindProperty("partAction");
            var modifierEffectsProp = so.FindProperty("modifierEffects");

            // ✅ NEW: polymorphic card effects (SerializeReference list on CardPayload base)
            var effectsProp = so.FindProperty("effects");

            EditorGUI.BeginChangeCheck();

            EditorGUILayout.PropertyField(primaryKindProp);
            DrawTrackActionEditor(trackActionProp, payload);
            EditorGUILayout.PropertyField(partActionProp, includeChildren: true);
            EditorGUILayout.PropertyField(modifierEffectsProp, includeChildren: true);
            // AUTH-1 (D-AUTH1-1=A): PartEffect cross-links — per-entry jump into
            // the Effect Editor + a "New Effect…" shortcut. Assignment itself
            // stays on the PropertyField above.
            DrawModifierEffectShortcuts(payload);

            EditorGUILayout.Space(8);
            DrawEffectsBlock(effectsProp, _registries);

            // [ETEREA-1 / 3b-2] What the card does when it fades unplayed (Ethereal only).
            EditorGUILayout.Space(4);
            DrawEtherealToggle(card);
            DrawEffectsBlock(so.FindProperty("fadeEffects"), _registries, onFade: true, isEthereal: card != null && card.IsEthereal);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(payload, "Edit CompositionCardPayload");
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(payload);
                AssetDatabase.SaveAssets();

                // [JAM-3 / D4=C] Console trace once per edit. (Was inside a second,
                // unmatched EndChangeCheck — it popped a frame this method never
                // pushed, and re-ran the save. Removed.)
                if (HasTonalityAdoptionConflict(payload))
                {
                    Debug.LogWarning($"[CARD-VALIDATION] '{payload.name}': carries a " +
                        $"TonalityEffect AND a Backing bundle with " +
                        $"adoptProgressionTonality=ON. Adoption wins at compose time; " +
                        $"the TonalityEffect will not be heard. Remove one.");
                }
            }
            else
            {
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // [JAM-3 / D4=C] Re-evaluated on EVERY draw, not only on edit: the flag
            // lives on the Backing bundle and is normally flipped in the bundle's own
            // inspector, where this window receives no change event. Drawing it each
            // frame makes the conflict visible the next time the card is open,
            // wherever the flag changed.
            if (HasTonalityAdoptionConflict(payload))
            {
                EditorGUILayout.HelpBox(
                    "This card carries a TonalityEffect AND its Backing bundle has " +
                    "adoptProgressionTonality = ON. Adoption wins at compose time, so the " +
                    "TonalityEffect will not be heard. Remove one of the two.",
                    MessageType.Warning);
            }
        }

        // [JAM-1 / MGP-MEL-1b §2.6 / JAM-3 D4=C] A card cannot carry BOTH a
        // TonalityEffect and a Backing bundle with adoptProgressionTonality. The
        // composer cannot tell "default tonality" from "effect-pinned tonality", so
        // adoption wins SILENTLY at compose time and the TonalityEffect becomes a
        // lie the author cannot see. The pair is a property of the CARD (the bundle
        // alone has nothing to conflict with), so the check lives here and reads
        // the bundle's flag through the card's own reference — no package edit.
        private static bool HasTonalityAdoptionConflict(CompositionCardPayload payload)
            => payload?.TrackAction?.styleBundle is BackingCardConfigSO bkCfg
               && bkCfg.adoptProgressionTonality
               && CompositionCardClassifier.IsTonalityCard(payload);

        /// <summary>
        /// AUTH-1: read-only shortcut rows under the modifierEffects list.
        /// One row per assigned PartEffect (label + Edit + Ping) plus a
        /// "New Effect…" jump into the Effect Editor. Never mutates the list.
        /// </summary>
        private static void DrawModifierEffectShortcuts(CompositionCardPayload payload)
        {
            if (payload == null) return;

            var mods = payload.ModifierEffects;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("PartEffects", EditorStyles.miniBoldLabel);
                    GUILayout.FlexibleSpace();

                    if (GUILayout.Button("New Effect…", GUILayout.Width(100)))
                        PartEffectEditorWindow.Open();
                }

                if (mods == null || mods.Count == 0)
                {
                    EditorGUILayout.LabelField(
                        "No PartEffects assigned.", EditorStyles.miniLabel);
                    return;
                }

                for (int i = 0; i < mods.Count; i++)
                {
                    var fx = mods[i];

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (fx == null)
                        {
                            GUILayout.Label($"[{i}] <null>", EditorStyles.miniLabel);
                            continue;
                        }

                        string label;
                        try { label = fx.GetLabel(); }
                        catch { label = "<label error>"; }

                        GUILayout.Label(
                            $"[{i}] {fx.GetType().Name} — {label}",
                            EditorStyles.miniLabel, GUILayout.MinWidth(160));

                        GUILayout.FlexibleSpace();

                        if (GUILayout.Button("Edit", GUILayout.Width(44)))
                            PartEffectEditorWindow.OpenAndSelect(fx);

                        if (GUILayout.Button("Ping", GUILayout.Width(44)))
                            EditorGUIUtility.PingObject(fx);
                    }
                }
            }
        }

        // ---------------------------------------------------------------------
        // Composition payload QoL: TrackAction style-bundle creator
        // ---------------------------------------------------------------------

        private void DrawTrackActionEditor(SerializedProperty trackActionProp, CompositionCardPayload payload)
        {
            if (trackActionProp == null)
            {
                EditorGUILayout.HelpBox(
                    "CompositionCardPayload is missing expected property 'trackAction'.",
                    MessageType.Error);
                return;
            }

            var roleProp = trackActionProp.FindPropertyRelative("role");
            var styleBundleProp = trackActionProp.FindPropertyRelative("styleBundle");

            // If the descriptor shape changes, fall back to default drawing.
            if (roleProp == null || styleBundleProp == null)
            {
                EditorGUILayout.PropertyField(trackActionProp, includeChildren: true);
                return;
            }

            trackActionProp.isExpanded = EditorGUILayout.Foldout(
                trackActionProp.isExpanded,
                trackActionProp.displayName,
                toggleOnLabelClick: true);

            if (!trackActionProp.isExpanded)
                return;

            EditorGUI.indentLevel++;

            EditorGUILayout.PropertyField(roleProp);

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(styleBundleProp);

                using (new EditorGUI.DisabledScope(styleBundleProp.objectReferenceValue != null))
                {
                    if (GUILayout.Button("Create", GUILayout.Width(60)))
                        CreateAndAssignStyleBundle(roleProp, styleBundleProp, payload);
                }

                using (new EditorGUI.DisabledScope(styleBundleProp.objectReferenceValue == null))
                {
                    if (GUILayout.Button("Ping", GUILayout.Width(44)))
                        EditorGUIUtility.PingObject(styleBundleProp.objectReferenceValue);
                }
            }

            // Future-proofing: if TrackActionDescriptor gains more fields later,
            // render them automatically (excluding role/styleBundle which we already drew).
            var iter = trackActionProp.Copy();
            var end = iter.GetEndProperty();
            bool enterChildren = true;

            while (iter.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iter, end))
            {
                enterChildren = false;

                if (SerializedProperty.EqualContents(iter, roleProp) ||
                    SerializedProperty.EqualContents(iter, styleBundleProp))
                    continue;

                EditorGUILayout.PropertyField(iter, includeChildren: true);
            }

            EditorGUI.indentLevel--;
        }

        private void CreateAndAssignStyleBundle(
            SerializedProperty roleProp,
            SerializedProperty styleBundleProp,
            CompositionCardPayload payload)
        {
            string roleName = GetEnumNameSafe(roleProp);
            var bundleType = ResolveBundleTypeForRole(roleName);

            // Decide folder based on where the payload asset lives (keeps things tidy per musician/card set).
            string folder = GetDefaultStyleBundleFolder(payload, roleName);
            EnsureFolderExists(folder);

            string fileName = $"{payload.name}_{roleName}_StyleBundle.asset";
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{fileName}");

            var bundle = ScriptableObject.CreateInstance(bundleType) as TrackStyleBundleSO;
            if (bundle == null)
            {
                Debug.LogError($"[CardEditorWindow] Failed to create style bundle of type '{bundleType?.Name}'.");
                return;
            }

            // Best-effort: tag the bundle with the role (if enum parsing matches).
            try
            {
                bundle.appliesTo = (TrackRole)Enum.Parse(typeof(TrackRole), roleName);
            }
            catch { /* ignore */ }

            AssetDatabase.CreateAsset(bundle, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Assign back into the payload
            Undo.RecordObject(payload, "Assign Track Style Bundle");
            styleBundleProp.objectReferenceValue = bundle;
            styleBundleProp.serializedObject.ApplyModifiedProperties();

            EditorUtility.SetDirty(payload);

            Selection.activeObject = bundle;
            EditorGUIUtility.PingObject(bundle);
        }

        private static Type ResolveBundleTypeForRole(string roleName)
        {
            // Use literal strings to avoid compile-time coupling to enum members.
            return roleName switch
            {
                "Backing" => typeof(BackingCardConfigSO),
                "Melody" => typeof(MelodyCardConfigSO),
                "Harmony" => typeof(HarmonyCardConfigSO),
                "Rhythm" => typeof(RhythmCardConfigSO),
                "Bassline" => typeof(BasslineCardConfigSO),
                _ => typeof(TrackStyleBundleSO),
            };
        }

        private static string GetEnumNameSafe(SerializedProperty enumProp)
        {
            if (enumProp == null || enumProp.propertyType != SerializedPropertyType.Enum)
                return string.Empty;

            int idx = Mathf.Clamp(enumProp.enumValueIndex, 0, enumProp.enumNames.Length - 1);
            return enumProp.enumNames[idx];
        }

        private static string GetDefaultStyleBundleFolder(CompositionCardPayload payload, string roleName)
        {
            // Fallback if payload isn't an asset (should be rare in this tool).
            const string fallbackRoot = "Assets/Resources/Data/Cards/StyleBundles";

            string payloadPath = payload != null ? AssetDatabase.GetAssetPath(payload) : null;
            if (string.IsNullOrWhiteSpace(payloadPath))
                return $"{fallbackRoot}/{roleName}";

            payloadPath = payloadPath.Replace("\\", "/");
            string payloadFolder = Path.GetDirectoryName(payloadPath)?.Replace("\\", "/");
            if (string.IsNullOrWhiteSpace(payloadFolder))
                return $"{fallbackRoot}/{roleName}";

            // Expected: .../<Musician>_Cards/Payloads
            // Target:   .../<Musician>_Cards/StyleBundles/<Role>
            string musicianRoot = Path.GetDirectoryName(payloadFolder)?.Replace("\\", "/");
            if (string.IsNullOrWhiteSpace(musicianRoot))
                return $"{fallbackRoot}/{roleName}";

            return $"{musicianRoot}/StyleBundles/{roleName}";
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
                return;

            folderPath = folderPath.Replace("\\", "/");
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            // Create recursively: Assets/.../A/B/C
            var parts = folderPath.Split('/');
            if (parts.Length == 0) return;

            string cur = parts[0]; // "Assets"
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        private static bool _effectsFoldout = true;
        private static bool _fadeEffectsFoldout = true;

        // [ETEREA-1 / 3g] The keyword IS the rule (D3=A), and it lives in the card's Keywords list,
        // far from the fade block. This toggle edits that list from here, so a new card (Create Card)
        // can be made Ethereal where its fade effects are authored.
        private static void DrawEtherealToggle(CardDefinition card)
        {
            if (card == null) return;
            DrawUnplayableToggle(card);   // [ETEREA-2] same list, same place
            var cso = new SerializedObject(card);
            var kw = cso.FindProperty("keywords");
            if (kw == null) return;

            int at = -1;
            for (int i = 0; i < kw.arraySize; i++)
                if (kw.GetArrayElementAtIndex(i).enumValueIndex == (int)SpecialKeywords.Ethereal) { at = i; break; }

            bool now = EditorGUILayout.ToggleLeft(
                new GUIContent("Etérea (Ethereal)",
                    "Si sigue en la mano al acabar la canción, se desvanece (agotada hasta el final del gig) " +
                    "y dispara sus efectos al desvanecerse. Edita la lista Keywords de la carta."),
                at >= 0);
            if (now == (at >= 0)) return;

            if (now)
            {
                kw.InsertArrayElementAtIndex(kw.arraySize);
                kw.GetArrayElementAtIndex(kw.arraySize - 1).enumValueIndex = (int)SpecialKeywords.Ethereal;
            }
            else kw.DeleteArrayElementAtIndex(at);

            Undo.RecordObject(card, now ? "Make card Ethereal" : "Remove Ethereal");
            cso.ApplyModifiedProperties();
            EditorUtility.SetDirty(card);
            Debug.Log($"[ETEREA] {card.Id}: {(now ? "ahora es Etérea" : "ya no es Etérea")} (Keywords).");
        }

        // [ETEREA-2 / D1=A] Unplayable is a keyword that IS the rule, like Ethereal: the card can
        // never be played from the hand. Typical pair: Unplayable + Ethereal with fade effects.
        private static void DrawUnplayableToggle(CardDefinition card)
        {
            var cso = new SerializedObject(card);
            var kw = cso.FindProperty("keywords");
            if (kw == null) return;

            int at = -1;
            for (int i = 0; i < kw.arraySize; i++)
                if (kw.GetArrayElementAtIndex(i).enumValueIndex == (int)SpecialKeywords.Unplayable) { at = i; break; }

            bool now = EditorGUILayout.ToggleLeft(
                new GUIContent("Injugable (Unplayable)",
                    "No se puede jugar desde la mano: solo ocupa un sitio. Con Etérea, se va al acabar la " +
                    "canción y dispara sus efectos al desvanecerse. Edita la lista Keywords de la carta."),
                at >= 0);
            if (now == (at >= 0)) return;

            if (now)
            {
                kw.InsertArrayElementAtIndex(kw.arraySize);
                kw.GetArrayElementAtIndex(kw.arraySize - 1).enumValueIndex = (int)SpecialKeywords.Unplayable;
            }
            else kw.DeleteArrayElementAtIndex(at);

            Undo.RecordObject(card, now ? "Make card Unplayable" : "Remove Unplayable");
            cso.ApplyModifiedProperties();
            EditorUtility.SetDirty(card);
            Debug.Log($"[ETEREA-2] {card.Id}: {(now ? "ahora es Injugable" : "ya no es Injugable")} (Keywords).");
        }

        // [ETEREA-1 / 3b-2] onFade draws the payload's fadeEffects list with the same rows,
        // a menu that greys out effects that do nothing after the song, single targets turned
        // into their random twin on add, and the shared D5 checks (FadeEffectsAuthoring).
        private static void DrawEffectsBlock(SerializedProperty effectsProp, ALWTTTProjectRegistriesSO registries,
                                             bool onFade = false, bool isEthereal = true)
        {
            if (effectsProp == null)
            {
                EditorGUILayout.HelpBox(
                    onFade ? "Fade Effects list not found (expected private field 'fadeEffects' on CardPayload)."
                           : "Effects list not found (expected private field 'effects' on CardPayload).",
                    MessageType.Error);
                return;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                bool open = EditorGUILayout.Foldout(
                    onFade ? _fadeEffectsFoldout : _effectsFoldout,
                    onFade ? $"Al desvanecerse (Fade Effects) ({effectsProp.arraySize})"
                           : $"Effects (New) ({effectsProp.arraySize})",
                    toggleOnLabelClick: true);
                if (onFade) _fadeEffectsFoldout = open; else _effectsFoldout = open;

                if (!open)
                    return;

                if (onFade && !isEthereal && effectsProp.arraySize == 0)
                    EditorGUILayout.LabelField("Marca «Etérea» arriba para que se disparen: solo una carta etérea " +
                                               "que sigue en la mano al acabar la canción se desvanece.", EditorStyles.wordWrappedMiniLabel);

                EditorGUI.indentLevel++;

                for (int i = 0; i < effectsProp.arraySize; i++)
                {
                    var el = effectsProp.GetArrayElementAtIndex(i);
                    if (el == null) continue;

                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUILayout.Label(BuildEffectLabel(el, i), EditorStyles.boldLabel);
                            GUILayout.FlexibleSpace();

                            using (new EditorGUI.DisabledScope(i == 0))
                            {
                                if (GUILayout.Button("↑", GUILayout.Width(26)))
                                {
                                    effectsProp.MoveArrayElement(i, i - 1);
                                    GUI.changed = true;
                                }
                            }

                            using (new EditorGUI.DisabledScope(i == effectsProp.arraySize - 1))
                            {
                                if (GUILayout.Button("↓", GUILayout.Width(26)))
                                {
                                    effectsProp.MoveArrayElement(i, i + 1);
                                    GUI.changed = true;
                                }
                            }

                            if (GUILayout.Button("Remove", GUILayout.Width(70)))
                            {
                                effectsProp.DeleteArrayElementAtIndex(i);
                                GUI.changed = true;
                                break;
                            }
                        }

                        DrawEffectFields(el, registries, i);
                    }
                }

                EditorGUILayout.Space(4);

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();

                    if (GUILayout.Button("Add Effect…", GUILayout.Width(120)))
                    {
                        var menu = new GenericMenu();
                        AddEffectItem(menu, effectsProp, "Apply Status Effect", () => new ApplyStatusEffectSpec(), onFade);
                        AddEffectItem(menu, effectsProp, "Modify Vibe", () => new ModifyVibeSpec(), onFade);
                        AddEffectItem(menu, effectsProp, "Modify Stress", () => new ModifyStressSpec(), onFade);
                        AddEffectItem(menu, effectsProp, "Draw Cards", () => new DrawCardsSpec(), onFade);
                        AddEffectItem(menu, effectsProp, "Add Inspiration per Loop", () => new AddInspirationPerLoopSpec(), onFade);
                        // [R4 / D-R0-1=A] Reveal Preferences (Read the Room).
                        AddEffectItem(menu, effectsProp, "Reveal Preferences", () => new RevealPreferencesSpec(), onFade);
                        // [R5-e] Grant Bonus Loop — the R5-d effect. This menu had aged
                        // behind the importer (six entries vs seven discriminators), so the
                        // effect could only be added by importing JSON, never by hand.
                        AddEffectItem(menu, effectsProp, "Grant Bonus Loop", () => new GrantBonusLoopSpec(), onFade);
                        menu.ShowAsContext();
                    }
                }

                if (onFade)
                    FadeEffectsAuthoring.DrawChecks(effectsProp, isEthereal);

                EditorGUI.indentLevel--;
            }
        }

        private static void AddEffectItem(GenericMenu menu, SerializedProperty list, string label,
                                          Func<CardEffectSpec> make, bool onFade)
        {
            var probe = make();
            if (onFade && Array.IndexOf(FadeEffectsAuthoring.NotOnFade, probe.GetType()) >= 0)
            {
                menu.AddDisabledItem(new GUIContent(label + FadeEffectsAuthoring.NotOnFadeSuffix));
                return;
            }
            menu.AddItem(new GUIContent(label), false, () =>
            {
                var spec = make();
                if (onFade) FadeEffectsAuthoring.UseRandomTwin(spec);
                int idx = list.arraySize;
                AddEffect(list, spec);
                FadeEffectsAuthoring.LogAdded(list.serializedObject.targetObject, spec.GetType(), onFade, idx);
            });
        }

        private static void AddEffect(SerializedProperty effectsProp, CardEffectSpec instance)
        {
            if (effectsProp == null || instance == null) return;

            int idx = effectsProp.arraySize;
            effectsProp.InsertArrayElementAtIndex(idx);
            var el = effectsProp.GetArrayElementAtIndex(idx);
            el.managedReferenceValue = instance;

            // GenericMenu callbacks run outside the OnGUI pass that created
            // the SerializedObject, so EndChangeCheck never fires.
            // Commit immediately.
            effectsProp.serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(effectsProp.serializedObject.targetObject);

            GUI.changed = true;
        }

        private static string BuildEffectLabel(SerializedProperty el, int index)
        {
            // managedReferenceFullTypename: "AssemblyName TypeName"
            var full = el.managedReferenceFullTypename ?? string.Empty;
            var typeName = full;
            int space = full.IndexOf(' ');
            if (space >= 0 && space < full.Length - 1)
                typeName = full.Substring(space + 1);

            // strip namespace for readability
            int lastDot = typeName.LastIndexOf('.');
            if (lastDot >= 0 && lastDot < typeName.Length - 1)
                typeName = typeName.Substring(lastDot + 1);

            // Special labels when possible
            if (typeName == nameof(DrawCardsSpec))
            {
                var countProp = el.FindPropertyRelative("count");
                int c = countProp != null ? countProp.intValue : 0;
                return $"[{index}] DrawCards x{c}";
            }

            if (typeName == nameof(ApplyStatusEffectSpec))
            {
                var statusProp = el.FindPropertyRelative("status");
                var so = statusProp != null ? statusProp.objectReferenceValue as StatusEffectSO : null;
                string name = so != null ? (string.IsNullOrWhiteSpace(so.DisplayName) ? so.name : so.DisplayName) : "<null>";
                return $"[{index}] ApplyStatus: {name}";
            }

            if (typeName == nameof(ModifyVibeSpec))
            {
                var amountProp = el.FindPropertyRelative("amount");
                var targetProp = el.FindPropertyRelative("targetType");
                int a = amountProp != null ? amountProp.intValue : 0;
                string tgt = targetProp != null ? targetProp.enumDisplayNames[targetProp.enumValueIndex] : "?";
                string sign = a >= 0 ? "+" : string.Empty;
                return $"[{index}] ModifyVibe {sign}{a} ({tgt})";
            }

            if (typeName == nameof(ModifyStressSpec))
            {
                var amountProp = el.FindPropertyRelative("amount");
                var targetProp = el.FindPropertyRelative("targetType");
                int a = amountProp != null ? amountProp.intValue : 0;
                string tgt = targetProp != null ? targetProp.enumDisplayNames[targetProp.enumValueIndex] : "?";
                string sign = a >= 0 ? "+" : string.Empty;
                return $"[{index}] ModifyStress {sign}{a} ({tgt})";
            }

            if (typeName == nameof(AddInspirationPerLoopSpec))
            {
                var amountProp = el.FindPropertyRelative("amountPerLoop");
                int a = amountProp != null ? amountProp.intValue : 0;
                return $"[{index}] +{a} Inspiration/loop";
            }

            if (typeName == nameof(RevealPreferencesSpec))
            {
                var targetProp = el.FindPropertyRelative("targetType");
                string tgt = targetProp != null ? targetProp.enumDisplayNames[targetProp.enumValueIndex] : "?";
                return $"[{index}] RevealPreferences ({tgt})";
            }

            return $"[{index}] {typeName}";
        }

        private static void DrawEffectFields(SerializedProperty el, ALWTTTProjectRegistriesSO registries, int row)
        {
            var statusProp = el.FindPropertyRelative("status");
            if (statusProp != null)
            {
                DrawStatusEffectPicker(statusProp, registries);

                if (statusProp.objectReferenceValue == null)
                {
                    EditorGUILayout.HelpBox(
                        $"Row {row}: ApplyStatusEffectSpec requires a non-null StatusEffectSO reference.",
                        MessageType.Warning);
                }

                var targetProp = el.FindPropertyRelative("targetType");
                var stacksProp = el.FindPropertyRelative("stacksDelta");
                var delayProp = el.FindPropertyRelative("delay");

                if (targetProp != null) EditorGUILayout.PropertyField(targetProp);
                if (stacksProp != null) EditorGUILayout.PropertyField(stacksProp);
                if (delayProp != null) EditorGUILayout.PropertyField(delayProp);

                return;
            }

            EditorGUILayout.PropertyField(el, includeChildren: true);
        }

        /// <summary>
        /// [R5-e] Resource cost pair on CardDefinition (D-R5-26=A). Two authoring
        /// affordances beyond a bare pair of PropertyFields:
        ///  (a) the amount is only drawn once a key exists — an amount without a key is
        ///      inert, so drawing it unconditionally invites authoring a cost that never
        ///      charges;
        ///  (b) the key is validated SOFTLY against the project catalogues. Never an
        ///      error: the key resolves against the PAYER's catalogue at runtime and this
        ///      window cannot know who will play the card.
        /// </summary>
        private static void DrawResourceCostSection(
            SerializedProperty keyProp,
            SerializedProperty amountProp,
            ALWTTTProjectRegistriesSO registries)
        {
            if (keyProp == null || amountProp == null) return;

            EditorGUILayout.LabelField("Resource Cost", EditorStyles.boldLabel);

            EditorGUILayout.PropertyField(keyProp, new GUIContent(
                "Cost Status Key",
                "Status key spent by whoever plays this card (e.g. \"voltage\"). " +
                "Leave empty for no resource cost."));

            string key = keyProp.stringValue;
            bool hasKey = !string.IsNullOrWhiteSpace(key);

            if (!hasKey)
            {
                // An amount with no key charges nothing. Do not hide non-zero data:
                // silent inert state is exactly what an authoring UI must not produce.
                if (amountProp.intValue != 0)
                {
                    EditorGUILayout.PropertyField(amountProp, new GUIContent("Cost Amount"));
                    EditorGUILayout.HelpBox(
                        "An amount is set but the key is empty, so this card costs nothing " +
                        "(HasResourceCost needs BOTH). Clear the amount or set a key.",
                        MessageType.Warning);
                }
                return;
            }

            EditorGUILayout.PropertyField(amountProp, new GUIContent("Cost Amount"));
            if (amountProp.intValue < 0) amountProp.intValue = 0;

            if (amountProp.intValue == 0)
            {
                EditorGUILayout.HelpBox(
                    "Amount is 0, so this card has no resource cost (HasResourceCost needs amount > 0).",
                    MessageType.Info);
            }

            if (!TryCheckResourceCostKey(key, registries, out bool known))
            {
                EditorGUILayout.HelpBox(
                    "Status catalogues are not wired on the project registries, so the key " +
                    "could not be checked here. It is still resolved at runtime.",
                    MessageType.Info);
            }
            else if (!known)
            {
                EditorGUILayout.HelpBox(
                    $"No StatusEffectSO with key '{key.Trim()}' is registered in either catalogue. " +
                    "This is a warning, not an error — the key resolves against the PAYER's " +
                    "catalogue at runtime and this window cannot know who will pay. " +
                    "Check the spelling if that is unexpected.",
                    MessageType.Warning);
            }
        }

        /// <summary>
        /// Checks a cost key through the catalogue's OWN lookup, so the editor check
        /// cannot drift from runtime semantics (StatusEffectCatalogueSO.ContainsKey trims
        /// and compares OrdinalIgnoreCase). Returns false when there is nothing wired to
        /// check against — "unknown" and "absent" are different answers.
        /// </summary>
        private static bool TryCheckResourceCostKey(
            string key, ALWTTTProjectRegistriesSO registries, out bool known)
        {
            known = false;

            var musicians = registries != null ? registries.StatusCatalogueMusicians : null;
            var audience = registries != null ? registries.StatusCatalogueAudience : null;
            if (musicians == null && audience == null) return false;

            known = (musicians != null && musicians.ContainsKey(key))
                 || (audience != null && audience.ContainsKey(key));
            return true;
        }

        private static void DrawStatusEffectPicker(SerializedProperty statusProp, ALWTTTProjectRegistriesSO registries)
        {
            // Build combined list across both catalogues post-MB2 split.
            var musiciansCat = registries != null ? registries.StatusCatalogueMusicians : null;
            var audienceCat = registries != null ? registries.StatusCatalogueAudience : null;

            var musicianList = new List<StatusEffectSO>();
            var audienceList = new List<StatusEffectSO>();

            if (musiciansCat?.Effects != null)
            {
                for (int i = 0; i < musiciansCat.Effects.Count; i++)
                    if (musiciansCat.Effects[i] != null) musicianList.Add(musiciansCat.Effects[i]);
            }
            if (audienceCat?.Effects != null)
            {
                for (int i = 0; i < audienceCat.Effects.Count; i++)
                    if (audienceCat.Effects[i] != null) audienceList.Add(audienceCat.Effects[i]);
            }

            // Fallback: no catalogues at all → plain object field (legacy behaviour).
            if (musicianList.Count == 0 && audienceList.Count == 0)
            {
                EditorGUILayout.PropertyField(statusProp);
                return;
            }

            var currentObj = statusProp.objectReferenceValue as StatusEffectSO;
            string currentLabel = currentObj != null
                ? (string.IsNullOrWhiteSpace(currentObj.DisplayName) ? currentObj.name : currentObj.DisplayName)
                : "<None>";

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel("Status");

                if (EditorGUILayout.DropdownButton(
                    new GUIContent(currentLabel),
                    FocusType.Keyboard,
                    EditorStyles.popup))
                {
                    var menu = new GenericMenu();

                    menu.AddItem(new GUIContent("<None>"), currentObj == null, () =>
                    {
                        statusProp.objectReferenceValue = null;
                        statusProp.serializedObject.ApplyModifiedProperties();
                        EditorUtility.SetDirty(statusProp.serializedObject.targetObject);
                    });

                    menu.AddSeparator("");

                    for (int i = 0; i < musicianList.Count; i++)
                    {
                        var captured = musicianList[i];
                        string name = string.IsNullOrWhiteSpace(captured.DisplayName) ? captured.name : captured.DisplayName;
                        menu.AddItem(new GUIContent($"Musicians/{name}"), captured == currentObj, () =>
                        {
                            statusProp.objectReferenceValue = captured;
                            statusProp.serializedObject.ApplyModifiedProperties();
                            EditorUtility.SetDirty(statusProp.serializedObject.targetObject);
                        });
                    }

                    for (int i = 0; i < audienceList.Count; i++)
                    {
                        var captured = audienceList[i];
                        string name = string.IsNullOrWhiteSpace(captured.DisplayName) ? captured.name : captured.DisplayName;
                        menu.AddItem(new GUIContent($"Audience/{name}"), captured == currentObj, () =>
                        {
                            statusProp.objectReferenceValue = captured;
                            statusProp.serializedObject.ApplyModifiedProperties();
                            EditorUtility.SetDirty(statusProp.serializedObject.targetObject);
                        });
                    }

                    menu.ShowAsContext();
                }
            }
        }

        // --- Loading ----------------------------------------------------------

        private void EnsureGenericCatalogLoaded()
        {
            if (_loadedGenericCatalog != null) return;

            string[] guids = AssetDatabase.FindAssets("t:GenericCardCatalogSO");
            if (guids == null || guids.Length == 0)
            {
                Debug.LogWarning("[CardEditorWindow] No GenericCardCatalogSO assets found in project.");
                return;
            }

            // Prefer assets whose name does NOT contain "Test".
            GenericCardCatalogSO best = null;
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<GenericCardCatalogSO>(path);
                if (asset == null) continue;

                if (best == null) best = asset;
                if (!asset.name.Contains("Test", StringComparison.OrdinalIgnoreCase))
                {
                    best = asset;
                    break;
                }
            }

            _loadedGenericCatalog = best;
        }

        private void RefreshMusicianCache()
        {
            _musicianCache.Clear();

            string[] guids = AssetDatabase.FindAssets("t:MusicianCharacterData");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<MusicianCharacterData>(path);
                if (asset == null) continue;

                var type = asset.CharacterType;
                if (type == MusicianCharacterType.None) continue;

                _musicianCache[type] = asset;
            }
        }

        private void TryLoadSelectedMusicianAndCatalog()
        {
            _selectedEntryIndex = -1;
            _loadedCatalog = null;
            _loadedMusicianData = null;

            if (_selectedMusician == MusicianCharacterType.None)
                return;

            if (!_musicianCache.TryGetValue(_selectedMusician, out var musicianData) || musicianData == null)
            {
                Debug.LogWarning($"[CardEditorWindow] No MusicianCharacterData found for '{_selectedMusician}'.");
                return;
            }

            _loadedMusicianData = musicianData;
            _loadedCatalog = _loadedMusicianData.CardCatalog;

            Repaint();
        }

        private void CreateAndAssignCatalog()
        {
            if (_loadedMusicianData == null)
                return;

            if (_loadedMusicianData.CardCatalog != null)
            {
                _loadedCatalog = _loadedMusicianData.CardCatalog;
                return;
            }

            string musicianPath = AssetDatabase.GetAssetPath(_loadedMusicianData);
            string folder = Path.GetDirectoryName(musicianPath) ?? "Assets";
            string safeName = $"{_loadedMusicianData.CharacterType}_CardCatalogData";
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(folder, safeName + ".asset"));

            var catalog = CreateInstance<MusicianCardCatalogData>();
            AssetDatabase.CreateAsset(catalog, assetPath);

            // Set musicianType (private) via SerializedObject
            var catalogSO = new SerializedObject(catalog);
            var musicianTypeProp = catalogSO.FindProperty("musicianType");
            if (musicianTypeProp != null)
                musicianTypeProp.enumValueIndex = (int)_loadedMusicianData.CharacterType;
            catalogSO.ApplyModifiedPropertiesWithoutUndo();

            // Assign to musician (private) via SerializedObject
            Undo.RecordObject(_loadedMusicianData, "Assign Musician Card Catalog");
            var musicianSO = new SerializedObject(_loadedMusicianData);
            var cardCatalogProp = musicianSO.FindProperty("cardCatalog");
            if (cardCatalogProp != null)
                cardCatalogProp.objectReferenceValue = catalog;
            musicianSO.ApplyModifiedProperties();

            EditorUtility.SetDirty(catalog);
            EditorUtility.SetDirty(_loadedMusicianData);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            _loadedCatalog = catalog;
            _selectedEntryIndex = -1;

            Debug.Log($"[CardEditorWindow] Created catalog: {assetPath}");
        }

        private bool TryGetSelectedEntry(out MusicianCardEntry entry)
        {
            entry = null;
            if (_loadedCatalog == null) return false;

            var entries = _loadedCatalog.Entries;
            if (entries == null) return false;

            if (_selectedEntryIndex < 0 || _selectedEntryIndex >= entries.Count) return false;

            entry = entries[_selectedEntryIndex];
            return entry != null;
        }

        private string BuildSuggestedId()
        {
            if (_loadedMusicianData == null || _loadedCatalog == null)
                return null;

            string musicianToken = ToSafeToken(
                string.IsNullOrWhiteSpace(_loadedMusicianData.CharacterId)
                    ? _selectedMusician.ToString()
                    : _loadedMusicianData.CharacterId,
                "Musician");

            string kindToken = GetKindToken(_newKind);

            string tagToken = ToSafeToken(
                string.IsNullOrWhiteSpace(_newNameTag)
                    ? GetDefaultTagForKind(_newKind)
                    : _newNameTag,
                "Card");

            string displayToken = ToSafeToken(
                string.IsNullOrWhiteSpace(_newDisplayName) ? "Card" : _newDisplayName,
                "Card");

            string prefix = $"{musicianToken}_{kindToken}_{tagToken}_";

            int max = 0;
            var entries = _loadedCatalog.Entries;
            if (entries != null)
            {
                foreach (var e in entries)
                {
                    var c = e?.card;
                    if (c == null) continue;

                    string id = c.Id;
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    if (!id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;

                    if (TryParseSequenceAfterPrefix(id, prefix, out int seq))
                        max = Mathf.Max(max, seq);
                }
            }

            int next = max + 1;
            return $"{prefix}{next:D3}_{displayToken}";
        }

        private string GetKindToken(CardAssetFactory.CreateCardKind kind)
        {
            if (_useCompactKindTokens)
            {
                return kind switch
                {
                    CardAssetFactory.CreateCardKind.Action => "A",
                    CardAssetFactory.CreateCardKind.Composition => "C",
                    _ => kind.ToString()
                };
            }

            return kind.ToString();
        }

        private static string GetDefaultTagForKind(CardAssetFactory.CreateCardKind kind)
        {
            return kind switch
            {
                CardAssetFactory.CreateCardKind.Action => "Action",
                CardAssetFactory.CreateCardKind.Composition => "Composition",
                _ => "Card"
            };
        }

        private static bool TryParseSequenceAfterPrefix(string id, string prefix, out int seq)
        {
            seq = 0;

            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(prefix))
                return false;

            if (!id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            string tail = id.Substring(prefix.Length);
            if (tail.Length < 3)
                return false;

            return int.TryParse(tail.Substring(0, 3), out seq);
        }

        private static string ToSafeToken(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return fallback;

            var sb = new StringBuilder(raw.Length);
            bool upperNext = true;

            foreach (char ch in raw.Trim())
            {
                if (char.IsLetterOrDigit(ch))
                {
                    sb.Append(upperNext ? char.ToUpperInvariant(ch) : ch);
                    upperNext = false;
                }
                else
                {
                    upperNext = true;
                }
            }

            return sb.Length > 0 ? sb.ToString() : fallback;
        }

        private static void RenameCreatedAssetsToMatchId(CardDefinition card)
        {
            if (card == null) return;

            string baseName = ToSafeToken(card.Id, "Card");
            RenameAssetIfNeeded(card, baseName);

            if (card.Payload != null)
                RenameAssetIfNeeded(card.Payload, $"{baseName}_Payload");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void RenameAssetIfNeeded(UnityEngine.Object obj, string desiredName)
        {
            if (obj == null || string.IsNullOrWhiteSpace(desiredName))
                return;

            string path = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrWhiteSpace(path))
                return;

            string currentName = Path.GetFileNameWithoutExtension(path);
            if (string.Equals(currentName, desiredName, StringComparison.Ordinal))
                return;

            string err = AssetDatabase.RenameAsset(path, desiredName);
            if (!string.IsNullOrEmpty(err))
                Debug.LogWarning($"[CardEditorWindow] Could not rename asset '{path}' -> '{desiredName}': {err}");
        }

        private void SyncFromAssets()
        {
            if (_loadedCatalog == null || _loadedMusicianData == null)
                return;

            // Keep selection stable by tracking the selected card asset (not the index).
            CardDefinition previouslySelected = null;
            if (TryGetSelectedEntry(out var selectedEntry) && selectedEntry?.card != null)
                previouslySelected = selectedEntry.card;

            // Build a set of existing cards to prevent duplicates.
            var existing = new HashSet<CardDefinition>();
            var entries = _loadedCatalog.Entries;
            if (entries != null)
            {
                foreach (var e in entries)
                    if (e?.card != null)
                        existing.Add(e.card);
            }

            // Find all CardDefinition assets in the project.
            string[] guids = AssetDatabase.FindAssets("t:CardDefinition");

            int added = 0;
            int skippedDuplicates = 0;
            int skippedNotForMusician = 0;

            Undo.RecordObject(_loadedCatalog, "Sync Musician Card Catalog");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var card = AssetDatabase.LoadAssetAtPath<CardDefinition>(path);
                if (card == null)
                    continue;

                // Only sync cards explicitly tied to a fixed performer of this musician.
                if (!card.RequiresFixedPerformer || card.FixedPerformerType != _selectedMusician)
                {
                    skippedNotForMusician++;
                    continue;
                }

                if (existing.Contains(card))
                {
                    skippedDuplicates++;
                    continue;
                }

                // Append new entry (does NOT reorder existing entries -> selection index remains valid)
                entries.Add(new MusicianCardEntry
                {
                    card = card,
                    flags = CardAcquisitionFlags.UnlockedByDefault,
                    starterCopies = 1,
                    unlockId = null
                });

                existing.Add(card);
                added++;
            }

            EditorUtility.SetDirty(_loadedCatalog);
            AssetDatabase.SaveAssets();

            // Restore selection by card reference (stable even if list changes).
            if (previouslySelected != null)
                _selectedEntryIndex = FindEntryIndexByCard(previouslySelected);

            Repaint();

            EditorUtility.DisplayDialog(
                "Sync From Assets",
                $"Added: {added}\n" +
                $"Skipped (duplicates): {skippedDuplicates}\n" +
                $"Skipped (not for this musician): {skippedNotForMusician}",
                "OK");
        }

        private int FindEntryIndexByCard(CardDefinition card)
        {
            if (_loadedCatalog == null || card == null)
                return -1;

            var entries = _loadedCatalog.Entries;
            if (entries == null)
                return -1;

            for (int i = 0; i < entries.Count; i++)
                if (entries[i]?.card == card)
                    return i;

            return -1;
        }

        // -----------------------------------------------------------------
        // CE-E1: Clone Card + New-Card presets
        // -----------------------------------------------------------------

        /// <summary>
        /// Clone the selected card into a fully independent card: a new
        /// CardDefinition asset, a deep-copied payload asset, and — for
        /// Composition cards — a CLONED style-bundle asset. (Manual Ctrl+D
        /// leaves the duplicate pointing at the SOURCE bundle, so editing the
        /// copy's palette/override mutates the original; this is the bug we fix.)
        /// New id/displayName are derived from the source.
        /// </summary>
        private void CloneSelectedCard()
        {
            if (_loadedCatalog == null)
                return;

            if (!TryGetSelectedEntry(out var entry) || entry == null || entry.card == null)
                return;

            var sourceCard = entry.card;
            var sourcePayload = sourceCard.Payload;

            string sourceCardPath = AssetDatabase.GetAssetPath(sourceCard);
            if (string.IsNullOrEmpty(sourceCardPath))
            {
                EditorUtility.DisplayDialog("Clone Card",
                    "The selected card is not a saved asset, so it cannot be cloned.", "OK");
                return;
            }

            string cardFolder = Path.GetDirectoryName(sourceCardPath)?.Replace("\\", "/");
            if (string.IsNullOrEmpty(cardFolder))
            {
                EditorUtility.DisplayDialog("Clone Card",
                    "Could not resolve the source card's folder.", "OK");
                return;
            }

            // 1) Clone identity (D2): "<name> (Clone)" + a catalog-unique id.
            string sourceDisplay = new SerializedObject(sourceCard)
                .FindProperty("displayName")?.stringValue;
            if (string.IsNullOrWhiteSpace(sourceDisplay))
                sourceDisplay = sourceCard.Id;

            string cloneDisplay = $"{sourceDisplay} (Clone)";
            string cloneId = MakeUniqueCloneId(sourceCard.Id);
            string safeBase = ToSafeToken(cloneId, "Card");

            // 2) Deep-copy the payload asset (Instantiate => own serialized copy;
            //    SerializeReference effect data is copied, shared asset references
            //    such as palettes stay shared by design). Lands beside the source.
            CardPayload clonedPayload = null;
            if (sourcePayload != null)
            {
                string sourcePayloadFolder = Path.GetDirectoryName(
                    AssetDatabase.GetAssetPath(sourcePayload))?.Replace("\\", "/");
                if (string.IsNullOrEmpty(sourcePayloadFolder))
                    sourcePayloadFolder = $"{cardFolder}/Payloads";
                EnsureFolderExists(sourcePayloadFolder);

                clonedPayload = UnityEngine.Object.Instantiate(sourcePayload);
                string payloadPath = AssetDatabase.GenerateUniqueAssetPath(
                    $"{sourcePayloadFolder}/{safeBase}_Payload.asset");
                AssetDatabase.CreateAsset(clonedPayload, payloadPath);
            }

            // 3) Clone the card asset, repoint at the cloned payload, set id/name.
            //    Filenames match the post-wizard convention ({id}, {id}_Payload).
            var clonedCard = UnityEngine.Object.Instantiate(sourceCard);
            string clonedCardPath = AssetDatabase.GenerateUniqueAssetPath(
                $"{cardFolder}/{safeBase}.asset");
            AssetDatabase.CreateAsset(clonedCard, clonedCardPath);

            var clonedCardSo = new SerializedObject(clonedCard);
            SetString(clonedCardSo, "id", cloneId);
            SetString(clonedCardSo, "displayName", cloneDisplay);
            SetObject(clonedCardSo, "payload", clonedPayload);
            clonedCardSo.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(clonedCard);
            if (clonedPayload != null)
                EditorUtility.SetDirty(clonedPayload);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 4) Clone the referenced style bundle (the Ctrl+D bug fix).
            TrackStyleBundleSO clonedBundle = null;
            if (clonedPayload is CompositionCardPayload clonedComposition)
                clonedBundle = CloneAndRepointStyleBundle(clonedComposition);

            // 5) Register in the catalog, mirroring the source entry's acquisition
            //    settings. Clean up the new assets if the add is rejected.
            if (!MusicianCatalogService.TryAddEntry(
                    _loadedCatalog,
                    clonedCard,
                    entry.flags,
                    entry.starterCopies,
                    entry.unlockId,
                    out var newIndex,
                    out var addErr))
            {
                string cleanupCardPath = AssetDatabase.GetAssetPath(clonedCard);
                string cleanupPayloadPath = clonedPayload != null
                    ? AssetDatabase.GetAssetPath(clonedPayload) : null;
                string cleanupBundlePath = clonedBundle != null
                    ? AssetDatabase.GetAssetPath(clonedBundle) : null;

                if (!string.IsNullOrEmpty(cleanupBundlePath))
                    AssetDatabase.DeleteAsset(cleanupBundlePath);
                if (!string.IsNullOrEmpty(cleanupPayloadPath))
                    AssetDatabase.DeleteAsset(cleanupPayloadPath);
                if (!string.IsNullOrEmpty(cleanupCardPath))
                    AssetDatabase.DeleteAsset(cleanupCardPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.DisplayDialog("Clone Card",
                    "Could not add the clone to the catalog (new assets were removed):\n\n" + addErr,
                    "OK");
                return;
            }

            _selectedEntryIndex = newIndex;
            Selection.activeObject = clonedCard;
            EditorGUIUtility.PingObject(clonedCard);
            Repaint();
        }

        /// <summary>
        /// Clone the style bundle referenced by a freshly cloned composition
        /// payload into its own asset and repoint the payload at the copy, so the
        /// clone never shares a bundle with its source. Returns the new bundle (or
        /// null if the source had none). Mirrors CreateAndAssignStyleBundle's
        /// folder/naming so cloned bundles look like freshly-created ones.
        /// </summary>
        private TrackStyleBundleSO CloneAndRepointStyleBundle(CompositionCardPayload clonedPayload)
        {
            if (clonedPayload == null)
                return null;

            var so = new SerializedObject(clonedPayload);
            so.Update();

            var trackActionProp = so.FindProperty("trackAction");
            var roleProp = trackActionProp?.FindPropertyRelative("role");
            var styleBundleProp = trackActionProp?.FindPropertyRelative("styleBundle");
            if (styleBundleProp == null)
                return null;

            // After Instantiate this still points at the SOURCE bundle.
            var sourceBundle = styleBundleProp.objectReferenceValue as TrackStyleBundleSO;
            if (sourceBundle == null)
                return null; // nothing assigned — leave the clone's bundle null too

            string roleName = GetEnumNameSafe(roleProp);
            string folder = GetDefaultStyleBundleFolder(clonedPayload, roleName);
            EnsureFolderExists(folder);

            string fileName = $"{clonedPayload.name}_{roleName}_StyleBundle.asset";
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{fileName}");

            var clonedBundle = UnityEngine.Object.Instantiate(sourceBundle);
            AssetDatabase.CreateAsset(clonedBundle, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            styleBundleProp.objectReferenceValue = clonedBundle;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(clonedPayload);

            return clonedBundle;
        }

        /// <summary>
        /// Derive a catalog-unique id for a clone: "<sourceId>_Clone", then
        /// "_Clone_02", "_Clone_03" … if that is already taken in the loaded catalog.
        /// (Asset filenames are separately de-duplicated via GenerateUniqueAssetPath.)
        /// </summary>
        private string MakeUniqueCloneId(string sourceId)
        {
            string baseId = string.IsNullOrWhiteSpace(sourceId) ? "Card" : sourceId.Trim();

            string candidate = $"{baseId}_Clone";
            if (!CatalogHasCardId(candidate))
                return candidate;

            for (int n = 2; n < 1000; n++)
            {
                string c = $"{baseId}_Clone_{n:D2}";
                if (!CatalogHasCardId(c))
                    return c;
            }

            // Extremely unlikely fallback.
            return $"{baseId}_Clone_{Guid.NewGuid():N}";
        }

        private bool CatalogHasCardId(string id)
        {
            var entries = _loadedCatalog?.Entries;
            if (entries == null || string.IsNullOrEmpty(id))
                return false;

            foreach (var e in entries)
            {
                var c = e?.card;
                if (c != null && string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Row of one-click presets over the existing create wizard. Action /
        /// Composition just set the kind; the role presets also stash a role so
        /// CreateCardFromWizard auto-mints a correctly-typed style bundle.
        /// </summary>
        private void DrawNewCardPresetButtons()
        {
            bool canCreate = _catalogSource == CatalogSource.Musician
                             && _loadedCatalog != null
                             && _loadedMusicianData != null;

            using (new EditorGUI.DisabledScope(!canCreate))
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("New Card (presets)", EditorStyles.miniBoldLabel);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Action"))
                        BeginCreatePreset(CardAssetFactory.CreateCardKind.Action, null, "Action");

                    if (GUILayout.Button("Composition"))
                        BeginCreatePreset(CardAssetFactory.CreateCardKind.Composition, null, "Composition");
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Rhythm"))
                        BeginCreatePreset(CardAssetFactory.CreateCardKind.Composition, "Rhythm", "Rhythm");

                    if (GUILayout.Button("Backing"))
                        BeginCreatePreset(CardAssetFactory.CreateCardKind.Composition, "Backing", "Backing");

                    if (GUILayout.Button("Melody"))
                        BeginCreatePreset(CardAssetFactory.CreateCardKind.Composition, "Melody", "Melody");

                    if (GUILayout.Button("Harmony"))
                        BeginCreatePreset(CardAssetFactory.CreateCardKind.Composition, "Harmony", "Harmony");

                    if (GUILayout.Button("Bassline"))
                        BeginCreatePreset(CardAssetFactory.CreateCardKind.Composition, "Bassline", "Bassline");
                }
            }
        }

        /// <summary>
        /// Open the create wizard pre-filled for a preset. Role presets stash the
        /// role (consumed on Create) and seed the name tag so the suggested id
        /// regenerates for the chosen role.
        /// </summary>
        private void BeginCreatePreset(
            CardAssetFactory.CreateCardKind kind, string roleName, string tag)
        {
            _createWizardOpen = true;
            _newKind = kind;

            _presetRoleName = string.IsNullOrEmpty(roleName) ? null : roleName;

            _newNameTag = tag ?? "";
            _newDisplayName = "";
            _newId = "";
            _newIdEditedByUser = false;
            _lastAutoId = null;

            GUI.FocusControl(null);
            Repaint();
        }

        /// <summary>
        /// Apply a preset role to a freshly created composition payload and mint a
        /// correctly-typed style bundle for it (reuses CreateAndAssignStyleBundle).
        /// </summary>
        private void ApplyPresetRoleAndBundle(CompositionCardPayload payload, string roleName)
        {
            if (payload == null || string.IsNullOrEmpty(roleName))
                return;

            var so = new SerializedObject(payload);
            so.Update();

            var trackActionProp = so.FindProperty("trackAction");
            var roleProp = trackActionProp?.FindPropertyRelative("role");
            var styleBundleProp = trackActionProp?.FindPropertyRelative("styleBundle");

            if (roleProp == null || styleBundleProp == null)
            {
                Debug.LogWarning(
                    "[CardEditorWindow] Could not apply preset role: " +
                    "CompositionCardPayload.trackAction is missing 'role'/'styleBundle'.");
                return;
            }

            // Resolve by name (like ResolveBundleTypeForRole) so we never depend on a
            // specific TrackRole member existing. If this enum has no such member the
            // card is still created — just without a role/bundle preset.
            if (!SetEnumPropByName(roleProp, roleName))
            {
                Debug.LogWarning(
                    $"[CardEditorWindow] TrackRole has no '{roleName}' member; " +
                    "created the card without a role/bundle preset.");
                return;
            }

            so.ApplyModifiedProperties();

            // Fresh cards have no bundle yet; mint one for the chosen role.
            if (styleBundleProp.objectReferenceValue == null)
                CreateAndAssignStyleBundle(roleProp, styleBundleProp, payload);
        }

        private static bool SetEnumPropByName(SerializedProperty enumProp, string name)
        {
            if (enumProp == null || enumProp.propertyType != SerializedPropertyType.Enum)
                return false;

            int idx = Array.IndexOf(enumProp.enumNames, name);
            if (idx < 0)
                return false;

            enumProp.enumValueIndex = idx;
            return true;
        }

        #region Helpers
        private static bool TryParseEnum<T>(string s, out T value) where T : struct
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                value = default;
                return false;
            }
            return System.Enum.TryParse(s.Trim(), true, out value);
        }

        private static void SetString(SerializedObject so, string propName, string v)
        {
            var p = so.FindProperty(propName);
            if (p != null) p.stringValue = v;
        }

        private static void SetInt(SerializedObject so, string propName, int v)
        {
            var p = so.FindProperty(propName);
            if (p != null) p.intValue = v;
        }

        private static void SetBool(SerializedObject so, string propName, bool v)
        {
            var p = so.FindProperty(propName);
            if (p != null) p.boolValue = v;
        }

        private static void SetEnum<T>(
            SerializedObject so, string propName, T enumValue) where T : struct
        {
            var p = so.FindProperty(propName);
            if (p != null) p.enumValueIndex = (int)(object)enumValue;
        }

        private static void SetObject(SerializedObject so, string propName, UnityEngine.Object obj)
        {
            var p = so.FindProperty(propName);
            if (p != null) p.objectReferenceValue = obj;
        }

        #endregion
    }
}
#endif