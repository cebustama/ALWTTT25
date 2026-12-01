# SSoT_Gig_Combat_Core — ALWTTT

**Status:** Active governed SSoT  
**Scope:** Current ALWTTT gig/combat economy contract for the MVP line  
**Owns:** combat phases, resources, failure/win logic, time scales, conversion hooks, combat-facing status roles  
**Does not own:** detailed card data model (`SSoT_Card_System.md`), authoring/import rules (`SSoT_Card_Authoring_Contracts.md`), package-side MidiGenPlay internals

---

## 1. Purpose

This document is the primary gameplay authority for **how a Gig works as a combat encounter** in ALWTTT.

It replaces the previous split authority between:
- `reference/Gig_Combat.md`
- `canon/SSoT_Combat.md`
- scattered backlog notes about SongHype / Vibe / Flow / Composure

`CURRENT_STATE.md` may record implementation gaps, but the structural combat contract lives here.

---

## 2. Core fantasy

- Combat is **Band vs Audience Members**.
- The room is the opponent, not a traditional enemy lineup.
- The player creates musical momentum loop by loop.
- Audience response converts that performance into pressure and progress.
- The player wins by **convincing** the audience, not by killing enemies.

---

## 3. Canonical time scales

ALWTTT combat operates across five nested scales.

### 3.1 Loop
The smallest evaluation unit.

Each loop may:
- evaluate musical output into **LoopScore**
- convert LoopScore into **ΔSongHype**
- generate **Impression** per audience member
- generate **Inspiration** from the active musical context

#### 3.1.1 Loop boundary sequence (code truth, R5-c)

`GigManager.OnCompositionLoopFinished` opens with `TryTriggerOverload()` (R5-c), **before**
`TriggerAudienceMicroReactions`. Full order:

1. `TryTriggerOverload()` — threshold check, `SpendStacks`, arms `_overloadFactorThisLoop`
2. `TriggerAudienceMicroReactions()` — where the loop's LoopScore and hype are computed **and
   applied** (`ComputeLoopScore` / `ComputeHypeDelta` live inside this call, F-R5b-1)
3. Vibe projection refresh
4. `LoopResolvedEvent` published
5. ECON-1 budget refill (Seam C, §14.3)
6. F-3 hook (per-loop draw / inspiration)

Two consequences worth keeping explicit. First, a consumer placed at the head of
`OnCompositionLoopFinished` can still affect the loop that just closed — which is why Overload
needs no "pending multiplier" state and no cleanup at the song boundary. Second, audience
impressions (`ResolveLoopEffect`) read `loopCtx`, **not** the score, so Overload does not alter
them.

### 3.2 Part
A musical block such as Intro / Verse / Chorus.

A Part:
- is configured during composition
- may loop multiple times
- is the immediate musical context for loop-level evaluation

### 3.3 Song
A song is a sequence of Parts.

At **Song End**:
- SongHype + audience impressions convert into **VibeDelta**
- audience executes its action phase
- song-scoped resources and statuses prepare for reset on the next Song

#### 3.3.1 Song reset is an explicit allowlist, not a category (R5-a, 2026-08-21)

`GigManager.ResetSongScopedStatuses` clears exactly two primitives: `DamageUpFlat` (Flow) and
`TempShieldTurn` (Composure). It does not consult the `StatusEffectSO`, there is no scope flag,
and it does not iterate the container. **A new status survives the song boundary unless it is
explicitly added to that list** — which is the case for Voltage (D-R5-8=A, see
`SSoT_Status_Effects.md` §5.10).

Additionally, the reset fires from `StartCompositionSession`, i.e. at the **start of the next
song**, not at the close of the previous one. The turns between songs are playable, so any status
generated in them is lost the instant the song begins. Before adding a primitive to the allowlist,
decide whether that edge is acceptable for the status in question; if it is not, the reset has to
move to a real song close, which is a phase-sequence change, not a one-liner.

*(Verified in R5-a, 2026-08-21; regressed by ST-R5a-6R, which checks at the same boundary that
Voltage persists and Flow is cleared.)*

### 3.4 Gig
A Gig is the encounter unit: a sequence of Songs with shared band/audience stakes.

### 3.5 Run
Long-term progression sits outside this SSoT.

---

## 4. Core combat state

### 4.1 Gig / band-level
| Variable | Meaning |
|---|---|
| `Cohesion` | Band-wide durability. Gig fails at 0. |
| `GigScore` | Aggregate encounter score, derived from song outcomes. |
| `SongsRemaining` | Encounter pacing / remaining structure. |

### 4.2 Song-level
| Variable | Meaning |
|---|---|
| `Inspiration` | Song-scoped tactical resource for composition spending. |
| `SongHype` | Current song quality / momentum meter. |
| `SongHype01` | Normalized SongHype used for conversion. |
| `PartIndex` | Current part in the song. |
| `LoopIndex` | Current loop inside the active part. |
| `Song/Band statuses` | Song-scoped stackables such as Flow. |

### 4.3 Musician-level
| Variable | Meaning |
|---|---|
| `CHR` / `TCH` / `EMT` | Musician-facing stats. |
| `Stress` | Pressure meter. |
| `StressMax` | Threshold for Breakdown. |
| `BreakdownState` | `None` or `Shaken` in the MVP contract. |
| `Musician statuses` | Stackable statuses such as Composure. |

### 4.4 Audience-level
| Variable | Meaning |
|---|---|
| `Vibe` | Remaining resistance pool. Starts full at `MaxVibe` and is **depleted** by incoming Vibe (S5e inversion). |
| `MaxVibe` | Resistance pool size ("HP"). `VibeGoal` was retired into `MaxVibe` at S5e. |
| `Preferences` | Reaction bias by card/performance style. |
| `Abilities` | Telegraphed audience actions / pressure patterns. |
| `Audience statuses` | Optional / future-capable, not required for baseline MVP. |

---

## 5. Primary resources and meters

### 5.1 Inspiration
**Owner:** Band, scoped per Song.

Rules:
- resets at Song start to a base value
- increases from loop-level musical structure and composition contributions
- is spent primarily on **Composition cards**

Design role:
- governs tempo and budget of composition decisions
- lets musical structure feed back into tactical capacity

**[ECON-2, 2026-11-14]** La Inspiración es el Heroísmo de Midnight Suns: las composiciones la cargan (★ al
jugarlas) y los **Finisher** la gastan en el último loop, que pasa de turno muerto a clímax (loop extra con los
solos de todos los Finisher jugados). Se guarda entre canciones del gig (como antes), máximo 10, sin ★ básica por
loop en esta versión. Todo ajustable en vivo (Dev Mode ▸ Inspiración). Reglas: `SSoT_Card_System.md` §2.3.

