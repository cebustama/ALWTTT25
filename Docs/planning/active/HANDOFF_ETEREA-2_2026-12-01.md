# Handoff: ETEREA-2 (2026-12-01) → sesión de balance (ECON-3b) y siguientes

Resumen para pegar en otra sesión abierta. No es autoridad: mandan los SSoT citados, `CURRENT_STATE.md` y el código.

## Estado en una frase

El público ya mete cartas en tu mano (Abucheo, de El jefe), la Indiferencia se gasta, un colapso deja al músico KO 3 loops y El jefe y su banda se gana (2 de 2 con las reglas nuevas). **Está en el commit `2d16b68` (rama `main`, sin subir).** Siguiente sesión de esta línea: NIVELES-1 (`ARRANQUE_NIVELES-1.md`), antes de fijar la fábrica.

## Lo que cambia las reglas (afecta al balance)

| Regla | Antes | Ahora | Dónde se toca |
| --- | --- | --- | --- |
| **El jefe y su banda** | 3 canciones | **5 canciones** | `Gig - El jefe y su banda.asset` (`numberOfSongs`), `LaunchConfig - El jefe y su banda.asset` |
| **Ataque del jefe «¡BBUUU!»** | 5 de Stress | 5 de Stress **+ mete 1 Abucheo en tu mano** | `Big Guy.asset` (`ab_boo`, segunda acción) |
| **Abucheo** (carta nueva) | — | Etérea, cuesta 2 de Inspiración, se agota al jugarla; si se desvanece, 5 de Stress a un músico al azar | `Resources/Data/Cards/Publico/abucheo*.asset` |
| **Indiferencia** (INDIF-1) | Bloqueaba todo el Vibe y decaía 1 por turno | **Se gasta: 1 nivel por cobro bloqueado**; ya no decae por turno. Cool Dude aplica 2 → bloquea 2 cobros | `AudienceCharacterStats.ApplyIncomingVibe`, asset del estado (`decayMode: 0`) |
| **Colapso** (KO-1) | −1 cohesión, Expuesto, vida al 50 % | Lo mismo **+ KO 3 loops: ese músico no puede jugar cartas** | `MusicianBase.StartKo/TickKoLoop`, `GigManager.CollapseKoLoops`, F5 ▸ Colapso ▸ `colapso.ko` (0 = sin KO) |

Consecuencia del KO que hay que medir: cada canción se construye de cero, así que un músico que colapsa entre canciones falta en la siguiente (2 loops) y parte de la otra. Una pista que ya suena sigue sonando. No actúa en el tutorial.

## Piezas nuevas (reutilizables)

- **Palabra clave `Unplayable`** (Injugable): es la regla (`CardDefinition.IsUnplayable`, primer motivo de `EvaluateCardPlayability`, la mano no la deja levantar). Ninguna carta la usa todavía.
- **Acción de público `AddCardToDeck = 12`**: carta, copias (`ActionValue`) y destino (mano / robo / descarte) en `CharacterActionData`. Vale para cualquier espectador. La carta vive solo en las pilas del gig.
- **Motivos nuevos de «no se puede jugar»**: `KeywordUnplayable = 10`, `PerformerKo = 11` (con sus textos `ui_unplayable_*` en ES y EN).
- **Presentación**: la carta llega volando desde el espectador y baja a la mano (o al descarte si está llena); el golpe de una carta que se desvanece suena, hace zoom en el músico (`S11ZoomMoment.FadeHit`) y espera más; texto «¡BLOQUEADO!» cuando la Indiferencia se come un cobro; sonido al curar Stress.
- **Previsión de Vibe a través de la Indiferencia**: `GigManager.S11ThroughIndifference`; el tooltip de la barra dice «Indiferencia ×N: bloquea X → Y». Promete de menos a propósito.
- **Telemetría v6**: `received` (cartas que mete el público); columna `recibidas` en `registro.csv`.
- **Script de sesión**: `ALWTTT ▸ Sesiones ▸ ETEREA-2 ▸ Crear Abucheo y dárselo a El jefe` (reejecutable).
- **Arreglos sueltos**: los tooltips se cierran al cambiar de escena; la cara de una carta sin efecto al jugar muestra su efecto al desvanecerse.

