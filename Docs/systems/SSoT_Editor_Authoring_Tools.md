# SSoT_Editor_Authoring_Tools — ALWTTT

**Status:** Active governed SSoT
**Scope:** Unity editor tools for authoring cards, decks, status effects, and musical data, plus read-only inventory/curation browsers over card and composition assets
**Owns:** tool inventory, capabilities, menu paths, data flows, supporting services, known gaps
**Does not own:** card data contracts (see `SSoT_Card_Authoring_Contracts`), runtime card/status semantics, MidiGenPlay internals

---

## 1. Purpose

This document is the primary authority for what editor authoring tools exist in ALWTTT, what each tool does, how they relate to each other, and what their current limitations are.

It does not duplicate the data representation rules in `SSoT_Card_Authoring_Contracts.md`. Instead it documents the tools that implement those contracts.

---

## 2. Scope boundaries

### 2.1 This SSoT is normative for

- which editor tools exist and what they do
- menu paths and access points
- per-tool capabilities and workflows
- supporting editor services and their responsibilities
- file locations of tool source code
- known gaps, limitations, and planned improvements
- cross-tool integration points

### 2.2 This SSoT is not normative for

- card/payload data contracts and JSON schema → `SSoT_Card_Authoring_Contracts.md`
- status effect runtime semantics → `SSoT_Status_Effects.md`
- card gameplay semantics → `SSoT_Card_System.md`
- MidiGenPlay-owned chord/pattern data types → MidiGenPlay docs
- runtime phase flow and deck/hand pipeline → `SSoT_Runtime_Flow.md`

---

## 3. Tool inventory

| Tool | Class | Menu path | Primary purpose |
|---|---|---|---|
| Card Editor | `CardEditorWindow` | ALWTTT → Cards → Card Editor | Single-card authoring: create, inspect, edit cards within a musician catalog |
| Deck Editor | `DeckEditorWindow` | ALWTTT → Cards → Deck Editor | Deck composition: create/load/edit BandDeckData assets, JSON import/export |
| Card Inventory | `CardInventoryWindow` | ALWTTT → Cards → Card Inventory | Read-only browser for `CardDefinition`, `MusicianCardCatalogData`, and `GenericCardCatalogSO` assets, with Print to Console + Export JSON per view |
| Status Effect Wizard | `StatusEffectWizardWindow` | ALWTTT → Status → Status Effect Wizard | Create and edit StatusEffectSO assets backed by the CSO primitive database |
| Chord Progression Catalogue | `ChordProgressionCatalogueWizard` | MidiGenPlay → Chord Progression Catalogue Wizard... | Read-only browser for ChordProgressionData and ChordProgressionPaletteSO assets |
| Composition Inventory | `CompositionInventoryWindow` | ALWTTT → Dev → Composition Inventory | Read-only browser over every composition asset family (style bundles, drum/chord/melody patterns, palettes, libraries, phrase archetypes, melodic + percussion instruments) with filters, derived health columns, Print + Export JSON, a naming report (CSV-1, 2026-07-18) and, since INV-PROG-1 (2026-09-28), the authored content of every chord progression as a Roman line with its card reach and a Markdown export (see §17) |
| Game Text | `GameTextWindow` | ALWTTT → Text → Game Text | Player-facing text by category, one column per language: full editing + CSV round-trip for the tutorial catalogs; read-only inventory for cards and status effects (TXT-1, 2026-09-05; see §20) |
| Effect Editor | `PartEffectEditorWindow` | ALWTTT → Cards → Effect Editor | Authoring surface for the PartEffect asset family: list/filter/search, inline editing, Create (default `_PartEffects/`), Duplicate, Delete with usage scan, Find Usages, Export JSON (AUTH-1, 2026-07-31; see §18) |
| Audience Member Wizard | `AudienceMemberWizard` | ALWTTT → Characters → Audience Member Wizard | Authoring surface for `AudienceCharacterData`: inventory with derived columns, filters, inline editing via `SerializedObject`, ability-list editor, taste block with prose reading, Create (default `Data/Characters/Audience/`, optional duplicate-as-template), Duplicate/Delete, cached usage column, validation badges, Export JSON (AMW-1, 2026-09-05; see §21) |
| Gig Encounter Wizard | `GigEncounterWizard` | ALWTTT → Encounters → Gig Encounter Wizard | Authoring surface for `GigEncounterSO`: inventory with derived columns (venue, songs, audience size, distinct archetypes, Vibe sum, in-roster, is-demo, error count), filters, full editing via `SerializedObject`, audience-list editor with per-row archetype data and cross-link to §21, prose restatement of the composition, Create/Duplicate/Delete, validation badges, Export JSON (GEW-1, 2026-09-06; see §22) |
| Character Lineup | `CharacterLineupWindow` | ALWTTT → Art → Character Lineup | Musicians and audience side by side («En fila», scene `Scenes/Tools/Lineup.unity`) or on the gig stage («En el escenario», any band size and encounter, sorted by y); one height per character written to the prefab, «Ajustar UI» per audience row (S7, 2026-11-12; see §23) |
| Card Bench | `CardBenchWindow` | ALWTTT → Card Bench | Hear a combination of cards without playing a gig: part A, first loop, rendered with the gig's own chain outside Play; two A/B columns with per-card overrides, recipes, ▶ with voice, .wav / .mid export and byte parity against a gig MIDI dump (MGP-BENCH-1; see §26) |
| Voice Style Importer | `VoiceStyleImporterWindow` | ALWTTT → Voz → Importar estilo (TV1, TM1, JSON) | Turns a voice style from the Taller de melodías into a `VoiceProfileSO` (engine V8) + its `SyllableBankSO`, new or overwriting one with «usado por» and Undo (VOZ-3, 2026-11-16; see §24) |
| Tour Editor | `S11_TourEditorWindow` | ALWTTT → S11 ▸ Editor de giras | Edits the `LinearMapController` of the open map scene: one row per node (title, gig, next nodes; two or more = a fork), add/remove nodes, graph drawn in the Scene view; `SerializedObject` + Undo, saving the scene is manual (S11 MAPA-2) |
| Audience Vibe Scaler | `AudienceVibeScaler` | ALWTTT → Balance → Multiplicar vida del público (MaxVibe) | Multiplies `AudienceCharacterData.maxVibe` by a factor and rounds to a multiple, with preview and per-member toggles; **writes the assets** with Undo (MUSICA-1; documented in `SSoT_Dev_Mode.md` §24) |
| Symbol Metrics Tuner | `SymbolMetricsTuner` | ALWTTT → Game Text → Tune symbol metrics | Writes uniform size, vertical and horizontal placement to every sprite of the game-symbol atlas (CARD-FACE-1; see §20.14) |

**Game-symbol menu items (CARD-FACE-1/2, 2026-09-18/21; see §20.14)** — not windows:
`ALWTTT ▸ Game Text ▸ Dump sprite names (GameSymbols)`, `ALWTTT ▸ Game Text ▸ Check symbol coverage`
(`ALWTTT ▸ Game Text ▸ Tune symbol metrics` opens the `SymbolMetricsTuner` window listed above). **There is no «Slice symbol sheet» menu**: the CARD-FACE-1
record named one and it never existed — the sheet is sliced in the Sprite Editor.

All of them are editor-only `EditorWindow` subclasses (`#if UNITY_EDITOR` or an `Editor/` folder). None ship in builds.
Session-test scripts (*ALWTTT ▸ Sesiones ▸ …*, §25) are menu items, not windows, and are not listed here. `CompositionInventoryWindow` additionally requires `ALWTTT_DEV` (D-CSV-10=A).

---

## 4. Card Editor (`CardEditorWindow`)

**File:** `Assets/Scripts/Cards/Editor/CardEditorWindow.cs` (partial class, with `CardEditorWindow.JsonImport.cs` and `CardEditorWindow.LLM.cs`)
**Namespace:** `ALWTTT.Cards.Editor`

### 4.1 What it does

The Card Editor is the primary tool for authoring individual `CardDefinition` + `CardPayload` assets within a musician's card catalog (`MusicianCardCatalogData`).

### 4.2 Layout

Two-panel split with draggable splitter:

- **Left panel** — Musician selector, catalog entry list with filters, card selection, "Add Existing" field, "Create New Card" wizard.
- **Right panel** — Inspector-style editor for the selected card: CardDefinition common fields, payload-specific fields (action or composition), with foldout sections.

### 4.3 Key workflows

**Select musician → browse catalog → inspect/edit card:**
The musician dropdown loads the corresponding `MusicianCharacterData` and its `MusicianCardCatalogData`. The catalog list shows entries filtered by kind (action/composition), acquisition flags (starter/reward/locked), and status effect reference. Selecting an entry shows its `CardDefinition` and payload fields in the right panel for direct editing.

**Create new card (wizard):**
The inline create wizard collects: kind (Action/Composition), id, display name, name tag, inspiration cost/generated, and catalog entry defaults (acquisition flags, starter copies, unlock id). On Create, it delegates to `CardAssetFactory.TryCreateCard` which creates both the `CardDefinition` and the correct `CardPayload` subclass asset, wires them together, and saves to disk. The entry is then added to the catalog via `MusicianCatalogService.TryAddEntry`.

**Role presets (CE-E1).** Alongside the generic *New Action* / *New Composition* buttons, the create panel offers one button per track role — **Rhythm / Backing / Melody / Harmony / Bassline**. A role preset sets `trackAction.role` on the new payload and auto-mints a correctly-typed `TrackStyleBundleSO` for it via `CreateAndAssignStyleBundle` (`ResolveBundleTypeForRole`: Bassline ⇒ `BasslineCardConfigSO`, Backing ⇒ `BackingCardConfigSO`, Melody ⇒ `MelodyCardConfigSO`, Harmony ⇒ `HarmonyCardConfigSO`, Rhythm ⇒ `RhythmCardConfigSO`). This is the shortest path to a working Track card, and it guarantees the bundle is non-null — which, per `SSoT_Card_Authoring_Contracts.md` §5.14, is what makes a Track card create a track at all.

**Add existing card:**
An object field lets the user drag an existing `CardDefinition` and add it to the current musician's catalog.

