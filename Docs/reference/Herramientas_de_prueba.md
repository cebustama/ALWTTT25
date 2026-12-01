# Herramientas de prueba — ALWTTT + MidiGenPlay

Mapa corto de **todo lo que sirve para probar**, en los dos proyectos, para diseñar pruebas bien.
No es autoridad: manda cada SSoT enlazado (y el código). Verificado en código y docs el 2026-11-28 (claves de WH-1d añadidas el 2026-11-29).
«(sin verificar)» = no lo comprobé.

Rutas cortas: `ALW` = `D:\Projects\ALWTTT25`, `MGP` = `D:\Projects\MidiGenPlay\MidiGenPlay`.

---

## 1. Oír música sin jugar

### Card Bench (Banco de cartas)

| Campo | Detalle |
|---|---|
| Menú | `ALWTTT/Card Bench` (los docs lo llaman «ALWTTT ▸ Banco de cartas») |
| Código | `ALW/Assets/Scripts/Music/Editor/CardBench/CardBenchWindow.cs` (+ `CardBenchModel.cs`) |
| Qué prueba | Una combinación de cartas con **la misma cadena que el gig**: cartas → modelo → `SongConfigBuilder.FromModel` → `MidiMusicManager.RenderSinglePart`. Fuera de Play. **Solo la parte A, el primer loop.** |
| Qué controlas | Dos columnas **A/B**: semilla, BPM (0 = el de la semilla), formación, cartas en orden y quién toca cada una; por carta: patrón, progresión, Chord Expression, Arpeggio Rate, schedule, líneas (WH-1a), ritmo armónico (WH-1b; preparación y swing, WH-1d), cómo marca la batería el plan (WH-1d, categoría «Harmonic Rhythm» de la carta de ritmo), Accent Follow y su bloque, instrumento. Solo de batería (forma, variante, half-time). Mazo JSON (formato DEV-HAND-1) o el de `GigDevSettings`. «B uses A's seed», metrónomo, paleta/mezcla/glosario. |
| Qué produce | Reproducción en el editor (Maestro), «⇄ Toggle A/B», **▶ with voice** (Zig cantando, render offline), **.wav** (solo la voz), **Export .mid** (`bench_<id>_s<seed>_<hash>.mid`), hash y notas por pista, tabla de batería, log `[CardBench]`, `[MUSICA-1] Bench`, `[VOZ-3] Bench`. |
| Paridad | «Compare with gig dump…»: compara byte a byte con un `.mid` de `persistentDataPath/MidiDumps/` → IDENTICAL o DIFFERENT con el diff. Verificado IDÉNTICO por Claudio (MGP-BENCH-1, semilla 12345). |
| Automatizable | A medias: **recetas** por portapapeles («📥 Paste recipe»), 📋 por pista (copia la receta de lo oído, `Recipe()`) y la **batería de pruebas** (abajo), que carga las dos columnas y renderiza sola. No hay batchmode; hay que escuchar. |
| Docs | `ALW/Docs/systems/SSoT_Editor_Authoring_Tools.md` §24 (voz) y §25 (recetas); `MGP/Documentation~/CURRENT_STATE.md` (MGP-BENCH-1); `MGP/Documentation~/reference/receta-pruebas-de-oido.md` §«Segunda fase» |

**Claves de receta que acepta `PasteRecipe`** (comprobadas en el código). Una línea por tipo, `#` = comentario,
una línea que empieza con `clave=` continúa la anterior. Todo es solo para ese render: las cartas no se tocan.

