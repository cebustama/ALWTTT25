using ALWTTT.Characters.Band;
using ALWTTT.Data;
using ALWTTT.Managers;
using ALWTTT.Utils;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ALWTTT.Map
{
    /// <summary>
    /// [MAP-DEMO-1] Linear demo map (D-MAP-1..3=A): a fixed sequence of nodes
    /// drawn over a hand-made map image — the band's last gigs before the
    /// Worm Queen. Thin by design: no generation, no conflicts, no random
    /// events. The procedural <see cref="SectorMapManager"/> stays untouched
    /// for Phase C.
    ///
    /// Flow:
    /// - Start: cohesion &lt;= 0 → Game Over (D-DIAG-1). Otherwise nodes before
    ///   <see cref="PersistentGameplayData.LinearMapNextNode"/> show as
    ///   completed, that node is the only clickable one, later nodes are
    ///   visible but locked (D-MAP-3: the whole map is visible).
    /// - Click on the active node → <see cref="GigLauncher.Launch"/> with that
    ///   node's <see cref="DemoLaunchConfigSO"/> (D-MAP-DEMO-4=A). The node is
    ///   consumed at launch: win or lose, the run continues on the next node
    ///   (D-MAP-DEMO-2=A). The band roster is applied on the first node only;
    ///   later nodes keep deck and SFX unlocks (preserveRunState, D-MAP-DEMO-1=A).
    /// - The gig returns here through <c>GigManager.ReturnToMap</c> →
    ///   <c>SceneChanger.OpenMapScene</c> (SceneData.sectorMapSceneIndex points
    ///   to this scene in the demo, D-MAP-DEMO-3=A). The last node is the boss:
    ///   <c>isFinalEncounter</c> = true, so its win ends on the WinPanel.
    /// </summary>
    public class LinearMapController : MonoBehaviour
    {
        private const string DebugTag = "[LinearMap]";

        [Serializable]
        public class LinearMapNode
        {
            [Tooltip("Node placed in the scene over the map image (NodePrefab).")]
            public SectorNodeVisual visual;

            [Tooltip("Encounter + tuning for this node. The roster is read on " +
                "the first node only.")]
            public DemoLaunchConfigSO launchConfig;

            public string title = "Gig";
            [TextArea] public string description;

            // [S10 / D5=A] Random node: when this list has options, the node shows
            // randomTitle/randomDescription and plays ONE of these gigs, drawn by weight
            // from the run seed (same seed, same gig). launchConfig/title/description
            // above are then ignored. Empty list = fixed node, as before.
            [Tooltip("[S10] Random node: one of these gigs, drawn by weight from the run " +
                "seed. Empty = fixed node (launchConfig above).")]
            public List<RandomOption> randomOptions = new List<RandomOption>();
            public string randomTitle = "?";
            [TextArea] public string randomDescription = "Nadie sabe quién vendrá esta noche.";

            public bool IsRandom => randomOptions != null && randomOptions.Count > 0;

            // [S11 MAPA-2 / D4=A] The map is a graph: the nodes reachable from this one.
            // Two or more = a fork; the branch not taken closes. Empty = the next node of the
            // list (the old linear map keeps working untouched).
            [Tooltip("[S11] Índices de los nodos siguientes. Dos o más = bifurcación. " +
                "Vacío = el siguiente de la lista.")]
            public List<int> next = new List<int>();
        }

        // [S10 / D5=A] One possible gig of a random node.
        [Serializable]
        public class RandomOption
        {
            public DemoLaunchConfigSO launchConfig;
            [Min(0f), Tooltip("Relative weight: 1 and 1 = 50 % each; 3 and 1 = 75 % / 25 %.")]
            public float weight = 1f;
            [Tooltip("Shown once the node has been played.")]
            public string title = "Gig";
            [TextArea] public string description;
        }

        // [MAP-DEMO-2] Gigs the band already played before the demo starts:
        // decor only (completed look, tooltip, no click), joined by the path.
        [Serializable]
        public class PastStop
        {
            public SectorNodeVisual visual;
            public string title = "Gig";
            [TextArea] public string description;
        }

        [Header("Nodes (the first one starts; the last one is the boss; see «next»)")]
        [SerializeField] private List<LinearMapNode> nodes = new List<LinearMapNode>();

        [Header("Past gigs (in tour order, before the start anchor)")]
        [SerializeField] private List<PastStop> pastStops = new List<PastStop>();

        [Header("Boss preview (shown while hovering the last node)")]
        [SerializeField, Tooltip("UI object in a Screen Space canvas: portrait, " +
            "name, traits. Hidden at start; never blocks the pointer.")]
        private GameObject bossPreview;

        [Header("Ship")]
        [SerializeField] private ShipController shipPrefab;
        [SerializeField, Tooltip("Where the ship waits before the first node.")]
        private Transform startAnchor;

        [Header("Launch dependencies (same assets as MainMenuController)")]
        [SerializeField] private GigSetupRosterSO setupRoster;
        [SerializeField] private GigFlowSettingsSO flowSettings;
        [SerializeField] private SceneChanger sceneChanger;

        [Header("Look")]
        [SerializeField] private Color gigColor = Color.white;
        [SerializeField] private Color bossColor = new Color(1f, 0.45f, 0.45f);
        [SerializeField] private float nodeScale = 0.5f;
        [SerializeField, Range(0f, 1f)] private float lockedAlpha = 0.6f;
        [SerializeField] private float activePulseAmount = 0.12f;
        [SerializeField] private float activePulseSpeed = 3f;
        [SerializeField, Tooltip("[S11] Colour of a node on the path not taken (closed).")]
        private Color closedColor = new Color(0.32f, 0.30f, 0.38f, 0.55f);
        [SerializeField, Range(0f, 1f), Tooltip("[S11] Path alpha towards a closed node.")]
        private float pathClosedAlpha = 0.12f;

        [Header("HUD")]
        [SerializeField] private TextMeshProUGUI cohesionText;

        // [S5 NAVE-1] Where a gig launched from this map returns (D2=A: the
        // ship hub). Map keeps the MAP-DEMO-1 behaviour for test scenes.
        [Header("Return (S5)")]
        [SerializeField, Tooltip("Where the gig returns. Ship = ship hub " +
            "(demo flow, S5); Map = back to this map (MAP-DEMO-1).")]
        private GigRunContext.GigReturnDestination gigReturnDestination =
            GigRunContext.GigReturnDestination.Ship;

        // [MAP-DEMO-2] On the first node the camera starts over the part of the
        // map the band has already toured and eases to its scene position.
        [Header("Intro pan (first node only)")]
        [SerializeField] private bool playIntroPan = true;
        [SerializeField, Tooltip("Empty if Camera.main.")] private Camera mapCamera;
        [SerializeField, Tooltip("Where the camera starts (X/Y only). Its scene " +
            "position is where it ends.")]
        private Transform introPanStart;
        [SerializeField] private float introPanDelay = 0.4f;
        [SerializeField] private float introPanDuration = 3.5f;
        [SerializeField, Tooltip("X = time 0..1, Y = progress 0..1.")]
        private AnimationCurve introPanEasing = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        // [MAP-DEMO-2] Dotted path through the nodes, built from dot sprites.
        [Header("Path (dotted line)")]
        [SerializeField] private bool drawPath = true;
        [SerializeField] private bool pathFromStartAnchor = true;
        [SerializeField] private Color pathColor = new Color(1f, 0.3f, 0.3f, 0.9f);
        [SerializeField, Range(0f, 1f)] private float pathTraveledAlpha = 0.35f;
        [SerializeField] private float pathDotSize = 0.5f;
        [SerializeField] private float pathDotSpacing = 1.2f;
        [SerializeField, Tooltip("Free space left around each node (world units).")]
        private float pathNodeClearance = 1f;
        [SerializeField, Tooltip("Sorting order relative to the nodes (-1 = just behind).")]
        private int pathSortingOffset = -1;

        private static Sprite s_dotSprite;

        private ShipController _ship;
        private int _activeIndex = -1;   // first open node (logs, intro pan)
        // [S11 MAPA-2] Played nodes, nodes playable now, nodes closed by a fork.
        private readonly HashSet<int> _played = new HashSet<int>();
        private readonly HashSet<int> _active = new HashSet<int>();
        private readonly HashSet<int> _closed = new HashSet<int>();
        // [S11] No gig twice in a run: configs already played, and what each played «?» drew.
        private readonly HashSet<DemoLaunchConfigSO> _used = new HashSet<DemoLaunchConfigSO>();
        private readonly Dictionary<int, RandomOption> _picks = new Dictionary<int, RandomOption>();
        private bool _launching;
        private bool _introPlaying;

        private PersistentGameplayData PD =>
            GameManager.Instance != null ? GameManager.Instance.PersistentGameplayData : null;

        private void Awake()
        {
            if (sceneChanger == null)
                sceneChanger = FindFirstObjectByType<SceneChanger>();
        }

        private void Start()
        {
            var pd = PD;
            if (pd == null)
            {
                Debug.LogError($"{DebugTag} PersistentGameplayData is null; map inert.");
                return;
            }

            if (cohesionText != null)
                cohesionText.text = $"Cohesión: {pd.BandCohesion}";

            // [D-DIAG-1] Cohesion 0 is the only defeat. A lost gig returns here
            // with the penalty already applied by GigManager.ReturnToMap.
            if (pd.BandCohesion <= 0)
            {
                Debug.Log($"{DebugTag} Cohesion={pd.BandCohesion} → Game Over.");
                if (sceneChanger != null) sceneChanger.OpenGameOverScene();
                return;
            }

            ComputeGraphState(pd);
            _activeIndex = _active.Count > 0 ? Min(_active) : nodes.Count;
            Debug.Log($"{DebugTag} Start | NextNode={pd.LinearMapNextNode}/{nodes.Count} | " +
                      $"Cohesion={pd.BandCohesion} | Fans={pd.Fans} | GigsWon={pd.GigsWon}");
            Debug.Log($"[S11] Mapa: jugados [{string.Join(",", pd.LinearMapPath)}] | " +
                      $"abiertos [{string.Join(",", _active)}] | cerrados [{string.Join(",", _closed)}]");

            // [S11 / D5=B] The Queen was won: the tour is over and the map blooms.
            if (pd.MapTourWon)
            {
                BindNodes();
                PlaceShip();
                if (drawPath) BuildPath();
                var points = new List<Transform>();
                foreach (var p in pastStops) if (p?.visual != null) points.Add(p.visual.transform);
                if (startAnchor != null) points.Add(startAnchor);
                foreach (int i in pd.LinearMapPath) { var t = NodeTransform(i); if (t != null) points.Add(t); }
                var reference = nodes.Count > 0 && nodes[0]?.visual != null ? nodes[0].visual.GetComponent<SpriteRenderer>() : null;
                var fx = gameObject.GetComponent<S11MapPollination>();
                if (fx == null) fx = gameObject.AddComponent<S11MapPollination>();
                fx.Play(points, reference, mapCamera, () => { if (sceneChanger != null) sceneChanger.OpenMainMenuScene(); });
                return;
            }

            // Only reachable by losing the boss (a boss win ends on the WinPanel).
            // [COH-1 / D1] The gig already sends a Queen loss to Game Over;
            // this stays as a safety net (e.g. Dev "force lose" → ReturnToMap).
            if (_active.Count == 0)
            {
                Debug.Log($"{DebugTag} All nodes consumed (boss lost) → Game Over.");
                if (sceneChanger != null) sceneChanger.OpenGameOverScene();
                return;
            }

            BindNodes();
            PlaceShip();
            if (drawPath) BuildPath();

            if (playIntroPan && _activeIndex == 0)
                StartCoroutine(IntroPan());
        }

        private IEnumerator IntroPan()
        {
            var cam = mapCamera != null ? mapCamera : Camera.main;
            if (cam == null || introPanStart == null) yield break;

            _introPlaying = true;
            var t = cam.transform;
            Vector3 end = t.position;
            Vector3 start = new Vector3(introPanStart.position.x, introPanStart.position.y, end.z);
            t.position = start;
            Debug.Log($"{DebugTag} Intro pan | {start.x:0.##} → {end.x:0.##} | {introPanDuration}s");

            float time = -introPanDelay;
            while (time < introPanDuration)
            {
                yield return null;
                if (Input.anyKeyDown) break; // any key or click skips
                time += Time.deltaTime;
                float u = Mathf.Clamp01(time / Mathf.Max(0.01f, introPanDuration));
                t.position = Vector3.LerpUnclamped(start, end, introPanEasing.Evaluate(u));
            }

            t.position = end;
            _introPlaying = false;
        }

        private void BuildPath()
        {
            // [S11 MAPA-2] Segments: past gigs → start anchor → node 0, then every edge of
            // the graph. Traveled (dimmed) when both ends were played; almost gone when it
            // leads to or from a closed node (the branch not taken).
            var segs = new List<(Transform a, Transform b, float alpha)>();
            Transform prev = null;
            foreach (var p in pastStops)
            {
                if (p?.visual == null) continue;
                if (prev != null) segs.Add((prev, p.visual.transform, pathTraveledAlpha));
                prev = p.visual.transform;
            }
            if (pathFromStartAnchor && startAnchor != null)
            {
                if (prev != null) segs.Add((prev, startAnchor, pathTraveledAlpha));
                prev = startAnchor;
            }
            if (prev != null && nodes.Count > 0 && nodes[0]?.visual != null)
                segs.Add((prev, nodes[0].visual.transform, _played.Contains(0) ? pathTraveledAlpha : 1f));
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i]?.visual == null) continue;
                foreach (int j in Next(i))
                {
                    if (nodes[j]?.visual == null) continue;
                    float alpha = _closed.Contains(i) || _closed.Contains(j) ? pathClosedAlpha
                                : _played.Contains(i) && _played.Contains(j) ? pathTraveledAlpha : 1f;
                    segs.Add((nodes[i].visual.transform, nodes[j].visual.transform, alpha));
                }
            }
            if (segs.Count == 0) return;

            var reference = nodes[0]?.visual != null
                ? nodes[0].visual.GetComponent<SpriteRenderer>() : null;
            var root = new GameObject("Path").transform;
            root.SetParent(transform, false);
            var sprite = DotSprite();

            foreach (var seg in segs)
            {
                Vector3 a = seg.a.position, b = seg.b.position;
                Vector3 dir = b - a; dir.z = 0f;
                float usable = dir.magnitude - 2f * pathNodeClearance;
                if (usable <= 0f) continue;
                dir.Normalize();

                var color = pathColor;
                color.a *= seg.alpha;

                int count = Mathf.Max(1, Mathf.FloorToInt(usable / pathDotSpacing) + 1);
                float step = count > 1 ? usable / (count - 1) : 0f;
                for (int d = 0; d < count; d++)
                {
                    var dot = new GameObject("Dot").AddComponent<SpriteRenderer>();
                    dot.transform.SetParent(root, false);
                    dot.transform.position = a + dir * (pathNodeClearance + d * step);
                    dot.transform.localScale = Vector3.one * pathDotSize;
                    dot.sprite = sprite;
                    dot.color = color;
                    if (reference != null)
                    {
                        // Same material as the nodes: the default one is lit by
                        // 2D lights and rendered the dots black.
                        dot.sharedMaterial = reference.sharedMaterial;
                        dot.sortingLayerID = reference.sortingLayerID;
                        dot.sortingOrder = reference.sortingOrder + pathSortingOffset;
                    }
                }
            }
        }

        // A soft round dot, generated once (no texture asset needed).
        private static Sprite DotSprite()
        {
            if (s_dotSprite != null) return s_dotSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - dist)));
                }
            tex.Apply();
            s_dotSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return s_dotSprite;
        }

        private void Update()
        {
            if (_active.Count == 0) return;
            float s = nodeScale * (1f + activePulseAmount * Mathf.Sin(Time.time * activePulseSpeed));
            foreach (int i in _active)
            {
                var v = i >= 0 && i < nodes.Count ? nodes[i].visual : null;
                if (v != null) v.transform.localScale = Vector3.one * s;
            }
        }

        private void BindNodes()
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                if (n == null || n.visual == null)
                {
                    Debug.LogError($"{DebugTag} Node {i} has no visual.");
                    continue;
                }

                bool isBoss = i == nodes.Count - 1;
                var state = new SectorNodeState
                {
                    Id = i,
                    Type = isBoss ? Enums.NodeType.Boss : Enums.NodeType.Gig,
                    Completed = _played.Contains(i),
                    Visited = _played.Contains(i),
                    Locked = !_played.Contains(i) && !_active.Contains(i),
                };

                // [S10] A random node keeps its «?» until it has been played.
                string title = n.title, description = n.description;
                if (n.IsRandom)
                {
                    _picks.TryGetValue(i, out var pick);
                    bool revealed = state.Completed && pick != null;
                    title = revealed ? pick.title : n.randomTitle;
                    description = revealed ? pick.description : n.randomDescription;
                }

                n.visual.UseBoundTooltipOnly = true;
                n.visual.Bind(state, isBoss ? bossColor : gigColor,
                    title, description, sprite: null, scale: nodeScale);

                if (state.Completed) n.visual.SetCompleted(true);
                else if (_closed.Contains(i)) SetColor(n.visual, closedColor);   // [S11] path not taken
                else if (state.Locked) SetAlpha(n.visual, lockedAlpha);

                n.visual.Clicked -= HandleNodeClicked;
                n.visual.Clicked += HandleNodeClicked;

                if (isBoss && bossPreview != null)
                {
                    n.visual.SuppressTooltip = true;
                    n.visual.HoverEnter += _ => bossPreview.SetActive(true);
                    n.visual.HoverExit += _ => bossPreview.SetActive(false);
                }
            }

            for (int i = 0; i < pastStops.Count; i++)
            {
                var p = pastStops[i];
                if (p?.visual == null) continue;
                var state = new SectorNodeState
                {
                    Id = -1 - i, // never matches _activeIndex: not clickable
                    Type = Enums.NodeType.Gig,
                    Completed = true,
                    Visited = true,
                };
                p.visual.UseBoundTooltipOnly = true;
                p.visual.Bind(state, gigColor, p.title, p.description, sprite: null, scale: nodeScale);
                p.visual.SetCompleted(true);
            }

            if (bossPreview != null)
            {
                // The preview must never steal the pointer from the node,
                // or hovering would flicker it on and off.
                var group = bossPreview.GetComponent<CanvasGroup>();
                if (group == null) group = bossPreview.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
                bossPreview.SetActive(false);
            }
        }

        private void PlaceShip()
        {
            if (shipPrefab == null) return;

            // Ship sits on the last played node, or on the start anchor.
            Transform target = startAnchor;
            var path = PD != null ? PD.LinearMapPath : null;
            int last = path != null && path.Count > 0 ? path[path.Count - 1] : -1;
            if (last >= 0 && last < nodes.Count && nodes[last]?.visual != null)
                target = nodes[last].visual.transform;
            if (target == null) return;

            _ship = Instantiate(shipPrefab);
            _ship.AttachTo(target);
        }

        private static bool DevJumpHeld()
        {
#if UNITY_EDITOR || ALWTTT_DEV
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#else
            return false;
#endif
        }

        private void HandleNodeClicked(SectorNodeVisual visual)
        {
            if (_launching || _introPlaying || visual == null || visual.Node == null) return;

            int index = visual.Node.Id;

            // [S9] Dev jump (editor / ALWTTT_DEV only): Shift + click on a LATER node launches it
            // directly, as if the nodes before it had been played. The band still comes from the
            // dormitory when no gig has been played yet (see `first` below).
            bool devJump = index >= 0 && index < nodes.Count && !_active.Contains(index)
                && !_played.Contains(index) && DevJumpHeld();
            if (devJump)
                Debug.Log($"[S9] Salto de nodo (dev) | {_activeIndex} → {index} '{nodes[index].title}'");

            if (!_active.Contains(index) && !devJump)
            {
                Debug.Log($"{DebugTag} Click on node {index} ignored (open=[{string.Join(",", _active)}]).");
                return;
            }

            var node = nodes[index];
            var config = node.launchConfig;
            string nodeTitle = node.title;
            if (node.IsRandom)
            {
                var pick = ResolveRandom(node, index, log: true);
                config = pick != null ? pick.launchConfig : null;
                if (pick != null) nodeTitle = pick.title;
            }
            string reason = "launchConfig is null.";
            if (config == null || !config.IsValid(out reason))
            {
                Debug.LogError($"{DebugTag} Node {index} launch config invalid: {reason}");
                return;
            }

            var runConfig = config.ToRunConfig(gigReturnDestination);
            if (runConfig == null) return; // ToRunConfig already logged.

            // [S9] "First" = no gig played yet in this run (equals index == 0 in the normal flow;
            // differs only after a dev jump, which must still apply the dormitory band).
            bool first = PD.LinearMapPath.Count == 0;
            bool isBoss = index == nodes.Count - 1;
            runConfig.preserveRunState = !first;

            var pd = PD;

            // [S6 NAVE-2] The first node plays the band picked in the dormitory
            // (D2=A); without a pick it falls back to the config roster.
            List<MusicianBase> roster = null;
            if (first)
            {
                bool chosen = pd.HasChosenBand;
                roster = chosen ? new List<MusicianBase>(pd.ChosenBandRoster)
                                : config.ResolvedBandRoster;
                runConfig.deckLabel = DeckLabel(roster);
                Debug.Log($"[S6] Map → Gig 1 | lineup={(chosen ? pd.ChosenLineupId : "config")} | " +
                          $"musicians={roster.Count} | deck={runConfig.deckLabel}");
            }

            int previous = pd.LinearMapNextNode;
            // Consumed at launch (D-MAP-DEMO-2=A). [S11] The path remembers WHICH node:
            // at a fork, the other branch closes from now on.
            pd.LinearMapPath.Add(index);
            pd.LinearMapNextNode = pd.LinearMapPath.Count;
            foreach (int other in _active)
                if (other != index)
                    Debug.Log($"[S11] Mapa: elegido el nodo {index} «{nodeTitle}»; se cierra el {other} «{nodes[other].title}».");

            Debug.Log($"{DebugTag} Launch node {index} '{nodeTitle}' | " +
                      $"Encounter={config.Encounter.GetLabel()} | Boss={isBoss} | " +
                      $"PreserveRunState={runConfig.preserveRunState}");
            Debug.Log($"[S5] Map → Gig | node {index} '{nodeTitle}' | " +
                      $"returns to {gigReturnDestination}");

            _launching = GigLauncher.Launch(
                runConfig: runConfig,
                bandRoster: roster,
                setupRoster: setupRoster,
                flowSettings: flowSettings,
                isFinalEncounter: isBoss,
                sceneChanger: sceneChanger,
                callerTag: "LinearMap");

            if (!_launching)
            {
                pd.LinearMapPath.RemoveAt(pd.LinearMapPath.Count - 1);
                pd.LinearMapNextNode = previous;
            }
        }

        /// <summary>
        /// [S5 NAVE-1] Wire to the map's «Volver a la nave» button OnClick.
        /// Leaves the map without consuming a node.
        /// </summary>
        public void OnBackToShipPressed()
        {
            if (_launching || sceneChanger == null) return;
            _launching = true; // one transition per click
            Debug.Log($"[S5] Map → Ship | NextNode={_activeIndex}");
            sceneChanger.OpenShipScene();
        }

        /// <summary>
        /// [S10] Rolls the run seed if this run has none yet. MainMenu calls it on a fresh
        /// run (with the dev settings, so a pinned seed wins); the map calls it lazily
        /// (dev = null) for scenes opened directly in the editor.
        /// </summary>
        public static int EnsureRunSeed(PersistentGameplayData pd, GigDevSettingsSO dev)
        {
            if (pd == null) return 0;
            if (pd.RunSeed != 0) return pd.RunSeed;

            bool pinned = dev != null && dev.UsePinnedRunSeed;
            int seed = pinned ? dev.PinnedRunSeed : 0;
            while (seed == 0) seed = Guid.NewGuid().GetHashCode() & int.MaxValue;
            pd.RunSeed = seed;
            Debug.Log($"[S10] Semilla de partida = {seed} ({(pinned ? "fijada en GigDevSettings" : "al azar")})");
            return seed;
        }

        // [S10 / D5=A] Deterministic weighted draw: the same run seed and node index
        // always give the same option, so the node can be re-bound (map re-entered,
        // tooltip after the gig) without re-rolling.
        private RandomOption ResolveRandom(LinearMapNode node, int index, bool log = false)
        {
            var pd = PD;
            int seed = EnsureRunSeed(pd, null);

            // [S11] A gig already played in this run is out of the draw, unless nothing is left.
            bool anyFree = false, anyUsed = false;
            foreach (var o in node.randomOptions)
            {
                if (!Valid(o)) continue;
                if (_used.Contains(o.launchConfig)) anyUsed = true; else anyFree = true;
            }
            bool skipUsed = anyFree && anyUsed;
            bool Ok(RandomOption o) => Valid(o) && !(skipUsed && _used.Contains(o.launchConfig));

            float total = 0f;
            foreach (var o in node.randomOptions)
                if (Ok(o)) total += o.weight;
            if (total <= 0f)
            {
                Debug.LogError($"{DebugTag} [S10] Nodo aleatorio {index}: ninguna opción válida " +
                               "(falta launchConfig o el peso es 0).");
                return null;
            }

            var rng = new System.Random(unchecked(seed * 486187739 + (index + 1) * 16777619));
            double roll = rng.NextDouble() * total;
            RandomOption chosen = null;
            double acc = 0;
            foreach (var o in node.randomOptions)
            {
                if (!Ok(o)) continue;
                acc += o.weight;
                chosen = o;
                if (roll < acc) break;
            }

            if (log)
            {
                var parts = new List<string>();
                foreach (var o in node.randomOptions)
                    if (Ok(o))
                        parts.Add($"{o.title} {100f * o.weight / total:0.#}%");
                if (skipUsed) Debug.Log($"[S11] Nodo aleatorio {index}: fuera del sorteo los ya jugados.");
                Debug.Log($"[S10] Nodo aleatorio {index} | semilla={seed} | " +
                          $"opciones: {string.Join(", ", parts)} | sale: {chosen?.title}");
            }
            return chosen;
        }

        private static bool Valid(RandomOption o) => o != null && o.launchConfig != null && o.weight > 0f;

        // [S6 NAVE-2] Same format as DemoLaunchConfigSO.ToRunConfig, but from
        // the roster that actually plays.
        private static string DeckLabel(List<MusicianBase> roster)
        {
            var ids = new List<string>(roster.Count);
            foreach (var m in roster)
                if (m != null && m.MusicianCharacterData != null)
                    ids.Add(m.MusicianCharacterData.CharacterId);
            return ids.Count > 0 ? "<auto:" + string.Join("+", ids) + ">" : "<auto:<empty>>";
        }

        // ── [S11 MAPA-2 / D4=A] Graph ─────────────────────────────────────────

        /// <summary>Nodes reachable from <paramref name="i"/>: its «next» list, or i + 1
        /// when the list is empty (linear default).</summary>
        public IEnumerable<int> Next(int i)
        {
            if (i < 0 || i >= nodes.Count || nodes[i] == null) yield break;
            var list = nodes[i].next;
            if (list != null && list.Count > 0)
            {
                foreach (int j in list)
                    if (j >= 0 && j < nodes.Count && j != i) yield return j;
            }
            else if (i + 1 < nodes.Count) yield return i + 1;
        }

        public int NodeCount => nodes.Count;
        public string NodeTitle(int i) => i >= 0 && i < nodes.Count && nodes[i] != null ? nodes[i].title : "?";
        public Transform NodeTransform(int i) =>
            i >= 0 && i < nodes.Count && nodes[i]?.visual != null ? nodes[i].visual.transform : null;

        private void ComputeGraphState(PersistentGameplayData pd)
        {
            var path = pd.LinearMapPath;
            // A run from before MAPA-2 (only the counter): it was linear, 0..n-1.
            if (path.Count == 0 && pd.LinearMapNextNode > 0)
                for (int i = 0; i < pd.LinearMapNextNode; i++) path.Add(i);

            _played.Clear(); _active.Clear(); _closed.Clear();
            foreach (int i in path) _played.Add(i);

            // [S11] Replay the run in order: each played «?» drew among the gigs not played
            // before it (same seed, same path → same draws).
            _used.Clear(); _picks.Clear();
            foreach (int i in path)
            {
                var n = i >= 0 && i < nodes.Count ? nodes[i] : null;
                if (n == null) continue;
                if (n.IsRandom)
                {
                    var p = ResolveRandom(n, i, log: false);
                    _picks[i] = p;
                    if (p?.launchConfig != null) _used.Add(p.launchConfig);
                }
                else if (n.launchConfig != null) _used.Add(n.launchConfig);
            }

            if (path.Count == 0) { if (nodes.Count > 0) _active.Add(0); }
            else foreach (int j in Next(path[path.Count - 1])) if (!_played.Contains(j)) _active.Add(j);

            // Still reachable = forward from the open nodes. Anything else not played is a
            // branch that can no longer be taken.
            var reach = new HashSet<int>(_active);
            var stack = new Stack<int>(_active);
            while (stack.Count > 0)
                foreach (int j in Next(stack.Pop()))
                    if (reach.Add(j)) stack.Push(j);
            for (int i = 0; i < nodes.Count; i++)
                if (!_played.Contains(i) && !reach.Contains(i)) _closed.Add(i);
        }

        private static int Min(HashSet<int> set)
        {
            int m = int.MaxValue;
            foreach (int v in set) m = Mathf.Min(m, v);
            return m;
        }

        private static void SetColor(SectorNodeVisual v, Color c)
        {
            var sr = v.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = c;
        }

