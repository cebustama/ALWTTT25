using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace ALWTTT.EditorTools
{
    /// <summary>
    /// [S11 / D6=A] Matías's digits 0–9 (Assets/Art/UI/Numeros/N.png) → one atlas
    /// (numeros_atlas.png, bottoms aligned) → TMP Sprite Asset «numeros» in
    /// Resources/Sprite Assets, glyphs named "0"…"9". Built by code: TMP's own
    /// «Create Sprite Asset» needs the atlas sliced into sprites, and slicing by code
    /// needs the 2D Sprite package, which the project does not have.
    /// Idempotent: running it again rebuilds the atlas and the glyph tables in place
    /// (same asset, same GUID), so text already pointing at «numeros» keeps working.
    /// </summary>
    public static class S11_DrawnDigitsTool
    {
        private const string SourceDir = "Assets/Art/UI/Numeros";
        private const string AtlasPath = SourceDir + "/numeros_atlas.png";
        private const string TargetPath = "Assets/TextMesh Pro/Resources/Sprite Assets/numeros.asset";
        private const int Pad = 4;

        // Advance as a fraction of the digit's own width: the blue outline is wide, so a
        // touch under 1 keeps the digits of a number together like a drawn sign.
        private const float Advance = 0.92f;
        // Glyph scale over TMP's default (each sprite fitted to the font's ascent line).
        private const float GlyphScale = 1.15f;

        [MenuItem("ALWTTT/S11 ▸ Números dibujados (sprite asset «numeros»)")]
        public static void Run()
        {
            // 1. Read the ten PNGs straight from disk (no import settings involved).
            var digits = new Texture2D[10];
            int width = Pad, height = 0;
            for (int d = 0; d < 10; d++)
            {
                string p = $"{SourceDir}/{d}.png";
                if (!File.Exists(p)) { Fail("No encuentro " + p); return; }
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!t.LoadImage(File.ReadAllBytes(p))) { Fail("No pude leer " + p + " (¿puntero LFS sin bajar?)"); return; }
                digits[d] = t;
                width += t.width + Pad;
                height = Mathf.Max(height, t.height);
            }
            height += 2 * Pad;

            // 2. Atlas: one row, bottoms aligned at y = Pad, transparent elsewhere.
            var atlas = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var clear = new Color32[width * height];
            atlas.SetPixels32(clear);
            var rects = new RectInt[10];
            int x = Pad;
            for (int d = 0; d < 10; d++)
            {
                var t = digits[d];
                atlas.SetPixels(x, Pad, t.width, t.height, t.GetPixels());
                rects[d] = new RectInt(x, Pad, t.width, t.height);
                x += t.width + Pad;
                Object.DestroyImmediate(t);
            }
            atlas.Apply();
            File.WriteAllBytes(AtlasPath, atlas.EncodeToPNG());
            Object.DestroyImmediate(atlas);
            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);

            var imp = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            if (imp == null) { Fail("No se importó " + AtlasPath); return; }
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            if (tex == null) { Fail("El atlas no cargó como textura."); return; }

            // 3. The sprite asset: create once, then refill in place.
            var sa = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(TargetPath);
            bool created = sa == null;
            if (created)
            {
                sa = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                // Version first: with a material and no version, TMP "upgrades" the asset
                // from the legacy list on load and wipes the tables.
                var so0 = new SerializedObject(sa);
                so0.FindProperty("m_Version").stringValue = "1.1.0";
                so0.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(sa, TargetPath);
            }

            sa.spriteSheet = tex;
            if (sa.material == null)
            {
                var mat = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "numeros Material" };
                sa.material = mat;
                AssetDatabase.AddObjectToAsset(mat, sa);
            }
            sa.material.SetTexture(ShaderUtilities.ID_MainTex, tex);

            sa.spriteGlyphTable.Clear();
            sa.spriteCharacterTable.Clear();
            for (int d = 0; d < 10; d++)
            {
                var r = rects[d];
                float w = r.width, h = r.height;
                var glyph = new TMP_SpriteGlyph
                {
                    index = (uint)d,
                    glyphRect = new GlyphRect(r.x, r.y, r.width, r.height),
                    // On the baseline, a hair below it like a drawn letter; no left bearing.
                    metrics = new GlyphMetrics(w, h, 0f, h * 0.95f, w * Advance),
                    scale = GlyphScale,
                    atlasIndex = 0,
                };
                sa.spriteGlyphTable.Add(glyph);
                var ch = new TMP_SpriteCharacter(0xFFFE, glyph) { name = d.ToString(), scale = 1f };
                sa.spriteCharacterTable.Add(ch);
            }
            sa.UpdateLookupTables();
            EditorUtility.SetDirty(sa.material);
            EditorUtility.SetDirty(sa);
            AssetDatabase.SaveAssets();

            string msg = $"[S11] Números dibujados: sprite asset «numeros» {(created ? "creado" : "rehecho")}, " +
                         $"atlas {tex.width}×{tex.height}, 10 glifos (0–9).";
            Debug.Log(msg);
            EditorUtility.DisplayDialog("S11", msg, "OK");
        }

        private static void Fail(string why)
        {
            Debug.LogError("[S11] Números dibujados: " + why);
            EditorUtility.DisplayDialog("S11", why, "OK");
        }
    }
}
