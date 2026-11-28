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