**[2026-11-16]** El solo de un Finisher solo existe en el render del loop extra (nunca entra en el modelo). Para que la
tira de la parte diga quién toca, `CompositionSession` llama a `SongCompositionUI.ShowRenderOnlyTracks` y la fila del
solista muestra **«Solo · <Finisher>»** durante ese loop (también el solo de bonus de R5-d, «Solo»); se borra al
acabar la canción o en un loop sin solo. Log `[ECON-2] Tira: solo en la fila de …`.

Per-loop inspiration gain is wired post-M4.6F-3 via `pd.InspirationPerLoop` (default-sourced from `GigFlowSettingsSO.DefaultInspirationPerLoop` at `ApplyRunConfig`). Consumed by the `LoopFinished` subscriber in `GigManager.OnCompositionLoopFinished`, which calls `_session.AddCurrentInspiration(inspN)`. The canonical mutator clamps to `pd.MaxInspiration` and mirrors to `pd.CurrentInspiration`, so PD and `CompositionSession._currentInspiration` stay in sync after every gain. Per-loop card draw is wired in the same hook via `flow.DrawPerLoop` (new field on `GigFlowSettingsSO`); `DeckManager.DrawCards` clamps to `MaxCardsOnHand` internally.

### 5.2 SongHype
**Owner:** Song.

Rules:
- changes loop by loop
- is derived from LoopScore conversion
- measures structural musical strength, not audience taste directly

**SFX→FlatVibe hook (§5.3.5).** On each upward stage crossing,
`FireSongHypeStage` invokes `ApplySfxBonusVibe(stage)` immediately after
`BackgroundContainer.ActivateSFX`. The per-stage bonus value (configured
on `GigPresentationSO.sfxBonusVibeStage{1,2,3}`, defaults 3/6/10) is
applied per-audience-member through `AudienceCharacterStats.ApplyIncomingVibe`,
so Indifference still blocks per-member (consistent with the Indifference
invariant in §5.3). A single aggregate "+N Vibe!" floating text spawns at
`GigManager.sfxBonusVibeTextSpawnRoot` (with first-musician-TextSpawnRoot
fallback). The bonus is FLAT — it bypasses the Flow multiplier; "post-Flow"
in the §5.3.5 spec refers to bonus magnitude not temporal ordering.

### 5.3 Vibe
**Owner:** each audience member.

Rules:
- Vibe gain happens at Song End
- VibeDelta derives from:
  - `SongHype01`
  - audience-specific impression data accumulated across loops
- an audience member is **Convinced** when `Vibe <= 0` *(S5e inversion, corrected here 2026-07-31, D-S5e-DOC-D: Vibe is an enemy-HP-style resistance pool starting at `MaxVibe`, depleted by incoming Vibe; `VibeGoal` retired into `MaxVibe`; code: `AudienceCharacterStats.CheckConvincedThreshold`)*

### 5.4 Stress
**Owner:** each musician.

Rules:
- Stress is the main incoming pressure channel
- positive Stress is absorbed by **Composure** before being applied
- Breakdown triggers when `Stress >= StressMax` **after** Composure absorption

**Implementation (unified 2026-04-26):** all positive incoming Stress — whether from card effects (`ModifyStressSpec`), audience actions (`AddStressAction`), or DoT ticks (`Feedback`) — routes through `BandCharacterStats.ApplyIncomingStressWithComposure(StatusEffectContainer, int, float)`. This single entry point handles: Composure absorption → Exposed amplification → `AddStress` remainder → Breakdown threshold check.

### 5.5 GigScore
**Owner:** Gig.

Current contract:
- GigScore is an encounter-level aggregate derived from song outcomes
- MVP-friendly default is the sum of song-level results such as final SongHype
- exact reward interpretation belongs to encounter/progression tuning, not this document

---

## 6. Combat-facing status roles

This document defines **combat meaning**, not the full status ontology.

### 6.1 Flow
**Scope:** Song/Band  
**Reset:** resets each Song (via explicit GigManager song-end reset, not tick decay)  
**Combat meaning:** amplifies positive Vibe gains. Bifurcated by card domain (M4.2, 2026-04-28).

**Action cards** — flat bonus using the **performer's individual** Flow stacks:
```text
finalVibeΔ = baseΔ + performerFlowStacks × flowActionVibeBonusPerStack
```

**Composition cards** — multiplier using the **band-wide** Flow stacks:
```text
finalVibeΔ = round(baseΔ × (1 + bandFlowStacks × flowVibeMultiplier))
```

**Song End conversion** — multiplier using band-wide Flow stacks (read before song-end reset):
```text
VibeDelta_i = round(baseVibe × impressionFactor × (1 + bandFlowStacks × flowVibeMultiplier))
```

Initial tuning: `flowActionVibeBonusPerStack = 1`, `flowVibeMultiplier = 0.08f`.

Rules:
- Flow interacts with the **Vibe layer**, not the SongHype layer
- the Flow → SongHype multiplicative path (documented pre-M4.2, never active in runtime) has been **retired and removed from code** as of M4.2
- Action-card path uses per-performer stacks; Composition-card and Song End paths use band-wide aggregate stacks
- future penalties for mistakes may interact with Flow, but that is not part of the baseline MVP contract

### 6.2 Composure
**Scope:** Musician  
**Reset:** clears at the start of each Player Turn (`PlayerTurnStart` tick in `GigManager.OnPlayerTurnStarted`)  
**Combat meaning:** absorbs incoming positive Stress before Stress is applied.

Conceptually:

```text
incomingStress -> consume Composure first -> apply remainder to Stress
```

Rules:
- Composure is a defensive buffer, not permanent healing
- Composure clears every Player Turn, not every Song — this is more frequent than song-scoped reset
- Composure absorbs audience pressure (via `AddStressAction`) as of M4.1 (2026-04-26) — previously only card-path stress was absorbed
- when a musician is in `Shaken`, new Composure granted to that musician is reduced by 50% (round down) — **design intent; not yet enforced in runtime**

### 6.3 Breakdown / Shaken

Breakdown is not just flavor; it is a combat-visible threshold event.

**Trigger:**
- when `Stress >= StressMax` after Composure absorption

**Immediate MVP consequences (in order):**
1. `Cohesion − 1`
2. If `Cohesion <= 0` after step 1: call `GigManager.LoseGig(GigLossCause.CohesionCollapse)` immediately — **steps 3–4 are skipped**. *(TUT-REDESIGN-B, 2026-09-03: was the parameterless `LoseGig()`, which publishes nothing; see §16.)*
3. Apply the **breakdown status**: key and stacks from `MeterTuningSO.breakdownStatusKey` /
   `breakdownStatusStacks`, default **`"exposed"` × 1** since S4b (2026-11-11, Claudio). Until S4b
   it was hardcoded `"shaken"`, which had no runtime effect. Log `[S4b] Colapso de …`.
