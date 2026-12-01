// TALLER-CARTAS-1 (2026-11-30) — exports every option a card can take, for the web card workshop.
// Repo path: Assets/Scripts/Cards/Editor/CardOptionsExporter.cs
//
// The enum alphabets, status keys, modifier effects and palettes come from
// CardLLMVocabularyBuilder.Build(): the SAME snapshot the LLM path validates against, which is
// what the JSON importer resolves. One source, so the web page cannot offer an option the
// importer rejects. The effect-type table below mirrors the if/else in
// CardEditorWindow.JsonImport (fields + per-type targetType defaults); every CardEffectSpec
// subclass without a row is reported in "warnings" so drift is visible.
// Editor-only, read-only on the game data.

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using ALWTTT.Cards.Effects;
using ALWTTT.Cards.LLMAuthoring;
using ALWTTT.Data;
using ALWTTT.Enums;
using ALWTTT.Musicians;
using ALWTTT.Status;

using UnityEditor;
using UnityEngine;

namespace ALWTTT.Cards.Editor
{
    public static class CardOptionsExporter
    {
        public const string ExportPath = "Docs/catalogo/opciones_cartas.json";

        // Folders whose sprites count as card illustrations (frames, labels and symbols do not).
        private static readonly string[] IllustrationRoots =
        {
            "Assets/Art/Cards/Composicion",
            "Assets/Resources/Sprites/Cards/Images"
        };

        [MenuItem("ALWTTT/Catálogo/Exportar opciones de cartas")]
        public static void Export()
        {
            var registries = FindRegistries();
            var vocab = CardLLMVocabularyBuilder.Build(registries);
            var es = LoadGlossary("es");

            var file = new OptionsJson
            {
                schemaVersion = 2,   // [ETEREA-1 / 3e] 2 = fadeRules + cards[].fadeEffects
                exportedAt = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"),
                enums = new EnumsJson
                {
                    kind = vocab.CardKinds.ToArray(),
                    performerRule = vocab.PerformerRules.ToArray(),
                    musicianType = vocab.MusicianTypes.ToArray(),
                    cardType = vocab.CardTypes.ToArray(),
                    rarity = vocab.Rarities.ToArray(),
                    audioType = vocab.AudioTypes.ToArray(),
                    keywords = vocab.SpecialKeywords.ToArray(),
                    targetType = vocab.ActionTargetTypes.ToArray(),
                    actionTiming = vocab.ActionTimings.ToArray(),
                    trackRole = vocab.TrackRoles.ToArray(),
                    primaryKind = vocab.PrimaryKinds.ToArray(),
                    partAction = vocab.PartActionKinds.ToArray(),
                    acquisitionFlags = vocab.AcquisitionFlags.ToArray(),
                    timeSignature = vocab.TimeSignatures.ToArray()
                },
                effectTypes = BuildEffectTypes(),
                // [ETEREA-1 / 3e] D5=A, the same rule the importer enforces (ValidateFadeEffectsJson).
                fadeRules = new FadeRulesJson
                {
                    keyword = SpecialKeywords.Ethereal.ToString(),
                    allowedTargets = vocab.ActionTargetTypes
                        .Where(t => t != ActionTargetType.AudienceCharacter.ToString() && t != ActionTargetType.Musician.ToString()
                                    && t != ActionTargetType.AudienceLeader.ToString())   // audience-side only: cards do not resolve it
                        .ToArray(),
                    notAllowedTypes = FadeEffectsAuthoring.NotOnFade
                        .Select(t => t.Name.EndsWith("Spec") ? t.Name.Substring(0, t.Name.Length - 4) : t.Name).ToArray(),
                    note = "Run if the card is still in hand when the song ends (Ethereal only). Nobody chooses a target."
                },
                modifierEffects = vocab.ModifierEffectNames.ToArray(),
                palettes = new PalettesJson
                {
                    rhythm = vocab.RhythmPalettes.Select(ToPalette).ToArray(),
                    backing = vocab.BackingPalettes.Select(ToPalette).ToArray()
                }
            };

            var warnings = new List<string>();
            if (registries == null)
                warnings.Add("No ALWTTTProjectRegistriesSO found: statuses come from a project scan.");

            file.statuses = BuildStatuses(registries, vocab.StatusKeys, es);
            file.musicians = BuildMusicians();
            file.illustrations = BuildIllustrations();
            // Card text goes through GameText, which reads TooltipManager's glossary at runtime.
            // In the editor there is no manager: hand it the "es" glossary for this export only.
            ALWTTT.Tooltips.GameText.SetEditorFallback(es);
            try { file.cards = BuildCards(es, warnings); }
            finally { ALWTTT.Tooltips.GameText.SetEditorFallback(null); }
            file.styleBundles = BuildStyleBundles();
            warnings.AddRange(CheckEffectCoverage(file.effectTypes));
            file.warnings = warnings.ToArray();

            Directory.CreateDirectory(Path.GetDirectoryName(ExportPath));
            File.WriteAllText(ExportPath, JsonUtility.ToJson(file, true), new System.Text.UTF8Encoding(false));

            Debug.Log($"[TALLER-CARTAS-1] Opciones exportadas a {ExportPath}: " +
                      $"{file.effectTypes.Length} tipos de efecto, {file.statuses.Length} estados, " +
                      $"{file.musicians.Length} músicos, {file.illustrations.Length} ilustraciones, " +
                      $"{file.cards.Length} cartas, {file.styleBundles.Length} estilos, {file.warnings.Length} aviso(s). Avísale a Claude.");
            foreach (var w in warnings) Debug.LogWarning("[TALLER-CARTAS-1] " + w);
        }