| Línea | Claves |
|---|---|
| `clear` | (sin claves) vacía la columna: cartas, formación, BPM |
| `bench` | `seed=` · `bpm=` · `conn=cards\|0\|1\|2\|3` (MGP-BAND-CONNECTION-1, 2026-12-01: nivel de conexión de voz y bajo en ese render, por encima de las cartas; 0 independientes, 1 se escuchan, 2 conversación con frases propias, 3 eco; también es el desplegable «Connection» de la columna) · `pattern=<DrumPatternData>` (o `-`) · `progression=<ChordProgressionData>` (o `-`) · `card=` (para `pattern`) |
| `melody` | `card=` (def. `starter_rise_up`; con claves `fig…` y sin `card=`, def. `TEST_MelodyFigure`) · `who=` (def. Ziggy; `_` = espacio) · **figura (MEL-FIG-BENCH, 2026-11-30):** `fig.<campo>=<valor>` para cualquier campo de `MelodyFigurePlanner.Settings` con su nombre de C# (`figure`, `up`, `down`, `range`, `direction`, `atTop`, `rhythm`, `density`, `syncopation`, `rests`, `swing`, `variation`, `postLeap`, `chordOnStrong`, `cadence`, `repeat`, `crescendo`, `signature`, `phraseBars`, `period`, `pedal`, `form`, `motifBars`, `climax`, `randomFigure`, `holds`, `slides`, `blueNotes`, `rise`) · `figseed=N` (`figureSeed`) · `figvary=0\|1` (`figureVaryPerSong`) · `figbase=card\|defaults` (parte de los valores de la carta o de los por defecto del taller, `new Settings()`) · **escucha (V7, 2026-11-30):** `listen=on\|off` (`MelodyListenSettings.mode`) y `lis.<campo>=<valor>` para cualquier campo de `MelodyListenSettings` (`threshold`, `breatheInFills`, `breatheChance`, `landAfterFill`, `magnet`, `holdOnCrash`, `anticipateKick=Off\|All\|Half`, `dodgeSnare`, `pushWithBand=Off\|Push\|PushLeadBreath`, `pushAttack=0..40` y `pushBreath` (V7x: ataque de la nota empujada), `bandHits=Ignore\|Avoid\|Double\|DoubleTurn`, `shortUnison`, `turnsWithBass`; `reinforce` se borró en V7x); parten del bloque de la carta |
| `chords` | `card=` (def. TEST_Chords) · `who=` (def. Sibi) · `expr` · `rate` · `sched` · `phrase` (≥2) · `every` (≥1) · `inst` · `lines=off\|on\|top\|double\|seconds\|root\|low\|card` (`noseconds` = `on`) · `push=off\|8\|16\|swing` · `restrike=on\|off` · `breath=off\|16\|8` · `pushdens=0..1` · `lead=off\|a\|b\|c` · `leadevery=1\|2` (WH-1d) |
| `bass` | `card=` (def. TEST_Bass) · `who=` (def. Conito) · `expr` · `sched` · `phrase` · `every` · `inst` · `tone` · `pstyle` · `ptech` · `psnare` · `pdead` · `pseed` · `variant` · `hrfollow=on\|off` · **el bajo responde (V7x, 2026-12-01):** `ans.<campo>=<valor>` para cualquier campo de `BassAnswerSettings` (`mode=On\|Off`, `phrase=Arch\|Walk\|Phrases\|Echo`, `length=BothBars\|FirstBar`, `octave=Same\|Up\|SecondBarUp`, `fills=Play\|Rest\|Pedal`, `velocity`; con `ptech=Slap` la respuesta en Phrases también va en slap); parten del bloque de la carta y solo actúan si la melodía lleva `lis.turnsWithBass=1`. La consola dice `[V7X-ANSWER] Bench:`; la fila «Answer (recipe)» tiene **clear** |
| `drums` (WH-1d) | `card=` (def. TEST_Rhythm) · `who=` (def. Robot C2; `_` = espacio) · `pattern=` · `kick=off\|move\|add` · `crash=off\|all\|alt\|phrase` · `hat=keep\|mute` · `snare=` · `openhat=` · `setup=` · `leadin=` (`on\|off`) · `fills=N` (fill cada N compases, solo este render) |
| `chords` y `bass` (bloque de escucha) | `mode` · `thr` · `max` · `stab` · `boost` · `cut` · `entry` · `close` · `fullChord` · `fullBoost` · `avoid` · `fill` · `lanes` |

`card` como valor (`push=card`, `lines=card`…) vuelve al de la carta. Una clave mal escrita sale como «⚠ not understood».
Una línea desconocida, como «⚠ unknown line».

**Figura de la melodía desde la receta** (para reproducir en el juego, con instrumentos reales y la voz de Zig, un caso
de una página de oído sin crear un asset por caso):

```
melody fig.figure=ZigZag fig.density=0.45 fig.syncopation=0.3 fig.swing=0 figseed=7 figvary=0 figbase=defaults
```

