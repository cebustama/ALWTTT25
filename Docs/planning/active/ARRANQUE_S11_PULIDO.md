# Arranque S11 · PULIDO-ARTE + MAPA-2 + gigs desde JSON + zoom

Escrito el 2026-11-26 al cerrar S10. Planning, no autoridad. Fila 11 del «Orden de entrada» de
`DEMO-1211_Plan_de_Sesiones.md`. **D19 = C (Claudio, 2026-11-26):** entra todo lo pendiente y la congelación (S12) se mueve
detrás de S11, sin fecha fija: «no hay prisa, está todo bien con los plazos».

## Pegar en la sesión nueva

```
Mode: IMPLEMENTATION. DEMO-1211 S11 — PULIDO-ARTE + MAPA-2 + gigs desde JSON + zoom.

Lee Docs/planning/active/ARRANQUE_S11_PULIDO.md y la fila 11 del orden de entrada de
DEMO-1211_Plan_de_Sesiones.md. Empieza con /buscar-referencias --all (pantalla de recompensa
«escoge tu carta»; bifurcación de mapa en roguelikes; zoom de cámara dramático en combates por
turnos) y preséntame las decisiones en formato D antes de construir. Si no cabe en una sesión,
propón el corte en dos (S11a / S11b) al empezar.

Contexto: S10 cerrada y subida el 26-nov: botón Tutorial (cuarteto fijo, manos guionizadas,
Redoble Final), Dúo/Trío/Cuarteto sin diálogos de ausentes, gig 1 = nodo «?» con semilla,
Cohesión 3 y −2 al perder, pausa con Espacio con scratch, combos con la regla nueva, cascada
del Alto, Levántate cautiva al Alto, íconos de músicos en los textos.

Restricciones: logs con la etiqueta [S11]; no escribir .meta; no editar MidiGenPlay; sin commit
ni push sin pedirlo; ≤3 smokes jugados por Claudio; pasos de editor uno a uno.

Cierre: smokes jugados, docs propuestos y aplicados con OK, proyectos.md, foco.md, página de
frentes y el arranque de S12 (congelación).
```

## Qué se pide (orden propuesto: lo que ve el jugador primero)

1. **Recompensa con arte** («Escoge tu carta», arte de Matías) y **mapa polinizado al vencer a la Reina**.
2. **Tooltips basales** (D-PLAN-15): por defecto solo lo esencial; las fichas de conceptos al mantener Alt. Diseño:
   `reference/ideas/2026-11-12_tooltips_basales.md` (marca `isBasic` en el glosario).
