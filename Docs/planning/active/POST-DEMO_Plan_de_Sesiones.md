# Después de la demo: plan por sesiones (BORRADOR)

**Estado:** borrador del 2026-11-12 (al día con D-PLAN-7..21), propuesto por el agente a pedido de Claudio («después de la demo, seguir
con un plan bien definido en sesiones, incluyendo las ideas y tareas pendientes»). **No está aceptado**:
lo cierran D-PLAN-19 y la revisión tras la demo. Hasta el 11-dic manda `DEMO-1211_Plan_de_Sesiones.md`.

**Cómo funciona.**
- Todo lo que no entre en la demo cae aquí, en su bloque, sin perderse. Una idea nueva entra en un bloque, o en
  «Sin bloque» si todavía no se sabe dónde.
- Cada sesión tiene un objetivo único y un «lo has logrado si…», como en el plan de la demo. Las sesiones de
  runtime llevan logs con su etiqueta y como máximo 3 smokes humanos.
- **Ritmo:** 3 sesiones por semana. Se elige el bloque por semanas (no se salta de bloque cada día) para no
  perder el hilo.
- **MidiGenPlay** sigue con su cola propia (`MidiGenPlay/Documentation~/planning/active/Sesiones_MidiGenPlay.md`)
  y su regla: una sesión de MidiGenPlay solo si esa semana se cumplieron las de ALWTTT. El bloque B de abajo
  es el lado de ALWTTT de esa línea.

## Bloque 0 · Escuchar la demo (semana del 14-dic)

| # | Sesión | Objetivo | Lo has logrado si… |
| --- | --- | --- | --- |
| P0 | **TRIAGE-DEMO** | Reunir el feedback de Discord y del correo, y la telemetría que manden los testers; clasificar en bloqueante / bloque / descartado | cada comentario tiene destino en este plan |
| P0b | **REPLAN** | Reordenar los bloques con lo aprendido y cerrar este borrador | el plan queda aceptado con fechas para las 4 semanas siguientes |

## Bloque A · Herramientas (multiplican cada prueba)

| # | Sesión | Objetivo | Origen |
| --- | --- | --- | --- |
| A1 | **DEV-TUNING-2** | Si el menú F5 no entró antes de la demo, hacerlo (registro de ajustes, guardar, valores por defecto); si entró, ampliar sus campos | `ideas/2026-11-12_menu_de_ajustes_dev.md` |
| A2 | **TOOLS-1: exportar y ampliar el JSON** | La lectura de gigs y enemigos desde JSON entra en S10 antes de la demo (D-PLAN-9 = B); aquí, el botón de exportar y lo que no haya llegado | `ideas/2026-11-12_herramientas_de_testeo_en_build.md` pasos 1–2 |
| A3 | **TOOLS-2: editor de enemigos y gigs en el juego** | Formularios en el panel de testeo | ídem, paso 3 |
| A4 | **ENSAYO-1: la sala de ensayo como taller** | Jugar cartas libremente, sin público, y oír las combinaciones; parte de `2 - Ship Interior`. Además (Claudio, 2026-11-14): **intercambiar las posiciones de la banda en el escenario** (quién va delante y quién atrás), guardado con la banda; es la D5 C de S7 | minuta 12-nov, punto 13; D-PLAN-13 |
| A5 | **TOOLS-3: cartas en JSON y su editor** | Formato JSON de cartas, importación y editor en el juego. **Ampliada (Claudio, 2026-11-30): taller de cartas en la web** para Matías y otros, con las opciones exactas del juego, exportar JSON, proponer lo que falte, mazos y, al final, cartas desde texto con LLM. El formato y la importación ya existen en el editor | ídem, paso 4; `ideas/2026-11-30_taller_de_cartas_web.md` |
| A7 | **EDITORES-1: ordenar y rediseñar las ventanas de editor** | (Claudio, 2026-12-01, en ETEREA-1.) Inventario de las 17 ventanas y las ~70 herramientas de menú: cuáles se usan, cuáles cumplieron su sesión (S5e, S9c, S10, S11, MUSICA-1c, WH-1, CARTAS-ARTE-1, ECON-2…) y se archivan en un submenú «Sesiones (hechas)». Rediseño del Card Editor: el catálogo carga al elegir el músico, sin pulsar «Load»; botón para abrir el catálogo y añadir una carta existente (hoy: el campo «Card Definition» + «Add», poco visible); quitar o plegar los bloques viejos (Generate with LLM, presets) | conversación ETEREA-1 |
| A6 | **TLM-2: telemetría y feedback remotos** | Que la build mande la telemetría y el feedback a un servidor (función de la web), con aviso de privacidad | minuta 12-nov, puntos 10–11 |