4. Reset `Stress = floor(StressMax * breakdownStressResetFraction)` — default fraction is `0.5`, configured on `MeterTuningSO.breakdownStressResetFraction` (M4.6F-2; previously authored on `GigManager` directly).
5. **KO (KO-1, Claudio 2026-12-01).** The musician is knocked out for `GigManager.CollapseKoLoops` loops (default **3**; Inspector field `collapseKoLoops`, F5 ▸ Colapso ▸ `colapso.ko`, 0 = off): no card of theirs can be played. One enforcement point for both play paths (`GigManager.CanConsumePlay` / `TryConsumePlay` return false while `MusicianBase.IsKo`); the overlay reason is `UnplayableReason.PerformerKo` for cards with a fixed performer (`SSoT_Card_System.md` §10.5). Counted down at every loop end (`MusicianBase.TickKoLoop`, called first in `OnCompositionLoopFinished`). A song is built from scratch, so a musician KO between songs is absent from the next one until the count runs out; a track already sounding keeps sounding. Shown as a grey, still sprite, floaters «KO · N» / «¡DE VUELTA!» (they wait for a running camera zoom to end) and a first line in the musician hover (`ui_mus_ko`). Not applied in the tutorial. Log `[KO-1]`. Reason: before this a collapse cost a heart and left Exposed, and the player felt no consequence in play. Played once (2026-12-01, El jefe: Ziggy out for a whole song, gig still won in 3 of 5): whether 3 loops is enough is a balance question.

**Open (D9 of S4b):** in the demo no card heals Stress (`starter_take_five` exists in no deck), so
Exposed after a breakdown may snowball; decide after playtesting. Long-term idea: «Nervioso»
(`reference/ideas/2026-11-11_nervioso.md`). The Shaken notes below describe the status, which the
breakdown no longer applies by default.

**Shaken MVP runtime behavior:**
- SO config: Replace, MaxStacks=1, LinearStacks, `AudienceTurnStart` tick
- Duration: applied at Audience Turn of Song N → expires at the **start** of the Audience Turn of Song N+1
- Active through: rest of Audience Turn N, Player Turn N+1 (action window), Composition N+1, Performance N+1, Song End N+1
- This is one complete song cycle from the musician's next action window through the following song's end

**Shaken gameplay restrictions (design intent — not yet enforced in runtime):**
- the affected musician cannot play **Action cards** in the Between-Songs window while Shaken
- Composure granted to that musician is reduced by 50% (round down)
- these restrictions are pending a follow-up design/implementation pass

### 6.4 Exposed
**Scope:** Musician  
**Combat meaning:** amplifies incoming Stress. Each Exposed stack adds `0.25` to the stress multiplier in `ApplyIncomingStressWithComposure` (`_exposedMultiplierPerStack = 0.25f` on `BandCharacterStats`).

Rules:
- Exposed applies to musicians only
- there is no Stress path on `AudienceCharacterBase`; Exposed has no audience equivalent in MVP

### 6.5 Feedback DoT
**Scope:** Musician (MVP); Audience deferred  
**Combat meaning:** per-turn stress damage applied during `AudienceTurnRoutine` in `GigManager`.

Rules:
- each Feedback stack applies 1 incoming stress per tick, routed through `m.Stats.ApplyIncomingStressWithComposure`
- applies to musicians only in current implementation
- audience Feedback DoT requires a Stress path on `AudienceCharacterBase`, which does not exist — explicitly deferred

---

## 7. Canonical combat phase flow

### Phase 0 — Gig setup
- load band roster, audience roster, and encounter config
- initialize gig-level state such as Cohesion and score tracking
- prepare initial deck/hand state as required by the runtime flow

### Phase 1 — Between-Songs Action Window
- player may play **Action cards** subject to timing rules
- cleanup / prep decisions occur here
- musician restrictions such as `Shaken` apply here

### Phase 2 — Composition
- player plays **Composition cards**
- composition choices define or modify the musical structure for the coming performance
- composition may also apply immediate systemic effects when authored to do so

### Phase 3 — Performance
- the song runs through one or more loops
- loop-level evaluation updates SongHype, impression, and related song-scoped meters
- Inspiration generation hooks live here

### Phase 4 — Song End conversion
- accumulated loop outcome converts into audience-facing progress
- update `Vibe`, `Convinced`, and song-result summary values
- update GigScore trackers as needed

### Phase 5 — Audience Turn
- each audience member executes one telegraphed ability/action pattern
- audience pressure is applied primarily through Stress and disruption
- check victory/failure conditions before advancing

---

## 8. Conversion hooks (thin contract)

This SSoT owns the structural hook points.
Detailed tuning can move into a future scoring SSoT without changing combat authority.

### 8.1 Loop -> SongHype
- LoopScore is converted into a base SongHype delta via `LoopScoreCalculator.ComputeHypeDelta` using Inspector-tuneable `HypeThresholds`
- LoopScore uses adaptive role-budget scoring: the 12-point role budget is distributed proportionally based on either distinct roles filled (RoleNormalization mode) or musicians actively playing (MusicianParticipation mode), selectable via `LoopScoringConfig.mode`
- `possibleRoleCount` and `totalMusicians` are auto-detected at gig start from the band's deck composition cards and roster
- Flow no longer modifies this delta (retired M4.2). Flow interacts with the Vibe layer instead (see §6.1)

### 8.2 Song End -> Vibe
- SongHype01 + audience impression aggregate produce VibeDelta
- VibeDelta is applied per audience member

### 8.3 Song/Gig -> rewards and progression
- GigScore aggregates song-level outcome for reward/progression purposes
- exact reward economy is outside this SSoT

---

## 9. Card roles inside combat

This combat SSoT does **not** own the full card data model.
It owns only the card roles inside the combat loop.

### 9.1 Action cards
- played in action windows
- primarily express tactical control, recovery, crowd interaction, and immediate combat-state changes

### 9.2 Composition cards
- played during composition
- primarily express musical structure and future loop shaping
- may also carry immediate systemic card effects in the MVP contract

Per-musician play frequency for both roles is governed by the per-turn play
economy (§14): 1 Action + 1 Composition per musician per period.

The canonical card model and payload semantics live in `SSoT_Card_System.md`.

---

## 10. Explicit exclusions for the baseline MVP