- Los ajustes van a una **copia** del `MelodyCardConfigSO` de la carta (como los demás ajustes del banco): el asset no se toca.
- Valores: números con punto decimal (InvariantCulture); booleanos `1|0|true|false|on|off`; enums por nombre
  (`ZigZag`, sin distinguir mayúsculas) o por número (`fig.figure=1`). Un campo desconocido o un valor que no se lee sale
  en el log como «⚠ not understood» y se ignora; el resto se aplica.
- Cada línea `melody` **sustituye** los ajustes de figura anteriores (una línea `melody` sin claves `fig…` vuelve a la carta).
- **Escucha (V7):** `melody card=zig_grito listen=on lis.bandHits=Double lis.shortUnison=1` enciende «Listen to the band»
  en la copia. Para una prueba de un solo comportamiento, escribe **todas** las claves `lis.` (los valores por defecto
  del bloque encendido son respirar en el fill, empujar y dejar hueco); así lo hace `build_juego.py` de V7. La escucha
  solo actúa en modo figura; la consola dice `[V7-LISTEN] Bench:` con lo aplicado. La fila «Figure (recipe)» muestra
  también los `lis.`, y **clear** los quita.
  La carta los muestra en una fila «Figure (recipe): …» con un botón **clear**.
- Si la carta está en modo Procedural, el render la pasa a Figure (aviso en la lista del render). Si tiene
  `patternOverride`, ese patrón gana y la figura no se oye (aviso). El modo figura solo actúa en 4/4.
- Caché: el banco no usa la caché de stems (`RenderSinglePart` sin hashes y un `MidiMusicManager` nuevo en cada render),
  así que dos recetas con distinta figura nunca comparten stem. En el gig la clave usa `GetInstanceID()` del bundle.

**Batería de pruebas** (sección plegable «Test battery», arriba de todo; código en `CardBenchBattery.cs`, clase parcial
de la ventana). Carga un JSON de pruebas A/B que genera MidiGenPlay. Primer uso real: WH-1d (2026-11-30, `MidiGenPlay/Documentation~/research/2026-11-28-wh1d-pruebas/juego.json`, 21 pruebas, sin problemas). La de V7 (melodía que escucha, 15 pruebas con las cartas de Zig): `…/2026-11-30-v7-pruebas/juego.json`, de `build_juego.py`. La de V7x (el bajo responde, ataque en los empujes y propuesta de cada carta de Zig; más la tanda 2: eco, nota fija bajo el fill, octava partida, slap; 27 pruebas): `…/2026-12-01-v7x-pruebas/juego.json`:

```json
{ "id": "WH1B-JUEGO", "title": "WH-1b · Harmonic rhythm in game",
  "setup":  [ { "label": "Prepare WH-1b test material", "menu": "ALWTTT/Sesiones/WH-1b ▸ …" } ],
  "before": [ "líneas de checklist" ],
  "tests":  [ { "n": 1, "group": "The push", "title": "Semitone", "case": "A",
                "listen": "qué escuchar (admite **negrita**)", "a": "clear\nbench …", "b": "clear\nbench …" } ] }
```

- **Load battery…** elige el archivo (recuerda la ruta en EditorPrefs y lo recarga al abrir la ventana).
  «Run setup: …» lanza cada `menu` con `EditorApplication.ExecuteMenuItem` (aviso en el log si falla); debajo, la
  checklist `before`.
- **◀ Prev / Next ▶**, un desplegable para saltar a cualquier prueba (con su marca) y **↻** para reaplicar.
  PageDown / PageUp hacen lo mismo con la ventana enfocada (fuera de un campo de texto). Cambiar de prueba aplica la
  receta `a` a la columna A y `b` a la B con el mismo `PasteRecipe` del portapapeles (mismo log «Recipe applied: …»).
- **Auto-render** (por defecto sí, se recuerda): tras aplicar, renderiza las dos columnas por el camino de «Render
  both». No reproduce solo. Sin auto-render, los resultados anteriores se borran.
- «What to listen for» muestra `listen`. **Veredicto** ✓ ~ ✗ (pulsar el activo lo quita) y una nota de una línea. Al cambiar de prueba, el campo de la nota suelta el foco para mostrar la nota de la prueba nueva (arreglado el 2026-11-30).
- Los veredictos se guardan al cambiar en `<nombre de la batería>.results.json`, junto a la batería (sobrevive a
  recargas y reinicios; si su `id` no coincide con el de la batería, se empieza de cero). «N/M answered».