## Bloque B · Música y variedad (lado de ALWTTT)

| # | Sesión | Objetivo | Origen |
| --- | --- | --- | --- |
| B1 | **MUSICA-2: niveles armónicos en el juego** | `arrange()` del taller en C#, con semilla por jugada; subir de nivel una carta = un escalón | cola de MidiGenPlay, «Niveles armónicos en el motor»; memoria «las cartas son paletas» |
| B2 | **LASTLOOP-B** | Investigar si una carta jugada en el último loop puede entrar en la siguiente barra (segundo reproductor, como SONG-TAIL-1) | D-PLAN-14 B |
| B3 | **DUET-1: Doble Armonía Tier B** | El canto a dos voces con Pink Trombone, cada voz con su perfil (Claudio, 2026-11-13), y que la carta vuelva al mazo. Prototipo de oído en el Taller de melodías («Segunda voz»: relación como el juego o intervalo fijo, a la par / eco / coro, perfil propio). Hallazgo: la regla del juego (`NearestChordToneHarmonyStrategy`, 3–14 semitonos) cruza la melodía, unas veces por encima y otras por debajo; revisar junto con la condición de juego (hipótesis de la minuta). Va con F2–F3 de la voz de Zig (`reference/zig-voz-wrapped/`) | minuta 12-nov, punto 6 · taller-melodia |
| B4 | **CANCIONES-POR-GIG** | Canciones y loops por gig según el local y el público (hoy 3 × 3 para todos) | plan de la demo, «Deseos» |
| B6 | **INSP-LOOP: la carta que da Inspiración por loop** | Si no entró como recompensa del gig 2: llevarla al pool de recompensas y ajustar | D-PLAN-20 |
| B7 | **AUDIO-LOOP-2: loops a la hora exacta** | Tras S9b queda un hueco pequeño y ocasional entre loops: el siguiente arranca cuando se nota el final (sondeo por fotograma) y, si se jugó una carta, tras renderizar. Preparar el loop siguiente antes y lanzarlo a una hora fija. Medir antes con `gapMs` del log `[AUDIO-LOOP-1]`; si molesta en la demo, adelantar | `SSoT_Audio` §4.11 y §9; misma frontera que B2 |
| B8 | **METRICA-1: compases irregulares con sus grupos** | Canciones en 7/8, 10/8 (3+3+2+2) o 5/8 y 6/8 alternados, con acentos al inicio de cada grupo; paletas por local o carta que cambia la agrupación | `reference/ideas/2026-11-15_agrupacion_metrica.md`; motor en la cola de MidiGenPlay (`IDEA_agrupacion_metrica.md`, con MGP-METER-1) |
| B9 | **SOLOS-ARMONIZADOS: el 2.º solista armoniza al 1.º** | Con dos Finisher a la vez, el segundo solista va a rol Harmony (estrategia `NearestChordTone`) sobre el solo del primero en vez de una segunda Melody independiente. En ALWTTT es poco código (`BonusSoloRolePreference` por orden de solista); antes, comprobar en MidiGenPlay qué Melody sigue la Harmony cuando hay dos y el cruce de voces de DUET-1. Va con B3 | Claudio, MUSICA-1 2026-11-20 |
| B10 | ~~**MUSICA-1b (si no entra antes del 27-nov)**~~ ✓ entró antes de la demo (MUSICA-1b 22-nov, MUSICA-1c 23-nov; lo que quedó, en B11–B14) | Lo que quedó de MUSICA-1: encender carta a carta, fila del Banco y A/B de `articulationSchedule`, pasada por el mazo de la demo | `ARRANQUE_MUSICA-1b.md` |
| B11 | **MEL-PALETTE-1: paleta de melodía con niveles (prioritaria, D11 de MUSICA-1c)** | Como la del bajo: cada carta de melodía con variantes (figura, forma, ajustes) por nivel, sorteadas por canción. Con ella, Rise Up con varias formas de subir (zigzag, saltos, octavas) | `ideas/2026-11-22_musica-1c_ideas_de_claudio.md` §2; cola de MidiGenPlay |
| B12 | **VOZ-ESTADO: «Borracho», «Ido», «Desorientado»** | Un estado que cambia la voz de Zig a ese estilo (override de la paleta de voz del cantante); Borracho ya existe | `ideas/2026-11-23_ziggy_cartas_vs_motor.md` |
| B13 | **VOZ-2b: estilos nuevos** | Susurro, Canto de garganta, Nasal y Yodel (perillas nuevas) y sílabas latinas del Canto llano | `ideas/2026-11-23_ziggy_cartas_vs_motor.md` |
| B14 | **Resto de MUSICA-1c** | Tempo por carta (la mayoría sin BPM, reparto por defecto con pesos, etiqueta [BPM] en la carta), «Me gustó esta canción», solo de bajo cuando el bajo destaca, ajustes de melodía en el Banco de cartas (A/B de un mismo ajuste) | `ideas/2026-11-22_musica-1c_ideas_de_claudio.md` §1, §3, §4 |
| B5 | **INTERACCIONES-1** | Convencidos que cantan, «boooring» entre loops | plan de la demo, «Deseos» (REPLAN-ART D3) |
| — | Cola de MidiGenPlay | Comping y melodía siguen los acentos, orden de entrada, transiciones, «Nervioso», galope, narrador musical | `Sesiones_MidiGenPlay.md` |