The following are **not** part of the governed MVP combat core unless explicitly promoted later:
- Tall / Blocking / row-based tactical positioning
- advanced movement vocabulary
- special multi-bar audience boss mechanics as baseline rules
- deep reward/progression balance
- package-internal MIDI composition behavior

These can exist as planning/reference material without overriding this SSoT.

---

## 11. Implementation status (Phase 4 complete — 2026-03-23)

| Feature | Status |
|---|---|
| Composure absorption (positive Stress) | ✅ Validated (B1/B2) |
| Composure clear at PlayerTurnStart | ✅ Validated (B6) |
| Flow stacks boost Vibe per card play | ✅ Validated (B3) |
| Song-end Flow + Composure reset | ✅ Validated (B7) |
| Breakdown → Cohesion−1 + Stress reset + Shaken application | ✅ Implemented (Decision C) |
| LoseGig on Cohesion ≤ 0 | ✅ Implemented (Decision D); publishes `GigOutcomeEvent(Cause = CohesionCollapse)` since TUT-REDESIGN-B (§16) |
| Exposed stress multiplier on musicians | ✅ Implemented (Decision E) |
| Feedback DoT on musicians (AudienceTurnRoutine) | ✅ Implemented (Decision E) |
| Audience Feedback DoT | ⛔ Deferred — no Stress path on audience |
| Shaken gameplay restrictions enforcement | ⬜ Pending design decision |
| Composure penalty during Shaken | ⬜ Pending — design intent only |
| Flow bifurcation (flat Action / mult Composition+SongEnd) | ✅ Implemented (M4.2) |
| Per-performer Flow on Action cards | ✅ Implemented (M4.2) |
| Adaptive LoopScore (role-budget normalization) | ✅ Implemented (M4.2) |
| Flow → SongHype path | ❌ Retired and removed (M4.2) |

---

## 12. Configuration architecture (M4.6F-2)

`GigManager` is the runtime orchestrator for combat; it does not own gameplay tuning, presentation pacing, or dev toggles as inline-serialized fields. As of M4.6F-2 those values live on four ScriptableObject assets that GigManager references:

| SO | Concerns |
|---|---|
| `GigFlowSettingsSO` | JamRules, Action card gating, Gig End behavior, setup-screen defaults, **Song Tail** (SONG-TAIL-1: `songTailEnabled`, `songTailLevel01`, `songTailFadeSeconds`, `songTailHandoffLeadMs` — `SSoT_Audio` §4.10), **Play Timing Probe** (PLAY-TIMING-0, log-only: enable, window, PERFECT/EXCELLENT ms, calibration offset — `SSoT_Runtime_Flow`) |
| `MeterTuningSO` | SongHype caps/seed, Vibe/Hype balance, Flow→Vibe (bifurcated MVP), `LoopScoringConfig`, `HypeThresholds`, `breakdownStressResetFraction` |
| `GigPresentationSO` | Audience beat curve/threshold, idle BPM, sequence pacing values, **four independent Vibe-presentation switches** (`showSongHypeBar`, `showVibeReadout`, `showVibeEffectivenessLabels`, `showVibeProjectedNumbers` — see §12.1, BIGNUM-1 2026-09-09), **convinced audience sprite tint** (`convincedSpriteTint`, CONV-TINT-1 2026-09-27 — meaning in `SSoT_Audience_and_Reactions` §4.3) |
| `GigDevSettingsSO` | Inspector-time toggles only: `useLogs`, `useCompositionLogs`, `debugSongHype`, `debugInstrumentPicker`, `debugMusicianVolume` |

Scene-instance references (cameras, hand, composition UI, position lists, scene changer, MidiGenPlayConfig boundary, songHypeDebugSlider, background container) remain inline-serialized on `GigManager` — they cannot be assets.

### 12.1 Vibe presentation switches (BIGNUM-1, 2026-09-09)

Four independent booleans on `GigPresentationSO`:

| Field | Governs | Demo asset (D-BN-11=A) |
|---|---|---|
| `showSongHypeBar` | the SongHype bar **only**. Before BIGNUM-1 it also hid the C1 readout; that coupling is gone (D-BN-7=A). | OFF (D-S5f-6=B: simplified gig 1) |
| `showVibeReadout` | the C1 "big number" and its hover tooltip. New at BIGNUM-1. | ON |
| `showVibeEffectivenessLabels` | the per-member ¡Súper!/Normal/Resiste/Inmune labels. **Existed undocumented before BIGNUM-1 (F-BN-2).** | ON |
| `showVibeProjectedNumbers` | the per-member `-N` text **only** — NOT the predicted bar segment, which is its own surface (D-BN-16=A). | ON |

SongHype still accrues, stage SFX still fire and song-end conversion is unchanged whatever
these are set to: they are presentation, not rules.

**Bar visibility (S5e-ext, amended by D-BN-17=A).** Steady-state rule is now
"full meter AND no prediction → hidden". `CharacterCanvas.SetPredictionVisible` is raised by
the audience canvas from the live projection; band canvases never raise it. This section is
the policy's **first authoritative home**: before BIGNUM-1-DOC the S5e-ext rule existed only
in a `CURRENT_STATE.md` batch row and a `changelog-ssot.md` entry (2026-07-02). Presentation
rationale: `planning/Design_Vibe_Telegraph_v0_1.md` §10.4.

**Convinced concealment (CONV-TINT-1b, 2026-09-27).** On a convinced audience member the whole canvas is
concealed by a state `CanvasGroup` layered **above** this policy; the policy itself is unchanged and keeps
running underneath. Without it a convinced member's bar (meter at 0 = not full) was always visible.
Home: `SSoT_Audience_and_Reactions.md` §4.3.

**New presentation accessor:** `GigManager.CurrentBpm` (last BPM resolved for the part being
played; 0 before the first part). Exists for the readout pulse while BEAT-1 is open.

**Scene note (F-BN-9).** `GigCanvas` lives in the persistent **ALWTTTCore** scene, loaded
additively by `CoreLoader`. No reference from that canvas to an object in the gig scene can
be serialised — Unity does not serialise cross-scene references. Any such link must be
resolved at runtime. This is a general constraint on GigCanvas work, not a tooltip quirk.

Façade properties on `GigManager` (`FlowActionFlatBonus`, `FlowActionVibeBonusPerStack`, `FlowVibeMultiplier`, `BreakdownStressResetFraction`) are preserved for callers written before F-2 and now delegate to `MeterTuningSO`.

