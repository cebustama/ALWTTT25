using ALWTTT.UI;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.EditorTools
{
    /// <summary>
    /// [S11] «Escoge tu carta»: imports premio.png as a single full-screen sprite and adds
    /// <see cref="S11RewardArt"/> to RewardCanvas.prefab with that sprite. UIManager.prefab
    /// nests RewardCanvas.prefab, so the game picks it up without touching UIManager.
    /// Idempotent: running it again only re-applies the import settings and the sprite.
    /// </summary>
    public static class S11_RewardArtTool
    {
        private const string ArtPath = "Assets/Art/UI/Reward/premio.png";
        private const string PrefabPath = "Assets/Prefabs/UI/Canvases/RewardCanvas.prefab";

        [MenuItem("ALWTTT/S11 ▸ Recompensa con arte (premio.png)")]
        public static void Run()
        {
            var imp = AssetImporter.GetAtPath(ArtPath) as TextureImporter;
            if (imp == null) { Fail("No encuentro " + ArtPath); return; }

            // New PNGs arrive as Sprite (Multiple) cut by alpha islands: force one sprite.
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 4096;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
            if (sprite == null) { Fail("premio.png no se importó como sprite."); return; }

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var comp = root.GetComponent<S11RewardArt>();
                bool added = comp == null;
                if (added) comp = root.AddComponent<S11RewardArt>();

                var so = new SerializedObject(comp);
                so.FindProperty("art").objectReferenceValue = sprite;
                so.FindProperty("useArt").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log($"[S11] Recompensa con arte: S11RewardArt {(added ? "añadido a" : "ya estaba en")} " +
                          $"RewardCanvas.prefab, sprite {sprite.rect.width:0}×{sprite.rect.height:0}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Fail(string msg) => Debug.LogError("[S11] Recompensa con arte: " + msg);
    }
}