        // ── Effect types: mirror of CardEditorWindow.JsonImport ─────────────────────────

        private static EffectTypeJson[] BuildEffectTypes()
        {
            var both = new[] { "Action", "Composition" };
            return new[]
            {
                new EffectTypeJson { type = "ApplyStatusEffect", spec = nameof(ApplyStatusEffectSpec), appliesTo = both,
                    fields = new[] {
                        Field("statusKey", "ref", source: "statuses", required: true),
                        Field("targetType", "enum", source: "targetType", def: "Self"),
                        Field("stacksDelta", "int", def: "1"),
                        Field("delay", "float", def: "0", min: "0") } },
                new EffectTypeJson { type = "ModifyVibe", spec = nameof(ModifyVibeSpec), appliesTo = both,
                    fields = new[] {
                        Field("targetType", "enum", source: "targetType", def: "AllAudienceCharacters"),
                        Field("amount", "int", def: "1") } },
                new EffectTypeJson { type = "ModifyStress", spec = nameof(ModifyStressSpec), appliesTo = both,
                    fields = new[] {
                        Field("targetType", "enum", source: "targetType", def: "Self"),
                        Field("amount", "int", def: "1") } },
                new EffectTypeJson { type = "DrawCards", spec = nameof(DrawCardsSpec), appliesTo = both,
                    fields = new[] { Field("count", "int", def: "1", min: "0") } },
                new EffectTypeJson { type = "AddInspirationPerLoop", spec = nameof(AddInspirationPerLoopSpec),
                    appliesTo = new[] { "Composition" },
                    note = "Track cards only: inspiration per loop while the part plays.",
                    fields = new[] { Field("amount", "int", def: "1", min: "1") } },
                new EffectTypeJson { type = "RevealPreferences", spec = nameof(RevealPreferencesSpec), appliesTo = both,
                    note = "Info only: reveals what the target audience likes.",
                    fields = new[] { Field("targetType", "enum", source: "targetType", def: "AudienceCharacter") } },
                new EffectTypeJson { type = "GrantBonusLoop", spec = nameof(GrantBonusLoopSpec), appliesTo = both,
                    note = "The cost lives on the card (resourceCostStatusKey / resourceCostAmount).",
                    fields = new[] { Field("soloOverBonusLoop", "bool", def: "true") } }
            };
        }

