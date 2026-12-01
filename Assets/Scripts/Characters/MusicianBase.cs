using ALWTTT.Cards;
using ALWTTT.Enums;
using ALWTTT.Interfaces;
using ALWTTT.Managers;
using ALWTTT.Musicians;
using MidiGenPlay;
using System;
using System.Collections;
using UnityEngine;

namespace ALWTTT.Characters.Band
{
    public class MusicianBase : CharacterBase, IMusician
    {
        [SerializeField] private BandCharacterCanvas bandCharacterCanvas;
        [SerializeField] private MusicianCharacterData musicianCharacterData;
        [SerializeField] private BandCharacterStats stats;
        [SerializeField] private ParticleSystem musicianParticleSystem;

        [NonSerialized] private MIDIInstrumentSO _debugOverrideInstrument;
        [NonSerialized]
        private MIDIPercussionInstrumentSO _debugOverridePercussionInstrument;

        public override IMusicianStats MusicianStats => stats;

        #region Encapsulate
        public BandCharacterCanvas BandCharacterCanvas => bandCharacterCanvas;
        public MusicianCharacterData MusicianCharacterData => musicianCharacterData;
        public BandCharacterStats Stats => stats;
        public string CharacterId => musicianCharacterData.CharacterId;
        public string CharacterName => musicianCharacterData.CharacterName;

        public MIDIInstrumentSO DebugOverrideInstrument
        {
            get => _debugOverrideInstrument;
            set => _debugOverrideInstrument = value;
        }

        public MIDIPercussionInstrumentSO DebugOverridePercussionInstrument
        {
            get => _debugOverridePercussionInstrument;
            set => _debugOverridePercussionInstrument = value;
        }
        #endregion

        private bool _boundToGig;

        public override void BuildCharacter()
        {
            base.BuildCharacter();
            bandCharacterCanvas.InitCanvas(MusicianCharacterData.CharacterName);

            stats = new BandCharacterStats(
                musicianCharacterData.CHR,
                musicianCharacterData.TCH,
                musicianCharacterData.EMT,
                MusicianCharacterData.InitialMaxStress,
                BandCharacterCanvas
            );

            bandCharacterCanvas.UpdateStats(
                stats.Charm,
                stats.Technique,
                stats.Emotion
            );

            var data = GameManager.PersistentGameplayData.MusicianHealthDataList.Find(
                x => x.CharacterId == MusicianCharacterData.CharacterId);

            if (data != null)
            {
                stats.CurrentStress = data.CurrentStress;
                stats.MaxStress = data.MaxStress;
            }
            else
            {
                GameManager.PersistentGameplayData.SetMusicianHealthData(
                    MusicianCharacterData.CharacterId, stats.CurrentStress, stats.MaxStress);
            }

            // --- GameplayData sync (melodic personality etc.) ---
            var pd = GameManager.PersistentGameplayData;
            var gData = pd.GetMusicianGameplayData(MusicianCharacterData.CharacterId);
            if (gData == null)
            {
                var startingMelodicLeading =
                    MusicianCharacterData.Profile != null
                        ? MusicianCharacterData.Profile.defaultMelodicLeading
                        : null;

                pd.SetMusicianGameplayData(
                    MusicianCharacterData.CharacterId,
                    startingMelodicLeading);
            }

            stats.OnBreakdown += OnBreakdown;
            stats.SetCurrentStress(stats.CurrentStress);

            // M1.2: Wire canvas to SO-based StatusEffectContainer for icon display.
            // Statuses is created in CharacterBase.Awake(), which runs before BuildCharacter.
            bandCharacterCanvas.BindStatusContainer(Statuses);

            bandCharacterCanvas.HideContextual();
        }

        public void BindToGigContext()
        {
            if (_boundToGig) return;
            GigManager.OnPlayerTurnStarted += stats.TriggerAllStatus;
            _boundToGig = true;
        }

        public void UnbindFromGigContext()
        {
            if (!_boundToGig) return;
            GigManager.OnPlayerTurnStarted -= stats.TriggerAllStatus;
            _boundToGig = false;
        }

        private void OnDestroy()
        {
            if (_boundToGig) UnbindFromGigContext();
        }

        public void SetSpriteLayerOrder(int targetOrder)
        {
            SpriteRenderer.sortingOrder = targetOrder;
        }

        // ---- [KO-1 / Claudio 2026-12-01] Knocked out after a collapse ---------------------
        // "No se sienten las consecuencias": a collapse cost a heart and left Exposed, and the
        // musician went on as if nothing. Now they are KO for N loops (GigManager.CollapseKoLoops,
        // F5 «colapso.ko», default 3): no card of theirs can be played (GigManager.CanConsumePlay /
        // TryConsumePlay and the overlay reason PerformerKo). A song is built from scratch, so a
        // musician KO between songs is simply absent from the next one until the count runs out;
        // a track already sounding keeps sounding. Counted at every loop end. Not in the tutorial.