3. **Números dibujados de Matías** (D-PLAN-16, pedido #17): TMP Sprite Asset, como `brillo` y `musicos` de S10
   (`S10_InspirationIconTool`, `S10_MusicianIconTool`).
4. **Zoom dramático** (D8 = A): Lerp de cámara a un personaje, mantener X s y volver (momentos: convencer a alguien, colapso,
   Gran Final).
5. **Gigs y enemigos desde JSON** (D4 = B): gigs que referencian público existente por id, leídos de una carpeta en la build.
   Diseño: `reference/ideas/2026-11-12_herramientas_de_testeo_en_build.md` (solo la lectura).
6. **MAPA-2**: una bifurcación tras el gig 1 (Tentáculos o El jefe y su banda; el camino no elegido se apaga) y el editor de giras
   (`reference/ideas/2026-11-12_bifurcacion_y_editor_de_giras.md`). Encaja con el nodo «?» de S10 (`LinearMapController`,
   `RandomOption`, semilla de partida).

## A tener en cuenta (de S10)

- **`Elenco_S7.json` está desfasado** del asset: Rana Azul figura con vida 18 y el asset tiene 30 (S10 la bajó de 40). Antes de
  leer gigs desde JSON (punto 5), decidir qué manda: el JSON o los assets. Reimportarlo hoy pisaría la vida.
- `cohesionPenaltyOnLoss` = 2 en los cuatro gigs de la demo y en el JSON; el tutorial usa Reintentar y no resta.
- El log de Reintentar sale dos veces (inofensivo). El texto «a el primer Alto» de la cara de Levántate pide pulido.
- Textos ✦ IA de S10 por revisar en «Textos pendientes» (tutorial, glosario de combos, «el primer Alto», «Al jugarla»).
- El SFX de pausa es provisional (scratch de Claudio); el definitivo, de frenar el vinilo, al músico del equipo.
- Aplazado fuera de S11: identidad del solo de Sibi (D10 = B, sesión de música), identidad de cartas (D17 → POST-DEMO C10),
  combos de tres y mejorables (C2), Dúo y exceso de cartas (C11).

## Criterio de cierre

Una partida completa muestra la recompensa con arte, el mapa con bifurcación (el camino no elegido queda cerrado) y el zoom en al
menos un momento; un gig se carga desde JSON en la build; los tooltips salen cortos y las fichas con Alt.

## Decisiones al abrir S11 (Claudio, 2026-11-26)

Presentadas en https://claude.ai/artifact/3eeYoGMD43yuqA96H7YDPr.

- **D1 = B:** S11 en una sola sesión, sin corte S11a/S11b.
- **D2 = A:** mandan los assets; el JSON de la build solo añade gigs de prueba que nombran por id al público existente. `Elenco_S7.json` no se reimporta.
- **D3 = B:** zoom al convencer a alguien, en el colapso y en la Gran Final, siempre; lista editable en el Inspector, clic para saltar, interruptor en F12.
- **D4 = A:** el grafo vive en `LinearMapController` (cada nodo con sus siguientes); el editor de giras edita ese componente.
- **D5 = B:** mapa polinizado provisional por código (tinte y flores/partículas); se pide el arte a Matías en paralelo.
- **D6 = A:** dígitos 0–9 de Matías; los signos, con la fuente.
- **D7 = A:** Alt mantenido muestra las fichas basales.

## Progreso de S11 (guardado el 2026-11-26, a mitad de sesión)

Decisiones tomadas durante la sesión:

- **D8 = A:** los tooltips basales de S9c (Shift) se quedan; Claudio comprobó que funcionan. Punto 2 hecho.
- **D9 = A + B:** números dibujados en el Big Num y en el coste de Inspiración de las cartas.
- **D10 = C:** se amplía el límite de smokes de S11 (antes ≤3).
- **D11 = A:** orden de lo que queda: MAPA-2 → mapa polinizado → gigs desde JSON (el primero que se recorta si aprieta).
- **D12 = A:** la bifurcación es «?» (copia del nodo aleatorio del gig 1; el no-repetir trae el otro gig) o «El jefe y su banda».
- **D13 = B:** la gira de la demo crece a 5–6 nodos con 2–3 públicos nuevos hechos con los personajes de prueba de Matías
  (Drive, carpeta raíz 6–18 y «mini jefes» M-1, M-2).
- **D14 = B:** gigs desde JSON en la build primero; después, los públicos nuevos.
- **D15 = C:** entran los cinco gigs nuevos con el código que piden (La fila de los raros, Casa encantada, El Megáfono, Pogo,
  El Vinilo). Propuesta v2 con las notas de Claudio: https://claude.ai/artifact/QzqPdrHyHDCdLLrpJDtpza
- **D16 = A:** nombres y textos ✦ IA; van a «Textos pendientes».
- **D17 = B:** se construye por gig, cada tanda deja uno jugable: Megáfono → Pogo → Casa encantada → La fila de los raros →
  El Vinilo. Elenco en `Assets/Settings/Audience/Elenco_S11.json`; menú ALWTTT > S11 > Importar público de Matías.
  Tanda 1 (El Megáfono): `LoseInspirationAction` + `GigManager.QueueInspirationDrain` (Trompa); BlockVibe deja de ser un
  no-op: el Skeptical heredado es ahora un escudo que `AudienceCharacterStats.PreviewIncomingVibe` resta (Pino).
  **Corregido por D18:** el escudo no va en el estado heredado (rompía «estados nuevos solo por el catálogo SO»).
- **D18 = A:** «Escudo» es un estado del catálogo (`StatusEffect_Escudo_TempShieldPersistent`, id 401, dura hasta el
  siguiente turno del público), con icono y tooltip; la puerta de Vibe lo gasta al absorber («ESCUDO −N»).
- **D19 = A:** «El público se hace notar» (playtest del Megáfono, 26-nov: «no se siente el impacto»): cada actor oscurece
  al resto, se agacha y salta hacia el escenario, cartel grande con el nombre, sonido por tipo de acción si no tiene propio,
  temblor en quien recibe; zoom solo para mini jefes y Reina (pendiente). Entre loops: salto, chispas o temblor según la
  impresión y un grito por loop (el de opinión más fuerte). Convencido: tinte cálido, cartel «¡CONVENCIDO!» y baile, en vez
  de hundirse en azul. Iconos de estado del público ×1,6 y laten al reaplicarse. Código: `S11AudienceJuice`.
  Ideas a POST-DEMO: C12 PUB-CLICK-1 (clic a tempo / burbujas) y C13 CAPA-DEL-PUBLICO (el Dormilón y su tambor).
- **Ritmo de la canción (Claudio, 2026-11-28, urgente, antes que Pogo):** «el principal problema es el tiempo que duran
  las canciones con tiempo muerto»; los saltos de BPM entre loops son demasiado bruscos y deben ser conscientes.
  - **D20 = C:** el tempo solo lo cambian las cartas de tempo explícitas (Push It, Half Time, Rhythm C2 Fast / Moderate /
    Slow / Very Fast), y como mucho 20 BPM por carta desde donde estaba (`MidiMusicManager.s11MaxTempoStep`). Se quitó el
    `TempoEffect` escondido de 11 cartas de bajo y melodía (conito_root_fills / five / pump, conito_slap_groove,
    conito_ballad_hold, starter_finger_bass, starter_wormus_major / minor, starter_compound_cycle, starter_default_mode,
    starter_slap_bass). No tocaba ningún gusto: «rápido» lee `TempoScale`, no el rango.
  - **D21 = A:** ninguna canción baja de 100 BPM (`MidiMusicManager.s11MinBpm`, lado ALWTTT; MidiGenPlay sin tocar).
  - **D22 = A:** 2 loops de 8 compases por canción (`GigFlowSettings.loopsPerPart` 3 → 2).
  - **D23 = A:** la Vibe se paga loop a loop como reparto del pago final (total igual): tras el loop k de N, k/N de lo que
    pagaría la canción en ese momento; el final paga el resto. `GigManager.s11LoopVibeShare` (0 = como antes); apagado en
    el tutorial.
  - **D24 = A:** efectos medidos en loops. Base hecha: los estados con `TickTiming.EndOfLoop` bajan al terminar cada loop
    (con `LinearStacks` el número del icono es la cuenta atrás). Primer usuario: el Bumerán en el gig Pogo. Habilidades del
    público que se lancen durante la canción y el resto de ideas (Trompa que inhala por loop, Dormilón, «Crescendo»),
    a POST-DEMO. Ojo: con 2 loops por canción, los retrasos largos se cuentan en loops del gig, no de la canción.
  - Smokes 4 y 5 PASS (Claudio, 28-nov). Cada loop sigue con 8 compases; la canción pasa de 24 a 16 (+ el solo si hay
    Finisher).
  - **D25 = A:** con 2 loops la canción juntaba ⅔ del Hype (y de la Vibe): `GigMeterTuning.songHypeDeltaMultiplier` 1 → 1,5.
  - **D26 = A:** números de Vibe con los dígitos dibujados de Matías + el icono de Vibe, tamaño según el golpe (×1,15 a
    ×2,1), entran inclinados y grandes, se asientan y se desvanecen; el miembro da un respingo en cada pago de loop y de
    final. También «ESCUDO −N». Código: `SensoryFtPresentation.VibeNumber`, `FxManager.SpawnVibeNumber`,
    `FloatingText.PlayPunch`. Falta el signo dibujado (pedido a Matías).
  - Smoke 1 PASS por log (170/170/160/150 BPM, fijo dentro de cada canción). Números de Vibe a la altura de la cabeza;
    iconos de estado del público ×2,1 y más arriba; la columna del hover del público lista los estados (Monster Train).
  - **D27 = A:** Tentáculos deja de estar solo: Vibe 90 → 60 y entra la Rana Azul (30), total igual. Ojo:
    `Elenco_S7.json` tiene números viejos (Tentáculos 40, Rana Azul 18); no reimportar S7 sin corregirlo.
  - Smokes 10, 11, 12 y D27 PASS (28-nov). Arreglado: el paso de tempo se perdía si se jugaba otra composición
    justo después de la carta de tempo.
  - **D28 = A:** `TempoEffect.loopMeasuresScale`; Medio Tiempo = ×0,66 de tempo y ×0,5 de compases (8 → 4).
    Falta el texto de la carta (✦ IA a «Textos pendientes»).
    **Reactivado (28-nov):** LOOP-COMPASES-1 cerrado en MidiGenPlay (`ab9ba59`): el recorte de la parte dejaba
    marcadores «chd:» después del final y el MIDI duraba 6 compases (4 con música y 2 en silencio). Medio Tiempo vuelve
    a `loopMeasuresScale: 0.5`. Handoff archivado en `planning/archive/ARRANQUE_LOOP-COMPASES.md`.
  - **D29 = A:** estados del público ×1,4 sobre una placa oscura, en fila justo encima de la barra; arriba solo la
    intención. **D30 = A:** columna en orden intención → estados (izq. a der.) → otros (Bloqueado, gustos), con tope de
    altura (`TooltipManager.s11MaxColumnHeight01` = 0,6 de la pantalla); lo que no cabe sale con Shift.
  - **D31 = A:** robo por loop 2 → 1. **D32 = A:** la Rana Azul delante de Tentáculos.
  - Tooltips de músicos y público ya no tapan al personaje ni a su barra (`TooltipController.SetAvoid`); barras e
    iconos por encima de todos los sprites (canvas del personaje a sortingOrder 200). Pedido a Matías: la barra de
    vida vertical en PNG (marco y relleno). POST-DEMO: firmar el .exe (el antivirus de Matías borra el build IL2CPP).
  - **Cierre de la sesión (28-nov):** smokes 1–5, 10–19, D27, D32 y Conito PASS. Barras de los músicos: el
    RectTransform de `HealthBar Test` mide ~9 u. de alto (la franja es una línea en su centro); por eso toda cuenta con
    su tamaño fallaba. Ahora sigue a la cabeza medida, 0,55 u. por encima (+0,25 Conito y Ziggy), al 70 % de ancho.
    Siguiente: build para Matías en itch.io (`ARRANQUE_BUILD_ITCH.md`); después, Pogo.
  - Smoke 16 PASS (iconos bajo la barra, con placa). Raíz de 18/19 y de Conito difícil de apuntar: el BoxCollider de cada
    músico, hecho a mano, no coincide con el dibujo. Ahora el cuerpo se mide de la malla ajustada del sprite (Mesh Type
    Tight) y de ahí salen el colisionador, el ancla del tooltip (como el público) y la barra sobre la cabeza
    (`CharacterCanvas.S11DrawnLocalBounds`). Quitada la tecla D del selector de instrumentos (escribía el asset).
    18 y Conito PASS. La barra se calculaba una sola vez mientras el músico aún entraba en escena (todas ~8 u. arriba):
    ahora sigue a la cabeza en cada frame. Pendiente no urgente: revisar sprite a sprite (Robot tiene brillos que
    agrandan su caja; Ziggy, el micrófono: ancla del tooltip un poco a la izquierda).
  - Smokes con mazo fijo (DEV-HAND-1, `GigDevSettings ▸ Fixed Deck Json`): Push It en el primer Tocar, ¡GUIÑO! al
    final del loop 1, Half Time en la canción 2.
  - Menú de dev (F12): el ◢ cambia ancho y alto; botones − / + de escala. Zoom de los Finisher: +2 s
    (`finisherExtraHold`). Log nuevo: `[S11] Tempo: la canción suena a X BPM` / `pasa de X a Y BPM`.
- Notas de Claudio (26-nov): sin compases de 6/8, 12/8, 5/4 ni 7/8 en los gustos (no hay cartas); Dormilón solo despierta
  con la banda entera; Púas quita Vibe al resto del público (no hay cartas que den Vibe directa); Torcido fija a un músico y
  lo pone nervioso; Pino es el escudo del público; gustos variados para probarlos (el tutorial no los enseña).

Hecho y validado por Claudio (smokes jugados):

1. **Recompensa con arte** (smokes 1, 1b y 2): `premio.png` con las 3 cartas en sus huecos (×1,25, texto ×1,5); elegir u OMITIR
   van directo al mapa (CONTINUAR hace de OMITIR mientras siga pintado); clic derecho solo abre el detalle; el SFX se desbloquea
   sin caja con una línea abajo a la izquierda y su ficha «Efecto del local»; el hover del gig queda bloqueado bajo la pantalla.
   Código: `S11RewardArt`, `S11HoverGrow`, `S11SfxUnlockTooltip`, `RewardCanvas`, `ChoiceCard`, `CharacterBase.WorldHoverBlocked`;
   herramienta `ALWTTT/S11 ▸ Recompensa con arte`.
2. **Números dibujados** (smoke 3): sprite asset `numeros` (herramienta `ALWTTT/S11 ▸ Números dibujados`, atlas 907×106);
   `DrawnDigits` los pone en el Big Num (sin salto de línea) y en el coste (acercado 0,2 em al brillo). Interruptores en F12.
3. **Barra de Hype quitada** (smoke 4): ya no se enciende al desbloquear un SFX; solo manda `showSongHypeBar` del asset (apagado).
4. **Zoom de cámara** (smoke 4): `S11CameraZoom` al convencer, en el colapso y al empezar el solo de la Gran Final;
   0,4 + 0,8 + 0,4 s, ×1,67; clic lo corta; ajustes por momento en GigManager y general en F12.
5. **Game Over** (smoke 5): `S11GameOverStyle` por código: portada oscurecida, título amarillo, «Gigs ganados» con números
   dibujados y récord, botón «Volver al menú»; canvas a 1920×1080.
6. **MAPA-2, grafo de la gira** (smoke 6): `LinearMapNode.next`, camino en `PD.LinearMapPath`; al elegir un nodo se cierran
   las ramas que ya no alcanzan; el nodo «?» no repite gig. Editor `ALWTTT/S11 ▸ Editor de giras` (Duplicar, Siguientes).
   Escena: 0 Gig 1 «?» → {1 «?» copia, 2 El jefe y su banda} → 3 La Reina Gusano.
7. **Mapa polinizado** (smokes 7 y 7b): al vencer a la Reina en la gira (`PD.MapTourWon`) el mapa funde en 2,5 s al arte de
   Matías (`Resources/Sprites/Map/mapa-polen`, recortado a 3406×1221; herramienta `ALWTTT/S11 ▸ Mapa polinizado`), brotan
   90 flores y sube polen; cartel «Asteroide City florece» con «Volver al menú» en su propio canvas; «Volver a la nave» oculto.

Pendiente para el cierre:

- Textos ✦ IA a «Textos pendientes»: ficha «Efecto del local» (habla del Hype, que ya no se ve en pantalla), «Gigs ganados»,
  «récord», «¡nuevo récord!», «Volver al menú», «Asteroide City florece» y su texto.
- Pedidos a Matías: `premio.png` sin CONTINUAR; signos de los números. (El mapa polinizado ya llegó.)
- POST-DEMO: stats del Game Over que importen (Vibe entregada, combo más grande…). Detalle: el borde azul del título no se ve.