> **Audio-mix note (M-AUDIO-MIX, 2026-06-15):** `GigManager` also carries an `audioMix` (`AudioMixSettingsSO`) inline-serialized ref and the audio-mix load/re-apply wiring (`ApplyPersistedAudioMix`, `ReapplyMusicianMix`, `ComputeEffectiveMusicianVolume01`, and the `#if ALWTTT_DEV` `DevSet…` audio wrappers). These are **governed by `SSoT_Audio.md`**, not here — locality is on the audio SSoT; cross-referenced from this section only because the wiring physically lives on `GigManager.cs`. `GameplayData.globalMusicVolume01` was removed in the same batch (global music migrated to `AudioMixSettingsSO`).

---

## 13. Launch contract (§5.3.5 / D-FAST-1=C)

A gig is initiated by exactly one code path: `GigLauncher.Launch` (static
service under `Assets/Scripts/Managers/GigLauncher.cs`). Three callers
exist or are planned:

1. **Manual GigSetup** — `GigSetupController.OnStartPressed` builds a
   `RunConfig` from picker UI state and dispatches.
2. **Main Menu auto-launch** — `MainMenuController.OnStartPressed` reads
   `GigDevSettingsSO.AutoStartFromDefaults` and a wired
   `DemoLaunchConfigSO`, converts the SO to a `RunConfig` via
   `DemoLaunchConfigSO.ToRunConfig`, and dispatches. Bypasses GigSetup
   entirely for the demo cut (single fade cycle MainMenu → Gig).
3. **Linear demo map** (MAP-DEMO-1, 2026-10-28) — `LinearMapController`
   (`Assets/Scripts/Map/`) is the shipped form of the planned
   LadderRunner: a fixed node sequence, one `DemoLaunchConfigSO` per node,
   dispatched one at a time. The roster is passed on the first node only
   (`bandRoster: null` afterwards); later nodes set
   `RunConfig.preserveRunState = true`; the last node is the boss
   (`isFinalEncounter = true`). With `GigDevSettingsSO.StartOnLinearMap`
   on (takes precedence over `AutoStartFromDefaults`), the Main Menu Start
   button resets the run (`InitGameplayData` + `SetInitialDeck`) and opens
   the map scene instead of launching a gig.
4. **Ship hub** (S5 NAVE-1, 2026-11-11) — scene `1c - Ship Hub` (build
   index 9, last; `SceneData.shipInteriorSceneIndex` = 9, so
   `SceneChanger.OpenShipScene()` opens it; `2 - Ship Interior` stays in
   the list for Phase C). `ShipHubController` (`Assets/Scripts/ShipHub/`)
   builds one `ShipRoomZone` per room over the cutaway image: rooms are
   data (name, rect 0..1 from the image's top-left, `opensMap`, art,
   `inDevelopment`). Hover tints the room and labels it; the captain's
   cabin opens the map; every other room opens a full-screen room screen
   («EN DESARROLLO», «Volver», «Siguiente» with 2+ arts) built in code. On
   the first visit of a run (`LinearMapNextNode == 0`) the exterior art
   fades out over the cutaway (any key skips). It does not launch gigs.
   With `GigDevSettingsSO.StartOnShipHub` on (takes precedence over
   `StartOnLinearMap`), Start resets the run like (3) and opens the hub.
   The scene has no EventSystem of its own (the persistent `UIManager`
   carries it) and needs its own `SceneChanger`; it works only when
   entered from the menu.

**Band lineup (S6 NAVE-2, 2026-11-11; D-PLAN-1=A).** The hub room with
`Room.opensLineup` (the dormitory) opens `BandLineupScreen`
(`Assets/Scripts/ShipHub/`), built in code over the «Personajes» art: the lit
art fills an aspect-fitted frame; each musician card is a `RectMask2D` window
holding the full silhouette art aligned to the frame, so a musician out of the
band shows as a silhouette in place (no cut-out art). Cards are data
(label, `MusicianBase`, rect 0..1 from top-left) in stage order; presets are
data (`duo`, `trio`, `cuarteto` with members; D1=B). Clicking a card toggles
that musician freely, never below `minMusicians` (2); a pick matching no preset
is `libre`. Every change is written at once to
`PersistentGameplayData.SetChosenBand(roster, lineupId)` (no confirm step);
the first open of a run with no pick applies the default preset (cuarteto).
`InitData` clears the pick. The first map node launches with
`ChosenBandRoster` when set, else with the config roster (D2=A), and rebuilds
`RunConfig.deckLabel` from the roster that plays. After the first gig
(`LinearMapNextNode > 0`) the screen is read-only and shows
`pd.MusicianList` (D3=A). Telemetry: `GigRecord.lineupId`
(`duo|trio|cuarteto|libre|config`, schema v2; D4=A). Known gap: `GigManager.BuildBand`
places musician *i* at `musicianPosList[i]`, slots authored for four, so 2–3
musicians crowd one side (D5=A: per-count layouts in S7); its bound check
`Count >= i` is off by one. *(Closed at S7, below.)*

**Band placement on stage (S7 ELENCO-1, 2026-11-12; D5=A).** `GigManager.bandStageLayout` points at a
`BandStageLayout` (`Assets/Scripts/Characters/`) in `3 - Gig Scene`: hand-placed formations by musician
count (Dúo 1–2, Trío 1–3, Cuarteto 1–4, each a list of slot `Transform`s), plus `Auto Left` / `Auto
Right`. `BuildBand` takes the formation whose count matches; otherwise the automatic line lerps
between the two auto points at `(i + 0.5) / count`; with no layout assigned, the legacy
`musicianPosList`. Musicians are parented to their slot (they inherit its scale). The off-by-one is
fixed (`i < Count`), also in `BuildAudience`. Log: `[S7] Band layout | size=N | source=formation|auto|legacy (…)`.
Editor: «ALWTTT ▸ S7 ▸ Crear colocación de la banda» builds the object from the legacy slots; the
Character Lineup window previews any band size and encounter on the stage. After the demo: the player
places the band (D5 C).

**Return destination (S5 NAVE-1, D2=A).** `GigRunContext.GigReturnDestination`
is `Map`, `GigSetup` or `Ship`. `LinearMapController.gigReturnDestination`
(default `Ship`) is passed to `DemoLaunchConfigSO.ToRunConfig`, so demo gigs
return to the hub (`GigManager.ReturnToMap` → `OpenShipScene`); the map has a
«Volver a la nave» button (`OnBackToShipPressed`). A run counts as a map run
(no Retry, COH-1) when its destination is **not** `GigSetup`. The hub repeats
the cohesion ≤ 0 → Game Over check at `Start`, as a safety net.
Cohesion outside the gig (map; available for the hub) is drawn as hearts by
`CohesionPipsView` (`Assets/Scripts/UI/`), a copy of `GigCanvas.SetCohesion`
(debt: unify after the demo).

