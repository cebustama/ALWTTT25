// [MGP-BENCH-BATTERY, Claudio 2026-11-28] Test battery player for the Card Bench.
//
// A battery is a JSON file (MidiGenPlay generates them) with a list of A/B tests: each test
// carries a recipe for column A and one for column B (the «📥 Paste recipe» format), what
// to listen for, and its place in the session page (n, group, title, case). The bench
// loads both columns for the current test (PasteRecipe), renders both if «Auto-render» is
// on (the «Render both» path, no auto-play), and keeps a verdict ✓ ~ ✗ plus a one-line
// note per test in a sidecar «<battery>.results.json» next to the battery, written on
// every change. «Copy results» gives the same block as the HTML test pages:
//   <id>
//   <n> <✓|~|✗|·> <title>[ — <note>]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace ALWTTT.Music.EditorTools
{
    public partial class CardBenchWindow
    {
        // ── Battery file (JsonUtility; field names = JSON keys) ──────────────
        [Serializable]
        private class BtSetup
        {
            public string label;
            public string menu;
        }

        [Serializable]
        private class BtTest
        {
            public int n;
            public string group;
            public string title;
            public string @case;     // JSON key «case»
            public string listen;
            public string a;
            public string b;
        }

        [Serializable]
        private class BtFile
        {
            public string id;
            public string title;
            public BtSetup[] setup;
            public string[] before;
            public BtTest[] tests;
        }

        // ── Sidecar results ───────────────────────────────────────────────
        [Serializable]
        private class BtVerdict
        {
            public int n;
            public string v = "";    // "✓" "~" "✗" or "" (unanswered)
            public string note = "";
        }

        [Serializable]
        private class BtResults
        {
            public string id;
            public List<BtVerdict> items = new();
        }

        private const string BtPathKey = "ALWTTT.CardBench.Battery.Path";
        private const string BtIndexKey = "ALWTTT.CardBench.Battery.Index";
        private const string BtAutoKey = "ALWTTT.CardBench.Battery.AutoRender";
        private const string BtOpenKey = "ALWTTT.CardBench.Battery.Open";
        private const string BtSetupOpenKey = "ALWTTT.CardBench.Battery.SetupOpen";
        private static readonly string[] BtMarks = { "✓", "~", "✗" };

        private BtFile _bt;
        private BtResults _btRes;
        private string _btPath;
        private string _btError;
        private int _btIndex;
        private int _btNoteFor = -1;   // the test whose note the field last showed
        private GUIStyle _btListenStyle;

        private int BtCount => _bt?.tests?.Length ?? 0;
        private string BtResultsPath => string.IsNullOrEmpty(_btPath) ? null
            : Path.Combine(Path.GetDirectoryName(_btPath) ?? "",
                Path.GetFileNameWithoutExtension(_btPath) + ".results.json");

        /// <summary>Called from OnEnable: reloads the last battery (no recipe applied, the columns are persisted).</summary>
        private void BatteryOnEnable()
        {
            var p = EditorPrefs.GetString(BtPathKey, "");
            if (!string.IsNullOrEmpty(p) && File.Exists(p))
                LoadBattery(p, applyFirst: false);
        }

        private bool LoadBattery(string path, bool applyFirst)
        {
            _btError = null;
            try
            {
                var file = JsonUtility.FromJson<BtFile>(File.ReadAllText(path, Encoding.UTF8));
                if (file == null || file.tests == null || file.tests.Length == 0)
                {
                    _btError = $"«{Path.GetFileName(path)}» holds no tests.";
                    return false;
                }
                _bt = file;
                _btPath = path;
                EditorPrefs.SetString(BtPathKey, path);
                LoadResults();
                _btIndex = applyFirst ? 0 : Mathf.Clamp(EditorPrefs.GetInt(BtIndexKey, 0), 0, BtCount - 1);
                Debug.Log($"{Tag} Battery «{_bt.id}» loaded: {BtCount} tests ({path}).");
                if (applyFirst) BatteryGo(0);
                return true;
            }
            catch (Exception e)
            {
                _btError = $"Could not read «{Path.GetFileName(path)}»: {e.Message}";
                Debug.LogWarning($"{Tag} {_btError}");
                return false;
            }
        }

        private void LoadResults()
        {
            _btRes = null;
            var rp = BtResultsPath;
            try
            {
                if (rp != null && File.Exists(rp))
                {
                    var r = JsonUtility.FromJson<BtResults>(File.ReadAllText(rp, Encoding.UTF8));
                    if (r != null && r.id == _bt.id) _btRes = r;
                    else if (r != null)
                        Debug.LogWarning($"{Tag} «{Path.GetFileName(rp)}» belongs to battery «{r.id}», not «{_bt.id}»: starting empty (the file is overwritten on the first verdict).");
                }
            }
            catch (Exception e) { Debug.LogWarning($"{Tag} Could not read results «{rp}»: {e.Message}"); }
            _btRes ??= new BtResults { id = _bt.id };
            _btRes.items ??= new List<BtVerdict>();
        }

        private void SaveResults()
        {
            var rp = BtResultsPath;
            if (rp == null || _btRes == null) return;
            try { File.WriteAllText(rp, JsonUtility.ToJson(_btRes, true), new UTF8Encoding(false)); }
            catch (Exception e) { Debug.LogWarning($"{Tag} Could not write results «{rp}»: {e.Message}"); }
        }

        private BtVerdict VerdictOf(BtTest t, bool create)
        {
            if (_btRes == null || t == null) return null;
            var v = _btRes.items.FirstOrDefault(x => x.n == t.n);
            if (v == null && create) { v = new BtVerdict { n = t.n }; _btRes.items.Add(v); }
            return v;
        }

        private static string MarkOf(BtVerdict v) => v == null || string.IsNullOrEmpty(v.v) ? "·" : v.v;

        private int AnsweredCount() =>
            _bt?.tests == null ? 0 : _bt.tests.Count(t => !string.IsNullOrEmpty(VerdictOf(t, false)?.v));

        /// <summary>Deferred (out of OnGUI) so the layout does not change mid-event.</summary>
        private void BatteryGo(int i)
        {
            if (BtCount == 0) return;
            i = Mathf.Clamp(i, 0, BtCount - 1);
            EditorApplication.delayCall += () => { if (this != null) ApplyBatteryTest(i); };
        }

        private void ApplyBatteryTest(int i)
        {
            if (BtCount == 0) return;
            _btIndex = Mathf.Clamp(i, 0, BtCount - 1);
            EditorPrefs.SetInt(BtIndexKey, _btIndex);
            GUIUtility.keyboardControl = 0;   // the note field must show the new test's note
            StopPlayback();
            var t = _bt.tests[_btIndex];
            Debug.Log($"{Tag} Battery «{_bt.id}» · test {t.n} ({_btIndex + 1}/{BtCount}): {t.title}");
            PasteRecipe(_s.a, t.a ?? "");
            PasteRecipe(_s.b, t.b ?? "");
            if (EditorPrefs.GetBool(BtAutoKey, true)) RenderBoth();
            else { _ra = null; _rb = null; }   // the previous test's renders would be misleading
            SaveState();
            Repaint();
        }

        private void RunSetup(BtSetup s)
        {
            if (s == null || string.IsNullOrEmpty(s.menu)) return;
            var menu = s.menu;
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.ExecuteMenuItem(menu))
                    Debug.LogWarning($"{Tag} Setup: menu item «{menu}» not found or failed.");
                else Debug.Log($"{Tag} Setup: ran «{menu}».");
            };
        }

        private string ResultsBlock()
        {
            var sb = new StringBuilder();
            sb.Append(_bt.id);
            foreach (var t in _bt.tests)
            {
                var v = VerdictOf(t, false);
                sb.Append('\n').Append(t.n).Append(' ').Append(MarkOf(v)).Append(' ').Append(t.title);
                if (!string.IsNullOrWhiteSpace(v?.note)) sb.Append(" — ").Append(v.note.Trim());
            }
            return sb.ToString();
        }

        private static string BoldMarkdown(string s) =>
            Regex.Replace(s ?? "", @"\*\*(.+?)\*\*", "<b>$1</b>");

        private static string PopupSafe(string s) => (s ?? "").Replace("/", "∕");

        /// <summary>PageDown / PageUp: next / previous test while the window has focus.</summary>
        private void BatteryKeys()
        {
            var e = Event.current;
            if (BtCount == 0 || e.type != EventType.KeyDown || EditorGUIUtility.editingTextField) return;
            if (e.keyCode == KeyCode.PageDown) { BatteryGo(_btIndex + 1); e.Use(); }
            else if (e.keyCode == KeyCode.PageUp) { BatteryGo(_btIndex - 1); e.Use(); }
        }

        private void DrawBattery()
        {
            bool open = EditorPrefs.GetBool(BtOpenKey, true);
            string head = _bt == null ? "Test battery" : $"Test battery · {_bt.title}";
            bool nowOpen = EditorGUILayout.Foldout(open, head, true, EditorStyles.foldoutHeader);
            if (nowOpen != open) EditorPrefs.SetBool(BtOpenKey, nowOpen);
            if (!nowOpen) return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(new GUIContent("Load battery…", "A JSON of A/B tests (MidiGenPlay generates them)."),
                            GUILayout.Width(110)))
                    {
                        var last = EditorPrefs.GetString(BtPathKey, "");
                        var dir = string.IsNullOrEmpty(last) ? "" : Path.GetDirectoryName(last);
                        var p = EditorUtility.OpenFilePanel("Load test battery", dir, "json");
                        if (!string.IsNullOrEmpty(p)) LoadBattery(p, applyFirst: true);
                        GUIUtility.ExitGUI();
                    }
                    if (_bt != null)
                        EditorGUILayout.LabelField(new GUIContent($"{_bt.id} · {Path.GetFileName(_btPath)}", _btPath),
                            EditorStyles.miniLabel);
                    bool auto = EditorPrefs.GetBool(BtAutoKey, true);
                    bool nowAuto = GUILayout.Toggle(auto, new GUIContent("Auto-render",
                        "After loading a test, render both columns (as «Render both»). Never auto-plays."),
                        GUILayout.Width(95));
                    if (nowAuto != auto) EditorPrefs.SetBool(BtAutoKey, nowAuto);
                }
                if (_btError != null) EditorGUILayout.HelpBox(_btError, MessageType.Warning);
                if (_bt == null) return;

                // Setup and checklist
                bool hasSetup = (_bt.setup?.Length ?? 0) > 0 || (_bt.before?.Length ?? 0) > 0;
                if (hasSetup)
                {
                    bool so = EditorPrefs.GetBool(BtSetupOpenKey, true);
                    bool nso = EditorGUILayout.Foldout(so, "Setup and checklist", true);
                    if (nso != so) EditorPrefs.SetBool(BtSetupOpenKey, nso);
                    if (nso)
                    {
                        foreach (var s in _bt.setup ?? Array.Empty<BtSetup>())
                            if (s != null && GUILayout.Button(new GUIContent("Run setup: " + s.label, s.menu)))
                                RunSetup(s);
                        foreach (var line in _bt.before ?? Array.Empty<string>())
                            EditorGUILayout.LabelField("• " + StripBold(line), EditorStyles.wordWrappedMiniLabel);
                    }
                }

                // Navigation
                var t = _bt.tests[Mathf.Clamp(_btIndex, 0, BtCount - 1)];
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(_btIndex <= 0))
                        if (GUILayout.Button("◀ Prev", GUILayout.Width(60))) BatteryGo(_btIndex - 1);
                    var labels = _bt.tests.Select(x =>
                        PopupSafe($"{x.n} {MarkOf(VerdictOf(x, false))}  {x.group} · {x.title}")).ToArray();
                    int pick = EditorGUILayout.Popup(_btIndex, labels);
                    if (pick != _btIndex) BatteryGo(pick);
                    using (new EditorGUI.DisabledScope(_btIndex >= BtCount - 1))
                        if (GUILayout.Button("Next ▶", GUILayout.Width(60))) BatteryGo(_btIndex + 1);
                    if (GUILayout.Button(new GUIContent("↻", "Apply this test's recipes again (e.g. after Run setup)."),
                            GUILayout.Width(24)))
                        BatteryGo(_btIndex);
                }
                string caseTxt = string.IsNullOrEmpty(t.@case) ? "" : $"  (case {t.@case})";
                EditorGUILayout.LabelField($"Test {_btIndex + 1}/{BtCount} · {t.group} · {t.title}{caseTxt}",
                    EditorStyles.boldLabel);

                // What to listen for
                if (!string.IsNullOrWhiteSpace(t.listen))
                {
                    _btListenStyle ??= new GUIStyle(EditorStyles.helpBox) { richText = true, wordWrap = true, fontSize = 12 };
                    EditorGUILayout.LabelField("What to listen for", EditorStyles.miniBoldLabel);
                    EditorGUILayout.LabelField(BoldMarkdown(t.listen), _btListenStyle);
                }

                // Verdict + note
                var v = VerdictOf(t, false);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Verdict", GUILayout.Width(50));
                    foreach (var mark in BtMarks)
                    {
                        bool on = v != null && v.v == mark;
                        bool now = GUILayout.Toggle(on, mark, "Button", GUILayout.Width(32));
                        if (now != on)
                        {
                            v ??= VerdictOf(t, true);
                            v.v = now ? mark : "";
                            SaveResults();
                        }
                    }
                    EditorGUILayout.LabelField("Note", GUILayout.Width(32));
                    if (_btNoteFor != _btIndex)
                    {
                        // A focused IMGUI text field keeps its own buffer: drop the focus
                        // so it shows (and saves to) the new test, not the previous one.
                        GUI.FocusControl(null);
                        EditorGUIUtility.editingTextField = false;
                        _btNoteFor = _btIndex;
                    }
                    string oldNote = v?.note ?? "";
                    string newNote = EditorGUILayout.TextField(oldNote);
                    if (newNote != oldNote)
                    {
                        v ??= VerdictOf(t, true);
                        v.note = newNote;
                        SaveResults();
                    }
                }

                // Progress and results
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"{AnsweredCount()}/{BtCount} answered", GUILayout.Width(110));
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button(new GUIContent("Copy results", "The same block as the HTML test pages: id, then «n ✓ title — note» per test.")))
                    {
                        GUIUtility.systemCopyBuffer = ResultsBlock();
                        Debug.Log($"{Tag} Battery results copied:\n{ResultsBlock()}");
                    }
                    if (GUILayout.Button("Clear results") &&
                        EditorUtility.DisplayDialog("Clear results",
                            $"Remove every verdict and note of «{_bt.id}»?", "Clear", "Cancel"))
                    {
                        _btRes = new BtResults { id = _bt.id };
                        SaveResults();
                        GUIUtility.keyboardControl = 0;
                        GUIUtility.ExitGUI();
                    }
                }
                EditorGUILayout.LabelField("PageDown / PageUp: next / previous test.", EditorStyles.centeredGreyMiniLabel);
            }
        }

        private static string StripBold(string s) => (s ?? "").Replace("**", "");

        /// <summary>«Render both»: both columns, B with SeedOf (it follows A when «B uses A's seed»).</summary>
        private void RenderBoth()
        {
            _ra = Render(_s.a, _s.a.seed);
            _rb = Render(_s.b, SeedOf(_s.b));
        }
    }
}
