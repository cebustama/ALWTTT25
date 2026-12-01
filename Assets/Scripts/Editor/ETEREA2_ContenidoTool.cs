#if UNITY_EDITOR
using ALWTTT.Actions;
using ALWTTT.Cards;
using ALWTTT.Cards.Effects;
using ALWTTT.Data;
using ALWTTT.Enums;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.EditorTools
{
    /// <summary>
    /// [ETEREA-2 / D5, D5b] "ALWTTT ▸ Sesiones ▸ ETEREA-2 ▸ Crear Abucheo y dárselo a El jefe". One
    /// pass, shown before it writes, re-runnable (same assets, same action):
    ///   1. Creates the status card Abucheo (id abucheo) outside any musician catalogue:
    ///      Ethereal, costs 2 Inspiration, no effect when played and exhausts (D5c, 2026-12-01:
    ///      paying is the way out); when it fades, +5 Stress to a random musician.
    ///   2. El jefe (big_guy): his special attack Boo (ab_boo, the one with the "ataque jefe"
    ///      cut-in) gains a second action, AddCardToDeck: 1 Abucheo to the hand. The Stress hit,
    ///      the cut-in and the shouts stay as they were.
    /// The card illustration is whatever cardSprite the card already has (set it once in the
    /// Inspector); a new card borrows the boss's own sprite until then.
    /// Unity writes the .meta files. Undo: git checkout on Big Guy.asset and delete the folder.
    /// </summary>
    public static class ETEREA2ContenidoTool
    {
        const string Folder = "Assets/Resources/Data/Cards/Publico";
        const string CardPath = Folder + "/abucheo.asset";
        const string PayloadPath = Folder + "/abucheo_Payload.asset";
        const string BossPath = "Assets/Resources/Data/Characters/Audience/Big Guy.asset";
        const string SpriteFallbackCard = "Assets/Dev/TestCards/ETEREA-1/test_ethereal.asset";
        const string ArtPath = "Assets/Art/Cards/Publico/abucheo.png";   // Matias's "neutral5", cropped to the painting

        const string CardId = "abucheo";
        const string AbilityId = "ab_boo";
        const int FadeStress = 5;
        const int PlayCost = 2;

        [MenuItem("ALWTTT/Sesiones/ETEREA-2 ▸ Crear Abucheo y dárselo a El jefe")]
        public static void Apply()
        {
            var boss = AssetDatabase.LoadAssetAtPath<AudienceCharacterData>(BossPath);
            if (boss == null)
            {
                EditorUtility.DisplayDialog("ETEREA-2", "Falta este asset:\n" + BossPath, "OK");
                return;
            }

            bool exists = AssetDatabase.LoadAssetAtPath<CardDefinition>(CardPath) != null;
            string msg =
                (exists ? "• Abucheo ya existe: se reescriben sus campos (la ilustración se respeta).\n"
                        : $"• Crear la carta Abucheo en {Folder}.\n") +
                $"  Etérea, cuesta {PlayCost} de Inspiración y se agota al jugarla; al desvanecerse, " +
                $"+{FadeStress} de Stress a un músico al azar.\n" +
                "• El jefe: su ataque «¡BBUUU!» (ab_boo), además del Stress, mete 1 Abucheo en tu mano.";
            if (!EditorUtility.DisplayDialog("ETEREA-2 · Abucheo", msg, "Aplicar", "Cancelar")) return;

            var card = CreateOrUpdateCard(boss);
            string abilityLog = EnsureAction(boss, card);

            AssetDatabase.SaveAssets();
            Debug.Log($"[ETEREA-2] Contenido aplicado: carta '{CardId}' en {CardPath} · {abilityLog}");
            Selection.activeObject = card;
            EditorGUIUtility.PingObject(card);
        }

        static CardDefinition CreateOrUpdateCard(AudienceCharacterData boss)
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Resources/Data/Cards", "Publico");

            var payload = AssetDatabase.LoadAssetAtPath<ActionCardPayload>(PayloadPath);
            if (payload == null)
            {
                payload = ScriptableObject.CreateInstance<ActionCardPayload>();
                AssetDatabase.CreateAsset(payload, PayloadPath);
            }
            var ps = new SerializedObject(payload);
            ps.FindProperty("effects").ClearArray();
            var fade = ps.FindProperty("fadeEffects");
            fade.ClearArray();
            fade.InsertArrayElementAtIndex(0);
            fade.GetArrayElementAtIndex(0).managedReferenceValue =
                new ModifyStressSpec { targetType = ActionTargetType.RandomMusician, amount = FadeStress };
            ps.ApplyModifiedPropertiesWithoutUndo();

            var card = AssetDatabase.LoadAssetAtPath<CardDefinition>(CardPath);
            if (card == null)
            {
                card = ScriptableObject.CreateInstance<CardDefinition>();
                AssetDatabase.CreateAsset(card, CardPath);
            }
            var cs = new SerializedObject(card);
            cs.FindProperty("id").stringValue = CardId;
            cs.FindProperty("displayName").stringValue = "Boo";   // developer label; players read the glossary
            cs.FindProperty("performerRule").intValue = (int)CardPerformerRule.AnyMusician;
            cs.FindProperty("musicianCharacterType").intValue = (int)MusicianCharacterType.None;
            cs.FindProperty("inspirationCost").intValue = PlayCost;
            cs.FindProperty("inspirationGenerated").intValue = 0;
            cs.FindProperty("exhaustAfterPlay").boolValue = true;   // played = gone, not back in the discard pile
            cs.FindProperty("payload").objectReferenceValue = payload;

            var sprite = cs.FindProperty("cardSprite");
            var art = LoadArt();
            if (art != null) sprite.objectReferenceValue = art;
            else if (sprite.objectReferenceValue == null) sprite.objectReferenceValue = FindSprite(boss);

            var kw = cs.FindProperty("keywords");
            kw.ClearArray();
            kw.InsertArrayElementAtIndex(0);
            kw.GetArrayElementAtIndex(0).intValue = (int)SpecialKeywords.Ethereal;
            kw.InsertArrayElementAtIndex(1);
            kw.GetArrayElementAtIndex(1).intValue = (int)SpecialKeywords.Exhaust;   // the tag travels with exhaustAfterPlay
            cs.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(payload);
            EditorUtility.SetDirty(card);
            return card;
        }

        // New PNGs import as Sprite (Multiple) and Unity slices them by alpha islands: force one
        // whole sprite through the importer (it rewrites its own settings; no .meta by hand).
        static Sprite LoadArt()
        {
            if (!(AssetImporter.GetAtPath(ArtPath) is TextureImporter ti)) return null;
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        }

        // The face of whoever boos: the boss's own sprite. Fallback: the ETEREA-1 test card's art.
        static Sprite FindSprite(AudienceCharacterData boss)
        {
            var prefab = boss.CharacterPrefab;
            var sr = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (sr != null && sr.sprite != null) return sr.sprite;
            var fallback = AssetDatabase.LoadAssetAtPath<CardDefinition>(SpriteFallbackCard);
            if (fallback == null) return null;
            return new SerializedObject(fallback).FindProperty("cardSprite").objectReferenceValue as Sprite;
        }

        static string EnsureAction(AudienceCharacterData boss, CardDefinition card)
        {
            var so = new SerializedObject(boss);
            var list = so.FindProperty("abilityList");

            SerializedProperty ab = null;
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("abilityId").stringValue == AbilityId)
                { ab = list.GetArrayElementAtIndex(i); break; }
            if (ab == null) return $"{boss.name}: no tiene la habilidad {AbilityId}; no se toca";

            var actions = ab.FindPropertyRelative("actionList");
            int at = -1;
            for (int i = 0; i < actions.arraySize; i++)
                if (actions.GetArrayElementAtIndex(i).FindPropertyRelative("cardActionType").intValue
                    == (int)CharacterActionType.AddCardToDeck) { at = i; break; }

            bool created = at < 0;
            if (created)
            {
                at = actions.arraySize;                 // after the Stress hit: blow first, card second
                actions.InsertArrayElementAtIndex(at);  // a copy of its neighbour: every field is set below
            }

            var a = actions.GetArrayElementAtIndex(at);
            a.FindPropertyRelative("cardActionType").intValue = (int)CharacterActionType.AddCardToDeck;
            a.FindPropertyRelative("actionTargetType").intValue = (int)ActionTargetType.Self;
            a.FindPropertyRelative("actionValue").floatValue = 1f;
            a.FindPropertyRelative("actionDelay").floatValue = 0f;
            a.FindPropertyRelative("statusEffect").objectReferenceValue = null;
            a.FindPropertyRelative("cardToAdd").objectReferenceValue = card;
            a.FindPropertyRelative("cardDestination").intValue = (int)AudienceCardDestination.Hand;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boss);
            return $"{boss.name}: {AbilityId} {(created ? "gana" : "ya tenía")} la acción AddCardToDeck " +
                   $"(acción {at + 1} de {actions.arraySize})";
        }
    }
}
#endif