#if UNITY_EDITOR
        // [S11] The tour graph in the Scene view: an arrow per edge (yellow; orange at a fork)
        // and «index · title» over each node.
        private void OnDrawGizmos()
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                var a = NodeTransform(i);
                if (a == null) continue;
                int outs = 0;
                foreach (int _ in Next(i)) outs++;
                foreach (int j in Next(i))
                {
                    var b = NodeTransform(j);
                    if (b == null) continue;
                    Gizmos.color = outs > 1 ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.9f, 0.2f);
                    Vector3 pa = a.position, pb = b.position;
                    Gizmos.DrawLine(pa, pb);
                    Vector3 dir = (pb - pa).normalized, side = new Vector3(-dir.y, dir.x, 0f);
                    Vector3 tip = Vector3.Lerp(pa, pb, 0.6f);
                    Gizmos.DrawLine(tip, tip - dir * 0.6f + side * 0.35f);
                    Gizmos.DrawLine(tip, tip - dir * 0.6f - side * 0.35f);
                }
                UnityEditor.Handles.Label(a.position + Vector3.up * 1.2f, $"{i} · {NodeTitle(i)}");
            }
        }
#endif


        private static void SetAlpha(SectorNodeVisual v, float a)
        {
            var sr = v.GetComponent<SpriteRenderer>();
            if (sr == null) return;
            var c = sr.color; c.a = a; sr.color = c;
        }
    }
}