        private static FieldJson Field(string name, string kind, string source = "", string def = "",
            string min = "", bool required = false)
            => new FieldJson { name = name, kind = kind, source = source, @default = def, min = min, required = required };

        private static IEnumerable<string> CheckEffectCoverage(EffectTypeJson[] rows)
        {
            var covered = new HashSet<string>(rows.Select(r => r.spec));
            foreach (var t in TypeCache.GetTypesDerivedFrom<CardEffectSpec>())
                if (!t.IsAbstract && !covered.Contains(t.Name))
                    yield return $"CardEffectSpec without a row in the web workshop: {t.Name} (the importer may not support it either).";
        }

        // ── Statuses ────────────────────────────────────────────────────────────────────

        private static StatusJson[] BuildStatuses(ALWTTTProjectRegistriesSO registries,
            IReadOnlyList<string> keys, ConceptGlossarySO es)
        {
            var musiciansKeys = CatalogueKeys(registries?.StatusCatalogueMusicians);
            var audienceKeys = CatalogueKeys(registries?.StatusCatalogueAudience);

            var byKey = new Dictionary<string, StatusEffectSO>();
            foreach (var guid in AssetDatabase.FindAssets("t:StatusEffectSO"))
            {
                var so = AssetDatabase.LoadAssetAtPath<StatusEffectSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (so != null && !string.IsNullOrWhiteSpace(so.StatusKey) && !byKey.ContainsKey(so.StatusKey))
                    byKey[so.StatusKey] = so;
            }

            var list = new List<StatusJson>();
            foreach (var key in keys)
            {
                byKey.TryGetValue(key, out var so);
                var s = new StatusJson
                {
                    key = key,
                    devLabel = so != null ? so.DisplayName : "",
                    catalogue = musiciansKeys.Contains(key) && audienceKeys.Contains(key) ? "Both"
                              : musiciansKeys.Contains(key) ? "Musicians"
                              : audienceKeys.Contains(key) ? "Audience" : "",
                    isBuff = so != null && so.IsBuff,
                    stacking = so != null ? so.Stacking.ToString() : "",
                    decay = so != null ? so.Decay.ToString() : "",
                    iconPath = so != null && so.IconSprite != null ? AssetDatabase.GetAssetPath(so.IconSprite) : ""
                };
                if (es != null && es.TryGet(key, out var e))
                {
                    s.name = e.DisplayName;
                    s.description = StripRich(e.Description);
                }
                list.Add(s);
            }
            return list.ToArray();
        }

        private static HashSet<string> CatalogueKeys(StatusEffectCatalogueSO catalogue)
        {
            var set = new HashSet<string>();
            if (catalogue?.Effects == null) return set;
            foreach (var se in catalogue.Effects)
                if (se != null && !string.IsNullOrWhiteSpace(se.StatusKey)) set.Add(se.StatusKey);
            return set;
        }

        // ── Musicians ───────────────────────────────────────────────────────────────────

        private static MusicianJson[] BuildMusicians()
        {
            var list = new List<MusicianJson>();
            foreach (var guid in AssetDatabase.FindAssets("t:MusicianCharacterData"))
            {
                var m = AssetDatabase.LoadAssetAtPath<MusicianCharacterData>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null) continue;
                list.Add(new MusicianJson
                {
                    type = m.CharacterType.ToString(),
                    characterId = m.CharacterId,
                    displayName = m.CharacterName,
                    color = "#" + ColorUtility.ToHtmlStringRGB(m.IdentityColor),
                    defaultCardSpritePath = m.DefaultCardSprite != null ? AssetDatabase.GetAssetPath(m.DefaultCardSprite) : ""
                });
            }
            return list.OrderBy(m => m.type).ThenBy(m => m.characterId).ToArray();
        }

