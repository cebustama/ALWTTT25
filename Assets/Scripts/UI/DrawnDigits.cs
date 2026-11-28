using System.Text;
using TMPro;
using UnityEngine;

namespace ALWTTT.UI
{
    /// <summary>
    /// [S11 / D6=A, D9=A+B] Matías's drawn digits (Assets/Art/UI/Numeros) inside TMP text.
    /// Every digit outside a rich-text tag becomes a sprite of the «numeros» sprite asset
    /// (built by ALWTTT/S11 ▸ Números dibujados). Signs, arrows and letters stay in the font.
    /// TMP scales each sprite to the font's ascent line, so digits of different drawn
    /// heights come out the same size and follow &lt;size&gt; tags. They are NOT tinted: the
    /// art's yellow and blue are the point, so a label's colour no longer reaches them.
    /// Without the asset (tool not run yet) text passes through unchanged.
    /// </summary>
    public static class DrawnDigits
    {
        public const string AssetName = "numeros";

        /// <summary>Big Num under the song bar (D9=A).</summary>
        public static bool BigNum = true;
        /// <summary>Inspiration cost on the cards (D9=B, on trial: F12 switches it).</summary>
        public static bool CardCost = true;

        private static bool? _available;
        public static bool Available
        {
            get
            {
                if (_available == null)
                {
                    _available = Resources.Load<TMP_SpriteAsset>("Sprite Assets/" + AssetName) != null;
                    Debug.Log(_available.Value
                        ? "[S11] Números dibujados: sprite asset «numeros» encontrado."
                        : "[S11] Números dibujados: falta el sprite asset «numeros»; se usan los de la fuente.");
                }
                return _available.Value;
            }
        }

        public static string ForBigNum(string text) => BigNum ? Wrap(text) : text;
        /// <summary>[S11] The cost text is left-aligned beside the «brillo» icon and the drawn
        /// glyph leaves more air on its left than a font digit: pull it towards the icon
        /// (Claudio 26-nov, smoke 3).</summary>
        public static float CardCostNudgeEm = -0.2f;

        public static string ForCardCost(string text)
        {
            if (!CardCost || !Available) return text;
            return $"<space={CardCostNudgeEm:0.###}em>" + Wrap(text);
        }

        /// <summary>Digits outside tags → &lt;sprite="numeros" name="N"&gt;.</summary>
        public static string Wrap(string text)
        {
            if (string.IsNullOrEmpty(text) || !Available) return text;
            StringBuilder sb = null;
            bool inTag = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<') inTag = true;
                else if (c == '>') inTag = false;
                else if (!inTag && c >= '0' && c <= '9')
                {
                    if (sb == null) sb = new StringBuilder(text, 0, i, text.Length * 8);
                    sb.Append("<sprite=\"").Append(AssetName).Append("\" name=\"").Append(c).Append("\">");
                    continue;
                }
                sb?.Append(c);
            }
            return sb != null ? sb.ToString() : text;
        }
    }
}