GigLauncher's responsibilities (atomic):
- Apply `bandRoster` to `PersistentGameplayData.SetBandRoster` (skipped
  if null/empty — supports inter-encounter band carry-over).
- Ensure `GigRunContext` singleton; call `BeginRun(runConfig)`.
- Call `PersistentGameplayData.ApplyRunConfig`.
- Set `PersistentGameplayData.IsFinalEncounter = isFinalEncounter` (B3-
  demo-polish A6 hack carrier; removed when meta-progression sectors land).
- Navigate via `SceneChanger.OpenGigScene`.

**Run-state carry-over (MAP-DEMO-1 / D-MAP-DEMO-1=A).** `ApplyRunConfig`
rebuilds the deck (starters or `bandDeck`) and resets SFX unlocks on every
launch **unless** `RunConfig.preserveRunState` is true, in which case the
current deck and SFX unlocks are kept (mid-run nodes). The gig reads its deck
from `PersistentGameplayData`, so rewards earned on one node reach the next.

**Linear-map progress (MAP-DEMO-1).** `PersistentGameplayData.LinearMapNextNode`
is advanced when a node is launched: a node is consumed win or lose
(D-MAP-DEMO-2=A). The map returns to Game Over when cohesion ≤ 0 (D-DIAG-1) or
when every node is consumed. Both run fields reset with `InitGameplayData`.

**Map-run loss (COH-1, 2026-11-01).** In a map run the gig itself routes the
loss: `GigManager.LoseGig` resolves `GigLossOutcome` and wires the single panel
button to `ReturnToMap(false)` («Continuar») or to `GoToGameOver` («Fin de la
gira»: cohesion 0, or the boss lost). The map's own Game Over checks stay as a
safety net (e.g. Dev «force lose»). Panel table: `SSoT_Gig_Encounter` §8.3.

