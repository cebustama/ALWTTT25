using ALWTTT.Status;
using ALWTTT.Status.Runtime;
using ALWTTT.Tooltips;
using ALWTTT.UI;
using ALWTTT.Tutorial;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ALWTTT.Characters
{
    [RequireComponent(typeof(Canvas))]
    public class CharacterCanvas : MonoBehaviour, I2DTooltipTarget
    {
        [Header("References")]
        [SerializeField] protected Slider currentHealthBar;
        [SerializeField] protected TextMeshProUGUI currentHealthText;
        [SerializeField] protected TextMeshProUGUI characterNameText;
        [SerializeField] protected Transform highlightRoot;
        [SerializeField] protected Transform statusIconRoot;
        [SerializeField] protected Transform descriptionRoot;
        [SerializeField] protected HealthBarController healthBar;

        [Header("Status Icons")]
        [Tooltip("Prefab instantiated for each active status. Sprite and stack count " +
                 "are assigned at runtime from the character's StatusEffectContainer.")]
        [SerializeField] protected StatusIconBase statusIconBasePrefab;

        // M1.2: lazy dictionary � entries created on first status application, removed on clear.
        private readonly Dictionary<CharacterStatusId, StatusIconBase> _activeIcons = new();

        private StatusEffectContainer _boundContainer;

        // [S5e-ext] Last meter values pushed through SetCurrentVibe /
        // BandCharacterCanvas.SetCurrentStress. Drives full-bar concealment.
        private int _meterCurrent = -1;
        private int _meterMax = -1;

        /// <summary>[S5e-ext] True once a meter value has been cached and it sits at Max.</summary>
        protected bool IsMeterFull => _meterMax > 0 && _meterCurrent >= _meterMax;
        // [GIG-UI-1] Read access for the band summary tooltip (BandCharacterCanvas.ShowTooltipInfo).
        protected int MeterCurrent => _meterCurrent;
        protected int MeterMax => _meterMax;

        /// <summary>[S4b] True when this canvas shows its status tooltips inside its own hover
        /// column (StatusIconBase then stays quiet). Musicians only, for now.</summary>
        public virtual bool ListsStatusesInHoverColumn => false;

        /// <summary>[S4b] The status icons currently shown (some may be animating out).</summary>
        protected IEnumerable<StatusIconBase> ActiveStatusIcons => _activeIcons.Values;
        protected StatusEffectContainer BoundContainer => _boundContainer;


        // [BIGNUM-1r3 / D-BN-17=A] Prediction override for the S5e-ext bar policy.
        // That policy hides a FULL bar because "there is no information to convey".
        // A predicted-loss segment IS information about a full bar, so while one is
        // showing the bar stays visible. Set by AudienceCharacterCanvas from the live
        // projection; band canvases never set it and keep the old behaviour exactly.
        private bool _predictionVisible;

        /// <summary>[BIGNUM-1r3 / D-BN-17=A] Keep the bar visible while a predicted
        /// segment is on it, even at full meter. Applies the steady-state rule at once.</summary>
        protected void SetPredictionVisible(bool visible)
        {
            if (_predictionVisible == visible) return;
            _predictionVisible = visible;
            UpdateVisibility();
        }

        /// <summary>[CARD-UX-1] Rect of the primary meter bar (musician Stress /
        /// audience Vibe) for world→screen tutorial highlights. Null-safe.</summary>
        public RectTransform MeterBarRect =>
            currentHealthBar != null ? currentHealthBar.transform as RectTransform : null;

        /// <summary>
        /// [S5e-ext] Cache the latest meter state. Called by SetCurrentVibe here
        /// and by BandCharacterCanvas.SetCurrentStress. Must run BEFORE
        /// UpdateVisibility so the steady-state rule sees fresh values.
        /// </summary>
        protected void CacheMeterValue(int current, int max)
        {
            _meterCurrent = current;
            _meterMax = max;
        }

        #region Setup

        public void InitCanvas(string characterName)
        {
            characterNameText.text = characterName;
            // [S11] Bars, icons and intents draw over every character sprite (musicians sort
            // 0..10; shouts sit at 500 above this).
            var cv = GetComponent<Canvas>();
            if (cv != null && cv.renderMode == RenderMode.WorldSpace && cv.sortingOrder < S11CanvasSortingOrder)
                cv.sortingOrder = S11CanvasSortingOrder;
            if (S11BarAboveHead && isActiveAndEnabled) StartCoroutine(S11PlaceBarAboveHeadNextFrame());
            // No pre-population � icons are created lazily via container events.
        }

        /// <summary>
        /// Wire this canvas to a character's StatusEffectContainer.
        /// Call once after the container exists (e.g. in BuildCharacter, after base.BuildCharacter).
        /// </summary>
        public void BindStatusContainer(StatusEffectContainer container)
        {
            // Unbind previous if any
            if (_boundContainer != null)
            {
                _boundContainer.OnStatusChanged -= HandleStatusChanged;
                _boundContainer.OnStatusCleared -= HandleStatusCleared;
                _boundContainer.OnStatusApplied -= HandleStatusApplied;
            }

            _boundContainer = container;

            if (_boundContainer != null)
            {
                _boundContainer.OnStatusChanged += HandleStatusChanged;
                _boundContainer.OnStatusCleared += HandleStatusCleared;
                _boundContainer.OnStatusApplied += HandleStatusApplied;
            }
        }

        private void OnDestroy()
        {
            // Safety: unsubscribe to avoid leaks if canvas is destroyed before unbind.
            BindStatusContainer(null);
        }

        #endregion

        #region Status Icon Event Handlers

        private void HandleStatusApplied(CharacterStatusId id, int deltaStacks)
        {
            // If icon doesn't exist yet, create it.
            if (!_activeIcons.ContainsKey(id))
                TryCreateIcon(id);

            else if (_activeIcons.TryGetValue(id, out var again) && again != null)
                again.PlayAppear();   // [S11] re-applied: pop again so the player sees it land

            // Update stack count (container fires OnStatusApplied with delta,
            // but we want total stacks � read from container).
            if (_activeIcons.TryGetValue(id, out var icon) && _boundContainer != null)
            {
                int totalStacks = _boundContainer.GetStacks(id);
                icon.SetStatusValue(totalStacks);
            }
        }

        private void HandleStatusChanged(CharacterStatusId id, int newStacks)
        {
            if (!_activeIcons.TryGetValue(id, out var icon))
            {
                // Status changed but no icon yet � try to create.
                TryCreateIcon(id);
                if (!_activeIcons.TryGetValue(id, out icon)) return;
            }

            icon.SetStatusValue(newStacks);
        }

        private void HandleStatusCleared(CharacterStatusId id)
        {
            if (_activeIcons.TryGetValue(id, out var icon))
            {
                // M1.8: detach from dictionary BEFORE playing disappear.
                // If the status is re-applied while this icon is still animating out,
                // HandleStatusApplied will create a fresh icon rather than collide.
                // The detached icon self-destroys when its disappear coroutine finishes.
                _activeIcons.Remove(id);

                if (icon != null)
                    icon.PlayDisappear();
            }
        }

        private bool _s11Scaled;
        protected const int S11CanvasSortingOrder = 200;

        /// <summary>[S11 / D29=A] Status row sits right on top of the bar (audience).</summary>
        protected virtual bool S11StatusRowOnBar => false;
        /// <summary>[S11 / D29=A] Dark plate behind each status icon.</summary>
        protected virtual bool S11StatusIconPlate => false;

        private CharacterBase _s11Owner;
        /// <summary>[S11] Screen rect of the character's sprite plus its bar, for the tooltip to
        /// stay clear of. Null when nothing can be measured.</summary>
        public Rect? S11AvoidScreenRect()
        {
            var cam = Camera.main;
            if (cam == null) return null;
            if (_s11Owner == null) _s11Owner = GetComponentInParent<CharacterBase>();
            bool any = false;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            void Add(Vector3 world)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, world);
                min = Vector2.Min(min, p); max = Vector2.Max(max, p); any = true;
            }
            // [S11] Only the bar: it is UI, centred on the character and about as wide as the
            // body. Sprite bounds (transparent margins) and colliders both overshot and threw the
            // column far to the right (Claudio 28-nov, two rounds).
            var bar = healthBar != null ? healthBar.transform as RectTransform
                    : currentHealthBar != null ? currentHealthBar.transform as RectTransform : null;
            if (bar != null && bar.gameObject.activeInHierarchy)
            {
                var c = new Vector3[4];
                bar.GetWorldCorners(c);
                foreach (var w in c) Add(w);
            }
            return any ? Rect.MinMaxRect(min.x, min.y, max.x, max.y) : (Rect?)null;
        }

        // [S11 / D29=A] Icons and bar form ONE block under the character (Claudio 28-nov): the
        // icon row takes the place where the bar's top was, hanging down, and the bar moves
        // down by one icon height. Done once, with the first icon (its size is known then).
        private bool _s11RowPlaced;

        /// <summary>[S11] Bar sits just above the head (musicians: it fell on Ziggy's face).</summary>
        protected virtual bool S11BarAboveHead => false;
        protected Transform S11TooltipAnchor { get; private set; }

        /// <summary>[S11] Bounds of what is actually DRAWN, in the owner's local space: the sprite's
        /// tight mesh (Unity trims the transparent margins when the sprite's Mesh Type is Tight).
        /// False when the sprite is a plain quad (Full Rect): then it cannot tell body from margin.</summary>
        private static bool S11DrawnLocalBounds(Transform root, SpriteRenderer sr, out Bounds lb)
        {
            lb = default;
            if (root == null || sr == null || sr.sprite == null) return false;
            var v = sr.sprite.vertices;
            if (v == null || v.Length <= 4) return false;   // Full Rect quad: no information
            var m = root.worldToLocalMatrix * sr.transform.localToWorldMatrix;
            bool first = true;
            foreach (var p2 in v)
            {
                var p = new Vector3(sr.flipX ? -p2.x : p2.x, sr.flipY ? -p2.y : p2.y, 0f);
                var q = m.MultiplyPoint3x4(p);
                if (first) { lb = new Bounds(q, Vector3.zero); first = false; } else lb.Encapsulate(q);
            }
            return true;
        }

        // [S11] Collider, tooltip anchor and bar all come from the DRAWN body, measured once
        // (Claudio 28-nov: «¿cómo lo solucionamos de verdad?»). The box the cards target was
        // authored by hand per prefab and did not match the art (Conito only took cards above his
        // head; the tooltip and the bar inherited the same error).
        private System.Collections.IEnumerator S11PlaceBarAboveHeadNextFrame()
        {
            yield return null;   // after the formation placed the character
            yield return null;
            if (_s11Owner == null) _s11Owner = GetComponentInParent<CharacterBase>();
            var root = _s11Owner != null ? _s11Owner.transform : null;
            var sr = _s11Owner != null ? _s11Owner.SpriteRenderer : null;
            if (!S11DrawnLocalBounds(root, sr, out var lb))
            {
                Debug.Log($"[S11] Cuerpo: '{(root != null ? root.name : name)}' sin malla ajustada (Mesh Type ≠ Tight o sin sprite); " +
                          "colisionador, tooltip y barra quedan como estaban.");
                yield break;
            }

            var box = _s11Owner.GetComponent<BoxCollider>();
            if (box != null)
            {
                var oldC = box.center; var oldS = box.size;
                box.center = new Vector3(lb.center.x, lb.center.y, box.center.z);
                box.size = new Vector3(lb.size.x, lb.size.y, box.size.z);
                Debug.Log($"[S11] Cuerpo: '{root.name}' colisionador {oldS.x:0.00}×{oldS.y:0.00} en ({oldC.x:0.00},{oldC.y:0.00}) " +
                          $"→ {lb.size.x:0.00}×{lb.size.y:0.00} en ({lb.center.x:0.00},{lb.center.y:0.00}).");
            }

            var anchor = new GameObject("S11TooltipAnchor").transform;
            anchor.SetParent(root, false);
            anchor.localPosition = new Vector3(lb.max.x, lb.max.y, 0f);
            S11TooltipAnchor = anchor;

            // The bar FOLLOWS the head every frame (LateUpdate). A one-off move was computed while
            // the musician was still walking in from its spawn point, so every bar ended ~8 units
            // too high (Claudio 28-nov, smoke 19).
            _s11HeadLocal = new Vector3(lb.center.x, lb.max.y, 0f);
            _s11BarFollowsHead = true;
            Debug.Log($"[S11] Barra: '{root.name}' sigue la cabeza (cabeza local {lb.center.x:0.00}, {lb.max.y:0.00}).");
            // [S11] Narrower bar (Claudio 28-nov): width of the rect, so the number keeps its size.
            var barRt = healthBar != null ? healthBar.transform as RectTransform
                      : currentHealthBar != null ? currentHealthBar.transform as RectTransform : null;
            if (barRt != null) barRt.sizeDelta = new Vector2(barRt.sizeDelta.x * S11BarWidthScale, barRt.sizeDelta.y);
            // S11DumpGeometry("t0", lb);   // [S11][GEO] kept for the next layout bug
        }

        // [S11][GEO] Debug dump: every transform in the chain, with world position and scale, plus
        // screen points, to see where the bar math goes wrong. Remove once smoke 19 passes.
        private static string S11Path(Transform t)
        {
            var s = t.name;
            for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return s;
        }
        private static string S11V(Vector3 v) => $"({v.x:0.00},{v.y:0.00},{v.z:0.00})";
        private void S11DumpGeometry(string when, Bounds lb)
        {
            var cam = Camera.main;
            var root = _s11Owner != null ? _s11Owner.transform : null;
            var sr = _s11Owner != null ? _s11Owner.SpriteRenderer : null;
            var bar = healthBar != null ? healthBar.transform as RectTransform
                    : currentHealthBar != null ? currentHealthBar.transform as RectTransform : null;
            var sb = new System.Text.StringBuilder();
            sb.Append($"[S11][GEO] {when} '{(root != null ? root.name : name)}'\n");
            if (cam != null)
                sb.Append($"  cam {S11Path(cam.transform)} pos {S11V(cam.transform.position)} ortho={cam.orthographic} size={cam.orthographicSize:0.00} screen {Screen.width}x{Screen.height}\n");
            if (root != null)
                sb.Append($"  root {S11Path(root)} pos {S11V(root.position)} lossy {S11V(root.lossyScale)} local {S11V(root.localScale)}\n");
            if (sr != null)
            {
                sb.Append($"  sprite {S11Path(sr.transform)} '{(sr.sprite != null ? sr.sprite.name : "-")}' pos {S11V(sr.transform.position)} lossy {S11V(sr.transform.lossyScale)} " +
                          $"verts={(sr.sprite != null ? sr.sprite.vertices.Length : 0)} bounds min {S11V(sr.bounds.min)} max {S11V(sr.bounds.max)}\n");
                if (cam != null) sb.Append($"  sprite top screen {S11V(cam.WorldToScreenPoint(sr.bounds.max))}\n");
            }
            if (root != null)
            {
                var head = root.TransformPoint(_s11HeadLocal);
                sb.Append($"  drawn local min {S11V(lb.min)} max {S11V(lb.max)} -> head world {S11V(head)}" +
                          (cam != null ? $" screen {S11V(cam.WorldToScreenPoint(head))}" : "") + "\n");
            }
            var cv = GetComponent<Canvas>();
            sb.Append($"  canvas {S11Path(transform)} mode={(cv != null ? cv.renderMode.ToString() : "-")} pos {S11V(transform.position)} lossy {S11V(transform.lossyScale)}\n");
            if (bar != null)
            {
                bar.GetWorldCorners(_s11Corners);
                var center = (_s11Corners[0] + _s11Corners[2]) * 0.5f;
                sb.Append($"  bar {S11Path(bar)} pos {S11V(bar.position)} anchored ({bar.anchoredPosition.x:0.00},{bar.anchoredPosition.y:0.00}) lossy {S11V(bar.lossyScale)} " +
                          $"center {S11V(center)} h {(_s11Corners[1] - _s11Corners[0]).magnitude:0.00}" +
                          (cam != null ? $" screen {S11V(cam.WorldToScreenPoint(center))}" : "") + "\n");
                for (var p = bar.parent; p != null && p != transform.parent; p = p.parent)
                    sb.Append($"    parent {p.name} pos {S11V(p.position)} local {S11V(p.localPosition)} lossy {S11V(p.lossyScale)}\n");
            }
            if (descriptionRoot != null)
                sb.Append($"  descriptionRoot pos {S11V(descriptionRoot.position)}\n");
            Debug.Log(sb.ToString());
        }

        private Vector3 _s11HeadLocal;
        protected virtual float S11BarGapWorld => 0.55f;
        protected virtual float S11BarWidthScale => 0.7f;
        private bool _s11BarFollowsHead;
        private readonly Vector3[] _s11Corners = new Vector3[4];

        private void LateUpdate()
        {
            if (!_s11BarFollowsHead || _s11Owner == null) return;
            var bar = healthBar != null ? healthBar.transform as RectTransform
                    : currentHealthBar != null ? currentHealthBar.transform as RectTransform : null;
            if (bar == null) return;
            bar.GetWorldCorners(_s11Corners);
            Vector3 up = _s11Corners[1] - _s11Corners[0];
            if (up.sqrMagnitude <= 0f) return;
            // [S11][GEO] The bar's RectTransform is ~9 world units tall (the drawn strip is a thin
            // band at its centre), so «one bar height above the head» threw it ~8 units up. Use a
            // fixed gap in world units instead (ortho size 5.5: 0.3 u ≈ 30 px at 1080p).
            Vector3 headTop = _s11Owner.transform.TransformPoint(_s11HeadLocal);
            // Conito and Ziggy read lower than their drawn top (hat tip, raised arm): a bit more.
            string rn = _s11Owner.name;
            float extra = rn.Contains("Conito") || rn.Contains("Ziggy") ? 0.25f : 0f;
            Vector3 target = headTop + up.normalized * (S11BarGapWorld + extra);
            Vector3 center = (_s11Corners[0] + _s11Corners[2]) * 0.5f;
            var moveBy = target - center;
            moveBy.z = 0f;
            if (moveBy.sqrMagnitude > 1e-6f) bar.position += moveBy;
        }
        private void S11PlaceRowAndBar(StatusIconBase firstIcon)
        {
            _s11RowPlaced = true;
            var bar = healthBar != null ? healthBar.transform as RectTransform
                    : currentHealthBar != null ? currentHealthBar.transform as RectTransform : null;
            if (bar == null || !(statusIconRoot is RectTransform row)) return;
            var c = new Vector3[4];
            bar.GetWorldCorners(c);                     // 0 BL, 1 TL, 2 TR, 3 BR
            Vector3 up = (c[1] - c[0]).normalized;
            Vector3 barTop = (c[1] + c[2]) * 0.5f;
            var ic = new Vector3[4];
            ((RectTransform)firstIcon.transform).GetWorldCorners(ic);
            float iconH = (ic[1] - ic[0]).magnitude;
            float gap = (c[1] - c[0]).magnitude * 0.3f;

            Vector3 barBottom = (c[0] + c[3]) * 0.5f;
            row.pivot = new Vector2(0.5f, 1f);
            row.position = barBottom - up * gap;
            Debug.Log($"[S11] Estados: '{name}' fila de iconos bajo la barra (bloque bajo el personaje; icono {iconH:0.00}).");
        }
        /// <summary>[S11] Status icon row size and lift (canvas units); audience overrides.</summary>
        protected virtual float S11StatusIconScale => 1f;
        protected virtual float S11StatusIconLift => 0f;

        private void TryCreateIcon(CharacterStatusId id)
        {
            if (_activeIcons.ContainsKey(id)) return;

            if (statusIconBasePrefab == null)
            {
                Debug.LogWarning(
                    $"[CharacterCanvas] '{name}' has no StatusIconBase prefab assigned. " +
                    $"Cannot display status icon for '{id}'. " +
                    $"Assign 'statusIconBasePrefab' on the canvas component.",
                    this);
                return;
            }

            if (_boundContainer == null) return;
            if (!_boundContainer.TryGet(id, out var instance) || instance == null) return;

            var def = instance.Definition;
            if (def == null) return;

            if (def.IconSprite == null)
            {
                Debug.LogWarning(
                    $"[CharacterCanvas] StatusEffectSO '{def.name}' (key='{def.StatusKey}') " +
                    $"has no IconSprite assigned. Status will apply but no icon will display.",
                    def);
                return;
            }

            // [S11] Audience status icons were too small to read from the seat.
            if (!_s11Scaled && (S11StatusIconScale != 1f || S11StatusIconLift != 0f))
            {
                statusIconRoot.localScale *= S11StatusIconScale;
                if (statusIconRoot is RectTransform rt) rt.anchoredPosition += new Vector2(0f, S11StatusIconLift);
                else statusIconRoot.localPosition += new Vector3(0f, S11StatusIconLift, 0f);
                _s11Scaled = true;
            }
            var clone = Instantiate(statusIconBasePrefab, statusIconRoot);
            clone.SetStatus(def.IconSprite);
            clone.BindTooltipSource(def, _boundContainer, id);
            if (S11StatusIconPlate) S11AddPlate(clone);
            if (S11StatusRowOnBar && !_s11RowPlaced) S11PlaceRowAndBar(clone);
            _activeIcons[id] = clone;

            // [CARD-UX-1 / D1=C] Register the fresh icon as a tutorial highlight
            // target. Icons spawn exactly when the status applies (= when the
            // dialog fires), so registry last-registered-wins points at the right
            // icon by construction.
            ALWTTT.Tutorial.TutorialHighlightSpawnHook.AttachToStatusIcon(
                clone, id, musicianSide: this is Band.BandCharacterCanvas);

            // M1.8: trigger appear popup animation.
            clone.PlayAppear();
        }

        #endregion

        #region Public Methods

        // [LEGIB-1b] Last values, so a projection change can re-render the text alone.
        private int _textCurrent;
        private int _textMax = -1;

        public void UpdateHealthText(int currentHealth, int maxHealth)
        {
            float fill = (float)currentHealth / maxHealth;
            currentHealthBar.value = fill;
            _textCurrent = currentHealth;
            _textMax = maxHealth;
            RefreshHealthText();
        }

        /// <summary>[LEGIB-1b] Re-render the bar text from the last values.</summary>
        protected void RefreshHealthText()
        {
            if (currentHealthText == null || _textMax < 0) return;
            currentHealthText.text = FormatHealthText(_textCurrent, _textMax);
        }

        /// <summary>[LEGIB-1b] "current/max"; BandCharacterCanvas shows the projected value.</summary>
        protected virtual string FormatHealthText(int current, int max) => $"{current}/{max}";

        public void SetCurrentVibe(int current, int max, float duration)
        {
            CacheMeterValue(current, max); // [S5e-ext]
            healthBar?.SetCurrentValue(current, max, duration);
        }

        // [PRES-1b T6] Null-guarded: a prefab without HighlightRoot degrades to
        // "no outline", it must not NRE the whole hover chain.
        public void SetHighlight(bool open)
        {
            if (highlightRoot != null)
                highlightRoot.gameObject.SetActive(open);
        }

        // [S5e-ext] Bar visibility policy (supersedes the pre-S5e "hidden until
        // damaged" convention and the transitional post-S5e "always visible"):
        //   - meter at Max  -> bar hidden (no information to convey)
        //   - meter below Max -> bar persistently visible (including at 0:
        //     an empty bar reads as collapsed/conquered)
        //   - hover (pointer enter/exit via MusicianBase/AudienceCharacterBase)
        //     -> reveal while hovered; on exit, re-conceal only if full.
        // UpdateVisibility applies the steady-state rule directly on the bar and
        // deliberately does NOT route through the Show/HideContextual virtuals,
        // so meter changes no longer toggle hover-only chrome (e.g. the band
        // stats panel) as a side effect.

        private void SetBarVisible(bool visible)
        {
            if (healthBar != null && healthBar.CanvasGroup != null)
                healthBar.CanvasGroup.alpha = visible ? 1f : 0f;
        }

        /// <summary>Steady-state rule; called on every meter change.</summary>
        public void UpdateVisibility()
        {
            SetBarVisible(!IsMeterFull || _predictionVisible); // [BIGNUM-1r3 / D-BN-17=A]
        }

        public virtual void HideContextual()
        {
            // [BIGNUM-1r3 / D-BN-17=A] A full bar carrying a prediction must survive
            // pointer-exit; otherwise the ghost would blink out from under the cursor.
            if (IsMeterFull && !_predictionVisible)
                SetBarVisible(false);
        }

        /// <summary>Hover-enter reveal: always shows the bar, full or not.</summary>
        public virtual void ShowContextual()
        {
            SetBarVisible(true);
        }

        #endregion

        #region Pointer Events
        public void OnPointerEnter(PointerEventData eventData)
        {
            ShowTooltipInfo();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            OnCanvasPointerExit();
        }

        /// <summary>[GIG-UI-1] Default: hide. AudienceCharacterCanvas overrides it so leaving
        /// the intent icon does not wipe a tooltip the body hover still owns.</summary>
        protected virtual void OnCanvasPointerExit()
        {
            HideTooltipInfo(TooltipManager.Instance);
        }
        #endregion

        #region Tooltips
        /// <summary>
        /// Status tooltip content is intentionally not displayed in M1.2.
        /// M1.3 (Tooltip pipeline extension) will source tooltip content from
        /// StatusEffectSO directly (DisplayName + description field to be added).
        /// Subclasses may override to show their own tooltips (e.g. audience ability).
        /// </summary>
        protected virtual void ShowTooltipInfo()
        {
            // M1.3 will populate this from SO-derived data.
        }

        public void ShowTooltipInfo(TooltipManager tooltipManager,
            string content, string header = "",
            Transform tooltipStaticTransform = null, Camera cam = null, float delayShow = 0)
        {
            ShowTooltipInfo(tooltipManager, content, header, tooltipStaticTransform, cam,
                delayShow, TooltipKind.Default);
        }

        /// <summary>[GIG-UI-1] Same as the interface member, plus the panel colour kind
        /// (TooltipStyleSO). A separate overload because ITooltipTargetBase fixes the
        /// six-parameter signature.</summary>
        public void ShowTooltipInfo(TooltipManager tooltipManager,
            string content, string header, Transform tooltipStaticTransform,
            Camera cam, float delayShow, TooltipKind kind)
        {
            if (tooltipManager == null) return;
            if (ALWTTT.Tutorial.TutorialOverlayView.AnyShowing) return;   // [S10]
            // [S11] Beside the drawn body: top-right of the head, growing down (audience layout).
            if (S11TooltipAnchor != null && tooltipStaticTransform == descriptionRoot)
            {
                var offset = tooltipManager.Style != null ? tooltipManager.Style.AudienceColumnOffset : new Vector2(8f, 40f);
                tooltipManager.ShowTooltip(content, header, S11TooltipAnchor, null, delayShow,
                    offset, growDown: true, kind: kind);
                return;
            }
            tooltipManager.ShowTooltip(
                content, header, tooltipStaticTransform, cam, delayShow, kind: kind);
        }

        // [S11 / D29=A] Dark rounded-ish plate behind the icon so it reads over any background.
        private static void S11AddPlate(StatusIconBase icon)
        {
            var img = icon.S11StatusImage;
            if (img == null) return;
            if (img.transform == icon.transform)
            {
                // Root image: move the art to a child drawn on top, turn the root into the plate.
                var art = new GameObject("S11Art", typeof(RectTransform), typeof(Image));
                var art_rt = (RectTransform)art.transform;
                art_rt.SetParent(icon.transform, false);
                art_rt.SetAsFirstSibling();                 // under the stack number
                art_rt.anchorMin = Vector2.zero; art_rt.anchorMax = Vector2.one;
                var size = ((RectTransform)icon.transform).rect.size;
                float pad = Mathf.Min(size.x, size.y) * 0.12f;
                art_rt.offsetMin = new Vector2(pad, pad); art_rt.offsetMax = new Vector2(-pad, -pad);
                var artImg = art.GetComponent<Image>();
                artImg.sprite = img.sprite; artImg.preserveAspect = true; artImg.raycastTarget = false;
                artImg.color = img.color;
                img.sprite = null;
                img.color = new Color(0.06f, 0.04f, 0.14f, 0.8f);
                return;
            }
            var go = new GameObject("S11Plate", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(img.transform.parent, false);
            rt.SetSiblingIndex(img.transform.GetSiblingIndex());   // just behind the icon
            var irt = (RectTransform)img.transform;
            rt.anchorMin = irt.anchorMin; rt.anchorMax = irt.anchorMax; rt.pivot = irt.pivot;
            rt.anchoredPosition = irt.anchoredPosition;
            rt.sizeDelta = irt.sizeDelta + new Vector2(10f, 10f);
            var bg = go.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.04f, 0.14f, 0.78f);
            bg.raycastTarget = false;
        }

        public void HideTooltipInfo(TooltipManager tooltipManager)
        {
            if (tooltipManager == null) return;
            tooltipManager.HideTooltip();
        }
        #endregion
    }
}