        // ── Illustrations ───────────────────────────────────────────────────────────────

        private static IllustrationJson[] BuildIllustrations()
        {
            var roots = IllustrationRoots.Where(AssetDatabase.IsValidFolder).ToArray();
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", roots))
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));

            // Plus any sprite a card already uses, wherever it lives.
            foreach (var guid in AssetDatabase.FindAssets("t:CardDefinition"))
            {
                var c = AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (c != null && c.CardSprite != null) paths.Add(AssetDatabase.GetAssetPath(c.CardSprite));
            }

            var list = new List<IllustrationJson>();
            foreach (var path in paths)
            {
                // Same load the importer does (cardSpritePath): skip anything it could not resolve.
                if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null) continue;
                var dir = Path.GetDirectoryName(path).Replace('\\', '/');
                var root = IllustrationRoots.FirstOrDefault(r => dir.StartsWith(r));
                list.Add(new IllustrationJson
                {
                    path = path,
                    name = Path.GetFileNameWithoutExtension(path),
                    group = root != null ? (dir.Length > root.Length ? dir.Substring(root.Length + 1) : Path.GetFileName(root)) : dir
                });
            }
            return list.ToArray();
        }

        // ── Existing cards (for decks) ──────────────────────────────────────────────────

        private static CardJson[] BuildCards(ConceptGlossarySO es, List<string> warnings)
        {
            var list = new List<CardJson>();
            foreach (var guid in AssetDatabase.FindAssets("t:CardDefinition"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var c = AssetDatabase.LoadAssetAtPath<CardDefinition>(path);
                if (c == null || string.IsNullOrWhiteSpace(c.Id)) continue;

                var j = new CardJson
                {
                    id = c.Id,
                    displayName = c.DisplayName,
                    assetPath = path,
                    kind = c.IsComposition ? "Composition" : c.IsAction ? "Action" : "",
                    performerRule = c.PerformerRule.ToString(),
                    musicianType = c.FixedPerformerType.ToString(),
                    cardType = c.CardType.ToString(),
                    rarity = c.Rarity.ToString(),
                    inspirationCost = c.InspirationCost,
                    inspirationGenerated = c.InspirationGenerated,
                    isFinisher = c.IsFinisher,
                    isTest = path.StartsWith("Assets/Dev/"),
                    spritePath = c.CardSprite != null ? AssetDatabase.GetAssetPath(c.CardSprite) : "",
                    // The full config, so the workshop can open a game card as a worked example.
                    audioType = c.AudioType.ToString(),
                    exhaustAfterPlay = c.ExhaustAfterPlay,
                    resourceCostStatusKey = c.ResourceCostStatusKey ?? "",
                    resourceCostAmount = c.ResourceCostAmount,
                    keywords = c.Keywords != null ? c.Keywords.Select(k => k.ToString()).ToArray() : new string[0],
                    effects = c.Payload?.Effects != null ? c.Payload.Effects.Where(e => e != null).Select(ToEffectRow).ToArray() : new EffectRowJson[0],
                    fadeEffects = c.Payload?.FadeEffects != null ? c.Payload.FadeEffects.Where(e => e != null).Select(ToEffectRow).ToArray() : new EffectRowJson[0]
                };
                if (es != null && es.TryGetCardName(c.Id, out var nameEs) && !string.IsNullOrWhiteSpace(nameEs))
                    j.nameEs = nameEs;
                if (c.CompositionPayload != null)
                {
                    j.primaryKind = c.CompositionPayload.PrimaryKind.ToString();
                    var ta = c.CompositionPayload.TrackAction;
                    j.trackRole = ta != null ? ta.role.ToString() : "";
                    j.styleBundlePath = ta != null && ta.styleBundle != null ? AssetDatabase.GetAssetPath(ta.styleBundle) : "";
                    j.modifierEffectNames = c.CompositionPayload.ModifierEffects != null
                        ? c.CompositionPayload.ModifierEffects.Where(m => m != null).Select(m => m.name).ToArray() : new string[0];
                }
                try { j.text = StripRich(c.GetDetailDescription()); }
                catch (Exception ex) { warnings.Add($"Card '{c.Id}': no description ({ex.GetType().Name})."); }
                list.Add(j);
            }
            return list.OrderBy(c => c.kind).ThenBy(c => c.id, StringComparer.Ordinal).ToArray();
        }

        // Same field names the importer reads (effects[i] in CardJsonImport).
        private static EffectRowJson ToEffectRow(CardEffectSpec e)
        {
            switch (e)
            {
                case ApplyStatusEffectSpec a: return new EffectRowJson { type = "ApplyStatusEffect", statusKey = a.status != null ? a.status.StatusKey : "", targetType = a.targetType.ToString(), stacksDelta = a.stacksDelta, delay = a.delay };
                case ModifyVibeSpec v: return new EffectRowJson { type = "ModifyVibe", targetType = v.targetType.ToString(), amount = v.amount };
                case ModifyStressSpec st: return new EffectRowJson { type = "ModifyStress", targetType = st.targetType.ToString(), amount = st.amount };
                case DrawCardsSpec d: return new EffectRowJson { type = "DrawCards", count = d.count };
                case AddInspirationPerLoopSpec ip: return new EffectRowJson { type = "AddInspirationPerLoop", amount = ip.amountPerLoop };
                case RevealPreferencesSpec r: return new EffectRowJson { type = "RevealPreferences", targetType = r.targetType.ToString() };
                case GrantBonusLoopSpec g: return new EffectRowJson { type = "GrantBonusLoop", soloOverBonusLoop = g.soloOverBonusLoop };
                default: return new EffectRowJson { type = e.GetType().Name };
            }
        }

        // ── Style bundles (Track cards need one to create a track: BASS-1 D4=A) ─────────
        // Hand-authored palette intent is ignored by the importer (only the LLM plan applies
        // it), so the web workshop points trackAction.styleBundle at an existing bundle.

        private static StyleBundleJson[] BuildStyleBundles()
        {
            var byPath = new SortedDictionary<string, StyleBundleJson>(StringComparer.Ordinal);
            foreach (var guid in AssetDatabase.FindAssets("t:TrackStyleBundleSO"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var so = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
                if (so == null) continue;
                byPath[path] = new StyleBundleJson { path = path, name = so.name, bundleType = so.GetType().Name };
            }

            var roles = new Dictionary<string, HashSet<string>>();
            var users = new Dictionary<string, List<string>>();
            foreach (var guid in AssetDatabase.FindAssets("t:CardDefinition"))
            {
                var c = AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var t = c?.CompositionPayload?.TrackAction;
                if (t == null || t.styleBundle == null) continue;
                var path = AssetDatabase.GetAssetPath(t.styleBundle);
                if (!byPath.ContainsKey(path))
                    byPath[path] = new StyleBundleJson { path = path, name = t.styleBundle.name, bundleType = t.styleBundle.GetType().Name };
                if (!roles.TryGetValue(path, out var r)) roles[path] = r = new HashSet<string>();
                r.Add(t.role.ToString());
                if (!users.TryGetValue(path, out var u)) users[path] = u = new List<string>();
                u.Add(c.Id);
            }

            foreach (var kv in byPath)
            {
                kv.Value.roles = roles.TryGetValue(kv.Key, out var r) ? r.OrderBy(x => x).ToArray() : new string[0];
                kv.Value.usedBy = users.TryGetValue(kv.Key, out var u) ? u.OrderBy(x => x).ToArray() : new string[0];
            }
            return byPath.Values.ToArray();
        }

        // ── Helpers ─────────────────────────────────────────────────────────────────────

        private static ALWTTTProjectRegistriesSO FindRegistries()
        {
            var r = ALWTTTProjectRegistriesSO.FindInResources();
            if (r != null) return r;
            var guids = AssetDatabase.FindAssets("t:ALWTTTProjectRegistriesSO");
            return guids.Length > 0
                ? AssetDatabase.LoadAssetAtPath<ALWTTTProjectRegistriesSO>(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
        }

        private static ConceptGlossarySO LoadGlossary(string lang)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:ConceptGlossarySO"))
            {
                var g = AssetDatabase.LoadAssetAtPath<ConceptGlossarySO>(AssetDatabase.GUIDToAssetPath(guid));
                if (g != null && string.Equals(g.LanguageCode, lang, StringComparison.OrdinalIgnoreCase))
                {
                    g.BuildIndex();
                    return g;
                }
            }
            return null;
        }

        private static string StripRich(string s)
            => string.IsNullOrEmpty(s) ? "" : Regex.Replace(s, "<[^>]+>", "").Trim();

        private static PaletteJson ToPalette(PaletteDescriptor d) => new PaletteJson
        {
            displayName = d.DisplayName,
            notes = d.Notes ?? "",
            timeSignatures = d.Entries.Select(e => e.TimeSignature.ToString()).Distinct().ToArray()
        };

        // ── DTOs (JsonUtility) ──────────────────────────────────────────────────────────

        [Serializable] private class OptionsJson
        {
            public int schemaVersion; public string exportedAt;
            public EnumsJson enums; public EffectTypeJson[] effectTypes; public FadeRulesJson fadeRules;
            public StatusJson[] statuses; public MusicianJson[] musicians;
            public IllustrationJson[] illustrations; public string[] modifierEffects;
            public PalettesJson palettes; public CardJson[] cards; public StyleBundleJson[] styleBundles;
            public string[] warnings;
        }

        [Serializable] private class EnumsJson
        {
            public string[] kind, performerRule, musicianType, cardType, rarity, audioType, keywords,
                targetType, actionTiming, trackRole, primaryKind, partAction, acquisitionFlags, timeSignature;
        }

        [Serializable] private class EffectTypeJson
        {
            public string type; public string spec; public string[] appliesTo; public string note = "";
            public FieldJson[] fields;
        }

        [Serializable] private class FieldJson
        {
            public string name, kind, source, @default, min; public bool required;
        }

        [Serializable] private class StatusJson
        {
            public string key, name = "", description = "", devLabel, catalogue, stacking, decay, iconPath;
            public bool isBuff;
        }

        [Serializable] private class MusicianJson
        {
            public string type, characterId, displayName, color, defaultCardSpritePath;
        }

        [Serializable] private class StyleBundleJson
        {
            public string path, name, bundleType; public string[] roles, usedBy;
        }

        [Serializable] private class IllustrationJson { public string path, name, group; }

        [Serializable] private class PalettesJson { public PaletteJson[] rhythm, backing; }

        [Serializable] private class PaletteJson { public string displayName, notes; public string[] timeSignatures; }

        [Serializable] private class CardJson
        {
            public string id, displayName, nameEs = "", assetPath, kind, performerRule, musicianType,
                cardType, rarity, primaryKind = "", trackRole = "", styleBundlePath = "", spritePath, text = "";
            public int inspirationCost, inspirationGenerated;
            public bool isFinisher, isTest;
            public string audioType = "", resourceCostStatusKey = "";
            public int resourceCostAmount;
            public bool exhaustAfterPlay;
            public string[] keywords = new string[0], modifierEffectNames = new string[0];
            public EffectRowJson[] effects = new EffectRowJson[0];
            public EffectRowJson[] fadeEffects = new EffectRowJson[0];   // [ETEREA-1 / 3e]
        }

        [Serializable] private class FadeRulesJson
        {
            public string keyword, note; public string[] allowedTargets, notAllowedTypes;
        }

        [Serializable] private class EffectRowJson
        {
            public string type, statusKey = "", targetType = "";
            public int stacksDelta, amount, count;
            public float delay;
            public bool soloOverBonusLoop;
        }
    }
}
#endif
