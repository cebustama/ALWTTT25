// S11 (2026-11-27) — the living audience catalogue for Matías and other designers.
// Repo path: Assets/Scripts/Editor/S11_CatalogoTool.cs
// Exports EVERY audience character and EVERY gig encounter in the project (not only the ones in
// the Elenco_*.json files) with the existing AudienceJson exporter, so the catalogue page shows
// the numbers as they really are in the Inspector. The page is built from that file by
// Docs/catalogo/generar_catalogo.py. Editor-only, read-only on the game data.

using System.Collections.Generic;
using System.IO;
using ALWTTT.Encounters;
using ALWTTT.Characters.Editor;
using ALWTTT.Data;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.EditorTools
{
    public static class S11_CatalogoTool
    {
        public const string ExportPath = "Docs/catalogo/export_juego.json";

        [MenuItem("ALWTTT/Catálogo/Exportar público y gigs del juego")]
        public static void ExportAll()
        {
            var characters = new List<AudienceCharacterData>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudienceCharacterData"))
            {
                var c = AssetDatabase.LoadAssetAtPath<AudienceCharacterData>(AssetDatabase.GUIDToAssetPath(guid));
                if (c != null) characters.Add(c);
            }
            var encounters = new List<GigEncounterSO>();
            foreach (var guid in AssetDatabase.FindAssets("t:GigEncounterSO"))
            {
                var e = AssetDatabase.LoadAssetAtPath<GigEncounterSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (e != null) encounters.Add(e);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ExportPath));
            AudienceJson.Export(characters, encounters, ExportPath);
            Debug.Log($"[S11] Catálogo: {characters.Count} personaje(s) y {encounters.Count} gig(s) exportados a {ExportPath}. " +
                      "Avísale a Claude para regenerar la página.");
        }
    }
}