- **Copy results** copia el mismo bloque que las páginas HTML: la primera línea es el `id`; después, una por prueba,
  `n <✓|~|✗|·> título — nota` (sin « — nota» si está vacía; `·` = sin responder). **Clear results** pide confirmación.

### Otras herramientas de oído

| Herramienta | Menú · código | Qué prueba | Produce | Automatizable | Docs |
|---|---|---|---|---|---|
| Composition Smoke | `MidiGenPlay/Smoke/Composition Smoke (multi-track → .mid)` · `MGP/Editor/CompositionSmokeWindow.cs` | Canción multipista con el pipeline del paquete, **sin ALWTTT** (sin cartas ni gig). BPM y semilla explícitos | `.mid` | No (ventana) | Sin gobernar a propósito (D-SMOKE-DOC-1=A), `SSoT_Authoring_Tools.md` §F |
| Chord Progression Editor | `MidiGenPlay/Chord Progression Editor...` · `ChordProgressionEditorWindow.cs` | Parseo Roman → acordes concretos | Vista previa en rejilla (texto), import desde portapapeles/MIDI | No | `SSoT_Authoring_Tools.md` §3.A |
| Bassline Card Editor | `MidiGenPlay/Bassline Card Editor...` · `BasslineCardEditorWindow.cs` | Configuración de cartas de bajo, con vista previa (sin verificar qué suena) | — | No | §3.A |
| Drum / Melody Pattern Editor | `MidiGenPlay/Drum Pattern Editor...`, `.../Melody Pattern Editor...` | Autoría de patrones (DSL de texto) | Avisos del parser | No. No encontré reproducción en la ventana | §3.A |
| Importadores de talleres | `MidiGenPlay/Bass/Import Bass Workshop Version…`, `Melody/Import Melody Workshop Version…`, `Rhythm/Import Pattern Library…` | Que lo hecho en los talleres web entra bien | Assets | Sí (tienen tests EditMode) | §3 |
| Importar estilo de voz | `ALWTTT/Voz/Importar estilo (TV1, TM1, JSON)` · `VoiceStyleImporterWindow.cs` | Voz del Taller de melodías → perfil + banco | Assets; «Oír en el Banco de cartas» | No | `SSoT_Editor_Authoring_Tools.md` §24 |
| Taller de cartas (web) y cartas de ejemplo (ETEREA-1, 2026-12-01) | https://claude.ai/artifact/GaQfmqdcmNWnznsWV14uFS · fuente `Docs/catalogo/taller/` · cartas `Assets/Dev/TestCards/ETEREA-1/` | Diseñar una carta (también Etérea y sus efectos al desvanecerse), ver cara y hover, exportar el JSON para el Card Editor; «ver cartas de prueba» abre las de ejemplo. Para probar una carta en un gig: ponerla en `GigDevSettings.testCards` (sale en la mano al empezar) | JSON; en el juego, `[ETEREA]` en consola y `fades` en la telemetría | No | `SSoT_Editor_Authoring_Tools.md` §27 |

---

## 2. Probar dentro del juego (Dev Mode)

Todo esto exige el define **`ALWTTT_DEV`**. Docs: `ALW/Docs/systems/SSoT_Dev_Mode.md`.