## Telemetría de la sesión (etiqueta ETEREA-2, encuentro El jefe y su banda)

| Hora (UTC) | Reglas | Resultado | Margen | Nota |
| --- | --- | --- | --- | --- |
| 17:58 | 3 canciones, Indiferencia vieja | Perdido | 99 % | Cool Dude bloqueó 21 de Vibe; faltó 1 |
| 18:42 | igual | Perdido | 96 % | bloqueó 23; faltaron 7 |
| 19:09 | igual | Perdido | 84 % | partida de prueba (mano llena) |
| 20:04 | 5 canciones, Indiferencia que se gasta | **Ganado en 4/5** | 100 % | bloqueó 5 y 11 |
| 20:30 | igual + previsión nueva | **Ganado en 4/5** | 100 % | bloqueó 1 y 2 (canción floja) |

Previsto = real del Big Num en todos los loops de los cinco gigs. Los ocho gigs de la tarde de ECON-3 se registraron por error como ETEREA-2 y están reetiquetados como ECON-3. `registro.py --sesion X` etiqueta todo lo que esté sin registrar: revisar la lista que imprime.

## Sin jugar todavía

- **KO-1**: jugado a las 21:18 (El jefe, ganado en 3/5): Ziggy colapsó tras la canción 2, quedó gris, sus cartas dijeron «Su músico está KO», contó 2, 1 y volvió en el loop 3 de la canción 3. Aun sin Ziggy toda la canción, el gig se ganó en 3: medir si 3 loops basta. Falta jugar: el hover del músico («KO: no juega cartas durante N loop(s) más», añadido después), los textos de KO que esperan a que acabe el zoom, y F5 ▸ `colapso.ko` = 0.
- **Foco (problema abierto, sin sesión):** los zooms tapan lo que pasa a la vez («¡DE VUELTA!» salió durante el zoom a otro personaje; tres zooms se descartaron en una partida por haber otro en marcha). Propuesta FOCO-1: una cola de presentación con prioridad (un protagonista cada vez), zoom solo para lo raro, y marcas persistentes para los estados en vez de textos flotantes. Notas de Claudio sobre foco: `reference/ideas/2026-12-01_comunicacion_visual_y_sonora.md` (sección A) y `Design_Sensory_Contract_v0_1.md`.
- El sonido al curar Stress.
- La previsión de Vibe y «¡BLOQUEADO!» se vieron funcionar por log en la partida de las 20:30; falta confirmación visual de Claudio.

## Decisiones abiertas para la sesión de balance

1. **¿KO 3 loops es el número?** Con canciones de 2 loops, 3 es «una canción y media». Probar 2 y 4 en F5.
2. **El jefe pega 5 + Abucheo (5 más si no pagas 2 de Inspiración).** Ziggy colapsó en dos de las cinco partidas. ¿Bajar el golpe a 4 o dejarlo?
3. **Indiferencia ×2**: en una canción con Big Num bajo bloquea 1 y 2 de Vibe (casi nada); en una buena, 5 y 11. ¿Subir a ×3 o dejarla?
4. **5 canciones para El jefe**: se ganó en 4 las dos veces. ¿Bajar a 4?
5. **NIVELES-1, decidida y con arranque (`ARRANQUE_NIVELES-1.md`): va ANTES de fijar la fábrica.** Claudio cerró el 2026-12-01: sube el nivel cualquier carta jugada sobre una pista ya ocupada (la misma u otra), el nivel dura todo el gig, y hay que explicarlo en el tutorial o la primera vez que ocurra. Texto original de la propuesta: nivel de protagonismo por pista. Jugar una carta sobre una pista ya ocupada (la misma u otra) sube el nivel de ese músico; el nivel dura todo el gig y es otra línea de puntuación. Hoy tocar encima de una pista cubierta no vale nada (Wormus Mayor sobre Menor no cambia el pago). Encaja con `Design_Track_Card_Levels_v0_1.md` (idea de Matías: rejugar la misma carta sube el nivel de la pista) y con los niveles de combo de ECON-3a (`ComboHands`, `combo.nivel.<id>`). Versión mínima sugerida: un contador por músico en `GigManager`, +1 al jugar una composición sobre una pista suya que ya suena, y +N de Big Num por nivel cuando ese músico suena en el loop; visible en la tabla de combos. Toca `EvaluateCombos` y la previsión, que son de ECON-3: por eso no se hizo aquí.

