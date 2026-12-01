# Arranque: NIVELES-1 · nivel de protagonismo por músico

Viene de ETEREA-2 (2026-12-01). Idea de Claudio, sobre la de Matías (`Design_Track_Card_Levels_v0_1.md`) y los focos por nivel (`reference/ideas/2026-11-30_estilos_niveles_y_protagonismo.md`). Va **antes de fijar la fábrica** (ECON-3b): cambia cuánto paga cada loop. Planificación, no autoridad: manda `SSoT_Scoring_and_Meters.md`.

**El problema:** hoy no conviene nunca jugar una carta sobre una pista que ya está cubierta. Wormus Mayor sobre Wormus Menor no cambia el pago, y una copia repetida es una carta muerta.

## Pegar en la sesión

```
Mode: GAME DESIGN + IMPLEMENTATION. NIVELES-1 — jugar una carta sobre una pista que ya suena sube el
nivel de protagonismo de ese músico; el nivel dura todo el gig y paga Big Num.

Contexto. ECON-3a (cbd56d8): el combo del loop es la mano exacta de roles que suenan, con nivel
(Data/Gig/ComboHands.cs, F5 `combo.nivel.<id>`), Capas se rompe sin entradas, previsto = real en todos
los loops medidos. ETEREA-2 (2026-12-01): cartas del público (Abucheo), Indiferencia que se gasta, KO de
3 loops tras un colapso (un músico KO no puede jugar cartas), El jefe a 5 canciones. Handoff:
Docs/planning/active/HANDOFF_ETEREA-2_2026-12-01.md. ECON-3b (fijar la fábrica) puede estar abierta en
otra sesión: esta toca sus archivos, así que preguntar antes y commit por hunks.

Decisiones CERRADAS por Claudio (2026-12-01), no reabrir:
- D1 · Sube el nivel CUALQUIER carta de composición jugada sobre una pista de ese músico que ya está
  ocupada: la misma carta u otra distinta. Una carta sobre una pista vacía NO sube nivel.
- D2 · El nivel dura TODO EL GIG (no se reinicia por canción). Empieza en 1.
- D3 · Hay que explicarlo: en el tutorial o la primera vez que ocurra en la partida.

Abiertas al arrancar (formato D: qué / opciones / recomendación; Claudio decide):
- D4 · De quién es el nivel. A) del músico (un número por músico, suba la pista que suba) · B) del par
  músico + rol. Recomendación A: es «protagonismo del músico», se lee en su cabeza y un músico toca
  casi siempre un rol.
- D5 · Qué paga. A) +N de Big Num por nivel por encima de 1, por cada músico que suena en el loop
  (N = 1 de fábrica, F5) · B) multiplica el combo del loop donde participa · C) sube el nivel de las
  manos de combo donde entra ese músico (reusa `combo.nivel`). Recomendación A para la primera versión:
  es lo único que se puede prever sin tocar la lógica de manos; medir con el simulador antes de elegir N.
- D6 · Tope. A) sin tope · B) nivel máximo 3 (como los focos de la idea del 30-nov) · C) tope en F5.
  Recomendación C con 3 de fábrica: con 5 canciones y dos loops, sin tope el Big Num se va al techo de 20.
- D7 · Qué cuenta como «pista ocupada». ¿También antes de pulsar Tocar (construyendo la canción)? ¿Y una
  carta jugada sobre la pista de OTRO músico del mismo rol? Recomendación: cuenta antes de Tocar y solo
  sobre una pista propia; el juego ya publica `TrackReplacedEvent` (mismo músico, mismo rol), que es
  justo ese caso.
- D8 · Coste de la jugada. Hoy la carta de encima gasta la jugada de composición del músico (ECON-1) y
  su ★. ¿Se queda así? Recomendación: sí; el coste es lo que hace del nivel una inversión.
- D9 · Cómo se ve. Número de nivel junto al músico, «¡NIVEL 2!» al subir, fila en la tabla de combos (C)
  y en la previsión «SIGUIENTE LOOP». Los focos por nivel son arte: después de la demo.
- D10 · Cómo se enseña (D3). A) un diálogo del tutorial al primer `TrackReplacedEvent` (el tutorial ya
  lo escucha: `TutorialController.OnTrackReplaced`) · B) un aviso de primera vez fuera del tutorial
  (como los conceptos que salen 2 veces y luego con Shift) · C) las dos. Recomendación C, con el texto
  ✦ IA en «Textos pendientes».
- D11 · KO y nivel. ¿Un colapso baja el nivel de ese músico? Recomendación: no en esta versión; anotarlo
  como palanca de balance.

Inputs (leer del disco):
1. Docs/planning/active/HANDOFF_ETEREA-2_2026-12-01.md y ARRANQUE_ECON-3.md (estado de la fábrica).
2. Docs/systems/SSoT_Scoring_and_Meters.md §3.5 (combos como manos, Capas, previsión).
3. Docs/planning/active/Design_Track_Card_Levels_v0_1.md y
   Docs/reference/ideas/2026-11-30_estilos_niveles_y_protagonismo.md.
4. Assets/Scripts/Managers/GigManager.cs: EvaluateCombos, ComboEval, RefreshComboTable, la previsión
   (`BeginNextLoopPreview` en CompositionSession) y BalanceTrace (lo que escribe `[BAL-1]`).
5. Assets/Scripts/Sensory/TrackReplacedEvent.cs y quién lo publica (SongCompositionUI);
   Assets/Scripts/Tutorial/TutorialController.cs (OnTrackReplaced).
6. Assets/Scripts/Data/Gig/ComboHands.cs, DevTuning.cs, DevMode/DevTuningTab.cs (patrón de un ajuste).
7. Tools/balance/capas_sim.py (simulador) y Docs/reference/Herramientas_de_prueba.md.

Task:
1. buscar-referencias --all sobre «subir de nivel una carta o unidad rejugándola» (Balatro: niveles de
   mano; Slay the Spire: mejoras y escalado en combate; Monster Train: mejoras de unidad). Mostrar 1–5.
   Decidir D4–D11.
2. Simular antes de tocar el juego: añadir el nivel a capas_sim.py y ver cuántas canciones llegan al
   tope de 20 con N = 1 y tope 3. Proponer N y el tope con esa tabla.
3. Estado: nivel por músico en GigManager, creado al empezar el gig, +1 en la jugada que cumple D1/D7.
4. Pago (D5) dentro del cálculo del loop Y de la previsión, con la misma función: previsto = real es
   criterio de cierre. Línea en `[BAL-1]` y en la telemetría (esquema v7: nivel de cada músico por loop).
5. F5: «Niveles» ▸ Big Num por nivel (0 = apagado) y tope. Con 0, el juego debe pagar exactamente lo de
   hoy (regresión).
6. Presentación mínima (D9) y la explicación (D10), con sus textos en los glosarios ES y EN.
7. Docs: SSoT_Scoring_and_Meters (regla), CURRENT_STATE, changelog, Herramientas, y actualizar el
   estado de Design_Track_Card_Levels_v0_1.md (qué parte quedó hecha y cuál no).

Constraints: no tocar MidiGenPlay; no escribir .meta; avisar antes de crear un .cs; pasos de editor uno
a uno; logs `[NIVELES-1]`; mazo fijo (DEV-HAND-1) para los smokes, con el JSON y el orden de robo;
registrar telemetría con `python Tools/telemetria/registro.py --sesion NIVELES-1` (revisar la lista que
imprime: etiqueta todo lo que esté sin registrar) y citar `--comparar ETEREA-2 NIVELES-1`; compilar
fuera de Unity antes de entregar; commit solo de los hunks propios y solo con un sí explícito.
Corte: si a media sesión previsto ≠ real, dejar el ajuste de F5 en 0 de fábrica y cerrar así.

Deliverables: código, textos, simulación, smokes (5–8: sube al jugar encima con la misma carta; sube con
otra distinta; no sube sobre pista vacía; dura de una canción a la siguiente; previsto = real con
niveles; F5 en 0 = como antes; el aviso de primera vez sale una vez; un músico KO no sube nivel porque
no puede jugar), propuesta de docs.

Cierre: smokes jugados por Claudio; docs con su OK; commit; proyectos.md, foco.md y la página de
frentes; handoff a ECON-3b con los números nuevos.
```

## Notas

- **Por qué va antes del balance:** una medición de fábrica hecha sin niveles deja de valer el día que entren.
- **Riesgo principal:** el tope de 20 del Big Num. Ya se alcanza en casi todas las canciones buenas; un bono más puede no notarse si no se revisa el tope a la vez (D54 de ECON-3).
- **Lo que queda fuera:** niveles autorados por carta (la versión completa de Matías, con contenido distinto por nivel), focos por nivel (arte) y que el nivel cambie la música. Son POST-DEMO.
