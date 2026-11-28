// WH-1b (MidiGenPlay, 2026-11-28) — in-game listening tests for the harmonic-rhythm plan.
// Repo path: Assets/Scripts/Editor/WH1b_RitmoArmonicoTool.cs
// Checklist + recipes: MidiGenPlay/Documentation~/research/2026-11-28-wh1b-pruebas/juego.html
//
// «Preparar pruebas» (re-runnable):
//   1. TEST_Chords_StyleBundle: Adopt Progression Tonality ✓ (as WH-1a: the Roman degrees are read
//      in the mode each progression declares).
//   2. Creates or overwrites WH1b_01 («1 + 3»: im11 one bar, iiim11 three bars, twice) in
//      Assets/Dev/TestCards/WH1b. The other progressions are WH-1a's (WH1a_01, _02, _06, _07) and
//      the Core Minor card's Prog_Min_ivV_T2_8c.
// Push / re-strike / breath / density are per render in the Banco de cartas (rows «Empuje»,
// «Re-ataque», «Silencio antes», «Densidad empuje»; recipe «chords … push=8 restrike=on breath=16
// pushdens=0.5», «bass … hrfollow=off»), so A and B render together with «Renderizar las dos».
// Undo: git checkout Assets/Dev/TestCards/TEST_Chords_StyleBundle.asset and delete
// Assets/Dev/TestCards/WH1b/.

using System.Collections.Generic;
using MidiGenPlay;
using MidiGenPlay.Composition;
using UnityEditor;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;

namespace ALWTTT.EditorTools
{
    public static class WH1b_RitmoArmonicoTool
    {
        private const string Folder = "Assets/Dev/TestCards/WH1b";
        private const string BundlePath = "Assets/Dev/TestCards/TEST_Chords_StyleBundle.asset";

        private static readonly (string name, string roman, Tonality mode, string what)[] Tests =
        {
            ("WH1b_01", "im11 – iiim11 (3) – im11 – iiim11 (3)", Tonality.Aeolian, "F/L/R/V · 1 + 3 (ep. 2)"),
        };

        [MenuItem("ALWTTT/Sesiones/WH-1b ▸ Preparar pruebas de ritmo armónico")]
        public static void Prepare()
        {
            if (!EditorUtility.DisplayDialog("WH-1b · Pruebas de ritmo armónico",
                    "1. TEST_Chords_StyleBundle: Adopt Progression Tonality ✓.\n" +
                    $"2. Crea o sobrescribe WH1b_01 («1 + 3») en {Folder}.\n\n" +
                    "Las progresiones WH1a_01 … _07 tienen que existir (ALWTTT ▸ Sesiones ▸ WH-1a).\n" +
                    "El empuje se elige por render en el Banco de cartas (receta push=).\n" +
                    "Los cambios quedan en git (reversibles).", "Preparar", "Cancelar"))
                return;

            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Dev/TestCards", "WH1b");

            var bundle = AssetDatabase.LoadAssetAtPath<BackingCardConfigSO>(BundlePath);
            if (bundle == null)
            {
                Debug.LogError($"[WH-1b] No encuentro {BundlePath} (¿ALWTTT ▸ Dev ▸ Create Test Cards?).");
                return;
            }
            var s = new SerializedObject(bundle);
            s.FindProperty("adoptProgressionTonality").boolValue = true;
            s.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bundle);

            int ok = 0;
            foreach (var t in Tests)
                if (CreateProgression(t.name, t.roman, t.mode, t.what)) ok++;

            foreach (var need in new[] { "WH1a_01", "WH1a_02", "WH1a_06", "WH1a_07" })
                if (AssetDatabase.LoadAssetAtPath<ChordProgressionData>($"Assets/Dev/TestCards/WH1a/{need}.asset") == null)
                    Debug.LogWarning($"[WH-1b] Falta {need}: ejecuta ALWTTT ▸ Sesiones ▸ WH-1a ▸ Preparar pruebas de líneas.");

            AssetDatabase.SaveAssets();
            Debug.Log($"[WH-1b] Listo: carta TEST con Adopt Progression Tonality, {ok}/{Tests.Length} progresión en {Folder}. " +
                      "Pega las recetas de la página en el Banco de cartas.");
        }

        private static bool CreateProgression(string name, string roman, Tonality mode, string what)
        {
            if (!ChordProgressionRuntimeImporter.TryParseRoman(
                    roman, TimeSignature.FourFour, 0, 1f, mode,
                    out var data, out List<string> warnings, AutoChordQualityMode.None))
            {
                Debug.LogError($"[WH-1b] {name} «{roman}» no se pudo crear: {string.Join(" | ", warnings)}");
                return false;
            }
            if (warnings.Count > 0)
                Debug.LogWarning($"[WH-1b] {name}: {string.Join(" | ", warnings)}");

            data.hideFlags = HideFlags.None; // the importer builds it DontSave
            data.name = name;
            string path = $"{Folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ChordProgressionData>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(data, existing);
                existing.name = name;
                existing.hideFlags = HideFlags.None;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(data);
            }
            else
            {
                AssetDatabase.CreateAsset(data, path);
            }
            Debug.Log($"[WH-1b] {name} = «{roman}» en {mode} — {what}");
            return true;
        }
    }
}