**Linear-map presentation (MAP-DEMO-2, 2026-11-01).** `LinearMapController`
also: pans the camera from `introPanStart` to its scene position on the first
node (`AnimationCurve` easing; any key skips; node clicks ignored meanwhile);
draws a dotted path of generated dot sprites through past stops → start
anchor → nodes (traveled segments dimmed; dots use the nodes' material); binds
decorative `pastStops` (completed, tooltip, not clickable); and shows an
authored `bossPreview` UI card while hovering the boss node
(`SectorNodeVisual.SuppressTooltip`, `CanvasGroup.blocksRaycasts = false`).

**Tutorial opt-in once per run (MAP-DEMO-1).** `GigManager.Start` shows the
opt-in prompt only while `PersistentGameplayData.TutorialOptInAnswered` is
false; later gigs and Retry reuse the stored answer.

Failure mode: GigLauncher returns `bool`. Callers treat `false` as
"launch did not happen" and decide whether to fall through (e.g.
MainMenuController falls through to manual GigSetup on auto-launch
failure).

`SSoT_Scoring_and_Meters` retains semantic authority for the meter-stack contract; this section governs only where the values are authored.

---

## 14. Per-turn play economy (ECON-1)

Batch ECON-1 (2026-07-07). Decisions D-ECON-1..5 locked 2026-07-06.

### 14.1 Rule
Each musician may play at most **1 Action card and 1 Composition card per
period**. The two pools are independent (consuming one never gates the other).

### 14.2 Period definition
A **period** is either:
- the pre-song `PlayerTurn` action/composition window (counts as ONE period), or
- each individual performance loop.

D-ECON-4=A: the limit is a strict 1 in ALL periods — the pre-song window gets
no larger allowance. Consequence: a musician cannot both anchor a song
pre-song (e.g. Wormus) and add a second composition card (e.g. Singing Field)
before Play; the second card enters as a mid-song add and is audible from the
loop after its drop (≥2). Under playtest observation; the fallback
(pre-song = 2 composition plays) is a one-line config change.

### 14.3 Reset seams (code truth)
Budgets refill for every live musician at three seams in `GigManager`:
- **Seam A** — `GigPhase.PlayerTurn` case, immediately before
  `OnPlayerTurnStarted` fires (gig start + every between-songs turn).
- **Seam B** — `OnPlayPressed()` (opens the loop-1 performance period).
  NOTE: the `GigPhase.SongPerformance` phase case is NOT a live seam — it is
  bypassed while `_session != null` (ExecuteGigPhase TEMP guard); the plan's
  original anchor was corrected during implementation.
- **Seam C** — `OnCompositionLoopFinished`, placed BEFORE the F-3 draw/insp
  early-return so the per-loop refill is config-independent.
  **Bonus-loop exception (R5-d, D-R5-6=B):** the refill is suppressed when
  `CompositionSession.LastFinishedLoopWasBonus` is true. A bonus loop is music,
  not card tempo, so it does not open a new performance period. The suppression
  is surgical — the `LoopResolvedEvent` publish, the Vibe refresh, the F-3 draw
  and the per-loop inspiration all still fire for that loop. Nothing is lost
  permanently either: Seam A refills at the next PlayerTurn. What the player
  does not get is an extra play window bought with a resource.
Resets are idempotent refills; overlapping seams are harmless.

### 14.4 State and API homes
- Pools: `BandCharacterStats` — `Max/Remaining ×2`, `InitTurnPlayBudget`,
  `ResetTurnPlayBudget`, `TryConsumePlay`, `OnTurnPlayBudgetChanged`
  (D-ECON-2=A).
- Central gate: `GigManager.CanConsumePlay / TryConsumePlay(MusicianBase, bool)`.
- Enforcement: Action path consumes in `HandController.TryPlayInGig` (branch 2,
  after timing + inspiration + target resolution, before animation/Use);
  Composition path checks in `GigManager.TryPlayCompositionCard` BEFORE
  delegating and consumes ONLY when the session accepts the play.
- Maxima seeded at gig setup from `GigFlowSettingsSO`
  (`DefaultActionPlaysPerTurn` / `DefaultCompositionPlaysPerTurn`, both 1);
  no per-musician authoring field yet (D-ECON-5=A).
- **[DEV-TUNING-1] Dev override.** Maxima pass through `GigManager.GetEffectivePlayMaxima`
  and are re-seeded on every period reset (`InitTurnPlayBudget` instead of
  `ResetTurnPlayBudget`), so the F5 «Cartas por turno y músico» mode applies from the next
  period. «Sin límite» = 99 + 99; «Una en total» keeps the asset maxima and, on a consumed
  play, calls `BandCharacterStats.ExhaustTurnPlayBudget` (both pools to 0). Without
  `ALWTTT_DEV` the asset maxima are used unchanged. See `SSoT_Dev_Mode.md` §23.
- **Side effect (R5-b):** the consumed branch of `GigManager.TryConsumePlay` carries the
  Voltage generation hook (see `SSoT_Status_Effects.md` §5.10). The hook **reads** the result
  of the consumption; it does not write budget. Covering regression: ST-R5b-6. Anyone reading
  ECON-1 before refactoring the gate — or adding a third caller — must know it is no longer
  purely accounting. Attribution consequence: the payer resolved by §14.5 is the generator, so
  an `AnyMusician` card billed to Conito generates and a Conito card billed elsewhere does not.
- **Orthogonal gate (R5-d; ordering fixed in R5-g, 2026-08-29):** the resource cost
  (`GigManager.CanPayResourceCost` / `TryPayResourceCost`) is a *third* independent gate beside
  Inspiration and ECON-1 — never a substitute for either. **Both paths now share one shape:
  check everything, then spend.**
  - **Action path:** checked at `HandController` **2b.5** — after target resolution, immediately
    **before** the ECON-1 block — and spent after `TryConsumePlay`.
  - **Composition path:** checked in `TryPlayCompositionCard` before the one-shot animation,
    spent only on a session-accepted play.

  **Correction of record (R5-g).** Until 2026-08-29 this bullet read "checked at HandController
  2a.6-bis". **No such step ever existed in the code**: `2a.6` is the bonus-loop precondition and
  nothing on the action path pre-checked the resource. The single call site was the *consuming*
  one, placed after the budget gate, so the comparison ran against a balance the player did not
  yet hold when deciding (the R5-b Voltage grant fires inside `TryConsumePlay`). The doc
  described the intent; R5-g implemented it. The location moved from the documented `2a.6-bis`
  to `2b.5` because the payer does not exist until 2b resolves it.

  Contract home: `SSoT_Status_Effects` §5.10.

- **Denial funnel (TUT-REDESIGN-B, 2026-09-03, D-TUTB-1=A).** Every play denial — the three
  composition gates of D-R6-7 in `TryPlayCompositionCard` (ECON-1 / final-loop lock / resource
  cost) plus `CompositionSession.Fail(msg, reason)`, and the **four** action gates in
  `HandController` (timing, inspiration, bonus-loop precondition, resource cost, ECON-1) — now
  passes through **`GigManager.ReportPlayDenied(PlayDenyReason, text, card, payer)`**. It does two
  things in one place: shows the message via `GigMessageUI` and publishes `PlayDeniedEvent` on
  the sensory bus. Why one funnel: "we told the player" and "we told the bus" must never diverge,
  and a gate that forgets one of the two is the failure mode this replaces.
  **Record:** before this batch **the action path showed no message at any of its gates**;
  `GigMessageUI` (D-R6-7) covered composition only. **Closes session finding H-4** (TUT-REDESIGN-B):
  the "three prior gates" referenced by the coverage-matrix row for `GigMessageUI` are exactly
  ECON-1 / final-loop lock / resource cost in `TryPlayCompositionCard`. Display side:
  `SSoT_Card_System.md` §10.5. Inspiration denials on the action path are signalled by the
  existing flash, without text.

### 14.5 Attribution
Cards with `AnyMusician` performer bill the musician the play pipeline
resolves: fixed performer → hover (composition only) → `SelectedMusician`
fallback (D-ECON-3=A). The pips are the player-facing feedback for this
attribution.

**Overlay scoping (CARD-UX-1 / D5, 2026-07-13).** The unplayable-card overlay
(`SSoT_Card_System.md` §10.5) takes budget into account **only when the payer is
statically resolvable** (`FixedPerformerType != None`). `AnyMusician` cards —
whose payer depends on hover / `SelectedMusician` at drop time — are excluded
from the overlay's budget input until **D-ECON-GENERIC** resolves. Enforcement is
unchanged: `TryConsumePlay` still denies the drop. Rationale: a false red on a
card that *is* playable against another musician is worse than a false green on
an advisory overlay. ECON-1's rule itself is untouched by this scoping.

### 14.6 Relation to Inspiration
Inspiration cost is an ORTHOGONAL gate (HandController 2a.5 / session step 1)
and is untouched by ECON-1. Budget burns only on successful plays: a play
denied for cost does not consume budget, and a composition drop the session
rejects does not consume budget. Cards that keep a cost > 0 read as "finishers"
(see `Design_Action_Economy_v1.md` and D-ECON-6). The finisher layer is
designed but not yet populated: under D-ECON-6=DEFER (2026-07-07) every starter
card is cost 0, and which cards become finishers (cost > 0) is deferred to a
future design batch (finisher costs tuned in S5i).

### 14.7 UI contract
Two pips per musician on `BandCharacterCanvas` (Action / Composition), pushed
via `OnTurnPlayBudgetChanged`. Lit = play available; dimmed = consumed;
re-lit at every seam reset. Steady-state visible (not hover-gated, not under
the full-bar concealment root).

**Hover tooltip (DEMO-FIXES-A, 2026-07-15, D-DF-6=A).** Each pip carries an
`EconPipTooltipTarget` (`IPointerEnter/ExitHandler` → the existing `TooltipManager`
pipeline, `StatusIconBase` pattern — single tooltip source), auto-attached and fed the
remaining count by `BandCharacterCanvas.UpdateTurnPlayBudget`. Copy: "N action/composition
card use(s) left this turn." Presentation only — zero semantic change; requires the pip
`Image.raycastTarget = ON`. Closes the ECON-1 transparency debt on the pips. ST-DF-12 PASS.

The pips remain the budget's **primary** player-facing feedback. The card overlay
(`SSoT_Card_System.md` §10.5) is a **second, partial** surface — statically-resolvable
payers only, per §14.5 — and is advisory; the pips and the overlay must agree on the
frame after a play (regression ST-CU-10, CARD-UX-1).

**Pips hidden for the demo (GIG-UI-1, 2026-11-03, D-UI-3=A).** Claudio's call after seeing the
card's unplayable panel name the spent play («ya usó una carta de acción/composición»): the pips are
deactivated in `BandCharacterCanvas.prefab` (`PlayBudgetRoot`) to clean the musician UI. The push
code above still runs and writes alpha to inactive objects. **Consequence for this section:** the
card overlay + its hover reason become the **only** budget surface, and it is partial (§14.5):
`AnyMusician` cards and hover-attributed compositions never go red, so for them the player learns
the budget only from the drop denial message (`ReportPlayDenied`). Accepted for now; re-evaluate in
DEMO-1211 S4 (LEGIB-1b). The rule itself is unchanged.

### 14.8 Scope notes
- Dev Mode card spawner adds cards to hand; plays still route through
  `TryPlayInGig`, so the budget applies to spawned cards (T0b audit,
  2026-07-07). Ship/rehearsal context has no budget (out of gig scope).
- Decision table: D-ECON-1=A (batch slot S5g→ECON-1→S5h), D-ECON-2=A (state
  home), D-ECON-3=A (attribution), D-ECON-4=A (strict Y=1), D-ECON-5=A
  (flow-default maxima), D-ECON-6=DEFER (2026-07-07: all starter costs → 0;
  finisher card designation deferred to a future batch).

---

## 15. Composition strip (HUD-COMP-1, 2026-08-26)

The player-facing readout of what the band is currently playing. Implemented truth; the
originating spec, `Composition_View_Spec.md`, was **declared lost on 2026-08-26** (D-DOC-5) and
is not in the project knowledge; **this section is the only record of the strip**, written from
the shipped implementation rather than summarised from that spec. Treat it accordingly: there is
no upstream document to reconcile against, so a future change edits here or nowhere.

### 15.1 What the strip shows

- A **context row**: loop pips, time signature, tempo, mood.
- **One row per `(musicianId, role)`** in roster order, **including placeholder rows for
  musicians with no track**. An empty seat is information, not clutter (D7).

### 15.2 Row identity

The row key is `"{musicianId}|{role}"`. **One musician may occupy two rows** — this is the
BASS-1 pair rule (`SSoT_Runtime_CompositionSession_Integration.md` §8 inv 10) surfaced in the
HUD, not a new concept. Anything that reconstructs this key must not collapse it to
`musicianId`.

### 15.3 Row states

Empty · newly added · pending render · active Lv1 · active Lv2+ · levelling up · replaced.

> **Two states are defined but not live, and must not be read as implemented:**
> **«muted»** has no data source wired — the state exists in the view model and nothing feeds
> it. **Track level** is supported by the UI but the model field does not exist; filling it is
> **R7** work (`planning/Design_Track_Card_Levels_v0_1.md` §7).

### 15.4 Final-loop warning

The last loop pip uses a **diamond shape in addition to red colour**. The reason is a contract
one, not decorative: the composition lock (`UnplayableReason.FinalLoopLock`,
`SSoT_Card_System.md` §10.5) changes what the player may legally do, so it must be legible
without relying on colour.

### 15.5 Pending-render granularity

Pending state is tracked **per musician, per part**. A change to a *part property* (time
signature, tempo, tonality) marks the **whole part** pending, and that is correct rather than
coarse: every track re-renders when a part property moves.

### 15.6 Text budget at rest

At rest the strip shows **the card name and nothing else**. Role, time signature, tempo and
mood are carried by icon, shape and colour (D5); their text lives only in hover.

### 15.7 Read surface

The strip consumes the three read-only seams of
`SSoT_Runtime_CompositionSession_Integration.md` §5.5 and shows the **rendered** tonality,
never the model's. It writes nothing.

> **Known defect (HUD-COMP-1, deferred).** The hover's `Instrument:` line does **not** resolve
> reliably. The seam and the three-segment pin key are correct (§5.5); what still fails is the
> *moment* of the query, despite the hover fix. Diferido a sesión posterior. See §8 inv 15.

> **Known gap (HUD-COMP-1 / D-07, roadmap not SSoT).** `TrackEntry` does not store the card's
> `PartEffect`s (explicit TODO in the model), so the hover prints `Modifiers: -`
> permanently. It is printed **on purpose**, so the absence reads as a known hole rather than
> an oversight. Candidate for its own batch if design wants modifiers exposed.

---

## 16. Gig end — loss cause, early victory, song ceiling (TUT-REDESIGN-B, 2026-09-03)

Implemented truth. Until this batch the gig end had no section of its own: the Cohesion defeat
lived in §6.3 step 2 and victory was only evaluated after the song budget ran out. Both changed.

### 16.1 `LoseGig(GigLossCause)` — the Cohesion defeat now publishes (D-TUTB-3=A)

- `GigOutcomeEvent` carries a **`Cause`** (`GigLossCause`), **mandatory in the constructor**. A
  mandatory field, not an optional one, for the same reason `StatusAppliedEvent.Effect` is: a
  future publisher must not be able to compile with an unclassified loss.
- `GigManager.LoseGig(GigLossCause)` publishes the event and then delegates to the existing end
  path. The Cohesion route (`MusicianBase.OnBreakdown → BandCohesion 0`) calls it with
  `CohesionCollapse`, so the defeat that previously published nothing — the blind spot recorded
  by TLM-1 (`SSoT_Dev_Mode.md` §17.3, D-TLM-3=A) and by the tutorial (`tut_gig_lost` never fired
  on it) — is now visible to every bus consumer. **TLM-1b is consumed by this.**
- The parameterless **`LoseGig()` stays mute on purpose**: it is the Dev/Debug entry
  (D-S4-SRC=A — editor Debug Win/Lose menus bypass the bus by design). Do not "fix" it.

### 16.2 Early victory (D-TUTB-7=C)

At the end of each song, once the song-end Vibe has been applied (§7 Phase 4), **if every audience
member is convinced the gig resolves as won immediately — before the audience acts** (`AllAudienceConvinced`
check). Before this batch victory was only evaluated when the song budget was exhausted, so a
band that convinced the whole crowd in song 1 still had to play out the remaining songs and eat
the audience turns in between. Why before the audience turn and not after: the audience turn is
pressure on a band that has nothing left to win; resolving first is what a spectator expects.

### 16.3 Song ceiling: 6 (tuning, not contract)

`requiredSongCount` is **6** in the demo config (was 2 in the asset vs 4 documented — F-TUTB-2,
resolved by D-TUTB-7=C). With early victory the ceiling is the *maximum* length of a gig, not its
typical length. The number is tuning and lives in the asset; this section records the rule, not
the value. **Observed-behaviour limit:** songs 3–6 of a gig have never been played in a smoke;
deck recycling at that depth is code truth, not observed truth (`CURRENT_STATE.md` §2).

### 16.4 Known gap

**F-TUTB-3 (open):** a `PlayerTurn` branch of `GigManager` (~l.1012) calls `WinGig` / `LoseGig`
without publishing `GigOutcomeEvent`. Reachability unverified. Recorded, not resolved.

Consumers: `TutorialController` (`tut_gig_won` / `tut_gig_lost`), `DevRunTelemetryLogger`
(`lossCause`), `DevGigOutcomeTracker`. Bus inventory: `Design_Sensory_Contract_v0_1.md` §3.
