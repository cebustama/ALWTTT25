using ALWTTT.Data;
using ALWTTT.Enums;
using ALWTTT.Interfaces;
using ALWTTT.Managers;
using ALWTTT.Status;
using ALWTTT.Status.Runtime;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ALWTTT.Characters.Audience
{
    /// <summary>
    /// [BIGNUM-1 / D-BN-6=A] Result of walking the incoming-Vibe gate WITHOUT applying
    /// it. Produced by <see cref="AudienceCharacterStats.PreviewIncomingVibe"/>; consumed
    /// by <see cref="AudienceCharacterStats.ApplyIncomingVibe"/> (which then applies
    /// <see cref="Applied"/>) and by the projection/telegraph (which only displays it).
    /// One implementation of the gate, two surfaces. Pure data — no state.
    /// </summary>
    public readonly struct IncomingVibePreview
    {
        /// <summary>The raw amount that was offered to the gate.</summary>
        public readonly int Incoming;
        /// <summary>What would land: 0 if blocked or if Incoming ≤ 0, else round(Incoming × CaptivatedMult).</summary>
        public readonly int Applied;
        /// <summary>Indifference stacks read on the container (0 = not gated).</summary>
        public readonly int IndifferenceStacks;
        /// <summary>Captivated stacks read on the container (0 = no amplification).</summary>
        public readonly int CaptivatedStacks;
        /// <summary>1 + CaptivatedStacks × perStack; 1 when no Captivated.</summary>
        public readonly float CaptivatedMult;

        public bool Blocked => IndifferenceStacks > 0;

        public IncomingVibePreview(int incoming, int applied, int indifferenceStacks,
            int captivatedStacks, float captivatedMult)
        {
            Incoming = incoming;
            Applied = applied;
            IndifferenceStacks = indifferenceStacks;
            CaptivatedStacks = captivatedStacks;
            CaptivatedMult = captivatedMult;
        }
    }

    /// <summary>
    /// [S5e / D1] INVERTED METER SEMANTICS.
    /// CurrentVibe is now the audience member's remaining PERSUASION
    /// RESISTANCE (enemy-HP-style pool): it starts at MaxVibe and is
    /// DEPLETED by incoming Vibe. Convinced ("conquered") fires at
    /// CurrentVibe == 0 (deplete-to-0 pattern, mirror of BandCohesion).
    ///
    /// API contract is magnitude-preserving and direction-agnostic for
    /// callers: AddVibe(n) still means "n persuasion lands on this member"
    /// (now depletes), RemoveVibe(n) still means "this member regains n
    /// resistance" (now restores). Negative amounts keep their prior
    /// player-facing meaning through the sign flip (the ModifyVibeSpec
    /// negative path relies on this). Field names retained per D-S5e-2.
    /// </summary>
    public class AudienceCharacterStats : CharacterStats, IAudienceStats
    {
        public int MaxVibe { get; set; } // "HP"
        public int CurrentVibe { get; private set; }
        public bool IsConvinced { get; private set; } // "Death" (pool empty)

        // [R1] Fallback for CaptivatedVibeBonusPerStack when no GigManager /
        // MeterTuningSO is available (tests, detached construction). The
        // tuned value lives on MeterTuningSO (D-R1-2=A).
        public const float DefaultCaptivatedBonusPerStack = 0.25f;

        public bool IsStunned { get; private set; }

        public Action OnConvinced;
        public Action<int, int> OnVibeChanged;

        public Dictionary<StatusType, StatusStats> statusDict => base.statusDict;

        /// <summary>[S11 / Pino, D18=A] Status id of the audience Vibe shield («Escudo»,
        /// StatusEffect_Escudo_TempShieldPersistent): absorbs incoming Vibe up to its stacks,
        /// then expires at the next audience turn (DurationTurns 1, AudienceTurnStart).</summary>
        public const CharacterStatusId VibeShieldId = CharacterStatusId.TempShieldPersistent;
        private int _lastShieldAbsorbed;

        public override string ToString()
        {
            return $"[Audience Stats] Vibe: {CurrentVibe}/{MaxVibe}, " +
                $"IsConvinced: {IsConvinced}";
        }

        #region Setup
        public AudienceCharacterStats(int maxVibe, CharacterCanvas canvas)
        {
            Setup(canvas, maxVibe);
        }

        protected override void Setup(CharacterCanvas canvas, int maxHp)
        {
            base.Setup(canvas, maxHp);

            MaxVibe = maxHp;
            // [S5e] Inverted meter: start at full resistance, deplete toward 0.
            CurrentVibe = MaxVibe;

            OnVibeChanged += characterCanvas.UpdateHealthText;
        }
        #endregion

        #region Public Methods
        public override void Dispose()
        {
            base.Dispose();

            if (characterCanvas != null)
            {
                OnVibeChanged -= characterCanvas.UpdateHealthText;
            }
        }

        public void SetCurrentVibe(int targetCurrentVibe, float duration = 2f)
        {
            CurrentVibe =
                targetCurrentVibe < 0 ? 0 :
                    targetCurrentVibe > MaxVibe ?
                        MaxVibe :
                        targetCurrentVibe;

            // [S5e] Pass the CLAMPED value to the canvas. Under deplete-to-0
            // semantics, overkill damage would otherwise push a negative raw
            // target into the bar animation.
            characterCanvas.SetCurrentVibe(CurrentVibe, MaxVibe, duration);
            characterCanvas.UpdateVisibility();

            OnVibeChanged?.Invoke(CurrentVibe, MaxVibe);
        }

        /// <summary>
        /// [S5e] Apply <paramref name="amount"/> incoming persuasion: DEPLETES
        /// the resistance pool. Negative amounts restore resistance (legacy
        /// negative-ModifyVibeSpec path) — sign meaning preserved through the
        /// inversion. Magnitude semantics unchanged for callers.
        /// </summary>
        public void AddVibe(int amount, float duration = 2f)
        {
            SetCurrentVibe(CurrentVibe - amount, duration);
            CheckConvincedThreshold();
        }

        /// <summary>
        /// [BIGNUM-1 / D-BN-6=A] Walk the incoming-Vibe gate WITHOUT applying it.
        /// This is the single implementation of the gate; <see cref="ApplyIncomingVibe"/>
        /// calls it and then applies <see cref="IncomingVibePreview.Applied"/>. The
        /// projection (GigManager.RefreshVibeProjection) calls it and only displays the
        /// result. Reads the SAME statuses, in the SAME order, with the SAME tuning
        /// source as the apply path, so the two cannot drift.
        ///
        /// Order (SSoT_Audience_and_Reactions §5.3, SSoT_Status_Effects §5.8):
        /// 1. Indifference (NegateIncomingPositive, stacks &gt; 0) → Applied = 0.
        /// 2. Captivated (DamageTakenUpMultiplier, statusKey "captivated") →
        ///    Applied = round(incoming × (1 + stacks × CaptivatedVibeBonusPerStack)).
        /// Both statuses are read even when <paramref name="incoming"/> ≤ 0 so the
        /// tooltip can show the gate state next to a zero; Applied is 0 in that case.
        ///
        /// No logging here: this runs once per audience member per projection refresh.
        /// </summary>
        public IncomingVibePreview PreviewIncomingVibe(
            StatusEffectContainer statuses,
            int incoming,
            bool ignoreIndifference = false)
        {
            int indiffStacks = 0;
            int captStacks = 0;
            float captMult = 1f;

            if (statuses != null)
            {
                indiffStacks = statuses.GetStacks(
                    CharacterStatusId.NegateIncomingPositive);

                // StatusKey guard mirrors the Earworm disambiguation pattern against
                // future DamageTakenUpMultiplier variants (R1).
                if (statuses.TryGet(CharacterStatusId.DamageTakenUpMultiplier,
                        out var captivated) &&
                    captivated != null && captivated.Stacks > 0 &&
                    captivated.Definition != null &&
                    string.Equals(captivated.Definition.StatusKey, "captivated",
                        StringComparison.OrdinalIgnoreCase))
                {
                    var gm = GigManager.Instance;
                    float perStack = gm != null
                        ? gm.CaptivatedVibeBonusPerStack
                        : DefaultCaptivatedBonusPerStack;

                    captStacks = captivated.Stacks;
                    captMult = 1f + captStacks * perStack;
                }
            }

            // [INDIF-1] The projection asks "what gets through once the stacks are spent": it
            // counts the blocked hits itself (GigManager.S11ThroughIndifference) and reads the
            // rest of the gate here. The apply path never passes ignoreIndifference.
            int applied;
            if (incoming <= 0 || (indiffStacks > 0 && !ignoreIndifference))
                applied = 0;
            else if (captStacks > 0)
                applied = Mathf.RoundToInt(incoming * captMult);
            else
                applied = incoming;

            // [S11 / Pino, D18=A] Shield («Escudo», catalogue status): absorbs incoming Vibe up
            // to its stacks, after Captivated. Read here so the projection and the hit agree.
            _lastShieldAbsorbed = 0;
            int shield = statuses != null ? statuses.GetStacks(VibeShieldId) : 0;
            if (applied > 0 && shield > 0)
            {
                _lastShieldAbsorbed = Mathf.Min(shield, applied);
                applied -= _lastShieldAbsorbed;
            }

            return new IncomingVibePreview(incoming, applied, indiffStacks, captStacks, captMult);
        }

        /// <summary>
        /// Single canonical entry point for incoming POSITIVE Vibe.
        /// Mirror of BandCharacterStats.ApplyIncomingStressWithComposure (M4.1 pattern).
        ///
        /// [BIGNUM-1 / D-BN-6=A] The gate itself now lives in
        /// <see cref="PreviewIncomingVibe"/>; this method is "preview, then apply".
        /// Numerics are unchanged vs the R1 body (regression ST-BN-1).
        ///
        /// Currently registered statuses:
        /// - Indifference (CharacterStatusId.NegateIncomingPositive): while stacks > 0,
        ///   blocks 100% of incoming Vibe damage. [INDIF-1, 2026-12-01] Each blocked hit
        ///   spends ONE stack (see the blocked branch); the asset no longer decays by turn.
        /// - Captivated (CharacterStatusId.DamageTakenUpMultiplier, key "captivated"):
        ///   amplifies incoming Vibe by ×(1 + stacks × CaptivatedVibeBonusPerStack).
        ///   Layered AFTER the Indifference gate; blocked stays 0.
        ///
        /// Call from card effects (ModifyVibeSpec positive), audience actions
        /// (AddVibeAction), DoT ticks (Earworm), and song-end macro Vibe.
        ///
        /// Returns the amount actually applied. Callers use this to drive floating text:
        /// applied &gt; 0 → normal feedback; (applied == 0 &amp;&amp; incoming &gt; 0) → blocked.
        ///
        /// Negative-Vibe paths (RemoveVibe / negative ModifyVibeSpec) DO NOT route
        /// through this helper — Indifference does not modulate them in B3. Documented
        /// limitation; revisit when negative-Vibe content lands.
        ///
        /// Dev paths (DevSetCurrentVibe) bypass this helper by calling SetCurrentVibe
        /// directly, per B3 D8=B (escape hatch for testing).
        /// </summary>
        public int ApplyIncomingVibe(
            StatusEffectContainer statuses,
            int incoming,
            float duration = 2f)
        {
            if (incoming <= 0) return 0;

            var preview = PreviewIncomingVibe(statuses, incoming);

            if (preview.Blocked)
            {
#if UNITY_EDITOR
                Debug.Log(
                    $"<color=#888888>[ApplyIncomingVibe] BLOCKED " +
                    $"incoming={incoming} indiffStacks={preview.IndifferenceStacks}</color>");
#endif
                // [INDIF-1 / Claudio 2026-12-01] Indifference is SPENT: each blocked hit takes one
                // stack, so N stacks block the next N Vibe hits (loop payout, Finisher, card,
                // song end) and then the member can be reached again. Before, it blocked every
                // hit until its stacks decayed by turn: a whole song with no answer.
                if (statuses != null)
                {
                    statuses.SpendStacks(CharacterStatusId.NegateIncomingPositive, 1);
                    Debug.Log($"[INDIF-1] Indiferencia: bloquea {incoming} de Vibe y se gasta 1 " +
                              $"(quedan {statuses.GetStacks(CharacterStatusId.NegateIncomingPositive)}).");
                }
                return 0;
            }

#if UNITY_EDITOR
            if (preview.CaptivatedStacks > 0)
            {
                Debug.Log(
                    $"<color=#888888>[ApplyIncomingVibe] CAPTIVATED ×{preview.CaptivatedMult:0.##} " +
                    $"stacks={preview.CaptivatedStacks} incoming={incoming} " +
                    $"applied={preview.Applied}</color>");
            }
#endif

            if (_lastShieldAbsorbed > 0 && statuses != null)
            {
                statuses.SpendStacks(VibeShieldId, _lastShieldAbsorbed);
                Debug.Log($"[S11] Escudo: absorbe {_lastShieldAbsorbed} de {incoming} " +
                          $"(entra {preview.Applied}, quedan {statuses.GetStacks(VibeShieldId)}).");
                if (characterCanvas != null)
                    FxManager.Instance?.SpawnFloatingText(characterCanvas.transform,
                        $"ESCUDO −{ALWTTT.UI.DrawnDigits.Wrap(_lastShieldAbsorbed.ToString())}",   // [S11 / D26=A]
                        new Vector2(0f, 1f), new Color(0.55f, 0.85f, 1f));
            }

            AddVibe(preview.Applied, duration);
            return preview.Applied;
        }

        /// <summary>
        /// [S5e] The member regains <paramref name="amount"/> persuasion
        /// resistance (anti-player effect, as before). RESTORES the pool.
        /// </summary>
        public void RemoveVibe(int amount, float duration = 2f)
        {
            SetCurrentVibe(CurrentVibe + amount, duration);
        }

        public void ApplyStatus(StatusType targetStatus, int value)
        {
            if (statusDict[targetStatus].IsActive)
            {
                statusDict[targetStatus].StatusValue += value;
                OnStatusChanged?.Invoke(targetStatus, statusDict[targetStatus].StatusValue);
            }
            else
            {
                statusDict[targetStatus].StatusValue = value;
                statusDict[targetStatus].IsActive = true;
                OnStatusApplied?.Invoke(targetStatus, statusDict[targetStatus].StatusValue);
            }
        }

        /// <summary>
        /// Shared Convinced-threshold check. Called from every path that sets
        /// CurrentVibe and could deplete it to 0 (play: AddVibe;
        /// dev: DevSetCurrentVibe / DevSetMaxVibe). [S5e]
        /// Preserves the !IsConvinced guard — Convinced is a sticky state
        /// transition; the !IsConvinced gate prevents OnConvinced re-firing.
        /// Mirror of BandCharacterStats.CheckBreakdownThreshold (M4.1 pattern).
        /// </summary>
        private void CheckConvincedThreshold()
        {
            if (CurrentVibe <= 0 && !IsConvinced)
            {
                IsConvinced = true;

                ApplyStatus(StatusType.Convinced, 1);
                ClearStatus(StatusType.Tall);

                OnConvinced?.Invoke();
            }
        }

        protected override void DamagePoison()
        {
            throw new NotImplementedException();
        }

        protected override void CheckStunStatus()
        {
            var s = statusDict[StatusType.Breakdown]; // TODO: Audience specific name?
            if (!s.IsActive || s.StatusValue <= 0) return;

            IsStunned = true;
        }

        public bool ConsumeStun()
        {
            if (!IsStunned) return false;
            IsStunned = false;
            return true;
        }

        protected override void TriggerStatus(StatusType targetStatus)
        {
            base.TriggerStatus(targetStatus);
        }

#if ALWTTT_DEV
        /// <summary>
        /// Dev Mode: Reset Convinced state and clear the legacy Convinced status.
        /// Used by DevModeController.ResetConvincedAudience() in infinite-turns mode.
        /// Symmetric-consequences per SSoT_Dev_Mode §13.3 — Convinced sticky bit
        /// AND the legacy status dict entry both go back to inactive.
        /// </summary>
        public void DevResetConvinced()
        {
            IsConvinced = false;
            ClearStatus(StatusType.Convinced);
        }

        /// <summary>
        /// Dev Mode: Set Vibe (resistance) directly to a clamped target value.
        /// [S5e] Fires Convinced if the target reaches 0 and the audience is not
        /// yet convinced.
        /// Skips animation (duration=0.1f) for instant dev-UI feedback.
        /// Symmetric-consequences per SSoT_Dev_Mode §13.3.
        ///
        /// [B3 D8=B] Bypasses ApplyIncomingVibe. Indifference does NOT gate this
        /// path — dev tools are testing escape hatches.
        /// </summary>
        public void DevSetCurrentVibe(int target)
        {
            SetCurrentVibe(target, duration: 0.1f);
            CheckConvincedThreshold();
        }

        /// <summary>
        /// Dev Mode: Set MaxVibe to a new value (floor 1). If CurrentVibe
        /// exceeds the new max, Current is clamped down via SetCurrentVibe.
        /// [S5e] Under inverted semantics, changing MaxVibe can no longer
        /// trigger Convinced by itself (clamp floor keeps Current ≥ 1); the
        /// threshold re-check is retained as a harmless invariant guard.
        /// </summary>
        public void DevSetMaxVibe(int newMax)
        {
            MaxVibe = Mathf.Max(1, newMax);
            // SetCurrentVibe clamps internally AND refreshes canvas.
            // Passing current value when already ≤ MaxVibe is a harmless refresh.
            SetCurrentVibe(CurrentVibe, duration: 0.1f);
            CheckConvincedThreshold();
        }
#endif

        #endregion
    }
}