| Herramienta | Cómo se abre · código | Qué controlas / qué ves | Produce | Docs |
|---|---|---|---|---|
| Overlay de Dev Mode | **F12** · `DevMode/DevModeController.cs` | Pestañas: Infinite, Catalogue, Stats, Audio Mix, Composition, Inspiración, Ajustes | — | §3 |
| Infinite | F12 ▸ Infinite | Turnos infinitos, reset de público convencido | — | §4 |
| Catalogue | F12 ▸ Catalogue · `DevCardCatalogueTab.cs` | Meter cualquier carta en la mano | — | §11 |
| Stats | F12 ▸ Stats · `DevStatsTab.cs` | Editar Hype, Inspiración, Cohesión, Flow, Stress, Vibe; Breakdown; estados | Victorias/derrotas de la sesión | §12–15 |
| Audio Mix | F12 ▸ Audio Mix · `DevAudioMixTab.cs` | Volumen global, por músico, SFX (en editor guarda en `AudioMixSettingsSO`) | — | (cabecera del código) |
| Composition | F12 ▸ Composition · `DevCompositionDebugTab.cs` | Log por pista (intención vs resuelto, `*`), **semilla fijada**, loop infinito, forzar patrón / progresión / instrumento / tonalidad / BPM / articulación, tocar una carta (R2a) | Texto en pantalla | §18 |
| Inspiración | F12 ▸ Inspiración · `DevInspirationRulesTab.cs` | Reglas de ECON-2, en vivo y en build (PlayerPrefs) | Log `[ECON-2]` | §21 |
| Ajustes | **F5** · `DevTuningTab.cs` | Variables de gameplay (p. ej. compases por loop). Grupo **Balance** (BAL-1, 2026-11-30): vida del público en % (`publico.vida`), Hype al empezar cada canción (`hype.inicio`) y multiplicador de la Vibe de los Finishers (`finisher.vibe`); logs `[BAL-1]`. El texto de la carta Finisher sigue mostrando el valor del asset. **ECON-3 (2026-12-01):** tope del Big Num (`bignum.tope`, 10–60; el Hype máximo escala con él) y botón **Perfil «Matías»** arriba de la pestaña (siete ajustes de un golpe, sin guardar; log `[ECON-3] Perfil «Matías» aplicado`); **combos como manos (D57):** base del trío y de la banda, lo que suma cada nivel, y el grupo «Niveles de combo» con un nivel 1–10 por combo (`combo.nivel.<id>`, ids en `ComboHands.cs`), para probar builds; log `[ECON-3] Combo cobrado: …`; **grupo «Solos» (D40):** interruptor «Cada Solo añade un loop» (`solo.alarga`, apagado de fábrica) y su límite de loops extra (`solo.maxLoops`, 4); log `[ECON-3] Loop del solo: …` | — | §23–24 |
| Saltar canción | **F6** o botón | Avance rápido de la canción | — | §23 |
| GigDevSettings | Asset `GigDevSettingsSO` | **Semilla fijada** (recomendado), **mazo fijo JSON**, cartas TEST, volcado MIDI | Aviso al hacer build si algo sigue encendido | §20 |
| Cartas TEST | `ALWTTT/Dev/Create Test Cards` · `DevMode/Editor/DevTestCardsCreator.cs` | TEST_Chords, TEST_Bass, TEST_Rhythm… | Assets | §20.1 |

**Pruebas repetibles:** misma semilla + mismo mazo + misma banda + mismas cartas en el mismo orden y loop = mismo
sonido (MGP-REPRO-1, verificado por Claudio). El log dice el origen: `[Session] SongSeed=N (F12 pin | GigDevSettings pin | clock)`.

### Lo que el juego deja escrito