        /// <summary>[KO-1] Loops this musician still cannot play cards (0 = fine).</summary>
        public int KoLoopsLeft { get; private set; }
        public bool IsKo => KoLoopsLeft > 0;

        private Color _koBaseColor = Color.white;
        private bool _koAnimatorWasOn;

        private void StartKo(int loops)
        {
            if (loops <= 0) return;
            var pdKo = GameManager.PersistentGameplayData;
            if (pdKo != null && pdKo.TutorialRun) return;

            bool already = IsKo;
            KoLoopsLeft = loops;
            if (!already)
            {
                if (SpriteRenderer != null)
                {
                    _koBaseColor = SpriteRenderer.color;
                    SpriteRenderer.color = new Color(0.42f, 0.42f, 0.5f, _koBaseColor.a);
                }
                _koAnimatorWasOn = characterAnimator != null && characterAnimator.enabled;
                if (characterAnimator != null) characterAnimator.enabled = false;   // knocked out: no dancing
            }
            KoFloater(ALWTTT.Characters.S11AudienceJuice.KoText(KoLoopsLeft), new Color(1f, 0.36f, 0.36f));
            Debug.Log($"[KO-1] {CharacterName} KO: {KoLoopsLeft} loop(s) sin jugar cartas.");
        }

        /// <summary>[KO-1] Called by GigManager at every loop end.</summary>
        public void TickKoLoop()
        {
            if (!IsKo) return;
            KoLoopsLeft--;
            if (IsKo)
            {
                KoFloater(ALWTTT.Characters.S11AudienceJuice.KoText(KoLoopsLeft), new Color(1f, 0.36f, 0.36f));
                Debug.Log($"[KO-1] {CharacterName} sigue KO: quedan {KoLoopsLeft} loop(s).");
                return;
            }
            if (SpriteRenderer != null) SpriteRenderer.color = _koBaseColor;
            if (characterAnimator != null) characterAnimator.enabled = _koAnimatorWasOn;
            KoFloater(ALWTTT.Characters.S11AudienceJuice.KoBackText(), new Color(0.55f, 1f, 0.6f));
            Debug.Log($"[KO-1] {CharacterName} vuelve: ya puede jugar cartas.");
        }

        // [KO-1 / playtest 2026-12-01] «¡DE VUELTA!» came out while the camera was zoomed on someone
        // else and nobody saw it. A floater is a one-shot: if a zoom is running, it waits for the
        // zoom to end (capped), so the message lands when the stage is in view again.
        private void KoFloater(string text, Color color)
        {
            if (FxManager.Instance == null || TextSpawnRoot == null) return;
            if (isActiveAndEnabled) StartCoroutine(KoFloaterWhenInView(text, color));
            else FxManager.Instance.SpawnFloatingText(TextSpawnRoot, text, new Vector2(0f, 1.4f), color);
        }

