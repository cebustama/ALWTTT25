# Arranque · ETEREA-2 (+ maldiciones si da el tiempo)

Escrito el 2026-12-01 al cerrar ETEREA-1 (`c1e59ad`). Pegar el bloque de abajo en una sesión nueva.

```
Mode: IMPLEMENTATION. ETEREA-2 — cartas que el público mete en tu mazo (estado, un gig) y, como segunda mitad
opcional, MALDICIONES (toda la partida).

Contexto. ETEREA-1 cerró el 2026-12-01 (c1e59ad): Ethereal es una palabra clave que ES la regla
(CardDefinition.IsEthereal); al acabar la canción, DeckManager.FadeEtherealHand pasa a ExhaustPile las etéreas de la
mano y dispara sus fadeEffects (CardPayload.fadeEffects, D5: solo objetivos sin elección), con una presentación (D7=B)
que GigManager espera (WaitForFadePresentation, tope 10 s). Exhaust agota de verdad (DeckManager.MoveToExhaust).
Telemetría v5 con `fades`. Autoría: Inspector, Card Editor (casilla Etérea), JSON, exportador v2 y taller web v17
(https://claude.ai/artifact/GaQfmqdcmNWnznsWV14uFS; copia en claudiobustamante.com/privado/taller-cartas/).
ETEREA-2 es la mitad que faltaba del pedido original: «Si no la juegas este turno, desaparece y activa su efecto»
aplicado a cartas que el PÚBLICO mete en tu mano o tu mazo, como Dazed / Wound / Burn de Slay the Spire. Las
maldiciones son lo mismo con alcance de partida. ECON-3 termina en paralelo (combos, ritmo de robo): no pisar sus
archivos sin preguntar y leer su cierre antes de tocar el ritmo de robo.

Abiertas al arrancar (formato D: qué / opciones / recomendación; Claudio decide):
- D1 · Unplayable. A) palabra clave nueva `Unplayable` en SpecialKeywords (AL FINAL del enum: los assets guardan el
  índice) que es la regla, comprobada donde se decide si una carta se puede jugar (GigManager.EvaluateCardPlayability /
  CanPlay*, CARD-UX-1 overlay rojo) · B) un bool en CardDefinition. Recomendación A (como D3 de ETEREA-1).
- D2 · Dónde entra la carta del público. A) a la mano (se ve en el momento; mano llena → al descarte) · B) al mazo de
  robo, barajada (StS Dazed) · C) al descarte. Recomendación: A para la demo (legible), con la presentación de D7 al
  revés (la carta llega volando desde el espectador).
- D3 · La acción del público. Nuevo CharacterActionType.AddCardToDeck = 12 (los valores son explícitos: no reordenar),
  con CharacterActionData → CardDefinition + cantidad + destino (D2), una acción en Assets/Scripts/Cards/CardActions/
  como las demás, telegrafiada en la intención y con su grito (S8). Recomendación: sí, una sola acción genérica.
- D4 · Limpieza al acabar el gig. Hipótesis a COMPROBAR leyendo el código: las pilas de DeckManager se rehacen desde
  PersistentGameplayData en cada gig (SetGameDeck), así que una carta añadida solo a las pilas desaparece sola al
  acabar el gig. Si se confirma, no hace falta limpieza; si no, quitar al terminar las cartas marcadas «de gig».
- D5 · Contenido mínimo: 1–2 cartas de estado y quién las da. Propuesta para discutir: «Abucheo» (Unplayable +
  Ethereal; al desvanecerse, +1 de Stress a un músico al azar), dado por Rayas o El jefe. Textos ✦ IA para revisar.
- D6 · (maldiciones) Alcance mínimo. A) una maldición, que entra al PERDER un gig, al mazo de la partida con
  PersistentGameplayData.GrantRewardCard / AddCardToDeck (ya persisten entre gigs), Unplayable SIN Ethereal (estorba
  en la mano) · B) además un evento del mapa que la da. Recomendación A.
- D7 · (maldiciones) Cómo se quita. A) una sala de la nave «quitar una carta» · B) se va sola tras N gigs ganados ·
  C) en la demo no se quita (dura la partida) + botón en F12. Recomendación: C ahora (lo mínimo que se puede probar),
  A después de la demo. Las maldiciones van APAGADAS por defecto hasta que Claudio decida si entran en el 0.11.x.

Inputs (leer del disco):
1. Docs/systems/SSoT_Card_System.md §3.3 (keywords; §3.3.4 Ethereal) y §10.5 (jugabilidad, CARD-UX-1).
2. Docs/planning/active/POST-DEMO_Plan_de_Sesiones.md, sección «cartas que el público mete en tu mazo».
3. Assets/Scripts/Managers/DeckManager.cs (FadeEtherealHand, MoveToExhaust, presentación D7, DevGiveTestCards,
   SetGameDeck) y Assets/Scripts/Managers/GigManager.cs (EvaluateCardPlayability, AudienceTurnRoutine).
4. Assets/Scripts/Enums/CharacterActionType.cs, Assets/Scripts/Cards/CardActions/*.cs (patrón de una acción) y
   CharacterActionData.
5. Assets/Scripts/Data/Core/PersistentGameplayData.cs (GrantRewardCard, AddCardToDeck, GrantCardToMusician).
6. Docs/systems/SSoT_Audience_and_Reactions.md (habilidades, intención, gritos) y SSoT_Game_Text.md (glosario).
7. El cierre de ECON-3 (CURRENT_STATE + changelog) para no pisar el ritmo de robo.
8. Docs/reference/Herramientas_de_prueba.md antes de diseñar los smokes (GigDevSettings.testCards, mazo fijo, F12).

Task:
1. buscar-referencias --all sobre «cartas de estado y maldiciones en deckbuilders» (StS Dazed/Wound/Burn/curses,
   Monster Train, Inscryption…) y mostrar las 1–5 mejores. Luego decidir D1–D5.
2. Unplayable: enum, la regla en la jugabilidad, el overlay y el motivo («Injugable»), glosario ES/EN, autoría
   (Inspector/Card Editor/JSON/exportador/taller: igual que Ethereal).
3. La acción del público AddCardToDeck (D3) con destino (D2), intención/telegrafía y grito; presentación de la carta
   que llega; log `[ETEREA-2]`.
4. D4: comprobar la limpieza al acabar el gig; arreglar si hace falta.
5. Contenido (D5): 1–2 cartas de estado en Assets/ (fuera de catálogos de músicos) y la habilidad en un espectador.
6. Telemetría: registrar cartas recibidas del público (esquema v6) y columna en registro.py.
7. (Si da el tiempo, con corte claro) Maldiciones D6–D7: una maldición, entrada al perder, persistencia en el mazo de
   la partida, botón F12 para quitarla, apagada por defecto.

Constraints: no tocar archivos de ECON-3 sin preguntar; no escribir .meta; no editar MidiGenPlay; avisar antes de
crear un .cs (Unity recompila); pasos de editor uno a uno; enums nuevos AL FINAL; smokes con preparación / acción /
resultado / criterio de fallo y líneas `[ETEREA-2]`; registrar telemetría con
`python Tools/telemetria/registro.py --sesion ETEREA-2` y citar `--comparar`; commit solo de los hunks propios
(memoria commit-con-sesiones-paralelas) y solo con un sí explícito.

Deliverables: código + assets de contenido + glosario; smokes (5–10, uno de regresión: Ethereal de ETEREA-1 sigue
igual); propuesta de docs (SSoT_Card_System §3.3 Unplayable y §3.3.5 cartas del público, Audience SSoT, Game Text,
CURRENT_STATE, changelog, Herramientas); taller regenerado si cambió el exportador.

Cierre: smokes jugados por Claudio; docs aplicadas con su OK; commit; proyectos.md, foco.md y la página de frentes.
Las maldiciones pueden quedar como ETEREA-3 si no caben: decirlo al cortar, no estirar la sesión.
```

**Nota de ritmo (✦ IA):** ETEREA-2 entero ya es una sesión llena (keyword, acción del público, contenido, telemetría).
Las maldiciones van como segunda mitad con corte: si a media sesión no está ETEREA-2 jugado, se dejan para ETEREA-3.
