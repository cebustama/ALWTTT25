# changelog-ssot — ALWTTT

This changelog records **semantic / documentary changes** (meaning, contracts, authority,
promotions/demotions, splits/merges/supersessions, implemented-semantics changes that required
doc updates). Cosmetic / grammar / formatting-only edits are not logged here.

> **Rotated 2026-07-01 (D-DOC-ROTATE=C).** The full project history from **2026-03-18 →
> 2026-06-22** (Governance migration Batch 01 through S5a) was archived **verbatim** to
> `archive/changelog-ssot_2026-03-18_to_2026-06-22.md`. This active file was restarted with the
> milestone index below + go-forward entries. Nothing was summarised destructively — the archive
> is the complete record; this file is the scannable current-window log. Newest entries at top.
> Go-forward header convention: `## YYYY-MM-DD — TITLE` (the archived newest region used a plain
> `YYYY-MM-DD — TITLE` line without `##`; do not replicate that drift here).

---

## 2026-12-01 — ETEREA-2: Injugable y cartas que el público mete en tu mano (Abucheo)

**Qué cambió (código + contenido; jugado por Claudio en El jefe y su banda; smokes 3–6 por jugar).**
- **Semántico.** `SSoT_Card_System` §3.3.1 (8 palabras clave: entra `Unplayable`), §3.3.5 nueva (Injugable y cartas del público), §3.3.4 (cara de las cartas que solo tienen efecto al desvanecerse: excepción a D6 = A), §10.5 (motivo 0, `KeywordUnplayable`). `SSoT_Audience_and_Reactions` §8: acción `AddCardToDeck = 12`.
- **Decisiones (Claudio).** D1 = A (palabra clave que es la regla), D2 = A (a la mano; llena → descarte), D3 (una acción genérica), D4 (alcance de gig sin limpieza, comprobado en código: `SetupDeck` rehace las pilas), D5 → D5b → D5c (Abucheo: de Rayas a El jefe; de Injugable + Etérea con 1 y 3 de Stress a Etérea, coste 2, se agota al jugarla, 5 de Stress al desvanecerse). Abierta, sin tocar: si el golpe del jefe (5) más la carta es demasiado para un gig que aún no se gana.
- **Código.** `SpecialKeywords.Unplayable`, `CardDefinition.IsUnplayable`, `UnplayableReason.KeywordUnplayable = 10` y su comprobación en `GigManager.EvaluateCardPlayability`, bloqueo del arrastre en `HandController`, `CharacterActionType.AddCardToDeck`, `CharacterActionData` / `CharacterActionParameters` (carta, destino), `Cards/CardActions/AddCardToDeckAction.cs` (nuevo), `DeckManager.AddAudienceCard` (+ llegada animada, evento `AudienceCardAdded`, garantías de robo que ignoran injugables), `CardDefinitionDescriptionExtensions` (cara), `S11AudienceJuice` (color y sonido), `DevRunTelemetryLogger` (v6), Card Editor (casilla Injugable), `Editor/ETEREA2_ContenidoTool.cs` (nuevo), `Tools/telemetria/registro.py` (`recibidas`), `taller.html` (casilla).
- **Contenido.** `Resources/Data/Cards/Publico/abucheo(.asset, _Payload.asset)`, `Art/Cards/Publico/abucheo.png` (la ilustración «neutral5» de Matías, recortada), `Big Guy.asset` (segunda acción de `ab_boo`), glosarios ES/EN (`unplayable`, `abucheo`, `ui_unplayable_keywordunplayable`, descripción de `ab_boo`), `game_symbols.asset` (`kw_unplayable` provisional).
- **Operativo.** `CURRENT_STATE` (fila), `Herramientas_de_prueba.md` (telemetría v6, script de sesión), `POST-DEMO_Plan_de_Sesiones.md` (ETEREA-2 hecha; DESCARTE-1 y ETEREA-3), `planning/active/ARRANQUE_DESCARTE-1.md` (nuevo).
- **Telemetría.** Dos gigs de El jefe registrados como ETEREA-2 (perdidos, margen 99 % y 96 %); ocho gigs de la tarde, registrados por error con esta etiqueta, reetiquetados como ECON-3.
- **Cierre (misma tarde).** Smokes 1–6 jugados por Claudio. Después, sin jugar todavía: (a) la llegada de la carta termina en la mano o en la pila de descarte (`DeckManager.ArrivalRoutine`, `arrivalExitSeconds`); (b) **INDIF-1: la Indiferencia se gasta**, un nivel por cobro bloqueado (`AudienceCharacterStats.ApplyIncomingVibe`), y su asset deja de decaer por turno; textos de `indifference` y `ab_indifference` (ES/EN); `SSoT_Audience_and_Reactions` §5.3; (c) **El jefe y su banda: 3 → 5 canciones** (encuentro y LaunchConfig); (d) `TooltipManager` cierra los paneles al cargar una escena (se quedaban en el menú tras un game over).
- **Cierre, segunda pasada.** (a)–(d) jugados: El jefe ganado en 4 de 5, con dos líneas `[INDIF-1]` (5 y 11 de Vibe bloqueados) y Cool Dude convencido en la canción 4. Después, sin jugar: previsión de Vibe a través de la Indiferencia (`GigManager.S11ThroughIndifference`, plantilla `ui_aud_vibe_indifferent_partial`); texto flotante «¡BLOQUEADO!»; el golpe de una carta que se desvanece suena, hace zoom en el músico y espera más; la descripción de «¡BBUUU!» vuelve a ser corta («Mete un Abucheo en tu mano»).
- **KO-1 (misma tarde, pedido de Claudio, sin jugar).** Un músico que colapsa queda **KO 3 loops**: no se puede jugar ninguna carta suya (`MusicianBase.StartKo` / `TickKoLoop`, `GigManager.CollapseKoLoops`, `CanConsumePlay` / `TryConsumePlay`, motivo `UnplayableReason.PerformerKo = 11`, F5 ▸ Colapso ▸ `colapso.ko`, 0 = sin KO). Se ve gris y quieto, con «KO · N» y «¡DE VUELTA!». No actúa en el tutorial. Texto del colapso actualizado (`ui_mus_breakdown_rule`). Además: sonido al curar Stress (`CardSFX-HealStress`). Segunda partida de El jefe con las reglas nuevas: ganada en 4 de 5. Handoff para la sesión de balance: `planning/active/HANDOFF_ETEREA-2_2026-12-01.md`. **Falta la entrada en `SSoT_Gig_Combat_Core`** (casa del colapso) cuando KO-1 esté jugado.
- **Pendiente.** Jugar KO-1 y esa segunda pasada; ver la carta que mete una habilidad con Shift (como Monster Train); SFX por personaje (no hay lista de necesidades: solo Kid y Cool Dude tienen perfil); taller web sin republicar (falta exportar las opciones desde Unity); glifos de Injugable y Etéreo (Matías); textos ✦ IA por revisar («Abucheo», «Injugable», la frase nueva de «¡BBUUU!»).

## 2026-12-01 — ECON-3a: combos como manos con nivel, Capas se rompe, el loop del solo

**Qué cambió (código + un valor de asset; smokes jugados por Claudio, previsto = real en todos los loops).**
- **Combos (D57, D58 = A, D59):** el combo del loop es la combinación exacta de roles que suenan; uno por loop, cobrado solo cuando entra
  alguien. Diez manos por rol más la banda (`Data/Gig/ComboHands.cs`), con nivel. Fábrica: pareja +2, trío +3, banda +4 (antes +3),
  +1 por nivel. Revierte D46. Tabla (C) rehecha: caras de los músicos, secciones y panel que se ajusta al texto.
- **Capas (D53 = B, D55):** un loop sin entradas rompe la cadena; el solo de un músico que ya sonaba la mantiene.
- **El loop del solo (D60 = A, D61 = A, D62 = A):** el solista que no sonaba cuenta como entrada; el candado de composición se abre cuando
  un Solo añade un loop (revierte D-R5-23); fila temporal en la tira y pista de ritmo temporal para el solo de batería.
- **F5:** tope del Big Num (D54 = B), bases y niveles de combo, interruptor «Cada Solo añade un loop» (D40, apagado) con su límite, y el
  botón Perfil «Matías».
- **Docs:** `SSoT_Scoring_and_Meters` §3.5, `Herramientas_de_prueba.md`, `ARRANQUE_ECON-3.md` (resultado y arranque de ECON-3b).
- **Pendiente:** fábrica del tope y de D40 (ECON-3b), nombres de las manos, glosario y tutorial, texto del rechazo del Finisher,
  avisos `LABEL MISS` con dos solistas en un loop.

## 2026-12-01 — ETEREA-1: Ethereal (se desvanece al acabar la canción) y efectos al desvanecerse

**Qué cambió (código + datos + herramientas; smokes jugados por Claudio).**
- **Regla:** las cartas con la palabra clave `Ethereal` que siguen en la mano cuando acaba la canción se desvanecen: pasan a
  `ExhaustPile` hasta el fin del gig (`DeckManager.FadeEtherealHand`, suscrito a `OnGigSongFeedbackReady`). D1 = A (un turno es
  una canción, antes del turno del público), D2 = A (agotadas), D3 = A (la palabra clave es la regla: `CardDefinition.IsEthereal`).
- **Efectos al desvanecerse (D4 = A):** `CardPayload.fadeEffects`, misma tubería que al jugar (`CardBase.RunEffectList`,
  `skipBonusLoop`); intérprete = músico fijo de la carta. D5 = A: solo objetivos sin elección (All*, Random*, AudienceTall, Self);
  `GrantBonusLoop` y `AddInspirationPerLoop` no se ofrecen.
- **Presentación (D7 = B):** la carta sube al centro, «¡Se desvanece!» (`ui_card_fading`), aplica sus efectos y se va hacia
  agotadas; la mano se mantiene visible durante el número. `GigManager.WaitForFadePresentation()` (tope 10 s) antes del turno del
  público y del Vibe final. `FxManager.SpawnPunchTextOnLayer`.
- **Exhaust arreglado:** `CardBase.Exhaust()` estaba vacío; `DeckManager.MoveToExhaust` es el único camino (nadie lo veía porque
  ninguna carta usa `exhaustAfterPlay`).
- **Texto (D6 = A):** cara «Si se desvanece: efecto extra»; detalle y hover con el bloque «Si se desvanece:»; `TooltipKind.Fade`
  (cian) y conceptos enlazados (Stress, Vibe) en las líneas de efecto; glosario `ethereal` reescrito; tres plantillas nuevas.
- **Autoría:** Inspector de payload con menús de efectos y comprobaciones (`CardPayloadInspector`, `FadeEffectsAuthoring`,
  `CardEffectSpecDrawer`); Card Editor con bloque «Al desvanecerse» y casilla «Etérea»; JSON `fadeEffects` en importador y LLM;
  exportador esquema v2 (`fadeRules`); taller web v16 con Etérea, «Al desvanecerse» y «ver cartas de prueba».
- **Telemetría:** esquema v5 con `fades`; columna `desvanecidas` en `registro.py`. Gigs 80–85 registrados como ETEREA-1.
- **Cartas de ejemplo:** `Assets/Dev/TestCards/ETEREA-1/` (en ningún catálogo; `GigDevSettings.testCards` vacío).

**Docs:** `SSoT_Card_System` §3.3.1/§3.3.3/§3.3.4 (nuevo), `SSoT_Card_Authoring_Contracts` §5 + §5.8a (nuevo),
`SSoT_Editor_Authoring_Tools` §27 (nuevo), `SSoT_Tooltip_Pipeline` §2.1, `SSoT_Game_Text` (registro), `SSoT_Runtime_Flow`
fase 4, `Herramientas_de_prueba` (telemetría v5), `CURRENT_STATE` §1, `POST-DEMO_Plan_de_Sesiones` (ETEREA-2, maldiciones, la
mano que se atasca, remate etéreo, D8, D9).

**Clasificación:** semántico (regla nueva, contrato JSON), operativo (herramientas, telemetría), ciclo de vida (espera del gig).

**Abierto:** glifo `kw_ethereal` vacío (pedido de arte); Deck Editor JSON sin `fadeEffects`; smoke de la animación en la última
canción sin jugar; ninguna carta del juego es etérea (diseño en el remate etéreo y ETEREA-2).

## 2026-11-30 — BALANCE-1 y BALANCE-1b: el gig se puede ganar; «entras cuando suenas» (D45), regla de la pareja (D46)

**Qué cambió (código + datos; smokes jugados por Claudio: mazo fijo, Ranas y Rayas y Tentáculos enteros).**
- **Números (BALANCE-1):** vida del público (`maxVibe`): Rana Rosa 40 → 25, Rana Azul 30 → 20, Rayas 45 → 30, Kid 40 → 30,
  Influencer 45 → 35, Cool Dude 60 → 45, Big Guy 85 → 60, Reina Gusano 115 → 85. Finishers: Redoble Final 3 → 6, Gran Final
  4 → 8, Ondas Psíquicas 5 → 10. `GigMeterTuning`: `startingSongHype` 10 → 25, `layersMultiplierStep` 1,5 → 1,75.
  Canciones por gig: Ranas y Rayas 3, Tentáculos 4, El jefe y su banda 3, El Megáfono 3.
- **Medición:** trazas `[BAL-1]` por loop, canción y gig (`BalanceTrace.cs`), telemetría esquema v4 (Big Num previsto y
  real, combos y Capas por loop, Finishers), `Tools/telemetria/resumen.py` y `registro.py`; registro acumulado en
  `Docs/telemetria/`.
- **D45 = B, «entras cuando suenas» (BALANCE-1b):** semántica nueva del pago del loop. Antes se puntuaban las pistas que
  había en la mesa al acabar el loop; ahora, las que sonaron en él (`CompositionSession._audibleTracks`, capturadas al
  empezar el loop). Una entrada es una pista o un músico que suena en este loop y no sonaba en el anterior
  (`_prevLoopTrackKeys`). Lo jugado antes de Tocar entra en el loop 1; lo jugado con un loop sonando, en el siguiente.
  Capas ya puede pasar de ×1 con canciones de 2 loops.
- **D46, regla de la pareja:** la pareja cobra si suenan los dos y entró al menos uno; que entre alguien más ya no la quita
  (reverso de la regla de S10 del 26-nov). «¡Toda la banda!» sigue excluyendo a las parejas.
- **Previsión:** con un loop sonando, la carta bajo el ratón no cambia «Y → Z»; debajo se lee «SIGUIENTE LOOP +N» y las manos
  que completaría. «+N» es orientativo (puede desviarse en 1 al cruzar un umbral de SFX); la promesa previsto = real es la
  del loop que suena.
- **Menores:** nombres en el glosario ES de Root Line, Ballad Hold y Jazz Funk; el log de `TrackEntryMarks` dice que son ids.

**Docs:** `SSoT_Scoring_and_Meters.md` §3.5 (regla revisada), `CURRENT_STATE.md`, `DEMO-1211_Plan_de_Sesiones.md` (replan
del 30-nov, D45–D52), `ARRANQUE_ECON-3.md` (línea base de telemetría), `reference/ideas/2026-11-30_estilos_niveles_y_protagonismo.md`.

**Pendiente:** smokes 4 y 5 de BALANCE-1 y el SFX de «Colarse» (a ECON-3); la nota 7 de Claudio (pista ocupada al empezar)
sigue sin reproducir; avisos `LABEL MISS` y notas de batería fuera de rango durante el Gran Final, sin investigar.

---

## 2026-11-28 — S11: ritmo de la canción (D20–D28), interfaz del público y de los músicos (D29–D32), LOOP-COMPASES-1

**Qué cambió (código + datos; validado con smokes jugados por Claudio).**
- **Tempo (D20 = C, D21 = A):** solo las cartas de tempo explícitas cambian el BPM, y como mucho 20 BPM por carta
  (`MidiMusicManager.s11MaxTempoStep`, paso pendiente en `CompositionSession.PartCache.stepFromBpm`, que sobrevive a una
  invalidación posterior sin tempo). Suelo de 100 BPM (`s11MinBpm`). Se quitó el `TempoEffect` escondido de 11 cartas de
  bajo y melodía.
- **Duración (D22 = A, D25 = A, D31 = A):** 2 loops por canción (`GigFlowSettings.loopsPerPart`); Hype por loop ×1,5
  (`GigMeterTuning.songHypeDeltaMultiplier`); robo por loop 2 → 1.
- **Vibe por loop (D23 = A):** reparto del pago final (total igual), `GigManager.s11LoopVibeShare`; apagado en el tutorial.
- **Loops (D24 = A):** los estados con `TickTiming.EndOfLoop` bajan en cada final de loop (`StatusEffectContainer.CountWithTiming`).
- **Medio Tiempo (D28 = A):** `TempoEffect.loopMeasuresScale` (0,5 → 8 compases pasan a 4). Dependía de
  LOOP-COMPASES-1, cerrado en MidiGenPlay `ab9ba59` (el recorte de la parte deja de dejar meta eventos después del
  final); regla en `SSoT_ALWTTT_MidiGenPlay_Boundary.md` §4.3.
- **Público y gigs (D27, D32):** Tentáculos 90 → 60 de Vibe con la Rana Azul delante.
- **Números de Vibe (D26 = A):** dígitos dibujados de Matías + icono de Vibe, tamaño según el golpe, a la altura de la
  cabeza (`SensoryFtPresentation.VibeNumber`, `FxManager.SpawnVibeNumberAt`, `FloatingText.PlayPunch`).
- **Estados y tooltips (D29 = A, D30 = A):** iconos del público ×1,1 con placa oscura, bajo la barra; la columna del
  hover lista los estados (intención → estados → otros) con tope de altura y el resto con Shift
  (`TooltipManager.s11MaxColumnHeight01`). Canvas de personajes a sortingOrder 200.
- **Músicos:** el cuerpo se mide de la malla ajustada del sprite (`CharacterCanvas.S11DrawnLocalBounds`) y de ahí salen
  el colisionador de las cartas, el ancla del tooltip y la barra, que sigue a la cabeza. Causa de fondo: el RectTransform
  de `HealthBar Test` mide ~9 u. de alto.
- **Dev:** menú F12 con tamaño y escala ajustables; se quitó la tecla D del selector de instrumentos.

**Docs.** `planning/active/ARRANQUE_S11_PULIDO.md` (D20–D32), `POST-DEMO_Plan_de_Sesiones.md` (C14 LOOP-TIMERS-1),
`SSoT_ALWTTT_MidiGenPlay_Boundary.md` §4.3; `ARRANQUE_LOOP-COMPASES.md` archivado. **Pendiente para el cierre de S11:**
`CURRENT_STATE.md` y los SSoTs de estados, tooltips, gig y tempo.

---

## 2026-11-28 — Card Bench en el SSoT de herramientas, ventanas que faltaban y volcado MIDI del gig (huecos del mapa de herramientas de prueba)

**Qué cambió (documental; sin cambios de código).** Cierra los huecos 1–6 y 9 de `reference/Herramientas_de_prueba.md` §7,
comprobados contra el código.
- **`systems/SSoT_Editor_Authoring_Tools.md` §3:** filas nuevas para Card Bench (`CardBenchWindow`, `ALWTTT/Card Bench`),
  Voice Style Importer (`VoiceStyleImporterWindow`), Tour Editor (`S11_TourEditorWindow`), Audience Vibe Scaler
  (`AudienceVibeScaler`) y Symbol Metrics Tuner (`SymbolMetricsTuner`, que es una ventana y no un simple menú).
- **§26 nuevo, Card Bench:** qué hace (cadena del gig fuera de Play, columnas A/B, semilla y BPM, ajustes por carta en
  categorías plegables, solo de batería, mazo JSON, reproducción, ▶ with voice, .wav, .mid, paridad con el volcado del gig),
  sus límites (solo parte A y primer loop, sin mezcla en vivo, F5 «Compases por loop» no se aplica fuera de Play) y que la UI
  es solo en inglés (Claudio, 2026-11-28). La batería de pruebas (2026-11-28) solo se menciona.
- **§24–25:** nombres de la UI al inglés actual («📥 Paste recipe», «Render both», «⇄ Toggle A/B», «B uses A's seed»,
  «▶ with voice», menú `ALWTTT/Card Bench`) y lista completa de claves de receta según `PasteRecipe`, con las de WH-1b
  (`push`, `restrike`, `breath`, `pushdens`, `hrfollow`) y `bench seed=`.
- **`systems/SSoT_Dev_Mode.md` §25 nuevo:** el volcado `DevDumpMidi` (`MidiGenPlayConfig.debugDumpMidi`,
  `persistentDataPath/MidiDumps/`, nombre de archivo, qué bytes vuelca) y contra qué compara la paridad del Banco.
- **`CURRENT_STATE.md`:** el Card Bench en la línea de herramientas de autoría.

---

## 2026-11-27 — WH-1a en el Banco de cartas: fila Line Planner, receta `lines=` y material de prueba por script

**Qué cambió (editor, operacional).**
- **Banco de cartas** (`CardBenchWindow`): fila **Line Planner** en las cartas de acordes y clave de receta
  `lines=off|on|top|double|seconds|root|low|card`. `noseconds` se lee como `on`, porque desde las pruebas «sin segundas»
  es el valor por defecto. Activa el planificador de líneas de MidiGenPlay (WH-1a) para ese render,
  sobre una copia del preset de voicing de la carta. A y B se renderizan juntos con recetas distintas.
- **Script de sesión** `Assets/Scripts/Editor/WH1a_LineasTool.cs` (*ALWTTT ▸ Sesiones ▸ WH-1a ▸ Preparar pruebas de líneas*):
  crea 7 progresiones de prueba en `Assets/Dev/TestCards/WH1a/` y marca Adopt Progression Tonality en TEST Chords.
- **Documentado** en `systems/SSoT_Editor_Authoring_Tools.md` §25, que recoge el formato de recetas del Banco por primera vez
  en este repo. La receta de las pruebas en el juego está en `MidiGenPlay/Documentation~/reference/receta-pruebas-de-oido.md`.
- **Comprobado en Unity** (Claudio): el Banco compila, `lines=` y `lines=low` suenan, y la suite de MidiGenPlay está en verde.
- **Resultados de las pruebas:** `MidiGenPlay/Documentation~/research/2026-11-26-wh1a-pruebas/resultados-juego-2026-11-27.md`.
  El modo todavía no está encendido en ninguna carta del juego. Para encenderlo, marca Line Mode en
  `Resources/Data/Settings/MGP_VoiceLeadingConfig`, que es el preset de Core Major, Core Minor y Modal.

---

## 2026-11-26 — S10 ALINEACIÓN-2 + TUTORIAL: la demo se aprende jugando y se juega con cualquier formación (DEMO-1211, orden 10)

**Qué cambió (implemented semantics + operational).**
- **Menú** (D1a = A, D3 = A, D7 = B): «Tutorial» reemplaza a Continuar y lanza `LaunchConfig - Tutorial` (cuarteto fijo, independiente de la
  elección de formación); «Pruebas» abre GigSetup; Opciones con su maqueta corregida por código y pantalla completa. El menú se recablea en
  runtime (`MainMenuController`). Preparación por menú *ALWTTT ▸ S10* (`S10_DemoSetupTool`).
- **Tutorial mínimo** (D1b = A, D11 = A, D12, D15 = A): manos guionizadas (`TutorialScriptedDrawQueue`), habilidades en el turno 2, estados en
  el 3, **Redoble Final** (solo de batería) como Finisher; la canción 2 enseña Capas con «una composición por loop» y el velo rojo; la 3 es libre
  con combos. Contornos dorados (pistas, Cohesión, Tocar en cada turno), enlaces de carta con tooltip, nombres de músico en verde con su ícono
  (D18 = A, sprite asset `musicos`). Reintentar borra los diálogos vistos. Textos ✦ IA por revisar (ficha en «Textos pendientes»).
- **Alineaciones** (D2 = A): Dúo, Trío y Cuarteto juegan el gig 1 sin diálogos de músicos ausentes; log `[S10] Mazo por músico`.
- **Mapa** (D5 = A): el gig 1 es un nodo «?» (Ranas y Rayas / Tentáculos, pesos editables) resuelto con la semilla de la partida
  (`LinearMapController.EnsureRunSeed`; semilla fija opcional en `GigDevSettings`, avisada al hacer build).
- **Cohesión** (D6 = A): máximo e inicial 3. **Perder un gig de la demo resta 2** (`cohesionPenaltyOnLoss` 0 → 2 en los cuatro gigs y en
  `Elenco_S7.json`).
- **Pausa con Espacio** (D9): música, loops y tiempo congelados con la mano inspeccionable. SFX de pausa y de reanudar (scratch y su reversa)
  por una fuente propia con volumen, paso bajo, velocidad y precarga (`PauseMenuController`).
- **Combos** (playtest): una pareja cuenta si suenan los dos, entró al menos uno y nadie más; «¡Toda la banda!» (los cuatro a la vez por
  primera vez) anula las parejas. Filas del combo en su propio texto bajo el Big Num. Filas de pista con contorno celeste (entra) y naranja
  (hace combo) (`TrackEntryMarks`). → `SSoT_Scoring_and_Meters §3.5`.
- **Cascada del Alto**: el bloqueo se comprueba en vivo al cobrar el final de canción, de delante hacia atrás; si el Alto cae, el de detrás cobra
  su Vibe, y la previsión lo muestra igual. → `SSoT_Audience_and_Reactions §5.3`.
- **Levántate** (D16 = A) cautiva al primer Alto (`ActionTargetType.AudienceTall`); recuadro «Al jugarla» en el tooltip de las composiciones
  con efecto. → `SSoT_Card_System §10.4.2`.
- **Balance**: Rana Azul 40 → 30 de vida. Filtro de logs por categoría (`LogFilter`, `LogFilterSettingsSO`).
- **Aplazado**: gigs desde JSON (D4 = B) y zoom dramático (D8 = A) → S11; identidad del solo de Sibi (D10 = B) → sesión de música;
  identidad de cartas (D17) → POST-DEMO C10; combos de tres y mejorables → C2; Dúo y exceso de cartas → C11.
- **Deuda**: `Elenco_S7.json` desfasado del asset (Rana Azul 18 vs 30): reimportarlo pisa la vida. El log de Reintentar sale dos veces.

**Smokes**: 1 (tutorial y cascada), 2 (Dúo, nodo «?», vuelta al mapa) y 3 (Opciones y Cohesión 3 → 1) PASS, jugados por Claudio.

---

## 2026-11-23 — MUSICA-1c: bajos afinados de oído, Jazz Funk y Ziggy con voces y melodías que se recuerdan

**Clase:** semántico · operativo. Código de juego y de editor, assets de cartas y voces; cambios de MidiGenPlay pedidos por Claudio en la misma sesión (su changelog: MGP-BASS-JAZZ-1, J10, MGP-MEL-FORM-1, CHORDFIT-1, HOLD-1, BLUES-1, RISE-1, RESOLVE-1, RIFF-1). Suite de MidiGenPlay en verde.

- **Bajo (D1–D7, menús *MUSICA-1c ▸ …* de `DemoBassTweaks1c.cs`):** bajos ×1,2 y slap más fuerte (`MixGainProfile`); Slap Bass 2; Ballad Root 1c (raíz un compás, raíz–quinta en blancas el siguiente) y Ballad Hold con adornos; Walking que gira 1c, Jazz Walk y Jazz Walk doble en la paleta Walking; Jazz Funk Slap en Slap Groove (avanzado); Walking Bass con contrabajo (Acoustic Bass). **D7 = C:** carta nueva **Jazz Funk** (`conito_jazz_funk`, recompensa, Fingered Bass, `BassPalette_JazzFunk`). Tempo (D4 = A): Root Line sin tempo, Ballad Hold Very Slow, Push It ×1,25.
- **Ziggy (D9–D16, `DemoShowtimeMotif1c.cs`, `DemoZiggy1c.cs`):** Showtime en AA′ con figura al azar y final culminante (D9); paleta de voz en cada carta y todos los estilos cubiertos (D10); cartas nuevas de recompensa **Blues** (AAB, swing, notas blue), **Balada** (AA′, lenta, sostenidos) y **Grito** (AA′, figura Riff «chug») (D12, D13, D16); la melodía lee el acorde real y destaca la nota del préstamo (D14); sostenidos y subidas ligadas que la voz canta en una sílaba (D15); tesitura por estilo, finales de frase en nota del acorde, el último en la tónica, Rise Up sube una octava y acaba en su nota más alta. Robot fuera de las cartas; Borracho reservado para un estado.
- **Voz:** `SSoT_Singer_Voice` §5.3 (tesitura, pesos de octava, ligaduras CC68).
- **Banco de cartas:** clave `seed=` en las recetas; «▶ con voz» ya no reintroduce el canal del metrónomo (la voz cantaba un Re/Re♯ que era el metrónomo).
- **D11 = B:** sin paleta de melodía antes de la demo; prioritaria después (POST-DEMO B11).
- Escuchas 1–4 y smoke 5 en el juego (Default Mode, Wormus Major, Root Line, Rise Up) PASS (Claudio). Ideas: `reference/ideas/2026-11-22_musica-1c_ideas_de_claudio.md`, `2026-11-23_ziggy_cartas_vs_motor.md`.

## 2026-11-22 — MUSICA-1b: acordes que giran en el fill, bajo que gira y cuatro cartas de bajo con paleta

**Clase:** semántico · operativo. Código de editor y de juego, assets de cartas; cambios de MidiGenPlay pedidos por Claudio en la misma sesión (su changelog: ARTIC-SCHED-2/3/4, BASS-PHRASE-SLAP-1, BASS-DEGREES-1/2, BASS-PALETTE-1).

- **Wormus Major** (`Backing Card Config - Core Major`): Random con HoldThenTurn N = 4; Default Mode con fill cada 4 compases. D-SCHED-1 = B (Random alcanzable), D-SCHED-BASS = B, D-SCHED-WALK = B.
- **Bajo de Conito, D-BASS-FAMILIES:** Root Line (nueva, `conito_root_line`, inicial ×2), Slap Groove (inicial ×1), Walking Bass y Ballad Hold (recompensa). Cada carta apunta a una paleta (`BassPalette_Root/Slap/Walking/Ballad`) con variantes por nivel; D-BASS-PALETTE = A (en el paquete), D-BASS-DRAW: todos los niveles = una por canción. Slap Bass y Super Slap salen de las recompensas (viven en la paleta Slap); Root Pump, Root Five y Root & Fills salen del catálogo (viven en la paleta Root). Menús `DemoBassCardsCreator` (idempotentes).
- **`SongConfigBuilder.ListenSegment`:** una carta con paleta escucha a la batería si alguna variante lo hace (`ListensToDrums()`); sin paleta, la regla de antes, mismos hashes.
- **Banco de cartas:** fila de horario (acordes y bajo), claves `sched` `phrase` `every` `pstyle` `ptech` `psnare` `pdead` `pseed` `variant`; lectura «horario» y «variante»; una línea que empieza con `clave=valor` continúa la anterior.
- A/B de oído PASS (Claudio). Pendiente en `ARRANQUE_MUSICA-1c.md`.

## 2026-11-20 — MUSICA-1 (parcial): el gran final lo canta la voz; solo con instrumento por carta; F5 compases; vida del público ×1,5

**Clase:** semántico · operativo. Código, assets de cartas, de público y de flujo.

- **D-GF = A.** `CardDefinition.finisherSoloReplacesMelody` (opt-in): en el render del loop final se quita la Melody
  del solista y el solo la ocupa; la voz canta la Melody del cantante, así que Zig canta su solo. Gran Final encendido.
  Smoke 1 PASS (Claudio, de oído).
- **D-INST.** `CardDefinition.finisherSoloInstrument` (opt-in; vacío = perfil). Psychic Waves → Saw Wave.
- **Volúmenes del loop final** (`GigFlowSettings`): `extraSoloistVolume01` 0,8 → 1; `bonusSoloDuck01` 0,75 → 0,55.
- **D-SOLO = A, revertida el mismo día:** que el solista dejara sus otras pistas quitaba la carta de acordes de Sibi, que
  elige la progresión de la canción. Claudio quiere los acordes. Sin código residual.
- **F5 ▸ Compases por loop** (`DevTuning.Keys.LoopMeasures`, `SongConfigBuilder`). `SSoT_Dev_Mode` §24.
- **Menú de balance** `AudienceVibeScaler`, aplicado ×1,5 a los 10 miembros del público.
- **Datos:** `1b - Linear Map` vuelve al mapa tras el gig; reroll 0,25 en Core Major/Minor.
- **Pasa a MUSICA-1b:** D2 (encender carta a carta), fila del Banco y A/B de `articulationSchedule` (MidiGenPlay
  `654fcf4`), D4 (pasada por el mazo de la demo), smokes 2–3. Idea apuntada: el 2.º solista armoniza al primero (rol
  Harmony), POST-DEMO B con DUET-1.

## 2026-11-19 — COMBOS-1: combos de banda con nombre en la previsión del Big Num (DEMO-1211, orden 7)

**Clase:** semántico · operativo. Con cambio de código y de tuning (asset de meters); sin cambio de cartas.

- Decisiones: D1 = una mano por loop según quién **entra** (toda la banda a la vez = solo «¡TODA LA BANDA!» +3; si
  no, parejas SECCIÓN RÍTMICA y A MEDIA LUZ, +2 cada una); D2 = Capas ×1,5^(cadena−1) por loops con entrada nueva,
  toda la canción, solo con delta > 0, «GRAN CIERRE» en el loop final; D3 = línea del combo bajo el Big Num, contornos
  naranja, absorción del «+N ×M» y tabla con la C; D4 = valor fijo en Big Num; **D5 = sin coste ★1** (se prueba con F5;
  fuera por ahora, Claudio 2026-11-19); D6 = combos por relación después de la demo; D7 = sesión completa; D9 = A
  (canción hasta el Finisher) y B (F5 sin límite de loops), los dos en POST-DEMO.
- Pedidos de Claudio durante la sesión: **la previsión y los combos valen antes de Play** (el turno antes de Tocar es
  el loop 1) y **mano inicial separada del robo por turno** (`robo.inicial`, 4; `robo.turno` sigue en 2).
- Código: `GigManager` (`ComputeLoopHypeDelta` con manos y Capas, `ApplyCardPreview` antes de Play, contornos,
  `AnnounceCombosAtPayout` con absorción, `RefreshComboTable`, tecla C, `_openingHandDealt`); `CompositionSession`
  (`IsBuildingBeforePlay`, `PreviewPartIndex`, contextos del loop 1); `GigCanvas` (línea del combo, absorción, tabla
  con Canvas propio por encima de la barra de la canción); `SpriteOutlineController` (canal de combo);
  `MeterTuningSO` (*Combos de banda*); `GameplayData.initialHandCount`; `DevTuning`/`DevTuningTab` (3 claves).
- Verificación: compila fuera de Unity y en Unity; smokes A (mano inicial y combo antes de Play), B (Capas y Gran
  cierre) y C (toda la banda sin parejas, tabla) PASS (Claudio); `[LEGIB-1a] CHECK` en OK en todos los loops.
- Docs: `SSoT_Scoring_and_Meters` §3.5 (nuevo); `SSoT_Runtime_CompositionSession_Integration` §14.1 (nuevo);
  `SSoT_Dev_Mode` §23 (tres filas); `CURRENT_STATE`; plan DEMO-1211 (7 ✅); `ARRANQUE_COMBOS-1.md` archivado;
  `ARRANQUE_MUSICA-1.md` nuevo; idea `2026-11-19_cancion_hasta_el_finisher.md`; wrapped de combos en
  `reference/combos-wrapped/`.
- Abierto: el log `PREVIEW combo` se repite en cada hover (ruido, no error); la idea de la canción hasta el Finisher.

## 2026-11-17 — DEV-TUNING-1: el menú de ajustes en el juego (F5) y saltar canción (DEMO-1211, orden 6)

**Clase:** semántico (dev) · operativo. Con cambio de código; sin cambio de datos.

- Decisiones: D1 = A (pestaña «Ajustes» del Dev Mode con F5), D2 = A (toda la lista; el bocadillo de «mano llena» de StS a POST-DEMO), D3 = A (contador «N/M» siempre visible, naranja con la mano llena), D4 = C (saltar canción con botón y F6), D5 = B (separar la build de testers en S12), D6 = A (JSON en `persistentDataPath` con solo lo cambiado).
- Código: `DevTuning` (nuevo, siempre compilado: capa de valores sobre los assets, carga/guardado/borrado del JSON); `DevTuningTab` (nuevo: registro de una línea por ajuste); `DevModeController` (pestaña 6, F5, `ShowTab`, `SetInfiniteTurns`, carga al arrancar); `DeckManager.MaxHandSize` (las 6 lecturas del tope pasan por ahí); `GigManager` (`GetEffectivePlayMaxima`, re-siembra de máximos en cada reset, «una en total» en `TryConsumePlay`, ★ inicial, robo al turno/Play/loop, fracción del colapso, avance rápido F6, `Meters`); `BandCharacterStats.ExhaustTurnPlayBudget`; `DevRunTelemetryLogger` v3 (`factory`, `tuning`); `GigCanvas` (contador de la mano con borde); `DevCardCatalogueTab` (tope efectivo).
- Prefab: `GigCanvas.prefab` con `HandCountText` (Claudio).
- Verificación: compila fuera de Unity con y sin `ALWTTT_DEV`, y en Unity; smokes 1–3 PASS (Claudio).
- Referencias: Balatro «8/8», Monster Train «End Turn (F)», «Ringing» de Slay the Spire 2 (una carta este turno).
- Docs: `SSoT_Dev_Mode` §23 (nuevo); `SSoT_Gig_Combat_Core` §14.4; `SSoT_Runtime_Flow` §4.2; `CURRENT_STATE`; plan DEMO-1211 (6 ✅, D-GF); idea `2026-11-12_menu_de_ajustes_dev.md` hecha; `ARRANQUE_DEV-TUNING-1.md` archivado; `ARRANQUE_COMBOS-1.md` nuevo. Página para testers en `reference/tester-wrapped/` (https://claude.ai/artifact/VCSqZeSsWnZvCFUHgUoxgv).
- Abierto: **D-GF**: Gran Final (Zig) toca su solo con soundfont sobre la voz (`finisherSoloStrategy = 1`, sin instrumento propio); recomendación A (la voz canta el solo) dentro de MUSICA-1. El contador queda bajo el abanico: moverlo junto al mazo.

## 2026-11-17 — CARTAS-ARTE-1: la cara nueva de las cartas (DEMO-1211, orden 5)

**Clase:** semántico (presentación) · operativo. Con cambio de código, prefabs, datos de cartas y arte.

- Decisiones: D1 = propuesta de Matías (coste ✦ arriba a la izquierda, lo que da como «+N» grande); D2 = B (Voltaje sin cobrar ni marcador hasta después de la demo); D3 = B (marcos y ✦; ilustraciones donde existan); D4 = B (números dibujados en S11); D5 = A + C (capas a Matías; provisional mientras tanto, resuelto con los marcos del Miro); D6 bis = A (rótulo de pista arriba); D7 = A (nombre de Habilidad y Finisher en su caja); D8 = A + pedido C (arte libre: nombre abajo sobre la caja «COMPOSICIÓN», franja con los modificadores que leen los gustos; efectos a las fichas); D9 = A (degradado y candado de Matías, enderezados).
- Código: `CardBase` (`ApplyFaceLayout`, tres caras, rótulo por rol, `TasteModifierRow`, ancla de fichas con la cámara del lienzo, hover en toda la carta, ficha de modificador con el valor de la carta, sin ficha de Instrumento, icono del músico apagado, Finisher con marco propio en `ApplyTypeBackground`); `CartasArte1FaceBuilder` (menús *ALWTTT ▸ CARTAS-ARTE-1 ▸ 1/2*: monta `CardCanvas`, cablea `Card3D` y `CardUI` —arregla los textos de coste y ★ cruzados en `CardUI`—, devuelve overrides, pasa el arte a sprite único, pone las 19 ilustraciones).
- Arte: `Assets/Art/Cards/` (marcos, rótulos, símbolos, ilustraciones por instrumento, composiciones de batería con fondo, bloqueo y candado). Hallazgo: el proyecto importa PNG como *Multiple* recortado por islas de alfa (un rótulo quedaba en su primera letra).
- Verificación: compila fuera de Unity y en Unity; smokes 1 (la mano con las tres caras), 2 (F12 ▸ Inspiración cambia «+N» y ✦ en la mano) y 3 (rojo de bloqueo, fichas; el detalle de clic derecho abre, con diseño viejo) jugados por Claudio.
- Docs: `SSoT_Card_System` §2.3 y §10.4.1; `CURRENT_STATE`; plan DEMO-1211; `Pedidos_Arte_Matias.md` (#18–#21).
- Pendiente: marco cian del Finisher, marco de composición sin la palabra (pedido C), ilustraciones de Habilidad y Finisher; coste de dos cifras roza la placa del nombre del Finisher; vista de clic derecho y Voltaje → CARTAS-ARTE-2 (POST-DEMO).

## 2026-11-16 — WALKBASS: el Walking Bass que se calla; registro de los bajos

**Clase:** semántico · operativo. Con cambio de código (ALWTTT) y de datos (MidiGenPlay).

- Causa (Player.log de la build IL2CPP): la melodía de Zig pasó de ch1 a ch0 al cambiar de canción (con cola de canción) y el Walking Bass cayó en ch1. `SingerVoiceDirector` silenciaba el canal nuevo sin devolver el viejo; `_lastKnownVol01[1] = 0` se reaplicaba en cada loop. Las primeras notas sonaban entre el reset del canal y la reaplicación.
- Arreglo: `HandleSongStarted` restaura el canal silenciado antes, si cambia (`[WALKBASS] Singer moved …`). `SSoT_Singer_Voice` §3 inv. 4.
- Registro: el walking bajaba hasta MIDI 22. `lowestNote = 28` en Acoustic, Fingered, Fretless, Picked y Slap Bass 1/2 de MidiGenPlay (perilla existente, `LiftToPlayable`; sintes a 0). Cambia el resultado de las semillas fijadas con esos bajos.
- COMP-LOG-1: velocity (mín–máx, media) y «⚠ n notas bajo Mi1 (28)» en la línea del stem. `SSoT_Dev_Mode` §22, con el smoke.
- Verificación: compila fuera de Unity; smokes 0–3 jugados por Claudio en build IL2CPP (bajo entero, CC7 100, melodía de Zig sigue silenciada); registro arreglado y oído por Claudio.
- Pendiente: el solo de Sibi (Psychic Waves) con `bonusSoloDuck01` 0,55 en vez de 0,75, de oído.

## 2026-11-16 — VOZ-3: los estilos de voz del taller al juego; IL2CPP; COMP-LOG-1

**Clase:** semántico · operativo · ciclo de vida. Con cambio de código, datos, ajustes del proyecto y herramienta web.

- Decisiones: D1 = A (TV1 con los nombres del taller), D2 = C (estilo nuevo por defecto, sobrescribir con «usado por»), D3 = B (gain calculado en el taller), D4 = B (voz offline + MIDI de Maestro), D5 = C (paletas con Matías después de oír), D6 = A (umbral de CPU), D7 = B (medir Zig V8), D8 = A (probar IL2CPP), D9 = A (v8 en la demo con IL2CPP; media < 10 %, picos < 20 %), D10 = A (COMP-LOG-1 en esta sesión).
- Taller de melodías: `MC.gainDeVoz`, `MC.estiloTV1`, botón «Copiar TV1»; copia de la web subida (web `412f576`). El artefacto sigue con la versión anterior.
- Código: `VoiceStyleCode.cs` (V8, puro), `VoiceStyleImporterWindow.cs`, `VoiceStylesMenu.TryModeBase`; `SingerVoice.PrepareV8` / `RenderV8Offline` (refactor de `ArmV8`, sin cambio de comportamiento) y medición `-vozcpu`; `CardBenchWindow` con «Voz», «▶ con voz» y «.wav»; `SingerVoiceDirector` `[SYNC]` con el tiempo de fotograma; `SongCompositionUI.ShowRenderOnlyTracks` + `CompositionSession` (fila «Solo · <Finisher>»); `ECON2_InspirationSetupTool` (paleta del leading hipnótico); `Diagnostics/CompositionTrace.cs` (COMP-LOG-1).
- Datos y ajustes: `MelodicLeading-Hipnosis` con `PhrasePalette_SingingField`; `ProjectSettings` con IL2CPP para Standalone; `VoiceProfile_Grunido` + `Banco_Grunido` (estilo de prueba importado).
- Verificación: paridad del importado 13/13 (≤ −114 dB, `resultados-tv1.json`); compilación fuera de Unity y en Unity; smokes 1–7 de VOZ-3, solo de Sibi y fila de Overload jugados por Claudio; CPU en build Mono e IL2CPP. COMP-LOG-1: compila, sin smoke.
- Docs: `SSoT_Singer_Voice` (cabecera, §5.2 nueva, §6, §8); `SSoT_Editor_Authoring_Tools` §24; `SSoT_Dev_Mode` §21 y §22; `SSoT_Gig_Combat_Core` (ECON-2); `CURRENT_STATE`; plan DEMO-1211 y POST-DEMO; `ARRANQUE_VOZ-3.md` archivado; idea `reference/ideas/2026-11-16_catalogo_modos_de_voz.md`.

## 2026-11-16 — VOZ-2: el cantante v8 y las sílabas (estilos de voz)

**Clase:** semántico · operativo · ciclo de vida. Con cambio de código, datos y prefab.

- Decisiones: D1 = B y D8 = B (fin de frase del stem, regla F con `phraseGridBars = 2`), D2 = A (léxico del banco, verso de la canción y la parte, ruido de la canción), D3 = A (bloques de 256 dentro del renderer), D4 = A (sin C-lite en v8), D5 = A (gain por perfil igualando el RMS de la Zig v7), D6 = B (paleta `VoiceStylePaletteSO` en la carta de melodía), D7 = A (la paleta entra en VOZ-2), D9 = A (Zig_V8 por defecto en el prefab; ninguna carta con paleta).
- Código: `Assets/Scripts/Music/Voice/V8/` (`VoiceRenderer`, `VoiceV8Params`, `VoiceV8Syllables`); `SyllableBankSO`, `VoiceStylePaletteSO`; `VoiceProfileSO.syllableBank` y `ToV8Params`; `TrackActionDescriptor.voicePalette`; `SingerLoopContext.songSeed` y `voicePaletteByMusician` (`CompositionSession.CollectVoicePalettes`); el Director elige el perfil de la paleta; `SingerVoice` arma V8 o V7 según `engine`, perillas en vivo; menú *ALWTTT ▸ Voz ▸ Crear estilos del taller (VOZ-2)*. `motor-canto.js`: `asignarZigues` con semilla de verso opcional (el taller suena igual).
- Datos: 10 perfiles V8, bancos `Zigues_*` y `Silabas_*`, dos paletas; `Zig_SingerVoice.prefab` con `VoiceProfile_Zig_V8`.
- Verificación: paridad de 13 casos (`reference/taller-melodia/paridad/cantante/`); compilación comprobada fuera de Unity y en Unity (Claudio); smokes 0–8 jugados por Claudio (V7 igual que antes, V8 con sílabas, perillas en vivo, paleta, misma semilla = misma voz, CPU en el editor 13,2 % / pico 22,5 % con Death metal).
- Docs: `SSoT_Singer_Voice` (cabecera, §3.1, §4, §5, §5.1 nueva, §6, §8); `CURRENT_STATE`; `ARRANQUE_VOZ-2.md` archivado en `planning/archive/`; `ARRANQUE_VOZ-3.md` nuevo; tandas de `ARRANQUE_estilos_de_voz.md`.

## 2026-11-14 — ECON-2: la Inspiración como el Heroísmo de Midnight Suns (DEMO-1211)

**Clase:** semántico · operativo · ciclo de vida. Con cambio de código y de datos.

- Decisiones: D1 = ★ según la carta (1 en este primer mazo), D2 = el Finisher es de **composición** y añade un loop final con solo, D3 = uno por músico, D4 = la ★ se guarda entre canciones, D5 = la ★ se da **una vez al jugar** + pop de color en el contador, D6 = sin robo garantizado, D7 = solista = el músico de la carta, D8 = un loop extra por canción en el que tocan **todos** los Finisher. Ajustes tras los smokes: sin ★ por loop, Voltaje sin cobrar hasta la cara nueva, «break» de batería para C2, «Mantén la Calma» → **«Te Cubro»**.
- Código: `InspirationRules` (asset + PlayerPrefs) y su bloque en `GigFlowSettingsSO`; `CardDefinition.isFinisher` + solo (`finisherSoloStrategy`, `finisherSoloLeading`); `CompositionSession` (★ una vez, `CanAcceptFinisher`, cola de Finisher, varios solistas, foco de las pistas sin solo); `GigManager` (`UnplayableReason.FinisherTiming`, efectos al empezar el loop final, `ApplyInspirationRulesToRun`, regla de Voltaje); `CardBase.RunEffects` estático; `MidiMusicManager.SetSoloDuck` con varios canales; `SongCompositionUI.PopInspirationGain`; pestaña `DevInspirationRulesTab`; descripción y textos ES/EN; valores por defecto en el asistente, el JSON de cartas y el de mazos.
- Datos: `complexityMultiplier = 0` (`GigMeterTuning`); reglas en `GigFlowSettings` (máximo 10, ★ por loop 0); ★1 en 19 composiciones; Overload y Psychic Waves → Finisher de composición (★3, Overload sin Voltaje); Gran Final (Zig) y Redoble Final (C2) nuevas; `MelodicLeading-Hipnosis`. Herramienta: ALWTTT ▸ ECON-2 ▸ Preparar datos.
- Docs: `SSoT_Card_System` §2.3 y §9.2, `SSoT_Scoring_and_Meters` §3.2, `SSoT_Gig_Combat_Core` §5.1, `SSoT_Dev_Mode` §21, `CURRENT_STATE`, plan DEMO-1211 (4 ✅, 5b nueva); `ARRANQUE_ECON-2.md` archivado; `ARRANQUE_CARTAS-ARTE-1.md` nuevo.
- Smokes 1–3 jugados por Claudio y comprobación de los ajustes (5/5): ★ al jugar con previsto = real, tres Finisher a la vez con solos y onda, regresión y reglas desde F12.

## 2026-11-14 — VOZ-1: el fork de Pink Trombone aprende X1–X3 (estilos de voz)

**Clase:** semántico · operativo. Con cambio de código; sin cambio audible.

- Decisiones D-VOZ-1..7 (Claudio): el juego cubre lo que hace el cantante v2 del Taller de melodías (port a C# como cantante v8, con paridad); `VoiceProfileSO` v2 en el mismo asset; orden X1 → X2 → X3; `SyllableBankSO` aparte; importador TV1/TM1 en ALWTTT; `VoiceRenderer` puro para el gig y el editor; el v8 entra en la demo con opt-out a v7 (Matías ya aprobó la voz nueva). Detalle en `planning/active/ARRANQUE_estilos_de_voz.md`.
- Código: POC-FORK 8 (`TurbulencePoint`: el setter de `Position` lanzaba siempre; `double` como en JS), 9 (X3 en `Glottis`, `Mulberry32` vendorizado), 10 (X2: longitud del tracto por instancia en `Tract`/`TractShaper`), 11 (X1: `SetConstrictions`, `VelumOverride`, `TractTime`). `VoiceProfileSO`: `vibratoDepth` 0–3 y campos v2 con `engine = V7_CLite`. `SingerVoice`: rango del vibrato.
- Verificación: con todo neutro, idéntico byte a byte a la build anterior; paridad JS = C# en 9 casos, −154,8 a −158,6 dB (`reference/taller-melodia/paridad/`). Compila en Unity y Zig suena igual (Claudio).
- Docs: `SSoT_Singer_Voice` §3.6, §5 y §8; `CURRENT_STATE`; `FORK_NOTES.md`; README del taller; arranque con hallazgos, decisiones y referencias; wrapped «La garganta de Zig» (`reference/pink-trombone-wrapped/`, https://claude.ai/artifact/2531U873oDKsJNZ2fTyep7).

## 2026-11-14 — FEEDBACK-2: el feedback desde la pausa, por formulario de Google (DEMO-1211)

**Clase:** semántico · operativo · ciclo de vida. Con cambio de código y prefab.

- Decisiones: D1=B (con el texto viajan versión, sistema, escena, banda y gig; nada más), D2=A (solo desde la pausa), D3=B (si falla: error, el texto se queda y «Copiar» con el respaldo de S9c), D4=B (el panel lo construye un menú de editor), D5=A (textos ES/EN).
- Código: `FeedbackForm` (enlace prellenado → `/formResponse` + `entry.N` por letra), `FeedbackPanelController`, `TextEntryGate`; `PauseMenuController` (abre el panel, `BuildMailFallback`), `UIManager.HandleEscapeKey` (capa del panel), guardas de escritura en `MidiGenPlayPanelController` (M) y `GigManager` (D). Editor: `FeedbackPanelBuilder` (crear panel, comprobar formulario). Prefab: `FeedbackPanel` en `UIManager.prefab`, `FeedbackButton` encendido.
- Sin secretos en la build: el id del formulario y los `entry.N` son públicos. Se evitó el SMTP con contraseña de Bird Boxing.
- Docs: `SSoT_Runtime_Flow` «Pause state», `SSoT_Editor_Authoring_Tools` §23.8, `CURRENT_STATE`, plan DEMO-1211 (3b ✅); `ARRANQUE_FEEDBACK-2.md` archivado.
- Smokes 1–3 jugados por Claudio (enviar, respuesta en la hoja; fallo con el texto conservado; Esc y teclas al escribir). Segunda pasada visual del panel aprobada.

## 2026-11-14 — S9c: DEMO-FIX-1, arreglos de la demo (DEMO-1211)

**Clase:** semántico · operativo · ciclo de vida. Con cambio de código y datos.

- Decisiones: D1=B (Calm Down, carta nueva de Sibi), D2=B (`mailto:` + carpeta de telemetría), D3=C (conceptos solos 2 veces, luego Shift), D4=A (Company Name «ALWTTT Team», sin migrar datos), D5=B (nodo aleatorio a S10), D6=A+C (feedback desde el juego por formulario de Google en FEEDBACK-2; copiar al portapapeles como respaldo).
- Zig con dicción (`expressivityEnabled = 1`); preset «Back (oh)» → «Back~a».
- Calm Down (`crd_sibi_calm_down`, ModifyStress −4 a un músico) sustituye a Read the Room en el mazo de Sibi; Doble Armonía fuera del mazo de Zig. `ModifyStressSpec` a un músico o al público pide objetivo (`CardDefinition`, `HandController`). Datos con `S9c_DemoFixDataTool`.
- Fichas de conceptos bajo demanda en `TooltipManager` (+ plantilla `ui_tip_concepts_hint` ES/EN).
- Pausa: «Abrir carpeta de telemetría» (funciona). «Enviar feedback» por `mailto:` + portapapeles **no funciona** en el PC de Claudio (abre el navegador en su inicio): botón **desactivado** en `UIManager.prefab`; lo sustituye FEEDBACK-2.
- Formaciones de 2/3/4 ajustadas en los dos `Band Stage Layout`; cuatro `BroodClock` en la Reina. Company Name «ALWTTT Team».
- Aviso al hacer build con ajustes de prueba encendidos (`DevSettingsBuildGuard`).
- Docs: `SSoT_Card_System` §8.2, `SSoT_Tooltip_Pipeline` §2.3 y §9, `SSoT_Singer_Voice` §6, `SSoT_Dev_Mode` §20.4, `SSoT_Editor_Authoring_Tools` §23.7, `CURRENT_STATE`, plan DEMO-1211 (S9c ✅, fila 3b FEEDBACK-2, nodo aleatorio en S10), POST-DEMO A4 (posiciones de la banda), minuta del 12-nov (D9 cerrada), nota de DEV-TUNING-1 (saltar la canción).
- Smokes 1–3 jugados por Claudio (feedback por correo: falla, apagado).

## 2026-11-13 — S9b: AUDIO-LOOP-1, nada se corta entre loops (DEMO-1211)

**Clase:** semántico · operativo. Con cambio de código (ALWTTT y un parche local a Maestro).

- Causa comprobada: `PlayBytes` hacía `player.Stop()` (`MPTK_Stop(true)`) y Maestro limpiaba al arrancar cada MIDI (`ThreadClearAllSound(true)` → `ClearAllVoices`), cortando colas de platos y releases.
- Decisiones: D1=A (B1: no apagar al encadenar, con parche mínimo a Maestro), D2=A (solo si el loop anterior terminó solo), D3=A (release de seguridad a los 3 s, por sesión de Maestro), D4=B (crash de entrada a la cola de MidiGenPlay, fila 1b), D5 (bundle de prueba: ya revertido).
- Código: `IMidiTransportChain` (nuevo), `MidiToolkitAdapter` (`PlayChained`, `chainWithoutCut`, `chainTailReleaseSeconds`, `logChaining`, `gapMs`), `MidiMusicManager.PlayBytes`. Maestro: `MidiFilePlayer.MPTK_ClearSoundOnStart` y dos guardas (`[ALWTTT PATCH AUDIO-LOOP-1]`).
- Docs: `SSoT_Audio` §4.11, §6, inv. 28, §8, §9 (AUDIO-LOOP-2); `ssot_manifest.yaml` (governs); `reference/maestro-parches.md` (nuevo); `CURRENT_STATE`; plan DEMO-1211 (S9b ✅) y POST-DEMO (B7 AUDIO-LOOP-2).
- Smokes 1–3 jugados por Claudio (crash sobre el 1 siguiente; acordes largos con previsto = real; pausa y reanudar).

## 2026-11-12 — S9: REINA-1, la Reina Gusano (DEMO-1211)

**Clase:** semántico · autoridad · operativo. Con cambio de código, datos, escena y arte.

- Decisiones: D0=A (4 canciones), D1=C (huevo: Exaltado +2 y 4 de Vibe), D2 (eclosión: 5 a toda la banda, 7 con Exaltado), D3=A (grito a Sibi, solo texto), D4 (con larvas: como reloj), D5 (Vibe 50, rápido y ≥2 roles), D6 (viñeta provisional, pedido #14), D7=A (Tentáculos igual), D8=A (cría junto a la Reina), D9=B (cartas negativas en sesión propia). Tras jugar: sin pregunta del tutorial, local abierto antes, colocación por local, Reina sin animador, salto de nodos, ancla de las larvas abajo, la mano que baja.
- `SSoT_Audience_and_Reactions` §7.4 (grito a un músico sin objetivo único; el animador se restaura, no se fuerza) y §8 (la Reina, Exaltado +2, la cría, `BlockVibe` muerto). `SSoT_Editor_Authoring_Tools` §23.6 (`requiredSongCount`, colocación por local en Character Lineup, vista previa de la cría). `SSoT_Runtime_Flow` §3.2 (la mano baja) y Phase 0 (local, colocación, pregunta del tutorial, salto de nodos). `CURRENT_STATE` fila y «Siguiente».
- Código: `BroodClock` (nuevo), `AudienceCharacterBase` (`OnAbilityShown`/`OnAbilityFired`, `FindCalledMusician`, logs S9, animador restaurado), `GameText.HasMusicianShout`, `BackgroundContainer` (`AllRoots`, un solo local, `Current`, por encuentro), `BackgroundRoot` (colocación), `GigManager` (`PreOpenBackground`, colocación, pregunta), `GigDevSettingsSO.askTutorialOptIn`, `BandStageLayout.GetSlotScales`, `CharacterLineupWindow` (local del encuentro, escala), `AudienceJson` (`requiredSongCount`), `LinearMapController` (Shift+clic), `HandController` (tuck).
- Datos y arte: `Elenco_S7.json` (Reina, Tentáculos), Reina Gusano (datos, prefab, encuentro, launch config), Colmena en 5 capas, larvas y cartas de Matías. Tutorial-artefacto `reference/tutoriales/S9_reina/`; índice colapsable en los tutoriales S5–S7.
- Smokes 1–4 jugados por Claudio (huevo, huevo; eclosión 7 = real; convencerla antes → WinPanel; sin Sibi y Tentáculos).

## 2026-11-12 — MidiGenPlay MGP-BASS-ACCENT-1: hash duty for a listening bass

- `SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8.4: the pocket cache duty moves from DORMANT to
  IMPLEMENTED and widens to `accentFollow != Off`. `SongConfigBuilder.ListenSegment` folds the
  part's Rhythm hashes into the bass hash (`|rx:`). Package side: MidiGenPlay changelog 2026-11-12.
- New reference page: `Docs/reference/taller-bajo/` (drums + bass with A/B, parity with the C#).

## 2026-11-12 — S8: GRITOS-1, el público grita, posa y Conito baila (DEMO-1211)

**Clase:** semántico · autoridad · operativo. Con cambio de código y datos.

- Decisiones: D1=C (frases en una cuarta lista del glosario por idioma), D2=B (bocadillo al actuar, el golpe espera), D3=A (dos huecos de pose), D4=B (Conito: superposición sobre el Animator). Añadidos tras jugar (S8b): ancla en el borde del sprite, entrada con rebote, límite de cámara, viñeta a pantalla, variantes por músico.
- `SSoT_Audience_and_Reactions` §7.4 nuevo (gritos, viñeta, poses). `SSoT_Game_Text` fila 14 (población «shouts», hueco: sin pestaña en GameTextWindow) y registro de cambios. `SSoT_Editor_Authoring_Tools` §23.5 (JSON, menú S8, Wizard). `SSoT_Card_Authoring_Contracts`: superposición del beat sobre el Animator.
- Código: `ConceptGlossarySO` (`shouts`, `ShoutEntry`, `TryGetShout`), `GameText` (`Shout` y ids), `GigPresentationSO` (Audience Shouts y viñeta), `AudienceCharacterData` (`CharacterId`, `pendingSprite`, `actingSprite`, `shoutSplash`), `AudienceCharacterBase` (poses, bocadillo, viñeta, comprobación grito = golpe), `CharacterAnimator` (`overlayOnAnimator`), `AudienceJson` (campos y menú S8), `AudienceMemberWizard`.
- Datos: `Elenco_S7.json` (frases ES/EN de 12 habilidades, variantes de Robot C2, viñeta de `ab_boo`); glosarios ES/EN (22 entradas + 4 variantes); `Big Guy.asset` (viñeta); `BandCharacter - Conito.prefab` (`overlayOnAnimator`).
- Plan: S8 hecha. Pedidos: nota en #12 (las poses entran por el JSON) y #13 (marco de bocadillo propio).

## 2026-11-12 — S7: ELENCO-1, el público con elenco propio y la banda colocada (DEMO-1211)

**Clase:** semántico · operativo. Con cambio de código, escena y datos.

- `SSoT_Audience_and_Reactions`: §6.1 eje de roles; §7.2 interfaz de cabeza de las variantes (estados sobre la cabeza, intención encima, sin salto al pasar el ratón); §8 el más débil cuenta Calma y Expuesto (D3=A, enmienda D-R5-2), objetivo Jefe (`AudienceLeader`, se apaga si está convencido), coro (`duetKey`); §9 el prefab nombra sus datos.
- `SSoT_Gig_Combat_Core` §13: colocación de la banda (`BandStageLayout`, formaciones 2/3/4, línea automática, legado), cierra el hueco de S6.
- `SSoT_Editor_Authoring_Tools`: fila Character Lineup y §23 (JSON de público, Lineup, «Ajustar UI», colocación de la banda).
- Plan: S7 hecha; S8 suma poses y el beat de Conito; **D-PLAN-6** (bifurcación MAPA-2 en el hueco de S11, sale «escenario por nodo»; enmienda REPLAN-ART D1).
- Código:
  - Nuevos: `Characters/BandStageLayout.cs`; `Characters/Editor/AudienceJson.cs`, `CharacterSizing.cs`, `CharacterLineupWindow.cs`, `BandStageLayoutTools.cs`.
  - `GigManager` (`bandStageLayout`, índice de `BuildBand` y `BuildAudience`), `AudienceCharacterData` (`isLeader`, roles, `duetKey`), `ActionTargetType.AudienceLeader`, `AudienceCharacterBase` (roles, Jefe, coro, `BreakdownDistance`), `StressProjection` (coro por objetivo), `AudienceCharacterCanvas` (roles en el panel, intención sobre los estados), `AudienceMemberWizard` (Export full / Import).
- Datos: personajes Rana Rosa, Rana Azul, Rayas, Tentáculos (nuevos) y Big Guy, Kid, Influencer (cambiados); 3 encuentros, 3 launch configs, roster, glosarios ES/EN (`leader` y las habilidades); 4 prefabs variantes; sprites del público commiteados (D5=A, revierte D3=A de S5 para estos archivos); escenas `3 - Gig Scene` (Band Stage Layout) y `1b - Linear Map` (nodos 1 y 2); escena `Scenes/Tools/Lineup.unity`.
- Hallazgos corregidos en la sesión: las variantes jugaban como Kid (enlace prefab → datos); el texto del croar prometía un coro sin código (programado); iconos de estado bajo los pies tapados por la mano (subidos sobre la cabeza).
- Proceso: tutorial-artefacto (https://claude.ai/artifact/1gCGFncSA8TtK3XG1MxqEo); pedido #12 a Matías (poses de Tentáculos); ideas `reference/ideas/2026-11-12_tooltips_basales.md` y `2026-11-12_bifurcacion_y_editor_de_giras.md`.
- Smokes jugados por Claudio: banda colocada, jefe animado por sus secuaces, Tentáculos, coro (5), más débil, interfaz de cabeza. Sin captura en consola: la línea `… fizzles` tras convencer al jefe (queda para comprobar en S8).

## 2026-11-11 — S6: NAVE-2, el dormitorio es la alineación (DEMO-1211)

**Clase:** semántico · operativo. Con cambio de código, escena y datos.

- `SSoT_Gig_Combat_Core` §13: bloque «Band lineup»: `BandLineupScreen`, presets y combinación libre, `PersistentGameplayData.ChosenBandRoster` / `ChosenLineupId`, el primer nodo lanza con la banda elegida (o la del config), banda fija tras el primer gig, `lineupId` en la telemetría; hueco conocido de la colocación en el escenario.
- Código: `ShipHub/BandLineupScreen.cs` (nuevo), `ShipHubController` (`Room.opensLineup`, `lineupScreen`), `PersistentGameplayData`, `LinearMapController` (roster y `deckLabel` del nodo 0), `DevRunTelemetryLogger` (esquema 1 → 2).
- Arte: `Assets/Art/Ship/Dormitorio_Personajes.png` y `Dormitorio_Personajes_Tapados.png` (del zip de Matías, renombrados).
- Decisiones: D1=B (dúo Robot C2 + Sibi, trío + Conito, cuarteto; más combinación libre, pedida por Claudio para encontrar alineaciones que funcionen), D2=A (se guarda en cada clic; sin elección, la banda del config), D3=A (fija tras el primer gig), D4=A (`lineupId`), D5=A (colocación por número de músicos, en S7).
- Proceso: tutorial-artefacto de S6 (https://claude.ai/artifact/Q1QdFtRifMGMSkuVqoSwXW, fuente en `reference/tutoriales/S6_dormitorio/`); regla nueva en `CLAUDE.md`: `/buscar-referencias --all` al empezar cada sesión de trabajo.
- Pedido #11 a Matías: assets del panel del dormitorio (boceto «cabina» + «cuarto de los pk»).
- Smokes 1–3 jugados por Claudio (dúo, trío con libre y mínimo, cuarteto y bloqueo). Observado: con 3 músicos quedan pegados en el escenario.

## 2026-11-11 — S5: NAVE-1, la nave como hub (DEMO-1211)

**Clase:** semántico · operativo · estructural. Con cambio de código, escena y datos.

- `SSoT_Gig_Combat_Core` §13: cuarto camino de entrada, la nave (`1c - Ship Hub`, `ShipHubController`, `StartOnShipHub`); destino de vuelta `Ship` (D2=A) y botón «Volver a la nave»; «map run» = destino distinto de `GigSetup`; `CohesionPipsView` y su deuda.
- `SSoT_Gig_Encounter` §8.3: la condición «sin Retry» pasa de `== Map` a `!= GigSetup`; «Continuar» va al destino de vuelta (la nave en la demo).
- `SSoT_Runtime_Flow` §2: puntero al flujo entre gigs (Combat_Core §13).
- Build: `1c - Ship Hub` al final (índice 9); `Scene Data.shipInteriorSceneIndex` 2 → 9. Arte nuevo en `Assets/Art/Ship/` (`Nave_Corte`, `Nave_Exterior`, `Sala_Dormitorio`).
- Decisiones: D1=A (salas clicables: cabina, recreación, dormitorio, ensayo, chatarrero), D2=A (el gig vuelve a la nave), D3=A (sprites existentes sin renombrar ni commitear), D4=A (Expuesto se queda; contorno de iconos y F-TIP-7, diferidos).
- Proceso: primer tutorial-artefacto de sesión (estilo Catlike Coding), regla añadida a `CLAUDE.md`.
- Smokes 1–3 jugados por Claudio (menú → nave → sala; cabina → mapa → gig → nave; gig perdido sin Retry → nave) y corazones en el mapa.

## 2026-11-11 — S4b: vistas al pasar el ratón (DEMO-1211, LEGIB-1b)

**Clase:** semántico · operativo. Con cambio de código y de datos.

- `SSoT_Audience_and_Reactions`: §7.1, la regla «sin `<link=>`» queda revertida (D7=A); §7.3 nueva, quién golpea a quién al pasar el ratón (vistas 1 y 2, Tab, sin vistas con carta cogida, aura roja, iconos con disco y aro, «toda la banda» en un icono y caras apiladas, intención sobre la cabeza, frase de golpe).
- `SSoT_Tooltip_Pipeline`: §2.2 nueva, enlaces de concepto en todo panel y fichas añadidas debajo (`TooltipKind.Concept`); F-TIP-7 abierta (el tutorial puede apilar).
- `SSoT_Game_Text` §4: D-T6-1 enmendada (enlaces permitidos en habilidades); 5 plantillas `ui_aud_hit_*`.
- `SSoT_Gig_Combat_Core` §6.3 y `SSoT_Status_Effects` §5.4: el colapso aplica un estado configurable (`MeterTuningSO.breakdownStatusKey`), por defecto Expuesto; D9 abierta (no hay curación de Stress en la demo).
- `SSoT_Card_System` §10.5: D-UI-3 revisada, los indicadores de jugadas siguen ocultos (D2=A).
- Glosarios ES/EN: enlaces en 7 habilidades y 10 descripciones; `ui_mus_breakdown_rule` nombra Expuesto; 5 plantillas nuevas.
- Código:
  - Nuevo: `Characters/IntentLinesView.cs` (líneas, vistas, Tab, aura).
  - `SpriteOutlineController` (tres canales), `CharacterBase.Hovered`, `HandController.IsHoldingCard`, `GigManager.RefreshIntentViews` y estado del colapso.
  - `AudienceCharacterCanvas`: iconos con disco y aro, «toda la banda» y caras apiladas (D10=C), colocación sobre la cabeza, frase de golpe, hover en los iconos de objetivo.
  - `BandCharacterCanvas`, `CharacterCanvas`, `StatusIconBase`, `MusicianBase`: columna única del músico (cuerpo e icono).
  - `TooltipManager`, `ConceptTagRenderer`, `TooltipStyleSO`: enlaces de concepto.
  - `MeterTuningSO`, `MusicianBase`: clave del estado del colapso.
  - `DevCardCatalogueTab`: nombres de carta del glosario.
- Ideas: `reference/ideas/2026-11-11_nervioso.md` (y fila en la cola de sesiones de MidiGenPlay).
- Verificación: compilado con Roslyn fuera de Unity; smokes 4–11 jugados por Claudio en el editor (columna del músico, enlaces, iconos, colapso, intención sobre la cabeza, frase de golpe, «×4», hover en los iconos).

---

## 2026-11-10 — LEGIB-1b: lo que recibes (DEMO-1211 S4)

**Clase:** semántico · operativo. Con cambio de código y de datos.

- `SSoT_Audience_and_Reactions`:
  - §7.1: la regla «sin números» marca F-T6-5 como CERRADA; regla nueva «tampoco el alcance del objetivo» en los cuerpos.
  - Tabla corregida contra los assets: Kid `RandomMusician` 5, Kid-Test `AllMusicians` 5, Influencer `RandomMusician` 10, Big Guy `RandomMusician` 20 (TEXT-6 había leído «toda la banda» en tres).
  - §7.2 nueva: lo que muestra la intención en reposo. Objetivo fijado al mostrarla (D5=A, solo Spotlight lo cambia), vista 3, previsto = real por `StressProjector`, la canción no se proyecta, alcance de S4b.
- Glosarios ES/EN: cuerpos de `ab_scathing_review`, `ab_tantrum` y `ab_total_indifference` reescritos contra los datos (D6=A).
- Código:
  - Nuevo: `Characters/StressProjection.cs` (`StressProjector`, `StressProjection`, `AudienceIntentSummary`).
  - `AudienceCharacterBase`: objetivo fijado (`LockMusicianTarget`), `GetProjectedMusicianTargets` / `GetProjectedAudienceTargets`, floater con el nombre de la habilidad (fuera el de `CardActionType`).
  - `AudienceCharacterCanvas`: número + iconos de objetivo creados en runtime; gustos con `UiCtxMeter` / `UiTonality` (D3=C).
  - `BandCharacterCanvas`, `CharacterCanvas`, `HealthBarController`: barra verde, pérdida prevista en rojo, «final/max».
  - `GigManager`: proyección en `LateUpdate` durante PlayerTurn y SongPerformance.
  - `MusicianCharacterData`: `identityColor` (D9=A), con valores provisionales en los 4 músicos.
- Hallazgos: F-T6-5 CERRADA; F-T6-4 CONTENIDA.
- `CURRENT_STATE.md`: fila LEGIB-1b y bloque «Siguiente (2026-11-10)» (S4b). Plan: S4 ✅ y **S4b insertada**.
- `reference/reuniones/Pedidos_Arte_Matias.md`: #10, confirmar los colores de identidad.
- Verificación: compilado con Roslyn fuera de Unity; smokes 1–3 jugados por Claudio en el editor (proyección = golpe real; Composure y Spotlight la mueven en vivo; iconos de objetivo cambian). Commit de `GigMeterTuning.asset` en `f2c12a0` (D4=A).

---

## 2026-11-06 — Revisión del Miró del equipo

**Clase:** solo referencia · una decisión de contenido. Sin cambio de código.

- Referencia nueva: `reference/reuniones/2026-09-24_legibilidad_desde_miro.md` (minuta reconstruida, sin confirmar), `reference/ideas/2026-11-06_desde_miro.md` (jefe final, motivo de la Reina, Ciudadela, eventos, mecánicas traducidas) y `reference/miro-wrapped/` (https://claude.ai/artifact/Vw4jH9ck7vL4am6QzGTUMh), añadido al índice de artefactos.
- `reference/reuniones/Pedidos_Arte_Matias.md`: #2, #4 y #6 al día con lo que hay en el tablero; #9 nuevo (pantalla de resultado).
- Plan: D-PLAN-5, un grito queda fuera de S8; recogido también en `reference/ideas/2026-10-30_publico_con_rol.md` §5.

---

## 2026-11-06 — LEGIB-1a: ver antes de jugar (DEMO-1211 S3)

**Clase:** semántico · operativo. Con cambio de código.

- `SSoT_Scoring_and_Meters` §3.4 nueva: **suelo de +1 Big Num por pista nueva** (D4=A en unidades de Big Num, D5=A por pista; suelo, no suma; las sustituciones no cuentan) y **bonus de toda la banda** (cualquier tamaño de banda; código 2, asset de la demo 3). Las dos dentro de `ComputeLoopHypeDelta`, la función única del pago y la previsión. La Sobrecarga sigue fuera de la previsión.
- `Design_Vibe_Telegraph` §10.8 nueva: la previsión «Y → Z» del Big Num. Siempre visible mientras suena un loop (D6=A), sin flecha en reposo si no cambia (enmienda de Claudio), Z dorado y mayor al proyectar una carta, también en el último loop. **Revierte** la primera definición de Y («final del loop sin la carta») por «el número de ahora». D1=A (solo cartas de composición), D2=A (escalones, ahora con suelo).
- `SSoT_Runtime_CompositionSession_Integration` §14 nueva: evento `LoopStarted`, pistas anotadas al empezar el loop, `CountTracksNewThisLoop`, `FullBandEnteredThisLoop`, `TryBuildCurrentLoopContext`, `TryBuildCardPreviewLoopContexts` y `SnapshotTracks`.
- Código: `CompositionSession`, `GigManager` (previsión, `ComputeLoopHypeDelta`, logs `[LEGIB-1a] PREVIEW/REPOSO/BONUS/CHECK`), `GigCanvas` (formato «Y → Z» con estilo ajustable), `HandController` (carta bajo el ratón o sostenida y su objetivo), `MeterTuningSO` (sección Loop Bonuses).
- Smokes (Claudio, 2026-11-05/06): rol nuevo, dos cartas en un loop, sustitución, suelo y toda la banda, flecha fija con último loop. Todos los CHECK OK.
- Referencia nueva: `reference/ideas/2026-11-05_combos_de_banda.md` (idea, sin decidir) y `reference/artefactos/indice-artefactos.html` (índice de páginas, https://claude.ai/artifact/LqBXmAVoV4Vs3pzPzqy6ZA).
- Plan: S3 ✅.

---

## 2026-11-03 — GIG-UI-1: la consola del manager (DEMO-1211 S2)

**Clase:** semántico · operativo. Con cambio de código.

- `SSoT_Tooltip_Pipeline`:
  - §2: `ShowTooltip` gana `growDown` y `kind`.
  - §2.1 nueva: `TooltipStyleSO` / `TooltipKind`, los colores de cada tipo de recuadro en un solo asset.
  - §3: colocación «hacia abajo».
  - §5, censo: la columna del público es la misma con el hover del icono y con el del cuerpo. **Revierte D-PRES1-3=A**: recuadros separados y de colores en lugar de uno solo. Además: resumen del músico, Warning en las cartas, Status en los iconos y `CharacterBase.RaycastTopmost` (gana el personaje dibujado encima, en el hover y en el objetivo).
- `SSoT_Game_Text` §1: fila 13 (los textos nuevos de GIG-UI-1, en plantillas ES + EN desde `GIG-UI-1_textos/*.csv`). `Budget` dividido según la carta sea de acción o de composición.
- `SSoT_Card_System` §10.5: el motivo de no jugable se muestra al pasar el ratón. **D-UI-3=A**: indicadores de jugadas ocultos.
- `SSoT_Gig_Combat_Core` §14.7: consecuencia de ocultar los indicadores. El aviso de la carta queda como única superficie del presupuesto, y es parcial: las cartas `AnyMusician` solo lo muestran con el mensaje de denegación. Se revisa en S4.
- Código:
  - Nuevos: `TooltipStyleSO.cs` y `CohesionTooltipTarget.cs`.
  - Modificados: `TooltipManager`, `TooltipController`, `TooltipText`, `CharacterCanvas` (sobrecarga con `TooltipKind`; la interfaz conserva sus 6 parámetros), `AudienceCharacterCanvas`, `AudienceCharacterBase`, `BandCharacterCanvas`, `StatusIconBase`, `CardBase`, `GameTextTemplateIds`, `CharacterBase`, `HandController` y `GigCanvas`.
  - Prefabs y escena del gig.
  - Ajustes de demo: 3 canciones por gig y 3 loops por parte.
- `CURRENT_STATE.md`: fila GIG-UI-1 y bloque «Siguiente (2026-11-03)» (S3, LEGIB-1a). Plan de sesiones: S2 ✅.
- Verificación: smokes 1–3 jugados por Claudio en el editor y comprobados con capturas. Commit `94d3e5d`.

## 2026-11-01 — COH-1: la cohesión es la única derrota (+ MAP-DEMO-2)

**Clase:** semántico · operativo. Con cambio de código.

- `SSoT_Gig_Encounter` §8.3: resultado de la derrota a nivel de gira (tabla de `GigLossOutcome`; D1 Reina
  = Game Over en el gig, D2 WinPanel solo «Volver al menú», D3 cohesión en HUD, D4 modo demo por el
  destino de vuelta). La Reina perdida no muestra línea de cohesión (cambio de Claudio tras jugarlo).
- `SSoT_Gig_Combat_Core` §13: la derrota en el mapa la enruta el gig; MAP-DEMO-2 (paneo, camino punteado,
  gigs pasados, tarjeta de la Reina) descrito como presentación del mapa lineal.
- Código: `GigLossOutcome.cs` (nuevo) + tests, `GigManager`, `GigCanvas`, `PersistentGameplayData`
  (`BandCohesionChanged`), `LinearMapController`, `SectorNodeVisual` (`SuppressTooltip`).
- `CURRENT_STATE.md`: fila COH-1 y bloque «Siguiente (2026-11-01)» (S2 GIG-UI-1). Plan de sesiones: S1 ✅.
  `COH-1_Guion.md` → `planning/archive/`.
- Verificación: guion 1–9 + smoke 2 jugados por Claudio con capturas; sin `Editor.log` (desviación del
  criterio de S1, aceptada).

## 2026-10-30 — DEMO-1211: plan por sesiones hacia la demo; la demo como esqueleto del juego

**Clase:** operativo · autoridad (planificación). Sin cambio de código.

- Nuevo `planning/active/DEMO-1211_Plan_de_Sesiones.md`: 16 sesiones con objetivo único y criterio de
  terminado, orden de recorte, decisiones D-PLAN-0..4 (cerradas por Claudio). Pasa a ser la secuencia
  vigente; REPLAN-DIAG conserva M1–M7.
- D-PLAN-0 = A **enmienda REPLAN-ART D1**: la nave y sus salas entran en la demo («EN DESARROLLO» las
  que no funcionan). D-PLAN-1 = A resuelve el abierto «qué dos músicos»: alineación elegible en el
  dormitorio.
- `S5_DemoCutClose_Sub_Roadmap.md`: bloque «DEMO-1211» antes de MAP-DEMO-1. `CURRENT_STATE.md` §3:
  bloque «Siguiente (2026-10-30)» con el desfase de COH-1/GIG-UI-1 sin commitear. `SSoT_INDEX.md`:
  fila del plan.
- Referencia (no autoridad): `reference/ideas/2026-10-30_publico_con_rol.md` (37 diseños de público,
  fichas de Matías, gritos, Reina, diagnóstico del código) y `reference/referencias-alwttt/` (325
  referencias de Dropbox analizadas; wrapped privado).

## 2026-10-28 — MAP-DEMO-1: la demo empieza en un mapa lineal de 3 nodos

**Clase:** semántico · operativo. Cambio de código.

- Código: `LinearMapController` (nuevo), `RunConfig.preserveRunState`, `PersistentGameplayData`
  (`LinearMapNextNode`, `TutorialOptInAnswered`, rama `preserveRunState` en `ApplyRunConfig`),
  `GigManager.Start` (pregunta del tutorial una vez por partida), `GigDevSettingsSO.StartOnLinearMap`,
  `MainMenuController` (Start reinicia la partida y abre el mapa), `SectorNodeVisual.UseBoundTooltipOnly`.
  Escena `1b - Linear Map` en el índice 1 de la build (sustituye a `1 - Sector Map`).
- Decisiones: D-MAP-DEMO-1..4 = A (ver `S5_DemoCutClose_Sub_Roadmap.md` → «MAP-DEMO-1»).
- `SSoT_Gig_Combat_Core.md` §13: el mapa lineal como tercer llamador de `GigLauncher`;
  `preserveRunState`, progreso del mapa y pregunta del tutorial por partida.
  `SSoT_Gig_Encounter.md` §7.5: LadderRunner → mapa lineal.
- `CURRENT_STATE.md`: fila de cierre en §1 y bloque «Siguiente» (COH-1) en §3.
- Paquete `MAP-DEMO-1_Montaje_y_Guion.md` consumido en este cierre.
- Arte importado: `mapa asterioide 1.0.png`, `tocatas A.City.png`.

## 2026-10-25 — REPLAN-DIAG: lista cerrada de la demo, cohesión única, legibilidad y mapa esta semana

**Clase:** operativo · planificación. Sin cambios de código ni de SSoT.

- `S5_DemoCutClose_Sub_Roadmap.md`: nueva sección «REPLAN-DIAG» con la lista cerrada M1–M7,
  D-DIAG-1=A (cohesión 0 = única derrota), D-DIAG-2=A+C (previsualización de carta; escalón lineal si
  hace falta), D-DIAG-3=C (tests EditMode sin asmdef; asmdefs tras la demo por el riesgo
  `[SerializeReference]`), D-MAP-1..3=A (2 gigs + Reina, `LinearMapController` nuevo, mapa entero con
  recorrido previo completado), regla de ≤3 smokes humanos por batch y secuencia reordenada (mapa en
  la semana del 2026-10-26).
- Corrección de la nota TLM-1b: el colapso de cohesión ya publica `GigOutcomeEvent` (TUT-REDESIGN-B).
- `CURRENT_STATE.md` §3: nuevo bloque «Siguiente».
- Arte nuevo en `Assets/Art/` (sin importar aún): `mapa asterioide 1.0.png` (8532×3058) y
  `tocatas A.City.png` (12263×7010, escenario de la Reina).

## 2026-10-23 — REPLAN-ART: la demo pública tiene fecha (11-dic) y criterio (que se entienda)

**Clase:** operativo · planificación. Sin cambios de código ni de SSoT.

- Reunión con arte (Matías, Macarena); minuta nueva en `reference/reuniones/2026-10-23_arte.md`
  (registro, no autoridad).
- `S5_DemoCutClose_Sub_Roadmap.md`: nueva sección «REPLAN-ART» con D1=C (mapa lineal + Reina Gusano en la
  demo, adelanto acotado de S6/S8), D2=B (SPEED-1, CAM-1, SING-2, SING-3 fuera de la demo), D3=B
  (interacciones musicales a Phase C) y la secuencia por semanas hasta el 2026-12-11. GIG23-A queda
  marcado como alcance sin documentar.
- `CURRENT_STATE.md` §3: nuevo bloque «Siguiente» y nota de desfase con Git (JAM-3 / CROWD-SFX-1 /
  CROWD-CAP en código `9924e24`, sin registrar aún).
- Abierto: qué dos músicos abren la demo (prueba de escucha pendiente).

---

## 2026-10-01 — SONG-TAIL-1 + PLAY-TIMING-0: la banda sigue sonando entre canciones, entra en la barra, y el Play sabe cuánto faltaba

**Clase:** semántico · operativo · lifecycle. Código y smokes en la sesión del 2026-09-27 → 2026-10-01;
documentación aplicada desde el paquete retenido `SONG-TAIL-1_PLAY-TIMING-0_DocDiffs_Pending.md` (consumidor
CROWD-SFX-1, D-DOC-5).

- **SONG-TAIL-1** (D-ST0..D-ST7). Tail fuera de sesión; repetición con ganancias horneadas; quinto plano en
  `WriteChannelVolume01`; traspaso retenido hasta la barra del tail con adelanto de 30 ms; cantante
  re-armado por loop del tail, armado diferido al traspaso y plano de nivel externo (R-V); banda «tocando»
  hasta que el tail para; fundido en victoria/derrota, corte en `OnDestroy`, `Stop()` final; conmutador A/B.
  Hogar: `SSoT_Audio` §4.10 + inv. 24–27; flujo en `SSoT_Runtime_Flow`; grid en Integration §3.4.1 ítems
  7–8; cantante en `SSoT_Singer_Voice` inv. 5.
- **F-ST-1** (cerrado): en el traspaso, `ArmForLoop` podía abandonar antes de `ArmFromStemBytes` y la voz
  del tail seguía cantando sobre la canción nueva; ahora se para siempre.
- **PLAY-TIMING-0** (D-PT1=A, D-PT2=B, D-PT3=A, D-PT4=B). Sonda de solo log; hogar
  `SSoT_Runtime_Flow` «Play timing probe». **F-PT-1** (cerrado): fuera de ventana el log daba EARLY/LATE
  como si fuera un veredicto; ahora da las dos distancias.
- **F-POOL-1** cerrado: la invariante 19 de `SSoT_Audio` pasa de «tres factores» a cinco.
- Código: `MidiMusicManager`, `GigManager`, `SingerVoice`, `SingerVoiceDirector`, `DevAudioMixTab`,
  `GigFlowSettingsSO`, `SongCompositionUI`; nuevo `PlayPressTimingProbe`. `CompositionSession`,
  `MidiToolkitAdapter` e `IPlayMidi` intactos.

---

## 2026-10-01 — INV-PROG-1-DOC: vista Progression Content documentada, ruta de la ventana corregida y tres divergencias de contenido respecto a CONT-B

**Clase:** semántico · estructural · operativo · lifecycle. Código y smokes de INV-PROG-1 (+1b, +1c) cerrados el
2026-09-28; documentación diferida por D6 y aplicada aquí. Esta entrada es documentación pura: sin código ni smokes.

- **Semántico — `SSoT_Editor_Authoring_Tools.md`:**
  - **§17.3** pasa a nueve vistas y define la nueva, `Progression Content`, por cuatro reglas: los
    eventos son la verdad (`originalInput` es procedencia); lo autorado no es lo renderizado; los niveles
    `WIRED` > `UNWIRED-SRC` > `UNSOURCED` > `UNREACHABLE` usan el vocabulario de §17.6 una capa más abajo;
    y **utilizable = `WIRED`** (D2=B).
  - **§17.14 (nueva)** recoge el modelo de fila, el alcance (solo bundles de Backing, por override o por
    paleta) y la grafía Roman. Explica que `progressionLibrary` no cuenta como alcance y lista los límites
    conocidos.
  - **§17.5:** el filtro ampliado de esta vista (Roman, flags, nivel, cartas) no toca
    `PassesCommonFilters`, y los exports ignoran todos los filtros.
  - **§17.6:** seis flags nuevos, solo en esta vista (`INNER-GAP`, `OVERLAP`, `UNKNOWN-DEGREE`,
    `DEGREE-BY-ORDER`, `UNKNOWN-QUALITY`, `ORIG-COUNT`), y la **definición de `ORIG-COUNT`**: tokens Roman,
    con un alfabeto que incluye `m`/`maj` a secas; los silencios `S` no cuentan.
  - **§17.8:** esquema `progressions[]` (aditivo: los demás esquemas no cambian) y formato del Markdown.
  - **§17.2:** Export All escribe nueve vistas.
- **Estructural — ruta corregida.** La ventana y sus tres partials viven en `Assets/Scripts/Cards/Editor/`.
  El SSoT decía `Assets/Scripts/DevMode/Editor/` en la cabecera de §17, en §17.2 y en §13; esa ruta nunca
  existió. El namespace `ALWTTT.DevMode.Editor` sigue sin coincidir con la carpeta, y lo más probable es que
  la ruta errónea se dedujera de él. Corregido contra `Repo_Tree_Index.md` y copias frescas del repo. §3
  menciona la vista nueva.
- **Operativo — divergencias de contenido respecto a CONT-B** (fila CONT-B de `CURRENT_STATE` §1 anotada):
  - **(a)** El Ragtime había perdido sus marcas SECDOM; se restauraron a mano (D3=A). La causa no está
    establecida y queda abierta en §4.
  - **(b)** La paleta Modal tiene 5 progresiones, no 7. Los esqueletos `Prog_Modal_Skel_TonicaSeptimo` y
    `Prog_Modal_Skel_TonicaCuartoSegundo` no están en ninguna paleta y se quedan fuera hasta CSV-6 (D4=B).
  - **(c)** `Test - Lab Progression` era alcanzable en juego por el override de
    `wormus_test_Payload_Backing_StyleBundle`, vía la carta `wormus_test` en `Sibi_CardCatalogData`. Se
    retira la carta del catálogo (D5=A).
  - Desglose `WIRED` antes de D5: 28 = Core Major 13 + Core Minor 9 + Modal 5 + 1 de test. No re-medido
    después.
- **Corrección explícita de una hipótesis del propio lote.** La fila `orig=36 events=18` no se debía a la
  tarjeta de setup, como sostenía el runbook v2. La causa era `44 Test`: 18 acordes intercalados con 18
  silencios `S`, que el contador v1 contaba como acordes. El v2 los ignoraba, pero no reconocía
  `IIm`/`vim`/`Imaj`; el 1c cierra ese hueco.
- **Decisiones:**
  - D1=B (su contenido no consta en los insumos de esta sesión).
  - D2=B · D3=A · D4=B · D5=A · D6 (documentación diferida a este pase).
  - Decisión documental de esta sesión (D1 de INV-PROG-1-DOC = B): el tercer partial se registra en
    `PK_Manifest.md` §D.4, no en §B.2.
- **Lifecycle (PK) — F-IPD-1.** Las sustituciones documentales declaradas por `PK_Manifest.md` v18.5 y v18.6
  **no llegaron al PK**. Las copias del PK de `CURRENT_STATE.md`, `changelog-ssot.md`, `coverage-matrix.md`
  y `PK_Manifest.md` (v18.4) no contenían texto de CONV-TINT-1-DOC ni de SONG-TAIL-1. Tampoco lo contenían
  las de `SSoT_Audience_and_Reactions.md`, `SSoT_Status_Effects.md`, `SSoT_Gig_Combat_Core.md`,
  `SSoT_Card_Authoring_Contracts.md`, `SSoT_Dev_Mode.md`, `ssot_manifest.yaml` y
  `S5_DemoCutClose_Sub_Roadmap.md`. Los `.cs` de v18.5 sí llegaron. Este pase edita sobre las copias del
  repo y deja registradas las siete sustituciones pendientes en `PK_Manifest.md` §A.1. Es otra ocurrencia de
  la familia «la fila no describe la copia», ahora sobre documentos.
- **Pendientes registrados en `CURRENT_STATE` §4:** causa de la pérdida de SECDOM; esqueletos modales;
  tabla de sufijos duplicada con LOG-1; `progressionLibrary` no cuenta como alcance; comentarios de código
  atrasados en `CompositionInventoryWindow.cs` («seven» / «eighth view»).

---

## 2026-09-27 — SONG-TAIL-1 (apertura, tareas 0–1): paquete de CONV-TINT-1 consumido + registro del bloque de pulido

**Clase:** lifecycle · operativo (roadmap). Sin cambio semántico.

- **Tarea 0:** `CONV-TINT-1-DOC_Package.md` aplicado (A1→A8, B1→B6, C1→C15; 29/29 anclas únicas,
  revalidadas al aplicar). Correcciones de forma al aplicar: C1 y la fila del paquete en C2 decían
  «adjunto de chat, CONSUMIDO / no entra al PK»; el paquete estuvo **retenido en el PK desde el
  2026-09-27** y se consume aquí; sale del PK al cerrar SONG-TAIL-1. B5 dejaba el registro del bloque
  «sin dueño»; su dueño era este lote. B1 (fila de `CURRENT_STATE` §1) y B6 (esta misma entrada de
  CONV-TINT-1) decían que la doc se aplicó en el cierre de CONV-TINT-1; corregido a «aplicada en SONG-TAIL-1».
- **Tarea 1 (D-REG):** `S5_DemoCutClose_Sub_Roadmap.md` gana «Inserted demo-cut-close batches — registro
  2026-09-27»: PAUSE-1 ✅, BEAT-1 ✅, y el bloque CONV-TINT-1 ✅ → SONG-TAIL-1 → CROWD-SFX-1 → SPEED-1 →
  CAM-1 → GIG23-A → SING-2 → SING-3; Phase C: STAGE-LAYOUT-1 (F-CT-2, F-CT-5) → WAVES-1a/1b → LOOP-ACT-1.
  `CURRENT_STATE` §3 queda como puntero. **F-POOL-2 cerrado.**

---

## 2026-09-27 — CONV-TINT-1 (+1b): presentación del estado convencido

**Clase:** semántico · operativo · lifecycle. Código y smokes el 2026-09-27; documentación retenida en el PK y aplicada en SONG-TAIL-1 (tarea 0), el mismo día.

- **Semántico:** `SSoT_Audience_and_Reactions` §4.3 gana «Convinced-state presentation»: tinte
  `ConvincedSpriteTint` que anula el tapado (D-T1, solo presentación) y canvas completo oculto por un
  `CanvasGroup` de estado, con los tooltips globales cerrados por puerta propia (D-H2=A). Punto único:
  `AudienceCharacterBase.RefreshStatePresentation`. `SSoT_Status_Effects` §3.2 (addendum de Blocked),
  `SSoT_Gig_Combat_Core` §12/§12.1 (campo nuevo en `GigPresentationSO`; la política de barra S5e-ext **no**
  cambia, la ocultación va encima), `ssot_manifest.yaml` +1 invariante.
- **Decisiones:** D1=A (pulido antes de GIG23-A) · D-T1 (convencido > tapado; `IsBlocked` intacto) ·
  D-T2=A (color en `GigPresentationSO`) · D-H1=A (sub-lote 1b) · D-H2=A · D-H3=A (floaters sin cambio).
- **Operativo:** carta de playtest `dev_convince` (`SSoT_Dev_Mode` §11.8); no-conformidad de `ModifyVibeSpec`
  de objetivo único registrada en `SSoT_Card_Authoring_Contracts` §9 (F-CT-4).
- **Lifecycle (PK):** `AudienceCharacterBase.cs` y `AudienceCharacterCanvas.cs` refrescados post-1b.
  **F-CT-9:** las marcas RANCIA de `AudienceCharacterCanvas.cs` (TEXT-VIBE-1) y `CharacterCanvas.cs`
  (BIGNUM-1) eran falsas — las copias del repo de hoy coinciden byte a byte (salvo BOM/CRLF) con las del PK.
  Quinta ocurrencia de la familia «la fila no describe la copia».
- **Hallazgos:** F-CT-1 cerrado (`Gusanito Idle.anim` anima el alfa de un hijo de efectos de Sibi, no audiencia) ·
  F-CT-2 · F-CT-4 · F-CT-5 · F-CT-6 · **F-CT-7** (el runbook de CONV-TINT-1 nombraba mal la ruta de
  `GigPresentationSO.cs`; la real es `Assets/Scripts/Data/Gig/GigPresentationSO.cs` — sin efecto, el
  fichero se encontró) · F-CT-8. Smokes ST-CT-1..8 + ST-CH-1..10 PASS.

---

## 2026-09-27 — DOC-POOL-1: dos paquetes retenidos se aplican en una sesión y salen del PK

**Clase:** lifecycle · operativo. Documentación pura; sin código ni smokes.

- **Consumidos:** `PAUSE-1_DocDiffs_Pending.md` (Parte B sin los pasos 15 y 24) y `BEAT-1_Doc_Package.md`
  (Parte B), en ese orden (D10=B). Ambos retirados del PK (`PK_Manifest` §B.1). 49/49 anclas únicas al aplicar.
- **F-B1-15 resuelta:** la copia del PK de `PK_Manifest.md` era v18.2 y no tenía ni la Parte A de PAUSE-1 ni la
  de BEAT-1, aunque sus **acciones físicas sí** se habían ejecutado en el PK (`HandController.cs`
  post-PAUSE-1, `MidiEventInterfaces.cs` ausente, ambos paquetes presentes, `Repo_Tree_Index.md`
  regenerado a las 19:17). El índice no describía su propio PK; las dos Partes A se aplicaron aquí, antes
  que nada (entrega D1=C).
- **Correcciones hechas al aplicar (forma, no decisiones):** (1) los textos de PAUSE-1 escritos antes de
  aplicarse — fila de §1 y ítem de §2 de `CURRENT_STATE` — decían «documentación pendiente»; ahora dicen
  «aplicada en DOC-POOL-1», simétricos con BEAT-1. (2) La entrada de changelog de PAUSE-1 no traía el
  separador `---` de la convención; añadido. (3) Filas de tabla (`CURRENT_STATE` §1, `coverage-matrix`,
  `SSoT_Dev_Mode` §19.2) e ítems YAML se insertaron **sin** la línea en blanco genérica que pedía el paquete:
  una línea en blanco parte una tabla Markdown. (4) Columna «Verificado-contra» de `HandController.cs` en
  §A.2 actualizada, como pedía la nota del paso 35, **verificada por contenido**.
- **Hallazgos, no corregidos (propuestos):** **F-POOL-1** — `SSoT_Audio` inv. 19 y la fórmula de §4.7 siguen
  diciendo «tres factores»; §4.8 añade el cuarto (plano del jugador) dentro del mismo método, que inv. 19 ya
  preveía, así que no hay contradicción de regla, sólo un recuento rancio. **F-POOL-2** — ni
  `S5_DemoCutClose_Sub_Roadmap.md` ni `CURRENT_STATE` §3 registran PAUSE-1 ni BEAT-1 (ninguno de los dos
  paquetes tocaba roadmaps). Deriva previa sin cambio: el invariante de Dev Mode en `ssot_manifest.yaml`
  sigue diciendo «SEVEN» (son doce).

---

## 2026-09-27 — BEAT-1: el beat grid arranca en el camino de composición

**Clase:** semántico · operativo · lifecycle. Documentación aplicada en DOC-POOL-1 2026-09-27.

- **Semántico:** `SSoT_Runtime_CompositionSession_Integration` §3.4.1 nueva — contrato del beat grid
  (bytes reproducidos, tick del secuenciador, un anunciante, reinicio por reproducción, `gridEndTick`);
  `ssot_manifest.yaml` +1 invariante. `SSoT_Game_Text`: floaters de tempo/compás son diagnóstico DEV (D6=C).
- **Decisiones:** D1=A · D2=B · D3=B · D4=A · D5=A · D6=C · D7=C (revierte la recomendación A tras el censo:
  `reactToBeats: 0`) · D8=A (BeatHUD no visible) · D9=A (margen PPQ/4; hallazgo F-B1-14 en ST-B1-3: 25/33
  en vez de 24/32) · D10=B (esta documentación se aplica en DOC-POOL-1, tras la de PAUSE-1).
- **Lifecycle:** cierra F-BN-5 y la deuda de `Design_Vibe_Telegraph` §10.5 (D-BN-3b/3c retiradas); absorbe
  los pasos 15 y 24 de `PAUSE-1_DocDiffs_Pending.md`. PK: baja de `MidiEventInterfaces.cs` (F-B1-1).
- **Operativo:** `SSoT_Dev_Mode` — «Deuda anotada» cerrada; líneas `[BEAT-1] grid start/end` registradas
  como verbose no protegidas (ST-B1-3 exige `logVerbose`). Sonda `[BeatProbe]` retirada.
- **Hallazgos abiertos:** F-B1-3 (`BeatPulseIndicator` lee `dt` una vez), F-B1-11 (BeatHUD latente),
  F-B1-12 (pestaña Audio Mix cortada), F-B1-13 (`gridSubs` 5→6 tras el primer loop).

---

## 2026-09-25 — PAUSE-1: pausa, plano de volumen del jugador y costura de suspensión

**Clase:** semántico · autoridad (menor) · operativo · lifecycle. Documentación aplicada en DOC-POOL-1
2026-09-27.

- **D-UX3=A implementado.** D1=A (congelar juego y música) · D2=A (siempre, también en canción) ·
  D3=B (Canvas propio en DDOL, hijo de `UIManager`) · D4=B (Opciones compartido) · D5=B (confirmación) ·
  D6′ (Opciones v1 = música + SFX; revisit sigue en el menú principal, D7=A de tutorial) · D7=B (velocidad
  → SPEED-1) · D8 (nada a tiempo no escalado) · D9 no aplica · D10=B (plano multiplicativo en PlayerPrefs)
  · D11=C (ambiente pausado en su fuente) · D12=C (`PauseGate`) · D13=A (ST-P1-3 N/A por contenido).
- **Autoridad:** `IPlayMidi` es del paquete; la suspensión es ALWTTT (`IMidiTransportSuspend`). Boundary §4.1.
- **Semántico:** `SSoT_Audio` §4.4, §4.8, §4.9, §5, §6, inv. 21–23; `SSoT_Runtime_Flow` «Pause state» +
  inv. 10; `SSoT_Card_System` cadena de Esc a cuatro capas; `SSoT_Singer_Voice` inv. 3.
- **Operativo:** `SSoT_Dev_Mode` §19.2 doce líneas protegidas (`[PAUSE-1]`); hallazgo **F-P1-8** (causa de
  BEAT-1; la «deuda inerte» no lo era).
- **Lifecycle:** origen de D-UX3 localizado en archive; `governs:` +5 (y `MidiToolkitAdapter.cs`, antes sin
  gobernar).

---

## 2026-09-25 — CARD-FACE-3-DOC-b: un menú sin autor entra en gobierno

**Clase:** estructural · autoridad (menor) · operativo · lifecycle. Cierra los diferidos de
CARD-FACE-3-DOC y el hallazgo que destaparon.

**Qué cambió.** El `Repo_Tree_Index.md` regenerado trajo dos `.cs` nuevos en `Assets/Scripts/Editor/`, no
uno: además de `GameSymbolsSyncMenu.cs`, **`GameSymbolsTableMenu.cs`**, que no nombraba ningún paquete,
runbook ni documento (**F-CF3DOC-1**). Leído en la sesión y documentado (D3=A) en
`SSoT_Editor_Authoring_Tools` §20.14 como quinto menú del grupo: una exportación HTML **de solo lectura**
(icono, familia, nombre en español), **no** un check de cobertura. `ssot_manifest.yaml`: `governs:` +1.
Quedan registrados, **no corregidos**, tres huecos que son verdad de código: en Play mode `GameText.Glossary`
antepone el glosario del `TooltipManager` al fallback, así que los nombres salen en el idioma en
ejecución; el `finally` deja el fallback en `null` en vez de restaurarlo (impacto sobre otras herramientas
**inferido**, no observado); y la raíz de menú `ALWTTT/Game Text/` difiere de la de `GameTextWindow`. Su
autoría (`SYM-TABLE-1`, sólo en la cabecera del fichero) no consta en ningún registro y no se inventa
aquí. Roadmap S5: CARD-FACE-3 pasa a CERRADA y F-CF-6 queda propuesta como lote propio (D1=A).

**PK.** `CardBase.cs` y `GameSymbols.cs` refrescadas y `Repo_Tree_Index.md` regenerado, los tres
verificados por contenido (`PK_Manifest` v18.1–v18.2).

---

## 2026-09-25 — CARD-FACE-3-DOC: la superficie de carta queda presentable y Esc tiene un solo dueño

**Clase:** semántico · operativo · estructural · autoridad (menor) · lifecycle · referencia. Doc-pass de
**CARD-FACE-3** (código + escena, cerrado 2026-09-22). Consume `CARD-FACE-3-DOC_Documentation_Package.md`
(adjunto de chat; nunca entró al PK), que queda **CONSUMIDO** en esta misma sesión.

**Qué cambió de semántica.** Cierran **O-CF2b-2**, **F-CF2b-1**, **F-CF-7** y **O-CF3-2**; **O-CF3-3** se
acepta tal cual (D7). O-CF2b-2 era captura de puntero de uGUI (el *release* va al objeto que recibió la
pulsación) y no orden de canvas: `CardBase.OnPointerUp` re-muestra la pila sólo con botón izquierdo y
modal cerrado (D1=A). F-CF2b-1 necesitó dos cambios: U+00A0 en `HeaderWithGlyph` **y** panel de tooltip
250 → 280 (D3=B, excepción registrada a D-CF-2), porque la unidad irrompible sola forzaba el corte por
carácter. F-CF-7 era un GameObject desactivado en escena, origen desconocido. Esc pasa a tener un único
oyente con cadena de prioridad (`UIManager.HandleEscapeKey`, D5=B, D6=A): antes una pulsación cerraba el
modal y abandonaba el gig. El modal de detalle ya no afirma que el clic derecho lo cierre o intercambie
carta: con el velo capturando el raycast esas ramas son inalcanzables. F-CF-6 sigue abierta (D2=B).

**Qué cambió de estructura y autoridad.** `SSoT_Editor_Authoring_Tools` §20.14 gana el cuarto menú del
grupo, `Sync sprite names from texture`, y el paso 3 del procedimiento lo nombra como vía de
recuperación; el bloque «Proposed, not implemented» se retira. Su inferencia sobre TMP
(`Update Sprite Asset` rellena `TMP_SpriteGlyph.sprite`) queda **validada por observación** (ST-CF3-9/10).
`ssot_manifest.yaml`: `governs:` de Editor_Authoring_Tools gana `GameSymbolsSyncMenu.cs`. Sin cambios de
precedencia ni de invariantes; `UIManager.cs` y `CardDetailViewController.cs` no cambian de autoridad.

**Ficheros de código del lote:** `CardBase.cs`, `CardFacePresentation.cs`, `GameSymbols.cs`
(comentario), `GameSymbolsCoverageMenu.cs` (`Check()` público), `UIManager.cs`,
`CardDetailViewController.cs`; nuevo `GameSymbolsSyncMenu.cs`. Escena: `UIManager/GigCanvas/SongsLeftText`
activado; prefab `TooltipText` con `preferredWidth` 280.

**Correcciones al paquete hechas al aplicarlo (no se promovió nada nuevo):**
- `SSoT_Card_System` §10.3: el párrafo de O-CF2b-2 terminaba en «…contradicts the canvas order stated in
  this section.», no en la frase que citaba el paquete (tomada de `SSoT_Game_Text` §7). Se sustituyó el
  párrafo entero, cuyos límites no eran ambiguos.
- Esta entrada: el paquete la daba como viñeta «Propuesto 2026-09-22» al principio de una «sección de
  aplicaciones» que no existe; se reescribe con la convención `## YYYY-MM-DD — TITLE` del fichero.
- `coverage-matrix.md`: el texto del paquete traía saltos de línea dentro de una fila de tabla; se
  aplica en una sola línea para no partir la tabla.
- Restos que el paquete no cubría y contradecían sus propios cierres: `CURRENT_STATE` §2 (la
  demo-readiness seguía citando O-CF2b-2 como bloqueo ante publisher, y F-CF2b-1 y F-CF-7 como aristas) y
  F-TV-1 «NO OBSERVADA» en `CURRENT_STATE` §4 y `SSoT_Game_Text` §7 (ST-CF3-8 lo observa). Añadidas
  además las filas de §9 en `SSoT_Game_Text` y `SSoT_Tooltip_Pipeline` y la entrada de §5 de
  `CURRENT_STATE`, por convención de esos documentos.
- **D-UX3** (=D vigente, =A menú de pausa) lo cita el paquete como decisión existente, pero no consta en
  ningún documento del PK. Se conserva la cita y se marca en `CURRENT_STATE` §4 como de origen no
  localizado; no se registra como decisión nueva.
- `PK_Manifest`: las copias de `CardBase.cs` y `GameSymbols.cs` **no** se dan por refrescadas (el
  paquete proponía fecha 2026-09-22): las del PK son anteriores al lote. Quedan RANCIAS con refresco
  diferido; `Repo_Tree_Index.md` queda con regeneración diferida.

**Recuentos.** Fingerprints **re-declarados sin cambio** — comprobación de no-regresión, no resultado:
Templates `de7ce78c…` (172) · Concepts `f4a79e7c…` (73) · Cards `7012d489…` (60, noveno lote
consecutivo). ST-CF3-1..15 PASS; ST-CF3-16 parcial (O-CF3-3).

---

## 2026-09-21 — CARD-FACE-1/2-DOC: la cara de carta habla en símbolos y el mapa de texto llega a cero filas abiertas

**Clase:** semántico · autoridad · operativo · lifecycle/migración. Doc-pass conjunto de **CARD-FACE-1**
(cerrado 2026-09-18) y **CARD-FACE-2 + 2b** (cerrado 2026-09-21). Consume
`PENDING_DOC_PACKAGE_CARD-FACE-1.md` y `PENDING_DOC_PACKAGE_CARD-FACE-2.md`, ambos marcados APLICADOS.

**Qué cambió de semántica.** El proyecto gana un **vocabulario simbólico**: un único atlas TMP global
(51 glifos) cuya autoridad es la **textura fuente**; el TMP Sprite Asset es derivado y se regenera
(D-CF-9=A′). La regla que decide qué es símbolo y qué es texto (D-CF-10=A): los enums de **notación**
(compás, tempo, nota, grado, tipo de instrumento, tonalidad) son texto por familia derivada, porque el
jugador los lee y el español puede quererlos distintos; los **categóricos** (rol, keyword, alcance,
momento, familia de modificador, tipo de carta, acción de parte, estado) son glifo. Con eso se cierra
**F-TXT4-2** (en 2b paso 5, no en CARD-FACE-2). La cara de carta muestra glifos, la pila de hover los
explica y repite el glifo en su cabecera (D-CF-26=A); el modal lleva glifo + palabra porque ninguna
superficie de carta lee `<link>`. El tipo de carta Action no se enseña al jugador (D-CF-25=B). Estado
= un solo dibujo en el icono del personaje y en el glifo inline (D-CF-18=C / D-CF-22=A).

**Qué cambió de autoridad.** El mapa de poblaciones de `SSoT_Game_Text` §1 declara **cero filas
abiertas**: la fila 10 cierra su último tercio y aparece la **fila 12** (texto de jugador en assets de
efecto), encontrada y cerrada en la serie, en ambos casos **borrando el campo** (D-SP1-6=B aplicado dos
veces más). No se declara completo el censo. `ssot_manifest.yaml`: `governs:` gana `GameSymbols.cs`
y `PartEffectDescriptionBuilder.cs` (Game_Text; el segundo con gobierno doble, igual que
`CardEffectDescriptionBuilder.cs`), `CardFacePresentation.cs` (Card_System, **D-GOV=A**) y los tres menús
de símbolo (Editor_Authoring_Tools, por fichero). GAMETEXT-NO-DEV-LABEL deja de apuntar a
«F-TXT4-2 → CARD-FACE-1». **Candidato no promovido:** un invariante «ningún `ToString()` de enum en
superficie de jugador»; queda propuesto, no aplicado.

**Correcciones a los paquetes hechas al aplicarlos (no se promovieron tal cual):**
- Ruta del atlas: `Assets/Resources/Sprites/Game Symbols/`, no `Assets/Art/UI/Symbols/` (F-CF2-5).
- Troceado en el Sprite Editor; el menú `Slice symbol sheet` no existe (paquete 2 §D3). `SymbolSheetSlicer.cs`
  tampoco está en el árbol del repo.
- F-CF-5 decía que *nada* en el proyecto lee `<link>`; `TutorialOverlayView` sí. Se reacota a
  superficies de carta.
- O-CF2b-2: la hipótesis del cierre de 2b es falsa según el código; se registran las dos candidatas.
- La guarda de iconos de estado vive en `ValidateCatalogueContents`, no directamente en `OnValidate`.
- Orden de la pila de hover según el código: rol → tipo → acción de parte → familias → keywords → estados.
- D-CF-3, D-CF-6, D-CF-8 y D-CF-16 se citan en la serie pero no constan en ningún paquete retenido: no se
  registran (D-DOC-5).
- Población 12: nunca tuvo fila en §1; se da de alta ya resuelta. También se reparó una línea en blanco
  que partía la tabla de §1 entre las filas 10 y 11.

**Recuentos.** Plantillas 102 → 147 (`e40c445d…`) → **172** (`de7ce78c…`); conceptos 43 → 61
(`e28fbc89…`) → **73** (`f4a79e7c…`); cartas **sin mover**, `7012d489…`, octavo lote consecutivo.
Golden D → E → F → H → **I** (sin `golden_G`), cero hallazgos en H → I.

**Reglas de proceso registradas.** Grep del repo entero antes de borrar un campo serializado (F-CF2-4);
nombrar todos los recortes antes de `Update Sprite Asset` (F-CF2-2); «Fix horizontal» tras cada Update
(F-CF-4); el panel COVERAGE —no el export— reconcilia familias derivadas; un ancla se verifica contra el
fichero completo (F-CF2-3).

**Lifecycle.** `PK_Manifest.md` v17. Salen del PK los dos paquetes y `Roadmap_Update_CARD-FACE-1_close.md`
(sustituido por la edición consolidada de S5, D-DOC=A). Refresco del PK confirmado para `CardBase.cs`,
`StatusEffectCatalogueSO.cs`, `SongCompositionUI.cs` y `Repo_Tree_Index.md`; altas de `GameSymbols.cs` y
`PartEffectDescriptionBuilder.cs`. Deriva física del PK saneada (D-PK=A).

---

## 2026-09-16 — TEXT-VIBE-1 + TEXT-VIBE-1-DOC: un asset deja de poder guardar texto de jugador, y el desglose del Vibe sólo dice lo que mueve el número

**Clase:** autoridad · semántico · operativo · lifecycle/migración.

**Qué cambió de autoridad.** La pregunta que el mapa de texto arrastraba desde TEXT-6 —*¿puede un
sitio que no es el glosario guardar texto de jugador?*— se contesta una sola vez, para las tres
poblaciones que la hacían. **D-SP1-6=B, y más fuerte de lo recomendado:** el asset no guarda el texto
**ni un id**; guarda el **dato** del que el id se deriva, y el campo de texto **se borra**. En la
población 8, `CompositionFxConfigSO.FxEntry.label` desaparece y el id lo elige el código según qué
entrada seleccionó el clasificador (`SongCompositionUI.FxTextIdOf`): la categoría *es* la clave, así
que no queda nada que autorar. En la 10, los `displayName` de `MeterEntry` y `TempoEntry` desaparecen
y `TryGetMeter`/`TryGetTempo` pierden su `out string label`; la etiqueta pasa a
`ui_ctx_meter_<valor>` / `ui_ctx_tempo_<valor>`. **Se rechazó el id autorado en inspector** por el
argumento que SONG-PANEL-1 ya usó para **borrar** tres `[SerializeField] string`: un id tecleado está
a una edición de ser erróneo, y un id erróneo **es invisible a la cobertura**. La prueba estaba en
pantalla: `Four Four (FourFour)` duplicaba el nombre del enum dentro del texto autorado, que es
precisamente lo que un id derivado hace inescribible.

**El contrato nuevo, y es un contrato, no un detalle (D5).** `GameTextTemplateIds.All` deja de ser una
lista literal: se construye en la inicialización del tipo como `Fixed` (89 ids declarados) **más un id
por cada valor de `TimeSignature` y de `TempoRange`**, dos enums propiedad de MidiGenPlay. Consecuencia
buscada: una versión del paquete que **añada** un compás pone la pestaña Templates en **rojo** sin que
nadie edite código. El acoplamiento es por **nombre** de enum (`ToString().ToLowerInvariant()`), misma
decisión y misma razón que `SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8.10 para las calidades de acorde:
un **rename** package-side debe degradar a **miss visible**, nunca a error de compilación en ALWTTT.
Eso genera **§8.13 nueva** en la frontera: el paquete decide qué valores existen, ALWTTT cómo se leen.

**Qué cambió de conducta (D1, F-TIP-6).** El desglose del Vibe suprime una línea cuando **su salida es
igual a su entrada**, comparado sobre valores **crudos** en el dominio entero que emite cada paso.
No sobre el texto formateado —dos líneas pueden imprimir lo mismo y diferir en el tercer decimal— y
no sobre «el multiplicador es 1,00», que dejaría pasar un 1,004 que sí mueve el número y exigiría una
segunda regla para el `+ 0`. Guardarraíles: Hype y la línea final siempre; `Blocked` e `Indiferencia`
**intactas**, porque explican un cero y es donde la razón más importa. **Revierte por observación** el
criterio que BIGNUM-1 dejó escrito sobre la propia función («every line is shown even when neutral:
the shape teaches the model»), igual que se revirtió D-BN-9 — la pedagogía se paga en cada hover para
siempre y se cobra una vez. **Coste declarado y aceptado:** un redondeo sin factor (12,4 → 12) deja de
verse; está a una comparación de revertirse y **ST-TV-5 existe sólo para ese caso**.

**Qué NO dependía de la decisión de autoridad (D3=A).** La población 11 —el tooltip del readout C1,
español escrito a mano— se migró en el mismo pase que reescribía su productor, **sin esperar a
D-SP1-6**, porque es texto **en código**: la forma que las poblaciones 5, 7 y 9 resuelven por plantilla
desde TXT-4. Escoparla a una decisión sobre assets la habría retrasado por una dependencia que no
tiene.

**Siete hallazgos, y los tres que más duran son de método.**
- **F-TV-5 — la cobertura es asimétrica.** Un id que falta grita; un id que sobra es **invisible**
  (`SSoT_Editor_Authoring_Tools` §20.12 ya lo decía; ésta es la primera vez que cuesta algo). Cuando
  la lista de ids la transcribe una persona, los dos errores llegan **juntos** —el inventado desplaza
  al real— y sólo se reporta uno. Ocurrió aquí: `ui_ctx_meter_fiveeight`, un valor de enum que no
  existe, entró como fila huérfana mientras `ui_ctx_meter_fivefour` —que **una carta C2 del starter
  deck alcanza en la demo**— se quedaba sin ella. Regla: una familia de ids derivados se importa desde
  la salida de cobertura de la ventana, nunca desde una lista escrita, y se comprueban las dos
  direcciones.
- **F-TV-6 — el oráculo perdió su línea base.** `golden C` no existe, así que el check 4 **no se
  corrió**. Sustituido por tres comprobaciones débiles sobre el volcado nuevo (60 cartas; cero tokens
  de id crudo; `name == devLabel` en las 60) más el argumento de que **ningún id nuevo lo consume el
  builder de cartas**. Es un argumento, no una medición, y así queda. `golden D` establecido, con la
  exigencia de que viva bajo control de versiones.
- **F-TV-3 — un literal sobrevivió dentro de una población declarada RESUELTA.**
  `AudienceCharacterCanvas.VibeOnlyHeader = "Vibe"` escapó a TXT-4 porque es una **cabecera** y el
  censo contaba líneas de cuerpo. Resuelto sin id nuevo leyendo el concepto `vibe` (D-T6-3=B). Lo que
  deja: una población marcada RESUELTA no se vuelve a censar, así que un literal superviviente puede
  no buscarse nunca más.

Los otros cuatro: **F-TV-1** (`Songs left`, no migrado por orden de inicialización — D4=B),
**F-TV-2** (`CompositionFxConfigSO.cs` y `CompositionStripThemeSO.cs` estaban en Windows-1252 sin BOM,
tercera y cuarta recurrencia de F-T6-1; ambos salen como reemplazo completo con `nonASCII=0`),
**F-TV-4** (`"+N Vibe!"` en `GigManager`, floater de jugador en un fichero cuyo asunto no es el texto)
y **F-TV-7** (`PartEffect.GetLabel()`, productor nunca censado, que además crea un **segundo hogar**
para el compás: la fila de contexto imprime `5/4` desde el glosario y el modal `Meter 5/4` desde
código — la divergencia que D-T6-3=B existe para impedir).

**Dos correcciones de censo.** `Happy` / `Sad` **nunca fueron texto de asset**: `MoodTag` es un enum
impreso por `ToString()`, así que ese tercio de la evidencia de F-SP1-13 pertenecía a F-TXT4-2 desde
el principio. Y `CompositionStripThemeSO` tenía **tres** campos de texto, no dos: `RoleEntry.displayName`
no estaba contado, y **queda abierto a propósito** porque su consumidor no se leyó — migrar un
consumidor no leído es una conjetura con un id encima.

**Cierres.** F-T6-9 · F-TIP-2 · F-TIP-6 · F-TV-2 · F-TV-3. **Parcial:** F-SP1-13 (dos tercios).
**Supersedido:** TEXT-7.

**Números y verificación.** Plantillas **73 → 102** (16 fijas + 8 compases + 5 tempos). Fingerprints:
Concepts `1bfbc3755e8ad348c3d5a6d4633f00ac4d90661e` (43 × 2, intacto) · Cards
`7012d4898044ef3e67c5bd2587be50786e31815b` (60 × 2, **sexto lote consecutivo byte-idéntico**) ·
Templates `37516c1c1e4bac50a9dcd7bd96da840b2e402ff7` (102 × 2). Barrido de bytes: cuatro ficheros a
`nonASCII=0`; en los otros tres el residuo vive sólo en comentarios, un `[Header]` y un
`Debug.LogError`, y se verificó que los cinco literales ES de `GigCanvas` han desaparecido.
**ST-TV-1..12 PASS, cero diferidos** — y ST-TV-4 ejercitó Indiferencia con el selector de Dev Mode, lo
que convierte la nota de ST-TXT4-14 en una afirmación sobre **contenido**, no sobre testabilidad.

**Documentos tocados (TEXT-VIBE-1-DOC, misma sesión).** `systems/SSoT_Game_Text.md` §1/§5/§7/§8/§9 ·
`planning/Design_Vibe_Telegraph_v0_1.md` §10.2 · `systems/SSoT_Editor_Authoring_Tools.md` §20 (deriva
del recuento: decía **54**, dos lotes rancio) + §20.12 (forma del CSV, confirmada por export porque no
estaba escrita; asimetría de cobertura) · `integrations/midigenplay/SSoT_ALWTTT_MidiGenPlay_Boundary.md`
**§8.13 nueva** · `SSoT_Card_System.md` §10.3 · `CURRENT_STATE.md` §1/§2/§4/§5 · `coverage-matrix.md` ·
este changelog · `PK_Manifest.md` v16. **`SSoT_INDEX.md` y `ssot_manifest.yaml` NO se tocan**: el lote
no creó documentos ni movió autoridad de ficheros — comprobado, no asumido.

---

## 2026-09-15 — TIP-1 + TIP-1-DOC: el pipeline de tooltips gana contrato y hogar; F-BN-7 y F-BN-8 cerradas

**Clase:** autoridad · estructural · semántico · operativo · lifecycle/migración.

**Qué cambió de autoridad.** `ssot_manifest.yaml` daba la carpeta `Assets/Scripts/UI/Tooltips` **entera**
a `systems/SSoT_Game_Text.md`, cuyo §4 declinaba la propiedad por escrito («touching `TooltipManager`,
which TIP-1 owns… TIP-1 remains open and independent of this document»), mientras la única regla de
anclaje escrita del proyecto vivía en un documento de **planning**
(`planning/Design_Vibe_Telegraph_v0_1.md` §10.6, D-BN-18=B″). Tres síntomas de la misma causa: un
pipeline con ocho superficies consumidoras y ningún dueño. **D-TIP-1=A** crea
`systems/SSoT_Tooltip_Pipeline.md` y la carpeta pasa a repartirse **por fichero** — texto
(`GameText.cs`, `GameTextTemplateIds.cs`, `ConceptTooltipResolver.cs`, `ConceptTagRenderer.cs`) bajo
`SSoT_Game_Text.md`; transporte (`TooltipManager.cs`, `TooltipController.cs`, `TooltipText.cs`, las dos
interfaces, los tres `*TooltipTarget.cs`) bajo el SSoT nuevo. Es el mismo reparto conducta-vs-estructura
que ya existía sobre `ConceptGlossaryTextTable.cs` entre Editor_Authoring_Tools y Game_Text, y se declara
en las notas de ambos bloques.

**Reversión explícita de una decisión previa.** BIGNUM-1-DOC (2026-09-09) decidió **no** crear hogar al
pipeline y plegar la decisión a D-SENSORY-HOME. Se revierte con argumento nuevo, no con cambio de
criterio: (i) aquel lote no tocaba el contrato del pipeline y éste sí; (ii) entretanto SONG-PANEL-1
añadió un **tercer** consumidor de superficie de tooltip (`TrackHoverPanel` + fila de contexto) que
resolvió su colocación **por su cuenta**, que es exactamente el fallo que produce un pipeline sin
autoridad. D-SENSORY-HOME vuelve a cubrir sólo el contrato sensorial.

**Las tres invariantes duras nuevas.**
`TOOLTIP-SHOW-IS-A-PUSH` — `ShowTooltip` empuja un panel y nunca sustituye; N llamadas, N paneles. El
apilado deja de ser efecto colateral de no llamar a `HideTooltip` y pasa a ser **capacidad declarada**,
de la que dependen el hover de carta (`SSoT_Card_System` §10.2) y el canvas de público (**F-TXT4-11**,
resuelta por reencuadre). La superficie que se tropezaba con ello —contenido que cambia mientras el
puntero está encima— recibe entrada propia, `UpdateTooltip`, que reescribe un panel mostrado sin crear
otro, sin reiniciar el fundido y sin tocar el contador, y devuelve `false` si ese panel no está visible.
Con eso **F-BN-7 queda cerrada sin quitarle nada a nadie**.
`TOOLTIP-ANCHOR-SPACE-IS-INFERRED` — el espacio de un target estático se lee de su **root canvas**, no
lo declara el llamador (**D-TIP-2=B**): Overlay ⇒ `.position` ya es el píxel y no se proyecta; Screen
Space – Camera ⇒ cámara del canvas; World o sin canvas ⇒ `cam ?? Camera.main`, rama intacta. Se rechazó
el enum explícito porque el espacio es propiedad del **transform**, no de la llamada: con un parámetro,
ocho llamadores pueden equivocarse; con la inferencia, ninguno. **F-BN-8 cerrada**; el anchor de runtime
de D-BN-18=B″ (GameObject `DontDestroyOnLoad` aparcado cada frame en el punto de mundo que reproyecta al
píxel deseado) queda **retirado del código**, verificado ausente en ST-TIP-3. **F-BN-9 sigue siendo
cierta** como hecho de Unity —nada en la escena persistente serializa una referencia a la escena de
gig—; lo que cambia es que el tooltip C1 ya no necesita ninguna.
`TOOLTIP-REBUILD-BEFORE-MEASURE` — toda asignación de texto termina en `Reposition()`: reconstruir el
layout, medir, colocar, **incondicionalmente**. La columna es content-sized y su rect va un pase por
detrás de `SetText`, así que clampear contra el rect rancio coloca el panel con el **tamaño del tooltip
anterior**. Misma regla y misma forma de fallo que **F-SP1-12** en `TrackHoverPanel.ShowRaw`; invisible
en el camino con fundido (alpha ≈ 0) y visible como salto de un frame en el camino de actualización en
el sitio, que es el que TIP-1 estrena.

**Regla de orden de clamps.** Se añaden los clamps de izquierda y abajo, y se fija que gana el **último
aplicado** (izquierda y arriba), porque la primera línea de la columna lleva la cabecera: perder el
borde inferior es más barato que perder la identidad. Es la regla que `TrackHoverPanel.PlaceNextTo` ya
había validado en cámara en SONG-PANEL-1b, ahora enunciada donde puede gobernar.

**Alcance del código.** Tres ficheros editados (`TooltipManager.cs`, `TooltipController.cs`,
`VibeReadoutTooltipTarget.cs`), **cero consumidores tocados**: la firma de `ShowTooltip` sólo gana un
parámetro opcional al final. `GigCanvas.cs` **no se tocó** — corrección al encuadre de apertura del
lote, que situaba ahí el anchor de runtime: vivía entero en `VibeReadoutTooltipTarget`.
`TrackHoverPanel` y `CompositionContextRowUI` quedan deliberadamente **fuera** del pipeline como
implementaciones conformes independientes (**F-TIP-5**, abierta y sin lote): anclan a una fila y
clampean contra zonas de juego que el pipeline no conoce.

**El lote no toca texto de jugador.** Plantillas **73** sin cambio; los tres fingerprints se declaran
**intactos** — Concepts `1bfbc3755e8ad348c3d5a6d4633f00ac4d90661e` (43 × 2) · Cards
`7012d4898044ef3e67c5bd2587be50786e31815b` (60 × 2, **quinto lote consecutivo**) · Templates
`af11363bd984f5c43072520ae6ebd06a6fdd803c` (73 × 2); golden C 0 hunks; barrido de bytes de los tres
`.cs` con `nonASCII=0`.

**Smokes.** **ST-TIP-1..10 PASS**, incluidas cinco regresiones (apilado del canvas de público, apilado
del hover de carta, anclaje world-space de los iconos de status, hover de concepto del tutorial, y la
excepción acotada D-BN-15 de la barra) y el caso de historial *hover alto → hover bajo → hover alto*,
que es la forma de F-SP1-12. **ST-TIP-10 pasó su criterio y aun así produjo un hallazgo** (F-TIP-6): un
smoke puede pasar y reportar lo que vio.

**Hallazgos.** **F-TIP-1** byte no ASCII en `VibeBarTooltipTarget.cs` (familia F-T6-1) · **F-TIP-2** el
tooltip del readout C1 es español escrito a mano en `GigCanvas.BuildReadoutTooltip` ⇒ **población 11**
del mapa de `SSoT_Game_Text` §1, ausente hasta hoy, lo que **estrecha** la afirmación de cierre de
SONG-PANEL-1 («cumplido para el texto autorizado en código» pasa a «para el texto autorizado en las
superficies censadas»), con la regla de método que deja: un hover/floater/readout nuevo registra su fila
**al salir** · **F-TIP-3** `TooltipText` mide el header aunque esté inactivo · **F-TIP-4** `screenOffset`
se lee al abrir el hover, no cada frame · **F-TIP-5** (arriba) · **F-TIP-6** el desglose del Vibe imprime
pasos que no cambian nada (`× 1,00` de gustos, Flow y Cautivado, `+ 0` de SFX), lo que **revierte por
observación** el criterio de BIGNUM-1 escrito sobre la propia función —*every line is shown even when
neutral: the shape teaches the model*— exactamente como se revirtió D-BN-9: la pedagogía se paga en cada
hover y se cobra una vez. Regla acordada: **suprimir una línea cuando su salida es igual a su entrada**
(no «cuando el multiplicador es 1,00», que dejaría pasar un 1,004 que sí mueve el número y necesitaría
una segunda regla para el `+ 0`), con la primera línea y la última siempre presentes y las ramas
`Blocked` / `Indiferencia` intactas, porque ésas **explican un cero**. F-TIP-2 y F-TIP-6 → **VIBE-READ-1**.
**F-TXT4-8 NO entró** en el lote: se verificó que cae fuera del pipeline y sigue asignada a
`SSoT_Audience_and_Reactions` §6.4.

**Documentos tocados (TIP-1-DOC, misma sesión).** Alta de `systems/SSoT_Tooltip_Pipeline.md` ·
`ssot_manifest.yaml` (reparto por fichero, alta del bloque con tres invariantes,
`GAMETEXT-HOVER-SINGLE-PANEL` reenunciada) · `systems/SSoT_Game_Text.md` §1/§4/§8/§9 ·
`SSoT_Card_System.md` §10.2 · `planning/Design_Vibe_Telegraph_v0_1.md` §10.2/§10.6/§10.7 ·
`SSoT_INDEX.md` · `coverage-matrix.md` · `CURRENT_STATE.md` · este changelog · `PK_Manifest.md` v15 ·
`Repo_Tree_Index.md`.

---

## 2026-09-14 — SONG-PANEL-1 (+1b, +1c): la fila de pista deja de mentir, el panel se lee entero, y el criterio ES se contesta con una lista

**Clase:** semántico · operativo · autoridad · lifecycle/migración.

**Qué cerró.** **F-T6-8** (la sobrescritura en runtime de `track.info`), **F-T6-1** por segunda vez
(vía **F-SP1-2**: el fichero estaba de vuelta en Windows-1252 porque TEXT-6 verificó el artefacto
enviado y no el fichero en el repo), **F-SP1-3/4/7/8/10/11/12**, y **F-SP1-5 / F-SP1-6**, que no son
hallazgos de texto: la build sin `ALWTTT_DEV` **no compilaba** y nadie lo sabía porque el tag nunca
se había quitado.

**Decisiones.** **D-SP1-1=A** — la fila muestra el nombre de carta; `TrackEntry.info` se escribe una
vez, al crear la pista. El defecto no era redacción sino un **segundo escritor** de un campo que ya
tenía dueño, y por eso el arreglo es una supresión: cualquier variante con guarda conserva la clase
de fallo. **D-SP1-2=B** — el toggle dev vive dentro del `#if`, con lo que la condición de reapertura
de D-T6-4 se probó y no se disparó: **D-T6-4=A confirmada**, no invertida (sin auto-corrección
silenciosa). **D-SP1-3=B** — se migra el censo del productor, no los cuatro literales heredados; eran
catorce, y además faltaba un productor entero. **D-SP1-4=B** — los floaters de percusión son
diagnóstico y se excluyen por compilación sin id; darles id invertiría `GAMETEXT-NO-DEV-LABEL`.
**D-SP1-5=C** — el gate de log pasa a ser contrato de `GigManager` (`LogsEnabled` /
`VerboseLogsEnabled`, compiladas en toda build) en vez de una lectura del accesorio dev.
**D-SP1-6=B, diferida a TEXT-7** — un asset debería guardar un id, no texto.

**Lo que el lote enseñó, más allá de lo que arregló.**

1. **Un panel no es un fichero (F-SP1-1).** Las poblaciones 7 y 9 son dos ficheros que pintan dos
   filas de la misma pantalla. El censo que leyó el primero dio el panel por hecho. Cuarta recurrencia
   de F-T6-2, y la primera en que lo perdido es un productor y no una rama. El hábito corregido:
   enumerar los productores de la superficie **antes** de contar literales dentro de cada uno.
2. **Un BOM no sobrevive al editor; la pureza ASCII sí (F-SP1-2).** El barrido de bytes tras el
   arreglo mostró `nonASCII=0` con `BOM=False`: Unity se come el BOM al importar. El criterio de
   cierre pasa a ser `nonASCII=0`. Y F-T6-1 se cerró dos veces porque la primera se verificó el
   artefacto entregado, no el fichero en disco — de ahí el check de bytes al cierre (§8 de
   `SSoT_Game_Text.md`).
3. **Migrar no es sólo traducir (F-SP1-10).** «1 musicians silent» era una rama gramatical que faltaba
   y que el literal ocultaba. Partirla en one/many la hace inescribible.
4. **Un id es una promesa (D-SP1-4=B).** Dárselo a texto de desarrollo lo convierte en texto de
   jugador: entra en cobertura y hay que traducirlo. Por eso los floaters de percusión salen por
   compilación y no por glosario.
5. **Lo que queda no es texto olvidado, es una decisión de autoridad.** Poblaciones 8 y 10 son la
   misma pregunta hecha dos veces, y se escopan juntas a **TEXT-7** para no crear dos precedentes.
   Las etiquetas observadas (`Four Four (FourFour)`, `Fast (Fast)`) duplican el nombre del enum dentro
   del texto autorizado, que es exactamente lo que un id habría hecho imposible.

**Ficheros de código tocados.** `SongCompositionUI.cs` · `CompositionContextRowUI.cs` ·
`TrackHoverPanel.cs` · `CompositionStripDriver.cs` (sólo codificación) · `GameTextTemplateIds.cs` ·
`FloatingTextMidiListener.cs` · `GigManager.cs` · `HandController.cs` · `DeckManager.cs` ·
`CompositionSession.cs`. Prefab `TrackHoverPanel` (fondo + anchors).

**Abierto al cerrar.** **F-SP1-9** (Overload paga un loop que otra carta puede quedarse) →
`Design_Action_Economy_v1.md`. **F-SP1-13** (población 10) y **F-T6-9** (población 8) → TEXT-7, junto
con los seis `reason` de `CanApply` cuya superficie sigue sin clasificar. **F-T6-7**, **F-T6-4**,
**F-T6-5** siguen como estaban.

**Fingerprints.** Concepts `1bfbc3755e8ad348c3d5a6d4633f00ac4d90661e` (43 × 2) · Cards
`7012d4898044ef3e67c5bd2587be50786e31815b` (60 × 2, intacto por cuarto lote consecutivo) · Templates
`af11363bd984f5c43072520ae6ebd06a6fdd803c` (73 × 2). Golden C: 0 hunks.

**Documentos actualizados.** `systems/SSoT_Game_Text.md` (§1, §5, §7, §8, §9) ·
`SSoT_Card_System.md` (§10.1) · `SSoT_Dev_Mode.md` (§3 nota S5f corregida, **§6.1 nueva**) ·
`CURRENT_STATE.md` · `planning/Design_Action_Economy_v1.md` · `ssot_manifest.yaml` ·
`PK_Manifest.md` (v14) · `coverage-matrix.md`.

## 2026-09-14 — TEXT-6: el panel de canción deja de hablar inglés, el público explica lo que hace, y el censo de texto deja de darse por cerrado

**Tipo:** semántico + operativo + lifecycle. **Código, datos y doc-pass cerrados el 2026-09-14 en una
sola sesión.**

**Qué cambió.** TEXT-5 dejó dos deudas pequeñas: unos literales ingleses en el panel de canción
(F-T5-2) y unos cuerpos de habilidad genéricos (F-T5-1). TEXT-6 cerró las dos y encontró que **las dos
estaban mal contadas, y mal contadas de la misma manera**.

**El recuento importa más que el arreglo.** F-T5-1 decía «dos de siete cuerpos genéricos»; el export
del glosario mostró **siete de siete** — cuatro decían que el personaje va a infligir Stress y tres que
va a usar un movimiento especial, es decir, repetían el icono que tienen al lado y no añadían nada.
F-T5-2 decía tres literales; leer la función que construye el panel mostró **siete**, más uno excluido
en compilación. En ambos casos el recuento venía de una **muestra** — un vistazo a las entradas, una
captura de pantalla — y no del productor. La regla que queda registrada en `SSoT_Game_Text.md` §1:
**censar la función que compone la superficie, no el fotograma que se capturó**; un panel de hover
tiene estados (vacío, pendiente, con nivel, sin instrumento) que ninguna captura contiene a la vez.

**Qué dice ahora un cuerpo de habilidad (D-T6-1=C), y por qué las restricciones son mecánicas.** Gancho
de personaje **más** mecánica, **sin números** y **sin `<link=>`**. Sin números por dos razones: un
retuneo de balance no debe obligar a reescribir texto (el mismo argumento que hizo fragmentos las
descripciones de carta), y sobre todo porque **el número que se dibuja junto al icono es
`ActionList[0].ActionValue`** — el valor de la *primera* acción, que no siempre es el daño. `ab_heckle`
telegrafía `x1`, que son sus stacks de Expuesto, y luego pega 2 de Stress: un cuerpo que dijera «2 de
Stress» al lado de un `x1` haría que el panel se contradijese a sí mismo (**F-T6-5**, → AUD/PRES). Sin
links porque apilar un segundo panel sobre el de intención es decisión de TIP-1, y un lote de texto no
puede tomarla de refilón. **Los siete cuerpos se escribieron contra los `actionList` leídos de los
cinco assets de personaje**, no contra los nombres de habilidad: un nombre es etiqueta de desarrollo y
no describe nada de forma fiable. La tabla de acciones verificada queda en
`SSoT_Audience_and_Reactions.md` §7.1.

**Cuándo NO añadir un id (D-T6-3=B).** Había siete palabras que migrar. Seis se volvieron ids nuevos
`ui_track_*`; la séptima, el rótulo `Modifiers` del panel, **reutilizó `ui_card_detail_modifiers`**, el
id que el modal de detalle ya tenía para la misma palabra nombrando el mismo concepto. Crear
`ui_track_modifiers` habría sido la edición más barata y la equivocada: dos ids para un concepto
divergen en cuanto un traductor los rinde distinto, y **la cobertura no comprueba que dos ids
concuerden** — sólo que cada uno tenga texto en cada idioma. El criterio que decide no es el panel sino
el concepto: `Instrument:` sí recibió id propio, pese a vivir junto al `Style:` del modal, porque
ningún id existente nombraba un instrumento.

**Qué se queda en código y por qué no es un hueco.** El separador `" · "`, el `": "` tras un rótulo y
el `"-"` de ausencia son **puntuación**, no palabras: no cambian entre idiomas, y una plantilla cuyo
contenido entero es un signo de dos puntos es un pasivo de traducción, no un activo. El nombre de enum
`TrackRole` sigue bajo F-TXT4-2 → CARD-FACE-1. Y `Bundle:` se queda literal porque está dentro de
`#if ALWTTT_DEV` (**D-T6-4=A**): es un diagnóstico y no alcanza ninguna superficie de jugador — que es
además la razón exacta por la que la captura que abrió F-T5-2 podía mostrarlo: **era una build DEV**
(**F-T6-3**), y el criterio de idioma se juzga en build de jugador. Si esa línea pasa a conmutarse en
runtime en vez de excluirse en compilación, vuelve a ser superficie de jugador y necesita id: **D-T6-4
queda marcada para reabrirse** por el lote que haga ese cambio, no para mantenerse en silencio.

**Un fichero que compilaba por suerte (F-T6-1).** `TrackHoverPanel.cs` estaba en **Windows-1252 sin
BOM** y sus separadores eran el byte crudo `0xB7`. Sin BOM el compilador de C# intenta UTF-8, falla al
decodificar y cae a la página ANSI de la máquina: el significado del fichero dependía del **locale de
la máquina que compila**. En la máquina de desarrollo compilaba, que es precisamente por qué nadie lo
detectó. Transcodificado a UTF-8 con BOM y el separador escrito como escape `\u00B7`, de modo que el
**fuente queda ASCII** y la pregunta no puede reaparecer para este fichero. La elección del glifo tiene
además su propia restricción: el atlas SDF de LiberationSans lleva Latin-1, así que `·` (U+00B7)
renderiza y `—` (U+2014) dibujaría una caja de glifo ausente.

**Dos poblaciones nuevas, y una forma de fallo nueva.** El mapa de `SSoT_Game_Text.md` §1 pasa de seis
poblaciones a **ocho**, y **deja de declararse cerrado**:
- **Población 7 (RESUELTA)** — los literales del hover de pista, ahora `ui_track_*` en el glosario.
- **Población 8 (ABIERTA, F-T6-9)** — `CompositionFxConfigSO.FxEntry.label`: texto de jugador con una
  sola ranura de idioma, sin pestaña, sin CSV y sin cobertura. Es la forma exacta de la población 6
  antes de TEXT-5. Se registra **como fila abierta de la tabla y no como nota de lote**, porque una
  población que vive en las notas de un lote es una población que el siguiente censo vuelve a perder.
  Estado: **verdad de código, no observada**.
- **F-T6-8, que no es una población sino una forma de fallo** — tras resolver un `InstrumentEffect`,
  `SongCompositionUI` **reasigna `track.info`** a `"{styleBundle.name} - {instrumentName}"`. La fila
  muestra «BassCard_W2_Improv - Fingered Bass» mientras la minicard a dos centímetros muestra «Walking
  Bass». Es una **violación de `GAMETEXT-NO-DEV-LABEL` por dato, no por literal**: no se esquiva ningún
  registro de texto; simplemente se asigna contenido de desarrollo, *aguas abajo*, a un campo que
  alimenta una superficie de jugador. Ni el censo de literales de TXT-1 ni el censo de superficies de
  TEXT-6 podían verlo, porque no es un string en un fichero de UI ni un campo de texto en un SO: es una
  asignación. → TEXT-6b, y **no se parchea sin decidir antes qué debe mostrar la fila**.

**Un id compartido es seguro sólo mientras sus dueños coincidan (F-T6-4, D-T6-5=A).** `ab_tantrum` está
autorada por `Kid` y por `Kid-TestTaster` — compartir id es correcto (D-T5-5=A) — pero con **targets
distintos**: `AllMusicians` en uno y `AllAudienceCharacters` en el otro. Una entrada de glosario
describe por tanto dos mecánicas. TEXT-6 lo contuvo **en la redacción** (el cuerpo enuncia el efecto y
no su alcance) y **no tocó los assets**, porque cuál de los dos es el correcto es decisión de contenido.
La herramienta de sembrado reporta `SHARED` sobre el id, nunca sobre el comportamiento detrás de él.

**Lo que no se cerró, y se registra como tal por segunda vez.** El criterio heredado —*la build ES no
muestra inglés salvo nombres de enum*— **sigue sin cumplirse**, y vuelve a anotarse incumplido en vez
de declararse cerrado. La diferencia con TEXT-5 es que el resto ya no es una incógnita sino una
**lista**: F-T6-8, los cuatro literales que quedan en `SongCompositionUI` y en el listener de floaters,
y la población 8. Todo ello abre **TEXT-6b**.

**Verificación.** ST-T6-1..12 PASS salvo **ST-T6-3 / ST-T6-3R**, declaradas **no testeables** (la rama
de nivel de pista es inalcanzable porque la mecánica no existe): `ui_track_level` y
`ui_track_level_max` quedan autoradas, cubiertas y **vivas e inertes**, mismo criterio que ST-T5-5.
**Tercera desviación EN declarada** (los siete cuerpos), sobre el precedente D-TXT4-8 / D-T5-6; golden
C no las cubre porque sólo contiene texto de carta. **Fingerprints al cierre:** Concepts
`1bfbc3755e8ad348c3d5a6d4633f00ac4d90661e` (43 × 2) · Templates
`e26fead6736ef4c7ea69d75f8badc28c6f1bd6fb` (54 × 2) · Cards
`7012d4898044ef3e67c5bd2587be50786e31815b` (60 × 2, **intacto por tercer lote consecutivo** — la prueba
de que el lote movió lectores y no el registro). **Golden C: 0 hunks.**

**Documentos tocados.** `systems/SSoT_Game_Text.md` (reemplazo completo) · `systems/
SSoT_Audience_and_Reactions.md` §7 + §7.1 nueva + §11 · `systems/SSoT_Editor_Authoring_Tools.md` §20.2
· `coverage-matrix.md` · `CURRENT_STATE.md` · este fichero · `PK_Manifest.md` v13. **No tocado a
propósito:** `ssot_manifest.yaml` — F-T6-8 es una violación *por dato* de `GAMETEXT-NO-DEV-LABEL` tal
como está enunciada, no un motivo para reescribir la invariante.

---

## 2026-09-11 — TEXT-5: el texto de jugador se queda sin etiquetas de desarrollo, y aparece la sexta población

**Tipo:** **autoridad** (se promueve una invariante dura) + semántico + operativo + lifecycle.
**Código y datos cerrados 2026-09-11; doc-pass TEXT-5-DOC aplicado 2026-09-14.**

**Qué cambió.** TXT-4 montó el registro y migró tres poblaciones, pero dejó tres superficies leyendo
`CardDefinition.displayName`, una población entera fuera del censo y un separador decimal que no
obedecía al idioma. TEXT-5 cierra las cuatro cosas sin diseñar nada nuevo: aplica el patrón existente.

**La sexta población y por qué la clave es un id (D-T5-1a=A, D-T5-1=A).** Los nombres de habilidad y
los cuerpos de intención del público vivían en campos monolingües de SO de contenido. Ahora son
**entradas de concepto** en `ConceptGlossarySO`, keyed por un `abilityId` nuevo: el **nombre** de la
entrada es la cabecera del tooltip y la **descripción** es el cuerpo. Una entrada y no dos porque las
dos mitades no se muestran nunca por separado; partirlas habría creado un id cuyo único consumidor es
media ventana. La clave es el id y no el nombre por la razón que las poblaciones anteriores ya habían
demostrado: un nombre es contenido y se mueve con la escritura, un id es identidad. Y keyear por id
hace **legal** que dos personajes compartan habilidad (D-T5-5=A): una entrada, no dos copias libres de
divergir. El sembrador reporta el id repetido como `SHARED` y no como `DUPLICATE`, porque un aviso que
salta sobre contenido correcto es un aviso que la gente aprende a ignorar.

**El primer conjunto de cobertura que no se declara en código.** Las claves de estado vienen de assets
a través de un catálogo, los ids de keyword de un enum, los de plantilla de `GameTextTemplateIds.All`.
Los ids de habilidad **no existen en ningún sitio salvo como cadenas autoradas** dentro de
`AudienceCharacterData`, así que `AudienceAbilityTextIndex` recorre los assets para construir el
conjunto de cobertura. Consecuencia deliberada (D1=B del doc-pass): los SSoT dan el **recuento** y no
la lista, porque escribir los siete ids en un documento crearía un cuarto sitio que mantener
sincronizado, y el enumerador existe precisamente para que añadir un personaje añada su habilidad a la
cobertura sin editar nada. El agujero que ese diseño tiene que nombrar es el id **vacío** —no se puede
keyear— y por eso el enumerador emite el centinela `EMPTY:<asset>[i]` en vez de saltarse una fila que
no tiene id que reportar.

**El separador decimal no era lo que el hallazgo decía (D-T5-2=B).** F-TXT4-10 se tituló «separador
decimal de cultura invariante». Era falso: un `ToString("0.00")` sin proveedor usa **`CurrentCulture`**.
La diferencia importa y en la dirección mala — invariante al menos es determinista, mientras que
`CurrentCulture` hace que la línea dependa de la **máquina** que corre la build, de modo que el mismo
build español podía imprimir «× 1.00» en un ordenador y «× 1,00» en otro sin que el asset explicase
ninguno de los dos. `GameText.Number` formatea ahora con la `numberCulture` del glosario, con
invariante como *fallback* **explícito**; una cultura desconocida loguea un aviso y degrada, nunca
lanza, porque una cultura mal tecleada en un asset no puede tumbar un hover.

**Dos hogares de un literal (D-T5-3=A).** `"COMPOSITION"` estaba en `CardBase.typeTextField` **y** en
`CardDetailViewController.cardTypeText`; TXT-4 había contado uno. Los dos llaman ya a
`ui_card_type_composition` (plantillas 47 → 48). El literal duplicado es justamente el argumento a
favor de una lista de plantillas: dos hogares de una cadena colapsan en un id. En el mismo modal,
`Keywords[i].ToString()` pasa a `GameText.ConceptName` (D-T5-4=A) — era un nombre de enum en una
superficie que **ya tenía entrada obligatoria de glosario**, así que el modal decía «Tall» mientras el
hover decía «Alto».

**La invariante se promueve porque el código ya la cumple.** Con F-TXT4-3 cerrada no queda **ninguna**
superficie de jugador leyendo una etiqueta de desarrollo, que era la condición D-DOC-1=C. Se enuncia
sobre **superficies** y no sobre campos a propósito: los campos conservan lectores legítimos —nombre de
fichero de asset por `OnValidate`, listas de inspector, y `AudienceCharacterBase` logueando
`AbilityName` cuando falta un sprite—, así que un enunciado del tipo «ningún código lee `displayName`»
habría nacido falso, y una invariante dura que falla en cada ejecución entrena a su lector a saltarse
el hallazgo. Los nombres de enum quedan **fuera**: un enum en pantalla no es una etiqueta filtrada, es
un símbolo que falta (F-TXT4-2 → CARD-FACE-1). `GAMETEXT-RESOLUTION-ORDER` **no** se reescribe: gobierna
de dónde sale el *wording* de un concepto, mientras la nueva gobierna qué puede **leer** una superficie.
Dos reglas, dos modos de fallo.

**F-DOC4-1 cerrada de paso.** §6.2 de `SSoT_Card_System` decía seis specs y el directorio tenía siete.
La fila de `GrantBonusLoopSpec` está escrita con los datos que hacían falta y que un índice de rutas no
da: `type` JSON `"GrantBonusLoop"`, implementado en R5-d, **validado en runtime en R5-f**
(`ST-R5f-1..18`), autorado en `conito_overload`. Un índice de rutas detecta ausencias; no rellena filas.

**Hallazgo del doc-pass — F-T5-3, tres afirmaciones vencidas.** (1) `SSoT_Card_Authoring_Contracts`
§5.6c seguía afirmando que el generador LLM nunca emitiría `GrantBonusLoop`, cosa que **R5-e corrigió
el 2026-08-28**: mismo «seis donde hay siete» que F-DOC4-1, en otro documento y sin nota de
divergencia (D3=A). (2) `SSoT_Editor_Authoring_Tools` §20.7 listaba «cards and status effects have
exactly one language slot each» entre las **limitaciones conocidas**, falso desde TXT-3/TXT-4. (3) La
misma sección §20.8 contaba cinco poblaciones resueltas. Las tres corregidas aquí. **Lo que comparten:**
ninguna estaba en la sección que el lote que las invalidó editaba. Una lista de limitaciones y un
*caveat* de contrato son los últimos sitios que alguien relee cuando la limitación se levanta, y el
barrido que las encontró —un `grep` de frases de control sobre los trece documentos **después** de
aplicar los diffs— merece quedarse como paso de cierre de cualquier doc-pass.

**Pruebas.** Fingerprints de cierre: Concepts `7e22a03fa95f3c9f7d18ed93b86e1be826551f3f` (43 × 2) ·
Cards `7012d4898044ef3e67c5bd2587be50786e31815b` (60 × 2, **byte-idéntico a TXT-4**) · Templates
`feb4add82dfa4d478c7c6a48a744c1c895d43ca5` (48 × 2). Golden C: **0 hunks**. El fingerprint de Cards es
el dato que más vale: prueba que el lote movió **lectores** y no el registro. No sustituye a golden C
—uno cubre los nombres almacenados y el otro el texto **compuesto**— y por eso se toman los dos.
**ST-T5-1..12 PASS salvo ST-T5-5, DIFERIDO**: ninguna carta del catálogo lleva keyword, así que la
línea de keywords del modal está viva y vacía; se registra diferida y no «no aplica», porque «no
aplica» cerraría como verificado un camino que nadie ha ejercido. R1–R3 especificados, no ejecutados.

**Lo que NO se cumplió.** El criterio heredado era «la build ES no muestra inglés salvo nombres de
enum». **No se cumple**: el panel de canción muestra `Instrument:`, `bundle:` y `Modifiers:` en inglés,
y **no son enums** — son literales de C#, migrables con el patrón existente (**F-T5-2** → TEXT-6). Se
registra incumplido en vez de declararlo cerrado. **F-T5-1**: dos de las siete descripciones de
intención están escritas como frases genéricas — contenido, no plumbing.

**Documentos editados.** `ssot_manifest.yaml` · `SSoT_INDEX.md` · `systems/SSoT_Game_Text.md`
(reemplazo completo) · `systems/SSoT_Card_System.md` · `systems/SSoT_Audience_and_Reactions.md` ·
`systems/SSoT_Editor_Authoring_Tools.md` · `systems/SSoT_Card_Authoring_Contracts.md` ·
`CURRENT_STATE.md` · `coverage-matrix.md` · este fichero · `PK_Manifest.md` v12 ·
`planning/active/S5_DemoCutClose_Sub_Roadmap.md` · `Repo_Tree_Index.md` (regenerado, snapshot
2026-09-14 12:30, 473 ficheros).

---

## 2026-09-11 — TXT-4: el texto de carta deja de tener un solo idioma, y las descripciones se componen

**Tipo:** **autoridad** (el nombre de carta cambia de hogar) + semántico + operativo + lifecycle.

**Qué cambió.** Tras TXT-3 la build española tenía tooltips en español sobre caras de carta en
inglés, y las descripciones de efecto no existían como dato en ningún idioma: las fabricaba
`CardEffectDescriptionBuilder` concatenando frases inglesas. TXT-4 cierra las dos cosas con un solo
mecanismo. `ConceptGlossarySO` gana **dos listas nuevas** —`cardNames` (60 ids) y `templates` (47
ids)— junto a los 36 conceptos que ya tenía, cada una con pestaña propia, cobertura, paridad, CSV y
fingerprint.

**Por qué fragmentos y no frases (D-TXT4-3=b′).** Lo obvio habría sido almacenar una descripción
acabada por carta y por idioma. Se descartó porque ata el texto al **balance**: cambiar un spec de 2
a 3 obligaría a reeditar 60 celdas × N idiomas, y en la práctica eso significa que nadie cambia el
balance. Lo que se almacena son fragmentos con placeholders posicionales; el builder elige el
fragmento según el tipo de spec y rellena con los números del propio spec. El precio es que el
traductor nunca ve una frase entera, y por eso la paridad de placeholders se comprueba tan duro como
la de tags: un placeholder perdido borra un **número**, que es peor que perder un matiz.

**Por qué los nombres de carta son un MOVIMIENTO (D-TXT4-4).** `CardDefinition.displayName` no se
copia al glosario: cambia de contrato y pasa a **etiqueta de desarrollo** —inspector, logs, editor,
identificación de asset—, exactamente como `StatusEffectSO.displayName` en TXT-3, y con la misma
prohibición explícita de que ninguna superficie de jugador lo lea. El criterio no es estético:
mientras el mismo texto vive en dos sitios diverge en los dos sentidos sin que nada lo detecte, que
es lo que TUT-TXT-1c documentó (F-TT-3, F-TT-4) y lo que este proyecto ya no repite.

**O-TXT-3 cerrada (D-TXT4-2).** Diferida en TXT-1, reafirmada en TXT-2, arrastrada por TXT-3. TXT-4
tuvo por primera vez el caso completo —nombres, descripciones generadas y literales hardcodeados a la
vez, que es todo lo que un esquema por-SO no alcanza— y decidió: patrón propio.
`com.unity.localization` **verificado ausente**, lo que elimina la rama «quizá ya lo tenemos a
medias». Coste registrado: una migración futura convierte tres listas de una misma familia de asset.
Nuevo disparador de revisión: **tercer idioma o traductor externo real** — un segundo idioma nunca lo
fue, y eso es justo lo que tres aplazamientos fueron aprendiendo.

**Dos entradas, un registro.** `ConceptTooltipResolver` responde hovers; `GameText` responde todo lo
demás (nombre de carta, plantilla, y el nombre de un concepto dentro de una frase compuesta). Leen el
mismo asset desde el mismo asiento (`TooltipManager.conceptGlossary`) y lo leen **en tiempo de
llamada**. Partir la API no parte el registro: es lo que evita que una línea del desglose de Vibe
tenga que fingir un hover para obtener el nombre de un status, y por eso «Cautivado» dejó de ser un
segundo hogar de facto. Única excepción declarada: `GameText.SetEditorFallback`, envuelta en
`#if UNITY_EDITOR`, que no puede compilar en build y no es precedente.

**El sistema aprende a hablar con imágenes (D-TXT4-5/6/7).** Subconjunto de rich text declarado
`{sprite, color, b, i, u, size, link}`; **sin pasada de strip en runtime**, porque un fallo visible en
el editor es preferible a una divergencia silenciosa entre lo que el autor escribió y lo que se
envía. **Sprites por nombre, nunca por índice**: un atlas TMP renumera al reimportar, así que un
índice es una referencia que se redirige sola el día que alguien añade un glifo. **Un Sprite Asset
global** en TMP Settings en vez de uno por familia de texto, a cambio de un namespace plano que se
ordena por prefijo (`tt_` pista, `mod_` modificador, `mt_` medidor); la alternativa —fallbacks por
componente— convierte cada superficie de texto nueva en un paso de wiring. El modo de fallo en
runtime sigue siendo **inferido**: no existe atlas todavía, y ST-TXT4-13 queda diferido al primer
test real de CARD-FACE-1.

**Once hallazgos.** **F-TXT4-1** — el builder leía `StatusEffectSO.DisplayName` para la cara de la
carta: una violación silenciosa del invariante que TXT-3 escribió y no auditó. Sin deuda acumulada
(las 12 etiquetas coincidían con el glosario, probado por el diff A→B), pero «acertó por casualidad»
no es «era correcto». Regla que deja: una cesión de autoridad no está terminada hasta haber
enumerado los **lectores** del campo viejo, no sólo los escritores. **F-TXT4-4** — el log de import no
declaraba las columnas de idioma aplicadas, así que un CSV de un idioma importaba con log de éxito
completo; un mensaje de éxito que no dice qué cubrió es indistinguible de uno que cubrió la mitad.
**F-TXT4-5** — «a el objetivo» en cuatro cartas: las plantillas resuelven orden de argumentos, no
morfología, y la contención es que las frases `tgt_*` no empiecen por artículo definido. **F-TXT4-7**
— **sexta población de texto**: nombres de habilidad y cuerpos de intención del público, en campos
monolingües de SO de contenido. El censo de TXT-1 la perdió porque recorrió ficheros de código
buscando literales y esta población se autoriza como **dato**. **F-TXT4-8** — visibilidad e
interactividad de la barra de resistencia desacopladas: la barra se dibujaba y no recibía el puntero,
así que un tooltip existente era inalcanzable. **F-TXT4-11** — el apilado de paneles de
`TooltipManager` (F-BN-7) es exactamente la función que el canvas del público quiere; el defecto y la
funcionalidad son el mismo comportamiento visto desde dos superficies. Resto: **F-TXT4-2** (nombres
de enum, que no son cadenas y por tanto no los alcanza ningún registro de texto), **F-TXT4-3** (tres
lectores de la etiqueta de desarrollo), **F-TXT4-6**, **F-TXT4-9**, **F-TXT4-10**.

**Método de regresión.** Tres dumps completos del texto de carta en EN y ES
(`ALWTTT ▸ Text ▸ Dump Card Text`), diffeados por pares: A→B = 60 hunks, todos `name:`, con `name:`
igual a `devLabel:` en los 60 — es decir, el único cambio fue un campo que renderiza idéntico; B→C =
2 líneas, ambas la desviación declarada de D-TXT4-8. Es la prueba de que reescribir entero **cómo** se
produce el texto de carta no cambió el texto inglés.

**Fingerprints al cierre.** Concepts `6632813b43573214aa32fdfc5b5ae20680c24e8f` (36 × 2, intacto desde
TXT-3) · Cards `7012d4898044ef3e67c5bd2587be50786e31815b` (60 × 2) · Templates
`d6ffe2128873cc3ead794136fc5879650c6ecc80` (47 × 2).

**Smokes.** ST-TXT4-1..12 PASS. ST-TXT4-13 (sprite inline) y ST-TXT4-14 (línea de Indiferencia)
**diferidos con motivo**: no existe atlas de sprites y ningún contenido aplica el status.

**Documentación.** Aplicada en **TXT-4-DOC** (2026-09-11), sesión separada, doce documentos. Dos
decisiones de esa sesión merecen registro semántico: **`GAMETEXT-NO-DEV-LABEL` no se promueve a
invariante duro todavía** (D-DOC-1=C) porque tres superficies vivas lo violan y un invariante cacheado
que el código incumple entrena a su lector a ignorar el hallazgo — la promoción es criterio de cierre
de TEXT-5; y la **sexta población se documenta como censo, no como diseño** (D-DOC-2=A), porque
proponer su almacenamiento sin haber leído las clases sería promover planificación a autoridad viva.
Detalle en `CURRENT_STATE.md` §5.

---

## 2026-09-10 — TXT-3: el texto de jugador de estados y keywords se muda, y el orden de resolución se colapsa

**Tipo:** **autoridad** (el texto cambia de hogar; un invariante cacheado cambia de forma) + semántico
+ operativo + lifecycle.

**Qué cambió.** Los 12 estados y los 7 keywords tenían **una sola ranura de idioma**, así que en la
build española siete conceptos taggeados abrían tooltips en inglés (T-TAG-1). TXT-3 no les añade
ranuras: **mueve el texto** a `ConceptGlossarySO`, que ya era por idioma, ya tenía pestaña, CSV,
paridad y fingerprint. El glosario pasa de 17 a **36 ids**, importados por CSV y nunca pegados en C#.

**Por qué mover y no duplicar (D-TXT3-0=B).** Un campo `descriptionEs` en `StatusEffectSO` habría
metido la traducción dentro de un asset de gameplay y exigido tocar el script por cada idioma nuevo.
Y el precedente estaba fresco: TUT-TXT-1c documentó que con la copy en dos sitios los seeders y los
assets divergieron **en ambos sentidos** durante meses sin que nada lo detectara (F-TT-3, F-TT-4).
De ahí la restricción dura del lote: el texto no queda en los dos sitios ni un día.

**Qué le pasa a `StatusEffectSO` (D-TXT3-2=a, D-TXT3-3=a).** `description` **se elimina**;
`displayName` **se queda y cambia de contrato**. Se queda porque `OnValidate` deriva de él la
sugerencia de `statusKey` y el nombre del fichero (`StatusEffect_{DisplayName}_{EffectId}`): borrarlo
era un lote de tooling de assets disfrazado de lote de texto. Cambia de contrato porque ahora es una
**etiqueta de desarrollo** —fichero, logs, listas de editor— y el SSoT lo dice con esas palabras, que
es la única forma de que no vuelva a divergir en seis semanas. Efecto lateral bueno: traducir un
nombre visible ya no mueve un fichero en disco (P-TXT-2 rebajada). `description` se borra en vez de
dejarse vacío-deprecated porque los consumidores migran en el mismo runbook y una ranura vacía se
rellena sola.

**La invariante deja de ser el orden (D-TXT3-4=A).** TXT-2 resolvía estado → keyword → glosario, y su
invariante era *el orden*: el glosario iba último para no poder tapar un hogar existente. Con el
texto movido, la invariante es *un solo hogar*. No se conservó fallback de migración: con el
movimiento aplicado de forma atómica no hay a qué caer, y un fallback dormido es una invitación a
rellenar el campo que lee. **Política de fallo visible:** un id sin entrada resuelve al id crudo con
un warning por sesión, y **nunca** cae a `displayName` — eso lo devolvería a ser texto de jugador por
la puerta de atrás.

**La regla de la ventana se invierte, y por una razón mecánica.** El badge `DUPLICATE: status owns it`
marcaba como error que un id de glosario coincidiera con un `StatusKey`, y la corrección era borrar la
entrada del glosario. Desde TXT-3 ese solape es **obligatorio** y el **hueco** es el error. Se reporta
como bloque `COVERAGE` y no como badge de fila porque **un id que falta no tiene fila que badgear**:
un chequeo por fila habría sido invisible exactamente cuando importaba.

**Dónde vive el glosario activo (D-TXT3-5=A).** En `TooltipManager`, ocupando el asiento serializado
que tenía `SpecialKeywordData`. Es un campo y una propiedad: `ShowTooltip` y `HideTooltip` no se
tocan, así que **TIP-1 sigue abierta e intacta** — misma disciplina que D-TAG-5=D en TXT-2. La
alternativa (`GameTextSettingsSO` nuevo) creaba un asset y un segundo punto de asignación para el
mismo dato. `SpecialKeywordData` se retira entera (D-TXT3-8): sin `contentText` era una lista de
valores de enum sin dato, y la identidad del keyword ya es el enum.

**El consumidor que casi se escapa (F-TXT-3-1).** El censo de apertura buscó consumidores de
*tooltip* y encontró tres. El cuarto, `SensoryFtPresentation.TryBuildStatusAppliedFt`, lee un
**nombre** para pintar `+{NOMBRE}` sobre el personaje: en ES habría dibujado «+COMPOSURE» bajo un
tooltip que decía «Compostura». Apareció al cerrar, no al abrir. **Regla que deja:** al mover una
población de texto, censar por *campo leído*, no por tipo de superficie. Resuelto por **D-TXT3-9=A**
—la resolución vive dentro de `SensoryFtPresentation`, no en el adaptador, porque el trabajo declarado
de esa clase es decidir texto y color en un solo sitio (D-S2-7=A)—. **D-WINK-6=B no se revierte:** el
texto sigue derivado, sin campo autorable; sólo cambia el registro de origen. El color sigue saliendo
de `IsBuff`, que es semántica de gameplay, y la puerta `DeltaStacks > 0` (ST-W7) no se toca.

**Hallazgos.** **F-TXT-3-1** (cuarto consumidor, cerrada en el paso 11) · **F-TXT-3-4**
(`ALWTTTProjectRegistriesSO` sostenía la referencia sin consumir texto; la precondición-grep lo
atrapó **con el compilador roto**, un paso más tarde de lo que debía) · **F-TXT-3-5** (nombre y
descripción de carta; la descripción **no existe como dato** ⇒ TXT-4 no puede reutilizar este
movimiento) · **F-TXT-3-6** (los keywords no llegan a la cara de la carta: densidad, no idioma ⇒
CARD-FACE-1, con dependencia de TIP-1) · **F-TXT-2-1 censada** con sus 13 literales exactos.

**Verificación.** ST-TXT3-1..12 PASS, incluidas tres regresiones: los logs de gameplay conservan el
nombre del status (`displayName` sigue sirviendo de etiqueta), no hay NRE ni paneles huérfanos al
salir al menú, y la puerta de delta negativo sigue sin dibujar floater. Round-trip CSV limpio:
fingerprint `6632813b43573214aa32fdfc5b5ae20680c24e8f`, 36 ids × 2 idiomas.

**Pendiente declarado.** **TXT-3b**: `TutorialOverlayView` sigue llamando al constructor `[Obsolete]`
y `TutorialController` sigue con `conceptStatusCatalogues`; compila con un `CS0618` a propósito.
Cerrarlo cierra además **R-1**, que es el riesgo real que deja el lote: nada sincroniza el idioma de
los dos glosarios asignados por inspector, y cruzarlos reproduce el síntoma que TXT-3 eliminó.

**Autoridad.** `systems/SSoT_Game_Text.md` §1/§3/§5/§6/§9 · `systems/SSoT_Status_Effects.md` §3.3 ·
`systems/SSoT_Card_System.md` §3.3/§10.2 · `systems/SSoT_Editor_Authoring_Tools.md` §20.2/§20.4/§20.11 ·
`ssot_manifest.yaml` (`GAMETEXT-RESOLUTION-ORDER`).

---

## 2026-09-10 — TXT-2: lenguaje de tags de conceptos, y el texto mecánico al mínimo

**Tipo:** semántico + operativo + **autoridad** (documento nuevo) + lifecycle.

**Qué cambió.** El texto de jugador puede ahora **señalar** un concepto sin definirlo:
`<link=gig>concierto</link>` se pinta en color de concepto, subrayado, y abre el tooltip de ese
concepto al pasar el cursor. Cuatro ficheros nuevos —`ConceptGlossarySO`, `ConceptTooltipResolver`,
`ConceptTagRenderer`, `ConceptGlossaryTextTable`— más ediciones en `TutorialOverlayView`,
`TutorialController`, `TutorialTextTable` y `GameTextWindow`. Los 24 ids de `mechanicText` de gig 1
y jam reescritos y taggeados en EN + ES: **2 283 → 1 607 palabras (−30 %)**.

**La decisión que sostiene el lote (D-TAG-2=C).** Ya existían dos fuentes de significado de
concepto y el lote no debía crear una tercera. La salida no fue evitar el registro nuevo, sino
**ordenarlo**: `ConceptTooltipResolver` consulta estado (`StatusEffectSO` por `StatusKey`) →
keyword (`SpecialKeywordData` por nombre de enum) → glosario (`ConceptGlossarySO` por id), primero
que acierte gana. El glosario va **último**, así que sólo puede poseer ids que nadie más posee, y si
alguien duplica un id la ventana lo marca (`DUPLICATE: … owns it`) en vez de que el texto se pudra en
silencio. La invariante es el orden, no el registro.

**Sintaxis (D-TAG-1=A′).** `<link=id>` nativo de TMP en el asset, decorado en **un solo punto**
(`ConceptTagRenderer.Decorate`) después de resolver `{$token}`. Una superficie que no decore pinta
texto plano, nunca corchetes literales: el modo de fallo de una sintaxis propia sin preprocesador.

**Hover sin tocar TIP-1 (D-TAG-5=D).** `FindIntersectingLink` sobre la geometría del link (sin
raycast, así que los gates del tutorial son irrelevantes) y, por cada cambio de link, un `Hide`
seguido de un solo `Show` **sin transform**. Eso deja F-BN-7 (apilado por llamada) y F-BN-8
(proyección de ancla estática) fuera de alcance sin modificar `TooltipManager` ni
`TooltipController`. **TIP-1 sigue abierta e intacta.**

**Autoridad nueva (D-TAG-9=A).** `systems/SSoT_Game_Text.md`: dueño del *fontanería* del texto de
jugador —qué población guarda qué, sintaxis de tags, orden de resolución, contrato de hover, paridad,
CSV— y explícitamente **no** dueño de lo que significa ningún concepto. Alta en `SSoT_INDEX.md`,
`ssot_manifest.yaml` (3 invariantes duras) y `coverage-matrix.md`.

**Hallazgos.** **F-TXT-2-1** — el texto de jugador vive en **cinco** poblaciones, no tres: la quinta
son literales en español dentro de `AudienceCharacterCanvas`, inalcanzables por herramienta e
invisibles a cualquier chequeo de paridad. **T-TAG-1** — estados y keywords tienen una sola ranura de
idioma, así que 7 de los 24 conceptos muestran tooltip en inglés dentro del tutorial español;
aceptado para playtest (D-TAG-10=A) y resuelto por TXT-3. **D-TAG-8=A aplicada** — el canvas de
tooltips estaba por debajo del overlay del tutorial y el tooltip salía detrás del bocadillo; subido.

**O-TXT-3 reafirmada con el caso que esperaba.** TXT-1 difirió la decisión de localización hasta "la
primera categoría que necesite un segundo idioma". TXT-2 fue esa categoría y la respuesta tomada fue
seguir con catálogos propios (D-TAG-2b=(i)): reutiliza todo lo de TXT-1, pero encarece una migración
futura a dos categorías en vez de una. Registrado, no escondido.

**Verificación.** ST-TAG-1..10 + regresión PASS (2026-09-10). Round-trip CSV limpio con tags
(fingerprint idéntico). Paridad verde incluida la de tags. `StatusKey` de `flow` y `composure`
verificados contra los assets, cerrando el riesgo R2 de apertura.

**Docs tocados:** `systems/SSoT_Game_Text.md` (nuevo) · `SSoT_INDEX.md` · `ssot_manifest.yaml` ·
`coverage-matrix.md` · `systems/SSoT_Editor_Authoring_Tools.md` (§20.2, §20.4, §20.8, **§20.11
nueva**) · `planning/active/Design_Tutorial_System_v0_3.md` (§5A.5 + **§5A.6 nueva**) ·
`systems/SSoT_Status_Effects.md` (§3.3) · `systems/SSoT_Card_System.md` (§10.2) · `CURRENT_STATE.md`
(§1, §4, §5) · `PK_Manifest.md` (v9) · `planning/active/S5_DemoCutClose_Sub_Roadmap.md`.

---

## 2026-09-09 — TUT-TXT-1 / TUT-TXT-1c: texto mecánico plano, y la copy del tutorial sale del C#

**Qué cambió de concepto.** Dos cosas, en este orden. (1) Cada diálogo del tutorial puede llevar,
además de su copy con voz, una **explicación mecánica plana** por idioma. (2) La copy de jugador del
tutorial pasa a tener **un solo hogar**: los `.asset`. Lo segundo no es limpieza: es el cierre de una
divergencia real y ya materializada.

### TUT-TXT-1 — `mechanicText`

- **D-TT-1=A** — campo `mechanicText` en `TutorialDialogSO`, uno por catálogo de idioma. Se rechazó
  `mechanicTextEn`/`mechanicTextEs`, que era lo pedido literalmente: mete el idioma dentro del SO y
  contradice **D2=B** de TXT-1, con lo que el campo sería el único que la ventana tendría que tratar
  aparte. Reversión de una petición, registrada explícitamente.
- **D-TT-2=A** — `TutorialController.showMechanicText` entrega al overlay un `pagesOverride` de una
  sola página. `TutorialOverlayView.Show` gana un parámetro opcional y resuelve `{$token}` sobre
  `pagesOverride ?? dialog.Pages`, de modo que hay **un único camino de presentación con una fuente
  opcional**, no dos caminos que puedan divergir. Se descartó que `Pages` devolviera el texto
  mecánico bajo un flag: escondería estado global en una clase de datos.
- **D-TT-5=A** — una página; título, retrato, spotlight (resuelto de `highlightKey`), gates, cola por
  prioridad y `firedDialogs` no se ven afectados. Id sin texto ⇒ fallback a páginas.
- **D-TT-3=B** — 24 ids (gig 1 + jam) escritos en EN/ES. Los 10 reactivos anclados a personaje de
  gigs 2+ quedan para **TUT-TXT-1b**; `tut_read_the_room` espera además a tener trigger (O5).
- **D-TT-4=A** — fila `mechanicText` en `GameTextWindow` y en el CSV; celda vacía = **sin opinión**;
  escritura sólo por diferencia (contrato de round-trip intacto); `Fingerprint` la incluye — **los
  fingerprints previos al 2026-09-09 dejan de ser comparables**, por diseño. Badges nuevos
  `NO MECHANIC <lang>` y `MECHANIC TOKENS differ`; el primero marca **sólo asimetría** EN/ES, porque
  marcar los 34 vacíos habría dejado inservible el filtro *Only issues* el mismo día de añadirlo.
- Sin setters públicos nuevos en los SO: se escribe por `SerializedObject` (invariante de TXT-1).
- **ST-TT-1..8 PASS.**

### TUT-TXT-1c — D-TT-6=C: los seeders pierden el texto

- **D-TXT-3 queda REVERTIDA.** TXT-1 la había cerrado como «los seeders siguen vivos como semilla de
  emergencia» *con su copy*. La evidencia que la invalida: con el texto en dos sitios, C# y assets
  divergieron **en ambos sentidos** sin que nada avisara. **F-TT-3** — el de-dash de TUT-R3 llegó al
  C# y nunca a los assets. **F-TT-4** — el asset de `tut_first_reward_choice` se quedó en copy
  anterior a S5h mientras el seeder llevaba la nueva. La paridad no podía verlo: compara conjuntos de
  ids, no texto.
- **Forma del cambio.** `TutorialDialogCatalogSO` pasa de 6 seeders con literales a **2 de
  estructura** sobre una tabla única de 34 ids — estructura verificada **idéntica en EN y ES**, de
  ahí que baste una tabla. `Add()` crea el asset si falta (`EditorSeed`, ahora su único uso legítimo)
  y, si existe, llama al nuevo **`TutorialDialogSO.EditorSeedStructure`**, que sólo escribe id,
  prioridad, categoría y `highlightKey`. Se descartó dejar `EditorSeed` con strings vacíos: habría
  convertido el seeder en un **borrador** de copy, peor que el estado previo.
- **`BeginSeed` / `dialogs.Clear()` retirados.** Los tres seeders demo-cut vaciaban la lista: un clic
  la dejaba en 3 entradas de 34. Ningún menú del asset puede ya encogerla.
- **Orden obligatorio del lote:** rescatar la copy por import **antes** de borrar los literales. Para
  tres diálogos, la única versión buena del árbol de trabajo vivía en el C#.
- **D-TT-7=A** — el CSV de recuperación vive en `Assets/Resources/Data/Tutorial/`, con nombre fijo.
  Coste aceptado: entra en el build como `TextAsset` inerte; nada lo lee (**D-TXT-1** intacta).
- La paridad (`CanonicalTriggerIds`, `ComputeParity`, `ReservedUnauthored`, el `[MenuItem]`) **no se
  tocó**: es por reflexión sobre ids y no depende del texto.
- **ST-TT-9..14 PASS**, incluido **ST-TT-13**: borrar un asset, re-sembrar estructura, importar el
  CSV, diálogo completo. Esa es la prueba de que la ruta de recuperación existe sin copy en C#.

### Ficheros
`TutorialDialogSO.cs` (campo + accesores + `EditorSeedStructure`) · `GameTextCsv.cs`
(`FieldMechanic`) · `TutorialTextTable.cs` (celda, export, import, fingerprint, badges) ·
`GameTextWindow.cs` (campo `M`, búsqueda) · `TutorialOverlayView.cs` (`pagesOverride`) ·
`TutorialController.cs` (toggle + `ResolveBodyPages` + dos call-sites) ·
`TutorialDialogCatalogSO.cs` (**reemplazo completo**, 470 → 299 líneas).

### Hogares
`systems/SSoT_Editor_Authoring_Tools.md` §20.9 / §20.10 · `planning/active/Design_Tutorial_System_v0_3.md`
§5A.1 / §5A.3 / §5A.5 · `CURRENT_STATE.md` §1/§2/§4.

### Abiertas
**O-TT-1** (retrato en modo plano) · **F-TT-2** (copy con voz vs código en `tut_musician_breakdown`,
con Shaken sin aplicar en runtime) · **F-TT-5** (retiradas del PK registradas y no ejecutadas) ·
**TUT-TXT-1b** · **TXT-2** (lenguaje de tags de conceptos + condensación).


## 2026-09-09 — BIGNUM-1: legibilidad del Vibe (número grande + número por enemigo)

**Tipo:** semántico de presentación (§10 nueva en `Design_Vibe_Telegraph_v0_1`, §12.1 nueva en
`SSoT_Gig_Combat_Core`) + **autoridad** (la política de barras S5e-ext gana su primer hogar) +
referencia (hogar de código de §6.1) + operativo (CURRENT_STATE, coverage, PK) + lifecycle
(dos lotes derivados abiertos). Documentación aplicada en el lote **BIGNUM-1-DOC** (2026-09-09);
el código cerró el mismo día tras seis riders.

**Qué NO cambió, y es la premisa del lote.** La matemática. `SSoT_Scoring_and_Meters` §6 está
intacta y el total de Vibe aplicado en el song end es idéntico al de antes (regresión **ST-BN-1
PASS**). Todo lo que sigue es presentación de cifras que ya se calculaban, más una que se
calculaba mal por omisión (la proyección ignoraba Captivated, **F-BN-3**).

**Qué cambió de significado.**
- **La forma del gate único** (`SSoT_Audience_and_Reactions` §5.3, D-BN-6=A). "Un solo gate" pasa
  a materializarse en dos métodos: `PreviewIncomingVibe` calcula sin tocar estado y devuelve un
  `IncomingVibePreview`; `ApplyIncomingVibe` lo llama y aplica. El invariante no se relaja — se
  refuerza: la superficie que enseña el número al jugador **es** la que lo calcula, así que una
  copia del gate en la UI queda prohibida por construcción (D-BN-0). La única asimetría deliberada
  es que el preview lee ambos estados incluso con `incoming <= 0`, para poder explicar por qué un
  cero es cero.
- **Captivated** (`SSoT_Status_Effects` §5.8): se computa en el preview y se aplica en el apply.
  Consecuencia de jugabilidad, no sólo de código: la amplificación es **visible antes** de que
  acabe la canción.
- **§6.1 tiene hogar de código** (`SSoT_Scoring_and_Meters`, D-BN-10=A): `GigManager.ComputeLPart`,
  llamado por el song end y por la proyección. Antes estaba escrita dos veces (**F-BN-4**);
  coincidían, pero con un desglose visible en pantalla cualquier divergencia futura sería una
  mentira observable.
- **La política de barras S5e-ext** ("llena ⇒ oculta") se enmienda a "llena **y sin predicción** ⇒
  oculta" (D-BN-17=A) y, al hacerlo, **gana su primer hogar de autoridad** en
  `SSoT_Gig_Combat_Core` §12.1: hasta hoy sólo existía en una fila de `CURRENT_STATE` y en la
  entrada de changelog del 2026-07-02. Esto convierte la edición en un cambio de **autoridad**,
  no en una nota operativa.
- **PRES-1 gana una excepción acotada** (D-BN-15): la barra de resistencia tiene hover propio, de
  la misma clase que los tooltips de los iconos de status. Limitación conocida y aceptada: pasar
  de la barra al cuerpo sin salir del personaje no devuelve el tooltip compuesto hasta re-entrar.

**Por qué así y no de la forma obvia.**
- **Magnitud relativa, no umbrales fijos** (D-BN-4). El tamaño y el color del número grande se
  miden contra el público: `ratio = (L+SFX) / MaxVibe medio de los no convencidos`. Una rampa fija
  pintaría igual un 25 que en gig 1 es enorme y en gig 3 es un arañazo.
- **El número por enemigo es la cadena completa, no la base** (D-BN-8=B). Enseñar la base habría
  sido más barato y habría mentido en cuanto un gusto o un status entrara en juego.
- **El fantasma es superficie propia** (D-BN-16=A): `showVibeProjectedNumbers` apaga el texto `-N`,
  no el segmento. Apagar el número para reducir ruido debe dejar la barra legible; si el toggle se
  llevara ambos, apagarlo destruiría justo la información que el segmento existe para dar.
- **Color propio para el fantasma** (**F-BN-6**): el mismo rojo a menos alfa se probó y no se
  distinguía del relleno.

**Reversiones — se registran, no se borran.**
- **D-BN-9=A construida y REVERTIDA por observación.** El desglose se compuso primero dentro del
  tooltip existente del personaje, para respetar PRES-1. Se envió, se miró y se retiró: status +
  intención + gustos + Vibe en una columna era ilegible y el bloque que importaba quedaba abajo.
  Queda escrito en `Design_Vibe_Telegraph_v0_1` §10.3 para que no se vuelva a proponer.
- **D-BN-18 B → B′ → B″.** Mover el número (B) era la cola meneando al perro; un anchor world-space
  asignado a mano (B′) es **imposible** por **F-BN-9**. Vive B″: anchor creado en runtime.

**Hallazgos.**
- **F-BN-2** — `GigPresentationSO` tenía dos toggles sin documentar. Corregido en §12.1.
- **F-BN-3** — la proyección aplicaba Flow y SFX pero no Captivated.
- **F-BN-4** — §6.1 escrita dos veces.
- **F-BN-5** → **BEAT-1**. `IBeatGridListener` se registra y **no recibe eventos** en la escena de
  gig; `OnTempoChanged` tampoco. El único consumidor previo tenía el cuerpo comentado y
  `BeatPulseIndicator` no estaba en escena: la ruta nunca se había ejercitado. El fallo es viejo;
  lo nuevo es el primer consumidor que lo nota. Deuda declarada, con respaldo por temporizador
  (D-BN-3b=B) y empuje de tempo (D-BN-3c) — una sola fuente de pulso, no dos.
- **F-BN-6** — el fantasma necesita color propio.
- **F-BN-7 / F-BN-8** → **TIP-1**. `ShowTooltip` apila paneles si no se llama antes a `HideTooltip`;
  la rama de objetivo estático de `TooltipController` proyecta por `Camera.main` y por tanto exige
  transform en world-space, así que un anchor bajo canvas Overlay acaba clampeado en una esquina.
- **F-BN-9** — `GigCanvas` vive en la escena persistente **ALWTTTCore** (aditiva vía `CoreLoader`):
  **ninguna** referencia suya a un objeto de la escena de gig es serializable. Restricción general
  de cualquier trabajo sobre GigCanvas, no una rareza de tooltips.
- **F-BN-0 — cerrada.** `AudienceCharacterStats.cs` está en `Assets/Scripts/Characters/`. La
  contradicción venía de leer un encabezado de agrupación de `PK_Manifest` §B.2 como ruta de repo;
  esos encabezados son etiquetas de área (`Characters/Actions | Cards/CardActions` abarca dos
  carpetas). Nota correctiva escrita en §B.2.

**D-BN-5 — verificación, no edición.** El diálogo 90 del tutorial se comprobó contra el catálogo y
**no requiere cambio**: su copia no referencia la posición ni el tamaño de ninguna cifra. Se
registra la verificación para que no se rehaga.

**Smokes.** **ST-BN-1..17 PASS** — ST-BN-13..16 se corrieron el 2026-09-09, después del cierre de
código y antes de esta pasada documental. ST-BN-11c/e′/f′/g/h PASS. Deuda de registro menor: la
especificación paso-a-paso de ST-BN-13..16 no se conservó fuera de la sesión de código; el
resultado sí está registrado en `coverage-matrix.md`.

**Verificaciones documentales resueltas en BIGNUM-1-DOC.** (a) El pipeline de tooltips **no**
recibe hogar en `SSoT_Editor_Authoring_Tools` — ese SSoT gobierna herramientas de editor y el
pipeline es UI de runtime; F-BN-7/F-BN-8 quedan en `CURRENT_STATE` §4 y la decisión de hogar se
pliega a **D-SENSORY-HOME**/TIP-1. Esto **revierte explícitamente** la propuesta de
`BIGNUM-1_Doc_Package.md` §8. (b) La política S5e-ext no tenía sección que enmendar; la enmienda
crea su hogar (arriba).

**Documentos editados (BIGNUM-1-DOC):** `planning/Design_Vibe_Telegraph_v0_1.md` ·
`systems/SSoT_Gig_Combat_Core.md` · `systems/SSoT_Audience_and_Reactions.md` ·
`systems/SSoT_Status_Effects.md` · `systems/SSoT_Scoring_and_Meters.md` · `CURRENT_STATE.md` ·
`changelog-ssot.md` · `coverage-matrix.md` · `PK_Manifest.md`. **Sin cambios** en `SSoT_INDEX.md`
ni en `ssot_manifest.yaml`: no nace documento gobernado nuevo y `Design_Vibe_Telegraph_v0_1` sigue
siendo `planning` — la matemática no se ha movido de `SSoT_Scoring_and_Meters`.

**Refrescos ajenos que este lote NO cierra:** `StatusEffectContainer.cs` (la copia del PK publica
`StatusAppliedEvent` con 3 argumentos, el código real pasa 4) y la D5 de AMW-1 (`characterId`
duplicado), devuelta a **AMW-2** con el resultado negativo de F-GEW-4.

---

## 2026-09-06 — GEW-1: autoría de encuentros (`GigEncounterWizard`)

**Tipo:** operativo + **estructural** (§22 nueva en `SSoT_Editor_Authoring_Tools`, filas en §3/§13,
fila de coverage) + **autoridad** (una edición de `ssot_manifest.yaml`) + lifecycle (PK, democión
de dos docs de requisitos).
Editor-only: ningún cambio de runtime, ningún smoke de gameplay (exención por tooling); las
regresiones R1 (auto-launch del demo) y R2 (gig por picker) son la guarda de esa exención y van
verdes.

**Qué cambió de significado.** La autoría de `GigEncounterSO` pasa de "un asset a la vez en el
Inspector" a tener superficie propia con vista de conjunto. Lo que **no** cambia, y es la decisión
que sostiene el lote: la ventana **no puntúa dificultad** (D-GEW-SIM). La semántica del encuentro
sigue en `SSoT_Gig_Encounter.md`; §22 gobierna la herramienta. Un estimador de dureza habría sido
una segunda implementación de reglas que viven en `GigManager` y en `ResolveLoopEffect` — el mismo
argumento de AMW-1, un nivel por encima.

**Código.** Un fichero nuevo: `Assets/Scripts/Encounters/Editor/GigEncounterWizard.cs`, namespace
`ALWTTT.Encounters.Editor` (D-GEW-1=A). Nada más.

**Por qué así y no de la forma obvia:**
- **Ventana propia, no una pestaña del `AudienceMemberWizard`** (D-GEW-3=A). El argumento a favor
  de la pestaña era real —público y encuentro se autoran juntos— pero §19 ya registró lo que pasa
  cuando una superficie de dominio absorbe a la vecina, y la pestaña habría puesto el namespace
  `ALWTTT.Characters.Editor` a gobernar encuentros. El cross-link por `OpenAndSelect` cubre el caso
  de uso sin el acoplamiento; de paso, ese punto de entrada creado en AMW-1 deja de estar muerto.
- **Dos flags explícitos en vez de una columna de usos** (D-GEW-7=A). §21.7 escanea dependencias y
  cuenta assets referenciantes, que era lo correcto allí: cualquier tipo puede referenciar a un
  enemigo. Aquí sólo dos lo hacen —`GigSetupRosterSO.AvailableEncounters` y
  `DemoLaunchConfigSO.encounter`— y significan cosas distintas para quien diseña: "seleccionable en
  el picker" y "éste es el gig del demo". Un `2` las habría mezclado. Desvío declarado de §18.6.
- **La multiplicidad se muestra, no se colapsa** (D-GEW-8=A). Al abrir el lote se planteó
  imitar la ceguera del picker, con el argumento de que mostrar algo que el juego no honra es peor
  que no mostrarlo. Con `GigEncounterSO.cs` delante, la premisa resultó **falsa**:
  `BuildRuntime(null)` copia la lista horneada literalmente, así que los duplicados **sí** se honran
  en el camino por defecto —el del demo y el del futuro ladder— y sólo se pierden si el jugador
  personaliza. Colapsarlos habría ocultado el comportamiento normal en favor de la excepción. Se
  muestran, con badge informativo que nombra la excepción.
- **La validación de roster se apaga si no hay exactamente un roster** (D-GEW-5=A). Con cero o con
  varios `GigSetupRosterSO`, "FUERA DEL ROSTER" y `MaxAudienceCount` no tienen respuesta única.
  Elegir uno por orden de `FindAssets` habría producido badges que parecen verdad y no lo son; la
  ventana prefiere un banner que dice qué está apagado y por qué.
- **Todas las derivadas se leen del stream serializado**, como en §21: evita depender de accesores
  que quizá no existan, y convierte un renombrado de campo en un banner rojo con el nombre en vez
  de en una columna de ceros silenciosos.
- **Los cambios estructurales de la lista de público abortan el frame** (`ExitGUI`) y el elemento
  nuevo se anula explícitamente, porque `arraySize++` copia el anterior — aquí eso habría duplicado
  un arquetipo en silencio, que es justo el dato que el lote existe para hacer visible.

**Verdad de código resuelta en el lote (NV de apertura).** `GigEncounterSO` serializa seis campos
(`targetVenueType`, `displayName`, `audienceMemberList`, `numberOfSongs`, `fansOnWin`,
`cohesionPenaltyOnLoss`) y expone getters de sólo lectura; `BuildRuntime(audienceOverride)` con
override nulo copia la lista horneada. `GigSetupRosterSO` y `DemoLaunchConfigSO` son los dos únicos
referenciantes.

**Hallazgos registrados (no corregidos aquí):**
- **F-GEW-1** — el SO implementa 6 de los 8 campos de intención de `SSoT_Gig_Encounter` §4. No hay
  `difficultyTier`, así que la ventana muestra `Venue` donde iría la columna de tier. §4 declara que
  no fija una struct, luego es hueco de contenido, no drift. §4 gana ahora un párrafo de forma
  implementada.
- **F-GEW-2** — §7.5 afirma que las song-shape values quedan "content-baked on … encounter assets
  respectively". El asset **no** tiene `partsPerSong` ni `loopsPerPart`. La frase queda marcada como
  no verificada en su propio sitio; dueño: el próximo lote que toque forma de canción.
- **F-GEW-3** — `EncounterData` (contenedor del mapa de sectores) guarda listas **inline** de
  `GigEncounter`, la clase de runtime serializada directamente, no referencias a
  `GigEncounterSO`. **Dos representaciones de encuentro coexisten.** Si esa ruta sigue viva es NV.
  Es una pregunta de "un concepto, una autoridad" para el lote de mapa/ladder, no de GEW-1.
- **F-GEW-4** — ninguno de los seis ficheros leídos usa `AudienceCharacterData.characterId`
  (`DemoLaunchConfigSO` lee el `CharacterId` **del músico**, para la etiqueta del mazo). **D5 de
  AMW-1 vuelve a AMW-2 con resultado negativo**, que es más de lo que tenía: ahora se sabe dónde
  *no* está el lector.
- **F-GEW-5** — el camino del demo sobreescribe `numberOfSongs`
  (`overrideRequiredSongCount = true`). La ventana edita el campo y **imprime la sobreescritura al
  lado**; no afirma que el picker lo consuma, porque no se leyó `GigSetupController`.

**Deuda cerrada.** La 8ª edición de `DocApply_AMW-1.md` —el banner de supersesión en
`Design_AudienceMemberWizard_Requirements_v0_1.md`, que DOC-APPLY-4 no pudo aplicar por ausencia del
fichero— se aplica aquí (D-GEW-9). `DocApply_AMW-1.md` queda libre para retirarse del PK sin declarar
pérdida. **F-DA4-1** (la celda del tutorial en `coverage-matrix.md` que se contradecía a sí misma:
v0_3 arriba, v0_2 abajo) se corrige también aquí (D-GEW-10=A): era una línea, ya diagnosticada, en un
fichero que el lote abría de todos modos.

**Verificación.** V1–V9 (inventario contrastado contra el export JSON de AMW-1, roster, persistencia
+ `git diff` acotado, edición estructural con Undo, tope de aforo, cross-link, creación por plantilla,
filtros, export) + R1 (auto-launch del demo) y R2 (picker) — todos PASS.

**Lifecycle.** `Design_GigEncounterWizard_Requirements_v0_1.md` queda consumido: su autoridad pasa a
§22 y el documento se archiva con banner de supersesión, igual que su hermano de AMW-1.

**Refresco ajeno que este lote NO cierra:** `StatusEffectContainer.cs` (WINK-1 — la copia del PK
publica `StatusAppliedEvent` con 3 argumentos; el código real pasa 4).

---

## 2026-09-05 — DOC-APPLY-4: los tres paquetes de doc diffs del PK, resueltos

**Tipo:** lifecycle + operativo + **autoridad** (tres ediciones de `ssot_manifest.yaml`). Sin
código, sin assets, sin smokes de gameplay — exención explícita: el lote no toca runtime.

Precedentes: DOC-APPLY-2 (de donde sale el orden cronológico estricto) y DOC-APPLY-3 (tres
paquetes en una pasada). Aquí los tres paquetes que quedaban en el PK se resuelven **en las tres
direcciones distintas que merecían**, que es el resultado interesante del lote.

**`PENDING_DOC_DIFFS_TUT-REDESIGN-B.md` — ya aplicado, era residuo.** Verificados por muestreo
cinco de sus once diffs contra los destinos reales (§1.1 la línea de deuda cerrada en el tutorial ·
§1.2 la §6C nueva · §1.4 el renombrado a `v0_3` en `SSoT_INDEX` · §2.1 el roster de 4 corregido en
tres sitios de `CURRENT_STATE` · §10 la fila de `coverage-matrix` con ST-TUTB-1..21 y ST-W8
retirado · §11.3 la fila de PK). Todos presentes. El paquete llevaba en el PK desde el 2026-09-04
**pese a que su propia convención dice que se retira al aplicarse**: dos ficheros compitiendo en
retrieval con los documentos que ya los habían absorbido. Retirado.

**`PENDING_DOC_DIFFS_RFX-1.md` — consumido, no perdido (D-DA4-D2 = A).** El hallazgo del lote:
el paquete **no estaba pendiente**, estaba pendiente *de comprobarse*. §1 (contrato sensorial §6 +
§6.1), §2 (`CURRENT_STATE`), §3 (changelog) y §6 (`PK_Manifest`) ya estaban aplicados — los absorbió
la pasada documental de RFX-2 el mismo 2026-08-26, y §1 incluso creció después con la §6.2 de la
escalera de acordes. §4 tenía su veredicto registrado literalmente en la fila del contrato sensorial
de `coverage-matrix.md` («la matriz mapea concepto→autoridad, no eventos ni superficies de
presentación»). Quedaba **un** condicional sin resolver, §5, y se resuelve aquí.

**Veredicto de RFX-1 §5 — `SSoT_ALWTTT_MidiGenPlay_Boundary.md`: SIN CAMBIO.** El paquete pedía
añadir una fila de consumidor *si* la SSoT de frontera enumeraba los consumidores ALWTTT de
`MidiMusicManager`. No los enumera: §2.3 y §4.1 definen la **forma** de la frontera (quién decide
cuándo hay sesión, cuándo arranca el playback, qué componente lo hospeda) y §8 es un registro de
*asks* entre proyectos; en 717 líneas no aparece `IMidiNoteListener`, `IChordListener` ni
`IDrumKickListener`. Se aplica por tanto la segunda rama del condicional. Registrado explícitamente
para que una auditoría futura no lo reabra: **la ausencia de `RhythmParticleMidiListener` en la SSoT
de frontera no es deriva.** RFX-1 añadió un consumidor del lado ALWTTT de una superficie existente,
que es justo lo que la frontera permite; no definió internos de MidiGenPlay ni cambió contrato.

**`DocApply_AMW-1.md` — aplicado, 8 de 8** (ver la entrada de AMW-1, abajo). Séptima edición sin
destino disponible en sesión: `Design_AudienceMemberWizard_Requirements_v0_1.md` no está en el PK
ni se aportó, así que **la edición 8 (banner de supersesión + archivado) queda PENDIENTE** y es lo
único que este lote no cierra de AMW-1.

**`ssot_manifest.yaml` — las tres ediciones aplicadas (D-DA4-D3 = A).** Revierte explícitamente el
enrutado de DOC-TUTR-B, que difirió el path del tutorial a «lote MANIFEST-*». Motivo del cambio de
criterio: las tres son **correcciones del registro contra verdad documental ya gobernada**, no
clasificaciones de documentos sin registrar, que es lo que MANIFEST-2 tiene por alcance.
(i) `Docs/planning/active/Design_Tutorial_System_v0_2.md` → `v0_3.md`: el path apuntaba a un fichero
**que ya no existe** desde el renombrado del 2026-09-04, y un path colgado en el manifiesto es peor
que una clasificación discutible porque el auditor de deriva lo lee como fichero ausente.
(ii)+(iii) el `governs:` de `SSoT_Editor_Authoring_Tools.md` gana `Assets/Scripts/Editor/Text`
(deuda no detectada de TXT-1) y `Assets/Scripts/Characters/Editor` (AMW-1): la SSoT ya documenta
esos dos árboles en §20 y §21, así que el manifiesto iba por detrás de su propio documento y el
código editor de dos lotes quedaba fuera del alcance de auditoría. **MANIFEST-2 no se toca**: su
alcance —los ~17 documentos sin registrar de la F11— sigue abierto y sigue siendo una reclamación
de autoridad, no una corrección.

**Veredicto registrado sin edición:** `SSoT_INDEX.md` **no cambia** por AMW-1. §21 es una sección de
un documento ya indexado (fila `systems/SSoT_Editor_Authoring_Tools.md`, activa), no un documento
nuevo; el índice registra documentos, no secciones.

**Hallazgo F-DA4-1 (no corregido, se pregunta).** La fila del tutorial en `coverage-matrix.md` se
contradice dentro de sí misma: dice «Doc home v0_2 → **v0_3** por renombrado 2026-09-04» y más
abajo, en la misma celda, «Doc home: **`planning/active/Design_Tutorial_System_v0_2.md`** — hogar
único desde 2026-08-08». La segunda frase es residuo de DOC-TUTR-B. No se toca en este lote porque
no pertenece a ninguno de los tres paquetes.

**Riesgo D-DOC-5 que este lote reduce y el que deja abierto.** Los dos paquetes retirados eran
ficheros que vivían **solo en el PK**; ambos quedan consumidos, con su contenido absorbido en los
destinos, misma disposición que CSV-4c / R5-d / HUD-COMP-1 en DOC-APPLY-3 (§D.2 de `PK_Manifest`):
desaparición correcta, no pérdida. **Sigue abierto** `CSV-4b_Name_Lookup_Audit.md`, que también vive
solo en el PK y cuyo lote dueño (CSV-4b) no ha abierto: comprometer antes de retirarlo.

**Refresco ajeno que este lote NO cierra:** `StatusEffectContainer.cs` (WINK-1 — la copia del PK
publica `StatusAppliedEvent` con 3 argumentos, el código real pasa 4).

---

## 2026-09-05 — AMW-1 / AMW-1b: autoría de enemigos (`AudienceMemberWizard`)

**Tipo:** operativo + **estructural** (§21 nueva en `SSoT_Editor_Authoring_Tools`, filas en §3/§13,
fila de coverage) + lifecycle (PK, democión del doc de requisitos).
Editor-only: ningún cambio de runtime, ningún smoke de gameplay (exención por tooling); la
regresión R1 —un gig con la audiencia actual se juega igual— es la guarda de esa exención y va verde.

**Qué cambió de significado.** La autoría de `AudienceCharacterData` pasa de "un asset a la vez en
el Inspector" a tener superficie propia con vista de conjunto. Lo que **no** cambia, y es la
decisión que sostiene el lote: la ventana **no** recalcula impresiones ni simula loops (D-AMW-SIM).
La semántica de la audiencia sigue en `SSoT_Audience_and_Reactions.md` §6; §21 gobierna la
herramienta, no el algoritmo. Un previsualizador habría sido una segunda implementación de
`ResolveLoopEffect` — exactamente la divergencia que TXT-1 evitó factorizando `ComputeParity`, con
la diferencia de que aquí factorizar exigiría tocar runtime, y este lote no toca runtime.

**Código.** Un fichero nuevo: `Assets/Scripts/Characters/Editor/AudienceMemberWizard.cs`, namespace
`ALWTTT.Characters.Editor` (D-AMW-1=A). Nada más. `AudienceCharacterData.cs` no se editó.

**Por qué así y no de la forma obvia:**
- **Edición por `SerializedObject`, no por setters nuevos** (D-AMW-EDIT). Los campos son privados
  serializados; `SerializedObject` escribe donde escribe el Inspector y da Undo y dirty. Añadir
  setters habría ampliado la superficie runtime de una clase que el gig lee en caliente.
- **Las columnas derivadas también salen del stream serializado, no de los getters.** Motivo
  concreto: `followAbilityPattern` no tiene accesor, y añadir uno era un cambio de runtime
  prohibido por D-AMW-0. Efecto lateral bueno: si un campo se renombra, la ventana pinta un banner
  rojo con el nombre en vez de reportar ceros.
- **Usos por dependencias de asset, no por nombre de campo** (D-AMW-3=B). `GetDependencies` sobre
  cada `GigEncounterSO` / `GigSetupRosterSO` sobrevive a renombrados en dos tipos que la ventana no
  posee. Desvío declarado de §18.6 (allí el escaneo es botón bajo demanda porque el corpus de
  cartas es grande): aquí es columna cacheada. `usage sources: 0` avisa, que es la única forma de
  que un renombrado de clase se note.
- **Los cambios estructurales de la lista de habilidades abortan el frame** (`ExitGUI`) tras
  confirmar. Mutar `arraySize` a mitad de `OnGUI` invalida el árbol de controles que IMGUI ya
  cacheó; sin el aborto el fallo es intermitente, que es peor que determinista.
- **`arraySize++` copia el elemento anterior**, así que "+ Add" resetea explícitamente
  (`animationDuration = -1`, `disableBeatAnimator = true`, `actionList` vacío). Sin eso una
  habilidad nueva heredaría el animator trigger de la anterior en silencio.
- **La ventana no entra en `CardAuthoringNav`** (D-AMW-4=A): §19 define esa barra como card-scoped,
  y un enemigo no es una carta. Una barra global de autoría sería su propia decisión, no un efecto
  colateral de este lote.

**AMW-1b — corrección de layout, registrada porque explica una regla.** La primera implementación
dibujaba cada fila con su propio `EditorGUILayout.HorizontalScope`. IMGUI reparte el espacio
sobrante **por scope**, partiendo del mínimo que exige el contenido de cada control, así que con
dos columnas expandibles (Name, Taste) cada fila resolvía anchos distintos y todas las columnas
posteriores arrancaban en x distinta: cinco filas, cinco layouts. Se sustituyó por una rejilla de
rects (`GUILayoutUtility.GetRect` + un `BuildCols` compartido por cabecera y filas). §21.2 lo
recoge con una nota de "no simplificar esto de vuelta".

**Verdad de código resuelta en el lote (NV de apertura):** `CharacterActionData` es una clase
inline `[Serializable]`, no un SO; `AudienceIntentionData` sí es SO. De ahí la regla de §21.10: se
edita el dato inline, se referencian y se hace ping a los SO ajenos.

**Decisiones.** D-AMW-1=A (ubicación/namespace/menú) · D-AMW-2=A (splitter) · D-AMW-3=B (usos como
columna cacheada por dependencias) · D-AMW-4=A (fuera de `CardAuthoringNav`) · D6=A (`NEUTRAL
TASTE` suprimido en fila, desvío declarado del requisito §3.7).
**Abierta: D5** — `characterId` duplicado no se detecta. Observado en el export: un asset creado
por plantilla comparte `"kid"` con `Kid`. El badge es trivial; lo que no está resuelto es si la
ventana debería además *derivar* un id al crear, y eso exige verificar antes quién lee
`characterId` — ningún documento gobernado lo dice.

**Verificación.** V1–V10 (inventario, persistencia, Undo, creación por plantilla, badges, usos,
export filtrado, borrado) + L1–L6 (rejilla) + R1 (regresión de gig) — todos PASS.

**Lifecycle.** `Design_AudienceMemberWizard_Requirements_v0_1.md` queda consumido: su autoridad
pasa a §21 y el documento se archiva con banner de supersesión. *(Banner **no aplicado** en
DOC-APPLY-4: el fichero no estaba disponible en sesión. Pendiente.)*

---

## 2026-09-05 — TXT-1: pipeline de textos de jugador (`GameTextWindow`) + paridad como dato

**Tipo:** operativo + **estructural** (§20 nueva en `SSoT_Editor_Authoring_Tools`) + lifecycle (PK).
Editor-only: ningún cambio de runtime, ningún smoke de gameplay (exención por refactor/tooling).

**Qué cambió de significado.** Hasta hoy la autoría del texto del tutorial vivía en seeders
`[ContextMenu]` con el copy embebido en C#: cambiar una coma era editar código, y editar el `.asset`
a mano se perdía en el siguiente re-seed. TXT-1 traslada la autoría a una herramienta y **fija que
los `.asset` son la verdad** (D1=A); el CSV es formato de intercambio y **nada de este pipeline se
lee en runtime** (D-TXT-1). Los seeders **no se retiran**: quedan como semilla de emergencia
(D-TXT-3).

**Código.**
- Nuevo `Assets/Scripts/Editor/Text/`: `GameTextWindow.cs` · `TutorialTextTable.cs` ·
  `GameTextCsv.cs`, namespace `ALWTTT.TextAuthoring` (D4). El namespace **no** es `ALWTTT.Editor.*`:
  un namespace `ALWTTT.Editor` haría que `Editor` resolviera a él antes que a `UnityEditor.Editor`
  dentro de todo `ALWTTT.*`, rompiendo cualquier `[CustomEditor] : Editor` (p. ej.
  `InstrumentEffectEditor`).
- `TutorialDialogCatalogSO.cs` editado: campo de autoría `languageCode` + accesor (**D2=B**), y la
  paridad factorizada como dato — `CanonicalTriggerIds()`, `ParityReport`, `ComputeParity(catalog)`,
  con `ReservedUnauthored` promovido de local a campo estático. El `[MenuItem]`
  `ALWTTT/Tutorial/Validate catalog language parity` queda como **envoltorio de salida idéntica**.

**Por qué así y no de la forma obvia** (registro para lectores futuros):
- *Edición por `SerializedObject`, no por setters nuevos en el SO.* `revisitTitle` y `pages` son
  campos privados serializados; `SerializedObject` escribe donde escribe el Inspector y aporta Undo
  y dirty. Añadir setters habría ensanchado la superficie runtime de una clase que el juego lee en
  caliente, y un `SetDirty` a mano deja ventana y asset capaces de discrepar tras un Undo.
- *Idioma como campo, no como convención de ruta.* `Dialogs/` vs `Dialogs/ES/` es una convención que
  nada sostiene, topa el número de columnas en el layout de carpetas, y habría ocultado la tensión
  multi-catálogo de `Design_Tutorial_System_v0_3` §5A.1 en vez de exponerla (la ventana marca
  `NO LANGUAGE` y `DUPLICATE`).
- *Una sola implementación de paridad.* Si la ventana calculase la suya, el día que una de las dos
  se retune y la otra no, el proyecto tendría dos respuestas a "qué diálogo falta".
- *El import escribe solo diferencias.* Es lo que hace que reimportar un export intacto toque cero
  assets y deje `git status` limpio; sin el diff, cada import ensuciaría los 68 `.asset` y la hoja
  de cálculo sería inservible en un repo con varias manos. Corolario deliberado: una celda de título
  vacía es "sin opinión", nunca "borra el título".

**Alcance declarado, no simulado.** Cartas y status effects son **monolingües por construcción** y
quedan como inventario de sólo lectura (`CardDefinition` no tiene campo de descripción: la genera
`CardEffectDescriptionBuilder`, `SSoT_Card_System` §10.1). **Menús: inalcanzable** —
`MainMenuController` no contiene strings de jugador; los rótulos son `TMP_Text` en escena/prefab,
fuera de `AssetDatabase`. Ambas cosas quedan como items abiertos en `CURRENT_STATE` §4
(P-TXT-1, P-TXT-2) junto con **O-TXT-3 (Unity Localization) diferida y registrada**, con su punto de
disparo explícito: la primera categoría que necesite un segundo idioma.

**Verificación.** RT-1..RT-10 PASS: round-trip CSV sin cambios espurios (fingerprint SHA-1 idéntico
antes/después), edición desde hoja de cálculo tocando un único `.asset`, Undo, paridad verde tras
usar la ventana, y regresión de seeder (re-seed no borra `languageCode`).

**Docs.** `SSoT_Editor_Authoring_Tools.md` §3 + §13 + §15 + **§20 nueva** ·
`Design_Tutorial_System_v0_3.md` §5A.1 + §5A.4 (la *authoring window* de D-S5f-3=B queda
**entregada**; el sistema `{$concept}` sigue sin construir) · `CURRENT_STATE.md` §1 + §4 ·
`coverage-matrix.md` (fila de editor tooling) · `PK_Manifest.md` (salidas POR-LOTE TXT-1, refresco
de `StatusEffectSO.cs` que cierra el abierto de WINK-1, y aviso de copia vencida de
`TutorialDialogCatalogSO.cs`).

---

## 2026-09-04 — DOC-TUTR-B: doc-update de TUT-REDESIGN-A/B (documentación pura)

**Tipo:** lifecycle + operativo + **autoridad** (corrección de tres afirmaciones falsas de roster en
`CURRENT_STATE.md`). Sin código, sin assets, sin smokes.

Los once diffs de `PENDING_DOC_DIFFS_TUT-REDESIGN-B.md` aplicados; el paquete se retira del PK
(convención) tras emitir su §12 como prompt de TXT-1. **Precedencia registrada:** tres correcciones
son de *verdad documental contra verdad observada* — roster, número de canciones e inspiración
inicial — y en las tres el asset es la verdad. Docs: `Design_Tutorial_System_v0_2.md` →
**`v0_3.md`** (renombrado, D-TUTR-6=B; §6C nueva; deuda de §6B.3 consumida) · `SSoT_INDEX.md` ·
`CURRENT_STATE.md` · `Design_Starter_Deck_v2_DRAFT.md` §3 (la tabla R0 **no se borró**: baja a §3.1
como rationale) · `Design_Sensory_Contract_v0_1.md` §3 (sigue planning, D-DOC-R4-1) ·
`SSoT_Gig_Combat_Core.md` §14.4 + **§16 nueva** (el "§15.3" del paquete no existía) ·
`SSoT_Card_System.md` §10.5 · `SSoT_Dev_Mode.md` §17 + §11.2 · `RosterExpansion_Sub_Roadmap.md` R8 ·
`coverage-matrix.md` · `PK_Manifest.md`. **No aplicado:** path del tutorial en `ssot_manifest.yaml`
(lote MANIFEST-*). Hallazgo nuevo: Super Slap está en el pool con `UnlockedByDefault` pese al parqueo
D2a=B — registrado en R8, no resuelto.

## 2026-09-03 — TUT-REDESIGN-A/B CERRADOS: el tutorial se rediseña para la banda de 4

**Tipo:** semantic + operational + contrato + lifecycle.

2026-09-03 · TUT-REDESIGN-B · catálogos de starter en estado definitivo (18/15, verificado
por export) · bus: PlayDeniedEvent + GigLossCause + EarwormTick/BonusLoopStarted/TrackReplaced ·
tutorial: 34 ids, 0 reservados, arco de gig 1 para la banda de 4, supresión por arco ·
gig: victoria anticipada + techo de 6 canciones. 22/22 smokes verdes.

**Qué cambió y por qué así.** TUT-REDESIGN-A (2026-09-02, GAME DESIGN) sustituyó el TUT-REFRESH
planificado por un rediseño: inventario de mecánicas enseñables contra la banda real de 4
(Conito · Ziggy · Robot C2 · Sibi, verificada contra `DemoLaunchConfig`) y flujo nuevo. La premisa
"roster = C2 + Sibi" que `CURRENT_STATE.md` sostenía en tres sitios era falsa desde antes.
TUT-REDESIGN-B construyó el arco: **11 beats** guiados (`tut_tracks_by_musician` sustituye a
`tut_tracks_three`, que contaba roles y se volvía falso con Double Harmony; `tut_play_budget`
dispara sólo por denegación ECON-1), 10 reactivos anclados al personaje, **34 ids y cero
reservados** (`tut_flow` y `tut_audience_preferences` absorbidos), mano forzada de 4 con slot 0 =
Default Mode, supresión **liberada al completar el arco guiado y no por gig** (D-TUTB-6=B: el demo
tiene una gig; el alcance por gig los habría dejado inalcanzables), enrutado por `StatusKey` y
nunca por id de carta.

**Contratos.** `PlayDeniedEvent(PlayDenyReason, DisplayText, Card, Payer)` publicado sólo desde el
embudo `GigManager.ReportPlayDenied`, que también muestra el mensaje — antes la ruta de acción era
**muda en todas sus puertas** (D-TUTB-1=A). `GigLossCause` obligatorio en `GigOutcomeEvent` y
`LoseGig(GigLossCause)` para la ruta de Cohesion, que antes no publicaba (D-TUTB-3=A; consume
TLM-1b; `LoseGig()` sigue mudo a propósito para Debug). `EarwormTickEvent`, `BonusLoopStartedEvent`,
`TrackReplacedEvent`. **Gig:** victoria anticipada al convencer a todo el público antes del turno
de audiencia + techo de 6 canciones (D-TUTB-7=C; tuning, no contrato).

**Catálogos (D-CAT-1..5).** Starter real **18/15**: Overload al starter (D-CAT-1=A); Compound Cycle
al pool (**revierte D-R0-2=B**); DEV_Voltage en ningún catálogo ⇒ no spawneables; Keep Cool
conserva nombre; Slap Groove en el starter y Slap Bass fuera — la forma simétrica de D-R0-6 **no se
cumple** (D-CAT-5). Sin cura de Stress, sin Vibe mono-objetivo, sin metro/tempo/modulación en el
starter. Abiertos: F-TUTB-1 (inspiración inicial 0 vs 1), F-TUTB-3 (rama sin `GigOutcomeEvent`),
F-TUTB-4 (highlight al último target registrado), F-TUTB-5 (modal tapa panel), O5
(`tut_read_the_room` sin trigger). ST-W8 partido. Hogares: `Design_Tutorial_System_v0_3.md` §6C ·
`SSoT_Gig_Combat_Core.md` §16 · `SSoT_Card_System.md` §10.5 · `Design_Sensory_Contract_v0_1.md` §3.

---

## 2026-09-01 — R6 CERRADO: la primera regla que necesitaba saber dónde cae la carta

**Tipo:** semantic + operational + contrato + lifecycle.

**Qué cambió y por qué así.** R6 autora *Double Harmony*, el finisher de composición de Zig: añade
una pista de rol `Harmony` que dobla su propia melodía. El rol ya existía package-side, así que el
lote parecía autoría de contenido. No lo fue.

La carta trae una **precondición** —sólo es legal si el músico ya sostiene una fila `Melody` en esa
parte (**D-R6-4=A**)— y esa es la primera regla del proyecto que necesita mirar el **contenido de
una parte** para decidir. Al implementarla apareció **F-R6-2**: `CompositionSession` evaluaba el
gate de reglas *antes* de calcular a qué parte se enruta la jugada. Con un loop corriendo la carta
cae en `_currentPartIndex` (la parte que suena) mientras el gate leía `Model.CurrentPartIndex`
(`parts.Count - 1`, la parte en borrador). La regla juzgaba una parte distinta de aquella donde la
carta iba a caer. **No era un defecto de Harmony: ninguna regla dependiente de contenido podía ser
correcta durante un loop**, y no se había manifestado porque hasta hoy todas las reglas miraban la
carta, el objetivo o el estado de sesión.

El arreglo hoistea normalización de zona y cálculo de índice por encima del gate —ambos son cálculo
puro, sin efectos secundarios— y pasa el índice a una **sobrecarga** de `CanApplyDefinition`. La
sobrecarga de tres argumentos se conserva y cae a `Model.CurrentPart`, así que ningún llamador
anterior cambia de comportamiento. Se descartó la alternativa de que la UI consultase el índice a
la sesión: duplicaba la regla de enrutado en dos sitios e invertía la dirección de dependencia.

**Segundo hallazgo con consecuencia de diseño.** `CardDefinition` no tiene campo de descripción y
las caras de carta de composición omiten el texto de efecto por diseño (§10.1). Es decir: **la
precondición no se puede imprimir en la carta**. El único canal posible era el motivo de
denegación, que hasta hoy sólo existía en consola. De ahí **D-R6-7** y `GigMessageUI`, un campo de
texto con autoocultado configurable enganchado al embudo `Fail(...)` de `TryPlayCompositionCard` —
que ya captura *todas* las denegaciones internas— y a las tres puertas previas de `GigManager`.
Eso cierra de paso la nota «ninguna denegación tiene feedback en pantalla» que R5 dejó abierta.

**Autoría deliberadamente vacía.** `HarmonyCardConfigSO` no tiene lector package-side (ask
`MGP-ALWTTT-HARMONY-1`, ítem 3 diferido). El asset debe existir, pero poblar sus campos es autoría
fantasma: se registra como invariante en `SSoT_Card_System.md` §5.2.1 y como excepción en
`SSoT_Card_Authoring_Contracts.md` §5.13. Por el mismo motivo se corrigen a ❌ las filas 25-26 de
`MidiGenPlay_Expressive_Surface_for_ALWTTT_Cards.md`, que estaban en ✅ por inferencia de simetría.

**Lo que la validación auditiva sí y no probó.** PASS en 4/4 y sobre progresión con accidentales
(`harmonizing melody of '3' (self)`, 15 guide notes → 15 notas). **6/8 INCONCLUSO**, no fallido: la
melodía procedural no llena la parte en métricas compuestas (**F-R6-4**), lo que corresponde a
`D-MEL5.1 = A` del propio paquete y se fila como **`MGP-ALWTTT-METER-1`**. Como la armonía sigue
las guide notes de la melodía, una melodía corta produce una armonía corta: con ese defecto
delante, `ST-R6-6` no puede probar el arreglo de metro de F-HARM-1.

**Alcance que se movió.** `D-R6-1=C`: la fila de partículas por track queda superseded por
RFX-1/RFX-2, con el residual «distinguir las dos pistas de un mismo músico» como RFX-3 candidato.
`D-R6-2=B` y `D-R6-6`: la API one-shot de voz y **Tier B** (la armonía como segunda voz de Pink
Trombone) van a R8 — que por tanto **deja de ser un lote de contenido** y pasa a abrir runtime de
voz, con medición de DSP de dos voces y un cambio en la regla de selección del director, hoy
filtrada a `Melody`/`Lead`.

**Docs tocados.** `SSoT_Card_System.md` (§5.2.1, §10.1) · `SSoT_Runtime_CompositionSession_Integration.md`
(§5.6 nueva, §11.1 nueva) · `SSoT_Card_Authoring_Contracts.md` (§5.13) · `SSoT_Singer_Voice.md`
(§3 invariante 2b, §8) · `MidiGenPlay_Expressive_Surface_for_ALWTTT_Cards.md` (filas 25-26, §8.6
nueva) · `RosterExpansion_Sub_Roadmap.md` (fila R6, ledger R6, §8 asks, alcance R8) ·
`CURRENT_STATE.md` (tabla de lotes, F-R6-1..5, retirada de las 7 entradas legacy del catálogo
Cantante, blocker de R5 resuelto) · `coverage-matrix.md` (2 filas nuevas) ·
`Design_Tutorial_System_v0_2.md` (deuda del beat 4) · `MGP_Boundary_Index.md` (asks) ·
`PK_Manifest.md` (4 filas).

---

## 2026-08-31 — WINK-1 CERRADO: la jugada de una carta como secuencia de tiempos

**Tipo:** semantic + operational + lifecycle.

**Qué cambió y por qué así.** Jugar una carta producía un montón de efectos simultáneos y ninguna
lectura. WINK-1 descompone la jugada de Wink en tiempos separados y audibles: el performer actúa,
pasa medio segundo, el objetivo reacciona. La pieza que faltaba era un evento en el **momento de
compromiso** — pasadas todas las puertas de denegación, antes de que los efectos resuelvan.
`CardPlayedEvent` no podía serlo: dispara post-efectos, y usarlo habría puesto el grito del
performer *después* de la reacción del objetivo, invirtiendo la causalidad que el lote existe para
construir. De ahí **`CardPerformedEvent`**, publicado en los dos sitios de commit (acción en
`HandController`, composición en `GigManager.TryPlayCompositionCard`), junto a las llamadas ya
existentes a `PlayCardOneShotAnimation` — que son, precisamente, el marcador de ese instante en
ambas rutas.

**Reversión de sitio — `SSoT_Audio` §9 "option B".** La opción diferida desde AUDIO-CHAR-PROFILES-2
emplazaba el clip de status-apply en el sitio `CharacterActionProcessor` → `DoAction`. Ese registro
estático cubre **solo acciones de audiencia**; un status aplicado por una carta va directo a
`trg.Statuses.Apply` desde `CardBase.ExecuteEffects` y nunca habría pasado por ahí. Un hook allí
habría entregado un sonido que funciona para la mitad del juego y parece correcto en revisión. El
único punto que ambas rutas comparten es `StatusEffectContainer.Apply`, que ya publicaba
`StatusAppliedEvent`; el clip viaja por el bus. Se registra como reversión explícita, con su motivo,
en vez de corregirse en silencio.

**`StatusAppliedEvent` crece — y el parámetro es obligatorio a propósito.** El payload suma
`StatusEffectSO Effect`. El id primitivo no bastaba porque **varias variantes autoradas comparten un
`CharacterStatusId`** (Captivated es un `DamageTakenUpMultiplier`), y del id no se recuperan
`DisplayName`, `IsBuff`, `StatusKey` ni `ApplySfx` de la variante que realmente cayó. El parámetro
NO es opcional con default `null`: un default dejaría a cualquier publisher futuro compilar en
silencio y convertiría `Effect == null` en un estado legal fantasma. El compilador es el guardián.
El suscriptor del tutorial sigue leyendo `Status` sin cambios.

**Puerta `DeltaStacks > 0`.** `Apply` publica para cualquier llamada que deje stacks por encima de
cero — **incluida una delta negativa que solo los reduce**. Sin la puerta, restar stacks dibujaría
un "+CAPTIVATED": anunciar una pérdida como ganancia. La puerta vive en presentación, no en el
publisher, para que el tutorial siga viendo todas las aplicaciones.

**Silencio deliberado — divergencia registrada, no normalizada.** Un status sin clip en ninguna de
las dos capas **no avisa**. Diverge del invariante 3 de `SSoT_Audio` (warn-once) a propósito: la
mayoría de los status son mudos por diseño, y un warn por aplicación entrenaría al equipo a ignorar
el canal. Queda escrito como excepción única, con su motivo.

**`CharacterSfxProfileSO` deja de ser reaction-only.** Suma `statusOverrides` (lista clave→clips,
clave = `StatusKey`) y `GetClipForStatus`. Sigue sin introducir claves de `SensorySfxType`: el clip
se toca directo sobre `AudioManager`, que sigue siendo un sink tonto (precedente
D-ABILITY-SFX-HOME=(i)). Los invariantes 2 y 17 se enmiendan en consecuencia.

**`StatusVisualDriver` — visual persistente por prefab.** ON comprueba la **variante** (campo
opcional `statusKey`, leído del `StatusEffectInstance.Definition`), OFF basta con la primitiva
porque el contenedor guarda una sola instancia por id y la que llevaba la clave ya se fue cuando
`OnStatusCleared` dispara. El apagado es **instantáneo** (D-WINK-5=A): una animación de desaparición
reabriría la colisión re-apply-durante-disappear que los iconos documentan.

**Cadena de animación de carta, y una verdad de código que la sostiene.** `PlayCardOneShotAnimation`
resuelve override(músico,carta) → carta → default del músico. La validez se mide como **"tiene
trigger"**, no como "no es null", porque `CardAnimationData` es una clase `[Serializable]` que Unity
auto-instancia en todo asset: es efectivamente **nunca null**. Una cadena de nulls ingenua habría
dejado ganar siempre a la instancia vacía de la carta y el `defaultCardAnimation` habría nacido
muerto. Efecto lateral documentado, preexistente: como el bloque nunca es null y `animationDuration`
vale `-1` por defecto (→ 2 s), toda carta sin animación autorada abre una ventana de 2 segundos con
`DisableBeatAnimator`. No se arregla aquí.

**D-WINK-6=B revierte una dirección de la sesión de plan.** Se descarta el campo autorable de texto
en `CardDefinition` con fallback; el floater del performer se deriva del `DisplayName` en mayúsculas
dentro de `SensoryFtPresentation`. Motivo: coste de contrato de autoría sin un caso real detrás.

**§5.8 corregida.** El doc afirmaba que Wink era "unreachable in the demo build" como propiedad
absoluta. Es propiedad del **roster por defecto**: con Zig elegido en el picker de banda, Wink se
roba y se juega con normalidad (ST-W0), y todo el lote se validó por esa vía.

**Gobernanza nombrada, no resuelta.** `CardPerformedEvent` y la ampliación de `StatusAppliedEvent`
son la **7ª y 8ª** entradas de inventario sensorial sin hogar de autoridad. **D-SENSORY-HOME sigue
abierta**; este lote la alimenta y no la cierra.

**Nota de proceso — anclas.** Un paso del runbook addendum ancló en `if (mode == AdapterMode.Spawn)`,
literal que aparece cinco veces en `SensoryFxAdapter.cs`, y el bloque se aplicó dentro de
`OnAudienceReaction`, sobrescribiendo el floater de impresión de la audiencia. Se reparó con anclas
de **firma de método**. Regla derivada: en ficheros con handlers repetitivos, el ancla es la firma,
nunca una línea de control de flujo.

**Validación.** ST-W0..W7 PASS. **ST-W8 DIFERIDO a TUT-REFRESH**: su mitad de tutorial no es
ejecutable porque el guion no corre contra el roster actual. El criterio de cierre del lote
autorizaba diferir ST-W7, no ST-W8; la desviación se acepta explícitamente aquí.

**Docs tocados:** `SSoT_Audio.md` (inv. 2/3/10/17 enmendados · **inv. 20 nuevo** · §9 bullet WINK-1 +
corrección de la option B) · `SSoT_Status_Effects.md` (**§3.4 nueva** · §5.8 alcanzabilidad) ·
`SSoT_Card_Authoring_Contracts.md` (**§5.19 nueva**) · `Design_Sensory_Contract_v0_1.md` (fila
`CardPerformedEvent` · fila `StatusAppliedEvent` ampliada · dos filas de consumidor) ·
`coverage-matrix.md` (7ª/8ª entradas sin hogar) · `CURRENT_STATE.md` (§1 · §3 S6) · este fichero ·
`PK_Manifest.md`.

---

## 2026-08-29 — R5-g CERRADO: la puerta de recurso que el contrato decía tener

**Tipo:** semantic + operational + lifecycle.

**Qué cambió y por qué así.** `SSoT_Gig_Combat_Core` §14.4 afirmaba desde R5-d que la ruta de
acción comprobaba el coste de recurso en «HandController 2a.6-bis» antes de cobrarlo. **Ese paso
nunca existió en el código.** El único punto de contacto era la llamada consumidora
(`TryPayResourceCost`), colocada **después** de la puerta ECON-1 — y como el hook de generación de
Voltage de R5-b vive dentro de `TryConsumePlay`, la comparación se hacía contra un saldo posterior
a la concesión. Con 2 de Voltage, una carta de coste 3 pasaba (2 → +1 → 3 ≥ 3). El documento
describía la intención; R5-g la implementa.

**D1 = B — comprobar antes, cobrar después.** Se añade `HandController` **2b.5**:
`CanPayResourceCost`, no consumidora, tras la resolución de objetivo (primer punto donde existe el
pagador) y antes del bloque ECON-1. **Se rechazó el intercambio literal de las dos puertas**, que
era lo que el prompt del lote pedía: arregla la aritmética pero crea la asimetría espejo — una
denegación de presupuesto posterior a un cobro completado quemaría Voltage, recurso persistente,
para proteger una jugada que se repone cada turno. Con 2b.5 **ninguna de las dos puertas puede
quemar el recurso de la otra**. Se rechazó también sacar el hook de generación de `TryConsumePlay`
(radio de explosión sobre el contrato R5-b, su regresión ST-R5b-6 y la atribución de §14.5).

**Precisión que evita una lectura errónea del diff:** el saldo final de una jugada válida **no
cambia**. Con 3 de Voltage y coste 3, antes y después quedan 1. La puerta no suma, compara; lo
único que cambia es qué jugadas son legales. Ahí está el error de D-R5-26=A: «net-neutral» es
cierto del saldo y falso de la decisión.

**D2 = B — la denegación se ve por defecto.** Helper `HandController.LogGate` (tier maestro) para
la nueva línea. `CanPayResourceCost` es silenciosa, así que con `LogV` la carta habría vuelto a la
mano sin rastro en consola con los ajustes por defecto — el primer caso del juego con esa
propiedad. Es la doctrina que el propio código ya enuncia en `TryConsumePlay` («a DENIED play is a
functional event»), aplicada a la mitad de acción.

**ST-R5g-0 — tiers de log medidos, y el hueco documental de R5-f cerrado.** Con `UseLogs` ON y
`LogVerbose` OFF: **maestro** `[R5-d] … spent …`, `[ECON-1] DENIED`, `[R5-d] Bonus loop granted` y
la nueva `[R5-g] … denied`; **verbose** `[ECON-1] Consumed` y `[R5-b] +1 Voltage`.
`SSoT_Dev_Mode` §19.2 pasa de **siete a once** líneas protegidas y gana **§19.7**: en
`TryConsumePlay` una **sola** cadena de formato vive en dos tiers según el resultado
(`!ok || UseVerboseLogs`), de modo que filtrar por el prefijo `[ECON-1]` apagaría la denegación
protegida. Es la trampa de §19.3 en otra forma sintáctica, y peor: no hay dos líneas que separar,
hay una condición que leer. Consecuencia operativa registrada: **ST-R5f-17 y todo test que lea la
generación solo son ejecutables con verbose ON.**

**F-R5f-11 cerrado — no era defecto.** El canal excluido del duck se **deriva** del solo
inyectado (`CompositionSession` l.1336). Que en las trazas saliera `ch1` fue el layout de esa
partida. Si el canal no resuelve, el loop suena **sin duck** en vez de atenuar uno arbitrario:
falla hacia el ruido, no hacia el silencio del solista. El riesgo real y distinto —el solista ya
ocupando el rol inyectado, que haría estampar el mismo canal a dos pistas— ya estaba cubierto en
R5-d por la cadena de preferencia `Melody → Harmony` y su abandono explícito.

**Verificación.** `ST-R5g-1..8` **8/8 PASS**. ST-R5f-1 y -18 pasan a PASS; -3 y -16 sin regresión.
`ST-R5g-8` se resolvió por cobertura: es `ST-R5f-3` (aritmética 3 → +1 → −3 = 1), idéntico a
`ST-R5g-2`.

**Hallazgos.** **F-R5g-1** — asimetría de tier dentro de `HandController`; no se arregla, la
denegación de ECON-1 ya se imprime a maestro desde `GigManager` y la línea del controller es un
duplicado. **F-R5g-2** — **tercera instancia** del patrón de pérdida documentado en
`RosterExpansion_Sub_Roadmap` §3.1/§3.2: `ST-R5f-1..18` es la suite contra la que R5 cerró y sus
definiciones no están en ningún documento gobernado; `ST-R5f-3` hubo que recuperarlo de un chat.
La regla que salió de la segunda pérdida —copiar a documento gobernado en el mismo cierre— **no se
aplicó al cerrar R5-f**. La ventana de salvamento sigue abierta y se cierra sola.
**F-R5g-3** — `SSoT_Status_Effects` §5.10 seguía declarando «inspiración 2» para Overload después
de que R5-f la repuntara a 0; corregido.

**Documentos tocados.** `SSoT_Gig_Combat_Core` §14.4 (corrección del fantasma 2a.6-bis) ·
`SSoT_Card_System` §10.5 (display y enforcement convergen) · `SSoT_Status_Effects` §5.10 ·
`SSoT_Dev_Mode` §19.2/§19.6/§19.7 · `coverage-matrix` · `RosterExpansion_Sub_Roadmap` §2/§3 ·
`CURRENT_STATE` §2 · `PK_Manifest` §A.2 (fila de `HandController.cs`, que iba dos meses por detrás
de su propio fichero).

---

## 2026-08-28 — R5-e + R5-f CERRADOS: R5 CLOSED (Overload verificado en runtime)

**Tipo:** operational + semantic + lifecycle. Dos lotes, una entrada: R5-e no tuvo entrada propia
en su día. **R5 pasa de PARCIAL a CLOSED.**

**R5-e — cierre de la autoría de Overload (sin runtime).** Cuatro huecos de editor: el par
`(resourceCostStatusKey, resourceCostAmount)` se dibuja en el Card Editor con validación **blanda**
contra ambos catálogos (`StatusEffectCatalogueSO.ContainsKey`, nunca error — el pagador es
runtime); `GrantBonusLoopSpec` entra en el menú *Add Effect…*; el prompt del generador declara los
siete discriminadores y el par de coste; el guard de la etapa 5 **aceptaba seis y rechazaba
`GrantBonusLoop`** y no validaba la key — ambas cosas corregidas. Cuatro superficies con la misma
lista escrita a mano, atadas ahora por dos tests. **F-R5e-3 resuelta con verdad de código:** una
StatusKey de coste que no resuelve hace la carta **impagable**, nunca salta el cobro —
fail-closed, denegación antes de la animación.

**R5-f — ejecución de smokes, autoría de tiers y cierre.**

- **`ST-R5d-1..15` declarada PERDIDA (D1=B, lifecycle).** Sus definiciones no existían en ningún
  documento gobernado: vivían solo en el runbook de R5-d, que no es documento gobernado y nunca
  entró al PK. **Segunda instancia del patrón de la pérdida de `PENDING_DOC_DIFFS_R5*`**, y amplía
  su lección: un runbook que define criterios de salida es artefacto de gobernanza, no fichero de
  trabajo. Regla nueva: **si un runbook define tests de los que depende el cierre de un lote, sus
  definiciones se copian a documento gobernado en el mismo cierre que las produce** (destino:
  `SSoT_Dev_Mode.md` §9). Registro completo en `RosterExpansion_Sub_Roadmap.md` §3.2.
- **Sustituida por `ST-R5f-1..18`**, derivada de los SSoT y **no del código**: una suite escrita
  contra los documentos mide **acuerdo doc↔runtime** y un FAIL informa en las dos direcciones.
  **15 PASS · 2 FAIL con lote destinatario · 1 diferido.** Añade tres casos que la suite perdida
  no podía tener, entre ellos la **primera prueba real de D-R5-22=A**, imposible antes de que
  existiera una carta de composición con coste de recurso.
- **F-R5f-1 / F-R5f-9 (semantic, → R5-g): el coste de recurso es N−1 para un músico que genera
  ese recurso.** En la ruta de **acción** la puerta ECON-1 corre antes que la de recurso y el hook
  de generación vive dentro de `TryConsumePlay`: con 2 stacks, una carta de coste 3 se juega
  (2 → +1 → paga 3 → 0). La de **composición** no tiene el defecto. **Corrige una afirmación de
  D-R5-26=A:** «net-neutral» es cierto para el saldo y **falso para la puerta** — sumar es
  conmutativo; comprobar-un-umbral-y-luego-sumar, no. Consecuencia gemela: el overlay evalúa antes
  (rojo) y el drop después (sí); ambos aciertan y discrepan. **D5 = A**, alcance a R5-g.
- **F-R5f-5 (semantic, → R8).** `reward_amp_up` está vivo con `RewardPool | UnlockedByDefault`
  pese a que D-R5-11 sigue marcada «no resuelta», y da **+3**, no +2. La medición «+2 por periodo»
  sobre la que se fijó el umbral 6 de Overload (D-R5-14=A) **ya no describe el juego**.
- **Contenido.** `conito_slap_groove` (Voltage 3, ambos flags) y `conito_super_slap` (Voltage 6,
  `RewardPool` **sin** `UnlockedByDefault` — parqueado hasta R8, D2a=B). Inspiración 0 en ambas
  (D2b); el coste de inspiración 2 de `conito_overload` se retiró por confundirse con el de
  recurso. `starter_slap_bass` repuntada a `BasslineCardConfig_SlapV1` bajo **D3=A** (precio =
  espectáculo). `BonusSoloDuck01` 0.55 → **0.75**.
- **Registro honesto sobre el contenido:** los tres slaps, tal como quedaron autorados, son
  **niveles de una técnica** (vocabulario acumulativo: 2 pasos → ghosts → ghost-pop), no tres
  técnicas alternativas. Coherente con D3=A y jugable, pero **R7 debe evaluar si los subsume**.
- **Hallazgos de documentación abiertos.** **F-R5f-7** — drift doc↔asset en los bajos starter
  (`SlapV3` vs `SlapV5`; el ejemplo trabajado de `SSoT_Card_Authoring_Contracts` §5.13 describe una
  carta que ya no existe; el finger usa `ImprovisedWalk`, no `ChordToneWalk`). **F-R5f-8** —
  `BasslineCardConfigSO` creció **diez** campos que el snapshot de §5.13 (2026-07-31) no enumera;
  no es divergencia de contrato (la regla 6 dice que la superficie es del paquete y crece) pero el
  snapshot caducado engaña igual que un error. **F-R5f-6** — el Card Inventory no imprime el par de
  coste: quinta superficie con la lista escrita a mano.
- **Propuesta registrada (usuario):** «Export JSON» por click derecho sobre `TrackStyleBundleSO`,
  **por reflexión sobre campos serializados, nunca lista manual**. Mata F-R5f-6 y F-R5f-8 de raíz
  y es inmune al crecimiento de superficie del paquete.

**Decisiones:** D1=B · D2a=B · D2b · D3=A · D5=A · D-R5-11 cerrada de facto · D-R5-27 ejecutada.
**Hogares:** `RosterExpansion_Sub_Roadmap.md` §2/§3/§3.2 · `CURRENT_STATE.md` §3/§4 ·
`SSoT_Status_Effects.md` §5.10.


## 2026-08-27 — PK-AUDIT-1 + PK-CUT-1: auditoría del Project Knowledge y transición al modelo de tres capas

Clasificación: *operational* + *structural*. **Cero cambios en código, prefabs, escenas o assets.
Cero cambios de autoridad**: D-PK-0 = A fija que la pertenencia al Project Knowledge es
presupuesto de contexto, no gobernanza — `SSoT_INDEX.md` y `ssot_manifest.yaml` describen el
**repo**, no el PK. Ningún documento gobernado fue promovido, degradado ni reclasificado.

**Por qué esta sesión.** El PK estaba al 89 % de capacidad con 359 ficheros (5 666 KB en disco)
y opera en modo búsqueda. El riesgo dominante no era el coste por consulta sino que la búsqueda
recuperase una copia desfasada y la presentase como verdad de código — ya había ocurrido dos
veces (F-R5a-1 `CharacterStatusId.cs`; F-R5c-2 `LoopScoreCalculator.cs`). Procedencia primero,
volumen después.

**Clasificación completa.** Los 359 ficheros repartidos en PERMANENTE 54 · POR-LOTE 231 ·
FUERA-ALCANCE 51 · HISTÓRICO 15 · REDUNDANTE 8. Confirmado que los documentos históricos no eran
la palanca (~8 %): lo eran el código fuera de núcleo y el bloque MidiGenPlay (~62 %).

**Decisiones.** D-PK-0 = A (retirar del PK no es gobernanza) · D-PK-1 = C (núcleo `.cs` pequeño)
· D-PK-2 = C (de MidiGenPlay solo documentos de frontera) · D-PK-3 = B (todo lo retirado queda
registrado con fecha, motivo y ruta). **D-PK-4 = B**: núcleo de **19 seams** (304 KB);
`GigManager`, `CompositionSession`, `MidiMusicManager` y `SongCompositionUI` quedan **fuera** y
se piden por lote, porque los tocó *todos* los lotes de código desde julio y una capa que
churnea no recompensa la caché. **D-PK-5**: quedan 6 documentos de frontera MGP (130 KB).
**D-PK-5b = retirar**: el `ssot_manifest.yaml` del companion (170 KB) sale; su función de
navegación la asume `MGP_Boundary_Index.md`.

**Ejecución (PK-CUT-1).** Fase 1 riesgo cero (23 ficheros, 540 KB) → Fase 2 (250, 2 906 KB) →
Fase 3-A (16, 139 KB), más 3 escapados detectados al reconciliar y 7 altas del lote RFX-1.
**359 → 80 ficheros; 89 % → ~34 % de capacidad.**

**Refrescos aplicados.** `LoopScoreCalculator.cs` (firmas pre-M4.6F-2 → `ComputeLoopScore(in
ctx, in LoopScoringConfig)` / `ComputeHypeDelta(float, in HypeThresholds)`, coincide con la
llamada de `GigManager`) y `CharacterStatusId.cs` (faltaban `NegateIncomingPositive = 404`,
`RedirectIncoming = 504`, `ResourceCounter = 993`). **F-R5c-2 y F-R5a-1 cerradas en su faceta de
PK.**

**Incidente y regla derivada.** Tras refrescar `CharacterStatusId.cs` no se actualizó su fila del
manifiesto. Menos de 24 h después, una consulta de rutina leyó esa fila, concluyó que al fichero
seguían faltándole las primitivas y escribió que *«la copia adjunta lo confirma»* — una
verificación fabricada sobre un fichero que decía lo contrario. Bajo modo retrieval un índice
rancio no es un hueco pasivo: sustituye al fichero como fuente aparente. Regla nueva
(`PK_Manifest.md` §C.1.0): **un refresco no está hecho hasta que su fila lo dice.** Detector:
reconciliar el conteo del PK contra §A en cada cierre que mueva ficheros.

**Hallazgos registrados, no resueltos aquí.**
1. **MANIFEST-2** — `Design_Composition_Variations_v0_1.md` en el PK sin fila de índice ·
   `Design_Starter_Deck_v2` vs `_DRAFT` (nombre inconsistente entre `SSoT_INDEX` y manifiesto) ·
   ~96 `.cs` sin `governs:` (Sensory 21, Tutorial 14, Tooltips 6, Backgrounds 4…) ·
   `MidiMusicManager.cs` sin bloque `governs:` pese a ser el seam de frontera ·
   `Assets/Scripts/Map` (11 ficheros) sin hogar documental · el manifiesto no gobierna
   `*.shader` · `AGENTS.md` en la raíz del repo, no citado por ningún índice.
2. **D-DOC-5, disposición debida** — `CTX-2a_Doc_Diffs_2026-08-03.md` figura pendiente en
   `CURRENT_STATE` §5 pero la invariante 13 (BPM) ya existe: contradicción interna ·
   `CONT-B_Returns_MidiGenPlay_2026-07-31.md` nunca producido ·
   `DEMO-FIXES-A_Doc_Diffs_2026-07-15.md` referenciado y ausente.
3. **Pérdida de originales** — tres ficheros clasificados HISTÓRICO «absorbido» no estaban en
   `Docs/archive/` al cruzarlos contra el árbol real: el informe de emulación de soundfont, el
   research de roguelike deckbuilders y `DOC-APPLY-2_Application_Report`. Su contenido vive en
   changelog y en `Design_Game_And_Card_Maxims`; los originales no.
4. **Fantasmas** — `CardEditorWindow_JsonImport.cs`, `CardEditorWindow_LLM.cs` y
   `CompositionInventoryWindow_Cards.cs` estaban en el PK y **no existen en el repo**: copias de
   ficheros renombrados o fusionados, del tipo que la búsqueda podía servir como verdad de código.
5. **HELD-2** — 61 ficheros del PK con U+FFFD (el ítem abierto registra 5 inspeccionados). Es
   insumo con caveat: el daño puede ser de la copia, no del repo.

**Artefactos nuevos (Capa 2 del PK, NO gobernados).**
- `Docs/PK_Manifest.md` — §A lo que hay en el PK con procedencia y estado, §B lo retirado con
  ruta y cómo pedirlo, §C reglas de mantenimiento, §D cruce contra el árbol real.
- `Docs/MGP_Boundary_Index.md` — los 67 ficheros del espejo `MGP-20260810_*` con ruta,
  last-write y «cuándo pedirlo».
- `Docs/Repo_Tree_Index.md` — 445 rutas reales de código y documentación; sustituye a la
  inferencia de rutas por `namespace` y avisa de nombres homónimos (hoy 9 × `README.md`), que el
  PK plano no distingue. Generado por `make-tree-unity.ps1`.
- `Docs/audits/PK_Audit_Report_2026-08-26.md` — informe completo con la clasificación fichero a
  fichero.

**Documentos rescatados al repo** (existían solo en el PK): `Design_Composition_Variations_v0_1.md`
→ `Docs/planning/active/`, más los dos índices y el informe. **Siguen solo en el PK y sin
comprometer**: `CSV-4b_Name_Lookup_Audit.md` y `PENDING_DOC_DIFFS_RFX-1.md` — este último es un
paquete retenido bajo D-DOC-5 cuya única copia vive en un sistema del que se retiran ficheros
por rutina.

**Docs editados:** este fichero · `CURRENT_STATE.md` §2. Sin cambios en `SSoT_INDEX.md`,
`ssot_manifest.yaml` ni `coverage-matrix.md`: los índices de Capa 2 son operativa del PK, no
autoridad, y no se registran en el índice de autoridad.

---

## 2026-08-26 — RFX-1 · Partículas de ritmo y acorde (sustituyen al floating text)

Clasificación: *semantic* (el artefacto sensorial de percusión y armonía cambia de medio) +
*operational*. **Sin cambios de SSoT, contrato, medidor, scoring ni jugabilidad.** Ningún
concepto cambia de hogar de autoridad.

**Nuevo**
- `Assets/Scripts/Enums/RhythmLane.cs` — 7 lanes, valores explícitos (se serializan).
- `Assets/Scripts/Data/RhythmFxConfigSO.cs` + `Assets/Settings/Gig/RhythmFxConfig.asset`.
- `RhythmParticleEmitter.cs` — banco de `ParticleSystem` pre-instanciados por músico.
- `RhythmParticleMidiListener.cs` — consumidor `IMidiNoteListener` + `IChordListener`.
- `RhythmFxTester.cs` + `Assets/Scenes/RhythmFxSandbox.unity` — **dev, fuera del build y
  fuera del PK**.
- 7 × `Assets/Materials/Mat_RhythmFx_*.mat` + sprites; objeto `RhythmFx` con 7 hijos
  `ParticleSystem` en `BandCharacter - Base.prefab`.

**Modificado**
- `FloatingTextMidiListener.cs` — guards `showPercussionNotes` / `showDrumKick` /
  `logChords` + contadores de smoke.

**Defecto corregido.** El bombo emitía **dos** floating texts:
`MidiMusicManager.HandleMidiEvents` llama a `OnMidiNote` (bucle genérico) **y** a
`OnDrumKick` (hook de bombo) para las notas 35/36, y `OnDrumKick` no tenía toggle. Por la
misma razón `RhythmParticleMidiListener` **no** implementa `IDrumKickListener`.

**Decisiones.** D1=A un `ParticleSystem` por lane (no atlas compartido) · **D2=A escucha
directa de `MidiMusicManager`, NO `SensoryEventBus`** — una nota MIDI es render de audio a
8–16 Hz, no un cambio de estado visible; razonamiento en `Design_Sensory_Contract_v0_1.md`
§6.1 · D3=B ráfaga de acorde al **cambio**, no a cada ataque · D4=A el emisor vive en el
prefab del músico y se resuelve desde `e.anchor` · D5=B el FT de acorde se mantiene junto a
las partículas durante desarrollo · D6=A las 7 lanes se autoran en Base y las variantes
heredan (la propiedad de pista se resuelve en runtime: cualquier músico puede ser el
batería) · D7=A el SO posee el movimiento y se renuncia a la preview de partículas del
editor, sustituida por el sandbox en Play mode · D8=A `size` y `lifetime` son absolutos en
el SO, no multiplicadores sobre el prefab · **D9=A la ráfaga de acorde exige `chordMinNotes`
(3) notas simultáneas** — `MidiMusicManager` levanta `OnChord` para cualquier canal no-drum
con 2+ notas, así que los dobles del bajo y las díadas melódicas leerían como armonía ·
D10=A `CharacterAnimator.emitoOnBeat` apagado en Base.

**Verificado.** ST-RFX-1..10 PASS. ST-RFX-9: canal 9 resuelto al propietario de la pista de
Rhythm. ST-RFX-4: ráfagas de acorde solo en el portador de armonía (filtro D9 operativo).
ST-RFX-6: sorting sincronizado (orden 11 delante, 1 detrás). ST-RFX-10: el cambio de
composición de banda re-apunta correctamente.

**Abierto, trasladado a RFX-2.** El clamp de `LaneFor` y la ausencia de diagnóstico para
percusión no mapeada. Ambos cerrados en RFX-2.

---

## 2026-08-26 — RFX-2 · Escalera de complejidad de acorde + corrección del rango GM + resolución de articulación de bajo

Clasificación: *semantic* (el significado de la partícula de acorde pasa de «hubo armonía» a
«hubo armonía de esta densidad») + *operational* + **authority** (entra un ask nuevo en el
registro de frontera). **Sin cambios de SSoT, contrato, medidor, scoring ni jugabilidad.**

**Decisiones.**
- **D-S2-CHORD = A** — la escalera se indexa por un **recuento**, nunca por
  `ChordEvent.quality`: `quality` es null en cada LABEL MISS, así que una escalera indexada
  por calidad tendría huecos justo donde el pipeline de etiquetas falla.
- **D1 = B** — el recuento es de **clases de altura distintas**, no de `notes.Count` crudo.
  Refina la función de conteo de D-S2-CHORD; **no la revierte**. Un power chord voiceado
  root/quinta/octava son 3 notas crudas y 2 clases; contar crudo dibujaría la tríada. Los
  nombres de los peldaños son armónicos, así que el conteo debe serlo. Implementado con
  máscara de 12 bits, **sin asignación**, porque corre antes de que la detección de cambio
  pueda suprimir un rasgueo repetido.
- **D2 = B luego A** — `RhythmLane.Chord` se conserva como fallback de autoría; se retira
  cuando `ChordLadderFallbacks` marque 0. **El valor 7 queda reservado para siempre**
  incluso tras la retirada. El fallback consulta `RhythmParticleEmitter.IsLaneReady` y **no**
  el retorno de `Emit()`: `Emit()` devuelve false tanto por «no autorada» como por
  **throttle**, y confundirlas haría que un peldaño meramente estrangulado dibujase una
  **segunda** ráfaga en la lane heredada — el throttle produciría más partículas, no menos.
- **D3 = A** — `chordMinNotes` sigue siendo una puerta sobre notas **crudas** en 3. Coste
  aceptado y explícito: un power chord de dos notas desnudo nunca hace ráfaga.
- **D-S2-PERC = A** — corregido el clamp.
- **D5 = B** — tintes en rampa monótona de luminancia Rec.709 dentro de una sola familia de
  tono. La rampa sube por el canal **verde** (peso 0.7152 frente a 0.0722 del azul) y baja
  el azul, en vez de escalar los tres canales: escalar hacia el blanco disolvería la familia
  de tono justo donde hace falta intacta.
- **D-S2-BASS = C** — diferida. Ask **MGP-BASS-ARTIC-EVENT-1** presentado hacia B.

**Cambiado.** `RhythmLane.cs` (+5 valores, **append-only**) · `RhythmParticleEmitter.cs`
(+`IsLaneReady`) · `RhythmParticleMidiListener.cs` (check de rango, escalera, fallback, dos
diagnósticos una-vez-por-nota, contador `ChordLadderFallbacks`) · `RhythmFxTester.cs`
(ciclo de escalera, inyección de nota e inyección de acorde) · `RhythmFxConfig.asset`
(+5 entradas de lane) · 4 × `Mat_RhythmFx_Chord*` + 5 × `PS_Chord*` en `BandCharacter - Base`.

**Defecto corregido (D-S2-PERC).** `Mathf.Clamp(e.note, 35, 81)` no rechaza la entrada fuera
de rango: la **promueve** al límite más cercano. Toda nota de canal de batería por debajo de
35 se convertía en 35 = `AcousticBassDrum`, así que sticks (31), square click (32) y
metronome click (33) dibujaban cada uno un bombo fantasma — en el downbeat, donde se espera
un bombo real y el falso es por tanto **invisible como bug**. Sustituido por un check de
rango que descarta la nota, más dos diagnósticos una-vez-por-número-de-nota (fuera de rango;
y nota GM válida que cae en el bucket `Perc`, no autorado a propósito).

**Hallazgo de test — F-RFX2-1.** ST-RFX-18 se escribió como intestable y **no podía fallar
ni aprobar**. `RhythmFxTester.Fire()` llama a `RhythmParticleEmitter.Emit(lane, …)` — al
**emisor**, con la lane ya decidida — y nunca toca al listener. Así que `chordMinNotes`, la
detección de cambio, `LadderFor`, `IsLaneReady` y todo el fallback D2=B quedan fuera del
alcance del driver de groove, y ningún contador del listener se mueve haga lo que haga el
groove. Corregido añadiendo **inyección de acorde** (`ChordEvent` sintético a través de
`OnChord`) con seis presets. Regla derivada: *un test que atraviesa el emisor no dice nada
sobre el listener.*

**Hallazgo de contenido — F-RFX2-2.** Una progresión arpegiada **no produce partícula de
acorde, y es correcto**. `MidiMusicManager` agrupa NoteOns por canal y por tick y levanta
`OnChord` solo si el grupo tiene más de una nota; un arpegio pone cada nota en su propio
tick, así que el filtrado ocurre **aguas arriba** de `chordMinNotes`. Una partícula de
acorde marca un acorde **atacado**, y un arpegio no es un ataque. Registrado porque de otro
modo se re-reportará como bug.

**Hallazgo de contenido — F-RFX2-3.** Verificado contra el export del inventario de
progresiones (48 patrones, 6 paletas): el vocabulario de grados llega hasta séptimas
(`V7`, `im7`, `Imaj7`, `iim7`, `iiø7`, `VII°`, `#ivdim7`) con una novena (`IV9`) y una sexta
(`IV6`), y **no contiene ninguna calidad sin tercera**. Peldaños alcanzables hoy:
`ChordTriad`, `ChordSeventh` y, raramente vía `IV9`, `ChordExtended`. `ChordSingle` y
`ChordPower` quedan **dormidos**: correctos, sin coste, y no un defecto. Si deben ser
alcanzables es una pregunta de **contenido**, no un ask de frontera — dirección de roadmap.

**Verificado.** ST-RFX-11..20 y 22..23 PASS. **ST-RFX-21 NO demostrado** — es la única
prueba que separa D1=B de un conteo crudo, porque todos los peldaños observados hasta ahora
tienen `raw == clases`. Queda como ítem abierto en `CURRENT_STATE.md` §4.

---

## 2026-08-26 — DOC-APPLY-3: tres paquetes de doc diffs aplicados en una pasada (CSV-4c + R5-d + HUD-COMP-1)

Clasificación: *operational* + *structural* + *semantic* + *lifecycle*. **Documentación pura:
cero cambios en código, prefabs, escenas o assets.** 43 diffs sobre 19 documentos.

**Por qué una sola sesión y en este orden.** Tres paquetes llevaban sin aplicarse hasta
solaparse sobre los mismos documentos: CSV-4c (16 diffs, desbloqueado desde 2026-08-10), R5-d
(20, HELD, código entregado 2026-08-26) y HUD-COMP-1 (7, cerrados el mismo día).
`CURRENT_STATE`, `changelog-ssot` y `coverage-matrix` recibían diffs de los tres. Se aplicó el
orden cronológico estricto **CSV-4c → R5-d → HUD-COMP-1** —la lección de DOC-APPLY-2
(2026-08-08, 50 ítems): aplicar el paquete nuevo primero produce anclas no encontradas en
cascada— y los tres ficheros compartidos se editaron **una vez cada uno, fusionando**.

**El hallazgo de la pasada: una invariante que ya estaba ocupada.** `PENDING_DOC_DIFFS_R5d.md`
pedía crear la **invariante 12** de `SSoT_Runtime_CompositionSession_Integration` §8, con ancla
marcada VERIFICADA. Para cuando se aplicó, §8 llevaba **13** invariantes: la 12 es el *singer
voice seam* (SINGER-1) y la 13 la resolución/cacheo de BPM (CTX-2a), ambas citadas desde
`coverage-matrix`, este changelog, `CURRENT_STATE` y `SSoT_Dev_Mode`. Renumerar habría roto seis
referencias vivas para respetar un número redactado antes de que el documento creciera. La
inyección de pista con alcance de render queda como **invariante 14**; la de HUD-COMP-1, como
**15**. Contenido intacto, número corregido, nota dentro del propio documento. *Es el mismo
error de clase que CSV-4c existe para no repetir: un dato que entra en documentación sin
comprobarse contra el documento real.*

**CSV-4c — el índice inverso carta→bundle (16/16).** D-CSV-16 cerrada con herramienta.
`SSoT_Editor_Authoring_Tools` §17 pasa de siete a **ocho vistas** (`Cards → Bundles`, §17.13
nueva), gana la columna `cards:` en Style Bundles, los flags `UNREACHABLE` / `UNSOURCED` /
`UNWIRED-SRC` (§17.6), dos campos en el esquema de bundles y un esquema de export nuevo
(§17.8), y §17.10 se reescribe de *hueco conocido* a *cerrado* conservando el registro
histórico íntegro. **Tres flags y no uno, a propósito:** la cadena es `bundle ← carta ←
catálogo/mazo ← músico/roster` y cada tramo roto pide una reparación distinta; colapsarlos haría
borrar un bundle correcto porque el catálogo de encima está roto. El cuarto salto **no** se
comprueba: `UNREACHABLE` es **suelo, no censo**. Primera medición: **18 de 35 bundles
alcanzables, 17 muertos, 10 de ellos Bassline**. La cifra de CSV-4 (14 de 33 progresiones)
queda **histórica y debe re-medirse, no re-citarse**. Hallazgo lateral: identificado el
generador de los nombres `*_Payload_<Role>_StyleBundle` —`CardEditorWindow`, dos rutas, ambas
derivando del nombre del payload—, lo que desbloquea el punto muerto de
`Design_Asset_Naming_v0_1` §7. También: `SSoT_Dev_Mode` §9.20 nueva (smoke ST-CSV4c-1..9).
Decisiones D-CSV4c-1=C · -2=B · -3=B · -4=B · -5=B.

**R5-d — Overload como carta Action (20/20).** Sin cambio de hogar primario.
`SSoT_Status_Effects` §5.10 gana la regla de consumo por coste de carta y **degrada el pasivo a
fallback** (`OverloadConsumerEnabled` default **OFF**, D-R5-20=B — verificado en código);
`SSoT_Card_System` §10.5 gana dos razones (`NoRunningLoop`, `Resource`) y una tabla de
precedencia renumerada a siete; `SSoT_Runtime_CompositionSession_Integration` §5.4 + inv 11
ganan la cláusula de bonus loop y §8 gana la **invariante 14** (inyección de pista con alcance de
render — un concepto que antes no existía); `SSoT_Gig_Combat_Core` §14.3 gana la excepción de
Seam C y §14.4 la viñeta de puerta ortogonal; `SSoT_Audio` gana **§4.7** (solo duck, tercer
plano) y la **invariante 19**; `SSoT_Card_Authoring_Contracts` gana §5.3a (par de coste de
recurso) y §5.6c (discriminador `GrantBonusLoop`). Decisiones D-R5-20..26 en
`RosterExpansion_Sub_Roadmap` §2; **D-R5-27 sigue abierta** y ningún diff aplicado depende de
ella.
**El coste es un campo de definición, nunca un `CardEffectSpec`** — los specs corren en
`CardBase.ExecuteEffects`, después de comprometer la jugada, así que un coste ahí permitiría
jugar la carta con el recurso vacío y fallar en silencio: carta gastada, efecto no. Y es un par
genérico `(statusKey, amount)`, no un campo `voltageCost`, porque el contenedor se indexa por
primitiva mientras la variante es la autoridad (D-R5-26=A).
**Estado documentado con marca explícita: implementado, SIN verificación de smoke.**
ST-R5d-1..15 no se han ejecutado (**D-DOC-2 = A**): se documenta con la marca en vez de retener
los diffs otro ciclo, porque llevan retenidos desde agosto y la deuda ya produjo este
solapamiento.

**HUD-COMP-1 — Composition View v1 (7/7).** `SSoT_Gig_Combat_Core` gana **§15**, la primera
definición gobernada de la tira de composición: qué muestra, identidad de fila
`"{musicianId}|{role}"` (BASS-1 en el HUD), estados de fila, aviso de loop final por **forma
además de color**, granularidad de pendiente por músico/parte, presupuesto de texto en reposo.
`SSoT_Runtime_CompositionSession_Integration` gana **§5.5** (tres seams de solo lectura) y la
**invariante 15**. **La UI muestra la tonalidad renderizada, nunca la del modelo** — las dos
divergen legítimamente cuando una carta de Backing adopta, y mostrar el modelo sería mentir
exactamente cuando el jugador necesita la verdad.
**Reversión explícita, marcada como tal:** `Design_Track_Card_Levels_v0_1` §7 sustituye el
numeral romano por **pips** (§7.1 nueva). Motivo: el numeral colisiona con los grados armónicos
(I, V, vi) que el juego ya usa para acordes — el mismo símbolo significando dos cosas en la
misma pantalla, y una de ellas en la tira donde el jugador lee armonía. No se aplicó en
silencio.
`Design_Sensory_Contract_v0_1` registra el floater `▲` como **excepción documentada** al
`SensoryEventBus` (**D-DOC-3 = A**), abierta para R7: el bus no tiene aún un tipo de evento con
granularidad de fila, e inventarlo es trabajo de R7, no de una sesión documental.
**Registrado como no implementado, deliberadamente:** el nivel de pista (R7, el campo del modelo
no existe) y el estado de fila «silenciada» (definido sin fuente de datos). **Bug conocido
diferido:** la línea `Instrument:` del hover no resuelve de forma fiable — el seam y la clave de
tres segmentos son correctos, falla el momento de la consulta.

**Deuda que NO se salda aquí.** `PENDING_DOC_DIFFS_R5.md` y sus tres addenda **no se han
aportado en ninguna sesión**; sus **siete diffs HELD** (D1, D2, D3, D7, D8, D10, D11-original)
siguen sin aplicar y su retirada es criterio de cierre explícito de R5. Hay que recuperarlos o
declararlos perdidos y re-derivarlos desde el registro de R5-a/b/c. **R5 no pasa a CLOSED:**
faltan esos siete diffs, ST-R5d-1..15 y D-R5-27.

**Deuda de código detectada, no de documentación (DD-R5d-20).** `CardLLMPromptBuilder` enumera
los discriminadores de efecto **a mano** y lista seis; el importador acepta siete desde R5-d. El
generador LLM **nunca emitirá `GrantBonusLoop`** hasta que se añada allí. A diferencia de los
alfabetos de enum de la etapa 1, que salen de `Enum.GetNames()` y se auto-actualizan, ese bloque
envejece en silencio. Registrado en `Report_CardLLM_Pipeline.md`; sin lote asignado.

**Autoridad.** Ningún concepto queda con dos hogares. `Composition_View_Spec.md` se registra
como **reference (planning), no autoridad**: la tira se define en `SSoT_Gig_Combat_Core` §15.
`ssot_manifest.yaml` se tocó por un solo motivo (DD-R5d-19): los `CardEffectSpec` se gobiernan
**por carpeta**, no por fichero, así que `GrantBonusLoopSpec.cs` no necesitaba ruta nueva — pero
la invariante que enumera el vocabulario activo llevaba tres specs de retraso y se corrigió.
`SSoT_INDEX.md` recibe el alta de referencia de HUD-COMP-1 D-06.

Ficheros retirables del PK: `CSV-4c_Doc_Diffs.md`, `PENDING_DOC_DIFFS_R5d.md`,
`PENDING_DOC_DIFFS_HUD-COMP-1.md`.

**Cierre en limpio — D-DOC-5 (mismo día, decisión de usuario).** Todo input que no está en el
Project Knowledge se declara **perdido**, no pendiente. Afecta a tres cosas y ninguna se deja
como deuda abierta:

1. **`PENDING_DOC_DIFFS_R5.md` + addenda R5-a/b/c — PERDIDOS.** Sus siete diffs HELD (D1, D2, D3,
   D7, D8, D10, D11-original) no se aplicarán. **No dejan hueco de contenido, y la razón es
   estructural, no optimista:** DOC-APPLY-R5 los retuvo precisamente porque describían el loop de
   bonus, el solo y Overload-como-carta *cuando ese código no existía*. El código se entregó en
   R5-d y quedó documentado el mismo día por los 20 diffs de `PENDING_DOC_DIFFS_R5d.md`, escritos
   contra el código real y con anclas verificadas. Los tres HELD que apuntaban a
   `SSoT_Runtime_CompositionSession_Integration` cubrían el territorio que hoy ocupan §5.4, §8
   inv 11 y §8 inv 14. Lo verdaderamente perdido es el **rationale de redacción anterior al
   código** — qué alternativas se descartaron antes de escribirlo. No es reconstruible y no se
   inventa. Registro completo: `RosterExpansion_Sub_Roadmap.md` §3.1.
2. **`Composition_View_Spec.md` — PERDIDA.** La fila que DOC-APPLY-3 acababa de dar de alta en
   `coverage-matrix` y `SSoT_INDEX` **se retira**: un índice gobernado no puede apuntar a un
   fichero que no existe. `SSoT_Gig_Combat_Core.md` §15 pasa de «resumen gobernado de una spec de
   planning» a **único registro de la tira**, y lo dice en su encabezado — no hay documento
   aguas arriba con el que reconciliar.
3. **`CLOSEOUT_HUD-COMP-1.md` — PERDIDO.** Las cifras de smoke de HUD-COMP-1 (11 PASS, ST-6b y
   ST-10 diferidos) quedan **sin fuente independiente**, sostenidas sólo por el propio paquete de
   diffs. Anotado como tal.

**Consecuencia de gobernanza: R5 queda con un único criterio de cierre pendiente — ST-R5d-1..15.**
«Retirar los cuatro ficheros `PENDING_DOC_DIFFS_R5*`» deja de ser criterio de salida.

**Regla que sale de la pérdida.** Un paquete de diffs retenido es un fichero suelto sin dueño: no
vive en carpeta gobernada, no aparece en el manifiesto, y nada obliga a adjuntarlo a la sesión
siguiente. Retener por la razón correcta y **no fijar fecha de consumo** es exactamente cómo se
pierde. En adelante: **un paquete retenido nombra en su propia cabecera el lote que lo consume; si
ese lote cierra sin consumirlo, se declara perdido en ese mismo cierre, no más tarde.**

---

## 2026-08-21 — R5-a / R5-b / R5-c: Voltage, generación pasiva y Overload pasivo (**R5 queda PARCIAL**) + DOC-APPLY-R5 (2026-08-23, parcial)

**Tres sub-fases cerradas el 2026-08-21; el lote R5 NO cierra.** Lo que sigue separa lo
construido de lo que se dio por construido y no lo estaba.

**R5-a — el estado.** `Voltage`: primitiva propia `ResourceCounter = 993` (rango Meta,
**D-R5-7=A**), `Additive` / `MaxStacks 9` / `DecayMode None` / `TickTiming None`, en
`StatusEffectCatalogue_Musicians`, portador único Conito. Contador puro: sin efecto intrínseco,
el significado lo pone el consumidor. Se rechazó reutilizar `ResourceGenerationModifier = 992`
porque Voltage **es** el recurso, no un modificador de su generación. **Alcance gig**
(**D-R5-8=A**), y la razón importa: `GigManager.ResetSongScopedStatuses` no es un barrido por
categoría sino una **allowlist literal de dos primitivas** (`DamageUpFlat` = Flow,
`TempShieldTurn` = Composure), y además se invoca desde `StartCompositionSession`, es decir al
**abrir** la canción siguiente y no al cerrar la anterior — de modo que un estado generado en los
turnos entre canciones se borraría justo cuando la canción empieza. El esqueleto original de la
ficha de Voltage afirmaba lo contrario ("el boundary de canción sí lo limpia"); la verificación
empírica lo desmintió y la entrada se **sustituyó**, no se matizó. Dos verdades de código que
nunca se habían escrito quedan fijadas en el SSoT: **`TickTiming.None` significa "en todos los
timings", no "en ninguno"** (el filtro de `Tick` solo descarta timings definidos que no coinciden;
lo que impide el decay es `DecayMode.None` en solitario), y **el contenedor está keyed por
primitiva, no por `StatusKey`** ⇒ una instancia por primitiva y portador, que es la razón de fondo
de la guarda dual y del "toda semántica nueva pide primitiva propia". Deuda de herramienta
registrada: el `StatusEffectWizardWindow` no escribe `isDefaultVariant`, `iconSprite` ni
`description`, y nombra el asset por primitiva y no por variante. **ST-R5a-1..5 + 6R PASS.**

**R5-b — la generación.** Hook pasivo **+1 Voltage por jugada genuinamente consumida de Conito**,
colocado en la rama `if (ok)` de `GigManager.TryConsumePlay` (**D-R5-5=A**). El punto no es
estético: es el único sitio por el que pasan las dos rutas de juego con el intérprete ya resuelto,
y colgar el hook del **consumo** y no del retorno evita el falso positivo de la rama
`musician == null`, que devuelve `true` sin consumir. Se rechazó suscribirse a `CardPlayedEvent`
porque ese evento **no lleva el intérprete**. Cuentan todas las jugadas consumidas, acción y
composición, **coste 0 incluido** (**D-R5-10=A**): bajo D-ECON-6=DEFER todas las starter son coste
0, así que excluirlas habría hecho Voltage inalcanzable con el contenido actual. Restricción a
Conito por identidad de músico (**D-R5-9=A**), sin marcador autorable. Interruptor en
`GigFlowSettingsSO.GenerateVoltageOnConsumedPlay` (**D-R5-12=A**, default ON, leído por jugada ⇒
conmutable en caliente) — es regla de gig, no debug. Dos conductas contraintuitivas, ambas
predichas antes de ejecutar la suite y registradas como contrato, no como hallazgo: **genera quien
paga el presupuesto**, de modo que una carta `AnyMusician` facturada a Conito genera y una carta de
Conito facturada a otro no; y con el toggle en ON las cartas `DEV_Voltage_*` dejan de ser
instrumentos neutrales (aplican su delta **y** disparan el hook), por lo que la aritmética de los
runbooks de R5-a solo vale con el toggle en OFF. Techo medido: **+2 Voltage por periodo**.
**ST-R5b-1..6 + 7R PASS.**

**R5-c — el consumidor.** `StatusEffectContainer.SpendStacks(id, n) → int` (**D-R5-18=C**): gasto
explícito de recurso, gasta `min(stacks, n)`, dispara `OnStatusChanged`/`OnStatusCleared` y **no**
publica `StatusAppliedEvent`, porque gastar un recurso no es aplicar un status. Las dos
alternativas se descartaron por conducta, no por gusto: `ConsumeOnTrigger` guarda
`Decay == ConsumeOnTrigger` y sobre un status `DecayMode.None` sería un **no-op silencioso** —
multiplicador cobrado sin pagar —, y `Apply(-n)` publicaría un delta negativo en el bus, una
afirmación falsa. Encima de esa API, **Overload pasivo**: al cierre de cada loop de composición, si
el portador tiene ≥ `OverloadThreshold` (6) stacks, gasta `OverloadCost` (6) y multiplica **la
contribución de ese loop** a SongHype por `OverloadHypeFactor` (×1.5). Tres precisiones que
costaron decisión propia. (1) El consumidor va **al inicio** de `OnCompositionLoopFinished`
(**D-R5-16=A**) porque `ComputeLoopScore`/`ComputeHypeDelta` viven dentro de
`TriggerAudienceMicroReactions`, que es la primera llamada de ese método: colocarse antes permite
afectar al loop **que acaba de cerrarse** y elimina la necesidad de estado pendiente entre loops y
de su limpieza en el boundary de canción. (2) El factor se aplica sobre **`hypeDelta`**, no sobre
el `loopScore` crudo (**D-R5-17=A**, corrige explícitamente la formulación previa "multiplicador de
LoopScore", emitida antes de leer el seam): `ComputeHypeDelta` es una función escalonada y escalar
su entrada da un efecto que a veces es nulo y a veces desproporcionado. (3) El coste se paga
siempre al cruzar el umbral y el factor solo si el delta es positivo (**D-R5-19=B**), preventivo
frente a contenido futuro con penalizaciones. `meters.SongHypeDeltaMultiplier` **no se muta**: es
configuración persistente del encuentro. Umbral 6 / coste 6 (**D-R5-14=A**) se fijó contra el dato
medido en R5-b (+2/periodo ⇒ ~3 periodos por carga), sustituyendo el 3/3 que se había asumido antes
de existir esa medición. Regla de tuning heredada: si no dispara en canciones cortas se **baja el
umbral**, nunca se sube la generación. **ST-R5c-1..9 PASS a la primera.**

**Hallazgo de gobernanza — F-R5c-4 (por qué R5 no cierra).** El alcance R5 aceptado **antes** de
escribir código —fila R5 del sub-roadmap, `D-R0-5=A` (Overload es Action-domain, **carta
jugable**), `D-R0-12` (coste 2, **Voltage ≥ 3**), `D-R5-4=A` (solo de un loop por inyección con
alcance de render), `D-R5-6=B` (el loop de bonus no refilla ECON-1)— define Overload como *carta
que concede un loop de bonus con un solo de guitarra de Conito encima de la base*. Lo construido en
R5-c es *un disparo automático que multiplica el hype ×1.5*. **D-R5-13/14/15 hicieron esa
sustitución sin citar ni una sola de las decisiones anteriores, y ninguna quedó registrada como
revertida.** Lo entregado es una **capa adicional** sobre el mismo recurso, no el finisher de R0.
Consecuencia: **R5 = PARCIAL** (**D25**), el alcance no construido pasa a **R5-d**, y la
sustitución queda registrada en el ledger (**D26**) en vez de quedar implícita. Abiertas para
R5-d: **D-R5-20** (convivencia disparo automático ↔ carta), **D-R5-21** (umbral 6 vs ≥3),
**D-R5-22** (otros consumidores de Voltage).

**DOC-APPLY-R5 (2026-08-23) — aplicación PARCIAL, deliberada.** De los 26 diffs acumulados se
aplican **19**; **siete quedan HELD** (D1, D2, D3, D7, D8, D10 y el D11 original) porque describen
el loop de bonus, el solo y Overload-como-carta — **código que no existe**. Aplicarlos habría
introducido divergencia doc↔código *a propósito*, que es justo lo que el invariante "code and docs
may diverge; when they do, identify the divergence explicitly" existe para impedir. Por la misma
razón, y **rompiendo la convención de paquetes** (el fichero de diffs se retira al aplicarse), los
cuatro ficheros `PENDING_DOC_DIFFS_R5*` **no se retiran**: se anotan con qué quedó aplicado y qué
retenido, con fecha, y se consumen al cerrar R5-d. Docs editados: `SSoT_Status_Effects.md` (§2.1 ·
**§3.0 nueva** · **§5.10 nueva** · §6) · `SSoT_Gig_Combat_Core.md` (**§3.1.1 nueva** · **§3.3.1
nueva** · §14.4) · `SSoT_Scoring_and_Meters.md` (§3.3) · `SSoT_Editor_Authoring_Tools.md` (§6.3) ·
`RosterExpansion_Sub_Roadmap.md` (ledger R5 · nota de sustitución · fila R5 PARCIAL · fila R5-d) ·
`CURRENT_STATE.md` (§1/§3/§5) · `coverage-matrix.md` · este fichero. **Sin cambios** en
`SSoT_INDEX.md`, `ssot_manifest.yaml` ni `SSoT_Runtime_CompositionSession_Integration.md` — este
último precisamente porque sus tres diffs son los HELD.

**Hallazgos menores registrados, no aplicados como diff:** **F-R5c-2** — la copia de
`LoopScoreCalculator.cs` en project files está desfasada (expone sobrecargas sin parámetros de
config que `GigManager` ya no usa); refrescar. **F-R5a-1** — la copia de `CharacterStatusId.cs`
estaba desfasada al abrir R5 (le faltaban `NegateIncomingPositive = 404` y `RedirectIncoming =
504`); refrescada en R5-a. Lección operativa: una auditoría de ids libres no puede apoyarse solo en
el enum, hay que cruzarlo con el registro CSO, que en este caso estaba más al día que el propio
contrato de serialización.

---

## 2026-08-11 — PRES-1 (+1b/1c) cierre + DOC-APPLY-PRES1 + apertura de R5

**PRES-1 cerró el 2026-08-11** (15/15 smokes PASS, 0 diferidos; ST-PRES1-1..11d). Cuatro
superficies: **Psychic Wave v2 → v4** (cover→hold→uncover ancladas al performer; inversión de
color real vía `Blend OneMinusDstColor OneMinusSrcAlpha` con fuente premultiplicada — GrabPass no
existe en URP y ningún SRP texture contiene un canvas Screen-Space-Overlay, así que leer el
framebuffer no es caro sino imposible; posición de viewport por `ComputeScreenPos` y no por UVs
de sprite, que en una `Image` sin sprite son cero en todos los vértices; radio de cobertura
calculado por jugada; producción 0.45/0.30/0.70/0.12 ≈1.45 s; **frente de tinte v2/v3 retirado**,
`Image` legacy force-disabled en `Awake`) · **floater de redirect de Spotlight** (dos ramas; el
objetivo original lo nombra el MISMO selector puro del camino normal —
`SelectDefaultMusicianTarget`, extracción behaviour-preserving para que camino y floater no
puedan divergir; la rama `RandomMusician` ancla en el protegido porque nombrar al original
exigiría tirar `Random.Range` y desplazar toda la secuencia de RNG del gig; supresión del no-op
visual con log positivo; **cierra D-R4-8**) · **reveal de gustos compuesto en el tooltip de
hover** + icono persistente (panel retirado; `IsTastePanelWired` re-semantizado — ahora informa
del icono; encabezado en negrita; **cierra D-R4-10**) · **outline de sprite M1.7 RESTAURADO como
highlight de hover** (la llamada se había perdido en la historia del repo y el proyecto trataba
la capacidad como inexistente; toggle centralizado en `CharacterBase.OnPointerEnter/Exit` para
que todo tipo de personaje presente y futuro lo herede sin edición por subclase; **no es feature
nueva** — registro de lifecycle explícito para que una auditoría futura no la lea como tal).

**Decisiones:** D-PRES1-1=B+ · D-PRES1-2=A · D-PRES1-3=A · D-PRES1-4=A · D-PRES1-5=A
(supersedida por B+) · **D-PRES1b-1=B** (revierte una recomendación previa de usar una `Image` en
`HighlightRoot`: el shader M1.7 existía en el repo) · D-PRES1b-2=A (canal `HighlightRoot`
conservado inerte y null-guardeado) · D-PRES1c-1=A · D-PRES1c-2=A (los síntomas de
melodía/tonalidad se investigan en MidiGenPlay, MGP-TONALITY-1, no aquí).

**Encoding fix (D-PRES1-4=A):** `AudienceCharacterCanvas.cs` contenía 7× U+FFFD REPLACEMENT
CHARACTER — pérdida irreversible, no un mis-encoding recuperable. Cuatro estaban en **copy ESP
visible al jugador** de la tester build (`¡Súper!`, `persuasión`, `está`, `posición`), lo que
socavaba directamente D-REPLAN-1 (comprensión en español sin asistencia); tres en comentarios.
Restaurados como UTF-8. Causa probable: guardado como CP1252/Latin-1 releído como UTF-8. **El
resto del repo no se ha barrido** — abierto en `CURRENT_STATE.md` §4.

**Hallazgo F-PRES1b-1:** `SelectDefaultMusicianTarget` elegía el `CurrentStress` absoluto más
alto; bajo el medidor invertido S5e, el músico **más sano**. El comparador no se volteó en S5e
porque el selector lee el campo crudo, fuera de la API direction-agnostic que S5e sí protegió.
**Resuelto al abrir R5 — D-R5-2=A** (más cercano al Breakdown = absoluto más bajo). Cambio de
gameplay; ST-R5pre-1..4 + regresión ST-PRES1-4/-6 debidos.

**DOC-APPLY-PRES1 (D-R5-1=A, fase de apertura de R5)** aplicó los diffs de
`PENDING_DOC_DIFFS_PRES1.md` + `PENDING_DOC_DIFFS_PRES1c.md` (ambos retirados al aplicar; HELD-1
quedó resuelto por PRES-1b, HELD-2 migrado a `CURRENT_STATE.md` §4): `SSoT_Status_Effects.md`
§5.9 · `SSoT_Audience_and_Reactions.md` §6.4 + §8 · `Design_Sensory_Contract_v0_1.md` (evento,
Psychic Wave v4, superficies de presentación de personaje, nota de logs — sigue `planning`) ·
`RosterExpansion_Sub_Roadmap.md` (ledger de apertura de R5) ·
`SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8.11 · `CURRENT_STATE.md` (§1/§3/§4/§5) · esta entrada ·
`coverage-matrix.md`. **Enmiendas declaradas:** D10 se aplica como resuelto y no como pregunta
abierta (la decisión se tomó el mismo día); la viñeta del encabezado en negrita de §6.4 queda
**en espera de ST-PRES1-7b**, que verifica que TMP renderiza `<b>` en lugar de imprimirlo literal.

**R5 ABIERTO 2026-08-11** (Conito Overload — lote solo, toca invariantes de sesión). Fase R5-pre:
fix de targeting (D-R5-2=A), cierre de F-R4-3 (D-R5-3=A), retirada del log `[PRES-1][Selector]`
tras sus smokes, pasada de prefab (objeto `TastePanel` + campos muertos `tastePanelRoot` /
`tasteText`). Fase siguiente: **R5-inv**, la review de invariantes de sesión previa al núcleo de
Overload.

---

## 2026-08-10 — R4 (Finishers I) cierre + DOC-R4 (doc-update)

**R4 cerró el 2026-08-10** con las cuatro piezas entregadas: **Psychic Wave v2**
(`ApplyStatusEffect(earworm, +2, AllAudienceCharacters)` sobre el AoE de Vibe; la rama AoE
excluye `IsBlocked` — comportamiento verificado, no bug; overlay full-screen vía
`PsychicWaveOverlayController` dedicado sobre el bus) · **C2 Spotlight/Taunt** (primitivo nuevo
`RedirectIncoming = 504`; hook previo en `ResolveTargetsFor` para `Musician`/`RandomMusician`,
`AllMusicians` exento; guard doble primitivo+key; ciclo Composure ⇒ 1 turno de audiencia sin
código de expiración propio) · **Read the Room** (`RevealPreferencesSpec`, RewardPool Sibi
coste 0; el spec no transporta datos de gusto — `AudienceCharacterData` posee los datos, el
canvas la presentación) · **Keep Cool retarget** `Self`→`Musician` (regresión de tutorial
ST-R4-9 PASS). **ST-R4-1..10 PASS · V-R4-MODAL PASS** — este último salda la deuda auditiva
que R3 dejó abierta por falta de contenido: la melodía sobre parte modal resuelve contra el
modo impuesto.

**Decisiones:** D-R4-2=defer-A · D-R4-3=A · D-R4-4=A · D-R4-5=A · D-R4-6=A · D-R4-9
verificada empíricamente · **abiertas** D-R4-7 (VFX v3) / D-R4-8 (legibilidad del taunt) /
D-R4-10 (reveal a hover) · **D-R4-1 heredada, sigue abierta** — dirección decidida (el público
debe juzgar lo que suena), cableado **prohibido**; lote propio antes de R8.

**Hallazgos:** **F-R4-1** — la verificación V5 de R0 afirmaba «one shared target list serves
all specs on a card»; el código resuelve **por spec** (equivalente para `All*`, no para
`Random*`). Corrección aplicada en los **tres** sitios: `SSoT_Card_System.md` §8.2 ·
`RosterExpansion_Sub_Roadmap.md` §9 · `Design_Starter_Deck_v2_DRAFT.md` §7. · **F-R4-2** —
compás/tonalidad se muestran al jugador como nombres de enum (`SixEight`); sin lote. ·
**F-R4-3** — `StatusEffectWizardWindow` no escribe `statusKey` (assets irreconocibles sin
error); recomendado colarlo al abrir R5.

**DOC-R4 (documentación pura — sin código, sin assets, sin smokes)** aplicó los once diffs de
`PENDING_DOC_DIFFS_R4.md` (retirado al aplicar): `SSoT_Status_Effects.md` (**§5.9 Spotlight
nueva** · §5.7 Earworm appliers + salto de `IsBlocked` en AoE · §8 nota del doble registro
CSO) · `SSoT_Card_Authoring_Contracts.md` (§9 conformidad `RevealPreferencesSpec` + **nota
normativa de los dos sitios de targeting de la capa 4** · §5.6b ejemplo JSON) ·
`SSoT_Audience_and_Reactions.md` (**§6.4 reveal nueva** · §8 hook de redirección · §6.1 nota
F-R4-2) · `SSoT_Card_System.md` (§8.2 resolución por spec + exclusión `IsBlocked` · §6.2
vocabulario 5→6 specs) · `RosterExpansion_Sub_Roadmap.md` (fila R4 CLOSED · ledger R4 · §9 V5
· §8/§10 deudas saldadas) · `Design_Starter_Deck_v2_DRAFT.md` (filas 5/6/Read the Room
construidas · §7 V5 · §8 residuales) · `CURRENT_STATE.md` (§1 fila R4 · §3 planificación por
superficies S1–S6 + orden propuesto · §4 cinco abiertos nuevos + nota de proceso PK↔repo +
duplicado D-R4-1 colapsado · §5 estado post-update) · esta entrada · `coverage-matrix.md`
(Spotlight §5.9 · `RevealPreferencesSpec` · fila `PsychicWaveOverlayController` sin hogar) ·
`Design_Tutorial_System_v0_2.md` (nota del beat de Composure; TUT-REFRESH registrado como lote
propio) · `ssot_manifest.yaml` (invariantes cacheados de Status Effects y Audience — únicas
entradas tocadas; F11/F16/D-SENSORY-HOME quedan para MANIFEST-2).

**D-DOC-R4-1 = A:** `Design_Sensory_Contract_v0_1` **no** se promueve a autoridad en este
lote; `PsychicWaveOverlayController` queda registrado como **tercera** entrada sin hogar,
alimentando **D-SENSORY-HOME** (se resuelve en MANIFEST-2). Promover un documento es cambio de
estructura, no de contenido; pertenece al lote que revisa el manifiesto completo.

**Nota de proceso (regla operativa nueva):** el snapshot del PK diverge del repo y en R4 casi
provoca dos regresiones (una indetectable por el compilador). Regla: **no reescribir archivos
completos desde el PK** — parches sobre anclas o archivos vivos subidos en sesión.

Clasificaciones: semantic (D1/D3/D4, incl. corrección F-R4-1) · operational (D2/D7) ·
lifecycle (D5/D8) · reference-only (D6/D10) · structural (D9) · authority (D11).

---

## 2026-08-08 — MANIFEST-1: reparación de la gobernanza que el auditor destapó

**Documentación pura. Sin código, sin smoke tests** (regla del proyecto: los lotes
documentales no los requieren). Clasificación: *authority* + *structural* + *operational*.

`ssot_manifest.yaml` llevaba sin tocarse desde **2026-04-14** — casi cuatro meses — y **cuatro
de los siete hallazgos** del auditor en DOC-APPLY-2 §9 eran síntomas de ese único hecho. Este
lote los ataca en la causa, y de paso hace algo que nunca se había hecho: **validar el
manifiesto contra el sistema de ficheros** (export del árbol, 3.251 rutas) en vez de contra
otros documentos.

**Altas.** `systems/SSoT_Dev_Mode.md` (`subsystem_ssot`, gobierna `Assets/Scripts/DevMode`,
**doce invariantes duros levantados del documento**, incluidas las siete líneas de log
protegidas de §19 y la trampa `[B1][stemCache]` vs `[DIAG]`) · `systems/SSoT_Singer_Voice.md`
(`subsystem_ssot`, ocho invariantes) · `planning/active/Design_Composition_Debug_Tab_v0_1.md`
· `planning/Design_Game_And_Card_Maxims_v0_1.md` (saldando la deuda BALANCE-XREF) ·
`planning/active/Design_Tutorial_System_v0_2.md` · `archive/Design_Starter_Deck_v1.md` ·
`planning/archive/Design_Tutorial_System_v0_1.md` · `CONTRIBUTING.md` (`excluded`).

Que `SSoT_Dev_Mode` faltara era el hallazgo grave: LOG-1 acababa de escribir en él §19, que es
**autoridad normativa sobre qué líneas de log no se pueden degradar**, sobre un documento que
la gobernanza no reconocía. Un auditor futuro no lo habría mirado, y la protección de siete
observables de smoke dependía de eso.

**Correcciones de clase y de ruta.** `changelog-ssot.md` reclasificado `archive` → `reference`
(**D5=A**): es un documento vivo, escrito en cada cierre, y desde D-LOG-4=C es el hogar de la
definición de `snapshot-01` — declararlo archivo aplicaba «el contenido de archivo no es
autoritativo» a un fichero del que cuelga un concepto vivo. Ruta de Starter Deck v2
reconciliada contra el fichero real `_DRAFT` (**D6=B**: se corrige la entrada, no se renombra
el fichero; el sufijo es exacto hasta R8, y el propio v2 afirmaba un renombrado que **nunca
ocurrió en disco**). Aplicado por fin el fragmento **OPT-5**, debido desde 2026-07-13: el
invariante 18 de `SSoT_Audio` («una carta suena una vez, por exactamente un camino»). Cinco
rutas corregidas contra el árbol: `Design_Action_Economy_v1` vive en `planning/`,
`Design_Asset_Naming_v0_1` en `reference/`, `AlwtttLogSetup.cs` en `Assets/Scripts/Data/`,
`Design_Composition_Debug_Tab` en `planning/active/`, y los tres README de carpeta llevan
nombre prefijado. **F10 cerrada:** el manifiesto tenía razón y `SSoT_Dev_Mode §6` estaba mal
en dos rutas de código.

**Regla nueva (D8), en `SSoT_CONTRACTS §8`:** el registro de un smoke vive en la SSoT dueña del
**observable**; el changelog registra el resultado del lote; `coverage-matrix.md` **no** crece
una sección de smokes. Salda la disposición R2-11 diferida en DOC-APPLY-1 y re-diferida en
DOC-APPLY-2. El precedente ya existía y nadie lo había escrito: `SSoT_Dev_Mode §9` son
diecinueve secciones de smoke por lote, y §19.2 ata siete líneas de log a los tests que las
consumen.

**Tres contradicciones de autoridad que solo el árbol podía destapar, resueltas aquí.**
**F17** — existían **dos** documentos de tutorial vivos a la vez, v0_1 en `planning/active/` y
v0_2 en el `planning/` menos activo, con el índice apuntando al viejo y la matriz al nuevo.
Verificado que v0_2 absorbe a v0_1 entero (historia en cabecera, §6 y §6A preservados como
inventario reactivo histórico, ledger D-TUT-6..11 retenido) **antes** de archivar, no después:
v0_1 a `planning/archive/` con banner, v0_2 a `planning/active/` (**D11=A**). **F18** —
`Design_Starter_Deck_v1.md` está en `archive/` mientras el índice lo llamaba «authoritative for
the live S5 demo starter». La resolución es la contraria a la esperada: **la carpeta era
correcta y la palabra era falsa** — por la propia cláusula de clasificación de v1, desde el
cierre de M4.6 los `.asset` autorados son la autoridad de runtime y el documento es rationale
retenida. Corregidos el índice y la cláusula de supersesión de v2; el fichero no se movió
(**D10=B**). **F14** — `Roadmap_ALWTTT_Debug_Seams.md` no existe en el árbol: fila retirada del
índice (**D12**), y el registro de cierre del arco MGP-ALWTTT-DBG vive en `SSoT_Dev_Mode §18`
y en la matriz.

**Inventario re-baselinado: 232 assets** (export del 2026-08-08, D3=A). Sustituye a los 183 del
2026-07-20. Tabla por familia y lectura de salud en `SSoT_Editor_Authoring_Tools.md` §17.12.
**D-CSV-14 queda verificada y cerrable:** de los 7 `OFF-ROOT`, cinco son package-side bajo
`Samples/` y los **dos locales son exactamente** los patrones de melodía bajo `Patterns/Melody`
(singular), que es lo que la decisión pedía confirmar. Catorce progresiones marcan `BASS-GAP`,
que es justo la señal detrás del estándar de 8 compases de CR-10.

**Diseño registrado.** **D-R4-1 = RECONOCER, NO CONSUMIR**: el público sí debe juzgar la
tonalidad que suena, pero no se cablea en este demo; el límite (el seam lee tonalidad autorada)
pasa de hallazgo sin dueño a deuda con dirección decidida, y queda prohibido «resolverlo» hacia
la autorada. **D-R4-2 = A**: el calificador de canción (HAPPY/SAD/FUNKY) se **deriva** —bucket
Major/Minor por la tercera del modo sonante—, nunca se autora como fuente primaria, porque un
calificador escrito a mano se desincroniza de lo que suena y esta vez sin nada contra qué
contrastarlo. Mostrarlo destacado en la descripción de la carta es opcional y no bloquea R4.

**Señales.** F7 rebajada a LOW con evidencia verificada en disco. Cerradas: F10, F14, F17, F18.
Abiertas: **F11** (~17 documentos indexados aún ausentes del manifiesto → MANIFEST-2, después
de R4, junto con D-SENSORY-HOME), **F12** (el esquema del manifiesto diverge del que documenta
la propia skill del auditor), **F13** (tres obligaciones de DOC-APPLY-1 re-registradas con
dueño), **F15** (tres solapes de `governs` declarados deliberados tras un barrido mecánico),
**F16**, abierta por la mañana y **casi cerrada el mismo día** con confirmación del usuario y
los dos documentos del POC en mano. `GigSetupSceneManager.cs` fue **borrado el 2026-05-18** y
siempre estuvo en el registro: las notas de cierre de D-FAST-1=C en `Roadmap_ALWTTT` dicen
"Empty `GigSetupSceneManager.cs` deleted" como parte del pivote de tres escenas a dos — el
manifiesto llevaba casi tres meses gobernando un fichero inexistente. `Report_CardLLM_Pipeline.md`
**ya no existe**: su entrada queda como lápida y sus dos citas en
`SSoT_Editor_Authoring_Tools` se corrigen, con la consecuencia **registrada y no parcheada** de
que el mecanismo de siete etapas del pipeline LLM se queda **sin hogar documental** (el código
es la única descripción). Y los dos documentos del POC de Pink Trombone **pertenecen al
proyecto MidiGenPlay**. Residuo único: `Docs/planning/music/` no existe, así que el informe de
emulación de soundfont no tiene hogar. **F19 abierta y cerrada el mismo día (D13=A)**: era la pregunta que estaba
escondida debajo. `PinkTrombone_Voice_Levers.md` es la fuente del esquema de `VoiceProfileSO`
—un asset de ALWTTT— y vivía en el otro proyecto, mientras su propia cabecera declara que
"nunca entra en el PK de MidiGenPlay como autoridad" **y** que "viaja con el cantante cuando se
promueve a ALWTTT". El cantante se promovió en SINGER-1, así que el disparador que el propio
documento nombraba ya se había cumplido: **promovido a `Docs/reference/` de ALWTTT** y
registrado en el manifiesto y en `SSoT_INDEX`. No es un interno del paquete: son seis levers de
diseño de voz consumer-side, y la regla de frontera excluye los internos, no el diseño del
consumidor. El fallo que esto cierra es concreto: con el esquema al otro lado, una edición de
los levers en MidiGenPlay habría desviado `VoiceProfileSO` **sin que ninguna corrida del
auditor pudiera verlo**, porque el auditor no cruza la frontera. El `Rendering_POC_Verdict` se
queda en MidiGenPlay como research. Corolario del mismo par de documentos: **la promoción del fork a
`Assets/ThirdParty/` nunca se ejecutó** —ambos lo sitúan en `Assets/PinkTrombonePOC/`, igual
que el árbol—, así que §3.6 y §7 de Singer Voice quedan corregidas a la única carpeta que
existe. El invariante se sostiene en sustancia; lo que queda abierto es de ciclo de vida:
si se quiere la promoción antes de retirar el arnés, porque hoy el código de producción del
cantante cuelga de una carpeta llamada "POC".

Hogares: `ssot_manifest.yaml` · `SSoT_INDEX.md` · `coverage-matrix.md` · `SSoT_CONTRACTS.md §8`
· `SSoT_Dev_Mode.md` · `SSoT_Singer_Voice.md` · `SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8 ·
`SSoT_Editor_Authoring_Tools.md` §17.12 · `CSV_Composition_Validation_Sub_Roadmap.md` §4.1.1 ·
`CURRENT_STATE.md` §4/§5.

---

## 2026-08-08 — LOG-1: higiene de consola, etiqueta de acorde reparada, tag `snapshot-01`

**Operacional + semántico.** ST-LOG-1..8 todas PASS.

- **Etiqueta de acorde reparada (D-LOG-1=B).** `I?7` pasa a leerse `Imaj7`. La etiqueta se
  reconstruye desde `deg` + `quality` —ambos ASCII por construcción— y **el glifo del marcador
  no se muestra nunca**: los text-events MIDI se escriben en 7 bits y sustituyen el carácter no
  mapeable por `?` **al escribir**, así que el original ya no existe cuando el host lee, y un
  `I7` de aspecto reparado significaría un acorde distinto del que suena. La tabla de sufijos
  acopla **por cadena, no por el enum `ChordQuality`**: ese enum es package-owned y append-only,
  de modo que un `switch` por valor rompería el build ante un rename y se volvería
  silenciosamente no-exhaustivo ante una adición; por cadena, un nombre desconocido cae al
  `default` y **se reporta una vez por render** con el nombre real. Home: boundary §8.10.
- **Causa raíz NO afirmada.** Queda acotada a dos hipótesis —pérdida de encoding en el
  text-event MIDI (H1) vs. el paquete emitiendo `?` (H2)— con el discriminador ya en el código
  (`ReportChordTagDamage` imprime los campos crudos) pero **el dato sin capturar**. El ask
  **MGP-CHD-ASCII-1** se archiva **sin prioridad asignada** hasta leerlo. La mitigación
  consumer-side es completa e independiente de cuál sea la causa.
- **Niveles de log (D-LOG-3=B).** `LogVerbose` en `GigDevSettingsSO` + campo propio `logVerbose`
  en `MidiMusicManager` (host-owned, **no** sobrescrito en el arranque, a diferencia de
  `logDebug`, que pasa a `[HideInInspector]` precisamente porque el arranque lo sobreescribe y
  el mando del inspector no decidía nada). **Las siete líneas protegidas no cuelgan de ningún
  flag verbose** — ST-LOG-3 es su regresión. Escritas en `SSoT_Dev_Mode.md` §19 con el test que
  sostiene cada una, más la trampa `[B1][stemCache]` vs `[B1][stemCache][DIAG]`: dos líneas con
  tiers distintos que un `grep` por el prefijo común confunde.
- **Trazas de pila de `LogType.Log` desactivadas** desde `AlwtttLogSetup`, antes de cargar
  escena. 762 de 864 líneas de la captura de referencia (`log11.txt`) eran traza sin
  información. Warning y Error las conservan. Coste de información **cero**, por eso va primero.
  Escape: `ALWTTT/Debug/Log stack traces`.
- **`[F-4]` retirado — con el `try/catch` INTACTO y su volcado de error CONSERVADO.** Se
  retiraron las dos líneas *tageadas*, no la defensa de F-4 Stage A, que el código declara
  permanente. Anotado explícitamente porque la lectura contraria es fácil y destructiva.
- **Barrido de huérfanos (D-LOG-2=B):** limitado a los que R3 creó — `Chord Palette - Test` y
  sus 4 progresiones muertas. El resto de la curación sigue siendo **CSV-6**. Recordatorio
  escrito en `SSoT_Editor_Authoring_Tools.md` §17.12: `ORPHAN` es **directo**, la transitividad
  sigue sin marcarse.
- **Dos asks nuevos a MidiGenPlay:** **MGP-CHD-ASCII-1** (¿el marcador `chd:` es contrato
  ASCII-puro o UTF-8?) y **MGP-LOG-VERBOSE-1** (partir `logGenerator`: hoy es **un solo bit**
  que contiene a la vez `[MelodySlot]` —una línea por nota— y `[ChordTrack] Tonality`, de la que
  dependen tests del host; no se puede silenciar el ruido sin perder el observable). Ambos en el
  nuevo registro de asks abiertos, boundary §8.9.

## 2026-08-08 — `snapshot-01`: qué contiene el tag (D-LOG-4=C)

**Lifecycle.** El tag `snapshot-01` es **ordinal, no descriptivo** (D-LOG-4=C): el nombre no
dice qué hay dentro, y esa es la decisión — **el contenido vive aquí, en el changelog**, no en
el nombre del tag. Un tag descriptivo envejece mal (describe la intención del día que se cortó,
no lo que acabó dentro) y obliga a renombrar historia cuando la descripción deja de ser cierta.

**`snapshot-01` (cortado 2026-08-08) contiene:**

- Todo el demo cut hasta **S5i**, sin cambios en el live front.
- **Campaña RosterExpansion: R0, R1, R2 (+R2c, +R2d) y R3 cerrados.** R3 incluye las dos comps
  de Zig (Rise Up, Showtime), **JAM-1** y **JAM-2** en `CompositionSession`, la poda de
  `Chord Palette - Modal` (7→5) y las tres cartas Wormus de banco de dev (`flags=None`).
- **CTX-2a** (default de tempo del modelo a `Slow` + override de tempo en Dev Mode) y **CTX-2b**
  (override de articulación vía clon de bundle en runtime).
- **LOG-1** completo: niveles de log, etiqueta de acorde reparada, trazas de pila desactivadas,
  `[F-4]` retirado, huérfanos de R3 barridos.
- **Excepciones al freeze de baseline S5i:** tres precedentes autorizados (D-R3-6, D-R3C-1=C,
  D-R3C-8=A).

**Qué NO contiene:** R4+ (starter-v2, finisher, lotes que tocan tutorial), la medición de
**D11b**, la resolución de **D-R4-1**, y las cuatro asks abiertas a MidiGenPlay.

**Efecto de puerta:** con el tag cortado, **R4+ queda DESBLOQUEADO** bajo D-SEQ-3=A (la puerta
es el tag snapshot, no el tag de demo-cut S5j).

## 2026-08-08 — R3 CERRADO: Zig composition cards + JAM-1 / JAM-2 (continuidad de armonía compartida)

**Semántico + operacional + lifecycle.** Cierra R3, el último enabler interleavable de la
campaña RosterExpansion. Todas las verificaciones PASS: ST-A1..A7 · ST-B1/B2 · ST-C1 · C5 ·
ST-R3-11 · C4 · ST-J1..J6.

- **Contenido.** Catálogo Cantante: **Rise Up** (patrón verbatim de 8 compases por grado,
  adaptativo a raíz y a modo) y **Showtime** (ruta procedural, operativa desde ST-R3-11 PASS),
  ambas StarterDeck, 1 copia. **`Chord Palette - Modal` podada 7 → 5** (D-R3C-5=B: dos entradas
  Skel salen de la paleta modal). Tres cartas **Wormus** —Test, Modal y Bossa— creadas con
  `flags = None`: banco de dev, invisibles para el jugador y ausentes del reward pool **por
  construcción**, no por filtro (D-R3C-6=A). C5 lo verifica con un gig completo: ni Cantante ni
  cartas Wormus en mazo ni en pool.
- **JAM-1 — la jam conserva su armonía.** Tercer readback (`LastSharedProgressionData`),
  publicado también en replay de bundle y guardado en la entrada de caché. La progresión se
  impone sobre la pista de Backing **salvo** que la tonalidad se haya movido desde la captura
  **o** el bundle de Backing adopte (D-R3C-2=A: la carta que mueve la tonalidad gana). Captura
  post-render, saltada cuando la fuente es `CardOverride` (D-R3C-4=B′: no capturar la armonía
  de la propia carta de Backing, y limpiar la entrada).
- **JAM-2 — el modo viaja con la armonía** (D-R3C-8=A, arreglado en lote como respuesta a
  F-JAM-SCALE-SPLIT). El defecto: JAM-1 guardaba la armonía junto a una instantánea de
  tonalidad tomada del **modelo de UI**, pero la adopción nunca llega al modelo, así que una
  progresión lidia quedaba etiquetada "Ionian" y al imponerse el Backing sonaba en sus acordes
  autorados mientras el resto de la parte se generaba contra otra escala. **Dos mapas, a
  propósito:** uno sigue el modelo y responde *"¿movió el jugador la tonalidad?"* (la guarda
  que decide **si** imponer); otro sigue el render y responde *"¿en qué modo sonaron estos
  acordes?"* (la carga útil que **se propaga**). Fundirlos haría que la guarda se comparase
  consigo misma y dejase de detectar movimientos de tonalidad reales — ST-J3 es su regresión.
- **Corrección de premisa: D-R3C-3 pasa a A′.** La decisión —*la carta es el modo*— sigue en
  pie; lo que era falso es la premisa escrita de que "la tonalidad de la parte persiste hasta
  que una carta con autoridad tonal la mueva". Eso es cierto del **modelo**, no de la
  **adopción**: la adopción muta el `PartConfig` por render y nunca alcanza el modelo. Se
  registra como corrección explícita, no como reemplazo silencioso.
- **Arquetipo articulation-only, verificado en juego:** misma progresión, 14 → 76 notas,
  timeline de acordes idéntico byte a byte. Diez figuras autorables con cero código.
- **Nota de determinismo (F1).** F1 cambió la secuencia de sorteo del RNG de melodía: **todo
  render con seed pineado anterior a MGP-MEL-1b deja de ser comparable en la pista de
  melodía.** Afecta a la medición de D11b. Corolario de JAM-1/B′: un test de determinismo debe
  arrancar de canción nueva, porque una parte que impone re-pinea su armonía cada render y
  mantiene la caché puenteada mientras dure la cadena.
- **Abierto tras el cierre:** **D-R4-1** (¿el público juzga la tonalidad autorada o la que
  suena? `LoopFeedbackContext` se construye desde el modelo ⇒ bajo armonía modal la audiencia
  ve Ionian; diseño, no defecto) y la verificación auditiva de melodía sobre parte modal, no
  alcanzable con el contenido actual.
- **Baseline S5i:** segunda y tercera excepción autorizada al freeze (D-R3C-1=C, D-R3C-8=A).
- Autoridad: `SSoT_Runtime_CompositionSession_Integration.md` §13 ·
  `SSoT_Card_Authoring_Contracts.md` §5.17/§5.18 · `SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8.8.

## Milestone index of the archived history (2026-03-18 → 2026-06-22)

Navigation only — dates + labels. Full entries are in
`archive/changelog-ssot_2026-03-18_to_2026-06-22.md`.

- **Demo-cut close — S-sequence + audio + tutorial (2026-06-12 → 2026-06-22).** S5a Vibe
  delivery + transparency (06-22) · S5b card clarity + animation (06-20) · S4 first-time
  tutorial controller + guided jam (06-17) · DOC-HYGIENE CURRENT_STATE §1 prune (06-16) ·
  TUT-JAM-SEQ guided-jam design (06-16) · audio stream: AUDIO-CHAR-PROFILES 1/2, AUDIO-AMBIENCE,
  AUDIO-OST, AUDIO-SFX-FIX, M-AUDIO-MIX + `SSoT_Audio` (06-15/16) · S3-audio SFX layer (06-14) ·
  S3a sensory polish visual (06-14) · S2 sensory event bus foundation (06-14) · S1 (B3-slate-F)
  audience reactions ratified + neutral FT (06-12).
- **CE-L1 — LLM-assisted card authoring in the Card Editor (2026-06-11).**
- **Planning reframe + B3 content + Sibi identity + modulation (2026-05-20 → 2026-05-23).**
  Planning-reframe: demo cut S1–S5 + vertical slice S6–S8, standing directives D1/D2/D3 (05-23) ·
  ALWTTT-MOD-DIR-2/3 directional-modulation hint (05-22) · B3-content-cards: BPM (Push It / Half
  Time) + Key Lift modulation (05-22) · planning-reorg doc split (05-20) · B3-content-sibi +
  followup: Sibi voice identity (05-20).
- **Phase B — gameplay loop polish (2026-05-09 → 2026-05-18).** §5.3.5 demo cut prep: GigLauncher
  + SFX→FlatVibe + zero-click entry (05-18) · B3-content-audience + B3-demo-polish: Cool Dude +
  Kid + Indifference + demo encounter (05-17) · planning batches opened: audience pool + demo
  prep + pitch deck + sound directive (05-15) · B2.5 polish refinements + cleanup (05-15) · B2
  polish layer (05-13) · B1 loop simplification + track persistence + UI rework (05-12) · Phase A
  closed / Phase B opened (05-09).
- **M4.6-followup — F-1..F-5 + MB3/MB4 (2026-05-07 → 2026-05-08).** SongOrchestrator IOOR
  defense (F-4 Stage A), action-card inspiration session routing (MB4), inspiration Dev-path
  drift + session-start carry-over (MB3), per-loop draw + canonical AddCurrentInspiration (F-3),
  GigSettings 4-SO refactor (F-2), action-card double-discard (F-1).
- **M4.6-prep — starter deck + editor tooling (2026-05-01 → 2026-05-06).** Cleanup: starter deck
  authoring + Card Editor tooling (05-06) · Gig Setup roster pickers merged (1)/(4) (05-04) ·
  authoring tooling QoL batch (3) (05-03) · UI-fix-A + UI-fix-B inventory viewer (05-02) ·
  per-musician starter deck auto-assembly batch (2) (05-02) · DeckCardCreationService MB2
  catalogue migration (05-01).
- **M4 — Starter Deck Foundations (2026-04-26 → 2026-04-30).** M4.5 bidirectional guaranteed
  draws (04-30) · M4.4 deck contract evolution / card copies (04-29) · post-MVP planning:
  Pending Effects + Tempo-coupled identity (04-28) · M4.3 Earworm first audience-side status
  (04-28) · M4.2 Flow bifurcation + adaptive LoopScoreCalculator (04-28) · M4.1 Fix C1 unified
  Stress + M1 milestone close (04-26) · starter deck axis resolution / repetition→variety pivot
  (04-26).
- **Milestone 1 — Authoring & Testing Infrastructure (2026-04-08 → 2026-04-26).** M1.1 Deck
  Editor polish + M1 close (04-26) · MB1/MB2 dispatch alignment + catalogue split (04-24) ·
  MidiGenPlay expressive-surface reference docs + design maxim (04-24) · M1.5 Phase 3.x Dev Mode
  stat/state editing (04-23/24) · M1.9 card sizing, M1.3b SpecialKeywords, M1.10 detail modal,
  M1.3c stacked tooltips, M1.3a status descriptions (04-20 → 04-23) · M1.8 status icon animations
  + M1.7 hover highlight (04-20) · M1.5 Phase 1/2 Dev Mode (04-17/20) · M1.2 status icon SO
  migration (04-14) · `SSoT_Editor_Authoring_Tools` created (M1.4, 04-08).
- **Project scope broadened Combat MVP → full ALWTTT game project (2026-04-08).**
- **Combat MVP — Phase 4 closure (2026-03-23).**
- **Governance migration + boundary hardening (2026-03-18 → 2026-03-19).** Batches 01–06
  (subsystem SSoTs, runtime + music-integration authority, audience/status/scoring authority,
  encounter structure, final-tree normalization) + ALWTTT ↔ MidiGenPlay boundary hardening
  micro-pass.

---

## 2026-08-05 — R3 (parcial): Zig composition cards

*(Entrada de estado intermedio, conservada por fidelidad histórica. El cierre de R3 está
en la entrada de 2026-08-08.)*

- Catálogo Cantante: +Rise Up, +Showtime (StarterDeck, 1 copia c/u). 7 legacy
  siguen aparcadas (`flags = None`).
- Rise Up operativa y verificada; entregable de banda de 3-4 (mezcla/canal/mute)
  cumplido.
- Showtime bloqueada package-side (MGP-MEL-1 P1/P8) — **desbloqueada el 2026-08-08**.
- **Baseline demo:** Wormus Major/Minor fijan ahora la tonalidad de la parte.
  No-regresión verificada (ST-R3-12).
- **Bug de autoría cerrado.** Rise Up se importó con `trackAction.styleBundle = null`.
  Bajo la regla BASS-1/D4=A, un Track card sin bundle **no crea pista y devuelve `true`**,
  y sobre una pista existente **preserva el bundle anterior**: dos síntomas (la carta no
  hacía nada; luego "se veía pero no sonaba") con una sola causa.
- D-R3-1..6 registradas. D-R3-4 corrige una recomendación previa del mismo lote
  (el sesgo ascendente vive en una sola capa, la directiva `AscendingOnly`).
- Ask **MGP-MEL-1** filtrado (P1..P8).

## 2026-08-03 — CTX-2a: control de tempo en el tab Composition + default del modelo a `Slow`

**Semántico + operacional.** Cierra **F-TEMPO-1** y **D11 (=A)**.

- **Producción (un cambio, efecto global).** El default de `PartEntry` pasa de
  `"Very Fast"` / `TempoRange.Fast` a `"Slow"` / `TempoRange.Slow`, en la
  declaración de los campos, en `EnsurePartAt` y en el fallback de
  `CreateNextDraftPart`. Como la carta de modo por defecto no fija tempo, ese
  default es lo que suena en el demo; con el anterior, los ocho patrones de 8
  compases de CONT-B se atropellaban y la arquitectura 3+1 no se percibía. Home:
  `SSoT_Runtime_CompositionSession_Integration.md` §12.4.
- **Dev Mode.** Sección `Part tempo override (BPM)` en `DevCompositionDebugTab`
  sobre el patrón CTX-1 (stepper ±5/±10 · Apply · Clear-con-restore ·
  `Hold across loops`), más una línea de lectura
  `BPM: resolved=… | model: Explicit=… Range=… Scale=×…`. Escribe
  `PartEntry.absoluteBpmOverride`, que `SongConfigBuilder` ya lee; **cero API
  nueva**. `Clear ALL overrides` pasa a limpiar cuatro familias. Home:
  `SSoT_Dev_Mode.md` §18.13 + §9.18.
- **El hallazgo es de runtime, no de herramienta.** `CompositionSession`
  cortocircuita la resolución de BPM mientras `PartCache.resolvedBpm > 0`, y
  todas las invalidaciones de dev preservan ese valor (`keepTempo: true`): un
  override ingenuo del modelo habría sido **inaudible**. Apply pone el caché a
  0; Clear reescribe el valor pre-Apply, lo que da restauración audible exacta
  sin depender de la reproducibilidad del sorteo de banda. Precedencia
  verificada y ahora escrita: `bpmOverride` > `ExplicitBpm` > `GetBPMFromRange`,
  con `TempoScale` multiplicando después (suelo 40); solo las cartas de tempo
  re-resuelven (`ShouldKeepTempo`). De ahí que override 70 + Push It (×1.5) dé
  **105** — compone, no bloquea (ST-CTX2A-5). Home:
  `SSoT_Runtime_CompositionSession_Integration.md` §8 **invariante 13** (nuevo).
- **Descartado:** `tempoScale` como palanca de la herramienta —
  `AudienceCharacterBase` lo lee como eje de gusto de la audiencia con línea
  base 1.0, así que es semántica de gameplay, no de frontera.
- **Verificación CTX-2b.** `chordExpression` / `arpeggioRate` **no existen en el
  modelo** (solo en `BackingCardConfigSO`, vía import de carta). CTX-2b sale del
  lote y se abre como lote propio con decisión de arquitectura owed
  (**D-CTX2B-1**), registrada en `Design_Composition_Debug_Tab_v0_1.md` §8.
- **Smokes:** ST-CTX2A-1..7 **PASS** (regresión del default · Apply · regresión
  clear/restore · persistencia ≥3 loops · precedencia con carta de escala ·
  pisado con Hold OFF · compilación de producción).
- **Cierre parcial deliberado:** la medición para **D11b** (BPM legible +
  dispersión de `Slow`) se **difiere a post-R3** por decisión de usuario. El
  lote entrega el instrumento de medida; el dato y el ajuste de bandas
  (package-side, MidiGenPlay) llegan después.
- **MidiGenPlay intacto.** No por permiso — el paquete es propio — sino porque
  ajustar la banda antes de medir se calibra a ciegas.

### CTX-2b — override dev de articulación (`chordExpression` / `arpeggioRate`) en el tab Composition

La precondición bloqueante del lote —¿la expresión es determinista del bundle o se
aleatoriza en el composer?— se resolvió como **determinista**
(`SSoT_Composer_Backing_Track` §8.1 campo persistente · §8.3 articulador RNG-free ·
§8.5 centinela `Random` en substream dedicado derivado del seed), lo que mantuvo el lote
como herramienta de **control** y no de observación.

**Plano nuevo (D-CTX2B-1=A):** es el primer override del tab que no escribe un campo que
el builder ya lea —`chordExpression` y `arpeggioRate` solo existen dentro del style
bundle— así que Apply clona el bundle en runtime, muta la copia y la asigna a
`TrackEntry.styleBundle`; el asset nunca se muta. La participación en el hash sale gratis
porque `SongConfigBuilder.AssetKey` usa `GetInstanceID()`, y por la misma razón **Clear
recupera identidad de bytes**: restaurar la referencia original devuelve la clave de caché
original y el render se sirve como `bundle HIT` del array guardado (ST-CTX2B-1).

**Invariante del plano: clon fresco por Apply** — mutar el clon vigente conservaría su
instance ID, el hash no se movería y la caché serviría bytes rancios; la herramienta
habría fabricado conclusiones falsas sobre el composer (ST-CTX2B-3 es su regresión).
**Hold se estrechó respecto a CTX-1b**: re-asserta solo contra reversión al bundle
original; un bundle ajeno (carta nueva) gana siempre, porque re-asertar reemplazaría la
identidad musical entera de la carta, no dos campos. Ciclo de vida de los clones cubierto
en tres puntos (fin de canción · rebuild de modelo · pisado), verificado sin fugas
(ST-CTX2B-4). D-CTX2B-2=A: consumer-side puro, **sin** ask nuevo por el plano.

**El hallazgo del lote es de frontera: F-ARTIC-RATE-RANDOM-1** — figura concreta +
`arpeggioRate = Random` produce render sin articulación, contradiciendo §8 (rate inerte
para figuras no-arpegio) y §8.5 (substreams independientes), y **sin warning** pese a la
regla "never silent"; filtrado como **MGP-ARTIC-RATE-1**. Mitigación consumer-side: aviso
en UI, sin coerción del valor —una carta real puede autorarse así y el tab existe para
auditar lo que la carta hace de verdad. Deuda derivada abierta: **D-ARTIC-AUDIT** (§4).
Registro retroactivo saldado: **MGP-ALWTTT-ARTIC-1** ya estaba entregado package-side
(boundary §8.7).

ST-CTX2B-1..5+7 PASS; ST-CTX2B-6 (determinismo de `Random` entre relanzamientos) diferido
como test package-side. Autoridad: `SSoT_Dev_Mode.md` §18.14/§9.19 ·
`SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8.7 · `Design_Composition_Debug_Tab_v0_1.md`
§3.3 fila 14 + §8 D4.

## 2026-07-31 — CONT-B: pasada de contenido fase B + CTX-1/1b (override dev de tonalidad)

**Qué cambió semánticamente.**

1. **La paleta Modal pasa a ser modal.** Sus 10 entradas anteriores eran
   progresiones mayores con acordes prestados, no material modal, y sin
   restricción de tonalidad — el estado que la spec de fase A registró como
   `F-MODAL-SELFDEFEAT`. Las sustituyen 7 assets: 5 buques insignia
   (`AsAuthored`, `tonalities` de **un solo modo**, cadence `Modal`) y 2
   esqueletos (`DiatonicToPart` + tabla de color, `tonalities` de 6 modos sin
   Locrian). La restricción de tonalidad en los buques es **por diseño**: es
   lo que impide que un vamp dórico se toque sobre una parte que lo desmienta.

2. **`tonalities` vacío es semánticamente distinto de restringido.** Los 11
   assets Core con política `DiatonicToPart`/`DiatonicToPartFunctional` se
   dejan con la lista **vacía** (= sin restricción). Una lista de un solo modo
   sobre política DTP deja la política **inerte**: el remapeo sería siempre
   identidad. Es la misma clase de contradicción que `useColorTable` marcado
   sobre `AsAuthored`. Regla derivada: *política que traduce ⇒ lista abierta;
   política que se planta ⇒ lista cerrada.* (D5 / D3.)

3. **La marca SECDOM es declaración + seguro.** `Prog_Maj_Ragtime_SECDOM` es
   el único asset con marcas por evento. Como la validez de una dominante
   secundaria depende del modo (en eólico el ii es disminuido, en frigio el V),
   se restringe a `Ionian, Dorian, Lydian, Mixolydian` — los cuatro donde la
   cadena de quintas sobrevive entera. (D5b.)

4. **Dominantes estructurales ≠ dominantes funcionales.** `Prog_Maj_Blues8c`
   se autora **sin** marcas SECDOM pese a estar lleno de acordes de séptima
   dominante: en el blues la séptima es el idioma, no una flecha. Marcarlas
   sería mecánicamente válido y musicalmente falso (ML-7).

5. **Veredicto A3 = CONFIRMADO.** El `iv7` de `Prog_Min_BluesSoul_i7iv7` y
   `Prog_Min_iiø7V7_8c` parsea como **Dominant7** (el sufijo pelado gana al
   caso) y la escucha confirma que es la sonoridad deseada. No se corrige.

6. **Contenido local consolidado bajo las raíces de escaneo.** Los 44 assets de
   progresión viven ahora en `Patterns/Chords`. Esto **probablemente resuelve
   D-CSV-14** (el desajuste de raíces era exclusivamente Assets-side desde
   CSV-4) y con ello **dissuelve D-CSV-13**: el dropdown de Backing del Dev
   Mode ya ofrece contenido real. Confirmar formalmente al aplicar (§4).

7. **CTX-1/CTX-1b — el contexto musical de la parte es auditable sin autorar
   cartas.** Ver `SSoT_Dev_Mode.md` §18.12.

**Validación.** 29 tests de escucha, 27 PASS. `T4.5 FAIL` (F-KIT-1, mapeos de
kit ausentes) y `T4.7` parcial (F-DNB-1, granularidad). Regresiones de paleta y
de retirada, todas PASS.

**Desviaciones de la spec de fase A** (para devolución package-side): D3, D5,
D5b, D6, D8, D9 — detalle en `CONT-B_Returns_MidiGenPlay_2026-07-31.md`.

---

## 2026-07-31 — AUTH-1: Effect Editor + card-tooling cross-links + Inventory detailed print

Editor-only consolidation of the card-authoring flow, opened from R2/Conito
friction (PartEffects were Inspector-only; the Card Editor assigned but never
created or edited effects; the Inventory print showed no parameters). New
`PartEffectEditorWindow` (§18): TypeCache-discovered PartEffect family, inline
default-or-custom inspector, Create defaulting to `_PartEffects/`, Duplicate,
Delete with a `CompositionCardPayload.modifierEffects` usage scan, Find Usages,
and Export JSON whose `usedBy` array gives the family its first card → effect
reverse index. New `CardAuthoringNav` (§19) strip across Card Editor / Effect
Editor / Card Inventory / Deck Editor, with context links (Inventory Edit →
`CardEditorWindow.OpenAndSelect`; Card Editor `modifierEffects` shortcut rows →
`PartEffectEditorWindow.OpenAndSelect`; "New Effect…"). `CardInventoryWindow`
detailed print (§8.7): per-card parameter dump for Action (timing, effects with
amounts and targets) and Composition (primaryKind, track role + style bundle +
depth-1 bundle-field dump over MidiGenPlay-owned SOs, part action, modifiers
with scope/timing/label, effects), nested under catalog entries; Detailed-OFF
print and JSON export byte-preserved.

Decisions: **D-AUTH1-0** (new window ratified rather than growing the 2.7k-line
Card Editor) · **D-AUTH1-1=A** (embedded payload panel + shortcuts; no payload
window) · **D-AUTH1-2=A** (PartEffect assets only; `CardEffectSpec` editing stays
in the payload panel, since specs are `[SerializeReference]` payload data with no
asset identity) · **D-AUTH1-3=A** (static nav utility, not a navigator window) ·
**D-AUTH1-4=A** (mode-conditional `InstrumentEffect` fields as a `[CustomEditor]`,
so Inspector and Effect Editor cannot diverge). **Family relabelled D-AUTH1-\***
— `D-AUTH-1` / `D-AUTH-2` remain the S5g music-variety locks; the collision was
caught at AUTH-1 open.

**MC-AUTH1-1..10 PASS** first pass (MC-10 = regression on plain print + JSON
export; 30 PartEffect assets, 47 CardDefinitions enumerated). **AUTH-1b**
followed from three verification observations, all editor-presentation only:
truncated list names with unused window width (→ draggable splitter, expanding
columns, tooltips, filtered `N / total` counter), the always-visible
`melodicInstrumentPool` (→ D-AUTH1-4=A), and a requested Effect Editor export
(→ §18.8). **MC-AUTH1b-1..9 PASS.** Deck Editor validation errors observed
during MC-AUTH1-9 were confirmed expected (`DeckValidationService` on an empty
staged deck), not a regression.

Verification finding recorded at open and re-confirmed at close: the
**R0 / R1 / R2 Roster-Expansion doc stack is still unapplied** (four markers
checked; see the AUTH-1 diff package §0.1), so AUTH-1 makes no claim about R2's
documentary state. Runtime, the JSON/LLM import contract, and shared `test_*` /
`MVP_*` assets are untouched. Primary home: `SSoT_Editor_Authoring_Tools.md`
§3 / §4.11 / §5.8 / §8.7 / §13 / §14.9 / §15 / §18 / §19.

---

## 2026-07-31 — ROSTER-XP R2 + R2c + R2d: Conito enablement, shared-harmony resolution, `InstrumentEffect.RandomFromList`

**Type:** lifecycle/migration-integrative + semantic + operational. Second interleavable enabler of the
Roster Expansion campaign (D1=C), out of the demo roster. **R2c/R2d are the first campaign batches with
code in the build**; both surfaces are BC-gated and the demo config leaves the default-harmony palette
unassigned, so the S5i baseline is unperturbed by construction (ST-R2d-4 + ST-R2d-7 PASS).

**R2 (authoring only):** Conito profile (`Bass` backing / `Guitar` lead → `InstrumentRules` routes
`Bassline` off the backing list; 6-bass melodic whitelist for the dev pickers), two `InstrumentEffect`
assets, three cards imported and catalog-registered in `Conito_CardCatalogData` (`starter_finger_bass` =
`ArpeggioUp`/`PerBeat`/`ChordToneWalk`; `starter_slap_bass` = `Offbeat` + `SelfPocket`;
`starter_static_rush` = `DrawCards(2)` then `ModifyStress(+1, Self)`), each `StarterDeck |
UnlockedByDefault | copies 1`; the 10 legacy test entries **removed from the catalog, assets kept**
(D-R2-8=B — diverges from R1's flags→`None` precedent, recorded not normalized). The three MidiGenPlay
bass-fidelity asks (§8 #1–#3) were **resolved package-side 2026-07-28 before ALWTTT filed them**
(boundary §8.4; incl. the naming trap `BassUpperSplit` ≠ `Bossa`). **The first import of the R2 JSON
batch failed** because `modifierEffectNames` referenced two `PartEffect` assets that did not yet exist;
the importer failed at **staging**, before writing any asset, so no orphan cards, payloads or bundles
were left behind (verified by code path and inspection) — the `PartEffect` assets are a **hard
prerequisite** of the import, not a follow-up.

**R2c:** **ST-R2-1's failure was a bad test, not a bug** — a bass-only part has no harmony publisher,
so silence was correct behavior under the documented contract; the test was replaced (ST-R2c-1) and the
finding turned into the SOLO-1 adoption: MidiGenPlay's `GenerateSinglePart(..., defaultProgression)`
seam wired into `MidiMusicManager.RenderSinglePart`, sourced from a serialized
`ChordProgressionPaletteSO` (**D-R2-6=B**, weighted pick, asset never mutated), seeded from
`(songSeed, partIndex)` — stable within a song, varied across songs. Plus
`InstrumentEffect.RandomFromList` (**D-R2-7**): append-only 4th mode + `melodicInstrumentPool`,
resolved **once per card application** before the track loop and persisted as an ordinary
`overrideMelodicInstrument`, inheriting hash participation, cache coherence and supersession rules for
free; `UnityEngine.Random` on purpose (a card play is not seed-reproducible); empty pool = warn + no-op.

**R2d:** live gig exposed **F-BASS-ORDER-1** — bass card played before the backing card ⇒ the bass read
the shared-progression cache before its only publisher wrote to it ⇒ permanent silence for that part.
ALWTTT declined to fix it by reordering its own track list (**track list order is consumer identity**,
now a package contract) and filed **MGP-ALWTTT-BASS-ORDER-1**, delivered same-cycle: Backing-first
composition with list-order merge, a rewritten guard (host default discarded only when the Backing row
actually *carries* harmony), a normative five-level precedence, and a `sharedProgressionSource`
readback. ALWTTT adopted all of it, retired its `!hasBacking` proxy, and replaced the cache token with a
**pre-render shared-harmony identity** `dp:` + `bk:` (**D-R2-10=A** — the readback-based rule is not
implementable: the readback is produced by the render, and the key decides whether a render happens).
The `bk:` segment closed **F-HARM-STALE-1**, **latent since B1 and unrelated to SOLO-1**: swapping the
Backing card changed the *Backing* track's hash but not the bass's, so the bass stem replayed from cache
with the old chords baked in — silent wrong output, found only because F-BASS-ORDER-1 forced an audit of
what `partMeterHash` must represent (worth recording as an argument for auditing cache-key composition
whenever a new render input is introduced). Also filed and delivered: **MGP-ALWTTT-BASS-SLAPFIG-1** →
`PocketCouplingMode.SelfPocket`, autonomous slap/pop that reads no other track and therefore does
**not** arm the §8.4 cache duty (`SlapPocket` still does); Slap Bass v1 re-authored onto it
(**D-R2-11**), and `InstrumentEffect_SlapBass` moved to `RandomFromList {Slap Bass 1, Slap Bass 2}`
(**D-R2-3** revised).

Decisions **D-R2-1..11**. **ST-R2-2/4/5/6/7 · ST-R2c-1..6 · ST-R2d-1..7 all PASS**; ST-R2-1 superseded
by ST-R2c-1; ST-R2-3 partial (multi-role-on-one-musician variant ST-R2-3b deferred to R5 Overload,
which creates the configuration by construction). Authority: `SSoT_ALWTTT_MidiGenPlay_Boundary.md`
§8.4/§8.5/§8.6 · `SSoT_Runtime_CompositionSession_Integration.md` §8 inv 9 + §11 ·
`SSoT_Card_Authoring_Contracts.md` §5.13. Campaign home:
`planning/active/RosterExpansion_Sub_Roadmap.md`. Doc package
`RosterExpansion_R2_Doc_Diffs_2026-07-31.md` (supersedes the never-applied 2026-07-30 draft) retired on
apply.

---

## 2026-07-23 — ROSTER-XP R1: Captivated + Wink + Cantante catalog cleanup

**Type:** semantic (new canonical status) + operational. First campaign code in the build.
Demo build unchanged and still demonstrable.

**Captivated** shipped as an amplification layer inside the existing `AudienceCharacterStats.ApplyIncomingVibe`
gate — no `CardBase` change was required (B3 had already routed the positive `ModifyVibeSpec` path through the
helper in 2026-05-18) and no `GigManager` tick code was required (`StatusEffectContainer.Tick(AudienceTurnStart)`
handles `LinearStacks` decay generically). While a holder has N stacks, incoming positive Vibe becomes
`round(incoming × (1 + N × 0.25))`; the layer sits strictly **after** the Indifference gate, so
`D-DCP-6=A` ("Indifference blocks ALL incoming Vibe") is preserved unconditionally. SO authored in
`StatusEffectCatalogue_Audience` (`Additive` / `MaxStacks 5` / `LinearStacks` / `AudienceTurnStart` /
`IsBuff = false`) with a new icon; runtime guards on `StatusKey == "captivated"` alongside the
`DamageTakenUpMultiplier` primitive, mirroring the Earworm variant guard.

**Scope broadened vs the frozen design** (`Design_Audience_Status_v1 §4.2` scoped amplification to
`ModifyVibeSpec` positives): the shipped layer is **helper-wide** and amplifies every source routed through
`ApplyIncomingVibe` — cards, `AddVibeAction`, Earworm ticks, the SFX→FlatVibe stage bonus, and the song-end
macro conversion (D-R1-1=A). Tuning moved to `MeterTuningSO.captivatedVibeBonusPerStack` (surfaced as
`GigManager.CaptivatedVibeBonusPerStack`, const fallback on `AudienceCharacterStats`) rather than living on the
stats class, mirroring the Flow→Vibe tuning pattern (D-R1-2=A).

**Content:** **Wink** (Zig, Action, cost 0, `ApplyStatusEffect(captivated, +2, AudienceCharacter)`) authored
into `Cantante_CardCatalogData`. Cantante's 7 legacy starter-flagged entries were set to `flags = None`
(kept, not deleted — reversible, assets preserved; D-R1-4=A), leaving Wink as the catalog's sole starter entry.
Both are unreachable from the demo build: the Cantante catalog is outside the demo band roster and
`SetBandDeckFromMusicians` / `BuildRewardCardPool` are band-scoped — verified empirically by ST-R1-6, which
turns the D1=C interleaving-safety argument from structural into observed.

**Smokes:** ST-R1-1..6 PASS (application · amplification math and rounding, `5 → 8` at 2 stacks ·
decay 2→1→0 with icon clear · Indifference precedence, blocked stays 0 · Earworm amplification `+2 → +3`
confirming helper-wide scope · demo-inertness regression). Decisions **D-R1-1=A · D-R1-2=A · D-R1-3
(`IsBuff = false`) · D-R1-4=A**.

**Documentary side-effects:** `Design_Audience_Status_v1` becomes **fully superseded** (its last active
section, §4, migrated); `SSoT_Status_Effects §5.7` corrected — the Earworm tick has routed through
`ApplyIncomingVibe`, not `AddVibe` directly, since B3, and the doc had carried the stale claim since then;
`SSoT_Audience_and_Reactions §10` gained Indifference, which had been live since B3 without ever being listed.

Doc package `RosterExpansion_R1_Doc_Diffs_2026-07-23.md` — proposed, apply pending.

---

## 2026-07-23 — ROSTER-XP R0: starter deck v2 design closed (D-R0-1..12)

**Type:** semantic + operational + structural. Design batch; **no code, no gameplay change,
no smoke tests owed.** Live demo front (S5i → S5j on starter v1) untouched.

R0 of the Roster Expansion campaign closed. Produced `planning/active/Design_Starter_Deck_v2.md`:
a 4-musician identity map with tempo lean (closing the v1 §"Tempo-lean" placeholder — C2 the
tempo-shifter, Sibi slow/hypnotic, Conito fast/opportunistic, Zig build-and-drop), a **22-card /
18-unique** starter on a symmetric kit shape (2 composition + 1 action + 1 finisher per musician,
plus 2 generics), a fully-populated **finisher layer** (Spotlight / Psychic Wave v2 / Overload /
Double Harmony — one unique mechanic each, closing D-ECON-6=DEFER's designation gap), and a
17-slot reward slate with soft paths per D5=A.

Decisions **D-R0-1..12** locked (ledger: sub-roadmap §2). Notable: **D-R0-2=B** inverts
D-STARTER-2=B — Compound Cycle (6/8) is promoted to starter and Waltz Protocol (3/4) demoted to
reward pool (flags-only, 1:1 swap); **D-R0-5=A** puts Overload in the Action domain so it survives
the final-loop composition lock (inv 11), with a rider recording that explicit Voltage generation
needs no new spec (`ApplyStatusEffectSpec` over an SO-catalogue counter status); **D-R0-6=B**
moves Push It / Half Time / Key Lift / Singing Field to the reward pool, which also defers the
two-melody texture (Sibi keys hook + Zig sung melody) to an earned reward state; **D-R0-8=A**
reserves the +INSP-per-level hook so the economy lever is not duplicated against Vamp / In the
Pocket mid-S5i.

Verifications resolved by code read (method recorded in v2 §7): **V1** structurally verified
(full quality alphabet reaches voicing at both backing render sites and the melody chord-tone
path; interval-table audit deferred to R7 smoke) · **V2 FAIL** — `Tonality` is the seven diatonic
modes only, absorbed by an ALWTTT-side fallback (Andalusian progressions with explicit per-event
qualities over Phrygian), **no ask triggered** · **V3** resolved (authored melody loops tile by
raw beats to part length, meter mismatch warns, D-MEL5.1=A) · **V4** — the recorded gap was
**partially stale**: backing honors `degreeAccidental` on both render paths, bass does not; the
diatonic-root constraint stands for band-composition reasons and MGP ask §8 #4 narrows to
bass-side parity · **V5** structurally verified (shared target list; `AllAudienceCharacters`
excludes `IsBlocked` members — relevant to Psychic Wave v2's Earworm).

`Design_Track_Card_Levels_v0_1.md` → **v0.2**: §7 open questions resolved (per-part lifetime, max
3, discard-on-replace, level-up = normal composition play, badge + floater UI, no Action-card
levels), §6 +INSP reserved, §3 corrected with the V1/V4 outcomes.

Sub-roadmap updated: R0 row closed, R4 row expanded (Read the Room + Keep Cool retarget + V5
smoke), coverage map completed (Zig's two UNDEFINED reward slots filled with Torch Song /
Motor Mouth), §9 marked resolved, §10 collapsed, ask #4 narrowed, R1 rehydration prompt swapped in.

Classification: semantic (Levels spec closure, card-list design truth) + operational (campaign
batch state) + structural (new planning doc registered in `SSoT_INDEX` + manifest). **No SSoT
authority moved.** Applied by batch `ROSTER-XP-R0-DOC`; `RosterExpansion_R0_Doc_Diffs_2026-07-23.md`
retired on apply.

---

## 2026-07-23 — ROSTER-XP planning: Roster Expansion campaign consolidated (R0–R8)

**Type:** reference-only + operational/roadmap. Planning session; **no code, no gameplay
change, no smoke tests.**

Feasibility evaluation of the 4-musician starter redesign (spec: per musician 2 identity
composition + 1 identity action + 1 unique-mechanic finisher, plus 2 soft-path composition
rewards + 1 status-carrying action reward) closed against the live baseline. Everything is
ALWTTT-implementable except bass fidelity items — chord-tone walk (recorded package-side
candidate), pocket-coupling (new cross-track), bossa split (CA-T2 deferred) — and
chord-aware melody resolution (tapping reward): all queued as MidiGenPlay asks, filed with
acceptance criteria at R2/R8 (never redesigned ALWTTT-side). Alphabet verifications:
`RomanProgressionParser` carries Dominant7/Major7/Minor7/HalfDiminished7/Diminished7/Sus2/Sus4
(Track Card Levels lvl-3 exemplar expressible; slash inversions are not — voicer owns
inversions); `MelodyPatternData` is degree-based (tonality-adaptive, not chord-aware).

Campaign decisions **D1=C** (R0–R3 interleave with S5i; R4+ post-S5j tag — live front
unchanged) · **D2=A** (reuse existing card baseline: Wormus pair, Default Mode, Keep Cool,
Psychic Waves-extended) · **D3=A** (Conito bass v1 approximations + asks) · **D4=A**
(Double Harmony Tier A now, sung Tier B behind the deferred cap=2 validation) · **D5=A**
(soft reward paths, no exclusivity mechanic) · **D6=A** (single consolidation home).

New docs: `planning/active/RosterExpansion_Sub_Roadmap.md` (ledger + R0–R8 + verdict
table + asks + R0 rehydration) · `planning/active/Design_Track_Card_Levels_v0_1.md`
(re-play = level-up mechanic, batch R7; +INSP/complexity hooks flagged against
DF-INSPLOOP overlap and the S5i-owned inert complexity term) ·
`planning/Design_Fill_Window_v0_1.md` + `planning/Design_Singer_Expression_Input_v0_1.md`
(registered ideas, post-campaign). Roadmap Roster Expansion section repointed
(prerequisites updated: bass ✅, `ApplyIncomingVibe` ✅, Captivated → R1);
`CURRENT_STATE §3` pointer added; manifest + SSoT_INDEX rows added.
Applied 2026-07-23 by batch ROSTER-XP-DOC; `RosterExpansion_Doc_Diffs_2026-07-23.md`
retired on apply (package convention).

Classification: reference-only + operational (roadmap/structure). No SSoT authority moved.

---

## 2026-07-22 — CSV-3: R2a card debug-play + resolved meter/tonality surfaces + melody finding closed

Adds `CompositionSession.DevInjectCompositionCard` (catalogue card's musical side only — live model D-CSV-8=A, economy-neutral D-CSV-24=B: injected tracks excluded from `EvalPerLoopInsp`, reclaimed by a genuine play, cleared at song boundary) and the `MidiMusicManager.LastRenderResolved*` read line (sibling of BAL-1 CC7, replay-faithful D-DBG5=A). D-CSV-13=A (Backing dropdown stays `PatternRepositoryResources`-fed + notice). D-MEL-1=A (a rhythm card owns meter via a `MeterEffect`; meter is a model-construction `FourFour` default). **Melody-path finding CLOSED as not-a-bug** — meter collision by construction (Core Minor holds zero 6/8 progressions); runs A/B no divergence; ST-CSV3-6 confirmed C2a healthy; **no package ask** (`MGP-ALWTTT-MEL-ORDER-1` not filed). Overlay outer-scroll fix. `SongCompositionUI` gained `CanApplyDefinition` / `ApplyCardDefinitionToPart` cores (mechanical extraction, production byte-identical). Integration §12 rewritten as CLOSED with a location correction (the `?? default` is the audience/`LoopFeedbackContext` path, not the render path). Smokes ST-CSV3-1..9 + 5b/5c PASS. Gate `#if ALWTTT_DEV`. CSV-4 listening pass UNBLOCKED. Classification: semantic + operational + lifecycle. Homes: `SSoT_Dev_Mode.md` §18.1/§18.6/§18.10/§18.11/§9.16 · `SSoT_Runtime_CompositionSession_Integration.md` §8 inv 9 / §12 · `SSoT_Card_Authoring_Contracts.md` §5.16 · boundary §4.3 · `CURRENT_STATE.md` §2/§4 · `coverage-matrix.md`. Doc-pass batch: CSV-3-DOC.

---

## 2026-07-22 — BAL-1: consumer-side mix gains (bytes plane) adopted

Adopts **MGP-MIX-1** (delivered in MidiGenPlay 1.2.0) as ALWTTT's second mix
plane: a per-`(musicianId, TrackRole)` **gain** baked into the generated MIDI as
a CC7 event at render time, distinct from and composing with the live per-musician
axis. Contract home: `SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8.3 (flipped
pending→**ADOPTED**); ALWTTT model: `SSoT_Audio.md` §4.6.

**Task 0 — live-plane collision fix (the prerequisite).** The MPTK read corrected
the mechanism the boundary originally recorded. F-MPTK-1: MPTK resets every
channel's CC7 to 100 on **each** play (`MPTK_Play → MPTK_InitSynth → new
MPTKChannels → fluid_channel_init_ctrl`; `EnableResetChannel` default true) — the
`OnSongStartedInternal` re-assert loop is **required**, cannot be retired. F-MPTK-2:
`OnEventStartPlayMidi` fires *before* tick-0 events, so the baked preamble is the
last writer at song start (the boundary's original "re-assert overwrites the baked
CC7" direction was inverted). Fix (D-BAL-6=B + D-BAL-7): all musician-channel live
writes route through one boundary `WriteChannelVolume01` that **composes**
multiplicatively with the baked gain (`live01 × bakedGain × 100/127`; identity in ⇒
identity out), and the re-assert is **deferred** past tick-0 (`ReassertLiveMixAfterPreamble`,
waits `CurrentTick > 0`). The loop is kept, deferred, composed.

**Delivered.** `MixGainProfileSO` (content SO, keyed `(musicianId, TrackRole)`,
default 1.0, Rhythm warn+ignore); gig-start resolution (`GigManager.StartGig →
SetGigMixGains`, D-BAL-8=A serialized field); `mixGains:` threaded into the per-part
`GenerateSinglePart` call (gig loop only; `GenerateSong`/jam/menu stay ungained);
gain folded into `ComputeHashFromTrackEntry` → stem + bundle keys (D-BAL-3=A: gain
enters the hash regardless of lifecycle, cache replay can never serve stale CC7);
`appliedCc7ByTrack` readback (incl. bundle-cache replay) + a live-composed CC7
Dev-Mode strip (`GetLiveComposedCc7`).

**Decisions.** D-BAL-1=C (dedicated content SO) · D-BAL-2=A (hand-authored ensemble
intent) · D-BAL-3=A (fixed per gig, hash-participating) · D-BAL-4=A (content data,
not player save) · D-BAL-5=A (no drum ask) — all locked at batch open; D-BAL-6=B
(multiplicative live×baked compose) · D-BAL-7 (keep-defer-compose the re-assert) ·
D-BAL-8=A (GigManager serialized field) — locked at resolution.

**Smoke ST-BAL-1..7 all PASS on 1.2.0.** (1) byte identity ungained · (2) gain=1.0
audible identity, CC7=100 · (3) gain=0 mute-without-delete · (4) plane composition
~0.25 composed / ~50 at live 1.0 (the D-BAL-6=B proof; verified numerically via the
live-composed CC7 strip) · (5) start-race F-MPTK-2 regression (persisted balance holds
every song) · (6) Rhythm warn+ignore · (7) cache replay after gain change. Anti-
compensation rule normative (gains ≠ per-patch loudness correction; that is package
`volume01` / D-MIX-6). MidiGenPlay package untouched (consumed the 1.2.0 surface only).

Classification: semantic + operational + lifecycle. Authority:
`SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8.3 · `SSoT_Audio.md` §4.2/§4.6 ·
`SSoT_Runtime_CompositionSession_Integration.md` §8 inv 9 · `CURRENT_STATE.md`.

---

## 2026-07-21 — SINGER-1: Pink Trombone articulatory singer integrated

New primary-authority SSoT `systems/SSoT_Singer_Voice.md`. The Pink Trombone
voice (POC, research-class verdict) is promoted into ALWTTT as an optional singer
for the melody track, scoped to the singer character (Zig, `musicianId="3"`).
It sings a musician's `Melody`/`Lead` **stem** (already returned by
`RenderSinglePart`, §8 inv 9) and mutes that channel via `SetChannelVolume`;
unmatched melodies play as GM MIDI (coexistence by construction). Transport
resolved D1=A (dsp anchor at `OnSongStarted` + per-profile `startTrimMs`; offset
constant to one DSP buffer, not drift). Budget: 1 active / 2 hard ceiling.
One `[SINGER-1]` seam added to `CompositionSession` (`LoopPlaybackStarting`
before `PlayRaw`); `MidiMusicManager` and MidiGenPlay unchanged. Fork relocated to
`Assets/ThirdParty/PinkTrombone/` (MIT, POC-FORK 1–7). `PinkTromboneBackingPlayer`
+ original `PinkTromboneSinger` retired. ST-V1..V8 PASS. Docs: new SSoT +
`SSoT_Runtime_CompositionSession_Integration` inv 12 + `SSoT_Audio` pointer +
INDEX/coverage rows. `PinkTrombone_Voice_Levers.md` relocated to `reference/`.
Open (not blocking): D4=A profile field on `MusicianCharacterData`; Highlight×mute
and cap=2 second-voice deferred to Dev Mode; mixer routing follow-up.
Classification: semantic + structural + authority + lifecycle.

## 2026-07-20 — CSV-4 (PARTIAL CLOSE): asset cleanup, MGP-BAGGAGE-1 resolution, content-standard decisions

Content + cross-boundary batch of the **CSV** arc. **No code change, no gameplay change,
no smoke tests** (documentation and content only). **CSV-4 closes PARTIALLY** — the
listening pass and the naming application are deferred out of it. No document records it
as a full close.

### Content deleted (ALWTTT-side, `Assets/`)

**Worklist A — 12 local orphan assets**, exactly as specified in the pre-replacement
sub-roadmap §4.1.1 (6 chord progressions, 6 drum patterns):
`Prog_Ionian_FourFour_4m_0_4_0_0-…` · `Prog_Ionian_FourFour_4m_0_4_5_1-…` ·
`Prog_Ionian_ThreeFour_4m_0_3_3_0-…` · `Untitled` · `Untitled 1` (all five in
`Assets/Resources/ScriptableObjects/Patterns/Chords/`) · `1 chord 1 measure`
(`…/Chord Progressions/Tests/`) · `Drum_4-4_1m_BDSN` · `Drum_4-4_2m_CHBDSNOH` ·
`Drum_6-1_2m_CHBDSNOH` · `LLMTest` · `TestSmokeSMR7` (all five in `…/Patterns/Drums/`) ·
`DrumPattern-DefaultFourFour` (`…/ScriptableObjects/Drum Patterns/`). Deleting the first
five emptied `Assets/Resources/ScriptableObjects/Patterns/Chords/`, which was removed
with them.

**5 local style bundles** — test content, not starter: `Backing Card Config [I – IV – V – I]` ·
`Backing Card Config [I – vi – IV – V]` ·
`2_Composition_001_CompositionPayload 1_Backing_StyleBundle` ·
`2_Composition_001_CompositionPayload_Backing_StyleBundle` ·
`2CBacking001TestProg_Payload_Backing_StyleBundle`.

**One asset authored:** `Test_Scale_Melody_4-4_4m_14n`, in
`Assets/Resources/ScriptableObjects/Patterns/Melodies/` — the correct (plural) scan root.

Verified against a fresh Export All: counts dropped exactly as predicted, no LIVE asset
lost a reference, no LIVE asset gained `ORPHAN`.

### Three export baselines — which are void

`230` (CSV-1c corrected) → `218` (post-worklist-A) → **`183` (post-MidiGenPlay-1.1.0)**.
**Only the 183 set is current. The 230 and 218 sets are superseded and must not be
reused.** The pre-fix 181-asset export was already void.

### MGP-BAGGAGE-1 — filed, answered package-side, adopted (same day)

ALWTTT measured 28 package assets that no consumer referenced and that in most cases
could not render. ALWTTT cannot delete them (edits under `Packages/` revert on update;
D-CSV-7=A), so the finding was filed as an ask. Package-side answer: none of the flagged
assets was intentional — no runtime fallback, no editor template, no test fixture.
**33 assets retired, 8 moved** to `Samples/ExampleCatalogue/ChordProgressions/`, taking
them out of `Resources.LoadAll` reach. Package-side additions to ALWTTT's list:
`Test Progression`, `Melodic Style - Test 1`, and the three `_*List` containers (kept but
emptied, package-side D-BAG-4). Consumer re-export verifies `EMPTY` / `NO-LANES` /
`ALL-SILENT` / `OVERFLOW` at **zero** across package-origin assets; gig smoke green.
**Standing rule adopted:** any reappearance of those four flags on a package-origin asset
is a package-side regression warranting a new ask, not consumer tolerance. Recorded in
`SSoT_ALWTTT_MidiGenPlay_Boundary.md` §8.2.

**Poly Synth correction — our export was faithful; the asset was mis-authored.** The
package handoff §4.1 attributed the `Poly Synth` / `Warm Pad` duplicate to an extraction
artifact in `CompositionInventoryWindow`. That does not hold: the window reads
`PatchName` and `PatchIndex` **verbatim** (dup key `SoundFont|Bank|PatchName|PatchIndex`,
four raw fields, no derivation, no 0/1 normalisation), and the 1.0.0 export showed **both**
fields of `Poly Synth` carrying Warm Pad's values. 1.1.0 corrected the asset
(`90 - Poly Synth` / 90, no `DUP`). **No consumer code change is owed**; handoff §7.4 is
closed as resolved package-side, not as consumer debt.

### Decisions locked

- **D-CSV-7 = A** — asset ownership is **location-based**. `Assets/` is ALWTTT's;
  `Packages/` is MidiGenPlay's. ALWTTT never renames or deletes package-side; it files
  asks. **Rider: naming authority ≠ moving authority** — a rename must not change an
  asset's position relative to a Resources scan root (that is D-CSV-14, CSV-5).
- **D-CSV-15 — both mechanisms retained.** Melody is phrase-driven in current card
  content (every `MelodyCardConfigSO` uses `phrasePaletteOverride`), *and*
  `MelodyCardConfigSO.patternOverride` is retained **deliberately** as the landing surface
  for a future MIDI-import path (human-composed DAW melodies → game-readable melody
  patterns). Neither mechanism is deprecated; both authored local patterns are kept.
- **D-CSV-16 = A, pending execution.** The card → bundle reverse index is owed, and it
  moved from *nice to have* to **blocking**: with the test bundles deleted, liveness of
  the Modal and Test palettes could only be established from the user's statement, not
  from tooling. **Scope not yet assigned to a batch.**
- **D-CSV-18 = A** — all 79 instruments are `source: pkg`, so instrument curation targets
  the **pools** (`InstrumentRules` + per-musician whitelists, ALWTTT-owned), never the
  assets. Nothing sounds in the demo without an explicit listening verdict.
- **D-CSV-19 = A** — the renamer is a **separate editor window**, not a mode inside
  `CompositionInventoryWindow`. The inventory window keeps its read-only invariant
  (§17.2 / ST-CSV-7) so it stays trustworthy as the verification surface before and after
  a rename run. Batch label **CSV-4b**.
- **D-CSV-21 = C, then superseded by D-CSV-23.** Listening scope was set to the 14
  reachable progressions (Core Major 8 + Core Minor 6), Test's 4 cut without listening,
  Modal's 10 deferred. D-CSV-23 redirected Modal from *deferred* to *merged*, so D-CSV-21
  is recorded as resolved-and-superseded, not as live guidance.
- **D-CSV-22 = B** — CSV-3 runs before the melody investigation, because R2a is the
  instrument that makes the investigation tractable.
- **D-CSV-23 = A+B** — chord content standard. **(A)** Default progression length becomes
  **8 measures**, matching the 8-measure part, applied to *new and repaired* content —
  **not** a mass re-authoring of the existing 4-measure set. **(B)** The Modal palette is
  dissolved into Core Major / Core Minor by tonic, so each palette carries modal colour
  rather than being restricted to diatonic major/minor. Registered as **CR-10**; executed
  at **CSV-6**, not CSV-4.

### Package-side registry movements

- **D-BAG-3 / MGP-MIX-1 — OPEN.** `volume01 = 1.0` on all 70 melodic instruments is
  unauthored, not deliberately flat. It is a package authoring field and stays there, so
  ALWTTT has **no consumer-side per-instrument gain** and must not edit package assets to
  get one. ALWTTT input delivered 2026-07-20: granularity **per musician** (the model is
  keyed `(musicianId, TrackRole)` end-to-end since BASS-1, and "the bass is too loud" is a
  sentence about a character); composition law **multiplicative** (`volume01 × gain`,
  gain defaulting to 1.0) so package-side loudness normalisation composes instead of being
  discarded; and a consumer-side consequence on the application point — velocity scaling
  changes timbre as well as level with soundfonts, which would invalidate the
  per-instrument listening verdicts D-CSV-18 requires, whereas CC7 leaves timbre intact.
  Not closed by 1.1.0. **Blocks any ALWTTT mix-balance batch.**
- **BASSFILL-1 recalibrated, not withdrawn.** Filed on "27 of 30 live progressions trigger
  `BASS-GAP`". The 8-measure standard (CR-10) extinguishes the flag on most future content
  by construction, so the ask drops from *audible demo defect* to *robustness gap* — still
  a silent failure mode (any later 4-measure progression, or any 16-measure part,
  reproduces it), but it no longer blocks the demo and should not outrank MGP-MIX-1.
  **Preferred remedy if addressed:** a generation-time warning when the progression does
  not cover the part, rather than automatic fill — a progression that ends and leaves air
  can be an intentional musical choice.
- **D-CSV-14 reduced.** The package-side chord-progression Resources root no longer exists
  (moved to `Samples/` in 1.1.0), so `Patterns/{Chords,Drums,Melodies}` are the only
  package-side scan roots and the remaining mismatch is **exclusively Assets-side**:
  local chords under `ScriptableObjects/Chord Progressions/*`, and two local melody
  patterns under `Patterns/Melody` (singular) while the correct root is `Patterns/Melodies`
  (plural) — evidenced by `Test_Scale_Melody_4-4_4m_14n`, authored in the plural folder and
  *not* flagged `OFF-ROOT`. Still CSV-5's; **no longer cross-boundary**.

### Reachability corrections

`Chord Palette - Test` is now `ORPHAN` (its bundle was deleted), so its 4 progressions are
dead. Live backing content is `Backing Card Config - Core Major` (8) and `- Core Minor`
(6); `- Modal` (10) exists but no card references it. **Reachable set = 14 of 33.** Live
drum set is **26, not 27** — `DNB 4-4 2m test` hung off the now-deleted package
`DrumPatternPalette`. Both figures rest on the user's statement, not on tooling (D-CSV-16).

**The `Samples/` count nuance is expected, not a regression.** The handoff §7.2 predicted
the consumer count would drop by the 8 moved assets. It did not, correctly:
`CompositionInventoryWindow` discovers via `AssetDatabase.FindAssets<T>()`, deliberately
broader than `Resources`. The move achieved its purpose — `Resources.LoadAll` no longer
returns them — but the inventory lists them permanently until the window distinguishes
origin. A third `sample` origin is specified for CSV-4b
(`SSoT_Editor_Authoring_Tools.md` §17.6).

### Finding carried out of CSV-4 — evidence classes kept separate

With rhythm 6/8 + Core Minor + Singing Field, the melody follows neither the meter nor the
scale. **This is not classified as a bug and ownership is not assigned; CSV-3 assigns it.**

- *Observed:* the divergence itself, under that combination.
- *Code truth, confirmed:* `default` on the `TimeSignature` enum is `FourFour` (member 0)
  — confirmed package-side in the MGP-BAGGAGE-1 handoff §1, where the same property
  explained why every unauthored package asset reported 4/4.
- *Inferred, unvalidated (1):* `CompositionSession` resolves
  `partEntry?.timeSignature ?? default`, so a part whose meter was never set would be
  silently 4/4.
- *Inferred, unvalidated (2):* `MelodyTrackComposer` derives its scale from
  `part.Tonality` / `part.RootNote` while harmonic context comes from the progression's
  chord events — two independent sources that can diverge.
- *Content fact:* Core Minor holds **zero** 6/8 progressions, so that combination is a
  meter collision by construction.

Recorded ALWTTT-side in `SSoT_Runtime_CompositionSession_Integration.md` §12 (new).
Meter ownership registered as **D-MEL-1** (CSV-3). **Consequence: the listening pass is
blocked** — a verdict issued against a mis-rendering engine blames the asset.

### Deferred out of CSV-4

- **Listening pass (worklist D)** — blocked by the melody finding; reopens after CSV-3.
- **Naming application (worklist E)** — convention drafted as
  `planning/Design_Asset_Naming_v0_1.md` (planning, non-normative); applied at **CSV-4b**,
  together with the `sample` origin classification and, if CSV-5 has not taken it, the
  `Patterns/Melody` → `Patterns/Melodies` alignment.

### Documents changed

`SSoT_ALWTTT_MidiGenPlay_Boundary.md` (§4.3 + new §8.2) · `CSV_Composition_Validation_Sub_Roadmap.md`
(§2 CR-10 + CR-7 rider, §3 ledger + D-MEL-1, **§4.1.1 replaced wholesale**, §4 batch table
+ CSV-4b + blocking note, §5 asks, §8 homes) · `SSoT_Editor_Authoring_Tools.md`
(§17.2, §17.6, §17.7, §17.10, new §17.11) · `SSoT_Runtime_CompositionSession_Integration.md`
(new §12) · new `planning/Design_Asset_Naming_v0_1.md` · `SSoT_INDEX.md` ·
`coverage-matrix.md` · `CURRENT_STATE.md` (§1, §2, §4, §5).

Change classes: **integrative** (package baggage disposition, 1.1.0 adoption, D-BAG-3) ·
**operational** (baseline re-measurement, ask priorities, D-CSV-14 scope) · **semantic**
(chord content standard, silent 4/4 meter default, pool-level instrument curation) ·
**structural** (new naming convention doc + its registration).

---

## 2026-07-18 — CSV-1 + CSV-2: composition inventory window + dev instrument overrides (closed; CSV arc opened)

Opening batch of the **CSV** arc (Composition Session Validation). Tooling only —
no gameplay change, no content change, **no MidiGenPlay file touched**, and no new
production API. The arc is parallel to / behind S5i, which remains the live front.

- **`CompositionInventoryWindow` (CSV-1).** New editor window
  (`Assets/Scripts/DevMode/Editor/`, `#if UNITY_EDITOR && ALWTTT_DEV`) — the first
  structured view of the composition asset inventory in either project. Seven views
  (style bundles · drum patterns · chord progressions + palettes + libraries ·
  melody patterns + phrase archetypes + phrase palettes · melodic instruments ·
  percussion instruments · Names Report), filters (TS / package-vs-local / text /
  orphan / duplicate / flagged / bundle-reachable / editable reference part
  measures), derived health flags, and `Print` + `Export JSON` per view following the
  `CardInventoryWindow` pattern. Reuses the existing read paths
  (`PatternRepositoryResources`, `TrackPatternConfigStoreResources<T>`,
  `InstrumentRepositoryResources`) rather than re-implementing them. Mutates
  nothing (ST-CSV-7).
- **Health flags as a curation worklist.** `BASS-GAP` (progression shorter than the
  reference part) is the **static face of CR-7's "bass ends early"** — the bass
  renders the progression once with no repeat-to-fill
  (`SSoT_Composer_Bass_Track §1`) while the backing tiles. Plus `SHORT-TAIL` /
  `OVERFLOW` / `BPMEAS-MISMATCH` / `NO-LANES` / `ALL-SILENT` / `ORPHAN` / `DUP#n`
  and instrument soundfont/octave/volume checks. Duplicate signatures deliberately
  exclude names and metadata so a rename cannot hide a duplicate.
- **Documentary home: D-CSV-6=A.** `SSoT_Editor_Authoring_Tools.md` §17 (ALWTTT),
  mirroring `CardInventoryWindow`. `SSoT_Authoring_Tools.md` §4 assigns package docs
  to tools that *author or edit* package assets; this one authors nothing, and
  documenting it package-side would have promoted a read-only game-side curation
  browser into package documentation authority.
- **Dev instrument overrides (CSV-2), D-CSV-5=A refined.** Per-track melodic +
  percussion pickers in the Composition tab (`SSoT_Dev_Mode.md` §18.9), siblings of
  the §18.4 pattern rows but a **different mechanism**: the pick writes
  `TrackEntry.overrideMelodicInstrument` / `overridePercussionInstrument` directly.
  Those GUIDs already participate in `trackInputsHash`, so the stem cache stays
  coherent by construction — no separate dictionary, no cache bypass, and
  `SongCompositionUI` / `SongConfigBuilder` / `MidiMusicManager` are untouched.
- **The non-obvious part: invalidation shape.** Assign/clear route through a new
  `CompositionSession.DevInvalidateForInstrumentOverride(partIndex)` that invalidates
  with **`keepInstruments: false`** — mirroring the instrument-**card** path, not the
  `DevOverrideStamp` pattern path. Preserving instruments would retain
  `PartCache.resolvedMelInstByTrack`, which is re-fed into the next
  `RenderSinglePart` as `instrumentOverrides`, letting a stale voice beat the new
  pick. Recorded in `SSoT_Runtime_CompositionSession_Integration.md` §8 inv 9 as the
  deliberate asymmetry against the pattern-override paragraph.
- **Clear/restore + card supersession.** Clear restores the pre-dev field state —
  including a prior *card* override, not merely null — byte-identically under a
  pinned seed (ST-CSV-3); the mechanism is the session pin map, which is *skipped*
  rather than overwritten while an explicit override is set. A later
  `InstrumentEffect` card takes the field back (`ApplyInstrumentEffect` rewrites
  unconditionally); the tab detects this, reports `superseded by card`, and drops its
  record without restoring — card truth is newer.
- **Full catalogue for probing.** Entries outside
  `InstrumentRules.GetPermittedMelodic(musician, role)` are annotated
  `(outside permitted set)` and remain selectable, mirroring the `(off-band)`
  convention of §18.6. Percussion has no permitted rule in v1 and is unannotated.
- **Smokes ST-CSV-1..8 all PASS** (§9.15): BC gate, melodic apply, clear/restore
  regression, percussion routing, card-stomp detection, outside-permitted probing,
  window inertness, production compile.
- **Decision-ID correction.** An earlier draft labelled the window's compile gate
  `D-CSV-7`, colliding with the naming-ownership question already registered under
  that ID in the sub-roadmap. `D-CSV-7` keeps its original meaning; the gate decision
  is **D-CSV-10=A**.
- **Open, carried forward.** **CSV-1b** — palette/library discovery goes only through
  `TrackPatternConfigStoreResources`, which scans only
  `Resources/ScriptableObjects/Patterns/<type>`, while most project palettes live
  elsewhere; the first real export found 1 drum / 1 chord / 1 phrase palette against
  5 / 4 / 2 referenced by style bundles, so `refs` and `ORPHAN` are unverified
  (38/40 drum patterns and 13/13 progressions falsely flagged). Fix is to union the
  scan with `AssetDatabase.FindAssets`; must land before CSV-4 curation.
  **D-CSV-11** — every `ChordProgressionData` reports `Measures = 0` and
  `TimeSignature = FourFour` regardless of asset name, which makes the progression
  length flags uninformative and sits upstream of CR-7's static diagnosis.
- **First-export findings** (181 assets: 114 package, 67 local) recorded in
  `CSV_Composition_Validation_Sub_Roadmap.md` §4.1.1 — drum patterns are the healthy
  family (40 assets, 5 time signatures, zero meter mismatches), the melody-pattern
  family is entirely empty placeholder (12 identical assets; melody is
  phrase-archetype-driven in practice), instrument metadata is uniformly clean
  (70 melodic, one soundfont, `volume01 = 1.0` on all) so CR-4 curation is a
  listening pass rather than a metadata pass, and naming has at least four
  competing schemes plus `Untitled` / `Untitled 1`.

Docs touched: `SSoT_Editor_Authoring_Tools.md` (§3 table, §13, §14.8/§14.9, new §17),
`SSoT_Dev_Mode.md` (header, §6, §18.8/§18.9, §9.15, §10),
`SSoT_Runtime_CompositionSession_Integration.md` (§8 inv 9),
`CSV_Composition_Validation_Sub_Roadmap.md` (batch table, decision ledger, §4.1.1,
§4.1/§4.2 closures), `CURRENT_STATE.md`, `coverage-matrix.md`.

### Rider — CSV-1b + CSV-1c (same day, 2026-07-18): inventory discovery corrected

Two micro-batches closing a reporting defect the first real export exposed. Editor-only,
read-only, no runtime code, MidiGenPlay untouched.

- **CSV-1b — palette discovery.** `TrackPatternConfigStoreResources` scans only
  `Resources/ScriptableObjects/Patterns/<type>`; most project palettes live elsewhere.
  Unioned with `AssetDatabase.FindAssets`. Drum palettes 1→6, phrase palettes 1→3,
  drum orphans 38/40→13/40, archetype orphans 6→0.
- **CSV-1c — pattern + instrument discovery (D-CSV-12=A+B).** Chords did not improve
  under CSV-1b, which diagnosed the same defect one layer down: the in-use progressions
  live under `ScriptableObjects/Chord Progressions/{Major,Minor,Modal,Tests}`, a sibling
  of `Patterns/`, never scanned. Same union applied to patterns and instruments, plus a
  reference harvest over palettes/libraries/bundles. **Chord progressions 13 → 48**;
  orphans 13/13 → 14/48 and the remainder are genuinely dead. `HARVESTED = 0` — the
  AssetDatabase union alone sufficed; the harvest stands as a safety net.
- **New flags.** `OFF-ROOT` (exists, but no runtime repository resolves it) and
  `HARVESTED` (no scan found it; present only via a reference).
- **Export All** — one folder pick writes all seven views; shares `BuildJsonForView`
  with the per-view export, which is unchanged.
- **D-CSV-11 dismissed.** `ChordProgressionData.Measures`/`TimeSignature` **are**
  authored; the universal `0` / `FourFour` reading came from a sample containing only
  dead assets. No package ask.
- **Two findings carried forward.** (1) **All 30 live chord progressions are
  `OFF-ROOT`** — `PatternRepositoryResources` resolves none of the content the game
  plays, so the §18.6 dev Backing dropdown has only ever been able to offer dead assets
  (**D-CSV-13**, CSV-3), and the underlying scan-root mismatch is **D-CSV-14** (CSV-5,
  cross-boundary; local melodies show the same shape, `Patterns/Melody` vs the
  configured `Patterns/Melodies`). Playback is unaffected — palettes and bundles hold
  direct references. (2) With D-CSV-11 dismissed, **`BASS-GAP` fires on 27 of the 30
  live progressions** (19 are 4-measure against an 8-measure default part); combined
  with the bass's single-pass no-repeat-to-fill contract this is the strongest
  pre-CSV-5 evidence for `MGP-ALWTTT-BASSFILL-1`.
- **Clean-slate worklist** in sub-roadmap §4.1.1: 12 local deletions (all orphan test
  residue), 2 design calls (the only two authored melody patterns, both unreferenced,
  in a mechanism no card uses), 28 package-baggage items that ALWTTT cannot delete.
  **Bundle cleanup is not decidable from this export** — no card → bundle reverse index
  exists (new gap `SSoT_Editor_Authoring_Tools §17.10`).

Rider docs touched: `SSoT_Editor_Authoring_Tools.md` (§17.2/§17.4/§17.6/§17.7 rewritten,
new §17.10, §14.8 resolved), `SSoT_Dev_Mode.md` (§18.6 coverage limitation),
`CSV_Composition_Validation_Sub_Roadmap.md` (§4.1.1 rewritten + worklist, batch table,
D-CSV-11 resolved / D-CSV-12 locked / D-CSV-13 measured / D-CSV-14 registered),
`CURRENT_STATE.md`, `coverage-matrix.md`.

---

## 2026-07-17 — DBG-C2: composition-debug interactive controls (closed; MGP-ALWTTT-DBG arc closed)

The write/interactive half of the composition-debug feature. Consumes only
package surfaces recorded by DBG-C1 (composite keying, the `patternOverrides`
step-0 override, the runtime Roman importer, the DBG-2 pattern repository);
**no MidiGenPlay file touched.**

- **`patternOverrides` LIVE.** `CompositionSession.DevPatternOverrides`
  (`static`, dev-only, `MusicianTrackKey → PatternDataSO`) passed to
  `RenderSinglePart` when non-empty (null idle). D-C1-1's inert C1 passthrough
  now carries values; package precedence step 0.
- **Per-track override UI.** Rhythm/Backing/Melody dropdowns from the full
  runtime registry (`PatternRepositoryResources`, TS-filtered), off-band
  assets annotated (D-C2-2=A). Bassline vetoed (shared progression, package
  warn+ignore); Harmony vetoed (no v1 channel).
- **Roman → Backing override (D-C2-1=A).** Free text →
  `ChordProgressionRuntimeImporter.TryParseRoman` (part TS + editable
  tonality/measures/default-duration) → `ChordProgressionData` Backing
  override. Importer verdict verbatim, out-of-alphabet ⇒ hard fail (nothing
  applied), instance `DontSave` and never persisted.
- **R2a debug-play (D-C2-3=A).** "Re-render part now" bumps `DevOverrideStamp`
  → fresh render through the normal seeded `PlaySinglePartLoop`; seed-pinned ⇒
  bit-reproducible. Distinct from the design doc's §4 card-injection R2a
  (still M1.5 Phase 5, unbuilt).
- **Cache interaction (D-C2-4=A).** Overrides never cache-keyed:
  `MidiMusicManager` bypasses stem/bundle caches when overrides are supplied
  (Mod-DIR-style one-shot bypass); `CompositionSession` stamp-invalidates
  `PartCache` (keepTempo+keepInstruments) on change. Clear restores baseline.
- **A1 CONFIRMED** against `Design_Composition_Debug_Tab_v0_1 §3.1` (was open
  at C1). `GenerationDebugFormatter` unchanged.
- **BC gate:** dev OFF or all controls idle ⇒ byte-identical (ST-C2-7);
  clear/restore regression (ST-C2-8); production compile zero tab footprint
  (ST-C2-9).

Decisions D-C2-1..4=A · A1 confirmed; inherited D-C1-1=A / D-C1(seed)=A /
D2=A / D3 / D-DBG1..5 / ID-1..4 / E-1..5(+1b/2b). ST-C2-1..9 PASS. Primary
homes: `SSoT_Dev_Mode.md` §18.4–§18.8 · `SSoT_Runtime_CompositionSession_Integration.md`
§8 inv 9. **Follow-up:** DBG-OBS-1 (non-blocking readback-display note).
**Arc:** MGP-ALWTTT-DBG CLOSED — write `Roadmap_ALWTTT_Debug_Seams` as the
arc-close deliverable. SSoT_INDEX + ssot_manifest: no change.

---

## 2026-07-17 — DBG-C1: MusicianTrackKey consumer migration + composition-debug read surface (closed)

Consumer read-side half (D1=B) of the MGP-ALWTTT-DBG arc. The package
(MGP-ALWTTT-DBG-1) re-keyed `PartRender.stemsByMusician` / `melInstByMusician`
/ new `resolvedByTrack` and the `RenderSinglePart` override maps by
`(musicianId, TrackRole)` (`MusicianTrackKey`), added a trailing
`patternOverrides` map, and promoted the `chd:` per-chord marker to governed
contract (MGP `SSoT_Composer_Backing_Track §2.1`). DBG-C1 is the consumer
adoption:

- **Composite keying end-to-end.** `MidiMusicManager` (stem/bundle cache,
  `RenderSinglePart` signature → `trackInputsHashByTrack` + inert trailing
  `patternOverrides`, D-C1-1=A; merged-rebuild ordering now pairs
  `ChannelMusicianOrder[i]`/`ChannelRoles[i]`), `CompositionSession`
  (`PartCache.resolvedMelInstByTrack`), `SongConfigBuilder`
  (`ComputeTrackInputsHashesForPart` per-track). The `FlattenInstrumentReport`
  + id→key expansion shims are deleted.
- **BASS-1 carve-outs retired.** `FilterOutMultiTrackMusicians` +
  `CountTracksForMusician`, the multi-track hash omission, and the `FromUI`
  multi-track pin skip are removed — multi-track musicians are cacheable again
  (ST-S2: `cacheEnabled=True`, per-role hashes; bundle key
  `…@@2:Backing#…,2:Melody#…`). Boundary §4.3 BASS-1 request → **RESOLVED**.
- **Read-only truth surface.** `MidiMusicManager.LastResolvedByTrack` /
  `LastPinnedByTrack` / `LastRenderSerial|PartIndex|Bpm|FromCache` (published
  on every render return; bundle replay republishes the original snapshot,
  D-DBG5=A) + `GetChordTimelineSnapshot()`/`ChordTimelineEntry` (production
  API over the governed chd: contract).
- **Dev surface** (`#if ALWTTT_DEV`): `DevCompositionDebugTab` +
  `GenerationDebugFormatter` — two-phase intent/resolved per-track log,
  `'*'` resolved-only convention (**A1**, per `Design_Composition_Debug_Tab_v0_1
  §3.1`, doc absent from PK — carried open), Compact/Full flag on
  `GigDevSettingsSO`, Copy fingerprint, seed pin (closes `SSoT_Dev_Mode §8.7`),
  infinite composition-loop toggle (`CompositionSession.DevInfiniteCompositionLoop`;
  countdown resets, per-loop host hooks keep firing — D2=A; `IsFinalLoopRunning`
  dev exemption so the CARD-UX-1 final-loop deny does not misfire, D3).
- **BC gate:** dev OFF + no overrides + same seed ⇒ single-track output
  byte-identical (ST-S1 PASS; the only stem-key change is a deterministic
  `:{role}` segment).

MidiGenPlay untouched (consumed the DBG package contract, redefined nothing).
Decisions D-C1-1=A · D-C1(seed)=A · D2=A · D3; inherited D-DBG1..5 / ID-1..4 /
E-1..E-5. ST-S1..S10 PASS. Primary homes:
`SSoT_Runtime_CompositionSession_Integration.md` §8 inv 9 (+ §10/§11 riders,
inv 11 dev rider) · `SSoT_ALWTTT_MidiGenPlay_Boundary.md` §4.3 · `SSoT_Dev_Mode.md`
§18 (+ §3/§6/§8.7). **Next:** DBG-C2 (interactive controls) → arc-close
`Roadmap_ALWTTT_Debug_Seams`. SSoT_INDEX + ssot_manifest: no change.

---

## 2026-07-16 — TLM-1: `ALWTTT_DEV` run telemetry logger (closed)

**Type:** semantic (new dev surface contract) + operational (S5i unblocked) + lifecycle (TLM-1 closed; optional rider TLM-1b opened as backlog). **No gameplay/semantic change to shipped systems.** Opened by BALANCE-XREF (BR-D2=A) and slotted immediately before S5i; this entry closes it.

- **New dev surface.** `DevRunTelemetryLogger` (`Assets/Scripts/DevMode/DevRunTelemetryLogger.cs`, whole file inside `#if ALWTTT_DEV`; static, lifecycle owned by `DevModeController` `Initialize()`/`Shutdown()` — sibling pattern to `DevGigOutcomeTracker`). **Read-only** sensory-bus subscriber (`GigStartedEvent` reset + `RequiredSongCount`, `CardPlayedEvent` ordered plays, `LoopResolvedEvent` loop count, `GigOutcomeEvent` writes the record). Publishes nothing; mutates no game state; MidiGenPlay untouched.
- **Record + output.** One JSON-Lines object per gig (schemaVersion 1): `timestampUtc`, `sessionId` (per-play-session), `encounterLabel`, `requiredSongCount`, `won`, `lossCause`, `songsCompleted`, `loopsPlayed`, `roster` (musician CharacterIds), `audience[]` (authored CharacterName + spawn index + endVibe/maxVibe/convinced — snapshotted at `GigOutcomeEvent`, which fires **before** `WinGig`/`LoseGig` cleanup), `plays[]` (cardId + **song-index-at-play-time** + isComposition + inspirationCost, ordered), `playCounts[]`. Song-index-at-play-time is the mandated BALANCE-XREF confound guard (the "Madness"/SFX late-run correlation trap). Output: Editor → `<projectRoot>/DevTelemetry/gig_runs_YYYY-MM-DD.jsonl` (outside `Assets/`, gitignored); dev Player builds → `persistentDataPath/DevTelemetry/`. Never in `Resources`; strips clean from production builds. Stats tab shows a "Last gig written to: …" line.
- **Decisions.** **D-TLM-1=A** (JSON Lines over CSV — the schema is inherently nested). **D-TLM-2=B** (mandated fields + schemaVersion/timestampUtc/sessionId/requiredSongCount + per-play isComposition/inspirationCost + per-audience convinced — every addition already in an event payload or one property read). **D-TLM-3=A** (cohesion-collapse losses NOT logged: `MusicianBase.OnBreakdown → BandCohesion 0 → LoseGig()` never publishes `GigOutcomeEvent`; only `ResolveGigOutcomeAndEnd` does; same pre-existing blind spot as the session tally; `lossCause` therefore constant `"unconvinced_after_final_song"` for logged losses). Publisher-side fix deferred as **optional rider TLM-1b** (needs a per-gig double-fire latch + tally/tutorial side-effect review; open only if S5i hits cohesion losses).
- **Coverage limitations (load-bearing for S5i analysis).** Cohesion losses unlogged (above); editor Debug context-menu Win/Lose bypass the event by design; partial gigs (retry/quit mid-gig) produce no record (accumulators reset on the next `GigStartedEvent`); audience identity uses authored `CharacterName` + spawn index because `AudienceCharacterBase.CharacterId` embeds `GetInstanceID()` and is not session-stable.
- **Regression guarantee.** Logger publishes nothing and mutates no state; gig outcome with the logger active is behavior-identical (**ST-TLM-R1 PASS**). Full smoke set **ST-TLM-1..4 + ST-TLM-R1 all PASS** (win record; loss record; song-index correctness across a multi-song gig; production-build strip clean; regression).
- **Docs touched this pass.** `SSoT_Dev_Mode.md` (new §17 surface + §9.12 smoke rows; update-rule bullet added) · `CURRENT_STATE.md` §2/§3/§4/§5 · this changelog · `coverage-matrix.md` (BALANCE-XREF maxims-doc registration sweep — **partial**: `SSoT_INDEX.md` + `ssot_manifest.yaml` remain owed, absent from working set) · `S5_DemoCutClose_Sub_Roadmap.md` (TLM-1 marked closed + TLM-1b rider). **Verified unchanged:** all subsystem SSoTs except Dev Mode (no semantic/contract change), the maxims doc, all gameplay code paths.
- **Classification.** semantic (new dev-surface contract in `SSoT_Dev_Mode`), operational (live-work front advances to S5i), lifecycle (TLM-1 closed; TLM-1b optional rider parked). Not authority (no precedence change), not structural (no new SSoT; one reference row added to coverage-matrix).

---

## 2026-07-16 — BALANCE-XREF: deckbuilder balance-research integration (maxims doc + TLM-1 opened + BR-D1..4)

**Type:** reference + operational + lifecycle. **No gameplay/semantic change** — documentation-and-planning consolidation. A comprehensive research study of how successful roguelike deckbuilders (Slay the Spire 1/2, Monster Train 1/2, Griftlands; secondary: Balatro, Cobalt Core, Across the Obelisk, et al.) are designed and balanced was cross-referenced against the ALWTTT baseline (starter deck v1.3, ECON-1, S5h rewards, the S5i plan, Phase C scope). Sources were developer-primary where available (GDC 2019 "Metrics Driven Design and Balance", the STS2 AMA, Shiny Shoe / Klei interviews). This entry closes the consolidation batch.

- **New governed doc (reference / design-philosophy).** `planning/Design_Game_And_Card_Maxims_v0_1.md` — the project's consolidated game/card-design **maxims**: six existing maxims lifted from where they already lived (E1 *mínimas cartas* + E2 blind-listener test from `Design_Starter_Deck_v1`; E3 Sound-Design-Priority + E4 Sensory-Contract from `Design_Project_Directives`; E5 budget=tempo/cost=spike from ECON-1; E6 always-showable-build from the project objective) plus **twelve new maxims (N1–N12)** derived from the research, each evidence-tagged. Includes the E1↔N7 reconciliation (axis-distinctness vs. copy-count) and a compact "what the research changes for ALWTTT" section (alignments / gaps / warnings). **Classification:** `reference (design philosophy)` — *not a SSoT*; philosophy/intent that does not override any subsystem SSoT or contract. **Registration owed (not applied — files not in this working set):** `SSoT_INDEX.md`, `ssot_manifest.yaml`, `coverage-matrix.md` should index the maxims doc (mirroring how `Design_Vibe_Telegraph_v0_1` and `Design_Action_Economy_v1` are indexed). Recorded as owed in `CURRENT_STATE.md` §5.

- **Batch opened (code deferred): TLM-1 — run telemetry logger** (`planning/active/S5_DemoCutClose_Sub_Roadmap.md`, new section; slots **before S5i**). An `ALWTTT_DEV`-gated logger that writes one per-gig record (outcome + loss cause; songs/loops; per-audience end-Vibe; **cards played with song-index-at-play-time**; per-card counts) by subscribing to the existing bus (`GigOutcomeEvent`, `CardPlayedEvent`, `AudienceVibeImpactEvent`) — no new gameplay events, zero production impact. Rationale: "build the metric server early" is the study's loudest finding; S5i would otherwise run blind on the two primary metrics (pick rate, appearance-in-winning-runs). The song-index field is the mandatory confound guard against the "Madness"/late-SFX effect (late content spuriously correlates with wins). Smoke set ST-TLM-1..4 defined; DoD = valid record on win and loss, correct song-index, clean Player-build strip, no behavioral change.

- **Decisions (BALANCE-XREF ledger, in the sub-roadmap).** **BR-D1 = B** — reward *skip* will exist (StS model, deck-consistency lever); inert in the single-gig demo, so implemented in Phase C **S6** (scope recorded in `Design_Vertical_Slice_v0_1.md` §3.1). **BR-D2 = A** — TLM-1 (above). **BR-D3 = A** — owned-card reward exclusion (D9) stays absolute for the demo; revisit trigger recorded in `Design_Vertical_Slice_v0_1.md` §11 (allow duplicate/consistency rewards, maxim N7, when a multi-gig run empties the pool). **BR-D4 = B** — no dedicated replan session; consolidate now, fold TLM-1 + the S5i lenses into the existing sequence, forward-point the expensive structural items (run power curve, a break-the-game combo, a Covenant-style difficulty ladder) to Phase C / meta-progression; **S5j is not augmented** (stays §5.4 + tag). A full rebuild was rejected as broad premature rework on an accepted, near-tag baseline.

- **S5i enriched (no new work).** Three research-derived **observation lenses** added to the S5i section: **L1** comprehension at the 15-unique starter (with the N7 add-copies fallback), **L2** the poggable-moment audit (maxim N4; candidate = the deferred Earworm × Captivated combo), **L3** the zero-margin finisher D-DEMO-1 (maxim N5). Lenses on the existing playtest, backed by TLM-1.

- **Docs touched this pass.** `Design_Starter_Deck_v1.md` (v1.4 — corrected the stale "12/10 unique" note to 17/15, framed the divergence as deliberate + S5i-verified, cross-referenced the maxims doc + N7 reconciliation) · `S5_DemoCutClose_Sub_Roadmap.md` (BALANCE-XREF ledger, TLM-1 batch, sequence backbone + reconciled line, S5i lenses) · `Design_Vertical_Slice_v0_1.md` (§3.1 S6 reward-skip + run power curve; §11 BR-D3 trigger + power-curve; §12 cross-refs) · `CURRENT_STATE.md` (§2/§3/§4/§5) · this changelog · **new** `Design_Game_And_Card_Maxims_v0_1.md`. **Verified unchanged:** all subsystem SSoTs (no semantic/contract change), `Design_Action_Economy_v1.md`, `Design_Project_Directives_v0_1.md` (its D1/D2 are *referenced* by the maxims doc, not moved). **Owed, not applied (files absent from this set):** `SSoT_INDEX.md` / `ssot_manifest.yaml` / `coverage-matrix.md` maxims-doc registration; TLM-1 close docs (`SSoT_Dev_Mode.md`) when the batch runs.

- **Classification.** reference-only (the maxims doc + starter-deck note), operational (sub-roadmap sequence + S5i lenses + vertical-slice scope), lifecycle (TLM-1 opened; BR-D1..4 locked). Not semantic, not authority (no precedence change), not structural beyond adding one reference doc.

## 2026-07-16 — DF-INSPLOOP: card-gated per-loop Inspiration effect (+ DEV-WINLOSE)

**What changed (semantic).** Reintroduced per-loop Inspiration generation as a card effect, the effect S5e deferred. New `CardEffectSpec` subclass `AddInspirationPerLoopSpec` (JSON `"AddInspirationPerLoop"`, `amount ≥ 1`). Derived from `TrackEntry.sourceCardDefinition` at `CompositionSession.EvalPerLoopInsp` time via the single helper `AddInspirationPerLoopSpec.SumFor` — never written into `inspirationGenerated` (D-INSP-3=A), so S5e's project-wide zero and the LoopScore complexity-term inertness both hold by construction (D-INSP-4).

**Semantics.** Track-scoped (D-INSP-1=D): active while the carrying card's track is in the looping part; dies on same-role replacement. Additive across distinct tracks (D-INSP-2=A); `MaxInspiration` clamps the total. The flat basal grant (currently 1/loop, `GigFlowSettings.asset`; applied by `GigManager.OnCompositionLoopFinished`) is untouched — the bonus rides the session per-loop path, the same path S5e's basal generation used before it was zeroed. The global `+INS` badge now shows the total per-loop gain (basal + derived); per-track badge shows the track's derived share.

**§9 conformance.** Four layers: data (`AddInspirationPerLoopSpec.cs`) · editor (`CardEditorWindow` add-menu + generic field + label; `DeckCardCreationService` branch) · JSON/LLM (`CardEditorWindow.JsonImport` + `CardImportDtos`; `CardLLMPromptBuilder` + `CardLLMResponseHandler`) · runtime (track-binding in `EvalPerLoopInsp`; `CardBase` no-op branch). Per-track badge shows `complexity + card bonus`.

**Import hardening.** `CardEditorWindow.JsonImport.ApplyCompositionJson` now warns when a non-empty `trackAction.styleBundle` path resolves to null (previously silent), which had masked a "card played, no track created" bug during validation (null bundle → augment-only, D4=A skip).

**Content.** Two authored cards — **In the Pocket** (Composition Track / Rhythm, C2, cost 2, bundle `Rhythm - C2 - Moderate FourFour`) and **Vamp** (Composition Track / Backing, Sibi, cost 2, bundle `Backing Card Config - Core Minor`), each one `AddInspirationPerLoop` amount 1, `inspirationGenerated` 0. **D-INSP-6=A' (corrected):** entries live in the owning musician's catalog (`C2_CardCatalogData` / `Sibi_CardCatalogData`) with `RewardPool`+`UnlockedByDefault`; the reward pool (`BuildRewardCardPool`) sources `RewardPool ∩ UnlockedByDefault` per-musician (generic-catalog entries excluded), so the v1 generic-catalog placement was runtime-ineffective. Starter untouched.

**DEV-WINLOSE (companion).** Dev overlay (`DevModeController.DrawInfiniteTab`) gains WIN / LOSE buttons calling new `ALWTTT_DEV`-guarded wrappers on `GigManager` (`DevWinNormalFlow`→`WinGig`→RewardCanvas; `DevLoseNormalFlow`→`LoseGig`; plus immediate force-win/lose). Outcome-tracker bypass preserved (dev outcomes intentionally not counted). Shipped to unblock ST-9 reward-appearance testing. Home: `SSoT_Dev_Mode.md`.

**Decisions.** D-INSP-1=D · D-INSP-2=A · D-INSP-3=A · D-INSP-4 (no-touch) · D-INSP-5=A · D-INSP-6=A' · D-INSP-7=A.

**Verification.** ST-1..9 PASS (ST-1 regression: basal grant intact, badges correct; ST-3 replacement kills bonus; ST-4 self-creates after bundle assign; ST-7 LoopScore/TotalComplexity identical with/without the card, by construction; ST-9 both cards appear as rewards after A').

**Surfaced divergence.** Basal per-loop grant is 1 (`GigFlowSettings.asset`), diverging from the S5e row's "3/loop" — recorded as a CURRENT_STATE §4 open item, reconcile in S5i.

**Deferred to S5i.** Tuning of card cost/amount; cleanup of write-only dead-state `_buildingPartInspirationPerLoop`; the LoopScore complexity-term decision; basal-grant reconciliation.

**Docs touched.** `Design_Pending_Effects_v1 §11` · `SSoT_Card_Authoring_Contracts §5.6a/§9` · `SSoT_Card_System §6.2/§10.1` · `SSoT_Scoring_and_Meters §3.2` · `SSoT_Dev_Mode` (DEV-WINLOSE) · `CURRENT_STATE` (row + §4 riders + S5e-row amendment) · this changelog.

## 2026-07-15 — DEMO-FIXES-A (gig-open tutorial opt-in + demo-detail UI)

Inserted demo-cut-close batch before S5i. Code applied; ST-DF-1..6 + 8..13 PASS, ST-DF-7 deferred to Dev Mode / M1.5.

- **DEMO-TUT-TOGGLE** — gig-open modal (`TutorialOptInPrompt`) chooses tutorial on/off; single source of truth `PersistentGameplayData.TutorialEnabled` (one-shot read at gig open, per-gig re-ask, launch-scoped). `GigManager.Start` defers `StartGig` until answered; forced-hand fill moved `Awake → TutorialGuidedDriver.PrepareForGig` (timing-immune); reactive path neutralized by belt guards; driver resolved at runtime via `UIManager.GigCanvas` (D-DF-8=A, cross-scene-safe). Homes: `Design_Tutorial_System_v0_2` §9.3 + ledger.
- **R1** — beat-8 hold `available = HandHas` only (D-DF-4=A); `Design_Tutorial_System_v0_2` §9.2 closed.
- **CT1** — highlight pulse survives the modal close while a directive is armed (`TutorialController.PulseWhileDirective`); pulse only, overlay still closes.
- **DF-COST0** — hide cost badge at cost 0 (`CardBase.SetCard`, `inspirationCostBadgeRoot`, two-prefab; D-DF-5=A); mirror of S5e-ext gen-badge. Homes: `SSoT_Card_System` §10.4 + `CURRENT_STATE` §4.
- **DF-ECONTIP** — ECON-1 pip hover tooltip via existing `TooltipManager` (`EconPipTooltipTarget`, D-DF-6=A). Home: `SSoT_Gig_Combat_Core` §14.7.
- **DF-CATALOG** — Dev Mode catalogue tab sources the runtime band-catalog union (`PersistentGameplayData.BuildBandCardCatalog`, D-DF-7=A); `GameplayData.AllCardsList` demoted to fallback-only. Home: `SSoT_Dev_Mode` Catalogue tab.
- Decisions D-DF-1..8 all = A. Out of batch: `DF-INSPLOOP`, `DF-ARTIC`.

## 2026-07-13 — JUICE-PW CLOSED: card Vibe-impact sensory surface (Psychic Waves presentation)

Inserted demo-cut-close batch (`S5_DemoCutClose_Sub_Roadmap.md`). **MidiGenPlay untouched.**

**Semantic (sensory).** New bus event **`AudienceVibeImpactEvent`** (`Assets/Scripts/Sensory/Events/`), published **once per audience target** from the `ModifyVibeSpec` branch of `CardBase.ExecuteEffects`, carrying audience ref/index/id, performer, card, `BaseDelta` / `FinalDelta` (post-Flow) / `AppliedDelta`, and `FanoutIndex` / `TargetCount`. Blocked-by-Indifference is derived (`FinalDelta > 0 && AppliedDelta == 0`). **`CardPlayedEvent` was rejected as the carrier (D1=A):** it is published from `DeckManager.OnCardPlayed` *after* resolution, once per card, with no per-target delta — it cannot express "landed on two members, blocked on the third". A `FinisherPlayedEvent` was also rejected: "finisher" is a tutorial concept owned by `TutorialGuidedDriver.IsFinisher`, and a sensory event of that name would duplicate authority. **Timing is structural, not scheduled:** because the publish sits inside effect resolution and `OnCardPlayed` runs at the tail of `CardUseRoutine`, the impact FX necessarily precedes the beat-8 `TutorialLoopHoldGate.Release()` (which keys on `CardPlayedEvent`). Primary home: **`Design_Sensory_Contract_v0_1.md` §3 (event row + note) + §4 (audit rows)**.

**Semantic (audio).** New key **`SensorySfxType.CardVibeImpact`** — **one sting per card play, not one per AoE target**: `SensorySfxPresentation.ForCardVibeImpact` returns a key only for `FanoutIndex == 0` (D3=A — the *visual* fan-out is what staggers; the audio does not). Immediate, never jittered (invariant 10 unchanged). Fires even when the first target blocked (the card resolved; the grey floater needs its audio floor). **D-PW-AUDIO:** the impact sting *replaces* the drop-time sting — Psychic Waves is authored `AudioType = None`, because the card-direct and bus paths are not mutually exclusive in code. Primary home: **`SSoT_Audio.md` §3 + new invariant 18**; authoring rule: **`SSoT_Card_Authoring_Contracts.md` §5.15 (new)**.

**Presentation (FT + animation).** `SensoryFtPresentation.TryBuildVibeImpactFt` → **`-N` cyan** when it lands, **`INDIFFERENT` grey** when blocked (same word/colour as the song-end blocked surface). The **short** `-N` is deliberate: song-end keeps `-N Vibe`, so a late finisher and the song-end wave stay readable when they collide (ST-PW-7). The batch opened assuming a `"+5"` floater; that was corrected in-batch to the **S5e damage-number convention** (positive Vibe depletes the resistance pool). `SensoryFxAdapter` staggers the per-member floaters (`FanoutIndex × VibeImpactStaggerStep`) and fires `CharacterAnimator.PlayImpactKick` + a particle burst on each **landed** member and on the performer (`FanoutIndex == 0`); blocked members get no kick. **D2=B:** `PlayImpactKick` is a **procedural** one-shot (a `LateUpdate` overlay with snapshot/restore over the beat pose, so it cannot accumulate when the beat loop skips a frame or the S5b idle gate is off) — no Animator-state / clip system was introduced for one card. `CharacterSfxProfileSO` was **not** touched (it stays reaction-only, phase 1).

**Code:** `AudienceVibeImpactEvent.cs` (new), `CardBase.cs`, `SensoryFtPresentation.cs`, `SensorySfxType.cs`, `SensorySfxPresentation.cs`, `SensoryFxAdapter.cs`, `SensoryAudioAdapter.cs`, `CharacterAnimator.cs`. Assets: Psychic Waves `AudioType = None`; `SoundBankSO` gains a `CardVibeImpact` entry.

**Docs (JUICE-PW-DOC, applied 2026-07-13):** `Design_Sensory_Contract_v0_1.md` (§3 event row + note + consumers; §4 audit rows), `SSoT_Audio.md` (§3 two-paths + key list + new sting paragraph; §7 **new invariant 18**; §8 smokes; §9 forward refs; header), `SSoT_Card_Authoring_Contracts.md` (**§5.15 new**), `Design_Starter_Deck_v1.md` (§5.17), `S5_DemoCutClose_Sub_Roadmap.md` (JUICE-PW → CLOSED), `CURRENT_STATE.md` (§1/§2/§3/§4/§5), `coverage-matrix.md` (audio SFX row). **`SSoT_INDEX.md`: no change — verified** (no new governed doc, no authority reordering). **`SSoT_Card_System.md`: no change — verified** (card *semantics* are unchanged; the publish is presentation plumbing on an existing effect path). Also verified unchanged: `SSoT_Audience_and_Reactions.md`, `SSoT_Runtime_CompositionSession_Integration.md`. **`ssot_manifest.yaml`: not in the PK** — a `hard_invariant` ("a card sounds on exactly one path") was **proposed as a paste-ready fragment (OPT-5), not applied.** **Same session:** the stacked **S5h doc pass** was applied (entry below at 2026-07-07 — its blocker, this file's PK absence, had cleared) and the **DEMO-FIXES backlog registry was expanded** (planning-only; CT1 + DF-COST0/DF-ECONTIP/DF-CATALOG/DF-INSPLOOP/DF-ARTIC, user 2026-07-13 — sub-roadmap).

**Stale-statement sweep (JUICE-PW-DOC).** (1) **`Design_Sensory_Contract_v0_1.md` §4 asserted FT = "yes" for `Vibe change (audience)` / `ApplyIncomingVibe`.** False for the **card** caller: before this batch a card's Vibe effect produced *no* floating text at all (only the Vibe-bar animation). The "yes" was inherited from the Earworm-tick and song-end callers, which have their own rows. Row split and corrected. (2) **`SSoT_Audio.md` §3's `SensorySfxType` member list was missing `RewardOpened`** (shipped with S5h, 2026-07-07) and the `SensoryAudioAdapter` subscription list was missing `RewardChoiceOpenedEvent` — S5h doc-pass debt, backfilled. (3) **`Design_Sensory_Contract_v0_1.md` §3's event table was missing three shipped events** — `MusicianStressHitEvent` + `AudienceBlockedEvent` (TUT-REBUILD) and `RewardChoiceOpenedEvent` (S5h) — **backfilled (OPT-1=A, applied 2026-07-13)**. (4) **§4 carried the superseded S2 "starting skeleton" audit table below the S3a as-built one** — **retired with a SUPERSEDED marker (OPT-2=B, applied 2026-07-13)**. (5) `SSoT_Audio.md` §3's old note "a future `CardPlayedEvent` bus consumer … must not fire on both paths" is superseded: the effect-time half landed, and the no-double-fire rule is now enforced by *authoring* (`AudioType = None`), recorded as invariant 18. **Root-cause note:** items (2) and (3)'s S5h portion were not orphan drift — they were the un-applied S5h doc pass, cleared this session. **OPT-3** (the sensory carril's missing SSoT home) is **recorded as open decision D-SENSORY-HOME** in `CURRENT_STATE.md` §4, not executed. **OPT-4** (tutorial-doc rider) declined — cosmetic; the tutorial doc was untouched this pass.

**Smoke:** ST-PW-1..10 **all PASS** (2026-07-13). No deferrals — ST-PW-5 (Indifference → `INDIFFERENT`, no kick) ran without Dev Mode. ST-PW-10 is a new regression guard on the procedural kick (no scale drift on a `scaleOnBeat` + `skipEveryNBeats` character after repeated kicks).

**Open:** the `CardVibeImpact` clip is a **placeholder** (`Telephone`) → **D1**; it is the sting on the demo's beat-8 finisher, so it is the highest-value clip in that backlog. Finisher **economy** (cost 3 / magnitude 5) is untouched → **S5i**.

**Doc-diff packages retired at close:** `JUICE-PW_Doc_Diffs_2026-07-13.md` + `S5h_Doc_Diffs_2026-07-07.md`.

## 2026-07-13 — CARD-UX-1 CLOSED: unplayable-card overlay + single playability source; final-loop composition lock; spawn-hook highlights

Inserted demo-cut-close batch during S5h (`S5_DemoCutClose_Sub_Roadmap.md`). **MidiGenPlay untouched.**

**Semantic (cards).** `GigManager.EvaluateCardPlayability(CardDefinition) → UnplayableReason` {`TutorialGate`, `ActionTiming`, `FinalLoopLock`, `Inspiration`, `Budget`, `None`} is now the **single playability computation for display**. It aggregates the gates the play paths already consult and never consumes (`CanConsumePlay` / `CanAffordInspiration`, never `TryConsume`), so per-frame polling is side-effect free; `HandController` polls it and `CardBase` renders a red overlay through the existing `passiveImage` / `SetInactiveMaterialState` mechanism (**no new serialized field** — the two-prefab wiring vector stays closed, D4=A). Enum order is the precedence, deliberately: a tutorial directive outranks a domain rule. Invariant: **no consumer computes playability locally**. Primary home: **`SSoT_Card_System.md` §10.5 (new)**.

**Semantic (composition runtime).** New **final-loop composition lock** (D2=A). Code truth that had never been written down: since D-D=β retired the NextPart gesture, every composition dropped during a running loop normalizes to `CurrentPart`, applies to the *currently looping* part, and becomes audible on that part's **next** loop (the Pending-Effects model) — so on the **final** loop it never renders and the play is pure waste. `CompositionSession.IsFinalLoopRunning` + a deny in `TryPlayCompositionCard` **before any spend** (no inspiration, no ECON-1 budget), with a presentation-avoidance mirror in `GigManager.TryPlayCompositionCard`. **Exempt while a tutorial loop-hold is armed** (a held loop replays, so the change *would* render); `TutorialModalGate` is **not** exempt — modals suspend audience turns and dragging, they do not replay the loop. Primary home: **`SSoT_Runtime_CompositionSession_Integration.md` §5.4 (new) + §8 invariant 11**.

**Semantic (tutorial).** New directive gate `TutorialInputGate.SingleCardOnly` (D6=A), armed at beat 8 alongside the loop hold: the finisher becomes the only playable card. This — not the lock — is what gates *compositions* in the tutorial's final loop: with parts-per-song = 1 the demo's only final loop **is** the held loop, so the FinalLoopLock is structurally unreachable there (ST-CU-7 failed on first run; the **spec** was corrected, not the code). Hand-guarded (`deck.HandHas`) to avoid a zero-playable-card hold. Blocks card drag only, not End Turn.

**Structural (tutorial highlights).** Spawn-hook registration (D1=C): `TutorialHighlightSpawnHook` + `TutorialHighlightTarget.InitRuntime` attach highlight targets to runtime-instantiated characters, status icons, and hand cards at `GigManager.BuildBand`/`BuildAudience`, `CharacterCanvas.TryCreateIcon`, and the `DeckManager.BuildAndGetCard` tails — closing the **world-character + hand-card highlights deferred from TUT-R3/T3b**. Prefab variants were rejected (cannot cover per-status icons or a single card prefab keyed by `CardDefinition.Id`). Duplicate keys (4 musicians registering `musician_stress_bar`) are disambiguated by re-registering the **affected** character on `MusicianStressHitEvent` / `AudienceBlockedEvent` (D3=B). The T3b world→screen edits (`Spotlight` struct, `ApplySpotlight`, `ResolveHighlight`, world fields on `TutorialHighlightTarget`) are now **applied in build**.

**Scoping (ECON-1).** The overlay's budget input covers **statically-resolvable payers only** (`FixedPerformerType != None`); `AnyMusician` cards are excluded pending **D-ECON-GENERIC** (D5) — a false red on a card that *is* playable against another musician is worse than a false green on an advisory overlay, and `TryConsumePlay` remains the enforcement. ECON-1's rule is unchanged; only the *UI surface* of it is scoped. Riders: `SSoT_Gig_Combat_Core.md` §14.5 + §14.7.

**Code:** `TutorialHighlightSpawnHook.cs` (new), `TutorialHighlightTarget.cs`, `TutorialOverlayView.cs`, `TutorialController.cs`, `TutorialInputGate.cs`, `TutorialGuidedDriver.cs`, `CharacterCanvas.cs`, `GigManager.cs`, `DeckManager.cs`, `CompositionSession.cs`, `CardBase.cs`, `HandController.cs` + the card gameplay prefab (`passiveImage` red restyle).

**Docs (CARD-UX-1-DOC, applied 2026-07-13):** `SSoT_Card_System.md` (§10 intro pointer, **§10.5 new — primary home**, §12 owns-list), `SSoT_Runtime_CompositionSession_Integration.md` (**§5.4 new + §8 inv. 11 — primary home**), `SSoT_Gig_Combat_Core.md` (§14.5 + §14.7 riders), `Design_Action_Economy_v1.md` (§7 — D-ECON-GENERIC entry created; the doc had none, and it is now the cross-ref anchor), `Design_Tutorial_System_v0_2.md` (§4.2 gate (d), §5.3 rewritten, §6B.3, §8.2, §9.1/§9.2, §10 ledger), `Design_Demo_Cut_v1.md` (§1.1 consequence note), `S5_DemoCutClose_Sub_Roadmap.md` (CARD-UX-1 → CLOSED; DEMO-TUT-TOGGLE + R1 registered under DEMO-FIXES), `CURRENT_STATE.md` (§2/§3/§4), `coverage-matrix.md` (rows 9 / 32 / 33). **`SSoT_INDEX.md`: no change — verified.** No new governed doc, no authority reordering: §10.5 and §5.4 land inside existing authorities. **`ssot_manifest.yaml`: deferred pending decision (D10)** — two candidate `hard_invariants` proposed (playability computed in exactly one place; composition denied on a part's final loop); the invariants are already normative in the SSoTs, so the manifest edit is optional hardening.

**Stale-statement sweep (CARD-UX-1-DOC).** (1) **No doc asserted "compositions can be played at any time during a loop"** — the closest statements (`SSoT_Gig_Combat_Core.md` §14.2 / `Design_Action_Economy_v1.md` §4: a second composition "enters as a mid-song add and is audible from the loop after its drop (≥2)") are *consistent* with the routing fact now written into §5.4; the lock is that rule's boundary case. No correction needed. (2) The highlight-registration statements in `Design_Tutorial_System_v0_2.md` §5.3 ("registry + serialized fallback"; "world→screen … pending in TUT-R3 Tranche 3") and §8.2/§9.2 were stale and are corrected by this pass. (3) `Design_Pending_Effects_v1.md` §"Balance note" already anticipated the hazard ("a … double pending Earworm played in the final loop is degenerate. Cost / timing constraints are mandatory") — the lock is one of those timing constraints; §5.4 cross-refs it. (4) `TUT-REBUILD_Sub_Roadmap.md` (lines 3 / T3b) still points the world-character + hand-card highlights at CARD-UX-1 — literally true (that is where they were delivered), so it was left untouched; a "✅ delivered 2026-07-13" annotation is proposed but not applied.

**Smoke:** ST-R3b-2, ST-R3b-5, ST-CU-1..13 **all PASS** (2026-07-13; ST-CU-7 after the F1–F3 spec correction).

**Open:** **R1** — the beat-8 hold arms on `HandHas || PilesHave` and held loops grant no draw, so a failed beat-7 scripted draw can hold the loop with the finisher unreachable (pre-existing since TUT-R2; triaged to DEMO-FIXES). **DEMO-TUT-TOGGLE** — a gig-start "enable tutorial?" popup, also the clean way to test the final-loop lock. **D-ECON-GENERIC** — unchanged, now also gating the `AnyMusician` half of the overlay's budget input.

**Doc-diff package retired at close:** `CARD-UX-1_Doc_Diffs_2026-07-13.md`.

---

## 2026-07-12 — BASS-1 + BASS-CARD-1 — multi-role tracks per musician; Bassline card authoring

Inserted cross-cutting fix during S5h. **MidiGenPlay untouched.**

**Semantic (runtime).** A part's tracks are keyed **`(musicianId, role)`**, not `musicianId`. One musician may hold several role-tracks simultaneously (Backing + Melody + Bassline). Track card semantics: same role ⇒ replace that role's track; different role ⇒ add alongside. The old musician-only lookup *retargeted* the musician's single track. Decisions: **D-ALWTTT-FIX = A'** (the `(musicianId, role)` key), **D1 = A** (one UI row per (musician, role)), **D2 = A** (`InstrumentEffect` applies to all family-matching tracks of the target), **D3 = A** (stem cache + part-cache pin disabled for parts holding a multi-track musician; session pins carry voice consistency), **D4 = A** (a Track card with no `styleBundle` never creates a track — it augments the matching-role track if present, else applies only its part effect).

**Content bug fixed, not just the bass blocker.** Sibi's starter Backing card (Wormus) followed by her Melody card (Singing Field) — both `FixedPerformerType: Sibi`, and fixed-performer composition cards ignore hover and always resolve onto their own musician — converted her Backing track into a Melody track, removing the song's harmony and breaking the shared-progression mechanic the starter deck is designed around. Live in the shipped build; verified fixed (ST-BASS-9).

**Semantic (authoring).** `composition.trackAction.styleBundleCreate` (+ `StyleBundleCreateJson` / `BundleFieldJson` DTOs) mints a **role-typed** style bundle at Save and applies type-coerced field writes to it. Bundle type derives from `role` via the wizard's existing `ResolveBundleTypeForRole`. Mutually exclusive with `styleBundle`; requires `role`; Composition cards only; unknown field names fail loudly listing the bundle's valid fields; **banned from LLM output** (its `fields` can carry asset paths — the exact channel the §3.3 guard closes). This closes the gap that made Bassline cards unauthorable from JSON: a `BasslineCardConfigSO` carries articulation (`chordExpression` / `arpeggioRate`), not a palette, so there was nothing to point at. `"Bassline"` added to the LLM role-hint list (the *vocabulary* already accepted it — `Enum.GetNames(typeof(TrackRole))`). The GUI wizard's Bassline role preset already existed (CE-E1) but was undocumented; now documented.

**Boundary (reference).** Recorded a known MidiGenPlay constraint: `PartRender.stemsByMusician` / `melInstByMusician` and the `instrumentOverrides` parameter are musician-keyed and cannot represent a musician holding two role-tracks. ALWTTT degrades safely (cache off for affected parts) rather than patching the package; the re-key request to MidiGenPlay is written down in `SSoT_ALWTTT_MidiGenPlay_Boundary.md` §4.3.

**Code:** `SongCompositionUI.cs`, `SongPartElementUI.cs`, `SongConfigBuilder.cs`, `CompositionSession.cs`, `MidiMusicManager.cs`, `CardImportDtos.cs`, `CardLLMResponseHandler.cs` (+5 EditMode tests), `CardEditorWindow.JsonImport.cs`, `CardEditorWindow.LLM.cs`.

**Docs (BASS-DOC-1, applied 2026-07-12):** `SSoT_Runtime_CompositionSession_Integration.md` (§8 inv. 9 carve-out + new inv. 10 + new §11 — **primary home**), `SSoT_Card_Authoring_Contracts.md` (§5.12 amended, new §5.13 + §5.14), `SSoT_Editor_Authoring_Tools.md` (§4.3 + §4.10 + §12.2), `SSoT_ALWTTT_MidiGenPlay_Boundary.md` (§4.3), `Design_Starter_Deck_v1.md` (§5.13 note + new §5.19), `planning/active/Roadmap_ALWTTT.md` (M4.6-prep closure block), `CURRENT_STATE.md`, `ssot_manifest.yaml` (2 new hard_invariants + signal F7), `coverage-matrix.md`.

**Stale-statement sweep (BASS-DOC-1).** Three statements outside the diff package asserted the superseded model and were corrected. (1) `Roadmap_ALWTTT.md` recorded ST-SD-7's failure on **2026-05-06** as *"the runtime model enforces 'one musician = one track active at a time' … Model invariant, not cleanup defect"* and deferred the test — the same bug BASS-1 fixed, diagnosed as design and left in the shipped build for two months. **ST-SD-7 is closed by ST-BASS-9.** (2) `SSoT_Editor_Authoring_Tools.md` §12.2 described `TrackActionDescriptor`'s style bundle as *"optional"* — true of the serialized field, false of the semantics under D4=A. (3) Manifest signal **F7** instructed auditors to read the presence of Integration "invariant 10" as evidence that the never-applied ALWTTT-PCE-PROP doc block was pasted; that slot is now BASS-1's, so F7 gains an explicit numbering-collision note (and PCE-PROP, RESOLVED 2026-07-06, is flagged as independently closable).

**Doc-diff packages retired at close:** `BASS_Doc_Diffs_2026-07-12.md`, `BASS-DOC-1_Extras_D10-D12_PROPOSED.md`.

**D-DOC-1 (closed at doc time):** `SSoT_Runtime_Song_Model_and_Config.md` is **not** edited. It self-declares as the authority for the *package-owned* song model, disclaims session-bridge and `MidiMusicManager` cache semantics in its §6, and is absent from `ssot_manifest.yaml` — it is cross-project reference owned by MidiGenPlay. All ALWTTT-side truth (TrackEntry identity, channel stamping, cache/pin degradation) lives in the Integration SSoT.

**Smoke:** ST-BASS-1..9 **all PASS** (2026-07-12), including ST-BASS-6 (single-track parts byte-identical; stem cache still hits on unchanged re-render) and ST-BASS-9 (Sibi Wormus + Singing Field coexist).

**Open:** Sibi's two Bassline cards (Worm Walk / Worm Pulse) carry the `StarterDeck` flag as a test convenience — starter status unresolved (`Design_Starter_Deck_v1.md` §5.19).

---

## 2026-07-09 — TUT-R3: tutorial doc pass + superseded retirement + copy pass (TUT-REBUILD close-out)

`Design_Tutorial_System` v0_1 → **v0_2** (guided curriculum = gig-1 primary; reactive demoted to fallback + post-song-1; F1/F2, pacing D-TUT-R2b-1=B, registry highlights, Main-Menu revisit host, DoD, ledger). **9 superseded reactive ids retired** (constants + controller call sites + emptied `SupersededIds` + `SeedDemoCut*` reduced to the 2 retained + 18 `.asset` deletions + parity `ReservedUnauthored`); **2 retained reactives de-dashed** (`tut_first_sfx_stage`, `tut_first_sound_card`), ES/EN parity of the 20 dialogs. **Keep Cool → C2-owned** (`FixedMusicianType`), not moved to the generic catalog — the generic-catalog move is deferred pending **D-ECON-GENERIC** (who spends the ECON-1 per-musician action budget for an `AnyMusician` card; home `Design_Action_Economy_v1` / `SSoT_Gig_Combat_Core §14`). New **`TUT-REBUILD_Sub_Roadmap.md`** created as the arc home; **CARD-UX-1 / JUICE-PW / DEMO-FIXES** registered under `S5_DemoCutClose_Sub_Roadmap`. Riders: Starter_Deck v1.3 (15→17, **6 Action / 11 Composition**; performer split corrected to 5 C2 + 6 Sibi), Demo_Cut §1.1 (initial inspiration 3→1, draw 1/0, gens→0; **loopsPerPart stays 4**). Decisions: O1=A, O2=A, D-DEMO-1=4, VERIFY-DOC-STARTER-1=6/11, D-ECON-GENERIC=C. Authored `tut_first_reward_choice` (ES+EN) into the retained-reactive seeder, closing a pre-existing S5h parity gap (the controller enqueue in `OnRewardOpened` was already wired); parity guard gains the `ReservedUnauthored` exemption for the two reserved ids → parity green. World→screen mask + per-beat highlight registration coded; static UI/hand/audience_area wired; world-character highlights + the 2 hand-card highlights deferred to CARD-UX-1. Remaining runtime: apply the retirement + world→screen in-build + ST11/ST12 + smokes. `TUT-R3_Doc_Diffs_2026-07-09.md` retired from the PK at close.

## 2026-07-09 — TUT-REBUILD infra: guided gig-1 tutorial (TUT-R2/R2b/R2c)

Guided gig-1 curriculum implemented as the primary tutorial path, layered over the retained S4 reactive system (D3=B; D-TUT-3 not retired). Infra: scripted draw queue over the M4.5 seam (forced initial hand + scripted finisher draw), directive non-modal input gates (beats 3/5, allow-list incl. a beat-3 "basic compositions" restriction), holdLoop (beat 8, no inspiration re-grant), gig-1 sequence driver with mandatory degrade paths (D2), D8 copy tokens. Two new semantic bus events: `MusicianStressHitEvent` (breakdown beat) and `AudienceBlockedEvent` — the latter because Blocked is a sprite-tint bool, not an SO status (F2), so `StatusAppliedEvent` never fired for it. Driver v2 fixed a publish-before-grant ordering bug (`OnCompositionLoopFinished` publishes `LoopResolvedEvent` before the per-loop inspiration grant, so the beat-8 affordability check under-read by one; FIX-1) + a beat-7 swallow (FIX-2). Pacing model **D-TUT-R2b-1=B**: audio keeps running under a modal (S4 no-freeze retained) but gameplay progression holds — the loop repeats at any boundary while a dialog is up, and audience actions + per-member Vibe payout wait between steps (reverses the v0_1 "progression continues under modal"). Highlight model changed to scene self-registration (`TutorialHighlightTarget` → `TutorialHighlightRegistry`) with serialized bindings as fallback; optional `UIPulseAnimator` "pop". Two starter cards added (Psychic Waves, Keep Cool; 15→17). Config riders: inspiration 1/1, draw 1/0, starter gens→0 (D-TUT-R2-1=B). Copy: no em dashes. Deviations F1/F2 and decisions D-TUT-R1-1..4, D-TUT-R2-1=B, D-TUT-R2b-1=B recorded. Superseded-id retirement + ES/EN parity + Main-Menu revisit host + doc pass in TUT-R3.

## 2026-07-07 — S5h CLOSED: end-of-gig reward screen + venue-SFX unlock (#6b-lite)

**Type:** semantic + operational + lifecycle. Batch S5h (pulled-forward presentation half of old S5d, per D-REPLAN-3). Code applied and validated; `ST-S5h-1..10` PASS. This entry is the documentation close.

- **Reward routing (D1=A, operational).** `GigManager.WinGig` final-encounter branch de-bypassed: Win → `RewardCanvas` → `WinPanel` (Retry/Exit moved into `OnRewardFinished`). De-bypasses the A6 `IsFinalEncounter → WinPanel`-only hack; the flag stays forced (single-encounter demo). `Design_Demo_Cut_v1.md` A6 row updated.
- **Reward sourcing (D2=B, semantic).** Card rewards now source from `RewardPool ∩ UnlockedByDefault` catalog flags via `PersistentGameplayData.BuildRewardCardPool`, excluding cards already in the run deck (D9). The `RewardContainerData` card-list path is retired (asset → presentation-only). `Design_Starter_Deck_v1.md` §Reward pool corrected (the "does not yet consume the RewardPool flag" sentence was made false).
- **Grant correctness (D4).** New `PersistentGameplayData.GrantRewardCard` resolves the owning musician from the band by fixed performer type and routes through `GrantCardToMusician` (fallback plain add). Fixes `ChoiceCard.OnChoice` which unconditionally added to `CurrentActionCards`, mis-filing composition rewards.
- **#6b-lite venue-SFX unlock (user scope amendment 2026-07-07, semantic).** Amends D-REPLAN-5. Venue SFX unlocked as gig rewards, sequential lights→smoke→fire (D6=A); state on `PersistentGameplayData.sfxStageUnlocked[3]`, run-scoped — reset in `ApplyRunConfig`, survives Retry, resets on fresh launch (D7=A). A **locked** threshold is inert at its SongHype crossing — no VFX, no banked Vibe, no `SfxStageCrossedEvent` (D8=A); consequently gig 1 of a fresh run has no SFX Vibe layer (`SSoT_Scoring_and_Meters.md` §6.2 updated; **S5i balance note**). SongHype bar activation gains a second source: `AnySfxUnlocked` OR the S5f `ShowSongHypeBar` toggle (S5f untouched). Full SFX-as-equipment stays Phase C.
- **Sensory + tutorial (reference).** New `RewardChoiceOpenedEvent` (published on reward-screen open, both branches, only when ≥1 box built), `SensorySfxType.RewardOpened` (mapped by `SensorySfxPresentation.ForRewardOpened()`), and `tut_first_reward_choice` (ES/EN, priority ~75). `Design_Sensory_Contract_v0_1.md` §4 updated; `Design_Tutorial_System_v0_1.md` §6 row is provisional (the tutorial rebuild re-baselines the inventory).
- **Files:** 1 new (`RewardChoiceOpenedEvent.cs`), 12 modified (`PersistentGameplayData`, `RewardType`, `RewardDatabase`, `ChoiceCard`, `RewardCanvas`, `GigManager`, `SensorySfxType`, `SensorySfxPresentation`, `SensoryAudioAdapter`, `TutorialDialogSO`, `TutorialController`, `TutorialDialogCatalogSO`). Asset/prefab: RewardCanvas prefab (presentation refs), new `SFX Reward Data.asset`, SoundBank `RewardOpened` slot, tutorial catalog re-seed.
- **Not changed:** `SSoT_Gig_Encounter.md` resolution envelope + `SSoT_Scoring_and_Meters.md` payout-timing semantics (§8) untouched — reward is a post-resolution handoff, not a meter change. SSoT_INDEX unchanged (Tutorial doc row already present; presentation debt rides CURRENT_STATE per S5b).

> **Apply note (2026-07-13, S5h-DOC).** This entry was authored 2026-07-07 in `S5h_Doc_Diffs_2026-07-07.md` and applied 2026-07-13 in the JUICE-PW-DOC session — the doc pass had been blocked on the ALWTTT `CURRENT_STATE.md` being absent from the PK, since resolved. Applied 7 of 8 diffs; **DIFF-S5h-6 was skipped per its own provisional clause** (TUT-REBUILD, closed 2026-07-10, re-baselined the dialogue inventory into `Design_Tutorial_System_v0_2.md`, and `tut_first_reward_choice` was authored in TUT-R3). References above to `Design_Tutorial_System_v0_1.md` and to a pending "tutorial rebuild" are historical. The intervening TUT-REBUILD / BASS-1 / CARD-UX-1 / JUICE-PW entries describe themselves as running "during S5h" — read that as during S5h's **doc-open window**; S5h's code closed before them. Package retired at apply.

## 2026-07-07 — ECON-1 CLOSED: per-turn play economy (1 Action + 1 Composition per musician per period)

**Type:** semantic + reference + lifecycle. Batch inserted between S5g and S5h by design decision 2026-07-06 with Matías, motivated by audience-test results. Code (T1–T6) applied and validated; `ST-ECON-1..7` PASS. This entry is the documentation close.

- **Semantic.** New `SSoT_Gig_Combat_Core.md §14` (per-turn play economy) — primary home. Rule: each musician plays at most 1 Action + 1 Composition card per period (period = pre-song PlayerTurn window, or each performance loop); pools independent (D-ECON-4=A, strict Y=1). State on `BandCharacterStats` (`Max/Remaining ×2`, `TryConsumePlay`, `OnTurnPlayBudgetChanged`; D-ECON-2=A); central gate `GigManager.CanConsumePlay/TryConsumePlay`; maxima seeded from `GigFlowSettingsSO` defaults (both 1; D-ECON-5=A). Attribution for `AnyMusician` cards: fixed → hover → SelectedMusician (D-ECON-3=A). §9 gains a one-line pointer to §14.
- **Reference.** New design-rationale doc `planning/active/Design_Action_Economy_v1.md` (subordinate to §14; SSoT wins on divergence). Registered in `SSoT_INDEX.md`, `ssot_manifest.yaml`, `coverage-matrix.md`.
- **Semantic (starter).** `Design_Starter_Deck_v1.md` v1.2: all starter Inspiration costs set to 0 per **D-ECON-6=DEFER** — Warm Up, Mind Tap, Push It, Half Time, Key Lift cost 1→0 (gen unchanged). The "finisher" layer (cost > 0 cards) is designed but its card assignments are deferred to a future batch; finisher costs to be tuned in S5i.
- **Code-truth correction.** The plan's original song-start reset anchor (`GigPhase.SongPerformance` case) was corrected during implementation to `OnPlayPressed()` — the `SongPerformance` phase case is bypassed while `_session != null` (ExecuteGigPhase TEMP guard). Recorded in §14.3. `MusicianBase` unchanged; pips live on `BandCharacterCanvas` (prefabs under `Prefabs/UI/Canvases/` and `Prefabs/Characters/Musicians/`).
- **Decisions.** D-ECON-1=A (batch slot S5g→ECON-1→S5h), D-ECON-2=A, D-ECON-3=A, D-ECON-4=A, D-ECON-5=A, **D-ECON-6=DEFER** (all starter costs → 0; finisher designation deferred).
- **Smokes.** `ST-ECON-1..7` PASS (pips lit/dim/reset across a loop boundary; budget denies a second play in a period; Inspiration gate orthogonal; Dev-spawned cards still budgeted — T0b audit). Documentation-only close — no gameplay change in this pass.

---

## 2026-07-06 — S5g CLOSED (music variety) + ECON-1 opened

**Type:** lifecycle + semantic. Closes S5g (single close, D-S5gb-3=B); opens ECON-1 (per-turn play economy) as a batch inserted before S5h.

- **S5g locks.** D-AUTH-1=A (melody procedural: 5 `PhraseArchetypeSO` parametric + `PhrasePalette_SingingField` via `MelodyCardConfigSO.phrasePaletteOverride`), D-AUTH-2=B (4 drum palettes).
- **Authoring.** 20 new `DrumPatternData` (5 per palette; DSL zero-warnings) → FourOnTheFloor / WaltzLilt / OddMeterAngular / CompoundSwing at 6 entries each, under `ScriptableObjects/Patterns/Drums/<Palette>/`. Melody: 5 archetypes + palette in `.../Melody Tracks/MelodyCardConfigs/SingingField/`; the Singing Field card carrier is `Melody Configs/Melody Singing Field - Hook.asset` (MelodyCardConfigSO).
- **Card → palette bindings.** Authoritative table now in `SSoT_Card_System.md §5.2.1` (game-side; MidiGenPlay mirrors). Default Mode → FourOnTheFloor (asset fix from SyncopatedPocket), Waltz Protocol → WaltzLilt, Pentameter/Compound Cycle (reward pool) → OddMeterAngular/CompoundSwing, Wormus Minor/Major → Core Minor (6)/Core Major (8), Singing Field → PhrasePalette_SingingField (5). SyncopatedPocket unbound. D-TEMPO=null (Push It / Half Time carry no palette; PCE §6 Option A).
- **PCE-PROP resolved.** The `[GAP — UNVERIFIED] ALWTTT-PCE-PROP` stub in `CURRENT_STATE.md §1` is resolved (bindings final, Default Mode asset fixed, ST-1..5 subsumed by ST-S5g-1..5). **Reconciliation applied:** PCE-PROP's D3=A ("deterministic per build, package-threaded seed") is superseded in spirit by the seed-variety policy (Integration SSoT §10, MGP-ALWTTT-SEED-1) — the seed is for cross-song variety with intra-song stability, not per-build reproducibility.
- **Reference-only drift fix.** Drum-pattern asset path corrected in `Palette_Card_Identity_Design.md §9` (`Patterns/Drums/` per-palette sub-folders created in S5g).
- **Smokes.** `ST-S5g-1..5` **PASS** (cross-song variety audible in progression, 4/4 and 3/4 drums, hooks; intra-song B1 regression stable). Monotony #8 killed.
- **ECON-1 opened** (inserted before S5h): per-musician play economy (1 Action + 1 Composition per period; Inspiration intact as a "finisher" layer). Design 2026-07-06 with Matías, motivated by audience-test results. Closed 2026-07-07 — see entry above.

---

## 2026-07-05 — S5g (seed-wiring sub-batch): per-song render seed + MGP-ALWTTT-SEED-1 adopted

**Type:** lifecycle. S5g remains **open** — this entry records a wiring sub-batch, not a closure. Authoring (drum patterns × TS, melody Singing Field) and closing smokes `ST-S5g-1..5` are still outstanding.

- **Authority (cross-project).** `MGP-ALWTTT-SEED-1` filed, delivered, and adopted 2026-07-05, same day: MidiGenPlay added `int? seedOverride` to `GenerateSong`/`GenerateSinglePart`. Seed **policy** is ALWTTT truth (`SSoT_Runtime_CompositionSession_Integration.md §10`); the selection mechanism stays MidiGenPlay's. Boundary entry: `SSoT_ALWTTT_MidiGenPlay_Boundary.md §8.1`.
- **Semantic.** `CompositionSession` now derives one render seed per song in `Begin()` (run entropy), passes it to every `RenderSinglePart` call for that song, and clears it in `End()`. This replaces the accidental stability of the package's constant `defaultSeed` with an explicit contract: intra-song stable, cross-song varied.
- **Operational.** Wiring implemented in `MidiMusicManager.RenderSinglePart` + `CompositionSession`. Dev override `CompositionSession.DevPinnedSongSeed` added, code/debugger-only for now (`SSoT_Dev_Mode.md §8.7`; tab-wiring tracked in the new idea backlog, §16 of the same doc).
- **Decisions locked at this batch's open.** `D-S5g-2=A`, `D-S5g-4=A`, `D-S5g-5=A`, `D-S5g-7=C`, `D-S5gb-1=A` (one line each below). `D-S5g-1`, `D-S5g-3`, `D-S5g-6`, `D-S5g-8`, `D-S5gb-2`, `D-S5gb-3` were also locked at this batch's open per the handoff note, but their one-line resolutions were not present in this session's working context — recorded here as a gap, not fabricated; pull them forward from the batch-open record at the next docs pass.
  - `D-S5g-2=A` — a future MidiGenPlay post-generation per-loop micro-variation feature was noted as a forward possibility, not actioned this batch.
  - `D-S5g-4=A` — the six PCE-PROP paste-ready doc blocks apply at S5g's close, together with the authoring pass (see Part B of this doc-update package, deferred).
  - `D-S5g-5=A` — `S5i` reframed from win-rate-only tuning to gameplay-design-analysis + structured playtest, with win-rate as one output signal among several (`S5_DemoCutClose_Sub_Roadmap.md`).
  - `D-S5g-7=C` — deterministic anti-repeat declined package-side (MidiGenPlay's own D4); ALWTTT accepts probabilistic non-repetition with ≥6-entry palettes for the demo.
  - `D-S5gb-1=A` — the `trackInputsHash` stem-cache key is unchanged by the seed; cross-song isolation continues to rely on the `Begin()`/`End()` clear (Integration SSoT invariant 9), now runtime-verified.
- **Smoke status.** `ST-S5gb-1..5` all PASS. Three are described in the source package — cross-song seed variety (`ST-S5gb-1`), intra-song stability under re-render (`ST-S5gb-2`), runtime-verified cross-song cache isolation (`ST-S5gb-3`); `ST-S5gb-4`/`ST-S5gb-5` are recorded PASS but their individual assertions are not in this session's context. Closing smokes `ST-S5g-1..5` (authoring-dependent) remain outstanding.
- **Docs touched.** `SSoT_Runtime_CompositionSession_Integration.md` (new §10 + §3.1/§9 cross-refs), `SSoT_ALWTTT_MidiGenPlay_Boundary.md` (new §8.1), `SSoT_Dev_Mode.md` (§6 entry-points bullet + new §8.7 + new §16 idea backlog), `CURRENT_STATE.md` (§2/§3 active-work line + §4 open item), `S5_DemoCutClose_Sub_Roadmap.md` (S5g status note + S5i reframe).
- **Not touched this entry.** The `[GAP — UNVERIFIED] ALWTTT-PCE-PROP` stub in `CURRENT_STATE.md §1` resolves at S5g's close, together with Part B of this doc-update package — left untouched here on purpose. **Reconciliation note for that closure:** PCE-PROP's own `D3=A` ("determinism = deterministic per build, package-threaded seed") predates and is superseded in spirit by this batch's seed-variety policy (§10 of the Integration SSoT); the close-out pass should note that supersession explicitly rather than let the two stand as unreconciled claims about what the seed is for.
- **Placement deviation.** The idea-backlog item originally specified for `M1_5_Dev_Mode_Sub_Roadmap.md` was placed in `SSoT_Dev_Mode.md §16` instead — that roadmap is archived per `SSoT_INDEX.md` (superseded by this SSoT), and adding fresh planning content to an archived doc would silently reopen a retired planning surface.

---

## 2026-07-04 — S5f CLOSED: first-gig-shape riders + formal close

- **Operational (closure).** S5f formally closed. **ST-S5f-1..9 (dialogue) all PASS** (resolves the pending confirmation noted in the dialogue entry below) and **ST-S5f-R1..R9 (riders) all PASS**. Active focus advanced to S5g; `CURRENT_STATE.md §2/§3` flipped S5f→S5g (S5g opens with the mandatory boundary-scoping step).
- **Semantic (first-gig shape, D-REPLAN-4 fold-ins).** Four riders landed (`GigManager.cs`, `GigPresentationSO.cs`, `AudienceCharacterCanvas.cs`, `AudienceCharacterBase.cs` + 1 asset):
  1. Blocked "oscurito" hover tooltip on audience sprites (`AudienceCharacterBase.OnPointerEnter/Exit` + `AudienceCharacterCanvas.ShowBlockedTooltip`/`HideBlockedTooltip`; ESP hardcoded per D-S5f-7=A; **no status icon — M1.2 E3 intact**).
  2. `#if ALWTTT_DEV` gate on `GigManager.DevAddSongHype`/`DevResetSongHype` (#15) — stripped from non-dev builds. The Dev-Mode Gig-Wide Stats SongHype **slider** (`DevSetSongHypeAbsolute`, guarded by `GigDevSettingsSO.debugSongHype`) is a separate path and was already gated.
  3. `GigPresentationSO.ShowSongHypeBar` toggle gating the single `SetSongHypeVisible(true)` call site in `GigManager.OnPlayPressed` (D-S5f-6=B; demo asset OFF for gig 1). SongHype accrual, stage SFX, and song-end Vibe conversion unaffected — only the bar + C1 "L + SFX = N" readout hide.
  4. Telegraph effectiveness labels ESP (D-S5f-8=A, `AudienceCharacterCanvas.LabelFor`): SuperEffective → "¡Súper!", NotVeryEffective → "Resiste", Immune → "Inmune", Normal → "Normal".
- **Reference / home correction (D1=A).** The D-S5f-8 telegraph-label ESP note was filed to its authoritative home **`Design_Vibe_Telegraph_v0_1.md §4`**, not `SSoT_Scoring_and_Meters §6` — the `VibeEffectiveness` enum + effectiveness mapping live in the telegraph design doc; §6 owns only the L+SFX conversion math.
- **Docs touched.** `SSoT_Gig_Combat_Core §12` (GigPresentationSO concerns cell — `showSongHypeBar` visibility), `SSoT_Dev_Mode` (#15 gate note + slider/Add-Reset distinction), `SSoT_Status_Effects §3.2` (Blocked-legend addendum), `Design_Vibe_Telegraph_v0_1.md §4` (ESP labels), `S5_DemoCutClose_Sub_Roadmap` (S5f status → CLOSED), `CURRENT_STATE` (§2/§3 active pointer + B3-slate E-lite/#15 RESOLVED).
- **Anchor-drift note.** The riders' paste-ready doc edits (`S5f_Riders_Doc_Edits_2026-07-04.md`) were reconciled against live docs at apply time: #15 had no standalone bullet (annotated inline within the design-gaps-(4) list), the §12 `GigPresentationSO` cell was shorter than the edit assumed (S5f addition appended to the actual cell text), the SSoT_Dev_Mode target documented the SongHype **slider** not the Add/Reset pair (note reworded), and the telegraph-label edit was retargeted per D1=A. **Pre-existing (separate follow-up, NOT folded into S5f):** the §12 `GigPresentationSO` cell still omits the S5a SFX→FlatVibe / SongHype-stage-threshold concerns documented in §5.2/§5.3.5.

---

## 2026-07-04 — S5f (dialogue sub-batch): Spanish onboarding + dual tutorial catalog

- **Semantic.** Tutorial copy for `tut_first_audience_action`,
  `tut_first_song_end`, `tut_first_loop_inspiration` rewritten in EN + ES to
  the S5e inverted semantics (depleting Stress/Vibe pools; fixed
  inspiration-per-loop). No pre-inversion "fill/climb the bar" language
  remains in any authored copy.
- **Structural (minor).** `TutorialDialogCatalogSO` seeder split per
  language (`SeedDemoCutDialogsEN` / `SeedDemoCutDialogsES`, parameterized
  seed dir); new ES catalog asset + 11 ES dialog assets under
  `Assets/Resources/Data/Tutorial/Dialogs/ES/`; editor-only parity check
  menu (`ALWTTT/Tutorial/Validate catalog language parity`); dialog pages
  capped at 2 per trigger (D-S5f-5=B), rhetorical-cut authoring + auto-fit
  fallback. Runtime surface unchanged; trigger ids unchanged (persisted
  `firedDialogs` compatible).
- **Decisions.** D-S5f-1 (tú, condescending/reverent voice), D-S5f-2=B
  (dual catalog), D-S5f-3=B (tokens + track/character dialogs → S5f-ext),
  D-S5f-4=B (guided tutorial → post-demo), D-S5f-5=B (2-page cap,
  rhetorical cut, auto-fit as fallback). Ledger + voice rule:
  `Design_Tutorial_System_v0_1.md §5A`.
- **Smoke status.** ST-S5f-1..9 confirmation pending as of this entry —
  this entry records the authored/structural change, not a batch-closure
  claim; `CURRENT_STATE.md §2` active-work line is intentionally left
  unchanged pending that confirmation. **(Resolved 2026-07-04: ST-S5f-1..9
  all PASS; S5f closed and `CURRENT_STATE §2` advanced to S5g — see the
  S5f-close entry above.)**

## 2026-07-02 — S5e core-semantics inversion + S5e-ext visibility rider

Semantic: SSoT_Scoring_and_Meters §5/§6/§7.3 (+§3.2 note),
SSoT_Audience_and_Reactions §4.1–4.3, SSoT_Card_Authoring_Contracts
inspiration fields — plus a C=B consistency sweep propagating the inversion
through Scoring §2.3 and Audience §2 / §3 (model table: `VibeGoal` row →
`MaxVibe`) / §4 heading / §4.2 heading / §5.2 / §10 / §11, so the retired
`VibeGoal` and pre-inversion "progress" wording are removed project-doc-wide
within these files. Stress → depleting mental-fortitude pool (0 =
Breakdown); Vibe → depleting persuasion-resistance pool (0 = Convinced);
VibeGoal concept retired into MaxVibe. Inspiration economy: fixed 3/loop
(D2), `inspirationGenerated` content-deprecated (D3), `+INS` CardEffect
deferred. Composure/Flow/SongHype/LoopScore/Cohesion semantics unchanged
(D1). LoopScore complexity term deliberately inert (D-S5e-1=A, locked).

Operational: `PersistentGameplayData` musician-seed fix (Current now seeds
at Max, not 0). Meter-bar visibility policy (hidden-if-full,
visible-if-damaged, hover reveals) and card gen-badge auto-hide (S5e-ext,
same close).

Deferred (D-S5e-DOC-D, pending): the convince-condition inversion is **not**
yet reflected in `SSoT_Gig_Combat_Core.md` or `SSoT_Gig_Encounter.md` (both
still state `Vibe >= VibeGoal`), nor in `Design_Starter_Deck_v1.md` /
`ALWTTT_Combat_MVP_Audit_Final.md`. Code is already inverted, so this is a
docs-lag flagged in CURRENT_STATE §4, not a code divergence.

All 10 S5e smoke tests + 7 S5e-ext smoke tests passed.

## 2026-07-01 — S5 REPLANNING: tester-driven re-sequence of the demo-cut close (planning-only) + changelog rotation

**Type:** lifecycle / structural (planning). No code. **No authority / SSoT / contract
promotion** — the semantic edits this session sets up land in **S5e** at that batch's close.

**Context.** The demo cut is functionally built and got its first real tester round (Spanish
testers). S5c (win-rate tuning) was deferred in favour of core gameplay / UX / legibility work.
A one-session replanning clustered 11 tester findings and re-sequenced the remaining demo-cut
work. Framed throughout as improving the existing, playable build.

**Re-sequence** (see `planning/active/S5_DemoCutClose_Sub_Roadmap.md`, ledger **D-REPLAN-1..6**):
- Four new pre-tuning batches inserted: **S5e** (meter inversion + inspiration simplification) →
  **S5f** (Spanish onboarding + first-gig shape) → **S5g** (≥5 musical patterns per composition
  card) → **S5h** (end-of-gig reward screen).
- **S5c → S5i** (win-rate tuning; content intact, repositioned after the four new batches).
- **S5d → S5j** (§5.4 readiness + tag + close); its presentation half (reward screen) was pulled
  forward to S5h per the D-REPLAN-3 split.
- **D-REPLAN-1** success signal = unassisted comprehension + non-monotonous music, **not**
  win-rate.
- **D-REPLAN-5** Phase C entry unchanged: still opens on demo-cut close / §5.4 pass; the reward
  screen moving to S5h narrows S6's reward work to selection + multi-gig carry-over.
- Deferred out of the demo cut: cross-gig SFX unlock (#6b → S6); 3rd enemy (#9) + 2nd venue
  (#10) → Phase C S7 fast-follow (assets already exist, with a "how to author enemies/venues"
  doc each); design-idea backlog (per-character action+composition split, C2 "tank" ability,
  Sibi mind-read card, breakdown rebellion).

**Docs edited this session (all planning-only).** `CURRENT_STATE.md` §2/§3/§4;
`Roadmap_ALWTTT.md` §5.4/§5.5 (stale B3 + demo-cut-prep checkboxes flipped; S5e–S5i DoD items
added; SSoT-edit line corrected) + §7.1 (S6 reward-scope note);
`S5_DemoCutClose_Sub_Roadmap.md` (D-REPLAN ledger + S5e–S5j sections + re-sequenced diagram).

**Lifecycle — changelog rotation (D-DOC-ROTATE=C).** This file was rotated at this point. The
full **2026-03-18 → 2026-06-22** history (Governance migration through S5a) was archived
**verbatim** to `archive/changelog-ssot_2026-03-18_to_2026-06-22.md`, and this active file was
restarted with the milestone index above + go-forward entries. Rationale: the changelog had
grown to ~3,961 lines / ~350 KB; per governance §E it is the full semantic history, and §15.3
forensic value is preserved by the verbatim archive while the active file stays small and
scannable. A compressed *content* summary (rotation option B) was rejected as a drift vector
(a second, divergent representation of history). Active filename is unchanged, so
`SSoT_INDEX.md` / `coverage-matrix.md` need no edit; the supersession trail (governance §18.6)
lives in the archive header + this preamble + this entry.
