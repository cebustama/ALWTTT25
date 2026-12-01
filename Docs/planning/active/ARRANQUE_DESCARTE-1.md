# Arranque: DESCARTE-1 · descartar y agotar cartas de la mano

Viene de ETEREA-2 (2026-12-01). El público ya mete cartas en tu mano (Abucheo, de El jefe); la única salida hoy es pagar su coste. Faltan las dos respuestas clásicas de un deckbuilder: **descartar** (la carta vuelve al mazo) y **agotar** (sale del gig). Planificación, no autoridad: manda `SSoT_Card_System.md`.

## Pegar en la sesión

```
Mode: IMPLEMENTATION. DESCARTE-1 — efectos de carta que descartan y agotan cartas de la mano
(al azar primero, elegidas después).

Contexto. ETEREA-2 cerró el 2026-12-01: palabra clave Unplayable (es la regla), acción de público
AddCardToDeck = 12 (DeckManager.AddAudienceCard, a mano / robo / descarte, solo en las pilas del gig),
telemetría v6 (`received`) y la carta Abucheo (Assets/Resources/Data/Cards/Publico/abucheo.asset):
Etérea, cuesta 2 de Inspiración, se agota al jugarla y, si se desvanece, 5 de Stress a un músico al azar.
La da El jefe con «¡BBUUU!» (ab_boo), además de sus 5 de Stress. Hoy no existe ningún efecto de carta
que descarte ni que agote otra carta, ni el paso de elegir una carta de la mano: la única elección es de
personaje objetivo. Efectos que hay: DrawCards, ModifyStress, ModifyVibe, ApplyStatusEffect,
RevealPreferences, GrantBonusLoop, AddInspirationPerLoop (Assets/Scripts/Cards/Effects/).
Caminos que ya existen en DeckManager: OnCardDiscarded / CardBase.Discard (mano → descarte) y
MoveToExhaust (mano → agotadas, privado), FadeEtherealHand (etéreas → agotadas + fadeEffects).

Abiertas al arrancar (formato D: qué / opciones / recomendación; Claudio decide):
- D1 · Un efecto o dos. A) un solo `HandCardSpec` con `destino` (Discard | Exhaust), `cantidad` y
  `selección` · B) `DiscardCardsSpec` y `ExhaustCardsSpec` separados. Recomendación A: misma selección,
  distinto destino; un solo sitio para el texto, el JSON y el taller.
- D2 · Selección sin elegir (fase A). Al azar · la más a la izquierda · «una injugable» · «una etérea» ·
  toda la mano. Recomendación: al azar + filtro opcional por palabra clave (Unplayable, Ethereal).
- D3 · Qué pasa al descartar o agotar una Etérea. A) no se desvanece: descartar la salva del castigo
  (vuelve al mazo), agotar la quita del gig · B) descartar una Etérea cuenta como desvanecerse (dispara
  fadeEffects). Recomendación A: es la respuesta al Abucheo; B convertiría el descarte en castigo.
- D4 · Elegir carta (fase B). A) modo de la mano «elige N»: la carta jugada queda en espera, la mano
  resalta las elegibles, clic elige, botón Confirmar / clic derecho cancela (devuelve la carta y la
  Inspiración) · B) arrastrar la carta SOBRE la carta a descartar (sin modo nuevo, solo 1 objetivo) ·
  C) dejar la fase B para después del 11-dic. Recomendación: B si cabe (reusa el arrastre y el objetivo
  único), si no C.
- D5 · Contenido mínimo. «Descarta 1 y roba 1» (genérica, coste 0) y una de composición con «descarta
  una carta al azar» como coste o como efecto. ¿De quién son y en qué mazo inicial entran? Textos ✦ IA.
- D6 · Agotar como efecto frente a `exhaustAfterPlay`. Hoy «Agotar» (keyword Exhaust) es «esta carta se
  agota al jugarse». El efecto nuevo agota OTRA carta. ¿Mismo nombre en el glosario («Agota 1 carta»)
  o palabra distinta? Recomendación: mismo verbo, plantilla de efecto propia (`fx_exhaust_cards`).
- D7 · Fuera del gig: «quitar una carta del mazo» en la nave (lo necesitan las maldiciones, ETEREA-3).
  Recomendación: no entra aquí; anotarlo en ETEREA-3.

Inputs (leer del disco):
1. Docs/systems/SSoT_Card_System.md §3.3 (keywords, Ethereal, Unplayable) y la tabla de efectos (§4).
2. Assets/Scripts/Cards/Effects/*.cs y CardEffectDescriptionBuilder.cs (patrón de un efecto y su texto).
3. Assets/Scripts/Cards/CardBase.cs (RunEffectList, Use, Discard) y Managers/DeckManager.cs
   (OnCardDiscarded, MoveToExhaust, DiscardHandWhere, FadeEtherealHand, AddAudienceCard).
4. Assets/Scripts/Controllers/HandController.cs (arrastre, PlayCard, resolución de objetivo) para D4.
5. Cards/Editor: CardEditorWindow(.JsonImport), CardOptionsExporter, FadeEffectsAuthoring.NotOnFade
   (¿descartar tiene sentido al desvanecerse?), Docs/catalogo/taller/taller.html.
6. Docs/reference/Herramientas_de_prueba.md antes de diseñar los smokes (mazo fijo, F12 ▸ Catalogue, F5).
7. El cierre de ETEREA-2 y de ECON-3 en CURRENT_STATE + changelog.

Task:
1. buscar-referencias --all sobre «descartar y agotar en deckbuilders» (StS: Prepared, Acrobatics,
   Survivor, True Grit, Second Wind, Fiend Fire; Monster Train: Consume/Purge). Mostrar 1–5. Decidir D1–D3.
2. Fase A: el efecto (D1) con selección al azar y filtro (D2), en el pipeline de RunEffectList; la carta
   que se está jugando nunca es elegible; mano vacía = el efecto no hace nada y lo dice el log.
   DeckManager: abrir un camino público para agotar una carta de la mano (hoy MoveToExhaust es privado).
3. Presentación mínima: la carta descartada vuela al descarte, la agotada se disuelve (reusar la
   presentación de ETEREA-1); log `[DESCARTE-1]`.
4. Texto: plantillas fx_discard_cards / fx_exhaust_cards ES/EN, cara y hover; autoría en Inspector,
   Card Editor, JSON, exportador y taller.
5. Contenido (D5): 1–2 cartas y su sitio en un mazo.
6. Telemetría v7: cartas descartadas y agotadas por efecto (quién las mandó), columna en registro.py.
7. Fase B (D4), solo si la A está cerrada y jugada: elegir la carta.

Constraints: no tocar archivos de ECON-3 sin preguntar si sigue abierta; no escribir .meta; no editar
MidiGenPlay; avisar antes de crear un .cs; pasos de editor uno a uno; enums nuevos AL FINAL; smokes con
preparación / acción / resultado / criterio de fallo y líneas `[DESCARTE-1]`; mazo fijo (DEV-HAND-1)
para los smokes; registrar telemetría con `python Tools/telemetria/registro.py --sesion DESCARTE-1`
(ojo: registra TODO lo que esté sin registrar; reetiquetar con --etiquetar lo que sea de otra sesión);
commit solo de los hunks propios y solo con un sí explícito.

Deliverables: código + contenido + glosario; smokes (5–10; regresión: Abucheo se sigue pudiendo pagar
y, sin pagar, se desvanece con 5 de Stress; descartar un Abucheo lo salva según D3); propuesta de docs
(SSoT_Card_System §4 y §3.3, Game Text, Editor Authoring Tools, CURRENT_STATE, changelog, Herramientas).

Cierre: smokes jugados por Claudio; docs con su OK; commit; proyectos.md, foco.md y la página de frentes.
Si la fase B no cabe, queda como DESCARTE-2: decirlo al cortar.
```

## Por qué importa (diseño)

- Una carta mala que no se puede responder es un impuesto. Con descarte y agotado, Abucheo pasa a ser una decisión: pagar 2 de Inspiración, gastar una carta de descarte o aguantar 5 de Stress.
- **Descartar** la saca de la mano pero vuelve al mazo: alivio ahora, problema después. **Agotar** la quita del gig: respuesta definitiva, más cara.
- Con estas dos piezas, **Injugable** vuelve a tener sentido (ETEREA-2 la dejó implementada y sin usar): una carta injugable solo se va agotándola o descartándola.

## Lo que queda después

- **ETEREA-3 · maldiciones** (alcance: la partida): una maldición al perder un gig, que persiste en el mazo de la partida, botón en F12 para quitarla, apagada por defecto. Necesita «quitar una carta del mazo» en la nave (D7).
- **Glifos** de Injugable y Etéreo: pedido de arte a Matías (hoy, cuadrado vacío).