**JSON batch import:**
The partial class `CardEditorWindow.JsonImport.cs` provides batch card creation from JSON. This follows the schema defined in `SSoT_Card_Authoring_Contracts.md`. Since CE-L1 B3 (2026-06-11), parsing delegates to the shared `CardImportDtoParser` (in `Assets/Scripts/Cards/LLMAuthoring/`) — the same DTO parse the LLM routes use — and `TryStageCardFromDto` additionally resolves `composition.modifierEffectNames` (name → `PartEffect` asset, exact case-insensitive, all-or-nothing). Since BASS-CARD-1 (2026-07-12) the batch route also honours `composition.trackAction.styleBundleCreate` — it **mints a role-typed style bundle** at Save (via the same `CreateAndAssignStyleBundle` the wizard's role buttons use) and applies type-coerced field writes to it, with unknown field names failing loudly and listing the bundle's valid fields. This is what makes Bassline cards authorable from JSON. The batch route still does **not** resolve `composition.palette` intent; that remains LLM-route-only (see §4.10 and `SSoT_Card_Authoring_Contracts.md` §5.12–§5.13).

### 4.4 Filters

- Show Action / Show Composition (kind toggle)
- Starter Only, Reward Only, Locked Only (acquisition flag filters)
- Filter by StatusId (shows only cards whose effects reference a specific `CharacterStatusId`)

### 4.5 Dependencies

- `CardAssetFactory` — asset creation logic (separated from the window)
- `MusicianCatalogService` — catalog mutation (add entry with Undo support)
- `ALWTTTProjectRegistriesSO` — auto-resolved singleton for musician/catalog lookup
- `MusicianCharacterData`, `MusicianCardCatalogData` — musician-scoped data assets
- `ALWTTT.Cards.LLMAuthoring` (editor-only asmdef, `Assets/Scripts/Cards/LLMAuthoring/`) — shared DTOs/parser, vocabulary snapshot, palette-intent resolver, prompt builder, generator, response handler, field plan (used by §4.10) (CE-L1, 2026-06-11)
- `BCS.LLM.Core` — `LLMClientData` + `PromptExecutionHelper` LLM client seam (used by §4.10) (CE-L1, 2026-06-11)

### 4.6 Per-row Starter / Copies columns (batch (3), 2026-05-03)

Each row in the catalog entry list renders an inline `Starter` checkbox (~38 px wide) and a `Copies` IntField (~40 px wide) before the row's selectable name button. Both controls write through `SerializedObject(_loadedCatalog)` → `entries.GetArrayElementAtIndex(i)` → `FindPropertyRelative("flags")` / `FindPropertyRelative("starterCopies")`, with `ApplyModifiedProperties()` per frame. This gives Undo registration and asset-dirty propagation for free, identical to the right-side inspector path.

Behavior:

- The `Starter` checkbox toggles `CardAcquisitionFlags.StarterDeck` directly on the entry. The `[S]` flag indicator is no longer included in the row's text label because the checkbox column is the canonical indicator. `[R]` (reward) and `[L]` (locked) tokens remain in the label.
- The `Copies` IntField is greyed out when `Starter` is off, editable when on. On commit, the field clamps to `Mathf.Max(1, value)` (mirrors `MusicianCatalogService.TryAddEntry` and the `[Min(1)]` attribute on `MusicianCardEntry.starterCopies`).
- IMGUI controls consume their own input events, so clicking the checkbox or IntField on a non-selected row does not change `_selectedEntryIndex`. Selection still requires clicking the row's name-label button.
- When the `Starter Only` filter is active and the user un-checks Starter on a visible row, the row disappears from the filtered view on the next Repaint. This is intentional silent behavior matching the right-side inspector workflow; no HelpBox is displayed.
- Single-step Undo (`Ctrl+Z`) reverts both the flag and the copies value as one operation, because both writes happen inside the same `SerializedObject` transaction.

The dogfood acceptance test (ST-AT3-8) confirmed this UI is materially faster for the M4.6 starter-deck cleanup workflow than the previous "open right-side inspector → click `EnumFlagsField` dropdown → uncheck Starter" path.

### 4.7 Print button (batch (3), 2026-05-03)

The Card Editor toolbar gains a `Print` button (after the Registries Ping button, separated by a `GUILayout.Space(10)`). When pressed with a catalog loaded, it produces a multi-line `Debug.Log` of the catalog contents:

```
=== CARD EDITOR — CATALOG DUMP ===
Musician: Conito
Catalog: Conito_CardCatalogData (Assets/Resources/Data/Characters/Musicians/Conito_CardCatalogData.asset)
Entries: 10 (starter entries: 10, total starter copies: 10)

[1] test_draw_cards — Action, flags=[StarterDeck, UnlockedByDefault], copies=1, unlockId=<none>
[2] test_modify_vibe — Action, flags=[StarterDeck, UnlockedByDefault], copies=1, unlockId=<none>
...
```

The button is disabled when no catalog is loaded. Symmetric to `DeckEditorWindow`'s `Print` button (§5.7).

### 4.8 Registries surface (post-MB2)

`ALWTTTProjectRegistriesSO` exposes both status catalogues separately:
- `StatusCatalogueMusicians` — musician-side statuses (flow, composure, choke, shaken, exposed, feedback).
- `StatusCatalogueAudience` — audience-side statuses (earworm; future audience-side statuses).

Plus two cross-catalogue lookup helpers used by tooling:
- `TryGetStatusEffectByKey(string, out StatusEffectSO)` — probes musicians first, then audience.
- `TryGetStatusEffectByPrimitive(CharacterStatusId, out StatusEffectSO)` — same probe order. Note: when both catalogues hold a variant of the same primitive (e.g. Feedback / Earworm both use `DamageOverTime`), this returns the musicians variant. Prefer key-based lookup for unambiguous audience-side resolution.

A legacy `StatusCatalogue` alias is retained for source compatibility with pre-MB2 callers; it returns the musicians catalogue. New tooling code should use the explicit `…Musicians` / `…Audience` properties or the `TryGet…` helpers.

### 4.9 Catalog Source toggle and classified status dropdown (M4.6-prep cleanup, 2026-05-06)

**Catalog Source toggle.** A `CatalogSource { Musician, Generic }` enum toggle at the top of the toolbar selects which catalog the editor reads. `Musician` mode preserves prior behavior (musician dropdown loads the corresponding `MusicianCardCatalogData` via `MusicianCharacterData.CardCatalog`). `Generic` mode auto-loads a `GenericCardCatalogSO` asset via `AssetDatabase.FindAssets("t:GenericCardCatalogSO")` with a name-heuristic preference for assets whose filename does not contain "Test".

The toggle handler at the source-change site clears `_loadedCatalog` and `_loadedMusicianData` when switching to Generic, and clears `_loadedGenericCatalog` when switching back to Musician, so the loaded-state cache cannot mis-route writes between modes. Combined with the write-disable guards (writes are blocked while `_catalogSource == Generic` for all of Create Card / JSON Import / Add Existing / Sync From Assets), the toggle is safe in its current shape.

Generic mode renders the entry list with the per-row `Starter` checkbox + `Copies` IntField from batch (3.A). Read-side parity with Musician mode is full. Write paths (Create Card, JSON Import, Add Existing, Sync From Assets) are **NOT** Generic-aware in this iteration — they remain disabled in Generic mode, and Generic write-side support is deferred as a future tooling QoL batch (touches `CardAssetFactory.CreateCardKindParams` and `MusicianCatalogService` signatures, both currently typed to `MusicianCardCatalogData`).

**Classified status dropdown.** `DrawStatusEffectPicker` (the inline status picker used inside `ApplyStatusEffectSpec` effect rows on a card payload) now consumes an `ALWTTTProjectRegistriesSO` (instead of the legacy single `StatusEffectCatalogueSO` alias) and reads from both `StatusCatalogueMusicians` and `StatusCatalogueAudience`. UI is rendered via `EditorGUILayout.DropdownButton` + `GenericMenu` with hierarchical paths `Musicians/<DisplayName>` and `Audience/<DisplayName>`, plus a `<None>` entry at the top of the menu. Closes the post-MB2 friction documented in `CURRENT_STATE.md §4` ("Card Editor inline effects-block UI on legacy catalogue alias"): the inline effects-block UI now matches the JSON-import path's two-catalogue probing.

### 4.10 "Generate with LLM" panel (CE-L1, 2026-06-11)

**File:** `Assets/Scripts/Cards/Editor/CardEditorWindow.LLM.cs` (partial-class extension)

A foldout panel providing LLM-assisted single-card authoring. Pattern adopted from MidiGenPlay's drum/chord LLM panels (third adopter) — pattern authority is MidiGenPlay `authoring/SSoT_Authoring_LLM_Generation.md` §7 (link, do not duplicate). End-to-end mechanism **ya no tiene documento**: `reference/Report_CardLLM_Pipeline.md` fue retirado y confirmado inexistente el 2026-08-08 (MANIFEST-1, señal F16). El código es hoy la única descripción del pipeline de siete etapas. Re-documentarlo aquí o aceptar solo-código es una decisión pendiente, no una limpieza.

**Panel inputs:** optional `LLMClientData` override (when empty, the first `LLMClientData` asset in the project is used); free-text brief; card-kind hint; track-role hint (Backing / Melody / Harmony / Rhythm / Bassline, or "let the model decide"); **intent seed** (seeds the deterministic palette pick — same payload + same seed ⇒ same palette; Randomize button); max-prompt-chars budget (pre-network cost cap; `0` = no cap; an over-budget prompt fails before anything is sent).

**Buttons:** *Generate* (single-shot LLM call; `async void`, non-blocking — never `.Result`/`.Wait()`, which would deadlock the editor main thread) and *Import from clipboard* (same validation pipeline, no LLM call). Both converge on `CardLLMResponseHandler` and stage through the window's existing `TryStageCardFromDto` — bit-for-bit the path a hand-pasted JSON takes. Nothing touches disk until the user presses the existing **Save (Create Assets)** button.

**Boundary rules (normative):**

- The LLM fills **structured fields only**. Asset references are banned: any non-empty `cardSpritePath`, `trackAction.styleBundle`, or `modifierEffects` path entry — a path/guid-shaped string smuggled into `modifierEffectNames` — or a `trackAction.styleBundleCreate` intent (BASS-CARD-1: its `fields` can carry asset paths, and the LLM's bundle is minted by the field plan anyway) — is a hard failure listing every violation. Nothing is staged.
- Every emitted token is re-validated against a live vocabulary snapshot built at click time by `CardLLMVocabularyBuilder` (enum alphabets, status keys from both registry catalogues, `PartEffect` modifier names, palette descriptors). Out-of-alphabet tokens are hard failures (every violation listed at once); omitted fields legitimately take defaults.
- The LLM never names a palette asset. It emits **palette intent** (`composition.palette` — `requested`, optional `timeSignature`, optional `keywords`), resolved deterministically and seeded by `CardPaletteIntentResolver` over the project's real palettes via the CE-F1 `PaletteSelector`. Rhythm role → drum palettes, Backing role → chord palettes; Melody / Harmony / **Bassline** intent fails loudly (no palette type exists for those roles — a `BasslineCardConfigSO` carries articulation only); unmatched keywords fail listing the available palettes.
- Modifier effects are referenced **by exact name** via `composition.modifierEffectNames`; resolution at staging is case-insensitive and all-or-nothing (missing fails listing available, ambiguous fails listing colliders).
- At Save, `ApplyLlmPlanOnSave` (called by `SaveStagedJsonToAssetsAndAddToCatalog` after the card/payload assets exist) creates the role bundle via the existing `CreateAndAssignStyleBundle` and assigns the resolved palette to the bundle's `patternPalette` / `progressionPalette`. No-op for non-LLM saves. Discarding the staged card clears the pending plan.
- The card sprite is always the staging path's **musician default** — never LLM-chosen.

**Status surface:** info/error status line (`HelpBox`), separate warning box, and a `Last call: N input / N output tokens` label. A leading warning is shown when registries are unresolved (status keys then come from an asset scan rather than the catalogues — an unregistered key fails loudly at staging, never silently wrong).

**Known gap:** there is no UI affordance to view the exact prompt; a "Copy prompt" button across all three LLM panels is noted future work (see the reference report).

---

### 4.11 Nav strip + PartEffect shortcuts (AUTH-1, 2026-07-31)

The toolbar gains the shared nav strip (§19). The composition payload editor
draws, under the `modifierEffects` PropertyField, a read-only "PartEffects"
shortcut box: one row per assigned effect (type + `GetLabel()` + Edit + Ping)
plus a "New Effect…" jump into the Effect Editor (§18). Assignment itself stays
on the PropertyField; the shortcut box never mutates the list.

**D-AUTH1-1=A:** the embedded payload panel remains the payload-editing
authority — no separate payload window. **D-AUTH1-0** (ratified at AUTH-1 open):
the PartEffect asset family gets its own window rather than growing this one,
because PartEffects are a shared asset family referenced across cards while this
window is card-scoped.

## 5. Deck Editor (`DeckEditorWindow`)

**File:** `Assets/Scripts/Cards/Editor/DeckEditorWindow.cs`
**Namespace:** `ALWTTT.Cards.Editor`

### 5.1 What it does

The Deck Editor creates and edits `BandDeckData` assets — the deck containers used by the runtime deck/hand pipeline. It supports both visual catalogue-based editing and JSON-first workflows.

### 5.2 Layout

Three-zone vertical layout:

- **Header/toolbar** — Target deck asset field, GigSetupConfigData field, Load/Save/Save As/New/Find/Ping buttons, Import JSON/Export JSON buttons, Print button (batch (3), §5.7).
- **Body (split)** — Left: staged card list with badges. Right: deck metadata fields (deckId, displayName, description) and JSON text area.
- **Catalogue strip** — Toggleable full-width catalogue browser below the body, with action/composition filter toggles and text search.
- **Status bar** — Validation messages and warnings.

### 5.3 Key workflows

**Load existing deck → edit → save:**
Set the Target Deck field and press Load. The deck is staged in memory as a `StagedDeck`. Add/remove cards via the catalogue or directly. Save writes back to the same asset; Save As creates a new asset.

**JSON import (reference existing + create new):**
Paste JSON into the text area and press Import. Two entry modes are supported: `{ "cardId": "existing_id" }` to reference an existing `CardDefinition` by id, and `{ "kind": "Action", "id": "new_id", "effects": [...] }` to create a new card. New cards are staged in memory with a `[NEW]` badge and are only persisted when the deck is saved. Pending new cards are lost on domain reload — the window warns about this.

**Catalogue browsing:**
The catalogue strip scans all `CardDefinition` assets in the project. Filter by action/composition toggles and free-text search. Each row has Add/Remove/Ping actions.

**GigSetup registration:**
With a `GigSetupConfigData` assigned, the "Add to Gig Setup" button registers the saved deck in `GigSetupConfigData.availableBandDecks` so it appears in the gig setup scene.

**JSON export:**
Exports the current staged deck to JSON in the text area.

### 5.4 Current deck contract

Decks are unique card lists with M4.4 multiplicity support: `BandDeckData` is now a multiset, with `BandDeckEntry { card, count }` as the per-entry shape. See `SSoT_Card_System.md §13` and `SSoT_Card_Authoring_Contracts.md §5.10` for the full multiplicity contract. The Deck Editor edits `count` via inline +/- controls per staged entry.

### 5.5 Supporting services

| Service | File | Responsibility |
|---|---|---|
| `DeckJsonImportService` | `DeckJsonImportService.cs` | Parses JSON → staged deck entries, resolves card references, stages new-card creation requests |
| `DeckCardCreationService` | `DeckCardCreationService.cs` | Creates CardDefinition + payload assets for staged new cards during save |
| `DeckValidationService` | `DeckValidationService.cs` | Validates staged deck: null refs, empty deck, unresolved ids, save path issues |
| `DeckAssetSaveService` | `DeckAssetSaveService.cs` | Writes staged deck to BandDeckData asset, handles Save/Save As paths |

All services are in `Assets/Scripts/Cards/Editor/` and are `#if UNITY_EDITOR` gated.

### 5.6 DTOs

`DeckEditorDtos.cs` defines the staged deck model used by the window: `StagedDeck` and `StagedCardEntry`. `StagedCardEntry` exposes `existingCard` (serialized `CardDefinition` reference), `pendingCard`/`pendingPayload` (in-memory only, lost on domain reload), and `count` (M4.4 multiplicity). Property `ResolvedCard` returns either the existing or the pending card, whichever is set. Properties `IsNew`, `IsExisting`, `IsValid` discriminate the two modes.

### 5.7 Print button (batch (3), 2026-05-03)

The Deck Editor toolbar gains a `Print` button immediately after the `Export JSON` button on row 1. When pressed it produces a multi-line `Debug.Log` of the staged deck:

```
=== DECK EDITOR — STAGED DECK DUMP ===
Asset: MyDeck (Assets/Resources/Data/Decks/MyDeck.asset)
deckId: my_deck
displayName: My Deck
description: ...
Entries: 5 (total copies: 8)

[1] card_id_1 ×2 — Action
[2] card_id_2 ×1 — Composition
...
```

The formatter uses `StagedCardEntry.ResolvedCard` (which transparently picks the right reference for both existing and pending entries) and reports `count` per row. Pending new cards display a trailing `[NEW]` suffix. Symmetric to `CardEditorWindow`'s `Print` button (§4.7).

---

### 5.8 Nav strip (AUTH-1, 2026-07-31)

`OnGUI` opens with the shared nav strip (§19). No other Deck Editor behaviour
changed in AUTH-1; the existing validation panel and layout are untouched.

## 6. Status Effect Wizard (`StatusEffectWizardWindow`)

**File:** `Assets/Scripts/Status/Editor/StatusEffectWizardWindow.cs`
**Namespace:** `ALWTTT.Status.Editor`

### 6.1 What it does

Creates and edits `StatusEffectSO` assets backed by the CSO (Character Status Ontology) primitive database. Ensures catalogue uniqueness and auto-registers new effects.

### 6.2 Layout

Two tabs with shared header:

- **Shared header** — Catalogue reference (`StatusEffectCatalogueSO`), CSO Primitive DB reference (`CharacterStatusPrimitiveDatabaseSO`). Auto-resolved on window open.
- **Create New tab** — Asset folder, EffectId picker (filtered to exclude ids already in catalogue), display name, ontology preview (category/abstract function from CSO), behavior draft fields (stack mode, max stacks, decay mode, duration turns, tick timing, value type, isBuff), Create button.
- **Edit Existing tab** — Dropdown of all effects in the catalogue, Ping/Select/Open buttons, inline property editor for all behavior fields with Revert/Apply.

### 6.3 Key workflows

**Create new status effect:**
Pick an unused `CharacterStatusId` from the filtered dropdown, set display name and behavior parameters, press Create. The wizard creates the `StatusEffectSO` asset, writes `effectId`, `displayName`, `statusKey` (D-R5-3=A), `primitiveDatabase` and the Behavior block via `SerializedObject`, saves it to disk, and registers it in the catalogue via `EditorTryAdd`. The asset is pinged and selected.

**Mandatory manual steps after Create (R5-a, 2026-08-21).** The wizard does **not** write
`isDefaultVariant`, `iconSprite` or `description`. All three must be filled in by hand in the
Inspector before the status counts as authored; none of the three raises an error when missing:

- `iconSprite` null ⇒ the status applies correctly but is **invisible** in the HUD; only a
  `CharacterCanvas` `LogWarning` reveals it.
- `description` empty ⇒ the card tooltip renders with an empty body.
- `isDefaultVariant = false` ⇒ harmless today, because `RebuildCache` adopts the first one seen
  as the default; it breaks silently as soon as a second variant of the same primitive exists.

**The asset is named after the primitive, not the variant.** `CreateAsset` names it
`StatusEffect_{EffectId}`, so a second status on the same primitive yields
`StatusEffect_ResourceCounter 1` via `GenerateUniqueAssetPath` — already registered in the
catalogue. Rename to `StatusEffect_<Variant>` after creating; the GUID is stable and catalogue
references do not break. An accidental duplicate stays registered in the catalogue and
`RebuildCache` indexes the first one seen, leaving the second unreachable via `TryGetByKey`.

*(Observed in R5-a, 2026-08-21, while authoring Voltage. Tool debt: write the three fields from
the wizard and name the asset after `displayName`.)*

**Edit existing status effect:**
Select from the catalogue dropdown, edit fields in the inline inspector, Apply to persist changes.

### 6.4 Validation

- **Catalogue guard (CARD-FACE-2, D-CF-18=C):** `StatusEffectCatalogueSO` warns when an entry's
  `IconSprite` is missing or is not the atlas sub-sprite `st_<key>` (`SSoT_Status_Effects.md` §3.3).
  Not a wizard check, but it fires on the assets this wizard creates.
- Duplicate `CharacterStatusId` prevention — the Create tab only shows ids not already in the catalogue.
- Missing catalogue/primitive DB warnings shown as help boxes.
- Invalid asset folder path rejected on create.

### 6.5 Census export — «Export ALL catalogues to CSV (census)» (CARD-FACE-2, 2026-09-21)

A button in the wizard writes one CSV covering **every** `StatusEffectCatalogueSO` in the project
(musicians and audience), one row per entry. **Rule: the status census comes from here**, not from a
list in a document or from the PK — the principle of `systems/SSoT_Game_Text.md` §8 check 6 applied
to statuses. The CSV's **header row is the authority for its columns**; they are not transcribed into
this section, to avoid a second home that drifts (the column list was not in the retained package and
the tool file was not attached at the doc-pass).

---

## 7. Chord Progression Catalogue Wizard (`ChordProgressionCatalogueWizard`)

**File:** `Assets/Scripts/Cards/Editor/ChordProgressionCatalogueWizard.cs`
**Namespace:** (global — should be namespaced, noted as minor cleanup)
**Menu:** MidiGenPlay → Chord Progression Catalogue Wizard...

### 7.1 What it does

Read-only browser for `ChordProgressionData` and `ChordProgressionPaletteSO` assets. Designers use it to find, filter, and inspect chord progressions by musical metadata. It does not create or edit assets — selecting a row pings/selects the asset in the Project window for standard Inspector editing.

### 7.2 Capabilities

- Configurable scan folders (defaults: `Assets/Resources/ScriptableObjects/Chord Progressions` and `Assets/Resources/Chord Progressions`).
- View modes: All, Progressions Only, Palettes Only.
- Sort by: Name, Path, Measures, Time Signature, Entry Count, Events Count. Ascending/descending.
- Filters: free-text search (blob-matched), time signature, measure range, subdivision range, tonality (multi-select with "include any-tonality" toggle), chord quality (multi-select).
- Palette rows show aggregated metadata from their contained progressions.

### 7.3 Boundary note

This tool operates on MidiGenPlay-owned data types (`ChordProgressionData`, `ChordProgressionPaletteSO`, `Tonality`, `ChordQuality`, `TimeSignature`). It is an ALWTTT-side convenience browser, not a MidiGenPlay authoring tool. It does not modify MidiGenPlay assets.

---

## 8. Card Inventory Window (`CardInventoryWindow`) — batch (3), 2026-05-03

**File:** `Assets/Scripts/Cards/Editor/CardInventoryWindow.cs`
**Namespace:** `ALWTTT.Cards.Editor`
**Menu:** ALWTTT → Cards → Card Inventory (priority 12, immediately after Card Editor and Deck Editor)

### 8.1 What it does

Read-only inventory browser for the project's card-related ScriptableObject assets. Surfaces a quick visual overview without requiring the user to navigate the Project window or open individual catalogs in the Card Editor. Each view supports a `Print` action (multi-line `Debug.Log`) and an `Export JSON` action (file dialog → `JsonUtility.ToJson(_, prettyPrint: true)`).

The window does not mutate any asset. All editing flows continue to live in the Card Editor and Deck Editor.

### 8.2 Layout

Single window with a top toolbar selecting one of four views:

- **All CardDefinitions** — every `CardDefinition` asset in the project, listed with kind badge (`[A]`/`[C]`/`[?]`), id, display name, inspiration cost, and a Ping button per row.
- **All Musician Catalogs** — every `MusicianCardCatalogData` asset, listed with musician type, asset name, total entry count, starter entry count, total starter copies (sum of `starterCopies` across starter-flagged entries), and a Ping button per row.
- **One Musician** — full entry list of a single musician's catalog, selected via a dropdown in the toolbar that appears only on this view. Shows id, starter status (`S×{copies}` when flagged, `—` otherwise), reward marker, unlocked-by-default marker, and unlock id.
- **All Generic Catalogs** — every `GenericCardCatalogSO` asset, each rendered as a heading row with entry count + Ping button followed by the same per-entry shape as the One Musician view. `GenericCardCatalogSO.Entries` reuses `MusicianCardEntry`, so the entry rendering is shared between the two views.

The toolbar's right-aligned actions (`Print`, `Export JSON`) operate on whichever view is currently selected.

### 8.3 Print to Console

Produces a multi-line `=== CARD INVENTORY — {ViewName} ===` block in the Console:

- View 1 (All CardDefinitions): one line per card with id, kind, cost, asset path.
- View 2 (All Musician Catalogs): one line per catalog with musician type, asset name, entry count, starter count, starter copies total.
- View 3 (One Musician): asset-name header followed by indented per-entry lines with id, flags, starter copies, unlock id.
- View 4 (All Generic Catalogs): same per-catalog shape as View 3, repeated for each generic catalog.

### 8.4 Export JSON

`EditorUtility.SaveFilePanel` → writes a pretty-printed JSON file via `JsonUtility.ToJson(_, true)`. The export schema is **informational and human-readable; it is not designed to be re-imported through `DeckJsonImportService` or any catalog import path**. It exists for debugging, audit logging, and external review (e.g. paste into a sheet, diff between two snapshots, share with another developer).

Per-view schemas:

- View 1: `{ "cardDefinitions": [{ "id", "displayName", "kind", "inspirationCost", "assetPath" }, ...] }`
- View 2: `{ "catalogs": [{ "musicianType", "assetName", "entryCount", "starterCount", "starterCopiesTotal" }, ...] }`
- View 3: `{ "catalogs": [{ "assetName", "musicianType", "entries": [{ "cardId", "flags", "starterCopies", "unlockId" }, ...] }] }`
- View 4: same shape as View 3, with `"musicianType": "<generic>"`.

After save, the file is auto-revealed in the OS file browser via `EditorUtility.RevealInFinder`.

### 8.5 Asset discovery

Uses `AssetDatabase.FindAssets("t:{TypeName}")` for all four asset types, then `AssetDatabase.LoadAssetAtPath<T>` per result. No caching — discovery runs every render frame. This is acceptable because the tool is editor-only and the asset counts are small (low tens to low hundreds of assets project-wide).

### 8.6 Boundary note

This tool is a **viewer**, not an authoring surface. It does not own any asset semantics. The Card Editor (§4) remains the authority for `MusicianCardCatalogData` editing; the Deck Editor (§5) remains the authority for `BandDeckData` editing; standard Unity Inspector handles `GenericCardCatalogSO` editing (or future tooling promotes it).

---

### 8.7 Detailed print + cross-links (AUTH-1, 2026-07-31)

A toolbar `Detailed` toggle (default ON) extends **Print** only — the on-screen
rows and the JSON export schemas (§8.4) are unchanged, and with Detailed OFF the
print output is the pre-AUTH-1 format. When ON, each card line is followed by an
indented parameter dump:

- **Common:** display name, performer rule (or fixed musician), inspiration
  generated, rarity, card type, exhaust flag.
- **Action:** `actionTiming`, legacy `conditions` count, and the `effects` list
  with per-spec parameters (plain-text formatter, deliberately separate from
  `CardEffectDescriptionBuilder`, which emits TMP rich text for players; unknown
  spec types fall back to the type name).
- **Composition:** `primaryKind`; `trackAction` role + bundle asset (name +
  concrete type) + a depth-1 dump of the bundle's visible serialized fields
  (read-only reflection over MidiGenPlay-owned SOs — no type coupling, arrays
  print size only; boundary-safe); `partAction` (action /
  musicianId; `customLabel` deleted at CARD-FACE-2); `modifierEffects` (type, asset name, scope, timing, `GetLabel()`);
  and the `effects` list as above.
- **Catalog entries** (Views 3/4): flags, starter copies, unlock id as before,
  with the card dump nested under each entry.

Cross-links: every card row gains an **Edit** button →
`CardEditorWindow.OpenAndSelect`. The window still mutates nothing (§8.6
stands); Edit is navigation, not editing.

## 9. Card asset factory (`CardAssetFactory`)

**File:** `Assets/Scripts/Cards/Editor/CardAssetFactory.cs`
**Namespace:** `ALWTTT.Cards.Editor`

Static utility class that separates card asset creation logic from the editor windows.

**Contract:**
`TryCreateCard(CreateCardRequest, out CreateCardResult, out string error)` → creates a `CardDefinition` + correct `CardPayload` subclass (`ActionCardPayload` or `CompositionCardPayload`), wires them together via `SerializedObject`, saves to disk.

**Responsibilities:**
- Derive default folder from catalog location if not specified.
- Create nested Payloads subfolder.
- Wire: id, displayName, performerRule, musicianCharacterType, cardSprite, inspirationCost, inspirationGenerated, payload reference.
- Safe file naming.
- Error reporting if serialized field names change.

**Used by:** `CardEditorWindow` (create wizard), `DeckCardCreationService` (deck save with new cards).

---

## 10. Musician catalog service (`MusicianCatalogService`)

**File:** `Assets/Scripts/Cards/Editor/MusicianCatalogService.cs`
**Namespace:** `ALWTTT.Cards.Editor`

Static editor-only helpers for safe catalog mutation.

- `ContainsCard(catalog, card)` — duplicate check.
- `TryAddEntry(catalog, card, flags, starterCopies, unlockId, out index, out error)` — adds entry with Undo support and dirty marking.

**Used by:** `CardEditorWindow` (add existing card, create wizard post-creation).

The Card Editor's per-row Starter / Copies columns (§4.6) do not call into this service because they mutate existing entries rather than adding new ones; they go through `SerializedObject` + `ApplyModifiedProperties` directly, which provides equivalent Undo and dirty-flag guarantees.

---

## 11. Composition card classifier (`CompositionCardClassifier`)

**File:** `Assets/Scripts/Cards/Composition/CompositionCardClassifier.cs`
**Namespace:** `ALWTTT.Cards`

Runtime-available (not editor-only) static classifier for composition card payloads. Used for UI classification and session logic, not for data authoring.

Classification methods: `AffectsSound`, `IsTempoCard`, `IsTimeSignatureCard`, `IsInstrumentCard`, `IsTonalityCard`, `IsModulationCard`.

Checks are based on concrete effect subclass types (`TempoEffect`, `MeterEffect`, `InstrumentEffect`, `TonalityEffect`, `ModulationEffect`) and `CardPrimaryKind` (Track/Part).

**Relevance to editor tools:** Can be used by editor tools for card preview info and catalogue filtering (M1.1 planned work).

---

## 12. Composition descriptors

### 12.1 `PartActionDescriptor`

**File:** `Assets/Scripts/Cards/Composition/PartActionDescriptor.cs`

Serializable descriptor for structural part actions: `PartActionKind` (CreatePart, MarkIntro, MarkBridge, MarkSolo, MarkOutro, MarkFinal), optional musician id for solos. **The optional custom label was deleted at CARD-FACE-2 (2026-09-21, D-SP1-6=B):** the player label derives from `PartActionKind`. Deleting it touched five consumers in the repo, three of them editor tools (`CardData`, `CardInventoryWindow`, `DeckEditorWindow`) outside the batch's file set (F-CF2-4).

### 12.2 `TrackActionDescriptor`

**File:** `Assets/Scripts/Cards/Composition/TrackActionDescriptor.cs`

Serializable descriptor for track targeting: `TrackRole` (Rhythm/Backing/Bassline/Melody/Harmony) + a `TrackStyleBundleSO` reference. The bundle field is **nullable at the serialization level but not optional in meaning** (BASS-1 D4=A, 2026-07-12): a Track card with a null `styleBundle` never creates a track — it augments the target musician's existing track *of that same role* if one exists, and is otherwise a PartEffect carrier only. Authoring contract: `SSoT_Card_Authoring_Contracts.md` §5.14; authority: `runtime/SSoT_Runtime_CompositionSession_Integration.md` §11.

Both are authored as fields on `CompositionCardPayload` and edited via the Card Editor's composition payload section.

---

## 13. File location summary

All editor tool source files:

```
Assets/Scripts/Cards/Editor/
  CardEditorWindow.cs              (partial)
  CardEditorWindow.JsonImport.cs   (partial)
  CardEditorWindow.LLM.cs          (partial; CE-L1, 2026-06-11)
  CardInventoryWindow.cs           (batch (3), 2026-05-03)
  CardAssetFactory.cs
  MusicianCatalogService.cs
  DeckEditorWindow.cs
  DeckEditorDtos.cs
  DeckJsonImportService.cs
  DeckCardCreationService.cs
  DeckValidationService.cs
  DeckAssetSaveService.cs
  ChordProgressionCatalogueWizard.cs
  PartEffectEditorWindow.cs        (AUTH-1, 2026-07-31)
  CardAuthoringNav.cs              (AUTH-1, 2026-07-31)
  InstrumentEffectEditor.cs        (AUTH-1b, 2026-07-31; [CustomEditor] for InstrumentEffect)
  CompositionInventoryWindow.cs              (CSV-1, 2026-07-18; #if UNITY_EDITOR && ALWTTT_DEV;
                                              namespace ALWTTT.DevMode.Editor — see §17)
  CompositionInventoryWindow.Cards.cs        (partial; CSV-4c)
  CompositionInventoryWindow.Progressions.cs (partial; INV-PROG-1, 2026-09-28)

Assets/Scripts/Cards/Editor/LLM/
  CardLLMVocabularyBuilder.cs      (Stage 1 — the only game-type toucher; CE-L1)

Assets/Scripts/Cards/LLMAuthoring/  (editor-only asmdef pair; CE-L1, 2026-06-11)
  ALWTTT.Cards.LLMAuthoring.asmdef
  AssemblyInfo.cs
  CardImportDtos.cs                (shared DTO schema)
  CardImportDtoParser.cs           (shared parse: JSON box + LLM routes)
  CardLLMVocabulary.cs             (snapshot POCO + palette descriptors)
  CardPaletteDescriptorScanner.cs
  CardPaletteIntentResolver.cs
  CardLLMPromptBuilder.cs
  CardLLMGenerator.cs
  CardLLMResponseHandler.cs
  CardLLMFieldPlan.cs
  Tests/                           (asmdef + fixtures + FakeLLMClient; 77 tests)

Assets/Scripts/Cards/Composition/
  CompositionCardClassifier.cs
  PartActionDescriptor.cs
  TrackActionDescriptor.cs

Assets/Scripts/Status/Editor/
  StatusEffectWizardWindow.cs

Assets/Scripts/Editor/Text/           (TXT-1, 2026-09-05)
  GameTextWindow.cs                   (the window; namespace ALWTTT.TextAuthoring)
  TutorialTextTable.cs                (catalogs -> languages -> rows model; diff/import/export)
  GameTextCsv.cs                      (RFC-4180 codec; no project dependencies)

Assets/Scripts/Characters/Editor/      (AMW-1, 2026-09-05)
  AudienceMemberWizard.cs              (namespace ALWTTT.Characters.Editor)

Assets/Scripts/Encounters/Editor/      (GEW-1, 2026-09-06)
  GigEncounterWizard.cs                (namespace ALWTTT.Encounters.Editor)

Assets/Scripts/Editor/                 (CARD-FACE-1/2; editor root, files governed individually)
  GameSymbolsDumpMenu.cs               (Dump sprite names)
  SymbolMetricsTuner.cs                (Tune symbol metrics / Fix horizontal)
  GameSymbolsCoverageMenu.cs           (Check symbol coverage; CARD-FACE-2)
```

> **Namespace note (TXT-1, D4).** The text tooling lives in `ALWTTT.TextAuthoring`, **not**
> `ALWTTT.Editor.*`. A namespace named `ALWTTT.Editor` would make the identifier `Editor` resolve
> to that namespace ahead of `UnityEditor.Editor` inside every `ALWTTT.*` namespace, breaking any
> `[CustomEditor]` class declared as `: Editor` (e.g. `InstrumentEffectEditor`).

> **AMW-1 extension (2026-09-05).** `ALWTTT.<Domain>.Editor` remains the house convention and is
> safe: `ALWTTT.Cards.Editor`, `ALWTTT.Status.Editor` and now `ALWTTT.Characters.Editor` all
> resolve `Editor` correctly, because the collision is caused only by a namespace named exactly
> `ALWTTT.Editor`. `ALWTTT.TextAuthoring` is the exception, not the rule.

> **GEW-1 confirmation (2026-09-06).** `ALWTTT.Encounters.Editor` follows the same convention. The
> domain word is taken from the **runtime namespace of the type being authored**, not from the
> folder the asset happens to sit in: `GigEncounterSO` lives at `Assets/Scripts/Data/Encounters/`
> but declares `namespace ALWTTT.Encounters`, so the window is `Encounters`, not `Data.Encounters`.

---

## 14. Known gaps and limitations

### 14.1 Status Icons pipeline disconnected (M1.2 — RESOLVED 2026-04-14)

`StatusIconsData` legacy lookup retired; sprite authority now lives on `StatusEffectSO.IconSprite`. See `SSoT_Status_Effects.md §3.3`.

### 14.2 Tooltip pipeline limited (M1.3a/b/c — RESOLVED 2026-04-23)

Card-effect text builder, hover tooltips with stacked keywords + statuses, right-click detail modal all shipped under M1.3 decomposition. Composition card face minimal display remains by design (covered by detail modal §10.3 in `SSoT_Card_System.md`).

### 14.3 ChordProgressionCatalogueWizard namespace

The class is in the global namespace. Should be moved to `ALWTTT.Cards.Editor` or a dedicated namespace for consistency.

### 14.4 No Dev Mode gig scene (M1.5)

No sandbox scene exists for runtime card/status/composition testing. M1.5 Phase 1–3 shipped Dev Mode overlay capabilities; the standalone sandbox scene remains a separate item.

### 14.5 Inventory viewer two-prefab arrangement (logged 2026-05-02 from UI-fix-A; appendix to batch (3) deferred 2026-05-03)

`CardUI : CardBase {}` is an empty subclass formalizing a two-prefab arrangement (gameplay card prefab + `CardUI.prefab` for the inventory canvas). Every `[SerializeField]` field added to `CardBase` going forward must be wired on both prefabs or the inventory side will NRE on `CardBase.SetCard`. Cleanup options logged in `CURRENT_STATE.md §4`: (α) collapse to a single prefab with view-only mode, (β) `CardUI.prefab` as Prefab Variant. A "Validate `CardBase` prefab variants" Card Editor action — which would reflect over `[SerializeField]` fields and report unwired refs at authoring time — was considered as a candidate appendix to batch (3) and deferred. Logged here as a candidate authoring-tool addition for a future QoL pass.

### 14.6 Card Editor inline effects-block UI on legacy catalogue alias (logged 2026-05-01)

`CardEditorWindow.cs` `DrawEffectsBlock` calls receive `_registries?.StatusCatalogue` — the legacy alias that exposes only the musicians catalogue. Audience-side statuses (e.g. `earworm`) are not visible in the inline effect-row dropdown for direct card editing. Affects authoring UX, not import resolution. No timeline; track until it bites.

### 14.7 True card copies in decks — RESOLVED (M4.4, 2026-04-29)

`BandDeckData` is now a multiset; the Deck Editor edits `count` per staged entry. See `SSoT_Card_System.md §13` and `SSoT_Card_Authoring_Contracts.md §5.10`.

### 14.8 Composition Inventory discovery under-reported — RESOLVED (2026-07-18, CSV-1b + CSV-1c)

Palette and then pattern discovery were both narrowed to the Resources scan roots,
producing incomplete listings and false `ORPHAN` flags. Fixed by unioning every family
with `AssetDatabase` plus a reference harvest; chord progressions went 13 → 48 and the
orphan column is now trustworthy. The residual runtime-side finding (the repositories
still cannot resolve most in-use content) is surfaced as the `OFF-ROOT` flag and tracked
as D-CSV-13 / D-CSV-14, not as a tooling gap. Full account in §17.7.

### 14.9 No instrument authoring tool (logged 2026-07-18)

Neither project has an editor window for `MIDIInstrumentSO` / `MIDIPercussionInstrumentSO`; `SSoT_Authoring_Tools.md §3` lists chord/drum/melody editors only. Instruments are authored through the standard Inspector. `CompositionInventoryWindow` §17 gives the first structured **view** of the family (soundfont/bank/patch/octave/volume + health flags), which is what CSV-4 curation needs, but it is not an authoring surface. If instrument authoring is ever tooled, the owning side must be decided first — the assets are package-owned.

---

(AUTH-1, 2026-07-31: the game-owned PartEffect family is now tooled — §18 — and
`InstrumentEffect` has a mode-conditional inspector — §18.9. This gap concerns
package-owned `MIDIInstrumentSO` / `MIDIPercussionInstrumentSO` assets and
stands unchanged.)

## 15. Cross-references

| Topic | Governed home |
|---|---|
| Card data contracts, JSON schema, effect list representation | `SSoT_Card_Authoring_Contracts.md` |
| Card gameplay semantics (action vs composition, payload model) | `SSoT_Card_System.md` |
| Status effect runtime semantics, catalogue, SO model | `SSoT_Status_Effects.md` |
| Composition session and song pipeline | `SSoT_Runtime_CompositionSession_Integration.md` |
| ALWTTT ↔ MidiGenPlay boundary | `SSoT_ALWTTT_MidiGenPlay_Boundary.md` |
| Runtime phase flow, deck/hand pipeline | `SSoT_Runtime_Flow.md` |
| Active roadmap (M1 tasks referencing these tools) | `Roadmap_ALWTTT.md` |
| LLM card-generation pipeline mechanism (CE-L1, §4.10) | **sin hogar documental** — `reference/Report_CardLLM_Pipeline.md` retirado 2026-08-08 (F16); solo código |
| LLM-generation pattern authority (cross-project) | MidiGenPlay `authoring/SSoT_Authoring_LLM_Generation.md` §7 |
| PartEffect runtime semantics (scope, timing, application order) | `SSoT_Runtime_CompositionSession_Integration.md` |
| `InstrumentEffect.RandomFromList` semantics (pick-once-then-persist, D-R2-7) | `SSoT_Runtime_CompositionSession_Integration.md` §11 |
| Tutorial dialog content, beats, copy voice | `planning/active/Design_Tutorial_System_v0_3.md` §5A / §6C — the **text pipeline** is owned here (§20); the **copy itself** is owned by the `.asset` files, with that doc as design-approved reference |
---

## 16. Configurable runtime SO surfaces (Inspector-only)

This section documents data ScriptableObjects that drive runtime behavior but are authored exclusively through Unity's standard Inspector (no dedicated editor window). They are listed here so the field surface and intent are governed alongside the editor tooling, even though no tool owns them.

### 16.1 `GigSetupConfigData` — picker configuration (M4.6-prep merged (1)/(4))

The asset wired into `GigSetupController.setupConfig` that drives the Gig Setup scene's selectable content.

| Field | Type | Purpose |
|---|---|---|
| `availableBandDecks` | `List<BandDeckData>` | Dev/QA fallback decks for the legacy path (`useMusicianStartersToggle = OFF`). |
| `availableEncounters` | `List<GigEncounterSO>` | Encounter dropdown contents. |
| `genericStarterCatalog` | `GenericCardCatalogSO` | Optional generic ("Owner: Any") starter cards added on top of per-musician catalogs in the auto-assembly path (M4.6-prep batch (2)). Null is valid. |
| `availableAudienceCharacters` | `List<AudienceCharacterData>` | Selectable audience pool for the audience picker. Runtime unions with the selected encounter's `AudienceMemberList`. |
| `maxAudienceCount` | `int` (min 1) | Mirror of GigScene's `AudienceMemberPosList.Count`. Audience picker validates against this on Start; selecting more blocks gig start with a clear error. |
| `defaultInitialGigInspiration` | `int` | Default starting Inspiration for new runs. |
| `defaultInspirationPerLoop` | `int` | Default Inspiration generated per loop. |
| `defaultDiscardHandBetweenTurns` | `bool` | Default per-turn discard policy. |
| `defaultKeepInspirationBetweenTurns` | `bool` | Default Inspiration carry-over policy. |
| `allowOverrideRequiredSongCount` | `bool` | Whether the setup scene exposes an override for required song count. |
| `defaultRequiredSongCount` | `int` (min 1) | Default required song count when not overridden. |

**Notes:**
- `availableBandDecks` continues to serve as the dev/QA fallback when `useMusicianStartersToggle = OFF`.
- `genericStarterCatalog` is unchanged from batch (2). Its provenance rule (generics are not recorded in `musicianGrantedActionCards` / `musicianGrantedCompositionCards`) lives in `GenericCardCatalogSO` doc-comments.
- `maxAudienceCount` is a manual mirror; if the GigScene's position list grows or shrinks, this field must be updated to match. Editor-time validator deferred to a future tooling batch.
- The picker boundary semantics (band/audience override decision rules, multiset-blind comparator, encounter-swap reset) are governed by `SSoT_Gig_Encounter.md §7`. This section only catalogues the field surface.

**Boundary note:** This is a runtime data SO, not an editor tool. It has no dedicated editor window; all fields are authored via Unity's standard Inspector. If a future authoring batch promotes a custom Inspector or wizard for this SO, that tooling gets a tool-section above (§4–§12 style), and this entry becomes a cross-reference to it.

---

## 17. Composition Inventory Window (`CompositionInventoryWindow`) — CSV-1, 2026-07-18

**File:** `Assets/Scripts/Cards/Editor/CompositionInventoryWindow.cs`, plus two partials in the same folder: `CompositionInventoryWindow.Cards.cs` (CSV-4c) and `CompositionInventoryWindow.Progressions.cs` (INV-PROG-1, 2026-09-28)
**Namespace:** `ALWTTT.DevMode.Editor` — **the namespace does not match the folder.** Until 2026-10-01 this section gave the path as `Assets/Scripts/DevMode/Editor/`; that path never existed. It was most likely inferred from the namespace, the same inference `PK_Manifest.md` §B.2 marks with † for withdrawn files. Corrected in INV-PROG-1-DOC against `Repo_Tree_Index.md` and fresh repo copies of the window and its partials. Request these files by the path above, never by the namespace.
**Menu:** ALWTTT → Dev → Composition Inventory (priority 30)
**Gate:** `#if UNITY_EDITOR && ALWTTT_DEV` (D-CSV-10=A — literal compliance with the batch constraint; relaxing to plain `UNITY_EDITOR` is a one-line change and would still ship nothing)

### 17.1 Documentary home (D-CSV-6=A, locked 2026-07-18)

This window browses **package-owned** assets (MidiGenPlay patterns, palettes, instruments) alongside ALWTTT-owned style bundles, which raised the question of where it is documented. `SSoT_Authoring_Tools.md §4` (MidiGenPlay) assigns package documentation to tools that **author or edit** package assets. This tool authors nothing and edits nothing — it is a game-side curation browser — so it is documented here, mirroring `CardInventoryWindow` (§8). The boundary rule is unaffected: nothing in this section defines package asset semantics; the window only reports fields the package already owns.

### 17.2 What it does

Read-only inventory and **curation worklist** over every composition asset family. It exists because CSV-3..CSV-6 cannot judge musical content that cannot first be listed, and because no naming convention exists yet (CR-9). Each view supports `Print` (multi-line `Debug.Log`) and `Export JSON` (`SaveFilePanel` → `JsonUtility.ToJson(_, prettyPrint: true)` → `Debug.Log` of the path → `RevealInFinder`), following the `CardInventoryWindow` pattern verbatim. **`Export All` (CSV-1c)** takes one `SaveFolderPanel` and writes every view (nine since INV-PROG-1) in a single pass using the same filenames and schemas; both export paths share `BuildJsonForView(View)`, and a view that throws is recorded and skipped rather than aborting the batch. It iterates `Enum.GetValues(typeof(View))`, so a view appended to the enum is exported without a second registration point. It exists because a full re-baseline (the CSV-1b/1c workflow) is otherwise a nine-dialog operation (seven before CSV-4c, eight before INV-PROG-1).

The window mutates nothing: no rename, no move, no `SetDirty`, no save (ST-CSV-7 PASS).

**Eighth view added at CSV-4c (D-CSV-16=A).** `Cards → Bundles` is the only view that
indexes *upward*. It lives in the partial file
`Assets/Scripts/Cards/Editor/CompositionInventoryWindow.Cards.cs`; the split is a
readability decision, not an architectural one — same class, same window, same read-only
invariant. `View.CardBundles` is appended last in the enum so `Export All`
(`Enum.GetValues`) picks it up without a second registration point.

**Ninth view added at INV-PROG-1 (2026-09-28).** `Progression Content` is the only view that
reports what a chord progression *says* — one chord per event, readable as a Roman line —
rather than its metadata. It lives in the third partial,
`Assets/Scripts/Cards/Editor/CompositionInventoryWindow.Progressions.cs`, for the same
readability reason as the second. `View.ProgressionContent` is appended after
`View.CardBundles`, so `Export All` picks it up and the serialized `_view` index of open
windows stays valid. It reuses the card → bundle index that the `.Cards` partial builds
and adds no discovery of its own. Model and rules: §17.14.

**Read-only invariant reaffirmed (D-CSV-19=A, 2026-07-20).** Rename and lifecycle operations belong to a **separate editor window** (batch **CSV-4b**), not to a mode inside this one. The reason is not purity: this window is the independent verification surface used *before and after* a bulk rename run, and a tool that both renames and reports cannot be trusted to report on its own renames. **Do not add mutation here.**

### 17.3 Views

Nine toolbar views:

- **Style Bundles** — every `TrackStyleBundleSO` (all subclasses), with `appliesTo` role, a summary of its direct pattern/palette references and, since CSV-4c, a `cards:` column giving the multiplicity and identity of every card that reaches it, plus the reachability flags of §17.6.
- **Drum Patterns** — `DrumPatternData` + `DrumPatternPaletteSO`.
- **Chord Progressions** — `ChordProgressionData` + `ChordProgressionPaletteSO` + `ChordProgressionLibrarySO` (the `MidiGenPlayConfig.progressionLibrary` reference is annotated `[config-wired]`).
- **Melody / Phrases** — `MelodyPatternData` + `PhraseArchetypeSO` + `PhrasePaletteSO`.
- **Melodic Instruments** / **Percussion Instruments** — split defensively, since `MIDIPercussionInstrumentSO` derives `MIDIInstrumentSO`.
- **Names Report** — every asset in every family with asset name, display name (when it differs), source tag and path. This is the input artifact for the CSV-4 naming convention; the window performs no renames.
- **Cards → Bundles** (CSV-4c) — the reverse index. One row per `CardDefinition` that
  carries a `TrackStyleBundleSO`, showing owner musician, track role, the resolved chain,
  which catalogue or deck contains the card, and — for `BasslineCardConfigSO` — the payload
  surface behind D9 (`chordExpression`, `arpeggioRate`, `arpeggioToneMode`, `pocketMode`,
  `pocketSlapBoost`/`pocketPopBoost`, `pocketCustomLanes`, `velocityJitter`,
  `randomRerollChance`, weight-list size). Sub-filters are local to this view: role,
  flagged-only, payload-columns toggle.
- **Progression Content** (INV-PROG-1) — one row per `ChordProgressionData`. The row shows
  the authored chords as a Roman line, the render policy that transforms them, the
  tonalities and cadence, every card that can reach the progression through
  card → bundle → palette or override → progression, and a reach **tier**. Four rules
  define the view, and each is detailed in §17.14:
  - **Events are the truth.** The Roman line is rebuilt from `events`. `originalInput` is
    provenance, exported beside the line and never copied into it.
  - **Authored is not rendered.** Under `DiatonicToPart` / `DiatonicToPartFunctional`, the
    color table or SECDOM, the chord that sounds depends on the part tonality at render
    time. The view shows the authored chord plus the policy that transforms it; it never
    simulates the render.
  - **Tiers reuse the §17.6 vocabulary one layer down:** `WIRED` > `UNWIRED-SRC` >
    `UNSOURCED` > `UNREACHABLE`. A progression takes the best tier over all of its card links.
  - **Usable = `WIRED`** (D2=B, INV-PROG-1): at least one card that reaches the progression
    sits in a connected catalogue or deck. The same three-hop floor applies as for bundles.

  The view has its own `Only usable (WIRED)` toggle and two Markdown buttons,
  `Copy Markdown` and `Export Markdown…`.

### 17.4 Discovery (CSV-1b + CSV-1c)

Every family is the **union** of the runtime read path and `AssetDatabase`, plus a
reference harvest. The runtime repositories are still consulted first, and their
membership is recorded — that recording is what produces the `OFF-ROOT` flag.

- Patterns: `PatternRepositoryResources` ∪ `AssetDatabase.FindAssets("t:{Type}")` ∪ harvest.
- Palettes: `TrackPatternConfigStoreResources<T>("Drums"/"Chords"/"Phrases")` ∪ `AssetDatabase`.
- Instruments: `InstrumentRepositoryResources` ∪ `AssetDatabase`.
- Style bundles, chord libraries, phrase archetypes: `AssetDatabase` only — no repository exists for these families.
- **Harvest:** after discovery, every palette, library and style bundle is walked and any referenced pattern or archetype still missing is added. Anything referenced by content in use belongs in the inventory regardless of where it lives.

**Why the union is necessary.** The repositories scan only their configured Resources
roots (`{resourcesPatternsRoot}/Chords|Drums|Melodies`, `resourcesInstrumentsPath`).
Several in-use families live outside them, so repository-only discovery silently omitted
real content — measured at CSV-1c: chord progressions went 13 → 48, and the 13 the
repository could see were *all* dead assets. The harvest has so far always been a no-op
(`HARVESTED = 0`); it is retained as a safety net for assets no scan root covers.

### 17.5 Filters

Time signature, source (`All` / `Package` / `Local`, derived from an asset path prefix of `Packages/`), free-text over asset + display name, orphan-only, duplicate-only, flagged-only, bundle-reachable-only, and an editable **reference part measures** field (default 8, matching `SongCompositionUI.PartEntry.measures`) that feeds the length-comparison flags. "Bundle-reachable" is the §18.6 `(off-band)` notion generalised project-wide: reachable from any style bundle's direct reference or via a palette that a bundle references.

**CSV-4c.** The shared `Flagged` toggle now applies to Style Bundles as well. It previously
received `null` for that view, which silently hid every bundle when the toggle was on;
bundle rows now supply the reachability flags of §17.6, so `Flagged` there means «only
bundles with a reachability problem» — the one-click way to produce the `UNREACHABLE`
worklist. The `Cards → Bundles` view carries its own sub-filter row (track role,
flagged-only, payload columns) and reuses only the shared free-text filter, matching against
card id, card display name and bundle name.

**INV-PROG-1b — wider text filter, Progression Content only.** In this view the free-text
filter also matches the Roman line, the flags, the tier label and the ids of the reaching
cards, in addition to the asset name and display name. So `UNKNOWN`, `V7/`, `ORIG-COUNT` or a
card id each find rows. The extra text is passed through the `displayName` argument of
`PassesCommonFilters`, and that shared function is **not** changed, so every other view still
filters by name only. All other shared filters apply here unchanged (TS, source, orphans,
dups, bundle-reachable). `Flagged` reads this view's full flag list, so the content flags of
§17.6 count. `Only usable (WIRED)` is local to this view. **Exports ignore every filter:**
`Export JSON`, `Export All`, `Copy Markdown` and `Export Markdown…` always contain every
discovered progression, and the view says so in its own help box.

### 17.6 Derived health flags

The point of the tool — what turns a listing into a worklist.

| Flag | Family | Meaning |
| --- | --- | --- |
| `EMPTY` | progressions, melody | no events / no notes |
| `SHORT-TAIL` / `OVERFLOW` | progressions | authored event span shorter / longer than `Measures × beatsPerMeasure × subdivisions` |
| `BASS-GAP` | progressions | `Measures` < reference part measures. **Static face of CR-7's "bass ends early"**: the bass renders the progression once with no repeat-to-fill (`SSoT_Composer_Bass_Track §1`), so a shorter progression leaves the bass silent for the remainder of the part. The backing track tiles and does not show this. |
| `LONGER-THAN-PART` | progressions | `Measures` > reference part measures |
| `BPMEAS-MISMATCH` | drums, melody | the asset's `beatsPerMeasure` field disagrees with its declared `TimeSignature` |
| `NO-LANES` / `ALL-SILENT` | drums | no lanes, or no active step in any lane |
| `OVERFLOW` | melody | last note ends past `TotalBeats` |
| `ORPHAN` | all patterns/palettes/archetypes | not referenced by any discovered palette, library, or style bundle. Reliable since CSV-1c. **Direct only** — an asset referenced solely by an *orphan* palette or library is dead by transitivity and is not flagged; that inference has to be made by reading the `refs` column. |
| `UNREACHABLE` | style bundles | no `CardDefinition` anywhere points at this bundle. **This is the flag D-CSV-16 was owed** (CSV-4c). Same *direct-only* caveat as `ORPHAN`, one layer up. |
| `UNSOURCED` | style bundles | at least one card points at it, but **none of those cards appears in any discovered catalogue or deck**. The bundle is alive only through an asset nothing distributes. |
| `UNWIRED-SRC` | style bundles | the cards are in a source, but **every such source is itself attached to nothing** — a `MusicianCardCatalogData` on no `MusicianCharacterData`, or a `BandDeckData` on no `GigSetupRosterSO`. |
| `DUP#n` | all | content-duplicate group id |
| `OFF-ROOT` | patterns, instruments | exists in the project, but **no runtime repository can resolve it** — outside every configured Resources scan root. It may still play via a direct palette/bundle reference, but it cannot appear in the dev pattern (§18.4) or instrument (§18.9) pickers, which are repository-fed. Measured 2026-07-18 against the (now superseded) 230-asset export: **30/30 live chord progressions are `OFF-ROOT`**, 1/41 drums, 2/14 melody, 0 instruments. Those family counts belong to the pre-cleanup inventory; the current baseline is the 183-asset export of 2026-07-20 (`CSV_Composition_Validation_Sub_Roadmap.md` §4.1.1). |
| `HARVESTED` | patterns, archetypes | no scan found it at all; listed only because something references it. The strongest possible signal that a scan root is wrong. |
| `NO-SOUNDFONT` / `OCTAVE-RANGE-INVERTED` / `VOLUME-ZERO` | instruments | authoring defects |
| `INNER-GAP` | progressions, **Progression Content view only** | an event starts after the end of the previous one, leaving a hole between events. A gap after the last event is `SHORT-TAIL`. A gap before the first event is flagged by nothing. Imported rests (`S (n)` in the editor grammar) produce gaps, not events, so a progression authored with rests carries this flag by design. |
| `OVERLAP` | progressions, Progression Content only | an event starts before the previous one ends |
| `UNKNOWN-DEGREE` | progressions, Progression Content only | a `ScaleDegree` name the display spelling does not know and enum order cannot resolve; the token shows `?<name>` |
| `DEGREE-BY-ORDER` | progressions, Progression Content only | a `ScaleDegree` name not in the spelling table, resolved by the enum's **value order** instead of its name. Said out loud rather than guessed silently. |
| `UNKNOWN-QUALITY` | progressions, Progression Content only | a `ChordQuality` name outside the suffix table; the token shows `[<name>]` |
| `ORIG-COUNT orig=n events=m` | progressions, Progression Content only | the chord count of `originalInput` differs from the event count. **Advisory:** see the definition below. When it fires, the view prints the raw `originalInput` under the row, with line breaks shown as `⏎`, so the mismatch can be diagnosed in place. |

**The six content flags (INV-PROG-1) exist only in the Progression Content view.** The
Chord Progressions view still uses `ProgressionFlags` unchanged. Progression Content shows
those same flags **plus** the six above, so a `Flagged` filter over the two views can return
different rows for the same asset.

**`ORIG-COUNT` — definition (INV-PROG-1b, alphabet completed in 1c).** The count is the
number of **Roman tokens** in `originalInput`. It is not the number of dash-separated pieces.
A token is:

- an optional accidental (`b`, `#`, `♭`, `♯`);
- a numeral (`I`…`VII` in either case);
- an optional suffix from the alphabet `maj9 maj7 maj m7b5 m9 m7 m6 m 7sus4 sus2 sus4 dim7 dim aug ø7 °7 ° + 9 7 6`;
- no letter or digit on either side.

Order within the alphabet matters: longer suffixes are tried first, so `IVmaj7` is one token,
not `IVmaj` + `7`. Rests (`S`) are not numerals and never count. Neither do words such as
`Ionian` or `via`, because a numeral followed by a letter outside the alphabet is rejected.
`-1` (no `originalInput`) suppresses the flag.

**History, kept because the first explanation was wrong.** The v1 dash split counted rest
pieces as chords, which produced the `orig=36 events=18` row (`44 Test`: 18 chords
interleaved with 18 rests). The v2 token count fixed that, but did not know bare `m` / `maj`
(`IIm`, `vim`, `Imaj`), so five rows remained. The 1c alphabet was checked against all 48
real `originalInput` values: 0 mismatches.

**Accepted limits, because the flag is advisory:** slash notation (`V7/V`) counts two
tokens, and a suffix outside the alphabet (`add9`) counts zero. The flag says the chord
counts differ. It never says which chord differs.

**Reachability is a three-hop walk, and the fourth hop is not checked (CSV-4c).** The chain
is `bundle ← card ← catalogue/deck ← musician/roster`. Each of the three flags above names a
*different* broken link, and they must not be collapsed: `UNREACHABLE` means delete the
bundle, `UNSOURCED` means the **card** is the orphan and the bundle may be fine,
`UNWIRED-SRC` means an entire catalogue or deck was never plugged in. Collapsing them is the
expensive mistake — it deletes a correct bundle because the catalogue above it is broken.

Nothing beyond the third hop is verified. A deck listed on a roster that no scene loads, or
a musician no roster offers, still reads as reachable. **A count of `UNREACHABLE` is a
floor, not a census of dead bundles** — verbatim the same warning §17.12 gives for `ORPHAN`,
for verbatim the same reason. Full transitive closure is CSV-6 work.

**Card-source discovery is a union of three sources** (CSV-4c, D-CSV4c-4=B):
`MusicianCardCatalogData` ∪ `GenericCardCatalogSO` ∪ `BandDeckData`, plus a full
`AssetDatabase` sweep of `CardDefinition` so an un-sourced card produces `UNSOURCED` rather
than being silently counted as reachable. `BandDeckData` is in the union because
`PersistentGameplayData` materialises authored decks directly, without passing through any
catalogue; omitting it would produce false `UNREACHABLE` on live content — the CSV-1b
failure mode repeated one layer up. **Not scanned:** reward pools, unlock tables and
runtime-generated cards. A bundle reachable only through one of those reads as `UNSOURCED`,
and the window states this limitation in its own UI rather than inferring reachability.

**Origin classification — a third `source` value is owed (2026-07-20, implementation is CSV-4b).** `source` currently resolves to `local` | `pkg` by path prefix. Package assets under `Packages/**/Samples/` are outside `Resources/` and therefore invisible to every runtime repository, yet remain visible to this window's `AssetDatabase` discovery — so they are listed permanently and are re-investigated on every inventory pass. They must be classified as a third origin, **`sample`**. Six assets are in this state as of MidiGenPlay 1.1.0 (`Samples/ExampleCatalogue/ChordProgressions/`). This is expected behaviour of the discovery union, not a regression: the union is deliberately broader than `Resources`, which is exactly why the 1.1.0 move did not reduce the consumer count.

**Duplicate signatures deliberately exclude naming and metadata** (asset name, `DisplayName`, `originalInput`, `songReferences`) so a rename cannot hide a duplicate and a duplicate cannot hide behind a different name. Progressions compare TS + measures + subdivisions + ordered events; drums compare grid + per-lane step/velocity strings; melody compares grid + ordered notes; instruments compare the `soundfont|bank|patch|patchIndex` quadruple (percussion additionally compares the mapping list).

### 17.7 Discovery defect — RESOLVED (CSV-1b + CSV-1c, 2026-07-18)

Recorded because the failure mode is subtle and will recur if discovery is ever
narrowed back to a single source.

The original window discovered palettes through `TrackPatternConfigStoreResources` and
patterns through `PatternRepositoryResources`, both of which scan only
`Resources/ScriptableObjects/Patterns/<type>`. Most project palettes and most in-use
chord progressions live outside that root. Two consecutive failures resulted:

- **CSV-1b (palettes).** First export found 1 drum / 1 chord / 1 phrase palette while
  style bundles referenced 5 / 4 / 2 by name. The reference index was therefore
  incomplete and `ORPHAN` was wrong: 38/40 drum patterns and 13/13 progressions
  falsely flagged. Fixed by unioning with `AssetDatabase`; drum orphans fell to 13/40
  and archetype orphans to 0.
- **CSV-1c (patterns).** Chords still showed 13/13 orphan afterwards, because the
  progressions those palettes reference were not in the pattern list at all — they
  live under `ScriptableObjects/Chord Progressions/{Major,Minor,Modal,Tests}`, a
  sibling of `Patterns/`. Fixed the same way: 13 → 48 progressions, orphans 13/13 →
  14/48, and the 14 remaining are genuinely dead.

**The residue is a runtime finding, not a tooling one.** The repositories still cannot
see that content, which is why `OFF-ROOT` exists (§17.6). It does not break playback —
palettes and bundles hold direct references — but it does mean the dev pattern-override
dropdown (`SSoT_Dev_Mode §18.6`) is fed a list that excludes every in-use progression.
Tracked as **D-CSV-13** (dropdown source) and **D-CSV-14** (whether the scan roots are
corrected); neither belongs to this window.

**D-CSV-14 scope reduced (2026-07-20, CSV-4).** The package-side chord-progression
Resources root no longer exists — it moved to `Samples/` in MidiGenPlay 1.1.0 — so
`Patterns/{Chords,Drums,Melodies}` are now the only package-side scan roots and the
remaining mismatch is **exclusively Assets-side**: local chords under
`ScriptableObjects/Chord Progressions/*` and two local melody patterns under
`Patterns/Melody` (singular) rather than `Patterns/Melodies` (plural). D-CSV-14 is
**no longer cross-boundary**; it stays with CSV-5.

### 17.8 Export schemas

- Bundles: `{ "bundles": [{ "type", "assetName", "appliesTo", "overrideRef", "paletteRef", "source", "assetPath", "cardRefs", "cardFlags" }] }` — `cardRefs` / `cardFlags` added at CSV-4c. **Additive only:** pre-CSV-4c exports remain readable; the two fields are absent there, not empty.
- Cards → Bundles (CSV-4c): `{ "sourceNotes": [string], "cards": [{ "cardId", "cardName", "owner", "cardRole", "cardSource", "cardPath", "bundleName", "bundleType", "bundleRole", "bundlePath", "paletteRef", "patternRef", "sources", "sourced", "wiredSource", "flags", "chordExpression", "arpeggioRate", "arpeggioToneMode", "pocketMode", "pocketSlapBoost", "pocketPopBoost", "pocketCustomLanes", "velocityJitter", "randomRerollChance", "randomFigureWeights" }], "unreachableBundles": [{ "assetName", "type", "appliesTo", "source", "assetPath", "flags", "bassline" }] }`

  The Bassline payload is a **nested `bassline` object**, present in both `cards[]` and
  `unreachableBundles[]` (CSV-4c riders). It was nested when the real version of
  `BasslineCardConfigSO` arrived: the surface went from 10 fields to 24, and flat it would
  have put 24 bass columns on every Rhythm row.

  `{ "isBassline", "chordExpression", "arpeggioRate", "arpeggioToneMode", "pocketMode", "pocketSlapBoost", "pocketPopBoost", "pocketCustomLanes", "pocketSlapLanes", "pocketPopLanes", "velocityJitter", "randomRerollChance", "randomFigureWeights", "selfPocketSubdivision", "selfPocketPattern", "selfPocketPatternSteps", "selfPocketPhraseActive", "selfPocketPhraseLengthBars", "selfPocketVariantSelection", "selfPocketSubstitutions", "hammerOffsetDegrees", "pullOffsetDegrees", "ghostVelocityFactor", "ghostPopVelocityFactor", "hammerOnVelocityFactor", "pullOffVelocityFactor", "ghostGateBeats" }`

  **Two reading rules.** `JsonUtility` never omits a field, so a non-bass row emits the
  object anyway with empty strings and zeros: **read `isBassline`, not the emptiness of a
  string**. And the `selfPocket*` group is populated **only** when
  `pocketMode = SelfPocket`; under `Off` or `SlapPocket` those values exist in the asset but
  nothing reads them, and exporting them would imply the card is modelled by numbers it
  ignores. `selfPocketPattern` is exported as glyphs (`S` slap · `P` pop · `·` rest · `g`
  ghost · `p` ghost-pop · `h` hammer-on · `o` pull-off) so a cyclic pattern reads as a rhythm
  and not as a list of enums. The Bassline payload fields are `null`/`0` for non-Bassline
  families. `sourceNotes` records what was scanned and what was found unwired; it is
  exported, not just displayed, so a stored export can be audited later for what its
  reachability figures were based on.
- Pattern views: `{ "patterns": [{ "assetName", "displayName", "timeSignature", "measures", "subdivisions", "contentCount", "source", "refs", "flags", "assetPath" }], "palettes": [{ "type", "assetName", "displayName", "entryCount", "refs", "orphan", "source", "assetPath" }] }`
- Instrument views: `{ "instruments": [{ "assetName", "instrumentName", "instrumentType", "soundFont", "bank", "patch", "patchIndex", "octaveMin", "octaveMax", "volume01", "percussionMappings", "flags", "source", "assetPath" }] }`
- Names Report: `{ "names": [{ "family", "assetName", "displayName", "source", "assetPath" }] }`
- Progression Content (INV-PROG-1): `{ "sourceNotes": [string], "legend": [string], "progressions": [{ "assetName", "displayName", "source", "assetPath", "timeSignature", "measures", "beatsPerMeasure", "subdivisions", "roman", "originalInput", "songReferences": [string], "qualityRenderPolicy", "useColorTable", "cadence", "tonalities": [string], "events": [{ "index", "startStep", "lengthSteps", "position", "lengthMeasures", "degree", "degreeAccidental", "quality", "isDiatonic", "velocity", "hasAppliedTarget", "appliedTarget", "token" }], "refs", "bundles": [string], "cards": [{ "cardId", "owner", "cardRole", "bundle", "via", "sources", "tier" }], "inConfigLibrary", "tier", "usable", "flags" }] }`. File `CompositionInventory_ProgressionContent.json`.

  **Reading rules.**
  - `sourceNotes` carries the card-source notes of the Cards → Bundles view plus the
    reference part measures used for `BASS-GAP`, so a stored export records what its tiers
    and flags were computed against.
  - `legend` travels inside the file because `roman` is a display format, not data.
  - `tonalities` empty means **any** tonality.
  - `events[].position` is `c<measure>.<beat>`, 1-based.
  - `lengthMeasures` is a float.
  - `appliedTarget` is `""` unless `hasAppliedTarget`.
  - `degree` / `quality` are enum **names**, never ordinals.
  - `bundles[]` entries read `<bundle> [override]` or `<bundle> [palette:<palette>]`.
  - `tier` is the best tier over all card links. `usable` is exactly `tier == "WIRED"`.
  - `flags` is `;`-joined, like the other views.

- Progression Content, **Markdown** (INV-PROG-1, `Copy Markdown` / `Export Markdown…`,
  default `CompositionInventory_ProgressionContent.md`, UTF-8 without BOM, **written in
  Spanish**). It is the human-readable list, and it is not JSON with different syntax: it
  is for reading progressions, not for parsing them. Its parts, in order:
  - title, generation time and a legend;
  - a summary table of progressions per tier, with total;
  - the scanned card sources;
  - one section per tier, in tier order, each a table with columns progression · Roman ·
    meter · policy · tonalities · cadence · cards (via);
  - a per-progression detail block: path, meter, subdivisions, policy, tonalities,
    cadence, Roman line, `originalInput`, song references, refs (plus whether it is in
    `MidiGenPlayConfig.progressionLibrary`), flags, and one table row per event (position,
    duration, degree, accidental, quality, diatonic, SECDOM target, velocity, token).

As with `CardInventoryWindow` (§8.4), these schemas are **informational and human-readable; they are not designed to be re-imported** through any authoring path.

### 17.9 Boundary note

Viewer only. Pattern, progression and melody **authoring** remains package-side (`SSoT_Authoring_Tools.md §3`); style-bundle authoring remains card-side (`SSoT_Card_Authoring_Contracts.md`). No instrument editor exists in either project — the instrument views are the only structured view of that family that currently exists, and that remains a viewing surface, not a promotion of ownership.

### 17.10 Card → bundle reverse index — CLOSED (CSV-4c, D-CSV-16=A)

**Historical record (why the gap existed, 2026-07-18 → 2026-08-10).** The window indexed
references *downward* only — bundle → palette → pattern — so it could say whether a pattern
was used but never whether a **bundle** was. `TrackStyleBundleSO` rows therefore carried no
orphan status, and bundle cleanup could not be decided from any export. Several
visibly test-flavoured bundles (`Rhythm - Card Config SO`, `Melody Card Config - Test`,
`TEST Bassline Card Config SO`, `2CBacking001TestProg_…`, the two `Backing Card Config
[roman]` assets) sat in permanent ambiguity. `CardInventoryWindow` (§8) did not supply the
other direction either. The decision was locked **A** at CSV-4 (2026-07-20) and **escalated
to blocking** when the liveness of the Modal and Test chord palettes could only be
established from the user's statement rather than from tooling — the reachable-progression
figure CSV-4 recorded (14 of 33) therefore rested on recollection. **Keep this paragraph:**
the failure was not the missing feature, it was a measured number entering documentation
without a measuring instrument behind it.

**Closed at CSV-4c.** `CompositionInventoryWindow.Cards.cs` builds the
`CardDefinition → TrackStyleBundleSO` index and surfaces it as (a) the `cards:` column on
Style Bundles, (b) the `Cards → Bundles` view, (c) the `UNREACHABLE` / `UNSOURCED` /
`UNWIRED-SRC` flags of §17.6, (d) two fields on the bundles export schema and a new export
schema (§17.8).

**Three code-truth findings recorded at closure**, because each contradicts an assumption
that was reasonable before the code was read:

1. **Arity is 0..1, not many.** A card reaches at most one bundle: the only card-side
   reference in the codebase is `CompositionCardPayload.TrackAction.styleBundle`. The
   multiplicity is on the other side — many cards per bundle — and that is where the
   multiset lives. The index is kept edge-shaped so a second card-side slot would not
   require reshaping it.
2. **`BandDeckData` is a fourth card source** and had to be added; see §17.6.
3. **The base class holds no asset references — verified, not inferred (2026-08-10).**
   `TrackStyleBundleSO` carries exactly one field, `appliesTo`. The chain walk in
   `BuildReferenceIndex` is therefore complete: nothing is reachable through the base that
   the per-family `switch` misses. CSV-4c was written before this file was available and
   flagged the inference as an open risk; the risk is now closed, not merely aged out.
   Related, from the same read: `TrackRole` has six values and one of them, **`Lead`, is
   targeted by no bundle family** — no `LeadCardConfigSO` exists. Recorded as an
   observation, not a defect.
4. **For the whole Bassline family, the chain terminates at the bundle.**
   `BasslineCardConfigSO` holds no pattern and no palette reference — it is absent from the
   `BuildReferenceIndex` switch for that reason. Its musical identity is entirely
   **payload-born** (expression / pocket / walk). The view reports
   `chain: (payload-born — no pattern/palette ref)` rather than fabricating a chain. This is
   the same fact underneath **D9**: a Fingered bass sitting under a Slap one is a payload
   difference, not an instrument difference — because for bass there is no intermediate
   asset in which the difference could hide.

### 17.11 Instrument curation is pool-level, not asset-level (D-CSV-18=A, 2026-07-20)

All 79 instruments (70 melodic + 9 percussion) report `source: pkg`. Under **D-CSV-7=A** (asset ownership is location-based: `Assets/` is ALWTTT's, `Packages/` is MidiGenPlay's), ALWTTT can neither rename, delete, nor retune them — `volume01` included.

Instrument curation is therefore a **pool-level** activity. A listening verdict resolves to an edit of `InstrumentRules` and the per-musician whitelists, which are **ALWTTT-owned**; it never resolves to an edit of the instrument asset. Asset-level defects become package asks instead — the open one is **D-BAG-3 / MGP-MIX-1** (per-instrument mix balance; `SSoT_ALWTTT_MidiGenPlay_Boundary.md` §4.3).

This is the boundary rule applied correctly, not a workaround: **the package owns the instrument, ALWTTT owns who plays it.**

Consequence for the window: the instrument views remain a *reporting* surface. They tell you which instrument to remove from a pool; they are not, and must not become, an instrument editor (§17.9).

---

### 17.12 Barrido de huérfanos post-R3 (LOG-1, 2026-08-08)

**Alcance del barrido (D-LOG-2=B): solo los huérfanos que R3 creó.** No es una pasada de
inventario general. Retirados: **`Chord Palette - Test` y sus 4 progresiones muertas**, que
quedaron sin referencia al cerrar R3. El destino del trabajo de curación general sigue siendo
**CSV-6**; este barrido no lo adelanta ni lo sustituye.

**Recordatorio operativo — `ORPHAN` es DIRECTO, y la transitividad sigue sin marcarse.** El
flag `ORPHAN` (§17.6) marca un asset no referenciado por ninguna paleta, librería o style
bundle *descubierto*. Un asset referenciado **únicamente por una paleta huérfana** está muerto
por transitividad y **no se marca**: esa inferencia hay que hacerla leyendo la columna `refs`.
Es precisamente el caso que se acaba de barrer a mano —una paleta huérfana arrastrando cuatro
progresiones que el flag no señalaba— y seguirá siendo manual hasta que CSV-6 aporte cierre
transitivo. **Un conteo de `ORPHAN` no es un conteo de assets muertos; es un suelo.**

**Conteo de inventario — 232 assets (export del 2026-08-08).** Línea base vigente, medida con
`Export All` sobre las siete vistas. El `Names Report` devuelve 232 filas y cuadra exactamente
con la suma por familia, así que las vistas no se solapan ni pierden nada. Sustituye a la línea
base de **183 del 2026-07-20**, que pasa a **histórica y no citable como actual**.

| Familia | 183 (2026-07-20) | **232 (2026-08-08)** | Δ |
| --- | --- | --- | --- |
| Progresiones de acordes | 33 | **48** | +15 |
| Paletas / librerías de acordes | 4 | **6** | +2 (5 `ChordProgressionPaletteSO` + 1 `ChordProgressionLibrarySO`) |
| Patrones de percusión | 27 | **36** | +9 |
| Paletas de percusión | 5 | **5** | = |
| Patrones de melodía | 3 | **5** | +2 |
| Paletas de frases | 3 | **4** | +1 |
| Arquetipos de frase | 9 | **14** | +5 |
| Style bundles | 19 | **35** | +16 (14 Bassline · 8 Melody · 7 Rhythm · 6 Backing) |
| Instrumentos melódicos | 70 | **70** | = |
| Instrumentos de percusión | 9 | **9** | = |
| **Total** | **183** | **232** | **+49** |

**Los +49 no deben leerse como «contenido nuevo bueno».** Cubren R0–R3 completos (bundles de
Conito y de las tres Wormus, patrón de melodía, paleta de frases), la consolidación de
progresiones de CONT-B y los 8 patrones de percusión de 8 compases. Atribuir cada delta asset
por asset es trabajo de curación, no de conteo: pertenece a CSV-4b/CSV-6, no a esta sección.

**Salud medida en el mismo export** (recordatorio de arriba: `ORPHAN` es un **suelo**, no un
censo de assets muertos):

- **15 patrones `ORPHAN`** (11 de ellos progresiones) y **4 paletas o frases huérfanas**:
  `Chord Palette - Bass Defaults`, `Chord Palette - Test`, `_ChordProgressionLibrary`,
  `PhrasePalette_SingingField`.
- **`BASS-GAP` en 14 progresiones** (8× 4m, 4× 2m, 2× 1m frente a una parte de 8 compases) —
  la señal que motiva el estándar de 8 compases de **CR-10 / D-CSV-23**.
- **3 `LONGER-THAN-PART`** (2× 16m, 1× 24m) y **1 `SHORT-TAIL`** (span 255/256 pasos).
- **3 `DUP#1`**, dos de ellos los `ProgSmoke_*` locales.
- **7 `OFF-ROOT`, y su reparto cierra la verificación pendiente de D-CSV-14:** cinco son
  package-side bajo `Packages/…/Samples/ExampleCatalogue/ChordProgressions/` (efecto del
  movimiento a `Samples/` de MidiGenPlay 1.1.0 — no es de ALWTTT arreglarlo), y los **dos
  locales son exactamente** `Melody_4-4_2m_8n` y `Melody_6-4_2m_11n`, bajo `Patterns/Melody`
  (singular). **Cero `OFF-ROOT` locales en progresiones y percusión**, tal como anticipaba la
  resolución de CONT-B. El residuo es de dos ficheros; su alineación a `Patterns/Melodies` es
  trabajo de CSV-4b/CSV-5.

**Alcanzabilidad de bundles — primera medición con herramienta (CSV-4c, 2026-08-10).**

| Métrica | Valor |
| --- | --- |
| `CardDefinition` escaneadas | 50 |
| Cartas de composición que portan un style bundle | 19 |
| Bundles alcanzados / total | **18 / 35** |
| `UNREACHABLE` | **17** (10 Bassline · 4 Melody · 3 Rhythm) |
| `UNSOURCED` | 3 |
| `UNWIRED-SRC` | 1 |
| Fuentes de cartas | 4 catálogos de músico (4 enganchados) · 2 genéricos (1 enganchado) · 3 mazos (1 en roster) |

**Casi la mitad de los style bundles del proyecto no los alcanza ninguna carta.** El reparto
por familia importa más que el total: **10 de los 14 bundles de Bassline están muertos**
(`SlapV1`–`SlapV4`, `Bend1`, `Bass_Phrase_Aeroplane4`, `BassCard_W2_Improv`, `BassLineTest`,
`TEST Bassline Card Config SO`, `starter_slap_bass_Payload_Bassline_StyleBundle`), frente a
4 de 8 en Melody y 3 de 7 en Rhythm. La familia más numerosa y más trabajada es también la
que más residuo de iteración acumula.

**Nota de nomenclatura corregida por la medición.** Hasta CSV-4c se hablaba indistintamente
de «las 14 cartas/bundles de Bassline». Son **14 bundles y 4 cartas**. La confusión venía de
no tener el índice; ya no aplica.

**Esta es la primera cifra de alcanzabilidad de bundles del proyecto medida con
herramienta.** La cifra de CSV-4 sobre progresiones alcanzables (14 de 33) se estableció de
memoria; queda **histórica y debe re-medirse**, no re-citarse.

**Tres hallazgos de contenido del mismo export**, todos con lote destinatario:

1. **`starter_slap_bass_Payload_Bassline_StyleBundle` está `UNREACHABLE`** mientras la carta
   `starter_slap_bass` apunta a `BasslineCardConfig_SlapV1`, hecho a mano. Es **D-CSV4b-2
   observado en el proyecto**: el bundle autogenerado quedó huérfano al repuntar la carta.
   > **Corrección de procedencia (F-R5f-7, 2026-08-28).** Esta fila decía `SlapV5`. Medición por
> export de inventario en R5-f: `starter_slap_bass` apuntaba a `SlapV3` y quedó repuntada a
> `SlapV1` bajo D3=A (la técnica más sobria para la carta de mano inicial). Los seis bundles
> `Slap*` restantes más `SuperSlapV1` y `starter_slap_bass_Payload_Bassline_StyleBundle` figuran
> `UNREACHABLE`; **dos dejaron de estarlo** al importarse `conito_slap_groove` y
> `conito_super_slap`.
2. **Dos cartas de bajo fuera del catálogo de su músico.**
   `Gusano_C_Bassline_001_WormWalk` y `…_002_WormPulse` leen `UNSOURCED`. **«Gusano» es el
   nombre retirado de Sibi**, cuyo `Sibi_CardCatalogData` existe y está enganchado — las dos
   cartas simplemente no figuran en él. Abierto: el catálogo de Sibi solo contiene cartas de
   **Backing** y estas dos son de **Bassline**, mientras el bajista del roster es Conito; hay
   que decidir si Sibi cubre ambas pistas (⇒ añadir las entradas) o si son residuo de
   experimentación (⇒ borrarlas con los bundles asociados en CSV-6).
   **Residuo de nomenclatura, entrada directa para CSV-4b:** los assets conservan tres
   generaciones del mismo músico — `Gusano_C_*` (retirado), `wormus_*` / `starter_wormus_*`
   (intermedio) y `sibi_*` / `Sibi_*` (actual). El índice inverso es lo que puso las tres
   capas en la misma tabla.
3. **D9 medido: el slap y el fingered difieren en tres ejes a la vez, y ningún mando de
   compensación está tocado.** Con la superficie completa de `BasslineCardConfigSO`
   (2026-08-10) el contraste es:

   | | `starter_slap_bass` | `starter_finger_bass` |
   | --- | --- | --- |
   | pocket | **SelfPocket**, grid `QuarterBeat` | `Off` |
   | densidad | 4 posiciones candidatas por pulso | 1 nota por pulso (`PerBeat`) |
   | patrón | `SggP·gpPSgg·PggP` (16 pasos) | — |
   | alfabeto | 2 slap · 2 pop · **8 ghost** · 1 ghost-pop · 2 rest | ataque pleno siempre |
   | altura | `Block` + `RepeatedNote` | `ArpeggioUp` + `ChordToneWalk` |
   | frase | OFF (tabla vacía) | — |

   **Más de la mitad de los golpes del slap son ghosts al 0.60 del factor de velocidad**, y
   sus dos únicos ataques plenos por ciclo caen contra una línea fingered que ataca cada
   pulso a velocidad íntegra. La diferencia es de **densidad y de clase de golpe**, no de
   instrumento ni de ganancia.
   Y los mandos que existen precisamente para reequilibrar esto están **todos a cero en las
   cuatro cartas vivas**: `pocketSlapBoost`, `pocketPopBoost`, `velocityJitter`,
   `randomFigureWeights`. **D9 queda acotada como payload-born y corregible con lo ya
   implementado**, sin tocar instrumentos ni pedir nada al paquete.

4. **Los cinco `BasslineCardConfig_Slap*` son una serie de iteración, no basura.** Leídos en
   orden por su patrón: `SP`@HalfBeat → `S·gP` → `SggP·ggP` → `SggP·gpPSg·PggpP` →
   `SggP·gpPSgg·PggP`. V4 y V5 difieren en dos glifos. **Consecuencia para CSV-6: no aplicar
   borrado en bloque a los 10 bundles muertos de Bassline** — cuatro de ellos son el
   historial de audición de la carta que sí está viva, y la decisión correcta puede ser
   archivarlos, no eliminarlos.

5. **La maquinaria de frases de PHRASE-1 no la alcanza ninguna carta.** Los dos únicos assets
   del proyecto con `selfPocketPhraseActive = true` son `Bass_Phrase_Aeroplane4` y
   `BassLineTest`, y ambos son `UNREACHABLE`. La función más reciente del paquete está
   autorizada, autorizada en assets y **a cero de alcance desde el juego**. Es contenido, no
   herramienta; sin lote asignado.

### 17.13 Cards → Bundles view (CSV-4c)

**Row model.** One row per `CardDefinition` carrying a style bundle. Line 1: source tag,
card id, resolved owner, card track role, bundle name and bundle type, reachability flags,
`Ping` buttons for card and bundle. Line 2: the resolved chain and the source list
(`musCat:` / `genCat:` / `deck:`, each suffixed `(unwired)` when the source itself is
attached to nothing). Line 3, when the toggle is on and the bundle is a
`BasslineCardConfigSO`: the payload surface.

**Owner resolution order:** the `MusicianType` of every musician catalogue containing the
card (joined with `/` when more than one) → `(any)` when
`CardPerformerRule.AnyMusician` → the card's `FixedPerformerType`. Catalogue membership wins
because it reflects who actually receives the card, not who is permitted to play it.

**`appliesTo` vs the card's track role.** Both are displayed and they may differ. This is
**not** a defect: `appliesTo` is a cosmetic tag (`BasslineCardConfigSO.Reset` sets it on
creation) and the composer resolves the bundle from the track's Style slot, not from that
field. Recorded here so a future reader does not chase it as a bug.

**Unreached-bundles section (rider, added after the first export).** Below the card rows,
the view lists every bundle **no card reaches**, honouring the role and text filters and
carrying the same payload line. Reason: the first export returned 10 of 14 Bassline bundles
as `UNREACHABLE`, and their payload was visible nowhere — Style Bundles renders
`(no pattern refs)` for the family and this view skipped them for lack of a card, so
deciding which dead bundle to revive versus delete meant opening each asset in the
Inspector. With a role filter set, the two sections together are the **complete family**:
`Role: Bassline` ⇒ 4 rows with a card + 10 without = 14.

**Read-only, like everything else in §17.** The view loads through `AssetDatabase`, never
writes, never `SetDirty`s, never saves. Verified by **ST-CSV4c-1**, which is a regression
re-run of ST-CSV-7 over all eight views.

### 17.14 Progression Content view (INV-PROG-1, 2026-09-28)

**Why it exists.** Every other chord-progression surface in this window reports metadata:
time signature, measures, event *count*, refs and health flags. None of them could answer
"what does this progression play, and can a player get it?" Answering that meant opening
each asset in the editor and walking the card chain by hand.

**Row model.**

- **Line 1:** source tag, asset name, time signature and measures, short policy, tonalities
  (`Any` when the list is empty), cadence, tier, and `Ping`.
- **Line 2:** the Roman line, as a selectable text field.
- **Line 3:** the reaching cards, each written as `id (owner, tier) via bundle [via]`. When
  no card reaches the progression, the line lists the bundles instead.
- **Then:** the raw `originalInput`, only when `ORIG-COUNT` fires, followed by the flags.

A header line counts progressions per tier. Rows sort by tier, then by first bundle, then by
asset name.

**Short policy labels.**

- `AA` = AsAuthored
- `DTP` = DiatonicToPart
- `DTPF` = DiatonicToPartFunctional

`+color` means the REQUALITY-2 color table is on. Under `AA` the table has no effect, so the
label reads `+color(inerte)`.

**Reach.** Only `BackingCardConfigSO` bundles reach progressions, and they do so in two ways:

- through `progressionOverride`, which reads `via = override`;
- through each entry of `progressionPalette`, which reads `via = palette:<name>`.

Card links come from the `.Cards` partial's index. Each link is classified as follows:

- `WIRED` when any source holding the card is wired;
- else `UNWIRED-SRC` when the card is in some source;
- else `UNSOURCED`.

A progression with no card link is `UNREACHABLE`.

`inConfigLibrary` records whether the progression is listed in
`MidiGenPlayConfig.progressionLibrary`. It is **deliberately not counted as reach**: what
that library does at runtime as a fallback has not been verified, so counting it would
assert reachability no tool has measured.

**Roman spelling (display only).**

- **Numeral:** taken from the `ScaleDegree` **name**. `LeadingTone` / `Leading` /
  `Subtonic` all map to `VII`. An unknown name falls back to enum value order
  (`DEGREE-BY-ORDER`), and only if that also fails does it show `?<name>`
  (`UNKNOWN-DEGREE`).
- **Case and suffix:** taken from the `ChordQuality` name. Minor-family qualities are
  lowercase. Suffixes are explicit: `im7`, `IV9`, `Imaj7`, `vim9`, `°`, `+`, `ø7`, `°7`.
  An unknown quality shows `[<name>]` (`UNKNOWN-QUALITY`).
- **Accidental:** a `b` or `#` per step of `degreeAccidental`.
- **SECDOM:** an event with an applied target shows `X→V7/Y`. The stored chord X is ignored
  at render (D-SD-OWN=A), and Y is printed uppercase because its case depends on the part
  mode.
- **Duration:** `(n)` gives the duration in measures. Tokens join with ` - `.
- **Empty progression:** reads `(sin eventos)`.

Both enums are package-owned and append-only, so spelling couples **by name**, never by
ordinal — the same boundary rule as LOG-1's chord-label repair (D-LOG-1=B, `SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8.10).

**The Roman line is not the import grammar.** It is a display format with its own legend.
It is not the `ChordProgressionEditor` Roman grammar and is not designed to be re-imported,
exactly like the JSON schemas (§17.8).

**Read-only.** Like the rest of §17: no write, no `SetDirty`, no save. The reach index is
cached against the identity of the discovered progression list, which `RefreshCatalog`
reassigns, so the cache needs no edit to discovery.

**Known limits.**

- **Suffix table duplicated with LOG-1.** The quality → suffix table here and the chord
  label suffix table of LOG-1 (`SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8.10) are two copies of one convention, and
  they have not been reconciled.
- **`progressionLibrary` excluded from reach** (above).
- **Three-hop floor.** Reward pools, unlock tables and runtime-generated cards are not
  scanned. A `WIRED` count is a floor, not a census — the same caveat as `UNREACHABLE`
  (§17.6).
- **Leading gap.** A gap before the first event is flagged by nothing (§17.6, `INNER-GAP`).
- **`ORIG-COUNT` limits** are listed in §17.6.

**Content findings are not recorded here.** What the first export revealed about the
catalogue (the modal palette count, test content reachable in play, the Ragtime SECDOM
marks) is operational truth and lives in `CURRENT_STATE.md` (INV-PROG-1 row) and
`changelog-ssot.md`. This section documents the tool only.

## 18. Part Effect Editor (`PartEffectEditorWindow`) — AUTH-1, 2026-07-31

**File:** `Assets/Scripts/Cards/Editor/PartEffectEditorWindow.cs`
**Namespace:** `ALWTTT.Cards.Editor`
**Menu:** ALWTTT → Cards → Effect Editor (priority 13, after Card Inventory)

### 18.1 What it does

First authoring surface for the PartEffect asset family, which was
Inspector-only until AUTH-1 — the friction surfaced during R2/Conito authoring.
Lists every `PartEffect`-derived asset in the project; supports type filter +
name search, inline editing, Create, Duplicate, Delete with a reference-usage
warning, an on-demand Find Usages scan, and Export JSON.

### 18.2 Scope (D-AUTH1-2=A)

PartEffect **SO assets only**. `CardEffectSpec` entries are `[SerializeReference]`
payload data with no asset identity; their editing remains in the Card Editor's
payload panel (§4). "Spec templates/presets" are explicitly out of scope for v1.

### 18.3 Type discovery

Concrete types come from `TypeCache.GetTypesDerivedFrom<PartEffect>()`
(abstract/generic excluded) — never a hardcoded list. Family at close:
`InstrumentEffect`, `MeterEffect`, `ModulationEffect`, `TempoEffect`,
`TonalityEffect`, plus `DensityEffect` and `FeelEffect` (declared in
`PartEffect.cs`; no assets authored). New subtypes appear in the filter and
Create menus automatically.

### 18.4 Create / Duplicate / Delete

- **Create:** type dropdown + asset name + destination folder, defaulting to
  `Assets/Resources/Data/Cards/Composition/_PartEffects/` (the canonical family
  folder). Folder auto-created if missing; the new asset is selected and pinged.
- **Duplicate:** `AssetDatabase.CopyAsset` with `GenerateUniqueAssetPath`.
- **Delete:** runs the usage scan first; the confirm dialog reports how many
  `CompositionCardPayload.modifierEffects` lists reference the asset and warns
  that deletion leaves null entries in them.

### 18.5 Inline editing

The right panel hosts `UnityEditor.Editor.CreateEditor(asset)` — the asset's
default **or custom** inspector — so field coverage tracks the type definitions
with no per-type window code, and any `[CustomEditor]` written for a PartEffect
type (§18.9) is honoured identically here and in the standard Inspector.
`GetLabel()` is shown per row and in the header, try-wrapped so a malformed
asset cannot break the list.

### 18.6 Find Usages

On demand (button, never per-frame): scans every `CompositionCardPayload` for
reference-equality hits in `ModifierEffects`; results listed with Ping.

### 18.7 Boundary note

PartEffects are game-owned (`ALWTTT.Cards`). The window reads and writes only
ALWTTT assets. It does not author MidiGenPlay instruments — §14.9 stands.

### 18.8 Export JSON (AUTH-1b)

`EditorUtility.SaveFilePanel` → pretty-printed `JsonUtility.ToJson`. Exports the
**currently filtered** list (type filter + search), matching the Card Inventory
"current view" convention (§8.4); like that export it is informational and not
designed for re-import. Schema:

{ "partEffects": [ { "assetName", "type", "assetPath", "scope", "timing",
                     "label",
                     "fields": [ { "name", "value" }, ... ],
                     "usedBy": [ "<payload asset name>", ... ] } ] }

`fields` is the same depth-1 serialized dump the Inventory detailed print uses
(script field skipped, `scope`/`timing` lifted to top level, arrays print size
only). `usedBy` comes from one reverse-index pass over every
`CompositionCardPayload.modifierEffects`, so an export doubles as a
**card → PartEffect reverse index**. (Distinct from the card → style-bundle
reverse index still missing at §17.10; that gap is unchanged.)

### 18.9 Layout and per-type inspectors (AUTH-1b)

Two-panel layout with a draggable splitter (same pattern as `CardEditorWindow`);
list rows use expanding name/label columns with tooltips carrying the full asset
name and path, so long names are readable at any window width. The list header
shows `N / total` while a filter is active.

`InstrumentEffectEditor` (`[CustomEditor(typeof(InstrumentEffect))]`,
`Assets/Scripts/Cards/Editor/InstrumentEffectEditor.cs`) draws only the fields
the selected `mode` consumes — the `RandomFromList` pool no longer renders under
`SpecificMelodic` / `SpecificPercussion` / `InstrumentType` — plus validation
hints: unassigned instrument for the two Specific modes, empty pool (matching
the runtime warn-and-no-op, R2c / D-R2-7), and single-entry pool (equivalent to
`SpecificMelodic`, no variety). It falls back to the default inspector if any
field is renamed, rather than silently hiding data.

**D-AUTH1-4=A:** implemented as a custom inspector rather than window-local
field filtering, so the standard Inspector and the Effect Editor cannot diverge.
Presentation-only — hidden fields keep their serialized values and no runtime
behaviour changes. This is the only per-type editor in the family; every other
PartEffect type uses the default inspector.

---

## 19. Cross-window navigation (`CardAuthoringNav`) — AUTH-1, 2026-07-31

**File:** `Assets/Scripts/Cards/Editor/CardAuthoringNav.cs` (internal static utility)

A one-row toolbar strip drawn by each of the four card-tooling windows (Card
Editor, Effect Editor, Card Inventory, Deck Editor); the current tool's button
renders pressed and inert. **D-AUTH1-3=A:** a static utility extending the M1.1b
`OpenAndSelect` pattern, deliberately not a window — no lifecycle, and each
window stays self-contained.

Context-carrying cross-links delivered with it:
- Card Inventory rows → `CardEditorWindow.OpenAndSelect(card)` ("Edit" buttons,
  both the All-CardDefinitions rows and the shared entry-list rows).
- Card Editor composition payload → per-entry
  `PartEffectEditorWindow.OpenAndSelect(fx)` + a "New Effect…" shortcut (§4.11).
- `PartEffectEditorWindow.OpenAndSelect(PartEffect)` selects and pings the asset.

Navigation only: no cross-link mutates an asset.

---

## 20. Game Text Window (`GameTextWindow`) — TXT-1, 2026-09-05
*(extended by TUT-TXT-1 and TUT-TXT-1c, 2026-09-09 — §20.9, §20.10, and the amendment in §20.5)*

**Files:** `Assets/Scripts/Editor/Text/GameTextWindow.cs` · `TutorialTextTable.cs` · `GameTextCsv.cs`
**Namespace:** `ALWTTT.TextAuthoring` (see the namespace note in §13)
**Menu:** ALWTTT → Text → Game Text (priority 40)

### 20.1 What it does

A single window for player-facing text, organised as one tab per category and, inside a tab, a
table of *element × language*. It exists because tutorial copy was previously authored inside
`[ContextMenu]` seeders in C#: changing one comma meant editing code, and any manual edit of an
`.asset` was destroyed by the next re-seed.

Model (**D1=A**, locked at TXT-1 open): **the `.asset` files remain the single source of truth.**
The window is a lens plus a diff engine over them; the CSV is an interchange format for the
spreadsheet loop and is *never* a source. Nothing in this pipeline is read at runtime (**D-TXT-1**):
no network, no CSV in a build.

Editing goes through `SerializedObject` / `SerializedProperty` on the real assets, never through new
public setters on the SOs. This is deliberate: `revisitTitle` and `pages` are private serialized
fields, `SerializedObject` writes to the same place the Inspector does, and it supplies Undo and
dirty-marking for free. Adding setters would have widened the runtime surface of a class the game
reads live, and hand-rolled `SetDirty` would have left the window and the asset able to disagree
after an Undo.

### 20.2 Tab status (v1)

| Tab | State | Text fields | Languages | Why |
|---|---|---|---|---|
| Tutorial | **Full** — read, edit, create, CSV import/export | `TutorialDialogSO.revisitTitle`, `mechanicText`, `pages[]` | N, one per catalog `languageCode` | first category with per-language storage |
| Concepts | **Full** — read, edit, create, CSV import/export (TXT-2, 2026-09-10) | `ConceptGlossarySO` → `ConceptEntry.displayName`, `description` | N, one per glossary `languageCode` | **the only text tab that matters since TXT-3**: statuses and card keywords were moved here (§20.11) |
| Cards | **Full** — read, edit, CSV import/export (TXT-4, 2026-09-11) | `ConceptGlossarySO.cardNames` | N, one per glossary `languageCode` | card names moved into the glossary at TXT-4 (D-TXT4-4). `CardDefinition.displayName` is **not** what this tab edits; it is a developer label, shown beside the row as `devLabel` for identification only |
| Templates | **Full** — read, edit, CSV import/export (TXT-4, 2026-09-11) | `ConceptGlossarySO.templates` | N, one per glossary `languageCode` | the **102** ids (2026-09-16; this cell read **54** until then and was two batches stale — 73 at SONG-PANEL-1, 102 at TEXT-VIBE-1. The set is no longer hand-declared: see §20.12): the fragments `CardEffectDescriptionBuilder` composes from, plus the `ui_aud_*` audience-canvas lines and the `ui_track_*` song-panel lines that used to be C# literals. Coverage is computed against `GameTextTemplateIds.All`, not against the asset (§20.12) |
| Status Effects | **Inventory + coverage** (read + CSV export of the developer label) (TXT-3, 2026-09-10) | `StatusEffectSO.displayName` — **a developer label, not player text** | — | player name/description live in the Concepts glossaries under `StatusKey`; this tab shows which languages cover each key (§20.11) |
| Menus | **Declared unreachable** | — | — | `MainMenuController` holds no player-facing strings; button labels are `TMP_Text` components in the MainMenu scene/prefabs, which `AssetDatabase` type search cannot enumerate |

The remaining read-only tabs are declared, not simulated: each renders its real inventory and a note
stating why it is read-only. **TXT-3 (2026-09-10) removed Status Effects from that queue** by moving
its text into the Concepts glossaries rather than giving the tab an editor — the tab now shows a
developer label and a coverage report, and the CSV export column is renamed `devLabel` so nobody
mistakes it for translatable copy. **Cards stopped being gated at TXT-4 (2026-09-11), and O-TXT-3 is closed** (§20.8). The batch did
not reuse the TXT-3 move for descriptions, because there were no stored strings to relocate: it built
the fragment registry the builder composes from, and gave it its own tab. The window therefore now
edits **three id spaces inside one asset family** — concepts, card names and templates — each with
its own coverage rule, parity check and fingerprint. The `GlossarySectionTable` model behind the two
new tabs is one implementation rendered as two sections (§20.12), for the same reason `ComputeParity`
has one implementation and two surfaces (§20.4).

### 20.3 Language columns (D2=B)

`TutorialDialogCatalogSO` gained `[SerializeField] private string languageCode` plus a
`LanguageCode` accessor. **Authoring-only:** runtime language selection is still the inspector
assignment of one catalog to `TutorialController.catalog` (D-S5f-2=B, `Design_Tutorial_System_v0_3`
§5A.1); no runtime code reads the field, and the seeders do not touch it.

The window discovers every catalog asset, normalises the code (trim + lowercase), and builds one
column per distinct code, `en` first then alphabetical. A catalog with no code is shown with a
`NO LANGUAGE` badge and a one-click suggestion derived from the asset-name suffix
(`TutorialDialogCatalog_ES` → `es`). A second catalog claiming an already-taken code is flagged
`DUPLICATE (ignored)` rather than silently merged.

The alternative — inferring language from the directory (`Dialogs/` vs `Dialogs/ES/`) — was
rejected: it is a convention nothing enforces, it caps the column count at the directory layout,
and it would have hidden the multi-catalog tension noted in `Design_Tutorial_System_v0_3` §5A.1
instead of surfacing it.

### 20.4 Parity as data

`TutorialDialogCatalogSO` now exposes `CanonicalTriggerIds()`, a `ParityReport` type, and
`ComputeParity(catalog)`. The editor menu `ALWTTT/Tutorial/Validate catalog language parity`
is unchanged in behaviour and output — it is now a wrapper over `ComputeParity`, and the
`ReservedUnauthored` exemption moved from a local to a static field so both callers share it.

**One implementation, two surfaces.** The window renders the same report as a per-catalog badge
(`PARITY OK` / `missing N · extra N`) and per-row issue badges. Had the window computed parity
independently, the day one of the two is retuned and the other is not, the project would hold two
answers to "which dialog is missing".

Per-row issue flags: `MISSING <lang>` · `EXTRA id` (present in a catalog, absent from
`TutorialTriggerId`) · `EMPTY <lang>` · `PAGES>2 <lang>` (the D-S5f-5=B two-page authoring cap) ·
`NO TITLE <lang>` · `TOKENS differ` (the set of `{$token}` occurrences is not identical across
languages — a translation that dropped `{$loops_per_part}` is a runtime hole the copy alone would
not reveal) · **`NO MECHANIC <lang>`** and **`MECHANIC TOKENS differ`** (TUT-TXT-1, 2026-09-09) ·
**`TAGS differ`**, **`MECHANIC TAGS differ`**, **`TAG unknown: <id>`** and **`TAG unclosed <lang>`**
(TXT-2, 2026-09-10 — concept tags, §20.11).

**Concept tags are checked by the same rule as tokens, for the same reason.** The *set* of
`<link=id>` ids must be identical across languages; a translation that drops a tag leaves a word
that looks ordinary and opens nothing, which reading the copy would never reveal. `TAG unknown`
additionally checks the id against the glossary. **Changed at TXT-3:** `ConceptRegistryEditorIndex.IsKnown`
used to mean "present in any of three registries"; since the move it means "present in the glossary",
because a tag pointing at a `StatusKey` with no glossary entry no longer resolves to anything. Status
keys and keyword names are still indexed, but as the **coverage set** the glossary must contain
(§20.11), not as alternative text sources.

`NO MECHANIC` fires on **asymmetry only** — one language has plain mechanic text and the other does
not. An id empty in *every* language is legitimate while TUT-TXT-1b has not covered it, and flagging
those would have put 34 badges on the board and made the `Only issues` filter useless on the day it
was added.

### 20.5 Creating a missing dialog

A `MISSING` cell offers `Create <id> [lang]`: it creates `{dir}/{id}.asset` in that catalog's
dominant dialog directory, copies `priority` / `category` / `highlightKey` from a sibling language
(identical across languages by contract), authors an empty title and one empty page, and appends
the asset to the catalog's list. The seeders are not involved — they are not the repair path.

**Amendment (TUT-TXT-1c, 2026-09-09 — D-TT-6=C).** The seeders are no longer "the emergency seed"
*carrying the copy*: **D-TXT-3 is reverted**. They now seed **structure only** (trigger id, priority,
category, highlight key) and cannot write title, pages or `mechanicText` onto an asset that already
exists. Recovery of lost text is §20.9.

### 20.6 CSV format and round-trip contract

Long table, one row per text field:

```
id;field;en;es
tut_jam_welcome;revisitTitle;Welcome to the stage;Bienvenido al escenario
tut_jam_welcome;mechanicText;A gig is a sequence of songs...;Un concierto es una secuencia...
tut_jam_welcome;page_1;...;...
tut_first_sfx_stage;page_2;;Mantenla viva y habrá momentos más grandes.
```

- **Delimiter:** chosen on export (`,` `;` TAB — Spanish-locale Excel expects `;`), sniffed from
  the header line on import.
- **Encoding:** UTF-8 **with BOM** on write so Excel opens accents correctly; the BOM is stripped
  on read. Records terminate CRLF; CRLF *inside* a quoted cell is normalised to LF on read, because
  spreadsheets rewrite newlines and a page authored with LF must not register as changed after a
  sheet round-trip.
- **Quoting:** RFC-4180. Any cell may hold newlines, quotes and the delimiter when quoted; inner
  quotes are doubled. A quote that does not start its cell aborts the import with nothing applied.
- **Pages:** `page_1..page_N` must be contiguous. Trailing empty cells trim the page list (EN with
  one page beside ES with two is normal); an empty cell *between* two filled ones is rejected for
  that dialog rather than guessed. All-empty pages are rejected.
- **Empty title cell = no opinion**, never "clear the title". Clearing a title is only possible in
  the window. A blank cell in a shared sheet is almost always an accident. **The same rule governs
  `mechanicText`** (TUT-TXT-1): an empty mechanic cell never clears the field.
- **Field order per id** is `revisitTitle` → `mechanicText` → `page_1..page_N`. It is fixed so that
  two exports of the same content diff cleanly.
- **Partial files are legal:** ids or language columns absent from the CSV are left untouched. An
  *unknown* language column aborts the whole import.

**Round-trip contract:** import writes only the `(dialog, field)` pairs whose value differs.
Re-importing an unmodified export therefore touches zero assets and leaves `git status` clean. That
property is what makes the spreadsheet loop usable in a repo with more than one contributor; without
the diff, every import would dirty all 68 assets. `Fingerprint` (toolbar) prints a SHA-1 over every
`(id, lang, title, mechanic, pages)` in canonical order — **the mechanic field entered the hash at
TUT-TXT-1 (2026-09-09), so fingerprints printed before that date are not comparable with later ones**, and the import log prints the fingerprint before and
after so a clean round-trip is verifiable in the Console.

### 20.7 Known limitations

- **Menus** are not editable (§20.2). A scene-walking pass would be required.
- **`StatusEffectSO.displayName` auto-renames its asset file** to
  `StatusEffect_{DisplayName}_{EffectId}` from `OnValidate`. Any future *editable* status tab must
  decide explicitly whether editing a display name should move a file on disk.
- ~~Cards and status effects have exactly one language slot each; see O-TXT-3.~~ **No longer true
  since TXT-3 / TXT-4 and struck here at TEXT-5-DOC (2026-09-14).** Status text moved into the
  glossary at TXT-3 and card names and descriptions at TXT-4; all of it is per-language. The line
  survived two doc-passes inside a *Known limitations* list, which is the lesson worth keeping: a
  limitation list is the last place anyone re-reads when the limitation is lifted.
- Asset discovery re-runs per render frame (same pattern as §8.5), acceptable at these counts.

### 20.8 Open decision — O-TXT-3 (Unity Localization)

Whether to migrate to Unity Localization (String Tables, keys instead of text) or keep
project-owned catalogs is **deferred, not dismissed** (D3=B at TXT-1 open). The natural decision
point is the first category that needs a second language — cards or status effects — because that
is where the real choice appears: per-language fields on each SO, side tables, or String Tables.
Deciding before that case exists would be designing without it. Presence of `com.unity.localization`
in `Packages/manifest.json` is unverified.

**TXT-2 supplied that case and the decision was still not taken (2026-09-10).** Concept tooltips
needed definitions in EN and ES, so `ConceptGlossarySO` was built as a **second** per-language
category on the project-owned pattern (D-TAG-2b=(i)) rather than as a migration. The cost is
recorded, not hidden: a future move to Unity Localization now converts two categories instead of
one. TXT-2 also surfaced **F-TXT-2-1** — a fifth text population, hardcoded Spanish literals in
`AudienceCharacterCanvas`, reachable by no tool and counted by no parity check — which no per-SO
scheme addresses and which O-TXT-3 must now weigh. Structural home for all of this:
`systems/SSoT_Game_Text.md` §1, §7.

**O-TXT-3 CLOSED 2026-09-11 by TXT-4 — project-owned pattern (D-TXT4-2).** The decision was deferred
three times because each batch arrived with a partial case. TXT-4 had the complete one: card names,
generated descriptions and the hardcoded literals at once, which is every population a per-SO scheme
fails to reach. The answer was to stay on the project-owned pattern and finish consolidating onto it,
so that all solved populations share one asset shape, one CSV codec and one fingerprint
discipline. **Presence of `com.unity.localization` in `Packages/manifest.json` was verified absent**,
which closed the last unexamined branch — there was no partially-adopted package to inherit.

**The cost is stated, not hidden.** A migration to Unity Localization now converts **three lists in
one asset family** rather than six unrelated schemes (five at TXT-4, six since TEXT-5 folded audience
ability and intention text into the same registry); the conversion got cheaper per category and
larger in absolute terms. **New review trigger:** a third language, or a real external translator.
Those are the conditions under which String Tables buy something this pipeline does not have — a
translator-facing UI and a translation memory. A second language does not, which is the thing three
deferrals kept re-learning.

### 20.9 Plain mechanic text (`mechanicText`) — TUT-TXT-1, 2026-09-09

`TutorialDialogSO` carries a third authored string beside `revisitTitle` and `pages[]`:
`mechanicText`, a **plain** description of the beat's mechanic — what triggers it, what it does,
what limits it — with no character voice. It exists for playtesting: a reader who needs the rule,
not the manager's opinion of the reader.

**Storage (D-TT-1=A).** One field on the dialog asset, therefore one per language catalog, exactly
like the other two. The alternative the request literally asked for — `mechanicTextEn` /
`mechanicTextEs` on the same SO — was rejected because it puts language *inside* the SO and breaks
D2=B (§20.3), which is the decision that lets this window build N language columns instead of two.

**Authoring (D-TT-4=A).** Editable in the Tutorial tab (field label `M`, under the pages) and in the
CSV as `field = mechanicText`. Written through the same `SerializedObject` as the rest — no new
public setter on a class the game reads live. The window's search matches it; parity does not
change, because parity keys on ids, not text.

**Runtime.** `TutorialController.showMechanicText` (Inspector toggle) makes the tutorial overlay
show this text instead of the authored pages. Editor tooling does not own that behaviour; see
`planning/active/Design_Tutorial_System_v0_3.md` §5A.5.

### 20.10 Recovery path (TUT-TXT-1c, D-TT-6=C)

Player-facing tutorial copy lives **only** in the `.asset` files (D1=A). Recovery therefore has two
halves:

1. **Structure** — the catalog's `Author/Seed structure EN|ES` menus recreate a missing dialog asset
   and align id / priority / category / highlight key. They never write text onto an existing asset.
2. **Text** — importing the committed CSV export, which lives in `Assets/Resources/Data/Tutorial/`
   (**D-TT-7=A**). Export under a fixed filename, without the timestamp, so `git diff` between
   versions is readable.

Validated end to end by **ST-TT-13**: delete a dialog asset, re-seed structure, import the CSV, and
the dialog returns complete — title, pages and mechanic text.

**Why the copy left the C# seeders.** While the same text lived in the seeders *and* in the assets,
the two diverged in both directions without anything noticing: TUT-R3's em-dash removal reached the
seeders and never reached the assets (F-TT-3), and `tut_first_reward_choice`'s asset stayed on
pre-S5h copy while the seeder carried the newer one (F-TT-4). Parity could not see either, because
it compares id sets. Both were repaired by CSV import in TUT-TXT-1c, *before* the literals were
deleted — rescuing first and deleting second was the ordering constraint of that batch.

**Accepted cost of D-TT-7=A.** A CSV under `Resources/` is imported as a `TextAsset` and ships in
every build. Nothing reads it (**D-TXT-1** intact); the alternative — `Documentation~/`, excluded
from the build by Unity's tilde convention — was available and not taken, in exchange for the file
sitting next to the assets it describes. Note also that `Repo_Tree_Index.md` does not index `.csv`,
so this file is invisible to the path index; `PK_Manifest.md` records it instead.

### 20.11 Concepts tab and the concept glossary (TXT-2, 2026-09-10)

**File:** `Assets/Scripts/Editor/Text/ConceptGlossaryTextTable.cs` (model) rendered by
`GameTextWindow.DrawConcepts()`. Structural authority for the tag language, the resolution order and
the failure modes is `systems/SSoT_Game_Text.md`; this section documents the window only.

**What it edits.** `ConceptGlossarySO` assets, one per language (`languageCode`, authoring-only —
runtime never reads it, exactly as with tutorial catalogs, D2=B). Rows are the union of
`ConceptEntry.id` across glossaries, one column per language, two fields per row (`displayName`,
`description`). Writes go through `SerializedObject` — no new public setters on the SO (TXT-1
invariant).

**What it edits since TXT-3 (2026-09-10).** Everything. Status text and card-keyword text were moved
into these same assets (`SSoT_Game_Text.md` §1), so the tab went from "the concepts nobody else owns"
to the single authoring surface for all concept wording: 36 ids × 2 languages.

**Badges.** `MISSING <lang>` · `NO NAME <lang>` · `NO DESCRIPTION <lang>` · `ID invalid` (ids are
`[a-z0-9_]`) · `TAG unclosed <lang>`.

**`DUPLICATE: status owns it` / `DUPLICATE: keyword owns it` were REMOVED at TXT-3, and the rule they
enforced was inverted.** Under TXT-2 a glossary id that a status key or keyword name also claimed was
an error, and the fix was deleting the glossary entry. Since the move that overlap is **mandatory**,
and the error is the **gap**. The window therefore reports coverage instead:

- a `COVERAGE` block above the table listing every `StatusKey` and every `SpecialKeywords` name that
  lacks a complete entry (name *and* description) in at least one language, one line per id
  (`status 'hyped' — missing: es`), from `ConceptGlossaryTextTable.MissingCoverage()`;
- a `NO GLOSSARY <lang>` badge per asset on the Status Effects tab (§20.2).

The gap is reported as a block and not as a row badge for a mechanical reason worth stating: **a
missing id has no row to badge.** A per-row check would have been invisible exactly when it mattered.

**Create.** `+ concept (all languages)` appends the id to every glossary at once, so parity starts
green. Import creates a missing id rather than skipping the row — a glossary entry is a list
element, not an asset file, so creation is cheap and side-effect-free (this is the one behavioural
difference from the Tutorial import contract, §20.6).

**CSV.** Same codec, same contract: `id, field, <lang…>` with `field ∈ {displayName, description}`,
empty cell = "no opinion", diff-only writes, unknown language column aborts the whole import,
fingerprint before/after printed so a clean round-trip is provable.

**Known limitation (TXT-2).** The tab creates and edits but does **not delete**. Removing an entry
means selecting the `.asset` and using the Inspector list's `−`. Left as-is because the only
expected trigger — a `DUPLICATE` badge — should occur approximately never.

**Ability coverage (TEXT-5, 2026-09-11).** The Concepts tab now reports a **third** coverage set
beside status keys and keyword names: the `abilityId` of every ability authored on every
`AudienceCharacterData`. It is the only coverage set in the window that is **enumerated from assets**
rather than read from code (`Assets/Scripts/Editor/Text/AudienceAbilityTextIndex.cs`), because ability
ids exist only as authored strings — there is no enum and no catalogue to walk. An ability with an
empty `abilityId` cannot be keyed, so it is reported under the sentinel `EMPTY:<asset>[i]`; an id
shared by two abilities is reported as `SHARED`, **not** as `DUPLICATE`, because sharing is correct
content (D-T5-5=A) and a warning that fires on correct content is a warning people stop reading.
Structural authority: `systems/SSoT_Game_Text.md` §5 and §6.

**Rebuild order.** `GameTextWindow.Rebuild()` builds the Concepts table *before* the Tutorial table,
because `ConceptRegistryEditorIndex` feeds the Tutorial tab's `TAG unknown` check. Reversing the
order silently disables that badge.

### 20.12 Cards and Templates tabs, and the shared section model (TXT-4, 2026-09-11)

**Files:** `Assets/Scripts/Editor/Text/GlossarySectionTable.cs` (model) ·
`Assets/Scripts/Editor/Text/GameTextRichText.cs` (rich-text validation) ·
`Assets/Scripts/Editor/Text/CardTextDumpMenu.cs` (regression oracle), all rendered by
`GameTextWindow`. Structural authority for the id spaces, the resolution path and the failure modes
is `systems/SSoT_Game_Text.md`; this section documents the window only.

**One model, two sections.** `GlossarySectionTable` renders both the Cards list and the Templates
list. They differ in their **coverage set** and in nothing else: Cards must cover every
`CardDefinition` in the catalogue, Templates must cover every id in `GameTextTemplateIds.All`. Two
independent tables would have been the obvious route and would have produced two answers to "is this
row missing a language" within a month — the same argument that gave `ComputeParity` one
implementation and two surfaces (§20.4).

**Coverage.** Cards: a `CardDefinition` with no `cardNames` entry is reported in a block above the
table, not as a row badge, because a missing id has no row to badge (§20.11). Templates: same
mechanism against `All`. **A template present in the asset but absent from `All` is invisible to
coverage** — it can be authored, imported, fingerprinted and shipped while the tab reports green.
Registering the id is therefore part of adding a template, not a follow-up.

**CSV shape of the Templates tab, confirmed by export 2026-09-16 (TEXT-VIBE-1).** `id,field,en,es`
with a constant `field = text`, i.e. the **same four-column codec as Concepts** (§20.11) and the
tutorial (§20.6), not a three-column `id,en,es`. It had never been written down, and the batch that
needed it had to export first and read the header to find out. The rest of the §20.6 contract holds
verbatim: delimiter sniffed from the header line, UTF-8 **with BOM** on write and stripped on read,
RFC-4180 quoting, empty cell = «no opinion», partial files legal, an unknown language column aborts
the whole import with nothing applied. Import **creates** a missing id rather than skipping the row,
as Concepts does. Verified round-trip: re-importing an unmodified file touches zero assets.

**The coverage check is asymmetric, and the asymmetry decides how id sets must be imported
(F-TV-5, 2026-09-16).** A missing id is reported in the `COVERAGE` block; **an id in the asset that
`All` does not declare is invisible** — the paragraph above already said so, and TEXT-VIBE-1 is the
first time it cost something. When the id list is transcribed by a person instead of enumerated, the
two failures arrive **together**: the invented id displaces the real one, the real one is reported
missing, and the invented one sits in the asset reporting nothing. The window did signal it — the
footer banner gains its `Orphans …` clause when one exists — but the `COVERAGE` block did not, and
the block is what people read. **Rule:** import a derived id family from the tab's own coverage
output, never from a written list, and check both directions afterwards. **Deleting the orphan needs
the Inspector**: this tab creates and edits but does not delete, in *both* glossaries.

**Since TEXT-VIBE-1 the Templates coverage set is partly enumerated, not declared.**
`GameTextTemplateIds.All` is `Fixed` plus one id per value of `TimeSignature` and `TempoRange`
(`systems/SSoT_Game_Text.md` §5). Consequence for this window: a package update that adds a meter
turns this tab **red on its own**, with no code edit — the first coverage set here that can grow
without a person editing a file, and the reason the ability-id enumerator (§20.13) is no longer the
only non-declared set.

**New badges (TXT-4).** `SPRITE unknown` (name absent from the atlas) · `SPRITE index`
(`<sprite=N>` — forbidden, the atlas renumbers on reimport) · `SPRITES differ` (the sprite set is not
identical across languages) · `PLACEHOLDERS differ` (the positional placeholder set is not identical
across languages) · `TAG unsupported` (a rich-text tag outside the declared subset).
`GameTextRichText` is the single parser behind all five and all three tables call it, so a rule added
there applies to concepts, card names and templates at once.

**The import log declares its language columns (F-TXT4-4).** Before TXT-4 a CSV carrying one language
imported with a full success log, and nothing said the other language had not been touched; it
happened on 2026-09-11 and looked like a clean import. The log now states which languages the file
carries **and** which project languages it leaves uncovered. The general rule worth keeping: a
success message that does not say what it covered is indistinguishable from a success message that
covered half.

**`ALWTTT ▸ Text ▸ Dump Card Text (EN/ES)` is a regression oracle, not a utility.** It writes the
fully rendered card text for every card in both languages. Its value is the **diff between dumps**,
which is what let TXT-4 prove the English build was unchanged across a total rewrite of how card text
is produced: `golden A → B` = 60 hunks, all of them `name:` lines, with `name:` equal to `devLabel:`
in all 60 — i.e. the only change was a field that renders identically; `golden B → C` = 2 lines, both
the declared D-TXT4-8 deviation. Any batch touching templates, the builder or card names regenerates
and diffs before closing.

**Known limitation (inherited from §20.11).** These tabs create and edit but do **not** delete.

**The export is not a reconciliation tool (CARD-FACE-2).** The Templates export writes the rows the
asset **has**, not the ids of `All`; a new derived id with no text yet appears **only** in the tab's
`COVERAGE` panel. Reconcile derived families from the panel (`systems/SSoT_Game_Text.md` §8 check 6).

### 20.13 Ability id seeder (`ALWTTT ▸ Text ▸ Seed Ability Ids`) — TEXT-5, 2026-09-11

**File:** `Assets/Scripts/Editor/Text/AudienceAbilityTextIndex.cs`. Structural authority for the id
space and its coverage rule is `systems/SSoT_Game_Text.md` §5; this section documents the menu item.

**What it does.** Walks every `AudienceCharacterData`, and for each authored ability with an empty
`abilityId` writes one derived from the ability's developer label (`ab_` + slug). It reports how many
ids it wrote, the census of ids found, and any `SHARED` id. That console census is the **only** place
the concrete id set exists in readable form: no SSoT lists the ids, by design (§20.11 and
`SSoT_Game_Text.md` §5).

**Idempotent by contract.** A second run reports `0 id(s) written`. That property is what makes the
tool safe to re-run after adding a character, and it is the check to perform after any edit to this
file: a seeder that rewrote ids on every run would silently orphan every glossary entry it had
already keyed, because the id **is** the key.

**Why seeding and not authoring by hand.** The alternative was typing an id into the wizard for every
ability. Seven abilities make that look cheap; the cost appears on the eighth, authored by someone who
does not know the `ab_` convention, and surfaces as a raw id in a tooltip weeks later. The sentinel
plus the coverage block (§20.11) catch that case in the editor, but the seeder is what stops it
happening.

### 20.14 Game symbols — atlas tooling and regeneration procedure (CARD-FACE-1/2, 2026-09-18/21)

**Files:** `Assets/Scripts/Editor/GameSymbolsDumpMenu.cs`, `SymbolMetricsTuner.cs`,
`GameSymbolsCoverageMenu.cs`, `GameSymbolsSyncMenu.cs` (CARD-FACE-3), `GameSymbolsTableMenu.cs`
(documented 2026-09-25, F-CF3DOC-1). Structural authority for the
symbol vocabulary — prefixes, the
symbol-or-text rule, the atlas authority and path, the metrics — is `systems/SSoT_Game_Text.md` §2.1;
this section owns the menus and the procedure.

**Menus.**
- **`Dump sprite names (GameSymbols)`** prints the names the producers may emit. It reads the same
  expected set as the coverage check (`ExpectedSpriteNames`: `GameSymbols.AllSpriteNames` plus the
  `st_*` names enumerated from the status catalogues). **It is the only source for slice names**:
  names are copied from its output, never typed (F-TV-5).
- **`Tune symbol metrics`** applies the uniform metrics (`Scale 1.6 · BY 89.6 · BX 0 · Advance 128`)
  and offers **«Fix horizontal»**, which corrects the `BX = −width/2` every Center-pivot regeneration
  produces (F-CF-4).
- **`Check symbol coverage`** (CARD-FACE-2) checks sprites **in both directions** — every expected
  name exists in the atlas character table; every table entry is expected or declared orphan — and
  that every glyph concept (`GameSymbols.AllConceptIds`) has glossary text. It is `SSoT_Game_Text.md`
  §8 check 7. Before it existed the glyph concepts were watched by nothing: a misspelt `role_*` showed
  a raw id on hover while `GameTextWindow` stayed green.
- **`Sync sprite names from texture`** (CARD-FACE-3) copies each slice **name** from the source
  texture into the TMP character table, in one direction only, and then runs `Check symbol coverage`
  so the sync is judged by step 5's verdict and not by its own log. It exists because step 3 below is
  a one-way door: TMP fixes an entry's name when it **creates** it. Mechanism: a `TMP_SpriteCharacter`
  reaches its `TMP_SpriteGlyph` by `glyphIndex`, and the glyph keeps an optional reference to the
  `Sprite` it was built from; a character whose glyph has **no** sprite reference is counted and left
  untouched, never guessed by position. The name setter does not recompute the lookup hashcode, so the
  menu calls `UpdateLookupTables()`. Every rename is logged `old -> new`, and a new name no producer
  emits is tagged `UNEXPECTED` — a typo in a slice is propagated knowingly and then turns the coverage
  check red, which is preferable to a «smart» sync that hides the authoring error. Undo-able.
  Validated 2026-09-22: idempotent on a healthy atlas (0 renamed / 51 unchanged / 0 without sprite),
  and it restores a hand-broken name (ST-CF3-9, ST-CF3-10).
- **`Export symbol table (HTML)`** (`ALWTTT/Game Text/Export symbol table (HTML)`, namespace
  `ALWTTT.TextAuthoring` per the §13 note) writes a **read-only contact sheet** of the atlas: one row
  per slice with its icon, its family (from the `GameSymbols` prefixes, never retyped) and the
  **Spanish player-facing name** of the concept it stands for. It is **not** a coverage check —
  `Check symbol coverage` is. It reads the slices of the **source texture** (the atlas authority,
  D-CF-9=A′) and the pixels from the PNG file, so importer Read/Write and Max Size do not matter.
  Sprite id → concept id is derived from the same enum values `GameSymbols` uses (F-TV-5); the two
  exceptions follow `SSoT_Game_Text`: `st_` → the `StatusKey`, `kw_` → the enum name lowercased (§5).
  The glossary is chosen by `languageCode`, never by path (TXT-1 D2=B), and read through the declared
  seat `GameText.SetEditorFallback` (`SSoT_Game_Text` §3). A glyph with no concept, or a concept with
  no entry, prints its sprite id in grey (§3 miss policy); `mod_dir_up` / `mod_dir_down` have no
  concept id and are **always** grey, by design of `GameSymbols`. Source pure ASCII (verified).
  **Origin not recorded:** the header cites `SYM-TABLE-1`, a label no package, runbook or changelog
  entry contains; the file surfaced in the 2026-09-25 tree index (F-CF3DOC-1). **Not observed** in any
  session: behaviour above is read from code, not from a run.
  **Known gaps (code truth, not fixed):**
  - **Play mode silently changes the language.** `GameText.Glossary` returns the `TooltipManager`'s
    glossary **before** the editor fallback, so with a manager in the scene the fallback is ignored
    and names come out in the running language — Spanish only if the game is running in Spanish. Run
    it in Edit mode.
  - **It clears the fallback instead of restoring it.** The `finally` block calls
    `SetEditorFallback(null)`; an editor tool that had set its own fallback loses it until it sets it
    again. Which tools set it was not checked (their files are not in the PK), so the impact is
    **inferred, not observed**.
  - **Menu root.** It files under `ALWTTT/Game Text/`, while `GameTextWindow` lives under
    `ALWTTT → Text`. The other symbol menus' paths are not recorded in this section, so which root is
    the odd one is **unverified**.
  - The save dialog opens in `Docs/`. The HTML is a derived artefact, not documentation;
    `Repo_Tree_Index.md` does not index `.html`, so a copy left there is invisible to the indexes.
- `SymbolMetricsTuner` and `Check symbol coverage` **locate the atlas by search** (`LoadSpriteAsset`)
  and warn if more than one exists (D-CF-24=C), because the path recorded at CARD-FACE-1 was wrong
  (F-CF2-5).

**Regeneration procedure (the order is the contract; both hazards show their symptom far from the
cause).**
1. **Compose the sheet outside Unity, by script,** keeping the existing cells **byte-identical** — a
   new glyph must not move or re-rasterise an old one. Grid 128. The colour strip is merged into the
   sheet, not kept as a fallback atlas (D-CF-23=A).
2. **Slice in the Sprite Editor** (grid 128, **Keep Empty Rects OFF**). Slicing is manual on purpose:
   the contract is the **name**, not the slicer.
3. **Name EVERY slice before the first `Update Sprite Asset`,** copying from the dump. TMP's character
   table fixes an entry's name when it is created and later Updates do not rewrite it (F-CF2-2: an
   entry born `game_symbols_50` had to be renamed `st_spotlight` by hand). Since the 2026-09-18
   rename, `Update Sprite Asset` keeps existing names — verified. **If the naming is missed, do not
   edit the table by hand: run `Sync sprite names from texture`** (CARD-FACE-3), which is the same
   repair with the lookup rebuilt for you and a log of what it changed. The rule stays as written:
   the sync is a recovery path, not a licence to slice unnamed.
4. **`Update Sprite Asset`**, then **«Fix horizontal» after EVERY Update**, including for old glyphs.
5. **`Check symbol coverage` → OK**, then a visual pass on a card face and a hover header.

*(The `Sync sprite names from texture` menu proposed here was implemented at CARD-FACE-3, 2026-09-22;
see the menu list above and step 3.)*

---

## 21. Audience Member Wizard (`AudienceMemberWizard`) — AMW-1 / AMW-1b, 2026-09-05

**File:** `Assets/Scripts/Characters/Editor/AudienceMemberWizard.cs`
**Namespace:** `ALWTTT.Characters.Editor` (see the namespace note in §13)
**Menu:** ALWTTT → Characters → Audience Member Wizard

### 21.1 What it does

One window for the `AudienceCharacterData` family — the game's enemies. It exists because
archetypes were authored one at a time in the Inspector with no collective view: no way to compare
`maxVibe` across archetypes, to see who has taste configured and who is neutral, or to notice that
an enemy has no abilities until `GetAbility()` emits a `LogError` mid-gig.

Ordering note: the window was built *before* the gigs 2–3 enemy content it serves (GIG23-A),
deliberately. Authoring five new archetypes blind in the Inspector is the cost the tool removes.

Left panel: inventory with derived columns and filters. Right panel: full editing of the selected
asset. Row interaction: single click selects, double click pings the asset in the Project window.

**Editor-only.** No runtime type was modified; `AudienceCharacterData.cs` is untouched (D-AMW-0).
The window is not part of `CardAuthoringNav` (D-AMW-4=A): that strip is card-scoped by §19, and an
enemy is not a card. A project-wide authoring strip would be its own decision.

### 21.2 Layout — a rect-based column grid, not `EditorGUILayout` rows

Two panels with a draggable splitter (same pattern as §18.9 / `CardEditorWindow`).

The inventory list does **not** use one `HorizontalScope` per row. It did in the first
implementation and the columns did not line up: IMGUI distributes leftover horizontal space *per
scope*, starting from each control's content-derived minimum, so a row with a long taste summary
and a row reading `neutral` resolved different widths for the same expandable column, and every
fixed column after them started at a different x. Five rows computed five independent layouts.

Each row now takes one full-width rect (`GUILayoutUtility.GetRect`) and a single `BuildCols`
helper turns that rect into nine sub-rects — seven fixed-width numeric/flag columns, the remainder
split 45/55 between Name and Taste. The header uses the same helper on the same width, so
alignment is structural rather than emergent. **Do not "simplify" this back to layout rows.**

Readability conventions that follow from owning the rect: numeric columns right-align, flag and
pattern columns centre, absent values render as a muted `·` and present ones as `✓`, `random`
renders muted because it is the default behaviour while `cyclic` does not, and rows alternate a
3%-white wash with the selected row washed blue.

### 21.3 Editing path — `SerializedObject`, never new setters

All editing goes through `SerializedObject` / `SerializedProperty` on the real asset (D-AMW-EDIT),
the same channel the Inspector uses: it writes the serialized stream, records Undo and marks dirty.
Adding setters "for the editor" would have widened the runtime surface of a class the gig reads
live. Same reasoning as TXT-1 §20.1.

The derived inventory columns are read the same way, per asset, on refresh — not through the
public getters. This matters for one column: `followAbilityPattern` has **no** accessor on the
runtime type, and adding one would have been a runtime change. Reading the serialized stream keeps
D-AMW-0 intact. If a field is ever renamed, the window shows a red banner naming the missing field
instead of silently reporting zeros.

### 21.4 Ability editor

`AudienceAbilityData` is an inline `[Serializable]` class, not an asset, so its instances live
inside the enemy's `.asset` and the window edits them directly. Explicit add / duplicate / move /
delete buttons per ability, plus per-field editing including `actionList` and the `animation` block.
This is the highest-friction part of the Inspector and the main reason the window exists.

Two mechanics worth preserving:

- **Structural changes abort the frame.** Mutating `arraySize` or moving an element during `OnGUI`
  changes the control tree that IMGUI already cached for that pass. The window commits the change
  (`ApplyModifiedProperties`, so Undo and dirty are recorded), refreshes derived rows, then calls
  `GUIUtility.ExitGUI()`. Omitting the abort appears to work and corrupts hit-testing
  intermittently.
- **A grown element is a copy.** `arraySize++` on a list of serializable classes appends a copy of
  the previous element, so "+ Add" explicitly resets the new entry to the type's defaults
  (`animationDuration = -1`, `disableBeatAnimator = true`, empty `actionList`). Without the reset a
  new ability silently inherits the previous one's animator trigger.

### 21.5 Taste block and prose reading

The four axes are edited in one compact block, followed by a plain-language restatement of the
authored fields ("Prefers tempo above 1×. Rewards arrangements with ≥3 active roles.") plus a count
of enabled axis *sides*.

**The window never simulates a reaction** (D-AMW-SIM). It restates fields; it does not compute an
impression for any loop. A previewer would be a second implementation of
`AudienceCharacterBase.ResolveLoopEffect`, and the runtime algorithm (+1/−1 per enabled axis, sum
clamped to [−2, +2]) stays owned by `SSoT_Audience_and_Reactions.md` §6. This is the same
divergence TXT-1 avoided by factoring `ComputeParity` — here the equivalent move would be to
factor the algorithm out of the runtime component, and that is a runtime change nobody has asked
for.

Enum values are rendered through `SerializedProperty.enumDisplayNames`, so the window never names
or enumerates MidiGenPlay's `TimeSignature` / `Tonality` types itself. Boundary intact.

### 21.6 Validation badges

Non-blocking, shown as chips on the row and listed with an explanation in the right-hand panel.

| Badge | Condition | Meaning |
|---|---|---|
| `NO ABILITIES` | `abilityList` empty | `GetAbility()` will `LogError` at runtime |
| `NO PREFAB` | `characterPrefab` null | nothing to spawn the member from |
| `MAXVIBE ≤ 0` | `maxVibe <= 0` | the Vibe pool starts depleted (§7 of `SSoT_Gig_Encounter`) |
| `PATTERN WITH 1 ABILITY` | `followAbilityPattern` and exactly one ability | cyclic over one entry is indistinguishable from random |
| `DUPLICATE NAME` | two assets share `characterName` | ambiguous in every list that shows names |
| `NEUTRAL TASTE` | every axis disabled | informative, not an error |

**D6=A — `NEUTRAL TASTE` is suppressed on inventory rows** and appears only in the panel. This is a
declared deviation from the AMW-1 requirements (§3.7 asked for every badge on both surfaces): the
Taste column already reads `neutral` in muted grey, so the chip repeated the same fact and cost the
row an extra line. Restoring it is a one-line change in `VisibleBadges`.

**Open — D5: duplicate `characterId` is not detected.** The duplicate check is on `characterName`
only, so creating from a template produces two assets sharing an id (observed: `Test Enemy` and
`Kid` both carry `"kid"`). A `DUPLICATE ID` chip was proposed and deliberately **not** built: it
would be trivial, but the pairing question — whether the window should also *derive* an id on
create — needs someone to verify who reads `characterId` first. Nothing in the governed docs does.

### 21.7 Usages column

The column counts how many `GigEncounterSO` / `GigSetupRosterSO` assets reference each member, with
Ping per referencing asset in the panel.

It is computed with `AssetDatabase.GetDependencies(path, recursive: false)` over every encounter and
roster asset, matching returned paths against the audience assets — **not** by walking
`audienceMemberList` / `AvailableAudienceCharacters` by name. The window therefore does not couple
itself to two types it does not own and does not break when their fields are renamed. The cost is
negligible at the current corpus, so unlike §18.6's on-demand button this is a **cached column,
rebuilt on Refresh / project change** — a declared deviation from that precedent, justified by
corpus size and by the fact that "is this enemy used anywhere?" is a scanning question during
encounter design, not a per-asset query.

The list header prints `usage sources: N`; `N == 0` raises a warning, which is the only way a
future rename of the encounter/roster classes would surface.

**Known limit:** the column counts referencing *assets*, not multiplicity. An encounter listing
`[A, A, B]` counts A once, matching the picker's own multiset-blindness (`SSoT_Gig_Encounter` §7.5).

### 21.8 Create, duplicate, delete

Create takes a name, a target folder (default `Assets/Resources/Data/Characters/Audience/`) and an
optional existing member as template; the asset is created, selected and pinged. When a template is
used, `characterName` is set to the new file name — otherwise the copy would open already flagged
`DUPLICATE NAME`. `characterId` is left untouched (see the D5 note in §21.6).

Delete confirms with the reference count from §21.7 in the dialog.

### 21.9 Export JSON

`EditorUtility.SaveFilePanel` → pretty-printed `JsonUtility.ToJson` over the **currently filtered**
list, matching the Card Inventory "current view" convention (§8.4); like that export it is
informational and **not designed for re-import**. Per member: asset name and path, `characterId`,
`characterName`, `maxVibe`, `isTall`, `followAbilityPattern`, prefab/SFX presence, taste summary,
an ability list (name, intention asset name, action count, duration, animator trigger, SFX
presence), badges, and the names of referencing encounter/roster assets.

### 21.10 Boundary and scope limits

- Writes only `AudienceCharacterData` `.asset` files. It does not touch prefabs, animator
  controllers or scenes.
- `AudienceIntentionData`, `StatusEffectSO` (inside each `CharacterActionData`) and
  `CharacterSfxProfileSO` are **referenced and pinged, never created or authored**. Each deserves
  its own authoring decision.
- `CharacterActionData` is an inline `[Serializable]` class (verified 2026-09-05), so it is edited
  as part of the enemy asset — the "do not author foreign types" rule applies to the SO types
  above, not to inline data.
- `isTall` carries a pre-existing `// TODO Generalize` on the runtime type. Not resolved here.

---

## 22. Gig Encounter Wizard (`GigEncounterWizard`) — GEW-1, 2026-09-06

**File:** `Assets/Scripts/Encounters/Editor/GigEncounterWizard.cs`
**Namespace:** `ALWTTT.Encounters.Editor` (see the namespace note in §13)
**Menu:** ALWTTT → Encounters → Gig Encounter Wizard

### 22.1 What it does

One window for the `GigEncounterSO` family — the container that decides which enemies appear, how
many songs the gig lasts, and what a win or a loss pays. It exists for the same reason as §21 one
level up: encounters were authored one asset at a time in the Inspector, with no way to compare
audience composition, size or payout across them. The §21 "Uses" column showed the problem from the
other side — you could see *that* `Kid` appears in four encounters, but not compare the four without
opening each.

Left panel: inventory with derived columns and filters. Right panel: full editing of the selected
asset, an audience editor, a validation block, and a prose restatement of the composition. Row
interaction: single click selects, double click pings.

Ordering note: built *before* the gigs 2–3 encounter content it serves (GIG23-A), deliberately —
same argument as §21.

**Editor-only.** No runtime type was modified (D-GEW-0). `GigSetupRosterSO` and `DemoLaunchConfigSO`
are read for validation and pinged, never edited (D-GEW-2=A) — one authoring surface per type. It is
its own window rather than a tab of §21 (D-GEW-3=A): §19 already recorded what happens when a
domain-scoped surface absorbs a neighbouring domain. The two windows are joined by their
`OpenAndSelect` entry points instead.

### 22.2 Layout — the same rect-based column grid as §21.2

Two panels with a draggable splitter. The inventory and the audience list are both drawn as **one
rect per row** (`GUILayoutUtility.GetRect`) subdivided by a `BuildCols(rect)` helper shared by the
header and every row — never one `EditorGUILayout.HorizontalScope` per row, for the reason §21.2
records. Header sits outside the scroll with a 1 px rule; numbers are right-aligned, flags and short
labels centred, text left; absent values are a dimmed `·` and present ones a `✓`; zebra striping on
alternate rows.

The eleven-rule list this window was built against lives in the (now archived) requirements note;
its content is restated here and in §21.2 — the rules are the authority, not the note.

**Fixed-width arithmetic.** The window's minimum width is derived from the panels: the inventory's
fixed columns plus padding plus the flexible column's minimum must fit inside the left panel
minimum, and the same for the audience row inside the right panel, or the grid eats its own text.

### 22.3 Editing

All fields through `SerializedObject`/`SerializedProperty` (D-GEW-EDIT), never through new setters —
same reason as §21.3 and §20, with one extra: the encounter asset is read by `GigLauncher`, by the
picker and by the demo auto-launch. Every derived column is likewise read from the serialized stream
rather than the public getters, so a renamed field produces a red banner naming the field instead of
a column of silent zeros.

Audience list: add / duplicate / move / remove. Structural changes follow the §21.4 pattern —
`ApplyModifiedProperties()` → rebuild derived data → `GUIUtility.ExitGUI()`, because mutating
`arraySize` mid-`OnGUI` invalidates the control tree IMGUI has already cached and the failure is
otherwise intermittent. `+ Add entry` explicitly nulls the new element, because `arraySize++` copies
the previous one — here that would silently duplicate an archetype.

Asset creation, duplication and deletion are not undoable (`AssetDatabase`); field and list edits
are. Delete is **refused** while the roster or the demo config references the asset, since the window
does not edit those SOs and would otherwise leave a dangling reference.

### 22.4 Derived columns

`Name` · `Venue` · `Songs` · `Size` · `Arch` · `Vibe` · `Roster` · `Demo` · `!`.

`Size` counts entries, `Arch` counts distinct archetypes: size ≠ variety, and `[Kid, Kid, Kid]` is
3 / 1. `Vibe` sums `maxVibe` over the baked audience, duplicates included. `Roster` and `Demo` are
two **explicit flags**, not a generic usage count (D-GEW-7=A): only two types reference encounters
today — `GigSetupRosterSO.AvailableEncounters` and `DemoLaunchConfigSO.encounter` — and they mean
different things to a designer ("selectable in the picker" vs "this is the demo gig"), which a single
number would merge. This is a declared divergence from §21.7's type-agnostic dependency scan.

### 22.5 Validation badges

Errors: `SIN PÚBLICO` · `MIEMBRO NULO` · `PÚBLICO > MaxAudienceCount` · `MIEMBRO CON BADGES` (some
archetype in the audience carries a §21 error badge) · `CANCIONES < 1`.
Informational: `FUERA DEL ROSTER` (absent from `AvailableEncounters`, so unreachable from the picker)
· `DUPLICADOS HORNEADOS`.

`DUPLICADOS HORNEADOS` is shown rather than collapsed (D-GEW-8=A). Baked duplicates **are** honoured
on the default launch path — `BuildRuntime(null)` copies the list verbatim — and are lost only if the
player customises the audience, because the picker dedups (`SSoT_Gig_Encounter` §7.5). Showing the
multiplicity therefore shows what the asset actually does; collapsing it would hide the default path
in favour of the exception.

Roster-dependent validation requires **exactly one** `GigSetupRosterSO` asset (D-GEW-5=A). With zero
or several, `MaxAudienceCount` and roster membership are ambiguous, so the window disables those
badges and says so in a banner rather than validating against an arbitrary pick. Same rule for
`DemoLaunchConfigSO` and the `Demo` column.

### 22.6 Composition prose

A restatement of authored fields, in the manner of §21.5: members, distinct archetypes with their
multiplicity, total Vibe, song count, then how many members reward fast tempo / punish slow tempo /
reward density / react to time signature / react to tonality, and how many are fully neutral.

**It is not a difficulty estimate** (D-GEW-SIM). No score, no projection, no "hardness" derived from
Vibe or taste. Encounter difficulty is judged by playing (GIG23-A); a scorer here would be a second
implementation of rules that live in `GigManager` and `ResolveLoopEffect`, which is exactly the
divergence §21 refused for the same reason.

### 22.7 Create, duplicate, delete

Create takes a name, a target folder (defaulting to the folder of the first discovered encounter) and
an optional existing encounter as template; `displayName` is set to the asset name for the same
reason as §21.8 — otherwise `GetLabel()` falls back to the `"<venue> | Songs:n | FansWin:n |
CohLoss:n"` string and the new asset reads as unnamed everywhere it is listed. The asset is created,
selected and pinged. Duplicate is Create-with-template into the original's folder.

### 22.8 Cross-links

An audience row's `→` button calls `AudienceMemberWizard.OpenAndSelect(data)` — the §21 entry point
that had no callers until this batch. The window exposes a mirror `GigEncounterWizard.OpenAndSelect`
for the reverse direction; it currently has no callers.

### 22.9 Export JSON

`EditorUtility.SaveFilePanel` over the **currently filtered** view, informational and **not designed
for re-import** (§8.4 convention). Carries the roster/demo header, per encounter the derived fields
and badges and the composition prose, and per member the archetype name, `characterId`, `maxVibe`,
ability count, pattern, taste summary and badges.

### 22.10 Boundary and scope limits

- Writes only `GigEncounterSO` `.asset` files. No prefabs, no scenes — in particular
  `GigScene.AudienceMemberPosList`, the mirror of `MaxAudienceCount`, is **not** counted from the
  scene; the number is read from the roster SO.
- `AudienceCharacterData` is read-only here and edited in §21.
- Does not list the inline `GigEncounter` entries held by `EncounterData` (the sector-map path). Two
  encounter representations coexist in the project; see §22.11.
- Does not resolve the picker's multiset-blindness; it displays it.

### 22.11 Known limits and findings recorded at GEW-1

- **`GigEncounterSO` implements six of the eight fields `SSoT_Gig_Encounter` §4 describes as design
  intent.** There is no `difficultyTier`, so the inventory shows `Venue` where a tier column would
  otherwise sit. §4 explicitly does not lock a struct, so this is a gap in content, not drift.
- **Two encounter representations coexist** (F-GEW-3). `EncounterData` (`ALWTTT/Containers/
  EncounterData`, the sector-map container) holds **inline** `GigEncounter` objects per sector — the
  runtime class serialized directly, not `GigEncounterSO` references. Whether that path is still live
  was not verified at GEW-1. Until it is, this window governs the SO family only.
- **`numberOfSongs` is edited but its consumption is partly unverified** (F-GEW-5). The demo path
  overrides it (`DemoLaunchConfigSO.ToRunConfig` sets `overrideRequiredSongCount = true`); the panel
  prints that override beside the field. Whether the picker path reads the encounter's value or
  `GigFlowSettingsSO.DefaultRequiredSongCount` was not read at GEW-1.
- **`AudienceMemberWizard.cs` was not in session** when this window was written: the grid, splitter
  and structural-edit patterns were re-implemented from the rules in §21.2/§21.4 rather than copied.
  Behavioural parity was verified by test, not by diff.

---

## 23. Cast tools (S7 ELENCO-1, 2026-11-12)

Editor-only, in `Assets/Scripts/Characters/Editor/` (namespace `ALWTTT.Characters.Editor`). All edits
go through `SerializedObject` / `LoadPrefabContents`; logs carry `[S7]`.

### 23.1 Audience JSON (`AudienceJson`)

- **Format `alwttt.audience/1`:** `glossaryConcepts`, `characters` (data, abilities with ES/EN text,
  `duet`, taste incl. roles, `prefab` {path, basePrefab, sprite, spriteHeight, headHeight,
  updateExisting}), `encounters` (with `launchConfig` {path, copyFrom} and `addToGigSetupRoster`).
  Enums as strings. The S7 cast: `Assets/Settings/Audience/Elenco_S7.json`.
- **Menus:** «ALWTTT ▸ S7 ▸ Crear elenco (ELENCO-1)» (imports the S7 file); «ALWTTT ▸ Characters ▸
  Audience JSON ▸ Import… / Export selected… / Reparar enlaces prefab ↔ datos»; «Assets ▸ ALWTTT ▸
  Export audience JSON…». The Audience Member Wizard has «Export full» and «Import…».
- **Import** matches characters by `characterId` and rewrites their data from the file (Inspector
  edits to imported members are lost on re-import). New prefabs are variants of the Base built in a
  preview scene (the open scene is not dirtied), sprite swapped and grounded, head UI fitted (§23.3),
  and **linked back to their data** (the variant would otherwise inherit Kid's; Audience SSoT §9).
  Existing prefabs keep their sprite unless `updateExisting`. Ability text goes to the glossaries by
  ability id (empty text does not overwrite).

### 23.2 Character Lineup (`CharacterLineupWindow`, `CharacterSizing`)

- **Height (D6=A):** one number per character = sprite height in the units of the prefab root's
  parent, written as the scale of the child `Sprite` (or `CharacterSprite`). Feet stay on the floor
  and the body on the same x; `HeartEyes` keep their on-screen size, `HeadRoot` its fraction of the
  body, and the head UI moves with the top. Never the texture's PPU, never the root.
- **Modes:** «En fila» (every musician and audience prefab on y = 0, ruler and reference line) and
  «En el escenario» (reads `GigManager`'s `bandStageLayout` and audience slots; band toggles and
  encounter popup). Preview objects are `DontSave` and cleaned on play and scene close.

### 23.3 Head UI fit («Ajustar UI», `CharacterSizing.FitHeadUI`)

Absolute and repeatable: intention and Vibe telegraph go to their Base position plus the
difference of sprite tops; status icons just above the head; `BoxCollider` fitted to the sprite.
Runs on import of new variants and from the Lineup button. **Not for hand-tuned canvases** (Big Guy,
Influencer, Cool Dude): there the height edit only shifts intention and telegraph by the change.
Runtime rules: Audience SSoT §7.2.

### 23.4 Band placement («ALWTTT ▸ S7 ▸ Crear colocación de la banda», `BandStageLayoutTools`)

Creates «Band Stage Layout» in the open gig scene (Duo / Trio / Cuarteto slots and Auto Left/Right,
from the legacy slots' bounds), assigns `GigManager.bandStageLayout`, Undo-able. Runtime: Combat Core §13.

### 23.5 Shouts, poses and cut-in in the audience JSON (S8 GRITOS-1, 2026-11-12)

- **Ability fields:** `shouts` {`scope`: `character` (→ `shout_<characterId>_<abilityId>`) or
  `ability` (→ `shout_<abilityId>`, shared), `es` [], `en` [], `byMusician` [{`musician`, `es`, `en`}]}
  → `ConceptGlossarySO.shouts` (Game Text row 14); `pendingSprite`, `actingSprite` (Sprite path or
  name, empty = normal sprite); `shoutSplash` (Texture2D path or name: full-screen cut-in). An empty
  line list never erases glossary lines; export reads them back, per-musician variants included.
- **«ALWTTT ▸ S8 ▸ Importar gritos del elenco (GRITOS-1)»** (`ImportShoutsOnly`): writes only the
  shouts and, on the matching abilities (characterId + abilityId), the two poses and the cut-in —
  **empty JSON values clear those slots**, so poses for the cast belong in the JSON, not only in the
  Inspector. Nothing else of the character is touched (safe after hand tuning; the full import
  rewrites everything, §23.1). Logs `[S8] Shouts | <lang> | <id> | n`, `[S8] Presentación | …`,
  `[S8] Gritos importados | …`.
- **Audience Member Wizard:** per ability, `pendingSprite`, `actingSprite`, `shoutSplash` and a
  read-only line naming the shout entry the ability will use (own, shared, or none). A new list
  element resets them (and `duetKey`).
- **`CharacterAnimator.overlayOnAnimator`** (prefab field): for characters whose Animator animates
  the same transform as `jumpRoot`; see `SSoT_Card_Authoring_Contracts` (beat pose) and the
  CURRENT_STATE S8 row. Set on `BandCharacter - Conito`.

### 23.6 Song count, venue placement and the brood clock (S9 REINA-1, 2026-11-12)

- **`launchConfig.requiredSongCount`** in the audience JSON: when > 0 the import writes it on the
  launch config asset (the Reina's and Tentáculos' gigs: 4). Absent or 0 = untouched.
- **Placement per venue.** `BackgroundRoot` (on each `Venue_BG_*`) has an optional `bandStageLayout`
  and `audiencePositions`. Character Lineup «En el escenario» finds the `BackgroundRoot` of the
  encounter's venue (inactive ones included) and uses its placement when present, else the scene's;
  the log adds `colocación=local <venue>` or `escena`. The preview applies each **slot's scale**
  (`BandStageLayout.GetSlotScales`): musicians are parented to their slot, so the slot scale is
  their size in that venue only. To set up a venue: copy the scene's «Band Stage Layout» under the
  venue, assign it, move or scale the **parent** to move every slot at once, then fine-tune slots
  per band size (2/3/4) with the matching «Músicos» value; add one empty per audience member to
  `audiencePositions`. First use: `Venue_BG_2` (Colmena, band slots at 0.55).
- **`BroodClock` preview:** right-click the component ▸ «Vista previa ▸ etapa 1–4». Size it with
  the Scale tool on any stage: the scale saved is read back as that stage's, and the other stages
  follow in pixel proportion. The larva sprites are imported `Single` with pivot `Bottom`, so every
  stage grows up from the same floor point.

### 23.7 Formations by venue and several brood clocks (S9c DEMO-FIX-1, 2026-11-14)

- **Formations adjusted** for 2, 3 and 4 in the scene's `Band Stage Layout` and in
  `Band Stage Layout - Colmena` with Character Lineup («En el escenario»). Rule taken from the
  June-2025 stage prototype: one light gap per musician, nobody covers anybody, wider rather than
  tighter with more musicians.
- **Slot *i* = musician *i* of the band** (dormitory card order: Conito, Robot C2, Sibi, Ziggy). In
  the quartet Ziggy (slot 4) now stands in front with Conito and C2 (slot 2) at the back with Sibi.
  In trios and duos the slot depends on who is in the band, so «Ziggy always in front» only holds
  for the quartet. Per-musician placement chosen by the player: POST-DEMO A4 (ENSAYO-1).
- **Several `BroodClock`s on one Reina** work together: `Cría 1–4` under her `Sprite`, each reading
  the same abilities, so the four change stage at once (egg · egg · hatch · burst). Decoration only:
  no per-larva health (larvae with their own design stay post-demo).

### 23.8 Feedback panel builder and form check (FEEDBACK-2, 2026-11-14)

- **«ALWTTT ▸ FEEDBACK-2 ▸ Crear panel de feedback en la pausa»** (`FeedbackPanelBuilder`, D4=B):
  opens `UIManager.prefab` and builds `PauseCanvas/Root/FeedbackPanel` as a copy of `ConfirmPanel`
  (same frame, font and buttons), opaque night-purple, with a vertical layout: title, multi-line
  `MessageInput` (2,000 characters), privacy line, status line, Send / Copy (hidden) / Cancel. Wires
  `FeedbackPanelController` and `PauseMenuController.feedbackPanel`, and turns `FeedbackButton` back on.
  Re-running asks before replacing the panel.
- **Every copied button loses its old OnClick** before being rewired: the copied Confirm pointed at
  `OnConfirmYesPressed`, so an unwired Send would have quit the gig.
- **«ALWTTT ▸ FEEDBACK-2 ▸ Comprobar formulario»** prints the parsed `/formResponse` URL and the
  `entry.N` of each placeholder (M/V/S/E/B/G), with `FALTA` for a missing one. Changing the form =
  pasting a new pre-filled link into `FeedbackForm.PrefilledLink` and running the check.

## 24. Voice styles: importer and voice in the Card Bench (VOZ-3, 2026-11-16)

- **ALWTTT ▸ Voz ▸ Importar estilo (TV1, TM1, JSON)** (`Assets/Scripts/Music/Voice/Editor/VoiceStyleImporterWindow.cs`):
  paste the code from the Taller de melodías → «Leer» (or «Pegar del portapapeles y leer») → preview → «Aplicar».
  Creates `VoiceProfile_<slug>` (engine V8, gain from TV1) and `Banco_<slug>` (zigués / list / text), or overwrites a
  chosen profile with «usado por» and Undo. «Oír en el Banco de cartas» (the importer's UI is still in Spanish) opens the
  Card Bench with that voice. Format,
  parity and rules: `SSoT_Singer_Voice.md` §5.2. The window wraps the long code and never exceeds its width.
- **Card Bench (ALWTTT ▸ Card Bench, MGP-BENCH-1)** gains the voice: field «Voice (▶ with voice)» (empty = the gig's
  choice: the melody card's palette, else the profile on `Zig_SingerVoice.prefab`), **«▶ with voice»** (the MIDI without the
  singer's channel + the v8 voice rendered offline with `SingerVoice.RenderV8Offline`, started where Maestro is; sync
  within an editor frame) and **«.wav»** (the voice alone, 32-bit float). Log `[VOZ-3] Bench ▶ with voice: …`.
  The bench as a whole is documented in §26.

## 25. Card Bench recipes and the Line Planner row (WH-1a, 2026-11-27)

- **Recipes («📥 Paste recipe», `CardBenchWindow.PasteRecipe`)** are the way an A/B test is set up in the bench: one recipe
  per column, pasted, then «Render both» and «⇄ Toggle A/B». Lines in any order, `#` starts a comment, and a line that
  starts with `key=` continues the previous one (a terminal copy may wrap). Line kinds and keys, as parsed by `PasteRecipe`:
  - `clear` — empties the column: cards, lineup, BPM.
  - `bench` — `seed=` (the column's seed; with «B uses A's seed» on, B follows A) · `bpm=` · `pattern=<DrumPatternData>` or `-`
    (on the rhythm card; `card=` picks it, default TEST_Rhythm on Robot C2) · `progression=<ChordProgressionData>` or `-`
    (on the chord card).
  - `melody` — `card=` (default `starter_rise_up`) · `who=` (default Ziggy). No per-render overrides.
  - `chords` — `card=` (default TEST_Chords) · `who=` (default Sibi) · `expr` · `rate` · `sched` · `phrase` (≥ 2) · `every` (≥ 1) ·
    `inst` (`_` = space) · `lines=…` (below) · WH-1b harmonic rhythm: `push=off|8|16` · `restrike=on|off` · `breath=off|16|8` ·
    `pushdens=0..1`.
  - `bass` — `card=` (default TEST_Bass) · `who=` (default Conito) · `expr` · `sched` · `phrase` · `every` · `inst` · `tone` ·
    Phrases: `pstyle` · `ptech` · `psnare` · `pdead` · `pseed` · `variant` · WH-1b: `hrfollow=on|off`.
  - `chords` and `bass`, Accent Follow block: `mode` · `thr` · `max` · `stab` · `boost` · `cut` · `entry` · `close` · `fullChord` ·
    `fullBoost` · `avoid` · `fill` · `lanes` (only a recipe that carries block keys marks the block as changed).
  - `card` as a value (`lines=card`, `push=card`, `pushdens=card`, …) returns that setting to the card's own value. A key with a
    bad value is reported as «⚠ not understood»; an unknown line kind as «⚠ unknown line».

  A `chords` / `bass` line adds TEST_Chords to Sibi / TEST_Bass to Conito when the column has no card of
  that role (`card=` and `who=` override). Everything a recipe sets is a per-render override on a clone of the card's bundle
  (`ApplyBundleOverrides`); the card assets are never written. The 📋 next to each track copies the recipe of what was heard
  (`Recipe()`).
- **Line Planner row** (chord cards, under Chord Expression) and recipe key **`lines=off|on|top|double|seconds|root|low|card`**:
  the MidiGenPlay line planner (WH-1a, `VoiceLeadingConfig.lineMode` and its options) for this render, on a clone of the
  card's `voiceLeadingOverride` (or the MGP Config's `voiceLeading` when the card has none). `on` = the defaults (no
  seconds since 2026-11-27), `top` = anchor on top, `double` = anchor doubled, `seconds` = seconds next to the anchor,
  `root` = the piano keeps the root, `low` = one octave lower. The old `noseconds` is read as `on`. The render
  notes say «… y líneas on (solo este render)». `Recipe()` writes `lines=` only when the planner is on, so older recipes
  stay identical.
- **Session test material by script:** progressions and patterns for an in-game test are created by a re-runnable editor
  script under *ALWTTT ▸ Sesiones ▸ <session> ▸ …* into `Assets/Dev/TestCards/<session>/` (WH-1a:
  `Assets/Scripts/Editor/WH1a_LineasTool.cs`, 7 progressions + Adopt Progression Tonality on TEST Chords). The test sheet
  (one card per test with the A and B recipes, what to listen for, ✓ ~ ✗) follows
  `MidiGenPlay/Documentation~/reference/receta-pruebas-de-oido.md` §«Segunda fase».

## 26. Card Bench (`CardBenchWindow`) — MGP-BENCH-1

**Menu:** `ALWTTT/Card Bench`. **Code:** `Assets/Scripts/Music/Editor/CardBench/CardBenchWindow.cs` + `CardBenchModel.cs`.
**UI language:** English only (Claudio, 2026-11-28). The few Spanish strings left (e.g. the render note «y líneas on (solo
este render)») are leftovers, not a second language.

### 26.1 What it does

Hears a combination of cards **without playing a gig**, outside Play, with the gig's own chain: cards → `CardBenchModel`
(mirror of the composition UI's model mutation) → `SongConfigBuilder.FromModel` → `MidiMusicManager.RenderSinglePart`
(an offline instance wired from the Core prefabs) → the metronome transform that `PlayRaw` applies
(`MidiMusicManager.ApplyMetronomeVolumeForPlayback`). The bytes are what the gig plays on **the first loop of part A** with the
same seed and the same plays.

- **Two columns, A and B.** Each has a seed, a BPM («BPM (0 = seed)»), a lineup and an ordered list of cards with who plays
  each one. «Render both» renders the two; «⇄ Toggle A/B» switches between them; «B uses A's seed» makes B follow A's seed so
  only the cards differ. «Clear» / «Clear both» empty one column or both. Shared settings: default palette, Mix (BAL-1 gains
  baked into the bytes), Glossary (game language; the part name goes into the bytes), Metronome.
- **Per-card overrides** in collapsible categories, highlighted when they differ from the other column: pattern, progression,
  Chord Expression, Arpeggio Rate, articulation schedule, instrument, **Figure**, **Lines** (WH-1a, §25), **Harmonic Rhythm**
  (WH-1b), **Accent Follow** and its block. Every override applies to a clone of the card's bundle for that render only
  (`ApplyBundleOverrides`); card assets are never written.
- **Drum solo:** the rhythm tracks play as C2's Finisher solo (shape and variant toolbars).
- **JSON deck** (DEV-HAND-1 format, `SSoT_Dev_Mode.md` §20.2) to fill a column's cards in one go.
- **Recipes:** «📥 Paste recipe» per column and 📋 per track (copies the recipe of what was heard, `Recipe()`). Format in §25.
- **Playback** in the editor with Maestro (`MidiFileEditorPlayer`); **▶ with voice** and **.wav** (Zig's v8 voice, offline, §24);
  **Export .mid** to `persistentDataPath/CardBench/` as `bench_<A|B>_s<seed>_<hash>.mid`. Per track: hash, note count, a drum
  lanes table and what the accent follow did. Logs `[CardBench]`, `[MUSICA-1] Bench`, `[VOZ-3] Bench`.
- **Parity:** «Compare with gig dump…» opens a `.mid` from `persistentDataPath/MidiDumps/` (the gig MIDI dump,
  `SSoT_Dev_Mode.md` §25) and compares the bytes: IDENTICAL, or DIFFERENT with a per-track diff of timed events (first
  differing event). Checked IDENTICAL by Claudio at MGP-BENCH-1 (seed 12345).
- **Test battery:** added 2026-11-28 (see `Docs/reference/Herramientas_de_prueba.md`).

### 26.2 Limits

- Only **part A, first loop**: no later parts, no loop-to-loop evolution and no live mix (only the gains baked into the bytes).
- No Dev Mode tuning outside Play: **F5 «Compases por loop» is not applied**; the bench stays at the model's 8 measures, which
  keeps parity with the factory gig (`SSoT_Dev_Mode.md` §24).
- ▶ with voice is synced approximately (within one editor frame).
- Apart from recipes there is no menu-driven or batch mode: each render is pressed and listened to.

## 27. Fade effects authoring (ETEREA-1, 2026-12-01)

Meaning in `SSoT_Card_System.md` §3.3.4; JSON rules in `SSoT_Card_Authoring_Contracts.md` §5.8a.

- **Payload Inspector (`CardPayloadInspector`, every action and composition payload).** Replaces Unity's
  `[SerializeReference]` "+" (which adds an empty row) with add-effect menus for `Effects` and `Fade Effects`; rows show their
  type (`CardEffectSpecDrawer`). Shared rules in `FadeEffectsAuthoring` (same file): types that do nothing after the song are
  disabled with « (no aplica: la canción ya terminó)», a single target is swapped for its random twin on add, and
  `DrawChecks` warns (not Ethereal), errors (empty row, chosen target) and informs (delay ignored). Adds log `[ETEREA] …`.
- **Card Editor (`CardEditorWindow`).** Under the payload, a block «Al desvanecerse (Fade Effects)» with the same rows,
  menu and checks, and above it a toggle **«Etérea (Ethereal)»** that edits the card's `Keywords` list (Undo-able, logs
  `[ETEREA] <id>: ahora es Etérea (Keywords).`). A new card from Create Card is not Ethereal: the grey note under the block
  says to tick the toggle.
- **Card options export (`CardOptionsExporter`, ALWTTT ▸ Catálogo ▸ Exportar opciones de cartas).** Schema v2: `fadeRules`
  (keyword, allowed targets, not-allowed types) and each card's `fadeEffects`. Cards under `Assets/Dev/` export with
  `isTest`.
- **Web Taller** (`Docs/catalogo/taller/`, published at https://claude.ai/artifact/GaQfmqdcmNWnznsWV14uFS): «Etérea» checkbox,
  «Al desvanecerse» section with filtered types and targets, face line and cyan hover block in the preview, export of
  `keywords` + `fadeEffects`; «ver cartas de prueba» shows the `isTest` / `test_*` cards in «Cartas del juego», tagged
  «Prueba». Regenerate: export in Unity, then `python Docs/catalogo/taller/generar_taller.py <out>`, publish `index.html` +
  `opciones.json` to the same URL.
- **Known gap:** Deck Editor JSON (`DeckEffectJson`) does not carry `fadeEffects`.