| Salida | Dónde | Cuándo | Docs |
|---|---|---|---|
| Volcado MIDI (`DevDumpMidi`) | `persistentDataPath/MidiDumps/<fecha>_<canción>_<clave>.mid` | Con `debugDumpMidi` en los ajustes del `MidiMusicManager` | `MidiMusicManager.cs` (no encontré sección propia en SSoT). Para leerlo: `MidiGenPlay/Tools~/midi_dump_scan.py <.mid> [--after N]` (notas por compás y pista, último evento = largo del loop, eventos desde el compás N; LOOP-COMPASES-1, 2026-11-28) |
| Log de composición | `ALW/DevTelemetry/composicion_<fecha>_<hora>.log` (build: `persistentDataPath`) | Cada loop: ▶ LOOP START / ■ LOOP END, avisos HUECO, VACÍO, CANAL MUDO | SSoT_Dev_Mode §22 |
| Telemetría de partidas | `ALW/DevTelemetry/gig_runs_<fecha>.jsonl` y `ultimo_gig.json` (build: `persistentDataPath`) | Una línea JSON por gig (elección de cartas, victorias). Desde BAL-1 (esquema v4), con `balance`: Big Num previsto y real por loop, combos, ★, Finishers y público al empezar y acabar cada canción. `ultimo_gig.json` se reescribe al cerrar cada canción, también si se abandona el gig. Desde ETEREA-1 (esquema v5), con `fades`: cada carta etérea que se desvaneció (id, canción, cuántos efectos al desvanecerse disparó); en `registro.csv`, columna `desvanecidas`. Desde ETEREA-2 (esquema v6), con `received`: cada carta que el público metió (id, canción, quién, destino `hand` / `draw` / `discard`); columna `recibidas`. Consola: `[ETEREA-2] carta del público: …`. Indicadores: `python Tools/telemetria/resumen.py` (último gig; `--hoy`, `--fecha`, `--carpeta`). Un indicador nuevo es una función en ese script, sin recompilar. Consola: líneas `[BAL-1]` por loop, por canción (con proyección «a este ritmo GANAS/PIERDES») y al acabar el gig | §17 |
| Registro acumulado de partidas (2026-11-30, ETEREA-1) | `ALW/Docs/telemetria/` (en git): `partidas.jsonl` (cada gig en bruto, sin duplicados), `registro.csv` (una fila por gig) y `REGISTRO.md` (por sesión y encuentro, últimos 20) | **Cada vez que se analiza telemetría:** `python Tools/telemetria/registro.py --sesion <BATCH>` registra los gigs nuevos de `DevTelemetry/` etiquetados con la sesión. `--etiquetar <prefijo UTC> <BATCH>` reetiqueta, `--carpeta … --origen matias` los de otra persona, `--comparar A B` da la diferencia por encuentro (% ganados, margen, loops). Sirve para medir el cambio real entre sesiones y ver regresiones. Métrica nueva = una entrada en `METRICAS`, que se recalcula para todo el histórico | cabecera de `registro.py` |
| Editor.log / consola | Log de Unity | Etiquetas útiles: `[CardBench]`, `[Session]`, `[ChordTrackComposer]`, `[BassTrackComposer]`, `[MelodyTrackComposer]`, `[SongOrchestrator]`, `[TonalityAudit]`, `[COMP-LOG-1]`, `[ECON-2]`, `[VOZ-3]`, `[MUSICA-1]` | §19 (niveles de log) |
| Filtro de logs | `ALWTTT/Logs ▸ Crear o abrir el filtro de logs` · `DevMode/LogFilter.cs` | Oculta categorías de `Debug.Log` (errores siempre pasan). **Ojo:** puede esconder la evidencia que buscas | (cabecera del código) |

---

## 3. Pruebas automáticas (EditMode)

| Suite | Dónde | Tamaño | Cómo se corre | Docs |
|---|---|---|---|---|
| MidiGenPlay | `MGP/Tests/Editor/` (asmdef `MidiGenPlay.Tests.Editor`) | 72 archivos `.cs`, ~957 `[Test]`/`[TestCase]` (conteo con grep) | Window ▸ General ▸ Test Runner ▸ EditMode, desde el proyecto ALWTTT (el paquete declara `testables`) | `MGP/Documentation~/reference/package/Tests_Authoring_HowTo.md` §5 |
| ALWTTT (LLM de cartas) | `ALW/Assets/Scripts/Cards/LLMAuthoring/Tests/` | 6 archivos, ~79 tests | Test Runner | (sin verificar SSoT) |

- **Ayudantes:** `Dbg1Fixtures` (en `SongOrchestratorKeyingTests.cs`; config, instrumento, progresión en memoria;
  lo usan ~10 archivos de bajo y paridad); `FakeLLMClient` en las dos suites (LLM sin red).
- **Cubren:** composers (acordes, bajo, melodía, batería), planificadores (líneas, ritmo armónico, walking, frases,
  modulación), parsers e importadores, **determinismo por semilla** (`SongOrchestratorSeedTests`,
  `MelodyTrackComposer_PatternDeterminismTests`), mezcla, paletas.
- **No cubren:** nada del gig de ALWTTT (cartas → modelo → render). Eso solo lo prueban el Card Bench y el Dev Mode.
- **Batchmode:** no encontré script de `-runTests` en ninguno de los dos proyectos. Se corre a mano.

### Arneses de diagnóstico (MidiGenPlay)

| Herramienta | Menú · código | Qué prueba | Produce | Docs |
|---|---|---|---|---|
| Tonality Matrix | `Tools/MidiGenPlay/Tonality Matrix` · `TonalityMatrixWindow.cs` + `TonalityMatrixRunner.cs` | Barrido: perfiles de tonalidad × {4/4, 6/8} × progresiones × combinaciones de pistas × walks × expresiones. Notas fuera de escala/acorde y `beliefDiv` (acorde que cree el composer ≠ acorde canónico) | CSV + resumen markdown en `persistentDataPath/TonalityMatrix/`; «Re-run cell (verbose)» | `SSoT_Authoring_Tools.md` §F |
| LLM Drum harness | `MidiGenPlay/Tools/Test LLM Drum Generation` · `DrumPatternLLMConsoleHarness.cs` | Generación de patrones por LLM (llamada real) | Consola `[LLM Harness]` | (sin verificar) |

