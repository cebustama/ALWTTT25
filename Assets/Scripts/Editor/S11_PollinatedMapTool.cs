using UnityEditor;
using UnityEngine;

namespace ALWTTT.EditorTools
{
    /// <summary>
    /// [S11 / D5=B] Imports Matías's pollinated map (Resources/Sprites/Map/mapa-polen.png,
    /// black frame already cropped, same 2.79 aspect as «mapa asterioide 1.0») as ONE sprite:
    /// new PNGs arrive as Sprite (Multiple). The map loads it by path when the Queen is won.
    /// </summary>
    public static class S11_PollinatedMapTool
    {
        private const string ArtPath = "Assets/Resources/Sprites/Map/mapa-polen.png";

        [MenuItem("ALWTTT/S11 ▸ Mapa polinizado (importar arte)")]
        public static void Run()
        {
            var imp = AssetImporter.GetAtPath(ArtPath) as TextureImporter;
            if (imp == null) { Debug.LogError("[S11] Mapa polinizado: no encuentro " + ArtPath); return; }
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 4096;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
            Debug.Log(s != null
                ? $"[S11] Mapa polinizado: arte importado como sprite {s.rect.width:0}×{s.rect.height:0}."
                : "[S11] Mapa polinizado: el arte no se importó como sprite.");
        }
    }
}
