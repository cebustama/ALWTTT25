// S11 / D13=B, D15=C, D17=B (2026-11-26) — the audience from Matías's test drawings.
// Repo path: Assets/Scripts/Editor/S11_PublicoMatiasTool.cs
// One menu item, re-runnable after every batch: forces the drawings to Single sprites (new
// PNGs import as Multiple, cut by alpha islands), then imports Elenco_S11.json with the
// existing AudienceJson importer (characters matched by characterId: updated in place).

using System.IO;
using ALWTTT.Characters.Editor;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.EditorTools
{
    public static class S11_PublicoMatiasTool
    {
        private const string CastPath = "Assets/Settings/Audience/Elenco_S11.json";
        private const string ArtFolder = "Assets/Resources/Sprites/Characters/Audience/Matias";

        [MenuItem("ALWTTT/S11/Importar público de Matías")]
        public static void Import()
        {
            if (!File.Exists(CastPath))
            {
                Debug.LogError($"[S11] Público de Matías: no encuentro {CastPath}.");
                return;
            }
            if (!EditorUtility.DisplayDialog("Público de Matías",
                    $"Pone los dibujos de {ArtFolder} como Sprite (Single) e importa {CastPath}:\n" +
                    "crea o actualiza personajes, prefabs, textos ES/EN y gigs.\n\n" +
                    "Los cambios quedan en git (reversibles).", "Importar", "Cancelar"))
                return;

            EnsureEscudoStatus();
            int fixedCount = EnsureSingleSprites();
            Debug.Log($"[S11] Público de Matías: {fixedCount} dibujo(s) pasados a Sprite (Single).");
            AudienceJson.ImportFile(CastPath);
            Debug.Log($"[S11] Público de Matías: importado {CastPath}.");
        }

        // [S11 / D18=A] «Escudo»: the audience Vibe shield as a catalogue status (icon, number and
        // tooltip come from the same pipeline as every other status). Built from Composure, which
        // already has the shield icon; re-running only re-applies the fields.
        public const string EscudoPath = "Assets/Resources/Data/Status Effects/Effects/StatusEffect_Escudo_TempShieldPersistent.asset";
        private const string ComposurePath = "Assets/Resources/Data/Status Effects/Effects/StatusEffect_Composure_TempShieldTurn.asset";
        private const string AudienceCataloguePath = "Assets/Resources/Data/Status Effects/StatusEffectCatalogue_Audience.asset";

        private static void EnsureEscudoStatus()
        {
            bool created = false;
            if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(EscudoPath) == null)
            {
                if (!AssetDatabase.CopyAsset(ComposurePath, EscudoPath))
                {
                    Debug.LogError($"[S11] Escudo: no puedo copiar {ComposurePath}.");
                    return;
                }
                AssetDatabase.ImportAsset(EscudoPath);
                created = true;
            }
            var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(EscudoPath);
            var s = new SerializedObject(so);
            s.FindProperty("statusKey").stringValue = "escudo";
            s.FindProperty("isDefaultVariant").boolValue = true;
            s.FindProperty("effectId").intValue = 401;              // TempShieldPersistent
            s.FindProperty("displayName").stringValue = "Escudo";
            s.FindProperty("stackMode").intValue = 0;               // Additive: two Pinos stack
            s.FindProperty("decayMode").intValue = 2;               // DurationTurns
            s.FindProperty("durationTurns").intValue = 1;
            s.FindProperty("tickTiming").intValue = 9;              // AudienceTurnStart
            s.FindProperty("isBuff").boolValue = true;
            s.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(so);

            var cat = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AudienceCataloguePath);
            if (cat != null)
            {
                var c = new SerializedObject(cat);
                var list = c.FindProperty("_effects");
                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == so) present = true;
                if (!present)
                {
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = so;
                    c.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(cat);
                }
            }
            else Debug.LogWarning($"[S11] Escudo: no encuentro {AudienceCataloguePath}.");

            AssetDatabase.SaveAssets();
            Debug.Log($"[S11] Escudo: estado {(created ? "creado" : "actualizado")} en {EscudoPath} y en el catálogo del público.");
        }

        private static int EnsureSingleSprites()
        {
            int changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter ti) continue;
                if (ti.textureType == TextureImporterType.Sprite
                    && ti.spriteImportMode == SpriteImportMode.Single
                    && ti.alphaIsTransparency) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
                changed++;
            }
            return changed;
        }
    }
}
