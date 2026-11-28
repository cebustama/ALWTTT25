using System.Collections.Generic;
using ALWTTT.Map;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.EditorTools
{
    /// <summary>
    /// [S11 MAPA-2 / D4=A] Tour editor: edits the LinearMapController of the open map scene
    /// (the component stays the single source of truth). One row per node: title, gig,
    /// and which nodes come next (a toggle per node; two or more = a fork). It can add a
    /// node (duplicating a node's visual next to it) and remove one, re-numbering the
    /// «next» lists. The Scene view draws the graph (arrows; orange at a fork).
    /// Everything goes through SerializedObject / Undo: Ctrl+Z works and the scene is
    /// marked dirty, but saving the scene is up to you (Ctrl+S).
    /// </summary>
    public class S11_TourEditorWindow : EditorWindow
    {
        private LinearMapController map;
        private Vector2 scroll;

        [MenuItem("ALWTTT/S11 ▸ Editor de giras")]
        public static void Open() => GetWindow<S11_TourEditorWindow>("Editor de giras");

        private void OnHierarchyChange() => Repaint();

        private void OnGUI()
        {
            if (map == null) map = FindFirstObjectByType<LinearMapController>();
            if (map == null)
            {
                EditorGUILayout.HelpBox("Abre la escena «1b - Linear Map»: no hay LinearMapController.", MessageType.Info);
                return;
            }

            var so = new SerializedObject(map);
            var nodes = so.FindProperty("nodes");
            so.Update();

            EditorGUILayout.HelpBox(
                "El nodo 0 es el primero; el último es el jefe. «Siguientes» vacío = el siguiente de la lista. " +
                "Marca dos o más para una bifurcación: el camino no elegido se cierra en la partida. " +
                "Guarda la escena con Ctrl+S.", MessageType.None);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            int removeAt = -1, duplicateAt = -1;
            for (int i = 0; i < nodes.arraySize; i++)
            {
                var n = nodes.GetArrayElementAtIndex(i);
                bool boss = i == nodes.arraySize - 1;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField($"{i}{(boss ? " · JEFE" : "")}", EditorStyles.boldLabel, GUILayout.Width(70));
                        EditorGUILayout.PropertyField(n.FindPropertyRelative("title"), GUIContent.none);
                        if (GUILayout.Button("Duplicar", GUILayout.Width(70))) duplicateAt = i;
                        using (new EditorGUI.DisabledScope(boss || i == 0))
                            if (GUILayout.Button("Quitar", GUILayout.Width(60))) removeAt = i;
                    }

                    var random = n.FindPropertyRelative("randomOptions");
                    if (random.arraySize > 0)
                        EditorGUILayout.LabelField($"Nodo «?»: {random.arraySize} gigs posibles (se editan en el Inspector).", EditorStyles.miniLabel);
                    else
                        EditorGUILayout.PropertyField(n.FindPropertyRelative("launchConfig"), new GUIContent("Gig"));
                    EditorGUILayout.PropertyField(n.FindPropertyRelative("visual"), new GUIContent("Visual"));

                    if (!boss) DrawNext(n.FindPropertyRelative("next"), i, nodes);
                }
            }
            EditorGUILayout.EndScrollView();

            so.ApplyModifiedProperties();

            if (duplicateAt >= 0) Duplicate(duplicateAt);
            else if (removeAt >= 0) Remove(removeAt);
        }

        private void DrawNext(SerializedProperty next, int self, SerializedProperty nodes)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(next.arraySize == 0 ? $"Siguientes (lineal → {self + 1})" : "Siguientes",
                    GUILayout.Width(150));
                for (int j = 0; j < nodes.arraySize; j++)
                {
                    if (j == self) continue;
                    bool on = Contains(next, j);
                    string label = $"{j} {nodes.GetArrayElementAtIndex(j).FindPropertyRelative("title").stringValue}";
                    bool now = GUILayout.Toggle(on, label, "Button");
                    if (now == on) continue;
                    if (now) { next.InsertArrayElementAtIndex(next.arraySize); next.GetArrayElementAtIndex(next.arraySize - 1).intValue = j; }
                    else for (int k = next.arraySize - 1; k >= 0; k--) if (next.GetArrayElementAtIndex(k).intValue == j) next.DeleteArrayElementAtIndex(k);
                }
            }
        }

        private static bool Contains(SerializedProperty list, int v)
        {
            for (int k = 0; k < list.arraySize; k++) if (list.GetArrayElementAtIndex(k).intValue == v) return true;
            return false;
        }

        /// <summary>Every empty «next» becomes explicit, so re-numbering cannot change the
        /// graph by accident (an empty list means «index + 1»).</summary>
        private static void Materialize(SerializedProperty nodes)
        {
            for (int i = 0; i < nodes.arraySize - 1; i++)
            {
                var next = nodes.GetArrayElementAtIndex(i).FindPropertyRelative("next");
                if (next.arraySize > 0) continue;
                next.InsertArrayElementAtIndex(0);
                next.GetArrayElementAtIndex(0).intValue = i + 1;
            }
        }

        // Shift every «next» index ≥ from by delta; drop the ones equal to removed.
        private static void Renumber(SerializedProperty nodes, int from, int delta, int removed = -1)
        {
            for (int i = 0; i < nodes.arraySize; i++)
            {
                var next = nodes.GetArrayElementAtIndex(i).FindPropertyRelative("next");
                for (int k = next.arraySize - 1; k >= 0; k--)
                {
                    var e = next.GetArrayElementAtIndex(k);
                    if (e.intValue == removed) next.DeleteArrayElementAtIndex(k);
                    else if (e.intValue >= from) e.intValue += delta;
                }
            }
        }

        /// <summary>A copy of node i right after it (never after the boss): same gig, its
        /// visual duplicated beside the original. The copy has no links yet.</summary>
        private void Duplicate(int i)
        {
            var so = new SerializedObject(map);
            var nodes = so.FindProperty("nodes");
            int at = Mathf.Min(i + 1, nodes.arraySize - 1);
            Materialize(nodes);
            Renumber(nodes, at, +1);
            nodes.InsertArrayElementAtIndex(i);              // copies element i into i+1
            if (at != i + 1) nodes.MoveArrayElement(i + 1, at);
            var copy = nodes.GetArrayElementAtIndex(at);
            copy.FindPropertyRelative("title").stringValue += " (copia)";
            copy.FindPropertyRelative("next").ClearArray();

            var srcVisual = nodes.GetArrayElementAtIndex(i).FindPropertyRelative("visual").objectReferenceValue as Component;
            if (srcVisual != null)
            {
                var go = (GameObject)Instantiate(srcVisual.gameObject, srcVisual.transform.parent);
                go.name = srcVisual.gameObject.name + " (copia)";
                go.transform.position = srcVisual.transform.position + new Vector3(0f, -3f, 0f);
                Undo.RegisterCreatedObjectUndo(go, "Duplicar nodo");
                copy.FindPropertyRelative("visual").objectReferenceValue = go.GetComponent(srcVisual.GetType());
            }
            so.ApplyModifiedProperties();
            Debug.Log($"[S11] Editor de giras: nodo {i} duplicado como {at}; enlázalo con «Siguientes» y muévelo en la escena.");
        }

        private void Remove(int i)
        {
            var so = new SerializedObject(map);
            var nodes = so.FindProperty("nodes");
            var visual = nodes.GetArrayElementAtIndex(i).FindPropertyRelative("visual").objectReferenceValue as Component;
            string title = nodes.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue;
            Materialize(nodes);
            nodes.DeleteArrayElementAtIndex(i);
            Renumber(nodes, i + 1, -1, removed: i);
            so.ApplyModifiedProperties();
            if (visual != null) Undo.DestroyObjectImmediate(visual.gameObject);
            Debug.Log($"[S11] Editor de giras: quitado el nodo {i} «{title}»; enlaces renumerados.");
        }
    }
}
