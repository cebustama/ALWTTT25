#if UNITY_EDITOR
using ALWTTT.Cards.Effects;
using ALWTTT.Cards.LLMAuthoring;
using ALWTTT.Enums;
using ALWTTT.Status;
using MidiGenPlay.Composition;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.Cards.Editor
{
    public sealed partial class CardEditorWindow : EditorWindow
    {
        // JSON import (staged, not saved yet)
        [SerializeField] private bool _showJsonImport = true;
        [SerializeField, TextArea(4, 10)] private string _jsonImportText;

        [SerializeField] private CardDefinition _stagedJsonCard;
        [SerializeField] private CardPayload _stagedJsonPayload;
        [SerializeField] private string _jsonImportError;

        // JSON import entry defaults
        [SerializeField]
        private CardAcquisitionFlags _stagedJsonEntryFlags =
            CardAcquisitionFlags.UnlockedByDefault;
        [SerializeField] private int _stagedJsonStarterCopies = 1;
        [SerializeField] private string _stagedJsonUnlockId;

        // CE-L1 B3: PartEffect assets resolved from composition.modifierEffectNames
        // (exact case-insensitive name match) at staging. Serialized so the staged
        // state survives a domain reload, like the staged card itself.
        [SerializeField] private PartEffect[] _stagedResolvedModifierEffects;

        // [BASS-CARD-1] Inline style-bundle creation requested by the staged JSON
        // (composition.trackAction.styleBundleCreate). Consumed exactly once at
        // Save, AFTER the payload asset exists on disk — same lifecycle as the LLM
        // field plan, because CreateAndAssignStyleBundle writes the bundle into a
        // folder derived from the payload's own asset path.
        private StyleBundleCreateJson _stagedBundleCreate;

        // DTO classes (CardJsonImport et al.) hoisted to the
        // ALWTTT.Cards.LLMAuthoring assembly (CE-L1 B1) so the LLM generation
        // path and this JSON box parse and stage the exact same shape.
        // See CardImportDtos.cs / CardImportDtoParser.cs.

        private void DrawJsonImportBlock()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _showJsonImport =
                    EditorGUILayout.Foldout(_showJsonImport, "Create from JSON", true);
                if (!_showJsonImport) return;

                using (new EditorGUI.DisabledScope(
                    (_catalogSource == CatalogSource.Musician && (_loadedCatalog == null || _loadedMusicianData == null)) ||
                    _catalogSource == CatalogSource.Generic))
                {
                    _jsonImportText =
                        EditorGUILayout.TextArea(_jsonImportText, GUILayout.MinHeight(70));

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_jsonImportText)))
                        {
                            if (GUILayout.Button("Create from JSON", GUILayout.Width(140)))
                                TryStageCardFromJson(_jsonImportText);
                        }

                        if (GUILayout.Button("Clear", GUILayout.Width(60)))
                        {
                            _jsonImportText = "";
                            _jsonImportError = null;
                        }

                        GUILayout.FlexibleSpace();
                    }
                }

                if (!string.IsNullOrEmpty(_jsonImportError))
                    EditorGUILayout.HelpBox(_jsonImportError, MessageType.Error);

                if (_stagedJsonCard != null)
                {
                    EditorGUILayout.Space(6);
                    EditorGUILayout.HelpBox(
                        "Staged card created in memory. Review/edit below, then click Save to create assets.",
                        MessageType.Info);

                    // (3) Put the staged entry UI in its own small box
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        GUILayout.Label("Catalog Entry Defaults (staged)", EditorStyles.miniBoldLabel);

                        _stagedJsonEntryFlags =
                            (CardAcquisitionFlags)EditorGUILayout.EnumFlagsField("Flags", _stagedJsonEntryFlags);

                        bool isStarter = (_stagedJsonEntryFlags & CardAcquisitionFlags.StarterDeck) != 0;
                        bool unlocked = (_stagedJsonEntryFlags & CardAcquisitionFlags.UnlockedByDefault) != 0;

                        using (new EditorGUI.DisabledScope(!isStarter))
                        {
                            _stagedJsonStarterCopies = EditorGUILayout.IntField("Starter Copies", _stagedJsonStarterCopies);
                            _stagedJsonStarterCopies = Mathf.Max(1, _stagedJsonStarterCopies);
                        }

                        using (new EditorGUI.DisabledScope(unlocked))
                        {
                            _stagedJsonUnlockId = EditorGUILayout.TextField("Unlock Id", _stagedJsonUnlockId);
                        }

                        // Live normalization so the UI stays coherent
                        if (!isStarter) _stagedJsonStarterCopies = 1;
                        if (unlocked) _stagedJsonUnlockId = null;

                        if (!unlocked && string.IsNullOrWhiteSpace(_stagedJsonUnlockId))
                            EditorGUILayout.HelpBox("Locked by default: Unlock Id is required.", MessageType.Warning);
                    }

                    EditorGUILayout.Space(6);

                    // Review/edit staged card fields
                    DrawCardDefinitionCommonFields(_stagedJsonCard);

                    EditorGUILayout.Space(6);
                    DrawPayloadEditors(_stagedJsonCard);

                    // (2) Disable Save when locked but unlockId missing
                    bool unlockedByDefault = (_stagedJsonEntryFlags & CardAcquisitionFlags.UnlockedByDefault) != 0;
                    bool canSave = unlockedByDefault || !string.IsNullOrWhiteSpace(_stagedJsonUnlockId);

                    EditorGUILayout.Space(8);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Discard", GUILayout.Width(90)))
                        {
                            DiscardStagedJson();
                        }

                        GUILayout.FlexibleSpace();

                        using (new EditorGUI.DisabledScope(!canSave))
                        {
                            if (GUILayout.Button("Save (Create Assets)", GUILayout.Width(150)))
                            {
                                SaveStagedJsonToAssetsAndAddToCatalog();
                            }
                        }
                    }
                }
            }
        }
        private void TryStageCardFromJson(string json)
        {
            _jsonImportError = null;

            DiscardStagedJson(); // clear previous

            if (string.IsNullOrWhiteSpace(json))
            {
                _jsonImportError = "Invalid JSON: input is empty.";
                return;
            }

            if (!TryParseJsonToCardDtos(json, out var dtos, out var parseErr))
            {
                _jsonImportError = parseErr;
                return;
            }

            if (dtos == null || dtos.Length == 0)
            {
                _jsonImportError = "Invalid JSON: no card entries found.";
                return;
            }

            // Batch import: immediately create assets for all cards.
            if (dtos.Length > 1)
            {
                TryImportBatchFromDtos(dtos);
                return;
            }

            // Single card: stage in-memory so user can review/edit before saving.
            if (!TryStageCardFromDto(dtos[0], out var stageErr))
            {
                _jsonImportError = stageErr;
                DiscardStagedJson();
                return;
            }

            Repaint();
        }

        private static bool TryParseJsonToCardDtos(string json, out CardJsonImport[] dtos, out string error)
        {
            // Moved verbatim to the shared parser (CE-L1 B1) so Generate and
            // Import converge on one parse surface.
            return CardImportDtoParser.TryParse(json, out dtos, out error);
        }

        private void TryImportBatchFromDtos(CardJsonImport[] dtos)
        {
            if (dtos == null || dtos.Length == 0)
                return;

            // Preserve user's text; SaveStagedJsonToAssetsAndAddToCatalog clears it.
            var originalJsonText = _jsonImportText;

            int ok = 0;
            var failLines = new System.Collections.Generic.List<string>();

            for (int i = 0; i < dtos.Length; i++)
            {
                var dto = dtos[i];
                var label = dto != null && !string.IsNullOrWhiteSpace(dto.id) ? dto.id : $"cards[{i}]";

                if (!TryStageCardFromDto(dto, out var stageErr))
                {
                    failLines.Add($"{label}: {stageErr}");
                    continue;
                }

                SaveStagedJsonToAssetsAndAddToCatalog();

                // SaveStagedJsonToAssetsAndAddToCatalog clears staged objects on success.
                if (_stagedJsonCard != null || _stagedJsonPayload != null)
                {
                    // Treat as failure (save canceled/failed), then clear staged and keep going.
                    failLines.Add($"{label}: save was canceled or failed (staged card not cleared).");
                    DiscardStagedJson();
                    continue;
                }

                ok++;
                _jsonImportText = originalJsonText;
            }

            _jsonImportText = originalJsonText;

            if (failLines.Count == 0)
            {
                _jsonImportError = null;
                EditorUtility.DisplayDialog(
                    "JSON Batch Import",
                    $"Imported {ok} card(s) successfully.",
                    "OK");
            }
            else
            {
                var previewCount = Mathf.Min(8, failLines.Count);
                var preview = string.Join("\n", failLines.GetRange(0, previewCount));
                var suffix = failLines.Count > previewCount ? $"\n... (+{failLines.Count - previewCount} more)" : "";

                _jsonImportError =
                    $"Batch import finished with errors. Success: {ok}, Failed: {failLines.Count}\n\n" +
                    preview + suffix;

                EditorUtility.DisplayDialog(
                    "JSON Batch Import (errors)",
                    _jsonImportError,
                    "OK");
            }

            Repaint();
        }

        private bool TryStageCardFromDto(CardJsonImport dto, out string error)
        {
            error = null;

            DiscardStagedJson(); // clear previous staged card

            if (dto == null)
            {
                error = "Invalid JSON: could not parse payload.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(dto.kind) || string.IsNullOrWhiteSpace(dto.id))
            {
                error =
                    "JSON must include at least: " +
                    "{ \"kind\": \"Action|Composition\", \"id\": \"...\" }";
                return false;
            }

            // ---------------------------------------------------------------------
            // Step 2A: Reject legacy shapes (we author only into root-level "effects")
            // ---------------------------------------------------------------------
            bool hasEffects = dto.effects != null && dto.effects.Length > 0;
            bool hasLegacyStatusActions = dto.statusActions != null && dto.statusActions.Length > 0;
            bool hasLegacyActions = dto.action != null &&
                                    dto.action.actions != null &&
                                    dto.action.actions.Length > 0;

            if (hasLegacyStatusActions)
            {
                error =
                    "Legacy JSON detected: root-level \"statusActions\" is no longer supported.\n" +
                    "Use root-level \"effects\" (CardEffects) instead.";
                return false;
            }

            if (!hasEffects && hasLegacyActions)
            {
                error =
                    "Legacy JSON detected: dto.action.actions is no longer supported.\n" +
                    "Use root-level \"effects\" (CardEffects) instead.";
                return false;
            }

            // Create staged instances (NOT assets)
            _stagedJsonCard = CreateInstance<CardDefinition>();
            _stagedJsonCard.hideFlags = HideFlags.DontSaveInEditor | HideFlags.HideInHierarchy;

            _stagedJsonPayload = CreatePayloadInstance(dto.kind);
            if (_stagedJsonPayload == null)
            {
                error = $"Unknown kind '{dto.kind}'. Use 'Action' or 'Composition'.";
                DiscardStagedJson();
                return false;
            }

            _stagedJsonPayload.hideFlags = HideFlags.DontSaveInEditor | HideFlags.HideInHierarchy;

            // Apply CardDefinition fields via SerializedObject (private SerializeField-safe)
            var cardSO = new SerializedObject(_stagedJsonCard);

            SetString(cardSO, "id", dto.id?.Trim());
            SetString(cardSO, "displayName",
                string.IsNullOrWhiteSpace(dto.displayName) ? dto.id.Trim() : dto.displayName.Trim());

            // performer rule + fixed musician
            if (TryParseEnum(dto.performerRule, out CardPerformerRule rule))
                SetEnum(cardSO, "performerRule", rule);

            // If fixed musician missing, default to selected musician
            var fixedMusicianString = string.IsNullOrWhiteSpace(dto.fixedMusician)
                ? _selectedMusician.ToString()
                : dto.fixedMusician;

            if (TryParseEnum(fixedMusicianString, out MusicianCharacterType mType))
                SetEnum(cardSO, "musicianCharacterType", mType);

            // Sprite (optional path)
            if (!string.IsNullOrWhiteSpace(dto.cardSpritePath))
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(dto.cardSpritePath.Trim());
                if (sprite != null)
                    SetObject(cardSO, "cardSprite", sprite);
            }

            // Fallback: if still missing, use musician default sprite
            var cardSpriteProp = cardSO.FindProperty("cardSprite");
            if (cardSpriteProp != null && cardSpriteProp.objectReferenceValue == null)
            {
                var fallback = _loadedMusicianData != null ? _loadedMusicianData.DefaultCardSprite : null;
                if (fallback != null)
                    SetObject(cardSO, "cardSprite", fallback);
            }

            var (insCost, insGen) = dto.ResolveInspirationDefaults();   // [ECON-2]
            SetInt(cardSO, "inspirationCost", insCost);
            SetInt(cardSO, "inspirationGenerated", insGen);
            SetBool(cardSO, "isFinisher", dto.isFinisher);

            // [R5-d / D-R5-26=A] Resource cost pair. Written unconditionally —
            // CardDefinition.HasResourceCost is what decides whether a cost
            // exists, so an absent key stages as empty and stays inert.
            SetString(cardSO, "resourceCostStatusKey",
                dto.resourceCostStatusKey != null ? dto.resourceCostStatusKey.Trim() : string.Empty);
            SetInt(cardSO, "resourceCostAmount", Mathf.Max(0, dto.resourceCostAmount));

            if (TryParseEnum(dto.cardType, out CardType ctype))
                SetEnum(cardSO, "cardType", ctype);

            if (TryParseEnum(dto.rarity, out RarityType rarity))
                SetEnum(cardSO, "rarity", rarity);

            if (TryParseEnum(dto.audioType, out AudioActionType audio))
                SetEnum(cardSO, "audioType", audio);

            SetBool(cardSO, "exhaustAfterPlay", dto.exhaustAfterPlay);
            SetBool(cardSO, "overrideRequiresTargetSelection", dto.overrideRequiresTargetSelection);
            SetBool(cardSO, "requiresTargetSelectionOverrideValue", dto.requiresTargetSelectionOverrideValue);

            // Keywords
            if (dto.keywords != null && dto.keywords.Length > 0)
            {
                var kwProp = cardSO.FindProperty("keywords");
                if (kwProp != null)
                {
                    kwProp.ClearArray();
                    foreach (var kwStr in dto.keywords)
                    {
                        if (TryParseEnum(kwStr, out SpecialKeywords kw))
                        {
                            kwProp.InsertArrayElementAtIndex(kwProp.arraySize);
                            kwProp.GetArrayElementAtIndex(kwProp.arraySize - 1)
                                .enumValueIndex = (int)kw;
                        }
                        else
                        {
                            Debug.LogWarning(
                                $"[CardEditorWindow] Unknown keyword '{kwStr}' on card '{dto.id}' — skipped.");
                        }
                    }
                }
            }

            // Coherence warning: exhaustAfterPlay bool vs Exhaust keyword
            if (dto.exhaustAfterPlay && (dto.keywords == null ||
                !System.Array.Exists(dto.keywords, k =>
                    string.Equals(k, "Exhaust", System.StringComparison.OrdinalIgnoreCase))))
            {
                Debug.LogWarning(
                    $"[CardEditorWindow] Card '{dto.id}' has exhaustAfterPlay=true " +
                    "but no 'Exhaust' keyword. Players won't see an Exhaust tooltip.");
            }
            else if (!dto.exhaustAfterPlay && dto.keywords != null &&
                System.Array.Exists(dto.keywords, k =>
                    string.Equals(k, "Exhaust", System.StringComparison.OrdinalIgnoreCase)))
            {
                Debug.LogWarning(
                    $"[CardEditorWindow] Card '{dto.id}' has 'Exhaust' keyword " +
                    "but exhaustAfterPlay=false. Tooltip will say Exhaust but card won't exhaust.");
            }

            // Assign payload reference
            SetObject(cardSO, "payload", _stagedJsonPayload);

            // Apply CardDefinition changes
            cardSO.ApplyModifiedPropertiesWithoutUndo();

            // ---------------------------------------------------------------------
            // Apply payload fields
            // ---------------------------------------------------------------------
            // CE-L1 B3: resolve modifierEffectNames -> PartEffect assets BEFORE apply.
            // Exact case-insensitive name match; missing or ambiguous names FAIL the
            // staging (never skipped) — this is the LLM route's only modifier channel.
            _stagedResolvedModifierEffects = null;
            if (_stagedJsonPayload is CompositionCardPayload &&
                dto.composition != null &&
                dto.composition.modifierEffectNames != null &&
                dto.composition.modifierEffectNames.Length > 0)
            {
                if (!TryResolveModifierEffectNames(
                        dto.composition.modifierEffectNames,
                        out _stagedResolvedModifierEffects,
                        out var modifierError))
                {
                    error = modifierError;
                    DiscardStagedJson();
                    return false;
                }
            }

            // [BASS-CARD-1] Validate the inline bundle-create request BEFORE any
            // mutation. Fails loudly rather than silently ignoring.
            var bundleCreate = dto.composition?.trackAction?.styleBundleCreate;
            if (HasBundleCreateIntent(bundleCreate))
            {
                if (!(_stagedJsonPayload is CompositionCardPayload))
                {
                    error = "composition.trackAction.styleBundleCreate is only valid on a " +
                            "Composition card.";
                    DiscardStagedJson();
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(dto.composition?.trackAction?.styleBundle))
                {
                    error = "composition.trackAction: 'styleBundle' (point at an existing asset) " +
                            "and 'styleBundleCreate' (mint a new one) are mutually exclusive. " +
                            "Provide exactly one.";
                    DiscardStagedJson();
                    return false;
                }

                if (string.IsNullOrWhiteSpace(dto.composition?.trackAction?.role))
                {
                    error = "composition.trackAction.styleBundleCreate requires 'role' — " +
                            "the bundle TYPE is derived from the role.";
                    DiscardStagedJson();
                    return false;
                }
            }

            var pso = new SerializedObject(_stagedJsonPayload);

            if (_stagedJsonPayload is ActionCardPayload)
            {
                ApplyActionJson(pso, dto.action);
            }
            else if (_stagedJsonPayload is CompositionCardPayload)
            {
                ApplyCompositionJson(pso, dto.composition);
            }

            // [BASS-CARD-1] Stage the create-spec; consumed at Save.
            _stagedBundleCreate = HasBundleCreateIntent(bundleCreate) ? bundleCreate : null;

            if (!ApplyEffectsJson(pso, dto.effects, _registries, out var effectsErr))
            {
                error = effectsErr;
                DiscardStagedJson();
                return false;
            }

            // [ETEREA-1 / 3d] Fade effects: same rows, own list, then the D5 checks.
            if (!ApplyEffectsJson(pso, dto.fadeEffects, _registries, out var fadeErr, "fadeEffects")
                || !ValidateFadeEffectsJson(pso, dto, out fadeErr))
            {
                error = fadeErr;
                DiscardStagedJson();
                return false;
            }

            pso.ApplyModifiedPropertiesWithoutUndo();

            // --- Stage catalog entry defaults (optional) ------------------------------
            var entryFlags = CardAcquisitionFlags.UnlockedByDefault;
            var entryStarterCopies = 1;
            string entryUnlockId = null;

            if (dto.entry != null)
            {
                // flags string is optional; if missing -> defaults stay
                if (!string.IsNullOrWhiteSpace(dto.entry.flags))
                {
                    if (!TryParseAcquisitionFlags(dto.entry.flags, out entryFlags))
                    {
                        error = $"Invalid entry.flags value: '{dto.entry.flags}'. Example: \"UnlockedByDefault,StarterDeck\"";
                        DiscardStagedJson();
                        return false;
                    }
                }

                entryStarterCopies = Mathf.Max(1, dto.entry.starterCopies);
                entryUnlockId = dto.entry.unlockId?.Trim();
            }

            // Normalize rules
            bool starter = (entryFlags & CardAcquisitionFlags.StarterDeck) != 0;
            if (!starter) entryStarterCopies = 1;

            bool unlockedByDefault = (entryFlags & CardAcquisitionFlags.UnlockedByDefault) != 0;
            if (unlockedByDefault) entryUnlockId = null;

            // Persist on window state so Save can use it
            _stagedJsonEntryFlags = entryFlags;
            _stagedJsonStarterCopies = entryStarterCopies;
            _stagedJsonUnlockId = entryUnlockId;

            return true;
        }


        private static bool ApplyEffectsJson(
            SerializedObject pso,
            EffectJson[] effects,
            ALWTTTProjectRegistriesSO registries,
            out string error,
            string listName = "effects")
        {
            error = null;

            var listProp = pso.FindProperty(listName);
            if (listProp == null)
            {
                error = $"Payload missing '{listName}' field (expected private [SerializeReference] List<CardEffectSpec> {listName} on CardPayload).";
                return false;
            }

            // Clear first to keep deterministic ordering
            listProp.arraySize = 0;

            if (effects == null || effects.Length == 0)
                return true;

            for (int i = 0; i < effects.Length; i++)
            {
                var row = effects[i];
                if (row == null)
                {
                    error = $"{listName}[{i}] is null.";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(row.type))
                {
                    error = $"{listName}[{i}].type is required. Supported: ApplyStatusEffect, ModifyVibe, ModifyStress, DrawCards, AddInspirationPerLoop, RevealPreferences, GrantBonusLoop.";
                    return false;
                }

                var type = row.type.Trim();

                if (type.Equals("ApplyStatusEffect", System.StringComparison.OrdinalIgnoreCase))
                {
                    if (registries == null)
                    {
                        error = $"{listName}[{i}]: ApplyStatusEffect requires ALWTTTProjectRegistriesSO loaded in the Registries field.";
                        return false;
                    }

                    // Resolve StatusEffectSO. Probes both catalogues (musicians + audience)
                    // via the registries helpers — necessary post-MB2 catalogue split so
                    // audience-side statuses (e.g. earworm) resolve from card-editor JSON.
                    StatusEffectSO status = null;
                    if (!string.IsNullOrWhiteSpace(row.statusKey))
                    {
                        if (!registries.TryGetStatusEffectByKey(row.statusKey, out status) || status == null)
                        {
                            error = $"{listName}[{i}]: No StatusEffectSO found for statusKey '{row.statusKey}' " +
                                    $"in either musicians or audience catalogue.";
                            return false;
                        }
                    }
                    else if (row.effectId >= 0)
                    {
                        if (!System.Enum.IsDefined(typeof(CharacterStatusId), row.effectId))
                        {
                            error = $"{listName}[{i}]: effectId '{row.effectId}' is not a defined CharacterStatusId backing value.";
                            return false;
                        }

                        if (!registries.TryGetStatusEffectByPrimitive((CharacterStatusId)row.effectId, out status) || status == null)
                        {
                            error = $"{listName}[{i}]: No StatusEffectSO found in either catalogue " +
                                    $"for effectId {(CharacterStatusId)row.effectId}.";
                            return false;
                        }
                    }
                    else
                    {
                        error = $"{listName}[{i}]: ApplyStatusEffect requires 'statusKey' (preferred) or 'effectId' (CharacterStatusId backing int).";
                        return false;
                    }

                    // targetType (string strategy; defaults to Self)
                    var target = ActionTargetType.Self;
                    if (!string.IsNullOrWhiteSpace(row.targetType) &&
                        !System.Enum.TryParse<ActionTargetType>(row.targetType, true, out target))
                    {
                        error = $"{listName}[{i}]: invalid targetType '{row.targetType}'. Valid: {string.Join(", ", System.Enum.GetNames(typeof(ActionTargetType)))}";
                        return false;
                    }

                    if (row.delay < 0f)
                    {
                        error = $"{listName}[{i}]: delay must be >= 0.";
                        return false;
                    }

                    var spec = new ApplyStatusEffectSpec
                    {
                        status = status,
                        targetType = target,
                        stacksDelta = row.stacksDelta,
                        delay = row.delay
                    };

                    AddManagedEffect(listProp, spec);
                }
                else if (type.Equals("ModifyVibe", System.StringComparison.OrdinalIgnoreCase))
                {
                    // targetType (string strategy; defaults to AllAudienceCharacters)
                    var target = ActionTargetType.AllAudienceCharacters;
                    if (!string.IsNullOrWhiteSpace(row.targetType) &&
                        !System.Enum.TryParse<ActionTargetType>(row.targetType, true, out target))
                    {
                        error = $"{listName}[{i}]: invalid targetType '{row.targetType}'. Valid: {string.Join(", ", System.Enum.GetNames(typeof(ActionTargetType)))}";
                        return false;
                    }

                    var spec = new ModifyVibeSpec
                    {
                        targetType = target,
                        amount = row.amount
                    };

                    AddManagedEffect(listProp, spec);
                }
                else if (type.Equals("ModifyStress", System.StringComparison.OrdinalIgnoreCase))
                {
                    // targetType (string strategy; defaults to Self)
                    var target = ActionTargetType.Self;
                    if (!string.IsNullOrWhiteSpace(row.targetType) &&
                        !System.Enum.TryParse<ActionTargetType>(row.targetType, true, out target))
                    {
                        error = $"{listName}[{i}]: invalid targetType '{row.targetType}'. Valid: {string.Join(", ", System.Enum.GetNames(typeof(ActionTargetType)))}";
                        return false;
                    }

                    var spec = new ModifyStressSpec
                    {
                        targetType = target,
                        amount = row.amount
                    };

                    AddManagedEffect(listProp, spec);
                }
                else if (type.Equals("DrawCards", System.StringComparison.OrdinalIgnoreCase))
                {
                    if (row.count < 0)
                    {
                        error = $"{listName}[{i}]: DrawCards.count must be >= 0.";
                        return false;
                    }

                    var spec = new DrawCardsSpec { count = row.count };
                    AddManagedEffect(listProp, spec);
                }
                else if (type.Equals("AddInspirationPerLoop", System.StringComparison.OrdinalIgnoreCase))
                {
                    if (row.amount < 1)
                    {
                        error = $"{listName}[{i}]: AddInspirationPerLoop.amount must be >= 1.";
                        return false;
                    }

                    var spec = new AddInspirationPerLoopSpec { amountPerLoop = row.amount };
                    AddManagedEffect(listProp, spec);
                }
                else if (type.Equals("RevealPreferences", System.StringComparison.OrdinalIgnoreCase))
                {
                    // [R4 / D-R0-1=A] Info-only effect. Reuses `targetType`; no new
                    // DTO fields, so the import schema grows by one discriminator only.
                    var target = ActionTargetType.AudienceCharacter;
                    if (!string.IsNullOrWhiteSpace(row.targetType) &&
                        !System.Enum.TryParse<ActionTargetType>(row.targetType, true, out target))
                    {
                        error = $"{listName}[{i}]: invalid targetType '{row.targetType}'. Valid: {string.Join(", ", System.Enum.GetNames(typeof(ActionTargetType)))}";
                        return false;
                    }

                    var spec = new RevealPreferencesSpec { targetType = target };
                    AddManagedEffect(listProp, spec);
                }
                else if (type.Equals("GrantBonusLoop", System.StringComparison.OrdinalIgnoreCase))
                {
                    // [R5-d / D-R0-5=A] No validation to do: the spec carries one
                    // bool and no asset reference. The precondition that matters
                    // (a running part) is a RUNTIME gate, not an authoring one.
                    var spec = new GrantBonusLoopSpec
                    {
                        soloOverBonusLoop = row.soloOverBonusLoop
                    };
                    AddManagedEffect(listProp, spec);
                }
                else
                {
                    error = $"{listName}[{i}]: unsupported type '{row.type}'. Supported: ApplyStatusEffect, ModifyVibe, ModifyStress, DrawCards, AddInspirationPerLoop, RevealPreferences, GrantBonusLoop.";
                    return false;
                }
            }

            pso.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        /// <summary>
        /// [ETEREA-1 / 3d] D5=A at import: a fade effect has nobody to choose its target, and
        /// per-loop / bonus-loop effects do nothing once the song is over. Both are errors (the
        /// card would silently do less than its JSON says). A fade list without the Ethereal
        /// keyword never fires: warning only, the card is still valid.
        /// </summary>
        private static bool ValidateFadeEffectsJson(SerializedObject pso, CardJsonImport dto, out string error)
        {
            error = null;
            var list = pso.FindProperty("fadeEffects");
            if (list == null || list.arraySize == 0) return true;

            for (int i = 0; i < list.arraySize; i++)
            {
                var spec = list.GetArrayElementAtIndex(i).managedReferenceValue as CardEffectSpec;
                if (spec == null) continue;
                if (System.Array.IndexOf(FadeEffectsAuthoring.NotOnFade, spec.GetType()) >= 0)
                {
                    error = $"fadeEffects[{i}]: {spec.GetType().Name} does nothing when the card fades " +
                            "(the song is over). Remove it.";
                    return false;
                }
                if (FadeEffectsAuthoring.TryGetTarget(spec, out var tt, out _) &&
                    (tt == ActionTargetType.Musician || tt == ActionTargetType.AudienceCharacter))
                {
                    error = $"fadeEffects[{i}]: targetType {tt} needs a chosen target, and nobody chooses " +
                            "when a card fades. Use All*, Random*, AudienceTall or Self.";
                    return false;
                }
            }

            bool ethereal = dto.keywords != null && System.Array.Exists(dto.keywords,
                k => string.Equals(k?.Trim(), "Ethereal", System.StringComparison.OrdinalIgnoreCase));
            if (!ethereal)
                Debug.LogWarning($"[ETEREA] '{dto.id}': fadeEffects without the Ethereal keyword never fire.");
            else
                Debug.Log($"[ETEREA] '{dto.id}': imported {list.arraySize} fade effect(s).");
            return true;
        }

        private static void AddManagedEffect(SerializedProperty effectsListProp, CardEffectSpec instance)
        {
            int idx = effectsListProp.arraySize;
            effectsListProp.InsertArrayElementAtIndex(idx);
            var el = effectsListProp.GetArrayElementAtIndex(idx);
            el.managedReferenceValue = instance;
        }

        private static bool TryResolveStatusEffectFromKey(
    StatusEffectCatalogueSO catalogue,
    string key,
    out StatusEffectSO status,
    out string err)
        {
            status = null;
            err = null;

            if (catalogue == null)
            {
                err = "StatusCatalogue is null.";
                return false;
            }

            key = NormalizeStatusLookupKey(key);
            if (string.IsNullOrWhiteSpace(key))
            {
                err = "statusKey is empty.";
                return false;
            }

            // 1) NEW: canonical path — resolve by StatusKey via catalogue index
            // (Esto requiere que StatusEffectCatalogueSO.TryGetByKey sea robusto/case-insensitive; lo veremos en el siguiente paso.)
            if (catalogue.TryGetByKey(key, out status) && status != null)
                return true;

            // 2) LEGACY FALLBACK: DisplayName / asset.name
            StatusEffectSO firstMatch = null;
            int matchCount = 0;

            foreach (var se in catalogue.Effects)
            {
                if (se == null) continue;

                if (string.Equals(se.DisplayName, key, System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(se.name, key, System.StringComparison.OrdinalIgnoreCase))
                {
                    matchCount++;
                    if (firstMatch == null) firstMatch = se;
                }
            }

            if (firstMatch == null)
            {
                err = $"No StatusEffectSO found in catalogue for statusKey '{key}'. " +
                      $"Tried StatusKey first, then DisplayName/asset.name fallback.";
                return false;
            }

            // Warning: se resolvió por ruta legacy (frágil)
            Debug.LogWarning(
                $"[CardEditorWindow] JSON import: '{key}' resolved via legacy name match (DisplayName/asset.name). " +
                $"Prefer using StatusKey='{firstMatch.StatusKey}' in JSON.");

            if (matchCount > 1)
            {
                Debug.LogWarning(
                    $"[CardEditorWindow] Legacy name '{key}' matched {matchCount} StatusEffectSO assets. " +
                    "Using the first match. Prefer StatusKey to avoid ambiguity.");
            }

            status = firstMatch;
            return true;
        }


        private static string NormalizeStatusLookupKey(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        private void ApplyActionJson(SerializedObject pso, ActionJson aj)
        {
            if (pso == null || aj == null) return;

            // actionTiming (enum by name)
            SetEnumByName(pso, "actionTiming", aj.actionTiming);

            // conditions
            var conditionsProp = pso.FindProperty("conditions");
            if (conditionsProp != null)
            {
                conditionsProp.arraySize = 0;

                if (aj.conditions != null)
                {
                    for (int i = 0; i < aj.conditions.Length; i++)
                    {
                        var c = aj.conditions[i];

                        conditionsProp.InsertArrayElementAtIndex(i);
                        var el = conditionsProp.GetArrayElementAtIndex(i);

                        var typeProp = el.FindPropertyRelative("cardConditionType");
                        if (typeProp != null)
                        {
                            if (!string.IsNullOrWhiteSpace(c?.type))
                            {
                                SetEnumByName(typeProp, c.type);
                            }
                            else if (c != null && c.typeIndex >= 0)
                            {
                                typeProp.enumValueIndex =
                                    Mathf.Clamp(c.typeIndex, 0, typeProp.enumNames.Length - 1);
                            }
                        }

                        var valueProp = el.FindPropertyRelative("conditionValue");
                        if (valueProp != null)
                            valueProp.floatValue = c != null ? c.value : 0f;
                    }
                }
            }

            // Legacy field: ActionJson.actions is deprecated and intentionally ignored.
            // (ActionCardPayload no longer has an "actions" list; author card gameplay via root-level "effects" instead.)
            if (aj.actions != null && aj.actions.Length > 0)
            {
                Debug.LogWarning(
                    "[CardEditorWindow] JSON import: 'action.actions' is deprecated and ignored. " +
                    "Use root 'effects' (CardEffects) instead.");
            }
        }

        private void ApplyCompositionJson(SerializedObject pso, CompositionJson cj)
        {
            if (cj == null) return;

            // primaryKind (enum by name)
            SetEnumByName(pso, "primaryKind", cj.primaryKind);

            // trackAction
            var trackProp = pso.FindProperty("trackAction");
            if (trackProp != null)
            {
                SetEnumByName(trackProp.FindPropertyRelative("role"), cj.trackAction?.role);

                var styleProp = trackProp.FindPropertyRelative("styleBundle");
                if (styleProp != null)
                {
                    var raw = cj.trackAction?.styleBundle;
                    var resolved = LoadAssetByPathOrGuid(raw);
                    if (resolved == null && !string.IsNullOrWhiteSpace(raw))
                        Debug.LogWarning($"[CardImport] trackAction.styleBundle '{raw}' did not resolve to an asset — " +
                                         $"Track card will be bundle-less (augment-only, will not create a track). " +
                                         $"Check the path/casing or assign the bundle manually.");
                    styleProp.objectReferenceValue = resolved;
                }
            }

            // partAction
            var partProp = pso.FindProperty("partAction");
            if (partProp != null)
            {
                SetEnumByName(partProp.FindPropertyRelative("action"), cj.partAction?.action);

                var labelProp = partProp.FindPropertyRelative("customLabel");
                if (labelProp != null) labelProp.stringValue = cj.partAction?.customLabel;

                var musicianIdProp = partProp.FindPropertyRelative("musicianId");
                if (musicianIdProp != null) musicianIdProp.stringValue = cj.partAction?.musicianId;
            }

            // modifierEffects (asset refs)
            var effectsProp = pso.FindProperty("modifierEffects");
            if (effectsProp != null)
            {
                effectsProp.arraySize = 0;

                if (cj.modifierEffects != null)
                {
                    for (int i = 0; i < cj.modifierEffects.Length; i++)
                    {
                        var obj = LoadAssetByPathOrGuid(cj.modifierEffects[i]);
                        if (obj == null) continue;

                        int idx = effectsProp.arraySize;
                        effectsProp.InsertArrayElementAtIndex(idx);
                        effectsProp.GetArrayElementAtIndex(idx).objectReferenceValue = obj;
                    }
                }

                // CE-L1 B3: name-resolved modifier effects (resolved + hard-validated
                // in TryStageCardFromDto; by this point every entry exists and is unique).
                if (_stagedResolvedModifierEffects != null)
                {
                    for (int i = 0; i < _stagedResolvedModifierEffects.Length; i++)
                    {
                        if (_stagedResolvedModifierEffects[i] == null) continue;

                        int idx = effectsProp.arraySize;
                        effectsProp.InsertArrayElementAtIndex(idx);
                        effectsProp.GetArrayElementAtIndex(idx).objectReferenceValue =
                            _stagedResolvedModifierEffects[i];
                    }
                }
            }
        }

        /// <summary>
        /// Resolve PartEffect asset NAMES to assets by exact case-insensitive
        /// match over every PartEffect in the project (CE-L1 B3). All-or-nothing:
        /// a missing name fails with the available list, a name matching two or
        /// more assets fails as ambiguous. Never skips an entry silently.
        /// </summary>
        private static bool TryResolveModifierEffectNames(
            string[] names, out PartEffect[] resolved, out string error)
        {
            resolved = null;
            error = null;

            // Scan once: name -> assets (a name may collide across folders).
            var byName = new System.Collections.Generic.Dictionary<
                string, System.Collections.Generic.List<PartEffect>>(
                System.StringComparer.OrdinalIgnoreCase);
            var allNames = new System.Collections.Generic.List<string>();

            foreach (var guid in AssetDatabase.FindAssets("t:PartEffect"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<PartEffect>(path);
                if (asset == null) continue;

                if (!byName.TryGetValue(asset.name, out var list))
                {
                    list = new System.Collections.Generic.List<PartEffect>();
                    byName.Add(asset.name, list);
                    allNames.Add(asset.name);
                }
                list.Add(asset);
            }

            var output = new System.Collections.Generic.List<PartEffect>();
            foreach (var raw in names)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var name = raw.Trim();

                if (!byName.TryGetValue(name, out var matches) || matches.Count == 0)
                {
                    allNames.Sort(System.StringComparer.Ordinal);
                    error = $"modifierEffectNames: no PartEffect asset named '{name}'. " +
                            (allNames.Count == 0
                                ? "No PartEffect assets exist in the project."
                                : $"Available: {string.Join(", ", allNames)}");
                    return false;
                }

                if (matches.Count > 1)
                {
                    var paths = new System.Collections.Generic.List<string>();
                    foreach (var m in matches) paths.Add(AssetDatabase.GetAssetPath(m));
                    error = $"modifierEffectNames: name '{name}' is ambiguous — " +
                            $"{matches.Count} PartEffect assets share it: " +
                            $"{string.Join(", ", paths)}. Rename one or reference by hand.";
                    return false;
                }

                output.Add(matches[0]);
            }

            resolved = output.ToArray();
            return true;
        }

        private static void SetEnumByName(SerializedObject so, string propName, string enumName)
        {
            if (so == null || string.IsNullOrWhiteSpace(propName) || string.IsNullOrWhiteSpace(enumName))
                return;

            var p = so.FindProperty(propName);
            SetEnumByName(p, enumName);
        }

        private static void SetEnumByName(SerializedProperty p, string enumName)
        {
            if (p == null || string.IsNullOrWhiteSpace(enumName))
                return;

            if (p.propertyType != SerializedPropertyType.Enum)
                return;

            var names = p.enumNames;
            if (names == null || names.Length == 0)
                return;

            // Case-insensitive match
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], enumName, System.StringComparison.OrdinalIgnoreCase))
                {
                    p.enumValueIndex = i;
                    return;
                }
            }

            // If not found, do nothing (keep defaults).
            Debug.LogWarning($"[CardEditorWindow] Enum value '{enumName}' not found for '{p.propertyPath}'.");
        }

        private static UnityEngine.Object LoadAssetByPathOrGuid(string pathOrGuid)
        {
            if (string.IsNullOrWhiteSpace(pathOrGuid))
                return null;

            string s = pathOrGuid.Trim();

            // Accept "guid:XXXXXXXX"
            if (s.StartsWith("guid:", System.StringComparison.OrdinalIgnoreCase))
                s = s.Substring("guid:".Length).Trim();

            // Heuristic: GUIDs are 32 hex chars in Unity
            if (s.Length == 32 && System.Text.RegularExpressions.Regex.IsMatch(s, "^[0-9a-fA-F]{32}$"))
            {
                var p = AssetDatabase.GUIDToAssetPath(s);
                if (!string.IsNullOrWhiteSpace(p))
                    return AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(p);

                return null;
            }

            // Otherwise assume it's an AssetDatabase path
            return AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(s);
        }


        private static bool TryParseAcquisitionFlags(string s, out CardAcquisitionFlags flags)
        {
            flags = 0;

            if (string.IsNullOrWhiteSpace(s))
                return false;

            // Accept "A,B,C" or "A|B|C"
            var parts = s.Split(new[] { ',', '|', ';' },
                System.StringSplitOptions.RemoveEmptyEntries);
            foreach (var raw in parts)
            {
                var token = raw.Trim();

                // Small synonym support
                if (token.Equals("Rewards", System.StringComparison.OrdinalIgnoreCase) ||
                    token.Equals("Reward", System.StringComparison.OrdinalIgnoreCase))
                {
                    token = "RewardPool"; // change if your enum name differs
                }

                if (!System.Enum.TryParse<CardAcquisitionFlags>(token, true, out var one))
                    return false;

                flags |= one;
            }

            return true;
        }

        private CardPayload CreatePayloadInstance(string kind)
        {
            if (string.Equals(kind, "Action", System.StringComparison.OrdinalIgnoreCase))
                return CreateInstance<ActionCardPayload>();

            if (string.Equals(kind, "Composition", System.StringComparison.OrdinalIgnoreCase))
                return CreateInstance<CompositionCardPayload>();

            return null;
        }


        private void SaveStagedJsonToAssetsAndAddToCatalog()
        {
            if (_stagedJsonCard == null || _stagedJsonPayload == null || _loadedCatalog == null)
                return;

            // Save next to the catalog by default
            var catalogPath = AssetDatabase.GetAssetPath(_loadedCatalog);
            var folder = Path.GetDirectoryName(catalogPath) ?? "Assets";

            // Use staged id as filename
            string id = _stagedJsonCard.Id;
            if (string.IsNullOrWhiteSpace(id))
            {
                EditorUtility.DisplayDialog(
                    "Save JSON Card",
                    "Staged card has empty Id.",
                    "OK");
                return;
            }

            // --- IMPORTANT: validate entry defaults BEFORE creating assets -------------
            var flags = _stagedJsonEntryFlags;

            bool starter = (flags & CardAcquisitionFlags.StarterDeck) != 0;
            int starterCopies = starter ? Mathf.Max(1, _stagedJsonStarterCopies) : 1;

            bool unlockedByDefault = (flags & CardAcquisitionFlags.UnlockedByDefault) != 0;
            string unlockId = unlockedByDefault ? null : (_stagedJsonUnlockId?.Trim());

            if (!unlockedByDefault && string.IsNullOrWhiteSpace(unlockId))
            {
                EditorUtility.DisplayDialog(
                    "Save JSON Card",
                    "This card is not UnlockedByDefault, but Unlock Id is empty.\n\n" +
                    "Add an unlockId in JSON (entry.unlockId) " +
                    "or include UnlockedByDefault in entry.flags.",
                    "OK");
                return;
            }

            // -------------------------------------------------------------------------

            string cardPath =
                AssetDatabase.GenerateUniqueAssetPath(Path.Combine(folder, $"{id}.asset"));
            string payloadPath =
                AssetDatabase.GenerateUniqueAssetPath(Path.Combine(folder, $"{id}_Payload.asset"));

            string createdCardPath = null;
            string createdPayloadPath = null;

            try
            {
                // Create real asset instances
                var cardAsset = CreateInstance<CardDefinition>();
                var payloadAsset =
                    CreatePayloadInstance(_stagedJsonPayload is ActionCardPayload ? "Action" : "Composition");

                if (payloadAsset == null)
                {
                    DestroyImmediate(cardAsset);
                    EditorUtility.DisplayDialog(
                        "Save JSON Card",
                        "Could not create payload instance (unknown kind).",
                        "OK");
                    return;
                }

                // Copy serialized data
                EditorUtility.CopySerialized(_stagedJsonCard, cardAsset);
                EditorUtility.CopySerialized(_stagedJsonPayload, payloadAsset);

                // Create assets ON DISK
                AssetDatabase.CreateAsset(payloadAsset, payloadPath);
                createdPayloadPath = payloadPath;

                AssetDatabase.CreateAsset(cardAsset, cardPath);
                createdCardPath = cardPath;

                // Ensure card points to the saved payload asset (not staged)
                var so = new SerializedObject(cardAsset);
                var payloadProp = so.FindProperty("payload");
                if (payloadProp != null)
                {
                    payloadProp.objectReferenceValue = payloadAsset;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                // Add to catalog
                if (!MusicianCatalogService.TryAddEntry(
                        _loadedCatalog,
                        cardAsset,
                        flags,
                        starterCopies,
                        unlockId,
                        out var newIndex,
                        out var err))
                {
                    // Prevent orphaned assets if catalog add fails
                    AssetDatabase.DeleteAsset(createdCardPath);
                    AssetDatabase.DeleteAsset(createdPayloadPath);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();

                    EditorUtility.DisplayDialog(
                        "Save JSON Card",
                        "Could not add to catalog (assets were not kept):\n\n" + err,
                        "OK");
                    return;
                }

                _selectedEntryIndex = newIndex;
                Selection.activeObject = cardAsset;
                EditorGUIUtility.PingObject(cardAsset);

                EditorUtility.SetDirty(_loadedCatalog);
                EditorUtility.SetDirty(cardAsset);
                EditorUtility.SetDirty(payloadAsset);

                // CE-L1 B3 (D-CE-L1.6): consume any pending LLM field plan now that
                // the assets exist on disk — creates the role bundle and assigns the
                // resolved palette. No-op for non-LLM saves.
                ApplyLlmPlanOnSave(payloadAsset);

                // [BASS-CARD-1] Consume the inline bundle-create request now that the
                // payload asset exists on disk — mints the role-typed bundle
                // (BasslineCardConfigSO for role=Bassline) through the SAME
                // CreateAndAssignStyleBundle the wizard buttons use, then applies any
                // requested field writes. No-op for JSON without the field.
                ApplyJsonBundleCreateOnSave(payloadAsset);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                DiscardStagedJson();
                _jsonImportText = "";

                Repaint();
            }
            catch (System.Exception ex)
            {
                // Best-effort cleanup if anything failed after assets were created
                if (!string.IsNullOrEmpty(createdCardPath))
                    AssetDatabase.DeleteAsset(createdCardPath);

                if (!string.IsNullOrEmpty(createdPayloadPath))
                    AssetDatabase.DeleteAsset(createdPayloadPath);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.LogException(ex);
                EditorUtility.DisplayDialog(
                    "Save JSON Card",
                    "An exception occurred while saving JSON card.\n\nSee Console for details.",
                    "OK");
            }
        }

        // ─────────────────────────────────────────────────────────────
        // [BASS-CARD-1] Inline style-bundle creation from JSON.
        //
        // Before this, a Composition card imported from JSON could only POINT at an
        // existing TrackStyleBundleSO (trackAction.styleBundle = path or guid); it
        // could neither create one nor set any field on it. That made Bassline cards
        // unauthorable from JSON: a BasslineCardConfigSO carries no palette — only
        // articulation (chordExpression / arpeggioRate) — so there was nothing to
        // point at until someone hand-made the asset. It matters more than it used
        // to, because under BASS-1 D4=A a Track card with a NULL styleBundle no
        // longer creates a track at all, so a bundle-less bass card is inert.
        // ─────────────────────────────────────────────────────────────

        private static bool HasBundleCreateIntent(StyleBundleCreateJson s)
            => s != null && (s.requested || (s.fields != null && s.fields.Length > 0));

        private void ApplyJsonBundleCreateOnSave(CardPayload payloadAsset)
        {
            var spec = _stagedBundleCreate;
            _stagedBundleCreate = null; // consume exactly once

            if (spec == null) return;

            var comp = payloadAsset as CompositionCardPayload;
            if (comp == null)
            {
                Debug.LogWarning(
                    "[CardEditorWindow] styleBundleCreate: saved payload is not a Composition " +
                    "payload; no bundle created.");
                return;
            }

            var pso = new SerializedObject(comp);
            var trackProp = pso.FindProperty("trackAction");
            var roleProp = trackProp?.FindPropertyRelative("role");
            var styleProp = trackProp?.FindPropertyRelative("styleBundle");

            if (roleProp == null || styleProp == null)
            {
                Debug.LogWarning(
                    "[CardEditorWindow] styleBundleCreate: trackAction properties not found; " +
                    "no bundle created.");
                return;
            }

            // Reuses the wizard's minting path: correct SO type per role
            // (ResolveBundleTypeForRole), correct folder, appliesTo tagged.
            if (styleProp.objectReferenceValue == null)
                CreateAndAssignStyleBundle(roleProp, styleProp, comp);

            pso.Update();
            var bundle = styleProp.objectReferenceValue as TrackStyleBundleSO;
            if (bundle == null)
            {
                Debug.LogError(
                    "[CardEditorWindow] styleBundleCreate: bundle creation failed; " +
                    "fields NOT applied.");
                return;
            }

            ApplyBundleFields(bundle, spec.fields);
        }

        private static void ApplyBundleFields(TrackStyleBundleSO bundle, BundleFieldJson[] fields)
        {
            if (bundle == null || fields == null || fields.Length == 0) return;

            var bso = new SerializedObject(bundle);
            Undo.RecordObject(bundle, "Apply Style Bundle Fields (JSON)");

            for (int i = 0; i < fields.Length; i++)
            {
                var fld = fields[i];
                if (fld == null || string.IsNullOrWhiteSpace(fld.name)) continue;

                var p = bso.FindProperty(fld.name.Trim());
                if (p == null)
                {
                    // Loud and actionable: never silently ignore an unknown field.
                    Debug.LogError(
                        $"[CardEditorWindow] styleBundleCreate: '{bundle.GetType().Name}' has no " +
                        $"serialized field '{fld.name}'. Valid fields: " +
                        $"{string.Join(", ", ListSerializedFieldNames(bso))}");
                    continue;
                }

                if (!TryWriteSerializedValue(p, fld.value, out var err))
                    Debug.LogError(
                        $"[CardEditorWindow] styleBundleCreate: field '{fld.name}' — {err}");
            }

            bso.ApplyModifiedProperties();
            EditorUtility.SetDirty(bundle);
        }

        /// <summary>Coerce a string to the target property's type. Enums by NAME.</summary>
        private static bool TryWriteSerializedValue(
            SerializedProperty p, string raw, out string error)
        {
            error = null;
            raw = raw?.Trim();

            switch (p.propertyType)
            {
                case SerializedPropertyType.Enum:
                    {
                        var names = p.enumNames;
                        if (names != null)
                        {
                            for (int i = 0; i < names.Length; i++)
                            {
                                if (string.Equals(names[i], raw, StringComparison.OrdinalIgnoreCase))
                                {
                                    p.enumValueIndex = i;
                                    return true;
                                }
                            }
                        }

                        error = $"'{raw}' is not a valid value. Valid: " +
                                $"{string.Join(", ", names ?? Array.Empty<string>())}";
                        return false;
                    }

                case SerializedPropertyType.Integer:
                    if (int.TryParse(raw, NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out var i32))
                    {
                        p.intValue = i32;
                        return true;
                    }
                    error = $"'{raw}' is not an integer.";
                    return false;

                case SerializedPropertyType.Float:
                    if (float.TryParse(raw, NumberStyles.Float,
                            CultureInfo.InvariantCulture, out var f32))
                    {
                        p.floatValue = f32;
                        return true;
                    }
                    error = $"'{raw}' is not a number.";
                    return false;

                case SerializedPropertyType.Boolean:
                    if (bool.TryParse(raw, out var b))
                    {
                        p.boolValue = b;
                        return true;
                    }
                    error = $"'{raw}' is not true/false.";
                    return false;

                case SerializedPropertyType.String:
                    p.stringValue = raw ?? string.Empty;
                    return true;

                case SerializedPropertyType.ObjectReference:
                    {
                        var obj = LoadAssetByPathOrGuid(raw);
                        if (obj == null)
                        {
                            error = $"no asset found at path/guid '{raw}'.";
                            return false;
                        }
                        p.objectReferenceValue = obj;
                        return true;
                    }

                default:
                    error = $"unsupported property type {p.propertyType}.";
                    return false;
            }
        }

        private static List<string> ListSerializedFieldNames(SerializedObject so)
        {
            var names = new List<string>();
            var it = so.GetIterator();
            bool enterChildren = true;
            while (it.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (it.propertyPath == "m_Script") continue;
                names.Add(it.propertyPath);
            }
            return names;
        }

        private void DiscardStagedJson()
        {
            if (_stagedJsonCard != null) DestroyImmediate(_stagedJsonCard);
            if (_stagedJsonPayload != null) DestroyImmediate(_stagedJsonPayload);

            _stagedJsonCard = null;
            _stagedJsonPayload = null;

            _stagedJsonEntryFlags = CardAcquisitionFlags.UnlockedByDefault;
            _stagedJsonStarterCopies = 1;
            _stagedJsonUnlockId = null;

            _stagedResolvedModifierEffects = null; // CE-L1 B3
            _stagedBundleCreate = null;            // [BASS-CARD-1]
            ClearLlmPendingPlan();                 // CE-L1 B3 (defined in CardEditorWindow.LLM.cs)
        }
    }
}
#endif