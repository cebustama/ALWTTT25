using ALWTTT.Cards;
using ALWTTT.Enums;
using ALWTTT.Sensory;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ALWTTT.Managers
{
    public class DeckManager : MonoBehaviour
    {
        private const string DebugTag = "<color=magenta>DeckManager:</color>";

        // ---- [LOG-1 / D-LOG-3=B] Log gating ------------------------------
        // This class shipped entirely ungated and fires on every draw, drag
        // and discard, which is a large share of the console during a gig.
        // Every Debug.Log here was mechanically rewritten to LogV; the message
        // text is byte-identical, only the gate is new. Debug.LogWarning and
        // Debug.LogError were deliberately NOT touched.
        //
        // Fail-OPEN when there is no GigManager: this switch is a gig dev
        // setting, and outside a gig (deck editor, menus) it does not apply --
        // going silent there would hide diagnostics the toggle never governed.
        private static bool VerboseLogs
        {
            get
            {
                // [SONG-PANEL-1 / F-SP1-5] GigManager.VerboseLogsEnabled is compiled in every
                // build; DevSettings is not (DBG-C1). Same fail-open behaviour as before.
                var gm = GigManager.Instance;
                if (gm == null) return true;         // no gig: unchanged behaviour
                return gm.VerboseLogsEnabled;
            }
        }

        private static void LogV(string msg)
        {
            if (VerboseLogs) Debug.Log(msg);
        }

        public static DeckManager Instance;

        [Header("Controllers")]
        [SerializeField] private HandController handController;

        public List<CardDefinition> DrawPile { get; private set; } =
            new List<CardDefinition>();
        public List<CardDefinition> HandPile { get; private set; } =
            new List<CardDefinition>();
        public List<CardDefinition> DiscardPile { get; private set; } =
            new List<CardDefinition>();
        public List<CardDefinition> ExhaustPile { get; private set; } =
            new List<CardDefinition>();

#if ALWTTT_DEV
        // [DEV-HAND-1] Fixed deck for controlled tests (D21=B): when set, the
        // draw pile IS this list, draws take the top card, and an empty draw
        // pile refills from the discard in THIS order (no shuffle, no M4.5
        // guarantees). Reset by SetGameDeck, i.e. every gig starts normal.
        private List<CardDefinition> _devFixedDeck;
        public bool DevFixedDeckActive => _devFixedDeck != null;

        public void DevSetFixedDeck(List<CardDefinition> cards)
        {
            _devFixedDeck = new List<CardDefinition>(cards);
            DrawPile.Clear();
            DiscardPile.Clear();
            DrawPile.AddRange(cards);
            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();
        }
#endif

        #region Cache
        public HandController HandController => handController;
        private GameManager GameManager => GameManager.Instance;
        private UIManager UIManager => UIManager.Instance;
        #endregion

        // M4.5: last-turn summary surfaced to Dev Mode overlay.
        private string _lastTurnGuaranteeSummary = "";
        public string LastTurnGuaranteeSummary => _lastTurnGuaranteeSummary;

        private void Awake()
        {
            if (Instance)
            {
                Destroy(gameObject);
                return;
            }
            else
            {
                Instance = this;
            }
        }

        // [ETEREA-1 / D1=A] A "turn" is one song: ethereal cards fade when the song ends, BEFORE the
        // audience turn, so a card the audience slips in during its turn lives through the next
        // song. Subscribed here (not edited into GigManager): Start runs after every Awake of the
        // scene, so GigManager.Instance is set when there is a gig; the ship scene has none.
        private GigManager _fadeSource;

        private void Start()
        {
            _fadeSource = GigManager.Instance;
            if (_fadeSource != null) _fadeSource.OnGigSongFeedbackReady += OnSongEndedFadeEthereal;
        }

        private void OnDestroy()
        {
            if (_fadeSource != null) _fadeSource.OnGigSongFeedbackReady -= OnSongEndedFadeEthereal;
        }

        private void OnSongEndedFadeEthereal(ALWTTT.Music.SongFeedbackContext _)
        {
            if (!animateFade || HandController == null)
            {
                RunFadeEffects(FadeEtherealHand("fin de la canción"));
                return;
            }
            // [D7=B] The piles change now (same frame as before: telemetry, counters and the
            // next draw see the truth); only the card objects stay alive for the show.
            var objects = new List<CardBase>();
            var faded = FadeEtherealHand("fin de la canción", objects);
            if (faded.Count == 0) return;
            IsFadePresenting = true;   // set before StartCoroutine: GigManager may check it this frame
            StartCoroutine(FadePresentationRoutine(faded, objects));
        }

        // ---- [ETEREA-1 / D7=B] Fade presentation ----------------------------------------
        // Each faded card leaves the hand, rises to the centre, pops with "¡Se desvanece!",
        // fires its fade effects there and dissolves into the exhaust pile. GigManager waits
        // for IsFadePresenting before the audience turn (and before the final-song Vibe), so
        // the order the player sees is the order the game resolves.
        [Header("Ethereal fade (ETEREA-1 / D7=B)")]
        [SerializeField] private bool animateFade = true;
        [SerializeField, Tooltip("Centre of the show, in HandController local space.")]
        private Vector3 fadeCenterLocal = new Vector3(0f, 1.2f, -0.5f);
        [SerializeField, Min(0f)] private float fadeRiseSeconds = 0.35f;
        [SerializeField, Min(0f)] private float fadeHoldSeconds = 0.7f;
        [SerializeField, Min(0f), Tooltip("[ETEREA-2] Extra hold when the fade effects hurt a musician, so the hit is read.")]
        private float fadeHitExtraHoldSeconds = 0.9f;
        [SerializeField, Min(0f)] private float fadeExitSeconds = 0.45f;
        [SerializeField, Min(0.1f)] private float fadePopScale = 1.3f;
        [SerializeField, Min(0.1f)] private float fadeLabelSize = 1f;
        [SerializeField] private Vector3 fadeLabelOffsetLocal = new Vector3(0f, 1.1f, -0.3f);
        [SerializeField] private Color fadeLabelColor = new Color(0.62f, 0.93f, 0.95f);   // the Fade tooltip cyan

        /// <summary>[D7=B] True while faded cards are on show; GigManager waits on it.</summary>
        public bool IsFadePresenting { get; private set; }

        private System.Collections.IEnumerator FadePresentationRoutine(List<CardDefinition> defs, List<CardBase> objects)
        {
            var hc = HandController;
            // CompositionSession.End hides the hand right after this event, and the hand camera
            // (the only one that draws cards) goes with it. Let End finish, remember what it
            // wanted, keep the hand on for the show and give that state back afterwards.
            yield return null;
            bool wasVisible = hc != null && hc.gameObject.activeSelf;
            if (hc != null) { hc.gameObject.SetActive(true); hc.DisableDragging(); }
            Debug.Log($"[ETEREA] presentación: {defs.Count} carta(s) | mano visible antes={wasVisible}");

            for (int i = 0; i < defs.Count; i++)
            {
                var card = i < objects.Count ? objects[i] : null;
                if (card == null || hc == null) { RunFadeEffectsFor(defs[i]); continue; }
                yield return AnimateFadeCard(card, defs[i], hc);
            }

            if (hc != null)
            {
                hc.gameObject.SetActive(wasVisible);
                if (wasVisible) hc.EnableDragging();
            }
            IsFadePresenting = false;
            Debug.Log("[ETEREA] presentación terminada → turno del público");
        }

        private System.Collections.IEnumerator AnimateFadeCard(CardBase card, CardDefinition def, HandController hc)
        {
            var t = card.transform;
            foreach (var col in card.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            foreach (var col in card.GetComponentsInChildren<Collider2D>(true)) col.enabled = false;

            Vector3 p0 = t.position, s0 = t.localScale;
            Quaternion r0 = t.rotation, rUp = hc.transform.rotation;
            Vector3 center = hc.transform.TransformPoint(fadeCenterLocal);
            Vector3 sPop = s0 * fadePopScale;

            // 1) rise to the centre, upright, a little bigger
            for (float e = 0f; e < fadeRiseSeconds; e += Time.deltaTime)
            {
                if (card == null) yield break;
                float k = Mathf.SmoothStep(0f, 1f, e / fadeRiseSeconds);
                t.position = Vector3.Lerp(p0, center, k);
                t.rotation = Quaternion.Slerp(r0, rUp, k);
                t.localScale = Vector3.Lerp(s0, sPop, k);
                yield return null;
            }
            if (card == null) yield break;
            t.position = center; t.rotation = rUp; t.localScale = sPop;

            // 2) pop: label + the fade effects land now (their numbers show on the characters)
            FxManager.Instance?.SpawnPunchTextOnLayer(
                hc.transform.TransformPoint(fadeLabelOffsetLocal),
                ALWTTT.Tooltips.GameText.Format(ALWTTT.Tooltips.GameTextTemplateIds.UiCardFading),
                fadeLabelColor, fadeLabelSize, card.gameObject.layer, 500);
            // [ETEREA-2 / playtest 2026-12-01] "No se nota": when the fade hurts a musician, say so.
            // Who took it is read from the Stress pools around the effects (targets are random):
            // a sound, a zoom on that musician and a longer hold before the card leaves.
            var gmHit = GigManager.Instance;
            var band = gmHit != null ? gmHit.CurrentMusicianCharacterList : null;
            var before = new List<int>();
            if (band != null) foreach (var m in band) before.Add(m != null && m.MusicianStats != null ? m.MusicianStats.CurrentStress : 0);
            RunFadeEffectsFor(def);
            ALWTTT.Characters.Band.MusicianBase hurt = null; int worst = 0;
            if (band != null)
                for (int i = 0; i < band.Count && i < before.Count; i++)
                {
                    var m = band[i];
                    int d = m != null && m.MusicianStats != null ? Mathf.Abs(m.MusicianStats.CurrentStress - before[i]) : 0;
                    if (d > worst) { worst = d; hurt = m; }
                }
            float hold = fadeHoldSeconds;
            if (hurt != null)
            {
                hold += fadeHitExtraHoldSeconds;
                AudioManager.Instance?.PlayOneShot(ALWTTT.Characters.S11AudienceJuice.Clip("CardSFX-AddStress"), jitter: false);
                gmHit.RequestZoom(hurt.transform, S11ZoomMoment.FadeHit);
                Debug.Log($"[ETEREA-2] golpe al desvanecerse: {hurt.name} ({worst} de Stress) | zoom + espera {hold:0.0}s");
            }
            for (float e = 0f; e < hold; e += Time.deltaTime)
            {
                if (card == null) yield break;
                float k = e / Mathf.Max(0.0001f, hold);
                t.localScale = sPop * (1f + 0.06f * Mathf.Sin(k * Mathf.PI));   // a breath, not a shake
                yield return null;
            }

            // 3) dissolve into the exhaust pile
            var groups = new List<CanvasGroup>();
            foreach (var c in card.GetComponentsInChildren<Canvas>(true))
            {
                var g = c.GetComponent<CanvasGroup>();
                groups.Add(g != null ? g : c.gameObject.AddComponent<CanvasGroup>());
            }
            Vector3 end = hc.ExhaustTransform != null ? hc.ExhaustTransform.position : center;
            for (float e = 0f; e < fadeExitSeconds; e += Time.deltaTime)
            {
                if (card == null) yield break;
                float k = Mathf.SmoothStep(0f, 1f, e / fadeExitSeconds);
                t.position = Vector3.Lerp(center, end, k);
                t.localScale = Vector3.Lerp(sPop, sPop * 0.25f, k);
                foreach (var g in groups) if (g != null) g.alpha = 1f - k;
                yield return null;
            }
            if (card != null) Destroy(card.gameObject);
        }

        /// <summary>
        /// [ETEREA-1 / D4=A] Each faded card fires its "on fade" list (payload.FadeEffects)
        /// through the card pipeline (CardBase.RunEffectList), so the same events and logs
        /// come out as when a card is played. Performer = the card's fixed musician, or none
        /// (any-musician and audience cards): then Self finds no one and the effect fizzles.
        /// Drained in this frame: GigManager starts the audience turn right after this event
        /// and is not ours to make wait, so waits (delay) are dropped. Bonus loops are skipped
        /// (the song is over).
        /// </summary>
        public void RunFadeEffects(List<CardDefinition> faded)
        {
            if (faded == null) return;
            foreach (var def in faded) RunFadeEffectsFor(def);
        }

        private void RunFadeEffectsFor(CardDefinition def)
        {
            var gm = GigManager.Instance;
            if (gm == null) return;
            {
                var payload = def != null ? def.Payload : null;
                var fx = payload != null ? payload.FadeEffects : null;
                if (fx == null || fx.Count == 0) return;

                ALWTTT.Characters.Band.MusicianBase performer = null;
                if (def.RequiresFixedPerformer && gm.CurrentMusicianCharacterList != null)
                    performer = gm.CurrentMusicianCharacterList.Find(m =>
                        m != null && m.MusicianCharacterData != null &&
                        m.MusicianCharacterData.CharacterType == def.FixedPerformerType);

                // [D5=A] Nobody chooses a target for a faded card. A single chosen target is an
                // authoring error: say so by name instead of leaving only "resolved 0 targets".
                for (int i = 0; i < fx.Count; i++)
                    if (NeedsChosenTarget(fx[i], out var tt))
                        Debug.LogError($"[ETEREA] '{def.Id}': el efecto al desvanecerse #{i} " +
                                       $"({fx[i].GetType().Name}) apunta a {tt}, que pide elegir. " +
                                       "Usa All*, Random*, AudienceTall o Self.");

                Debug.Log($"[ETEREA] efecto al desvanecerse: {CardNames(new[] { def })} → " +
                          $"{fx.Count} efecto(s) | intérprete: {(performer != null ? performer.name : "ninguno")}");

                var run = ALWTTT.CardBase.RunEffectList(def, fx, performer, null,
                    gm.CurrentAudienceCharacterList, gm.CurrentMusicianCharacterList,
                    skipBonusLoop: true);
                while (run.MoveNext()) { }
            }
        }

        private static bool NeedsChosenTarget(ALWTTT.Cards.Effects.CardEffectSpec e, out ActionTargetType t)
        {
            switch (e)
            {
                case ALWTTT.Cards.Effects.ApplyStatusEffectSpec a: t = a.targetType; break;
                case ALWTTT.Cards.Effects.ModifyVibeSpec v: t = v.targetType; break;
                case ALWTTT.Cards.Effects.ModifyStressSpec s: t = s.targetType; break;
                case ALWTTT.Cards.Effects.RevealPreferencesSpec r: t = r.targetType; break;
                default: t = default; return false;
            }
            return t == ActionTargetType.AudienceCharacter || t == ActionTargetType.Musician;
        }

        /// <summary>
        /// [ETEREA-1] Every ethereal card still in hand is exhausted: out of the deck until the gig
        /// ends (D2=A; ExhaustPile is cleared at gig start). Returns the cards that faded, so the
        /// next step (effects on fade) can run them.
        /// </summary>
        /// <summary>[ETEREA-1 / 3f] Raised after the hand fades, with the cards that faded (never
        /// empty). Read-only listeners (dev telemetry); raised before their fade effects run.</summary>
        public static event Action<IReadOnlyList<CardDefinition>> EtherealFaded;

        /// <param name="keepObjects">[D7=B] When given, the card objects are taken out of the hand
        /// but not destroyed: they are added here for the fade presentation, which destroys them.</param>
        public List<CardDefinition> FadeEtherealHand(string reason, List<CardBase> keepObjects = null)
        {
            var faded = new List<CardDefinition>();
            if (HandController == null || HandController.Hand == null) return faded;

            var snapshot = new List<CardBase>(HandController.Hand);
            foreach (var card in snapshot)
            {
                var def = card != null ? card.CardDefinition : null;
                if (def == null || !def.IsEthereal) continue;
                faded.Add(def);
                MoveToExhaust(card, destroy: keepObjects == null);
                keepObjects?.Add(card);
            }

            if (faded.Count > 0)
            {
                if (UIManager != null && UIManager.GigCanvas != null)
                    UIManager.GigCanvas.SetPileTexts();
                Debug.Log($"[ETEREA] {reason}: se desvanecen {faded.Count} → agotadas: {CardNames(faded)} " +
                          $"| mano ({HandPile.Count}): {CardNames(HandPile)} | agotadas {ExhaustPile.Count}");
                try { EtherealFaded?.Invoke(faded); }
                catch (Exception ex) { Debug.LogError($"[ETEREA] EtherealFaded listener failed: {ex}"); }
            }
            return faded;
        }

        // [ETEREA-1] The one exhaust path. CardBase.Exhaust() is an empty stub, so until now a card
        // with exhaustAfterPlay stayed in HandPile and its object stayed on screen (no game card
        // uses the flag, which is why nobody saw it). Hand → ExhaustPile, object destroyed now.
        private void MoveToExhaust(CardBase card, bool destroy = true)
        {
            if (card == null) return;
            var def = card.CardDefinition;
            if (def != null)
            {
                HandPile.Remove(def);
                ExhaustPile.Add(def);
            }
            HandController?.Hand?.Remove(card);
            if (destroy && card.gameObject != null) Destroy(card.gameObject);
        }

        // ---- [ETEREA-2] Cards the audience slips in (gig scope) ---------------------------
        // The card goes into the piles only, never into PersistentGameplayData: GigManager.SetupDeck
        // (ClearAll + SetGameDeck) rebuilds the piles from the run deck at every gig start and
        // ClearPiles runs at gig end, so it is gone with the gig and needs no clean-up (D4).

        /// <summary>[ETEREA-2] Raised once per card added by the audience: card, who gave it
        /// (CharacterId or name), where it landed ("hand" | "draw" | "discard"). Read-only
        /// listeners (dev telemetry).</summary>
        public static event Action<CardDefinition, string, string> AudienceCardAdded;

        [Header("Card from the audience (ETEREA-2)")]
        [SerializeField] private bool animateArrival = true;
        [SerializeField, Min(0f)] private float arrivalFlySeconds = 0.45f;
        [SerializeField, Min(0f)] private float arrivalHoldSeconds = 0.6f;
        [SerializeField, Min(0f)] private float arrivalExitSeconds = 0.4f;
        [SerializeField] private Color arrivalLabelColor = new Color(0.72f, 0.66f, 0.95f);

        /// <summary>[ETEREA-2 / D2=A] Adds <paramref name="count"/> copies of a card given by an
        /// audience member. Hand: seen at once; a full hand (or no hand) sends it to the discard
        /// pile. DrawPile: shuffled in. The piles change in this frame; only the show is animated.</summary>
        public void AddAudienceCard(CardDefinition def, int count,
            ALWTTT.Actions.AudienceCardDestination destination, ALWTTT.Characters.CharacterBase source)
        {
            if (def == null || count <= 0) return;
            string from = source is ALWTTT.Characters.Audience.AudienceCharacterBase a && !string.IsNullOrEmpty(a.CharacterId)
                ? a.CharacterId : (source != null ? source.name : "?");

            for (int i = 0; i < count; i++)
            {
                string landed;
                switch (destination)
                {
                    case ALWTTT.Actions.AudienceCardDestination.DrawPile:
                        DrawPile.Insert(UnityEngine.Random.Range(0, DrawPile.Count + 1), def);
                        landed = "draw";
                        break;

                    case ALWTTT.Actions.AudienceCardDestination.DiscardPile:
                        DiscardPile.Add(def);
                        landed = "discard";
                        break;

                    default:
                        landed = TryAddAudienceCardToHand(def, source) ? "hand" : "discard";
                        if (landed == "discard") { DiscardPile.Add(def); ShowAudienceCardToDiscard(def, source); }
                        break;
                }

                Debug.Log($"[ETEREA-2] carta del público: {CardNames(new[] { def })} ← {from} → " +
                          $"{(landed == "hand" ? "mano" : landed == "draw" ? "mazo de robo" : "descarte")}" +
                          (destination == ALWTTT.Actions.AudienceCardDestination.Hand && landed != "hand" ? " (mano llena)" : "") +
                          $" | mano ({HandPile.Count}/{MaxHandSize}) · mazo {DrawPile.Count} · descarte {DiscardPile.Count}");

                try { AudienceCardAdded?.Invoke(def, from, landed); }
                catch (Exception ex) { Debug.LogError($"[ETEREA-2] AudienceCardAdded listener failed: {ex}"); }
            }

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();
        }

        private bool TryAddAudienceCardToHand(CardDefinition def, ALWTTT.Characters.CharacterBase source)
        {
            var hc = HandController;
            if (hc == null || hc.DrawTransform == null || GameManager == null || GameManager.GameplayData == null)
                return false;
            if (HandPile.Count >= MaxHandSize) return false;

            var built = BuildArrivalCard(def, hc);
            if (built == null) return false;

            hc.AddCardToHand(built);
            HandPile.Add(def);

            if (animateArrival && isActiveAndEnabled)
                StartCoroutine(ArrivalRoutine(built, def, hc, source, toDiscard: false));
            else EndArrivalWithoutShow(hc);
            return true;
        }

        // Hand full (or no hand): the pile already has the card; this is only the show. The object
        // is never in the hand: it flies to the centre like any arrival and then to the discard pile.
        private void ShowAudienceCardToDiscard(CardDefinition def, ALWTTT.Characters.CharacterBase source)
        {
            var hc = HandController;
            if (!animateArrival || !isActiveAndEnabled || hc == null || hc.DrawTransform == null ||
                GameManager == null) return;
            var built = BuildArrivalCard(def, hc);
            if (built == null) return;
            StartCoroutine(ArrivalRoutine(built, def, hc, source, toDiscard: true));
        }

        // The audience acts with the hand hidden (CompositionSession.End hides it). Show it before
        // building: a card built under an inactive parent starts inactive.
        private CardBase BuildArrivalCard(CardDefinition def, HandController hc)
        {
            bool wasVisible = hc.gameObject.activeSelf;
            if (animateArrival && !wasVisible) { hc.gameObject.SetActive(true); _arrivalShowedHand = true; }

            var built = GameManager.BuildAndGetCard(def, hc.DrawTransform);
            if (built == null)
            {
                Debug.LogError($"[ETEREA-2] BuildAndGetCard devolvió null para '{def.Id}'.");
                EndArrivalWithoutShow(hc);
            }
            return built;
        }

        private void EndArrivalWithoutShow(HandController hc)
        {
            if (!_arrivalShowedHand || _arrivalsRunning != 0) return;
            hc.gameObject.SetActive(false);
            _arrivalShowedHand = false;
        }

        private int _arrivalsRunning;
        private bool _arrivalShowedHand;   // an arrival turned the hidden hand on: turn it off after the last one

        // The piles are already true. The show overrides the card's transform after
        // HandController.Update: it appears over the audience member that gave it, flies to the
        // centre, shows its name, and then travels to where it really went, with the arrival's
        // easing in reverse: down into the hand (the hand then pulls it into its slot) or, when the
        // hand was full, into the discard pile (and the object is destroyed there).
        private System.Collections.IEnumerator ArrivalRoutine(CardBase card, CardDefinition def,
            HandController hc, ALWTTT.Characters.CharacterBase source, bool toDiscard)
        {
            _arrivalsRunning++;
            if (_arrivalShowedHand) hc.DisableDragging();

            var t = card.transform;
            Vector3 sBase = t.localScale;
            Vector3 center = hc.transform.TransformPoint(fadeCenterLocal);
            Vector3 start = center + hc.transform.up * 1.5f;
            var mainCam = Camera.main;
            var handCam = hc.Cam;
            if (source != null && mainCam != null && handCam != null)
            {
                // Same screen point as the audience member, at the hand's depth in the hand camera.
                var anchor = source.TextSpawnRoot != null ? source.TextSpawnRoot : source.transform;
                Vector3 sp = mainCam.WorldToScreenPoint(anchor.position);
                float depth = handCam.WorldToScreenPoint(center).z;
                if (sp.z > 0f && depth > 0f)
                    start = handCam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, depth));
            }
            Quaternion rUp = hc.transform.rotation;
            Vector3 sPop = sBase * fadePopScale;

            // 1) from the audience member to the centre, growing
            for (float e = 0f; e < arrivalFlySeconds; e += Time.deltaTime)
            {
                if (card == null) break;
                float k = Mathf.SmoothStep(0f, 1f, e / arrivalFlySeconds);
                t.position = Vector3.Lerp(start, center, k);
                t.rotation = rUp;
                t.localScale = Vector3.Lerp(sBase * 0.3f, sPop, k);
                yield return new WaitForEndOfFrame();   // after HandController.Update: this pose wins
            }

            // 2) shown to the player, with its name
            if (card != null)
            {
                FxManager.Instance?.SpawnPunchTextOnLayer(
                    hc.transform.TransformPoint(fadeLabelOffsetLocal),
                    "+ " + ALWTTT.Tooltips.GameText.CardName(def),
                    arrivalLabelColor, fadeLabelSize, card.gameObject.layer, 500);

                for (float e = 0f; e < arrivalHoldSeconds; e += Time.deltaTime)
                {
                    if (card == null) break;
                    t.position = center;
                    t.rotation = rUp;
                    t.localScale = sPop;
                    yield return new WaitForEndOfFrame();
                }
            }

            // 3) to where it went: the hand (bottom centre) or the discard pile
            if (card != null)
            {
                Vector3 end = toDiscard
                    ? (hc.DiscardTransform != null ? hc.DiscardTransform.position : center - hc.transform.up * 2f)
                    : hc.transform.position;
                Vector3 sEnd = toDiscard ? sBase * 0.3f : sBase;
                for (float e = 0f; e < arrivalExitSeconds; e += Time.deltaTime)
                {
                    if (card == null) break;
                    float k = Mathf.SmoothStep(0f, 1f, e / arrivalExitSeconds);
                    t.position = Vector3.Lerp(center, end, k);
                    t.rotation = rUp;
                    t.localScale = Vector3.Lerp(sPop, sEnd, k);
                    yield return new WaitForEndOfFrame();
                }
                if (toDiscard && card != null) Destroy(card.gameObject);
            }

            _arrivalsRunning--;
            // Give the hand back as it was, unless the player's turn opened meanwhile (GigManager
            // shows the hand and enables dragging there) or another arrival is still on show.
            var gm = GigManager.Instance;
            bool playerTurn = gm != null && gm.CurrentGigPhase == GigPhase.PlayerTurn;
            if (_arrivalsRunning == 0)
            {
                if (_arrivalShowedHand && !playerTurn && hc != null) hc.gameObject.SetActive(false);
                _arrivalShowedHand = false;
            }
        }

        public void SetGameDeck()
        {
            LogV($"{DebugTag} Setting game deck...");
#if ALWTTT_DEV
            _devFixedDeck = null; // [DEV-HAND-1] GigManager re-applies it after this, if configured
#endif

            var gm = GameManager;
            var pd = gm != null ? gm.PersistentGameplayData : null;
            if (pd == null)
            {
                Debug.LogError($"{DebugTag} Cannot set deck: PersistentGameplayData is null.");
                return;
            }

            void Add(IEnumerable<CardDefinition> src, string label)
            {
                if (src == null) return;
                foreach (var c in src)
                {
                    if (c == null) continue;

                    // Solo metemos cartas v�lidas para el deck mixto
                    if (!c.IsAction && !c.IsComposition)
                    {
                        Debug.LogWarning($"{DebugTag} Skipping non Action/Composition card '{c.name}' from {label}.");
                        continue;
                    }

                    DrawPile.Add(c);
                }
            }

            Add(pd.CurrentActionCards, "Action");
            Add(pd.CurrentCompositionCards, "Composition");

            LogV($"{DebugTag} Deck built: total={DrawPile.Count} " +
                      $"(Action={pd.CurrentActionCards?.Count ?? 0}, Composition={pd.CurrentCompositionCards?.Count ?? 0})");
        }

        /// <summary>[DEV-TUNING-1] Máximo de la mano: GameplayData.MaxCardsOnHand o el ajuste F5.
        /// Único punto de lectura del tope (antes, seis lecturas directas del asset).</summary>
        public int MaxHandSize => ALWTTT.Data.DevTuning.HandMax(GameManager.GameplayData.MaxCardsOnHand);

        // ---- [S10] Draw log: one line per batch (turn start, refill, effect, script) ----
        /// <summary>[S10] Optional reason for the next DrawCards batch (set by the caller).</summary>
        public static string NextDrawReason;
        private int _drawLogDepth;
        private readonly List<CardDefinition> _drawLogBefore = new List<CardDefinition>();

        private void BeginDrawLog()
        {
            if (_drawLogDepth++ != 0) return;
            _drawLogBefore.Clear();
            _drawLogBefore.AddRange(HandPile);
        }

        private void EndDrawLog(string label)
        {
            if (--_drawLogDepth != 0) return;
            var added = new List<CardDefinition>(HandPile);
            foreach (var c in _drawLogBefore) added.Remove(c);
            NextDrawReason = null;
            Debug.Log($"[S10][CARTAS] robo · {label}: {(added.Count == 0 ? "nada" : CardNames(added))} " +
                      $"| mano ({HandPile.Count}): {CardNames(HandPile)} | mazo {DrawPile.Count} · descarte {DiscardPile.Count}");
        }

        public static string CardNames(IEnumerable<CardDefinition> cards)
        {
            var names = new List<string>();
            foreach (var c in cards)
                if (c != null) names.Add(ALWTTT.Tooltips.GameText.CardName(c) +
                    (c.IsFinisher ? " [remate]" : c.IsComposition ? " [comp]" : " [hab]"));
            return names.Count == 0 ? "-" : string.Join(", ", names);
        }

        /// <summary>[S10] Refill draws (draw on Play, draw per loop). In the minimal tutorial:
        /// none during the first song, compositions only afterwards.</summary>
        public void DrawRefill(int n, string label)
        {
            if (n <= 0) return;
            if (ALWTTT.Tutorial.TutorialScriptedDrawQueue.ScriptOnly)
            {
                if (ALWTTT.Tutorial.TutorialScriptedDrawQueue.SuppressRefills)
                {
                    Debug.Log($"[S10][CARTAS] robo · {label}: omitido (tutorial, primera canción)");
                    return;
                }
                int capSet = ALWTTT.Tutorial.TutorialScriptedDrawQueue.RefillHandCap;
                int cap = capSet > 0 ? Mathf.Min(MaxHandSize, capSet) : MaxHandSize;
                BeginDrawLog();
                try
                {
                    for (int i = 0; i < n && HandPile.Count < cap; i++)
                        if (!DrawCardFiltered(c => c.IsComposition && !c.IsFinisher, "TUT refill")) break;
                }
                finally { EndDrawLog(label + $" (solo composiciones, tope {cap})"); }
                return;
            }
            NextDrawReason = label;
            DrawCards(n);
        }

        public void DrawCards(int targetDrawCount)
        {
            // [S10] Minimal tutorial: a draw outside the script (a card effect, e.g. Static Rush)
            // brings compositions only. Abilities and status cards arrive only when the tutorial
            // introduces them (turn 2 / turn 3), never earlier by chance.
            if (ALWTTT.Tutorial.TutorialScriptedDrawQueue.ScriptOnly && targetDrawCount > 0)
            {
                string label = NextDrawReason ?? "robo extra (efecto de carta)";
                BeginDrawLog();
                try
                {
                    for (int i = 0; i < targetDrawCount && HandPile.Count < MaxHandSize; i++)
                        if (!DrawCardFiltered(c => c.IsComposition && !c.IsFinisher, "TUT efecto")) break;
                }
                finally { EndDrawLog(label + " (tutorial: solo composiciones)"); }
                return;
            }
            BeginDrawLog();
            try { DrawCardsCore(targetDrawCount); }
            finally { EndDrawLog(NextDrawReason ?? "robo extra (efecto de carta)"); }
        }

        private void DrawCardsCore(int targetDrawCount)
        {
            if (targetDrawCount <= 0)
            {
                LogV($"{DebugTag} Drawing 0 cards... (requested={targetDrawCount})");
                return;
            }

            if (HandController == null)
            {
                Debug.LogError($"{DebugTag} Cannot draw: HandController is null.");
                return;
            }

            if (HandController.DrawTransform == null)
            {
                Debug.LogError($"{DebugTag} Cannot draw: HandController.DrawTransform is null.");
                return;
            }

            int available = DrawPile.Count + DiscardPile.Count;
            int drawCount = Mathf.Min(targetDrawCount, available);

            LogV(
                $"{DebugTag} Drawing {drawCount} cards... " +
                $"(requested={targetDrawCount}, draw={DrawPile.Count}, discard={DiscardPile.Count}, " +
                $"handBefore={HandController.Hand.Count})"
            );

            for (int i = 0; i < drawCount; i++)
            {
                // Cards on hand limit
                if (MaxHandSize <= HandPile.Count)
                {
                    LogV($"{DebugTag} Max number of cards on hand reached.");
                    break;
                }

                // Reshuffle if no more cards in Draw Pile
                if (DrawPile.Count <= 0)
                {
                    if (DiscardPile.Count <= 0)
                    {
                        Debug.LogWarning(
                            $"{DebugTag} Cannot continue draw: DrawPile empty and DiscardPile empty.");
                        break;
                    }

                    ReshuffleDiscardPile();

                    if (DrawPile.Count <= 0)
                    {
                        Debug.LogError(
                            $"{DebugTag} Reshuffle produced empty DrawPile. Aborting draw.");
                        break;
                    }
                }

                int pick = UnityEngine.Random.Range(0, DrawPile.Count);
#if ALWTTT_DEV
                if (_devFixedDeck != null) pick = 0; // [DEV-HAND-1] top of the fixed deck
#endif
                var randomCard = DrawPile[pick];

                if (randomCard == null)
                {
                    Debug.LogWarning($"{DebugTag} Encountered null CardDefinition in DrawPile. Removing.");
                    DrawPile.Remove(randomCard);
                    i--;
                    continue;
                }

                // Instantiate card as child of HandController.DrawTransform
                var card = GameManager.BuildAndGetCard(
                    randomCard, HandController.DrawTransform);

                if (card == null)
                {
                    Debug.LogError(
                        $"{DebugTag} BuildAndGetCard returned null for '{randomCard.name}'.");
                }
                else
                {
                    if (!card.gameObject.activeInHierarchy)
                    {
                        Debug.LogWarning(
                            $"{DebugTag} Drew '{randomCard.name}' but card GameObject is inactive. " +
                            $"(ParentActive={HandController.DrawTransform.gameObject.activeInHierarchy})"
                        );
                    }

                    HandController.AddCardToHand(card);
                }

                // [CARD-UX-1 / D1=C] Tutorial highlight for driver-registered card ids.
                ALWTTT.Tutorial.TutorialHighlightSpawnHook.AttachToCard(
                    card, HandController != null ? HandController.Cam : null);

                HandPile.Add(randomCard);
                DrawPile.Remove(randomCard);

                if (UIManager != null && UIManager.GigCanvas != null)
                    UIManager.GigCanvas.SetPileTexts();
            }

            LogV($"{DebugTag} Draw complete. handAfter={HandController.Hand.Count} handPile={HandPile.Count} draw={DrawPile.Count} discard={DiscardPile.Count}");

            // TODO: Update card texts based on status effects, etc
            foreach (var cardObject in HandController.Hand)
            {
                // cardObject.UpdateCardText();
            }
        }

        public void ClearPiles()
        {
            DiscardHand();
            DiscardPile.Clear();
            DrawPile.Clear();
            HandPile.Clear();
            ExhaustPile.Clear();
            HandController.Hand.Clear();
        }

        private int CountComposable()
        {
            int n = 0;
            foreach (var c in HandPile) if (c != null && c.IsComposition && !c.IsFinisher) n++;
            return n;
        }

        public void OnCardPlayed(CardBase targetCard)
        {
            //LogV($"{DebugTag} On Card Played...");

            // [S4 D-S4-BUS=B] The one play site that observes BOTH action/SFX cards
            // (via CardBase.Use) and composition cards (bypass-routed via
            // GigManager.TryPlayCompositionCard, with HandController calling this for
            // them). Publish BEFORE discard/exhaust; the CardDefinition SO ref stays
            // valid afterward.
            var playedDef = targetCard != null ? targetCard.CardDefinition : null;
            if (playedDef != null)
            {
                SensoryEventBus.Instance?.Publish(new CardPlayedEvent(
                    playedDef, playedDef.IsComposition, playedDef.IsAction,
                    playedDef.InspirationCost));
            }

            if (targetCard.CardDefinition.ExhaustAfterPlay)
            {
                MoveToExhaust(targetCard);   // [ETEREA-1] was targetCard.Exhaust(), an empty stub
                if (UIManager != null && UIManager.GigCanvas != null)
                    UIManager.GigCanvas.SetPileTexts();
            }
            else
            {
                targetCard.Discard();
            }

            // [S10] One line per play, next to the draw batches.
            if (playedDef != null)
                Debug.Log($"[S10][CARTAS] jugada: {CardNames(new[] { playedDef })} " +
                          $"| mano ({HandPile.Count}): {CardNames(HandPile)}");

            // TODO: UpdateCardText for all other cards
            // Ex. when +STR increase DMG for all cards
        }

        public void DiscardHand()
        {
            // [B2.5 / D-7] Synchronous + sweep-strays + bypass CardBase.Discard()'s
            // IsPlayable/IsExhausted gates. The previous implementation called
            // cardBase.Discard() in a loop, which has two failure modes:
            //   (a) Gated returns — non-playable cards (e.g. action cards during
            //       composition session) skip OnCardDiscarded entirely, leaving
            //       HandPile bookkeeping stale.
            //   (b) Async DiscardRoutine — even for cards that pass the gates,
            //       the destroy is deferred by discardDuration seconds. When the
            //       phase machine advances faster than the animation (which is the
            //       norm with DiscardHandBetweenTurns=true), the GameObjects survive
            //       into the next turn's draw, accumulating as ghosts each cycle.
            //
            // Production discard must be unconditional and immediate. Mirrors the
            // dev path in DevForceHandResetToDiscard (which documents the bug in
            // its own XML comment). DevForceHandResetToDiscard is preserved for
            // explicit dev use with verbose logs.
            if (HandController == null) return;
            if (HandController.Hand == null) return;

            // (1) Sweep stray cards under DrawTransform that aren't tracked in Hand.
            // These accumulate from prior turns where the async path failed to clean up.
            int strayDestroyed = 0;
            if (HandController.DrawTransform != null)
            {
                var parent = HandController.DrawTransform;
                for (int i = parent.childCount - 1; i >= 0; i--)
                {
                    var child = parent.GetChild(i);
                    var cb = child != null ? child.GetComponent<CardBase>() : null;
                    if (cb == null) continue;
                    if (HandController.Hand.Contains(cb)) continue; // tracked, main loop will handle
                    UnityEngine.Object.Destroy(child.gameObject);
                    strayDestroyed++;
                }
            }

            // (2) Discard every tracked card: book Hand → Discard inline, destroy immediately.
            int destroyed = 0;
            var snapshot = new List<CardBase>(HandController.Hand);
            foreach (var card in snapshot)
            {
                if (card == null) continue;

                if (card.CardDefinition != null)
                {
                    HandPile.Remove(card.CardDefinition);
                    DiscardPile.Add(card.CardDefinition);
                }

                if (card.gameObject != null)
                    UnityEngine.Object.Destroy(card.gameObject);

                destroyed++;
            }

            HandController.Hand.Clear();

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();

            if (destroyed > 0 || strayDestroyed > 0)
            {
                LogV($"{DebugTag} DiscardHand complete. " +
                    $"destroyed={destroyed} strayDestroyed={strayDestroyed} " +
                    $"handPile={HandPile.Count} discard={DiscardPile.Count}");
            }
        }

#if ALWTTT_DEV
        /// <summary>
        /// Dev Mode only. Hard-resets the hand without going through CardBase.Discard(),
        /// which gates on IsPlayable/IsExhausted and runs an async coroutine that may
        /// leave ghost GameObjects in the scene when the next PlayerTurn draws new cards.
        /// Moves HandPile entries to DiscardPile and destroys the CardBase GameObjects
        /// immediately. Returns the number of cards destroyed.
        /// </summary>
        public int DevForceHandResetToDiscard()
        {
            const string DevTag = "<color=lime>[DevMode]</color>";

            if (HandController == null)
            {
                Debug.LogWarning($"{DevTag} DeckManager.DevForceHandResetToDiscard: HandController is null. Aborting.");
                return 0;
            }
            if (HandController.Hand == null)
            {
                Debug.LogWarning($"{DevTag} DeckManager.DevForceHandResetToDiscard: HandController.Hand is null. Aborting.");
                return 0;
            }

            LogV($"{DevTag} DeckManager.DevForceHandResetToDiscard: " +
                      $"BEFORE  hand={HandController.Hand.Count}  handPile={HandPile.Count}  " +
                      $"discard={DiscardPile.Count}  draw={DrawPile.Count}");

            // Also sweep any stray card GameObjects parented under DrawTransform but
            // not in the Hand list. These are candidates for "ghost" cards left over
            // from a Discard() coroutine that was abandoned mid-flight.
            int strayDestroyed = 0;
            if (HandController.DrawTransform != null)
            {
                var parent = HandController.DrawTransform;
                for (int i = parent.childCount - 1; i >= 0; i--)
                {
                    var child = parent.GetChild(i);
                    var cb = child != null ? child.GetComponent<CardBase>() : null;
                    if (cb == null) continue;
                    if (HandController.Hand.Contains(cb)) continue; // still tracked, let main loop handle
                    LogV($"{DevTag}   Stray card under DrawTransform destroyed: {child.name}");
                    UnityEngine.Object.Destroy(child.gameObject);
                    strayDestroyed++;
                }
            }

            int destroyed = 0;
            var snapshot = new List<CardBase>(HandController.Hand);
            foreach (var card in snapshot)
            {
                if (card == null) continue;

                if (card.CardDefinition != null)
                {
                    HandPile.Remove(card.CardDefinition);
                    DiscardPile.Add(card.CardDefinition);
                }

                if (card.gameObject != null)
                    UnityEngine.Object.Destroy(card.gameObject);

                destroyed++;
            }

            HandController.Hand.Clear();

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();

            LogV($"{DevTag} DeckManager.DevForceHandResetToDiscard: " +
                      $"AFTER  hand={HandController.Hand.Count}  handPile={HandPile.Count}  " +
                      $"discard={DiscardPile.Count}  draw={DrawPile.Count}  " +
                      $"destroyed={destroyed} strayDestroyed={strayDestroyed}");

            return destroyed;
        }

        // -----------------------------------------------------------------
        // Phase 2 — card spawner (2026-04-17)
        // -----------------------------------------------------------------

        /// <summary>
        /// Dev Mode only. Spawns <paramref name="def"/> directly into the hand
        /// through the normal play pipeline. Gated on PlayerTurn phase, on the
        /// MaxCardsOnHand cap, and on an active HandController.DrawTransform
        /// (the hand-visibility gap from Phase 1, SSoT_Dev_Mode §5).
        ///
        /// The spawned card is added to HandPile (and not to DrawPile), exactly
        /// mirroring the per-card tail of DrawCards(). On play it moves through
        /// HandPile → DiscardPile via the normal OnCardDiscarded path, which
        /// means after one reshuffle cycle the card enters DrawPile organically.
        /// Decision U1 (2026-04-17): accept this "enters deck after reshuffle"
        /// behavior; no ephemeral tagging.
        ///
        /// Returns true iff the card was spawned.
        /// </summary>
        public bool DevSpawnCardToHand(CardDefinition def)
        {
            const string DevTag = "<color=lime>[DevMode]</color>";

            if (def == null)
            {
                Debug.LogWarning($"{DevTag} DevSpawnCardToHand: CardDefinition is null.");
                return false;
            }

            if (!CanDevSpawnToHand(out string reason))
            {
                LogV($"{DevTag} DevSpawnCardToHand skipped ('{def.DisplayName}'): {reason}");
                return false;
            }

            var built = GameManager.BuildAndGetCard(def, HandController.DrawTransform);
            if (built == null)
            {
                Debug.LogError(
                    $"{DevTag} DevSpawnCardToHand: BuildAndGetCard returned null for '{def.DisplayName}'.");
                return false;
            }

            // [CARD-UX-1 / D1=C] Tutorial highlight for driver-registered card ids.
            ALWTTT.Tutorial.TutorialHighlightSpawnHook.AttachToCard(
                built, HandController != null ? HandController.Cam : null);

            if (!built.gameObject.activeInHierarchy)
            {
                // Same defensive log DrawCards emits. Should never fire given the gate
                // above, but logged loudly if it does.
                Debug.LogWarning(
                    $"{DevTag} DevSpawnCardToHand: spawned '{def.DisplayName}' but GameObject is inactive. " +
                    $"(ParentActive={HandController.DrawTransform.gameObject.activeInHierarchy})");
            }

            HandController.AddCardToHand(built);
            HandPile.Add(def);

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();

            int max = GameManager != null && GameManager.GameplayData != null
                ? MaxHandSize
                : -1;

            LogV(
                $"{DevTag} DevSpawnCardToHand: '{def.DisplayName}' → " +
                $"hand={HandController.Hand.Count}/{max}  handPile={HandPile.Count}  " +
                $"discard={DiscardPile.Count}  draw={DrawPile.Count}");

            return true;
        }

        /// <summary>
        /// [DEV-TEST-1] Gives the test cards to the hand. Called by GigManager
        /// at a player-turn open, BEFORE the turn draw (so they fit under the
        /// hand cap) and while the phase is still switching — so it does not
        /// use the PlayerTurn gate of <see cref="DevSpawnCardToHand"/>.
        /// Test cards never live in the deck: copies in the draw or discard
        /// pile are removed first, so a played test card comes back only
        /// through this path. Cards already in the hand are not duplicated.
        /// <paramref name="canPlay"/> skips cards whose musician is not in the
        /// band. Returns the number given.
        /// </summary>
        public int DevGiveTestCards(
            IReadOnlyList<CardDefinition> cards,
            Func<CardDefinition, bool> canPlay)
        {
            const string Tag = "<color=lime>[DEV-TEST-1]</color>";
            if (cards == null || cards.Count == 0) return 0;

            var set = new List<CardDefinition>();
            foreach (var c in cards) if (c != null && !set.Contains(c)) set.Add(c);
            // [DEV-HAND-1] A fixed deck is never edited: TEST cards listed in it stay.
            int purged = _devFixedDeck != null ? 0
                : DrawPile.RemoveAll(set.Contains) + DiscardPile.RemoveAll(set.Contains);

            if (HandController == null || HandController.DrawTransform == null ||
                GameManager == null || GameManager.GameplayData == null)
            {
                Debug.LogWarning($"{Tag} No hand to give the test cards to.");
                return 0;
            }

            int max = MaxHandSize;
            int given = 0;
            var skipped = new List<string>();
            foreach (var def in set)
            {
                if (HandPile.Contains(def)) continue;
                if (canPlay != null && !canPlay(def)) { skipped.Add($"{def.DisplayName} (musician not in band)"); continue; }
                if (HandPile.Count >= max) { skipped.Add($"{def.DisplayName} (hand full {HandPile.Count}/{max})"); continue; }

                var built = GameManager.BuildAndGetCard(def, HandController.DrawTransform);
                if (built == null) { skipped.Add($"{def.DisplayName} (build failed)"); continue; }
                HandController.AddCardToHand(built);
                HandPile.Add(def);
                given++;
            }

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();

            Debug.Log($"{Tag} Test cards: given={given} purgedFromPiles={purged} " +
                      $"hand={HandPile.Count}/{max}" +
                      (skipped.Count > 0 ? $" skipped=[{string.Join("; ", skipped)}]" : ""));
            return given;
        }

        /// <summary>
        /// Dev Mode only. Returns true iff DevSpawnCardToHand would succeed right now.
        /// Overload without the out parameter for callers that only need the bool.
        /// </summary>
        public bool CanDevSpawnToHand() => CanDevSpawnToHand(out _);

        /// <summary>
        /// Dev Mode only. Returns true iff DevSpawnCardToHand would succeed right now,
        /// and sets <paramref name="reason"/> to a short human-readable explanation
        /// either way. Centralizes all gate checks so the overlay stays dumb.
        /// </summary>
        public bool CanDevSpawnToHand(out string reason)
        {
            if (HandController == null)
            {
                reason = "HandController is null";
                return false;
            }
            if (HandController.DrawTransform == null)
            {
                reason = "HandController.DrawTransform is null";
                return false;
            }
            if (!HandController.DrawTransform.gameObject.activeInHierarchy)
            {
                reason = "HandController.DrawTransform inactive (hand hidden)";
                return false;
            }
            if (GameManager == null || GameManager.GameplayData == null)
            {
                reason = "GameManager.GameplayData is null";
                return false;
            }
            if (GigManager.Instance == null)
            {
                reason = "GigManager.Instance is null";
                return false;
            }
            if (GigManager.Instance.CurrentGigPhase != GigPhase.PlayerTurn)
            {
                reason = $"Not PlayerTurn (current: {GigManager.Instance.CurrentGigPhase})";
                return false;
            }
            if (HandPile.Count >= MaxHandSize)
            {
                reason = $"Hand full ({HandPile.Count}/{MaxHandSize})";
                return false;
            }

            reason = "ready";
            return true;
        }
#endif

        /// <summary>
        /// Discard only the cards in hand that satisfy the predicate.
        /// Useful for MVP rules like: when Play is pressed, discard Action cards.
        /// </summary>
        public void DiscardHandWhere(Func<CardBase, bool> predicate)
        {
            if (HandController == null || HandController.Hand == null)
                return;

            if (predicate == null)
                return;

            for (int i = HandController.Hand.Count - 1; i >= 0; i--)
            {
                var card = HandController.Hand[i];
                if (card == null)
                {
                    HandController.Hand.RemoveAt(i);
                    continue;
                }

                if (!predicate(card))
                    continue;

                card.Discard();
                HandController.Hand.RemoveAt(i);
            }

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();
        }

        /// <summary>[S10] Tutorial: the scripted cards (Spotlight, Wink) must fit. A full hand
        /// discards its last compositions first (smoke 25-nov: 8/8 hand, script drew nothing).</summary>
        private void MakeRoomForScript(int maxHand)
        {
            int need = ALWTTT.Tutorial.TutorialScriptedDrawQueue.Count;
            int excess = HandPile.Count + need - maxHand;
            if (need <= 0 || excess <= 0 || HandController == null || HandController.Hand == null) return;
            var gone = new List<CardDefinition>();
            for (int i = HandController.Hand.Count - 1; i >= 0 && gone.Count < excess; i--)
            {
                var card = HandController.Hand[i];
                var def = card != null ? card.CardDefinition : null;
                if (def == null || !def.IsComposition || def.IsFinisher) continue;
                gone.Add(def);
                card.Discard();
                HandController.Hand.RemoveAt(i);
            }
            if (UIManager != null && UIManager.GigCanvas != null) UIManager.GigCanvas.SetPileTexts();
            Debug.Log($"[S10][CARTAS] descarte para hacer sitio al guion ({need}): {CardNames(gone)}");
        }

        public void OnCardDiscarded(CardBase targetCard)
        {
            HandPile.Remove(targetCard.CardDefinition);
            DiscardPile.Add(targetCard.CardDefinition);

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();
        }

        public void ClearAll()
        {
            DiscardHand();
            DiscardPile.Clear();
            DrawPile.Clear();
            HandPile.Clear();
            ExhaustPile.Clear();

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();
        }

        public void AddToDrawPile(IEnumerable<CardDefinition> cards, bool shuffle = true)
        {
            if (cards == null) return;

            foreach (var c in cards)
                if (c != null) DrawPile.Add(c);

            if (shuffle && DrawPile.Count > 1)
            {
                // random swap shuffle
                for (int i = 0; i < DrawPile.Count; i++)
                {
                    int j = UnityEngine.Random.Range(0, DrawPile.Count);
                    (DrawPile[i], DrawPile[j]) = (DrawPile[j], DrawPile[i]);
                }
            }

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();
        }

        public void AddToDrawPile(CardDefinition card)
        {
            if (card != null) DrawPile.Add(card);

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();
        }


        private void ReshuffleDiscardPile()
        {
            LogV($"{DebugTag} Reshuffling discard pile...");
#if ALWTTT_DEV
            if (_devFixedDeck != null)
            {
                // [DEV-HAND-1] Back in the list's order, not the play order.
                var left = new List<CardDefinition>(DiscardPile);
                foreach (var c in _devFixedDeck)
                    if (left.Remove(c)) DrawPile.Add(c);
                DrawPile.AddRange(left);
                DiscardPile.Clear();
                return;
            }
#endif
            foreach (var i in DiscardPile)
            {
                DrawPile.Add(i);
            }

            DiscardPile.Clear();
        }

        public void SetHandController(HandController controller)
        {
            handController = controller;
        }

        /// <summary>
        /// M4.5 — Player-turn draw with bidirectional domain guarantees (subtractive).
        /// Total drawn ≤ budget. Reserves up to 2 slots for ≥1 Composition and ≥1 Action
        /// in hand when piles allow. Re-evaluates after Phase 1 normal draws so reserved
        /// slots are not wasted. Tie-break when budget cannot fit both guarantees:
        /// Composition wins.
        /// </summary>
        public void DrawCardsForPlayerTurn(int budget)
        {
            BeginDrawLog();
            try { DrawCardsForPlayerTurnCore(budget); }
            finally { EndDrawLog("inicio de turno"); }
        }

        private void DrawCardsForPlayerTurnCore(int budget)
        {
            if (HandController == null)
            {
                Debug.LogError($"{DebugTag} [M4.5] HandController null; falling back to DrawCards.");
                DrawCards(budget);
                return;
            }

            int handPileBefore = HandPile.Count;
            int maxHand = MaxHandSize;
            int available = DrawPile.Count + DiscardPile.Count;
            int effectiveBudget = Mathf.Min(budget, maxHand - HandPile.Count, available);

            if (effectiveBudget <= 0)
            {
                _lastTurnGuaranteeSummary =
                    $"needs=[--] reserved=0 fired=[--] drawn=0/{effectiveBudget} (budget=0)";
                LogV($"{DebugTag} [M4.5] {_lastTurnGuaranteeSummary}");
                return;
            }

            // [TUT-R2 / D1=B] Scripted draws (guided tutorial forced hand)
            // consume budget FIRST. A two-stage miss (primary id, then role/
            // domain fallback) drops the entry: the slot returns to the normal
            // draw budget and the M4.5 guarantees below remain the final
            // fallback. needComp/needAction are evaluated AFTER this block, so
            // guarantees never double-draw a domain a scripted entry covered.
            int scriptedDrawn = 0;
            // [S10] Tutorial: the script is not capped by the turn budget, only by the hand.
            bool tut = ALWTTT.Tutorial.TutorialScriptedDrawQueue.ScriptOnly;
            if (tut) MakeRoomForScript(maxHand);
            while ((tut ? HandPile.Count < maxHand : effectiveBudget - scriptedDrawn > 0) &&
                   ALWTTT.Tutorial.TutorialScriptedDrawQueue.TryDequeue(out var scripted))
            {
                bool ok = DrawCardFiltered(scripted.Primary, $"TUT Scripted:{scripted.Label}");
                if (!ok && scripted.Fallback != null)
                    ok = DrawCardFiltered(scripted.Fallback, $"TUT ScriptedFallback:{scripted.Label}");
                if (ok) scriptedDrawn++;
                else LogV($"{DebugTag} [TUT-R2] Scripted entry '{scripted.Label}' " +
                               "missed both stages — slot falls through to normal draw (D1).");
            }

            // [S10 / D11=A] Minimal tutorial: the script is the whole draw.
            if (tut)
            {
                // [S10] Then compositions until the hand holds FillCompositionsTo of them: a
                // hand without compositions cannot build a song (soft lock, smoke 24-nov).
                int target = ALWTTT.Tutorial.TutorialScriptedDrawQueue.FillCompositionsTo;
                int filled = 0;
                while (target > 0 && HandPile.Count < maxHand && CountComposable() < target)
                {
                    if (!DrawCardFiltered(c => c.IsComposition && !c.IsFinisher, "TUT relleno")) break;
                    filled++;
                }
                _lastTurnGuaranteeSummary = $"tutorial: guion {scriptedDrawn} + composiciones {filled}";
                Debug.Log($"[S10][TUT] robo del turno: guion {scriptedDrawn} + composiciones {filled} (objetivo {target})");
                return;
            }

#if ALWTTT_DEV
            if (_devFixedDeck != null)
            {
                // [DEV-HAND-1] Fixed deck: plain top-of-deck draws, no guarantees.
                int n = effectiveBudget - scriptedDrawn;
                if (n > 0) DrawCards(n);
                _lastTurnGuaranteeSummary = $"fixed-deck drawn={HandPile.Count - handPileBefore}/{effectiveBudget}";
                LogV($"{DebugTag} [DEV-HAND-1] {_lastTurnGuaranteeSummary}");
                return;
            }
#endif

            // [ETEREA-2] An Unplayable card is not "an action in hand": it must not switch the
            // guarantee off, nor be the card the guarantee draws.
            Func<CardDefinition, bool> isComp = c => c.IsComposition && !c.IsUnplayable;
            Func<CardDefinition, bool> isAct = c => c.IsAction && !c.IsUnplayable;
            bool needComp = !HandHas(isComp) && PilesHave(isComp);
            bool needAction = !HandHas(isAct) && PilesHave(isAct);

            // Composition-first tie-break when budget cannot fit both guarantees.
            int reserved = (needComp ? 1 : 0) + (needAction ? 1 : 0);
            if (reserved > effectiveBudget)
            {
                if (needComp && needAction) needAction = false;
                reserved = (needComp ? 1 : 0) + (needAction ? 1 : 0);
            }

            int phase1 = Mathf.Max(0, effectiveBudget - reserved);

            LogV($"{DebugTag} [M4.5] Begin turn draw: budget={budget} effective={effectiveBudget} " +
                      $"needComp={needComp} needAction={needAction} reserved={reserved} phase1={phase1}");

            // Phase 1: normal draws holding back `reserved` slots.
            if (phase1 > 0)
                DrawCards(phase1);

            // Phase 2: re-evaluate guarantees against current hand.
            bool firedComp = false, firedAction = false;

            if (needComp && !HandHas(isComp) && PilesHave(isComp) &&
                HandPile.Count < maxHand)
            {
                firedComp = DrawCardFiltered(isComp, "M4.5 GuaranteeComp");
            }

            if (needAction && !HandHas(isAct) && PilesHave(isAct) &&
                HandPile.Count < maxHand)
            {
                firedAction = DrawCardFiltered(isAct, "M4.5 GuaranteeAction");
            }

            // Phase 3: any unused reserved slots become normal draws.
            int drawnSoFar = HandPile.Count - handPileBefore;
            int leftover = effectiveBudget - drawnSoFar;
            if (leftover > 0)
                DrawCards(leftover);

            int drawnTotal = HandPile.Count - handPileBefore;

            _lastTurnGuaranteeSummary =
                $"needs=[{(needComp ? "C" : "-")}{(needAction ? "A" : "-")}] " +
                $"reserved={reserved} " +
                $"fired=[{(firedComp ? "C" : "-")}{(firedAction ? "A" : "-")}] " +
                $"drawn={drawnTotal}/{effectiveBudget}";

            LogV($"{DebugTag} [M4.5] End turn draw: {_lastTurnGuaranteeSummary}");
        }

        /// <summary>
        /// M4.5 — Draws exactly one card matching the predicate. Reshuffles
        /// DiscardPile into DrawPile once if no match exists in DrawPile.
        /// Returns false when no match exists in either pile, or when prerequisites
        /// (HandController, MaxCardsOnHand) block the draw.
        /// </summary>
        public bool DrawCardFiltered(Func<CardDefinition, bool> predicate, string reasonTag = null)
        {
            BeginDrawLog();
            try { return DrawCardFilteredCore(predicate, reasonTag); }
            finally { EndDrawLog(string.IsNullOrEmpty(reasonTag) ? "robo filtrado" : reasonTag); }
        }

        private bool DrawCardFilteredCore(Func<CardDefinition, bool> predicate, string reasonTag)
        {
            if (predicate == null) return false;

            string tag = string.IsNullOrEmpty(reasonTag) ? "[Filtered]" : $"[{reasonTag}]";

            if (HandController == null || HandController.DrawTransform == null)
            {
                Debug.LogError($"{DebugTag} {tag} HandController/DrawTransform null. Aborting filtered draw.");
                return false;
            }

            if (MaxHandSize <= HandPile.Count)
            {
                LogV($"{DebugTag} {tag} Hand at MaxCardsOnHand. Skipping filtered draw.");
                return false;
            }

            int matchIndex = FindRandomMatchIndex(DrawPile, predicate);

            if (matchIndex < 0)
            {
                // DrawPile has no match. Reshuffle iff DiscardPile has at least one match.
                bool discardHasMatch = false;
                for (int i = 0; i < DiscardPile.Count; i++)
                {
                    if (DiscardPile[i] != null && predicate(DiscardPile[i])) { discardHasMatch = true; break; }
                }

                if (!discardHasMatch)
                {
                    LogV($"{DebugTag} {tag} No matching card in DrawPile or DiscardPile. Skipping.");
                    return false;
                }

                ReshuffleDiscardPile();
                matchIndex = FindRandomMatchIndex(DrawPile, predicate);

                if (matchIndex < 0)
                {
                    Debug.LogError($"{DebugTag} {tag} Reshuffle did not surface a match. Aborting.");
                    return false;
                }
            }

            var matchCard = DrawPile[matchIndex];

            if (matchCard == null)
            {
                Debug.LogWarning($"{DebugTag} {tag} Null reference at match index {matchIndex}. Removing.");
                DrawPile.RemoveAt(matchIndex);
                return false;
            }

            var cardObj = GameManager.BuildAndGetCard(matchCard, HandController.DrawTransform);

            if (cardObj == null)
            {
                Debug.LogError($"{DebugTag} {tag} BuildAndGetCard returned null for '{matchCard.name}'.");
                return false;
            }

            // [CARD-UX-1 / D1=C] Tutorial highlight for driver-registered card ids.
            ALWTTT.Tutorial.TutorialHighlightSpawnHook.AttachToCard(
                cardObj, HandController != null ? HandController.Cam : null);

            HandController.AddCardToHand(cardObj);
            HandPile.Add(matchCard);
            DrawPile.RemoveAt(matchIndex);

            LogV($"{DebugTag} {tag} Drew filtered card '{matchCard.name}'. " +
                      $"hand={HandController.Hand.Count} draw={DrawPile.Count} discard={DiscardPile.Count}");

            if (UIManager != null && UIManager.GigCanvas != null)
                UIManager.GigCanvas.SetPileTexts();

            return true;
        }

        /// <summary>
        /// M4.5 — Returns true iff at least one card in the current hand matches the predicate.
        /// </summary>
        public bool HandHas(Func<CardDefinition, bool> predicate)
        {
            if (predicate == null || HandController == null || HandController.Hand == null) return false;
            for (int i = 0; i < HandController.Hand.Count; i++)
            {
                var cb = HandController.Hand[i];
                if (cb != null && cb.CardDefinition != null && predicate(cb.CardDefinition))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// M4.5 — Returns true iff at least one card in DrawPile or DiscardPile matches the predicate.
        /// HandPile and ExhaustPile are intentionally excluded — guarantees check what is drawable now.
        /// </summary>
        public bool PilesHave(Func<CardDefinition, bool> predicate)
        {
            if (predicate == null) return false;
            for (int i = 0; i < DrawPile.Count; i++)
                if (DrawPile[i] != null && predicate(DrawPile[i])) return true;
            for (int i = 0; i < DiscardPile.Count; i++)
                if (DiscardPile[i] != null && predicate(DiscardPile[i])) return true;
            return false;
        }

        private static int FindRandomMatchIndex(
            List<CardDefinition> pile, Func<CardDefinition, bool> predicate)
        {
            if (pile == null || pile.Count == 0) return -1;

            // Reservoir-style: collect indices, pick one uniformly. Cheap for hand-scale piles.
            var matches = new List<int>(pile.Count);
            for (int i = 0; i < pile.Count; i++)
            {
                if (pile[i] != null && predicate(pile[i]))
                    matches.Add(i);
            }

            if (matches.Count == 0) return -1;
            return matches[UnityEngine.Random.Range(0, matches.Count)];
        }
    }
}