        private IEnumerator KoFloaterWhenInView(string text, Color color)
        {
            float waited = 0f;
            var gm = GigManager.Instance;
            while (gm != null && gm.ZoomBusy && waited < 4f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (waited > 0f) yield return new WaitForSecondsRealtime(0.15f);   // let the camera settle
            if (FxManager.Instance != null && TextSpawnRoot != null)
                FxManager.Instance.SpawnFloatingText(TextSpawnRoot, text, new Vector2(0f, 1.4f), color);
        }

        protected void OnBreakdown()
        {
            // M1.2: Removed legacy stats.ApplyStatus(StatusType.Breakdown, 1).
            // Breakdown visual is now driven by the SO-based Shaken status applied below,
            // which fires StatusEffectContainer events → CharacterCanvas icon display.

            IsStunned = true;
            GigManager.Instance?.RequestZoom(transform, S11ZoomMoment.Collapse); // [S11 / D3=B]

            // Decision C: Cohesion−1
            var pd = GameManager.PersistentGameplayData;
            if (pd != null)
            {
                pd.BandCohesion = Mathf.Max(0, pd.BandCohesion - 1);

                // Decision D: gig loss on Cohesion ≤ 0
                // [COH-1 / D-DIAG-1=A] In a map run this ends the run: LoseGig
                // sees cohesion 0 and shows "La banda se separa" → Game Over.
                if (pd.BandCohesion <= 0)
                {
                    // [TUT-REDESIGN-B / D-TUTB-3=A] Publishes GigOutcomeEvent(lost, CohesionCollapse).
                    GigManager.Instance?.LoseGig(ALWTTT.Sensory.GigLossCause.CohesionCollapse);
                    return;
                }
            }

            // Decision C: Stress reset to configurable fraction
            float resetFraction = GigManager.Instance != null
                ? GigManager.Instance.BreakdownStressResetFraction
                : 0.5f;
            // [S5e] restore fortitude to `resetFraction` of Max after Breakdown
            int resetTarget = Mathf.FloorToInt(stats.MaxStress * resetFraction);
            stats.SetCurrentStress(resetTarget);

            // Decision C: apply the breakdown status via catalogue key lookup.
            // [S4b] The key is tuning (MeterTuningSO.breakdownStatusKey, default "exposed");
            // until S4b it was hardcoded "shaken".
            var gm = GigManager.Instance;
            string breakdownKey = gm != null ? gm.BreakdownStatusKey : "exposed";
            int breakdownStacks = gm != null ? gm.BreakdownStatusStacks : 1;
            if (StatusCatalogue != null &&
                StatusCatalogue.TryGetByKey(breakdownKey, out var breakdownSO))
            {
                Statuses?.Apply(breakdownSO, breakdownStacks);
                Debug.Log($"[S4b] Colapso de {CharacterName}: queda '{breakdownKey}' x{breakdownStacks}.");
            }
            else
            {
                Debug.LogWarning(
                    $"[MusicianBase] Breakdown status '{breakdownKey}' not found. " +
                    $"Add it to StatusEffectCatalogueSO and assign the catalogue to this musician prefab. " +
                    $"Musician='{name}'");
            }

            StartKo(gm != null ? gm.CollapseKoLoops : 0);   // [KO-1]
        }

#if ALWTTT_DEV
        /// <summary>
        /// Forces a Breakdown on this musician via the natural stress path.
        /// Resets IsBreakdown first so the Breakdown check fires even if already triggered.
        /// Downstream: Cohesion-1, Stress reset to fraction, Shaken applied, IsStunned set.
        /// Re-triggerable. With Infinite Turns on, LoseGig from Cohesion≤0 is suppressed.
        /// </summary>
        public void DevForceBreakdown()
        {
            Debug.Log($"<color=lime>[DevMode]</color> DevForceBreakdown → {CharacterName} " +
                      $"(Stress={stats.CurrentStress}/{stats.MaxStress}, IsBreakdown={stats.IsBreakdown})");
            stats.DevResetBreakdown();
            // [S5e] AddStress(Max) guarantees depletion to 0 regardless of Current
            stats.AddStress(stats.MaxStress);
        }
#endif

        protected override void OnPointerEnter()
        {
            base.OnPointerEnter();
            bandCharacterCanvas.ShowContextual();
            bandCharacterCanvas.SetHighlight(true);   // [PRES-1b T6]
            bandCharacterCanvas.SetBodyHover(true);   // [S4b] same column as the icon hover
        }

        protected override void OnPointerExit()
        {
            base.OnPointerExit();
            bandCharacterCanvas.HideContextual();
            bandCharacterCanvas.SetHighlight(false);  // [PRES-1b T6]
            bandCharacterCanvas.SetBodyHover(false);  // [S4b]
        }

        public void TriggerNoteVFX(int note, int velocity)
        {
            if (musicianParticleSystem)
            {
                var main = musicianParticleSystem.main;
                main.startSpeed = Mathf.Lerp(0.5f, 3f, velocity / 127f);
                musicianParticleSystem.Play();
            }
        }

        public void TriggerChordVFX(System.Collections.Generic.IList<int> notes)
        {
        }

        public void TriggerBeatVFX(int beatIndex)
        {
        }

        public Coroutine PlayCardOneShotAnimation(CardDefinition card)
        {
            if (card == null) return null;

            // [WINK-1 D3=B+] override(musician,card) -> card -> musician default.
            // Resolution lives in MusicianCharacterData; the routine below
            // (including DisableBeatAnimator handling) is untouched.
            var anim = musicianCharacterData != null
                ? musicianCharacterData.ResolveCardAnimation(card)
                : card.MusicianAnimation;
            if (anim == null) return null;

            return StartCoroutine(PlayCardAnimationRoutine(anim));
        }

        private IEnumerator PlayCardAnimationRoutine(CardAnimationData anim)
        {
            if (anim == null) yield break;

            float delay = anim.AnimationDuration;
            if (delay <= 0f)
            {
                delay = 2f;
            }

            if (anim.DisableBeatAnimator && CharacterAnimator != null)
                CharacterAnimator.enabled = false;

            if (Animator != null && !string.IsNullOrEmpty(anim.AnimatorTrigger))
            {
                Animator.ResetTrigger(anim.AnimatorTrigger);
                Animator.SetTrigger(anim.AnimatorTrigger);
            }

            yield return new WaitForSeconds(delay);

            if (anim.DisableBeatAnimator && CharacterAnimator != null)
                CharacterAnimator.enabled = true;
        }
    }
}