using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ALWTTT.Cards.Effects;
using ALWTTT.Enums;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.Cards.Editor
{
    /// <summary>
    /// [ETEREA-1 / 3b-1] Inspector of every card payload (action and composition). Unity's "+"
    /// on a [SerializeReference] list cannot pick a type, so effects could only be added from the
    /// Card Editor, which edits catalogue cards only. Test cards and the audience's cards (step 4)
    /// belong to no catalogue: this Inspector lets any payload get typed effects, and checks the
    /// fade list where it is edited (D5=A: no chosen target; Ethereal keyword present).
    /// </summary>
    [CustomEditor(typeof(CardPayload), true)]
    public class CardPayloadInspector : UnityEditor.Editor
    {
        // Pointless after the song is over: the bonus loop is skipped, per-loop inspiration is
        // read when tracks bind. Offered greyed out in the fade menu, with the reason.
        private static readonly Type[] NotOnFade = { typeof(GrantBonusLoopSpec), typeof(AddInspirationPerLoopSpec) };

        private List<CardDefinition> _users;

        private void OnEnable() => _users = FindUsers((CardPayload)target);

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.Update();

            var effects = serializedObject.FindProperty("effects");
            var fade = serializedObject.FindProperty("fadeEffects");

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Añadir efectos (ETEREA-1)", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (effects != null && EditorGUILayout.DropdownButton(new GUIContent("Al jugarla ▾"), FocusType.Passive))
                    TypeMenu(effects, onFade: false).ShowAsContext();
                if (fade != null && EditorGUILayout.DropdownButton(new GUIContent("Al desvanecerse ▾"), FocusType.Passive))
                    TypeMenu(fade, onFade: true).ShowAsContext();
            }

            DrawUsers();
            if (fade != null) DrawFadeChecks(fade);

            serializedObject.ApplyModifiedProperties();
        }

        // ── Menu ───────────────────────────────────────────────────────────────

        private GenericMenu TypeMenu(SerializedProperty list, bool onFade)
        {
            var menu = new GenericMenu();
            var types = TypeCache.GetTypesDerivedFrom<CardEffectSpec>()
                .Where(t => !t.IsAbstract && !t.IsGenericType)
                .OrderBy(t => t.Name);
            foreach (var t in types)
            {
                string name = Nice(t);
                if (onFade && NotOnFade.Contains(t))
                {
                    menu.AddDisabledItem(new GUIContent(name + " (no aplica: la canción ya terminó)"));
                    continue;
                }
                var type = t;
                menu.AddItem(new GUIContent(name), false, () => Add(list, type, onFade));
            }
            return menu;
        }

        private void Add(SerializedProperty list, Type type, bool onFade)
        {
            serializedObject.Update();
            var spec = (CardEffectSpec)Activator.CreateInstance(type);
            // A fade effect has nobody to choose its target: start it on the random twin of the
            // single-target default, so a new row is valid until someone changes it on purpose.
            if (onFade && TryGetTarget(spec, out var tt, out var field))
            {
                if (tt == ActionTargetType.Musician) field.SetValue(spec, ActionTargetType.RandomMusician);
                else if (tt == ActionTargetType.AudienceCharacter) field.SetValue(spec, ActionTargetType.RandomAudienceCharacter);
            }
            int i = list.arraySize;
            list.arraySize++;
            var el = list.GetArrayElementAtIndex(i);
            el.managedReferenceValue = spec;
            el.isExpanded = true;
            serializedObject.ApplyModifiedProperties();
            Debug.Log($"[ETEREA] {target.name}: añadido {Nice(type)} a {(onFade ? "Fade Effects" : "Effects")} (#{i}).");
        }

        // ── Checks ─────────────────────────────────────────────────────────────

        private void DrawUsers()
        {
            if (_users == null) return;
            string who = _users.Count == 0
                ? "Ninguna carta usa este payload."
                : "Lo usan: " + string.Join(", ", _users.Select(c =>
                    $"{c.Id}{(c.IsEthereal ? " (Ethereal)" : "")}"));
            EditorGUILayout.LabelField(who, EditorStyles.wordWrappedMiniLabel);
            if (_users.Count > 1)
                EditorGUILayout.HelpBox("Varias cartas comparten este payload: lo que cambies aquí les " +
                                        "cambia a todas.", MessageType.Info);
        }

        private void DrawFadeChecks(SerializedProperty fade)
        {
            if (fade.arraySize == 0) return;

            if (_users != null && _users.Count > 0 && !_users.Any(c => c.IsEthereal))
                EditorGUILayout.HelpBox("Tiene efectos al desvanecerse, pero ninguna carta que lo usa tiene " +
                                        "la palabra clave Ethereal: nunca se dispararán.", MessageType.Warning);

            for (int i = 0; i < fade.arraySize; i++)
            {
                var spec = fade.GetArrayElementAtIndex(i).managedReferenceValue as CardEffectSpec;
                if (spec == null)
                {
                    EditorGUILayout.HelpBox($"Fade Effects #{i} está vacío: bórralo y añádelo con «Al desvanecerse ▾».",
                                            MessageType.Error);
                    continue;
                }
                if (TryGetTarget(spec, out var tt, out _) &&
                    (tt == ActionTargetType.Musician || tt == ActionTargetType.AudienceCharacter))
                    EditorGUILayout.HelpBox($"Fade Effects #{i} ({Nice(spec.GetType())}) apunta a {tt}: pide elegir, " +
                                            "y al desvanecerse nadie elige. Usa All*, Random*, AudienceTall o Self.",
                                            MessageType.Error);
                if (spec is ApplyStatusEffectSpec ase && ase.delay > 0f)
                    EditorGUILayout.HelpBox($"Fade Effects #{i}: el delay ({ase.delay}) se ignora al desvanecerse.",
                                            MessageType.Info);
                if (NotOnFade.Contains(spec.GetType()))
                    EditorGUILayout.HelpBox($"Fade Effects #{i} ({Nice(spec.GetType())}) no hace nada al desvanecerse.",
                                            MessageType.Warning);
            }
        }

        // ── Helpers ────────────────────────────────────────────────────────────

        private static bool TryGetTarget(CardEffectSpec spec, out ActionTargetType tt, out FieldInfo field)
        {
            field = spec.GetType().GetField("targetType", BindingFlags.Public | BindingFlags.Instance);
            tt = field != null && field.FieldType == typeof(ActionTargetType)
                ? (ActionTargetType)field.GetValue(spec) : default;
            return field != null && field.FieldType == typeof(ActionTargetType);
        }

        private static string Nice(Type t)
        {
            string n = t.Name.EndsWith("Spec") ? t.Name.Substring(0, t.Name.Length - 4) : t.Name;
            return ObjectNames.NicifyVariableName(n);
        }

        private static List<CardDefinition> FindUsers(CardPayload payload)
        {
            var users = new List<CardDefinition>();
            if (payload == null) return users;
            foreach (var guid in AssetDatabase.FindAssets("t:CardDefinition"))
            {
                var def = AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (def != null && def.Payload == payload) users.Add(def);
            }
            return users;
        }
    }
}