## Lo que sigue en esta línea

1. **DESCARTE-1** (`ARRANQUE_DESCARTE-1.md`): efectos que descartan o agotan cartas de la mano sin elegir. Devuelve el sentido a Injugable.
2. **DESCARTE-2**: elegir la carta; ver con Shift la carta que mete una habilidad (hoy el tooltip solo dice «Mete un Abucheo en tu mano»).
3. **CARTAS-EFECTO-1**: cartas de composición con efecto por loop, empezando por las de recompensa (Sibi: 3 de Compostura a un músico al azar por loop; otra que sube el Flow).
4. **ETEREA-3**: maldiciones (alcance: la partida) y «quitar una carta» en la nave.

Pedidos para el equipo: glifos de Injugable y Etéreo (hoy, cuadrado vacío); listado de SFX por personaje (solo Kid y Cool Dude tienen perfil; no existe la lista de necesidades).

## Archivos tocados (para separar el commit)

Código: `Enums/SpecialKeywords.cs`, `Enums/CharacterActionType.cs`, `Cards/CardDefinition.cs`, `Cards/CardBase.cs`, `Cards/CardActions/AddCardToDeckAction.cs` (nuevo), `Cards/Extensions/CardDefinitionDescriptionExtensions.cs`, `Cards/Editor/CardEditorWindow.cs`, `Characters/Actions/CharacterActionData.cs`, `Characters/Actions/CharacterActionParameters.cs`, `Characters/AudienceCharacterBase.cs`, `Characters/AudienceCharacterStats.cs`, `Characters/AudienceCharacterCanvas.cs`, `Characters/MusicianBase.cs`, `Characters/S11AudienceJuice.cs`, `Characters/VibeProjection.cs`, `Controllers/HandController.cs`, `Managers/DeckManager.cs`, `Managers/GigManager.cs`, `Managers/S11CameraZoom.cs`, `Sensory/SensoryFtPresentation.cs`, `UI/Tooltips/TooltipManager.cs`, `UI/Tooltips/GameTextTemplateIds.cs`, `Data/Gig/DevTuning.cs`, `DevMode/DevTuningTab.cs`, `DevMode/DevRunTelemetryLogger.cs`, `Editor/ETEREA2_ContenidoTool.cs` (nuevo), `Tools/telemetria/registro.py`.

Assets: `Resources/Data/Cards/Publico/` (nuevo), `Art/Cards/Publico/abucheo.png` (nuevo), `Big Guy.asset`, `Gig - El jefe y su banda.asset`, `LaunchConfig - El jefe y su banda.asset`, `StatusEffect_Indifference_NegateIncomingPositive.asset`, glosarios ES y EN, `game_symbols.asset`.

Docs: `SSoT_Card_System.md` (§3.3.1, §3.3.4, §3.3.5, §10.5), `SSoT_Audience_and_Reactions.md` (§5.3, §8), `CURRENT_STATE.md`, `changelog-ssot.md`, `POST-DEMO_Plan_de_Sesiones.md`, `Herramientas_de_prueba.md`, `ARRANQUE_DESCARTE-1.md` (nuevo), este handoff, `Docs/telemetria/*`, `Docs/catalogo/taller/taller.html` (casilla Injugable; sin republicar).

**Ojo, sesiones paralelas:** `GigManager.cs`, `DevTuning.cs` y `DevTuningTab.cs` son también de ECON-3. Si ECON-3b los ha tocado después de `cbd56d8`, el commit va por hunks. No son de ETEREA-2: `Assets/Settings/Gig/GigDevSettings.asset` y `Docs/reference/ideas/2026-12-01_hub_worlds_wrapped.html`.

## Avisos del log, sin investigar (no son de esta sesión)

- `Drew '…' but card GameObject is inactive (ParentActive=False)` en cada robo de inicio de turno: sale también sin Abucheo.
- `LABEL MISS ch=2 track=4` durante el loop del Gran Final cuando la voz cambia de canal.
- Nombres que faltan en el glosario en español: `zig_grito`, `zig_blues`, `zig_balada`, `dev_convince`, `test_ethereal`.
- `No clips for SensorySfxType.RewardOpened`.
