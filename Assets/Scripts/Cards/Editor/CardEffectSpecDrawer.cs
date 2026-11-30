using ALWTTT.Cards.Effects;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.Cards.Editor
{
    /// <summary>
    /// [ETEREA-1 / 3a] Unity's default Inspector draws a [SerializeReference] element as
    /// "Element N" and never says which effect type it holds, so a Fade Effects list read as
    /// "Target Type, Amount" twice. This drawer titles every CardEffectSpec with its type
    /// ("0 · Modify Stress") in both lists (Effects and Fade Effects). Children are drawn one
    /// by one: calling PropertyField on the same property from inside its drawer would recurse.
    /// </summary>
    [CustomPropertyDrawer(typeof(CardEffectSpec), true)]
    public class CardEffectSpecDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float h = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded || property.managedReferenceValue == null) return h;
            foreach (var child in Children(property))
                h += EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(child, true);
            return h;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var title = new GUIContent(Title(property, label));
            EditorGUI.BeginProperty(position, title, property);

            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            if (property.managedReferenceValue == null)
            {
                EditorGUI.LabelField(line, title, new GUIContent("(vacío: elige el tipo en el Card Editor)"));
                EditorGUI.EndProperty();
                return;
            }

            property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, title, true);
            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;
                float y = line.yMax;
                foreach (var child in Children(property))
                {
                    y += EditorGUIUtility.standardVerticalSpacing;
                    float h = EditorGUI.GetPropertyHeight(child, true);
                    EditorGUI.PropertyField(new Rect(position.x, y, position.width, h), child, true);
                    y += h;
                }
                EditorGUI.indentLevel--;
            }
            EditorGUI.EndProperty();
        }

        private static System.Collections.Generic.IEnumerable<SerializedProperty> Children(SerializedProperty property)
        {
            var it = property.Copy();
            var end = property.GetEndProperty();
            bool enter = true;
            while (it.NextVisible(enter) && !SerializedProperty.EqualContents(it, end))
            {
                enter = false;
                yield return it.Copy();
            }
        }

        // "Assembly-CSharp ALWTTT.Cards.Effects.ModifyStressSpec" → "Modify Stress";
        // the array index comes from the property path ("…Array.data[3]").
        private static string Title(SerializedProperty property, GUIContent label)
        {
            string full = property.managedReferenceFullTypename;
            string type = string.IsNullOrEmpty(full) ? "Sin tipo" : full.Substring(full.LastIndexOf('.') + 1);
            if (type.EndsWith("Spec")) type = type.Substring(0, type.Length - 4);
            type = ObjectNames.NicifyVariableName(type);

            string path = property.propertyPath;
            int open = path.LastIndexOf('[');
            if (path.EndsWith("]") && open >= 0)
                return $"{path.Substring(open + 1, path.Length - open - 2)} · {type}";
            return string.IsNullOrEmpty(label?.text) ? type : $"{label.text} · {type}";
        }
    }
}