**Voz (VOZ-3, 2026-11-16):** abaratar el motor del cantante (síntesis a 24 kHz, `float` + Burst en el tracto, no calcular en silencio; hoy 8–9 % con IL2CPP); catálogo de modos de voz con buscador en el taller (`reference/ideas/2026-11-16_catalogo_modos_de_voz.md`); consumidores de las perillas en vivo (el Stress cierra la garganta); qué carta lleva qué paleta de voz, con Matías (D5).

## Bloque C · Diseño del combate

| # | Sesión | Objetivo | Origen |
| --- | --- | --- | --- |
| C1 | **PUB-SHIELD-1** | Si no llegó antes de la demo (D-PLAN-11 = B, orden 9): público con escudo | D-PLAN-11 |
| C2 | **COMBOS-2** | Combos que se desbloquean con la relación entre músicos (sala chill). Además (S10, 26-nov): combos de **tres** músicos, para que casi siempre se gatille «algo» (hoy, con ritmo + bajo + acordes sonando, entrar la voz da solo ¡Toda la banda!); y combos que **se mejoran** durante la partida, al estilo de las manos de *Balatro* | `ideas/2026-11-05_combos_de_banda.md`; playtest S10 |
| C3 | **CARTAS-MATIAS** | Las cartas nuevas de Matías que piden mecánica nueva | pedido #15 |
| C4 | **READ-ROOM-2** | Rediseñar Read the Room (o retirarla): que no quede obsoleta al conocer los gustos | minuta 12-nov, punto 4 |
| C5 | **NERVIOSO-1** | Qué deja el colapso a largo plazo: «Nervioso» con notas falsas | `ideas/2026-11-11_nervioso.md`, D9 |
| C6 | **OLEADAS-1** | Repertorio de gigs por oleadas (un gig por mecánica, luego mezclas) | `ideas/2026-11-11_oleadas_y_repertorio_de_gigs.md` |
| C7 | **SIBI-COLMENA** | La interacción única de la Reina con Sibi («anularlo» o «llamarlo a la colmena») | ARRANQUE S9, D3 «Después» |
| C8 | **GUSTOS-2** | Público con gustos que den uso a cada carta: uno que prefiere la música triste o la alegre (Wormus Mayor y Menor por fin importan); uno al que le gusta la rápida y NO la lenta; las larvas de la Reina que se «duermen» con música lenta y no hacen daño | playtest S10 (26-nov) |
| C9 | **RAYAS-HABLA** | Rayas adora el bajo y lo dice en voz alta: lo pide cuando no suena y lo celebra cuando entra (primer público que comenta la canción) | playtest S10 (26-nov) |
| C10 | **IDENTIDAD-CARTAS** | Que cada carta se distinga al jugarla (D17 de S10): efecto al jugarla, economía, figura musical en MidiGenPlay. Levántate ya cautiva al Alto (S10, D16 = A) | S10, D17 |
| C12 | **PUB-CLICK-1** | Idea de Claudio (S11, 26-nov): durante la canción se le puede hacer clic a un miembro del público una vez por loop, **a tempo con el primer tiempo del loop**; cada miembro con su efecto (+Hype u otro), y el jugador elige a cuál activar en cada loop. Variante: los músicos sueltan **notas como burbujas** que el jugador revienta con el ratón. Opcional al principio. Falta pensar el efecto y el coste | S11, playtest del Megáfono |
| C13 | **CAPA-DEL-PUBLICO** | Idea de Claudio y Matías (S11, 26-nov): el público convencido **se suma a la canción** con una capa propia. Primer caso: el Dormilón da cabezazos al suelo (animación de pocos frames, la hace Matías) y añade un tambor a tempo. Toca la frontera con MidiGenPlay (una pista extra en vivo) | S11 |
| C14 | **LOOP-TIMERS-1** | Idea de Claudio (S11, 28-nov, D24): más habilidades y efectos con retraso medido en loops, para que la canción sea el momento en que pasan cosas. La base ya está (estados con `EndOfLoop`, cuenta atrás en el icono; primer uso, el Bumerán de Pogo). Falta: habilidades del público que se lancen durante la canción (hoy solo actúan en su turno), un planificador de acciones retrasadas, y contenido: Trompa que inhala 1 de Inspiración por loop si no le gusta la canción, el Dormilón que despierta en el primer loop con la banda entera, carta «Crescendo» (+Vibe en el loop N si sigue sonando), estados que duran N loops. Con 2 loops por canción, los retrasos largos cuentan en loops del gig | S11, D24 |
| C11 | **DUO-1** | El juego no está pensado para el Dúo (smoke 2 de S10, 26-nov): con dos músicos, cada pareja que entra completa «¡Toda la banda!» casi todos los loops; y sobran cartas (la mano llega a 8). Revisar robo, tope de mano y combos por tamaño de banda | smoke 2 S10 |