---

## 4. Inventarios y volcados (comprobar datos)

| Herramienta | Menú | Produce | Docs |
|---|---|---|---|
| Composition Inventory | `ALWTTT/Dev/Composition Inventory` (`ALWTTT_DEV`) | Todos los assets de composición, salud, carta → bundle, progresiones en Roman; Print, Export JSON, Export All, Markdown | `SSoT_Editor_Authoring_Tools.md` §17 |
| Card Inventory | `ALWTTT/Cards/Card Inventory` | Print + Export JSON | §8 |
| Catálogos MGP | `MidiGenPlay/Drum Pattern Catalogue Wizard...`, `Chord Progression Catalogue Wizard...`, `MIDI Instrument Catalogue Wizard...` | Explorar; instrumentos a CSV | `SSoT_Authoring_Tools.md` §3.E |
| Textos | `ALWTTT/Text/Dump Card Text (EN/ES)`, `Tutorial/Validate catalog language parity`, `Game Text/Check symbol coverage` | Volcados y paridad de idiomas | §20 |
| Catálogo de público y gigs | `ALWTTT/Catálogo/Exportar público y gigs del juego` · `Editor/S11_CatalogoTool.cs` | JSON con todo el público y encuentros | (sin sección en SSoT) |
| Formulario de feedback | `ALWTTT/FEEDBACK-2/Comprobar formulario` | Comprobación del panel | §23.8 |

---

## 5. Material de prueba por script (patrón de sesión)

- Un script `ALW/Assets/Scripts/Editor/<Sesión>_<Tema>Tool.cs`, menú `ALWTTT/Sesiones/<sesión> ▸ …`.
- **Reejecutable:** crea o sobrescribe progresiones y patrones en `Assets/Dev/TestCards/<sesión>/`. Toca las cartas TEST
  solo lo imprescindible; se deshace con `git checkout`.
- Ejemplos: `WH1a_LineasTool.cs` (7 progresiones), `WH1b_RitmoArmonicoTool.cs` (ritmo armónico).
- Va con una **página de pruebas** (una ficha por prueba con receta A y B, qué escuchar, ✓ ~ ✗, «Copiar resultados»).
  Receta del formato: `MGP/Documentation~/reference/receta-pruebas-de-oido.md`.
- Otros scripts de sesión (S5e, S9c, S10, S11, MUSICA-1b/1c, ECON-2, ETEREA-2) preparan **datos**, no pruebas. ETEREA-2: `ALWTTT/Sesiones/ETEREA-2 ▸ Crear Abucheo y dárselo a El jefe` (carta de estado + acción en `ab_boo`).
- **`registro.py --sesion X` registra todos los gigs sin registrar**, también los de otra sesión que juegue en paralelo: revisar la lista que imprime y reetiquetar con `--etiquetar <prefijo UTC> <BATCH>` (pasó el 2026-12-01 entre ECON-3 y ETEREA-2).

---

## 6. Qué usar para qué