| C15 | **RESPUESTAS-1** | Idea de Matías (29-nov): respuestas con consecuencias. Una carta muy buena del cantante provoca que alguien del público tape a los de más atrás; gritos que interrumpen en medio del turno de la banda. Va con C14 | `reference/reuniones/2026-11-29_matias_build_0.11.1.md` |
| C16 | **JAM-1** | Idea de Claudio y Matías (29-nov): quitar el límite de canciones («jam infinita»: te quedas hasta conquistar al público), con el público actuando entre loops o entre canciones. F5 ya tiene «sin límite de canciones» para probarlo. Va con «la canción hasta el Finisher» (`ideas/2026-11-19_cancion_hasta_el_finisher.md`), que puede adelantarse al 7-dic detrás de un ajuste (D40 del replan del 29-nov) | ídem |
| C17 | **GIGS-RESTO** | Los gigs de Matías que no entraron antes de la prueba: La fila de los raros, El Vinilo y Casa encantada si no entró | replan del 29-nov |

Notas del 29-nov para sesiones que ya existen: **C2** (Matías: que algunos combos multipliquen en vez de
sumar); **C3** (Matías: cartas de composición verdes que den escudo e Inspiración, «gusano verde»); **C6**
(Matías: si ganas rápido al público, entran otros); **C10** (Claudio: color para «misma carta, sube de nivel»
frente a «otra carta», si no cupo en COMBOS-VER-1).

**Fechas (replan del 29-nov):** la prueba cerrada es el 11-dic y la apertura suave el 18-dic, así que el
Bloque 0 (escuchar la demo) se mueve a la semana del 14-dic para la prueba cerrada y a enero para la apertura.