| Quiero… | Usa |
|---|---|
| Comparar dos ajustes de una carta | Card Bench, una receta por columna (empieza con `clear`), «B uses A's seed», Render both, ⇄ |
| Probar un ajuste que no tiene clave de receta | Añadir la clave al Card Bench (`ApplyBundleOverrides` + `Recipe()`), no cambiar el inspector entre renders |
| Comprobar determinismo | Tests `SongOrchestratorSeedTests` / `*DeterminismTests`; en el juego, semilla fijada en `GigDevSettings` y dos partidas iguales |
| Saber si el Banco suena como el gig | Volcado `DevDumpMidi` + «Compare with gig dump…» (IDENTICAL) |
| Lógica musical (notas, registro, escalas) | Test EditMode en `MGP/Tests/Editor/` con `Dbg1Fixtures` |
| Notas fuera de tonalidad en muchos casos | Tonality Matrix (mirar `beliefDiv` y `residualReds`, no solo los contadores) |
| Una canción del paquete sin cartas | Composition Smoke |
| Por qué una pista sonó vacía o muda en el juego | Log de composición (`DevTelemetry/composicion_*.log`) |
| Oír la voz de Zig | Card Bench ▶ with voice / .wav |
| Balance (pick rate, victorias) | Telemetría `gig_runs_*.jsonl` + F12 ▸ Stats |
| ¿Se gana este gig? ¿Cuánto paga cada canción? | `python Tools/telemetria/resumen.py` sobre `ultimo_gig.json` (Claude lo lee directo de `DevTelemetry/` cuando juegas en el editor) |
| Probar una carta concreta en partida | F12 ▸ Catalogue, o mazo fijo JSON en `GigDevSettings` |
| Cambiar reglas o números sin tocar assets | F5 ▸ Ajustes, F12 ▸ Inspiración |
| Probar la dificultad de un gig (vida, Hype inicial, Finishers) sin recompilar | F5 ▸ Ajustes ▸ Balance |
| Revisar qué assets existen y su salud | Composition Inventory |
| Una pista sale distinta a lo esperado | Editor.log por etiqueta (`[ChordTrackComposer]`…) + F12 ▸ Composition (resuelto `*`) |
| Pasar una tanda de pruebas de oído | Página de pruebas + script de sesión + Card Bench ▸ Test battery (JSON de la tanda, «Copy results») |

---

## 7. Huecos

| # | Hueco | Doc que habría que actualizar |
|---|---|---|
| 1 | El Card Bench no está en el inventario de herramientas | `SSoT_Editor_Authoring_Tools.md` §3 |
| 2 | El Card Bench no tiene sección propia: solo §24 (voz) y §25 (recetas); el resto (A/B, solo de batería, mazo, paridad) vive en `CURRENT_STATE.md` de MGP | Nueva sección en `SSoT_Editor_Authoring_Tools.md` (o ampliar §25) |
| 3 | Nombres desfasados: los docs dicen «ALWTTT ▸ Banco de cartas», «Pegar receta», «Renderizar las dos», «Alternar A/B»; el código dice `ALWTTT/Card Bench`, «Paste recipe», «Render both», «Toggle A/B», «B uses A's seed» | §24–25 y `receta-pruebas-de-oido.md` §«Segunda fase» |
| 4 | Las claves de WH-1b (`push`, `restrike`, `breath`, `pushdens`, `hrfollow`) y `bench seed=` no están en la lista de claves de la receta | `receta-pruebas-de-oido.md` §«Segunda fase» y `SSoT_Editor_Authoring_Tools.md` §25 |
| 5 | Ventanas sin entrada en el inventario §3: Voice Style Importer (solo §24), Tour Editor (`S11_TourEditorWindow`), Audience Vibe Scaler (en Dev_Mode §24), Symbol Metrics Tuner | `SSoT_Editor_Authoring_Tools.md` §3 |
| 6 | El volcado `DevDumpMidi` (`debugDumpMidi`, carpeta `MidiDumps/`) no tiene sección propia, aunque es la base de la paridad | `SSoT_Dev_Mode.md` §20 (junto a GigDevSettings) |
| 7 | Composition Smoke sin gobernar (decisión tomada, D-SMOKE-DOC-1=A); LLM Drum harness sin doc | `MGP SSoT_Authoring_Tools.md` §F (solo si se revisa la decisión) |
| 8 | Automatización parcial: la batería de pruebas del Card Bench carga y renderiza cada prueba, pero no hay batchmode ni script de batchmode para los tests | Documentar la batería en `SSoT_Editor_Authoring_Tools.md` §25; `Tests_Authoring_HowTo.md` §5 si se añade `-runTests` |
| 9 | El Card Bench solo renderiza la parte A, primer loop, sin mezcla en vivo; F5 (compases por loop) no se aplica fuera de Play | `SSoT_Editor_Authoring_Tools.md` §25 (límites) |
| 10 | La suite de ALWTTT solo cubre el LLM de cartas: nada del gig, la economía o la composición del lado del juego | Decisión pendiente; `SSoT_Dev_Mode.md` §9 (cobertura) |
| 11 | El filtro de logs puede ocultar etiquetas que una prueba usa como evidencia | `SSoT_Dev_Mode.md` §19 (aviso) |