## Bloque D · Mundo y contenido

| # | Sesión | Objetivo | Origen |
| --- | --- | --- | --- |
| D1 | **MAPA-2 + editor de giras** | Si no entró en la demo: la bifurcación y el editor | D-PLAN-6, `ideas/2026-11-12_bifurcacion_y_editor_de_giras.md` |
| D2 | **DORMITORIO-2** | El panel del dormitorio de Matías por piezas | pedido #11 |
| D3 | **CHATARRERO-1** | La tienda que «abre el show» y la mejora inicial (pantalla del bicho en el foco) | plan de la demo, «Deseos» |
| D4 | **POSES-1** | Poses por estado y por habilidad para todo el público | pedido #12 |
| D5 | **SALAS-1** | Las salas que falten (cocina, jardín, baño) cuando llegue el arte | pedido #7 |
| D7 | **CARTAS-ARTE-2** | CARTAS-ARTE-1 entró (2026-11-17). Queda: la vista de clic derecho con la cara nueva; el Voltaje en la cara y cobrado (D2 = B); los marcos y las ilustraciones que lleguen de Matías (pedidos #18–#20); el coste de dos cifras que roza la placa del Finisher | D-PLAN-21 |
| D6 | **FUENTE-1** | La fuente completa dibujada de Matías | pedido #17 |

## Bloque E · Motor reutilizable

| # | Sesión | Objetivo | Origen |
| --- | --- | --- | --- |
| E1 | **GAMEKIT-0: inventario** | Qué clases de ALWTTT no dependen de música ni cartas | `ideas/2026-11-12_motor_reutilizable.md` |
| E2 | **GAMEKIT-1** | Sacar las primeras piezas (bus de eventos, Dev Mode con ajustes, telemetría) a un paquete local, cuando arranque un segundo juego que las use | ídem; D-PLAN-18 |

## Bloque F · Deuda

- `vendedor.png` duplicado; `nave espacial.png` (31 MB) en `Resources/`; `CohesionPipsView` duplica `GigCanvas.SetCohesion`.
- F-TIP-7 (fichas apiladas en el tutorial); iconos de objetivo con contorno en lugar del disco.
- *Company Name* de Unity («DefaultCompany»); separar build de testers y build pública.
- La barra de loops con ancho fijo: al añadir loops, que se estrechen las divisiones en lugar de alargarse la barra (playtest S10, 26-nov).
- Ideas sin bloque todavía: nombres de salas siempre visibles (si M6 lo pide); colocar la banda a mano (D5 C).

## Orden recomendado (✦ IA)

0 → A (A1, A2, A4) → B1 → C (C1, C3, C4) → D, con E solo cuando haya un segundo juego. Las herramientas van
primero porque abaratan todo lo demás: con el menú F5 y los gigs en JSON, Matías puede probar balance y
contenido sin esperar a una sesión de código.

## Añadido el 2026-11-30 (BALANCE-1b): estilos, niveles y combos mejorables

Detalle en `reference/ideas/2026-11-30_estilos_niveles_y_protagonismo.md`. Sin sesión asignada todavía.

- **Estilos por color** (Pop, Rock, Funk, Jazz; Metal/Dark dentro de Rock): nombres definitivos, gustos del público por estilo y
  decidir si sustituyen a los moods. La primera rebanada (color y etiqueta) es ESTILOS-0, en la demo.
- **Niveles de carta = protagonismo**, mostrados con los focos de arriba. Referencia para la parte visual (2026-12-01): la lista
  de nueve reglas de foco del *blocking* en `reference/ideas/2026-12-capturas.md` (paso al frente, los demás miran al protagonista).
- **Las 15 manos con nombre y nivel**, mejorables como en *Balatro*; niveles de pareja por relación entre músicos (C2).
- **Breaks:** una carta calla a un músico un loop y su vuelta cuenta como entrada.
- **Pogo** (S11b): salió del 0.11.2 por D51 = A.

## Añadido el 2026-12-01 (ETEREA-1): la cara de la carta y el detalle

Sin sesión asignada todavía; encaja con A7 (EDITORES-1) o con una sesión de UI de cartas.

- **D6 = B: efectos en iconos.** Cada efecto en la cara como glifo + número («+2 [estrés] banda · +1 [vibe] ? · [robo]1»)
  y su explicación en el hover. Hoy (D6 = A) la cara dice solo «Si se desvanece: efecto extra» y la lista va al hover.
  Necesita glifos de efecto y de objetivo (estrés, vibe, robo, toda la banda, al azar): pedido de arte a Matías.
- **El detalle (clic derecho) con la cara real de la carta.** Hoy usa el layout antiguo de M1.10: la palabra clave
  sale como título suelto y la carta sin marco.
- **El glifo de Ethereal (`kw_ethereal`) se ve como un cuadrado vacío** en la cara y en el hover.

## Añadido el 2026-12-01 (ETEREA-1): cartas que el público mete en tu mazo

ETEREA-1 deja hecho Ethereal (se desvanece al acabar la canción, con efectos al desvanecerse). Es la base de esto.

**Estado (2026-12-01):** ETEREA-2 **hecha** (Injugable, acción de público `AddCardToDeck`, Abucheo de El jefe; `SSoT_Card_System` §3.3.5). Siguen, por orden:

1. **DESCARTE-1 · descartar y agotar cartas de la mano** (`ARRANQUE_DESCARTE-1.md`). Fase A, sin elegir (al azar, con filtro por palabra clave); fase B, elegir la carta (DESCARTE-2 si no cabe). Es la respuesta del jugador a las cartas del público y lo que da sentido a Injugable. Candidata a entrar antes del 11-dic solo en su fase A.
2. **ETEREA-3 · maldiciones** (alcance: la partida). Ver abajo. Después de la demo salvo decisión de Claudio.

Notas del playtest del 2026-12-01 (Claudio), sin sesión asignada:

- **Cartas de composición con efecto, al menos las de recompensa.** Ejemplos de Claudio: una de Sibi que da 3 de Compostura a un músico al azar cada loop que esté sonando; otra que sube el Flow. Necesita un efecto «por loop mientras suena» (hoy solo existe `AddInspirationPerLoop`) y su texto en la cara de composición. Candidata a CARTAS-EFECTO-1.
- **Previsión de Vibe con Indiferencia** (INDIF-1): hecha el mismo día (cuenta los cobros que quedan en la canción).
- **La carta de una habilidad, con Shift.** El tooltip de «¡BBUUU!» solo dice «Mete un Abucheo en tu mano»; con Shift debería salir la carta entera al lado (Monster Train). Va con la sesión de tooltips o con DESCARTE-2.
- **FOCO-1 · que no se pierda lo que pasa a la vez** (Claudio, 2026-12-01: «con tanto enfoque, se pierde todo lo que ocurre en ese momento»). Cola de presentación con prioridad (un protagonista cada vez, como la cola de acciones de *Slay the Spire*), reglas de cuándo hay zoom (hoy: convencido, colapso, Gran Final y golpe de carta etérea; en una partida se descartaron tres por solaparse), y marcas persistentes para los estados (KO, Indiferencia) en lugar de textos flotantes. Parche ya hecho: los textos de KO esperan a que acabe el zoom. Va con `reference/ideas/2026-12-01_comunicacion_visual_y_sonora.md` y `Design_Sensory_Contract_v0_1.md`.
- **SFX por personaje.** No hay lista de qué sonidos necesita cada personaje: existen perfiles solo para Kid y Cool Dude (`Resources/Data/Characters/Audience/Sxf Profiles/`) y la auditoría del banco (`SoundBankSO ▸ Audit SFX Coverage`). Hacer el listado (por personaje: ataque, habilidad, convencido, colapso, golpe recibido, bloqueo) como pedido para el equipo de música.
- **Rayas y Abucheo:** la habilidad se pensó primero para Rayas; si se quiere un espectador de gig 1 que meta cartas, la acción `AddCardToDeck` ya sirve para cualquiera.

Texto original del pedido:

- **ETEREA-2 · cartas de estado del público (alcance: un gig).** Un grito o una acción del público mete una carta en tu
  mano o en tu mazo («Abucheo», «Petición»…). Como *Dazed* o *Wound* de *Slay the Spire*: ocupan sitio y se van al acabar el gig.
  Necesita: palabra clave **Unplayable** (no existe), un efecto de público «añadir carta» (a mano, a robo o a descarte),
  limpieza al terminar el gig y el texto. Varias pueden ser Ethereal con un efecto al desvanecerse que castiga.
- **Maldiciones (alcance: la partida).** Cartas que se quedan en tu mazo entre gigs (perder un gig, un evento del mapa):
  injugables o con coste, que estorban hasta que las quitas. Necesita además una forma de quitarlas (la nave, una tienda o
  un evento) y que el mazo de la partida las guarde. Va después de ETEREA-2.

## Añadido el 2026-12-01 (ETEREA-1): la mano se atasca

**Lo que se vio (playtest de Claudio, 2026-12-01, dos gigs de Ranas y Rayas):** al empezar cada canción la mano está llena (hasta
8), pero durante la canción solo entra una carta al Tocar y una por loop, y se juegan 3–4 por loop: a mitad de canción quedan 2–3.
Además, los remates (Finishers) se quedan en la mano de canción en canción: en el primer gig, Gran Final, Ondas Psíquicas y
Redoble Final ocuparon 3 de 5 huecos hasta el final. Sensación de Claudio: «me faltaban cartas a veces» y «al inicio tengo muchas».

- **Para ECON-3 / BALANCE:** el ritmo de robo dentro de la canción frente a lo que se juega. Medirlo con la telemetría (jugadas
  por loop, tamaño de mano por loop) antes de tocar números.
- **Remate etéreo (idea de Claudio, «fantástica idea… la diseñamos»).** Un remate que, si no lo juegas en esta canción, se
  desvanece: deja de ocupar sitio y, con un efecto al desvanecerse, da algo a cambio (p. ej. un poco de Vibe o robar). Desatasca la
  mano por diseño en vez de por números, y premia jugarlo en su canción. Preguntas: ¿todos los remates o solo algunos?; ¿qué da al
  desvanecerse sin que compita con jugarlo?; ¿cómo se lee en la cara? Sesión de diseño propia, con la telemetría de arriba.

## Añadido el 2026-12-01 (ETEREA-1): el taller de cartas fuera de claude.ai y en la build

- ✅ **Hecho el 2026-12-01, antes de lo previsto** (subido a la web en `56f97e3`; guarda en el navegador). **D8 = A · TALLER-WEB-1: copia estática del taller en `/privado/taller-cartas/` de la web** (proyecto `web/claudiobustamante-site`,
  como «Cómo nacieron los árboles»): `index.html` + `opciones.json` (~1,6 MB). Diseñar, vista previa y exportar/importar JSON;
  **no guarda ni comparte** (eso sigue en claude.ai, base de datos con Matías). Después de la prueba cerrada. La opción B (guardar
  con KV/D1 detrás de Access, Matías dentro de Access) solo si claude.ai falla de verdad. Push a `main` publica: OK de Claudio.
- **D9 = A · CARTAS-JSON-RUNTIME-1: cargar cartas JSON en la build de desarrollo**, para que Matías pruebe una carta sin Unity.
  Solo acción: un constructor de cartas en runtime **compartido con el importador del editor** (una sola validación), carpeta
  `Cartas/` junto a `Gigs/` (precedente `S11GigJson`), cartas a la mano al empezar el gig por la vía de `DevGiveTestCards`, solo con
  `ALWTTT_DEV`. Sprites por `Resources.Load`; las subidas del disco no. Las de composición (estilos de MidiGenPlay) son una
  segunda sesión. Después del 11-dic.
- ✅ **Hecha el 2026-12-01:** https://claude.ai/artifact/3UtR4UzxRJKqm8tEA7HHYf (18 diapositivas, capturas reales; falta compartirla con Matías). **Presentación «Cómo usar el taller»** (para Matías): buscar en el catálogo, crear carta, tipos, músico/sonido/coste, efectos y
  objetivos, Etérea, ilustración, vista previa, guardar/JSON, importar en Unity, mazos y peticiones. Capturas reales (lista de
  ~8 que hace Claudio). Con el taller ya limpio (v16).
