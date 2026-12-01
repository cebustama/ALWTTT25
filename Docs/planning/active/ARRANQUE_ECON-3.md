# Arranque: ECON-3 · sentirse poderoso (martes 1-dic, tres tramos)

Sesiones 2 a 4 del replan del 30-nov (`DEMO-1211_Plan_de_Sesiones.md`, plan A). Vienen de BALANCE-1 y BALANCE-1b. Origen: Matías pasó de 0 de 7 a 8 de 11 gigs ganados con sus ajustes de F5 y propuso que cada Solo alargue la canción. La noche del 1-dic hay reunión con él por Discord.

| Tramo | Cuándo | Qué |
| --- | --- | --- |
| ECON-3a | Mañana | Interruptor de D40, perfil «Matías» en F5, smokes heredados |
| BUILD-PRE + guía | Tarde | Build de testers 0.11.2-pre en itch.io y guía de trabajo a distancia |
| ECON-3b | Noche, con Matías | Medir, fijar la fábrica y decidir |

## ECON-3a: pegar en la sesión de la mañana

Revisado el 1-dic con la simulación de Capas (`Tools/balance/capas_sim.py`) y D53 = B.

```
Mode: GAME DESIGN + IMPLEMENTATION. ECON-3a: Capas se rompe, el tope de 20 y el interruptor del Finisher.

Contexto: BALANCE-1 y BALANCE-1b cerradas y subidas el 30-nov (a9304dd). El loop paga lo que suena
(D45 = B), tres manos con la regla de la pareja (D46) y la previsión «SIGUIENTE LOOP». Claudio ganó
Ranas y Rayas en 2 de 3 canciones y Tentáculos en 4 de 4, de fábrica, con previsto = real.
Esta noche hay sesión con Matías por Discord (ECON-3b) y por la tarde sale la build 0.11.2-pre.

Hallazgos del 1-dic (lectura de código + simulación en Python, sin probar en juego):
- Capas no depende de las manos: cuenta loops donde entra al menos un músico. Hoy, una vez que la
  cadena llega a 2, sigue multiplicando aunque no entre nadie.
- El tope de 20 del Big Num aplana todo: con 3 o 4 loops casi cualquier orden de entrada llega a 20.
- El delta del loop nunca es negativo con los umbrales actuales; solo da 0 con 0 o 1 pista.
- Una segunda pista del mismo músico no alarga la cadena, aunque sea de otra carta.

Decisiones cerradas: D45 = B, D46, D47 = A, D48, D49, D51 = A, D52 = A.
D53 = B: Capas solo multiplica el loop donde entra alguien, y un loop sin entradas devuelve la cadena a cero.
D40: interruptor de F5, apagado de fábrica: cada Solo añade un loop y el Finisher cierra la canción.
D50: los ajustes de Matías se miden esta noche, antes de cambiar la fábrica.
Abierta: D54, qué hacer con el tope de 20 (medir y proponer antes de tocar).

Restricciones: logs con la etiqueta [ECON-3]; no escribir .meta; no editar MidiGenPlay; sin commit ni
push sin pedirlo; pasos de editor uno a uno; mazo fijo (DEV-HAND-1) para los smokes con cartas concretas;
leer Docs/reference/Herramientas_de_prueba.md antes de diseñar pruebas.
Primero: leer Docs/planning/active/ARRANQUE_ECON-3.md, Tools/balance/capas_sim.py y
reference/ideas/2026-11-19_cancion_hasta_el_finisher.md, y proponer el diseño antes de tocar nada.
```

### Qué hay que hacer en ECON-3a, por orden

Si la mañana no alcanza, se cae desde abajo: el punto 6 primero, luego el 5.

1. **D53 = B, Capas se rompe.** En `GigManager.EvaluateCombos` (Capas) y en el fin de loop de `CompositionSession` (`_entryLoopsThisSong`): el multiplicador solo se aplica si en el loop entra un músico; si no entra nadie, la cadena vuelve a 0. Revisar la previsión «SIGUIENTE LOOP» (`BeginNextLoopPreview`, `_previewChainBonus`) y el texto de la tabla de combos, para que previsto = real siga cumpliéndose. Smoke con mazo fijo: una canción 3-0-1 (tres músicos, un loop sin entradas, el cuarto) tiene que cobrar el último loop sin CAPAS.
2. **D54, el tope de 20.** Medir con el simulador y proponer. Opciones de partida: subir el tope (`maxVibeFromSongHype`, cambia cuánto Vibe paga una canción), bajar los bonus de mano y el paso de Capas, o dejar el tope y aceptar que las canciones largas saturan. Decidir antes del punto 3: el interruptor de D40 alarga las canciones y satura más.
3. **Interruptor de D40 en F5:** cada Solo añade un loop y el Finisher cierra; decidir qué paga una canción que acaba sin Finisher. Apagado de fábrica. Previsto = real tiene que seguir cumpliéndose.
4. **Perfil «Matías» como botón de F5:** `jugadas.modo=2`, `mano.max=10`, `robo.inicial=6`, `robo.turno=4`, `robo.play=2`, `robo.loop=2`, `insp.inicio=1`.
5. **Mazo fijo en la build y dos dudas de Matías:** comprobar si la build deja cambiar el mazo fijo (si no, un campo en F12); qué cambió para tener «solos en cualquier momento»; por qué F5 se queda en 4 canciones.
6. **Smokes heredados de BALANCE-1:** el 4 (Megáfono 1/3), el 5 (F5 ▸ Balance) y el SFX de «Colarse» de Rayas.

### Simulación de Capas (1-dic)

Big Num al final de cada loop, parte en 5, tope 20. «Entradas» = músicos que entran en cada loop. Modelo: cuatro músicos con una pista de rol distinto, sin Overload, Finisher ni cartas de efecto.

| Loops | Entradas | Hoy | D53 = B |
| --- | --- | --- | --- |
| 2 | 3-1 | 10 · 19 | igual |
| 2 | 1-3 | 6 · 16 | igual |
| 2 | 4-0 | 12 · 14 | igual |
| 3 | 1-1-2 | 6 · 11 · 20 | igual |
| 3 | 3-0-1 | 10 · 11 · 20 | 10 · 11 · 16 |
| 3 | 2-0-2 | 9 · 10 · 19 | 9 · 10 · 15 |
| 4 | 1-1-1-1 | 6 · 11 · 14 · 20 | igual |
| 4 | 3-0-0-1 | 10 · 11 · 12 · 20 | 10 · 11 · 12 · 17 |
| 4 | 1-0-3-0 | 6 · 6 · 16 · 20 | 6 · 6 · 12 · 14 |
| 4 | 4-0-0-0 | 12 · 14 · 17 · 19 | igual |

Los 34 casos: `python Tools/balance/capas_sim.py` (columna «rompe»).

## Resultado de ECON-3a (1-dic, cerrada)

La sesión cambió de rumbo a media mañana: Claudio dio prioridad al sistema de combos (D57) y a los Solos. Todo jugado por él
con mazo fijo, previsto = real en todos los loops. Regla completa en `SSoT_Scoring_and_Meters` §3.5.

| Decisión | Resultado |
| --- | --- |
| D53 = B | Capas se rompe: un loop sin entradas devuelve la cadena a 0 |
| D54 = B | El tope del Big Num es un ajuste de F5 (20 de fábrica); la fábrica se decide en ECON-3b |
| D55 | El solo de un músico que ya sonaba mantiene la cadena, sin alargarla |
| D56 = A | Esta noche todos los Finisher son Solos; ninguno cierra la canción |
| D57, D58 = A | Combos como manos: la combinación exacta de quién suena, una por loop, cobrada al entrar alguien; con nivel |
| D59 | Banda completa +4 (antes +3). Escalera: pareja +2, trío +3, banda +4 |
| D60 = A | El solista que no sonaba cuenta como entrada |
| D61 = A | El candado de composición se abre cuando un Solo añade un loop |
| D62 = A | Fila temporal del solista en la tira; el solo de batería suena con una pista temporal |
| D40 | Interruptor de F5 «Cada Solo añade un loop», apagado de fábrica, límite de 4 loops extra |

**Lo medido.**
- El tope de 20 recorta casi todos los Gran Cierre y deja en cero los loops extra de D40 y los niveles altos.
- Escalonar las entradas paga más que soltar la banda de golpe (20 en dos loops frente a 18 en tres).
- Ranas y Rayas se gana en 1 o 2 canciones de 3 con buena mano; Tentáculos, en 3 de 4.
- Con el candado abierto y solos encadenados, la mano llega a cero (robo de fábrica: 1 por loop).

**No se hizo:** mazo fijo cambiable en la build, las dos dudas de Matías, smokes heredados de BALANCE-1.

**Pendiente apuntado:** nombres definitivos de las manos (✦ provisionales: El motor, A grito pelado, El colchón, Línea directa,
Power trío, Sin red); glosario y tutorial; cómo se ganan los niveles en la run; texto del rechazo del Finisher con el interruptor
apagado; avisos `LABEL MISS` con dos solistas en un loop; `GigDevSettings` quedó con el mazo fijo `econ3-solos` encendido (sin
commitear): apagarlo antes de la build.

## BUILD-PRE + guía: pegar después de la reunión con Matías

```
Mode: TESTING / VALIDATION. BUILD-PRE: build de testers 0.11.2-pre para la sesión de esta noche con Matías.

Contexto: ECON-3a y ECON-3b cerradas. Antes de compilar: apagar Use Fixed Deck en GigDevSettings. Receta de la build en Docs/planning/active/ARRANQUE_BUILD_ITCH.md
(IL2CPP, con F5 y F12). Matías tiene la 0.11.1.
Tareas: (1) build de testers y subida a itch.io; (2) guía de trabajo a distancia para Matías, como página;
(3) guion de la sesión de la noche. Borrador de la guía en ARRANQUE_ECON-3.md, «Guía para Matías».
Restricciones: sin commit ni push sin pedirlo; pasos de editor uno a uno.
```

### Guía para Matías (borrador)

1. Instalar la build nueva; dónde queda la telemetría y dónde subirla (la carpeta de Drive que ya usa).
2. F5 ▸ Ajustes: jugadas por turno, robos, mano, Inspiración, guardar y volver a fábrica. F6 salta la canción.
3. F5 ▸ Balance: bonus de pareja y Capas sin recompilar; el interruptor de D40.
4. Gigs desde JSON: la carpeta `Gigs` de la build carga encuentros propios.
5. Taller de cartas en la web: crear una carta, proponer una opción que no existe, exportar. Página: `Docs/catalogo/taller/URL.txt`. **Sin comprobar:** que Matías tenga acceso.
6. Mazos: armar uno en el taller y jugarlo como mazo fijo (depende del punto 3 de ECON-3a).
7. Catálogo del público: `Docs/catalogo/URL.txt`. Hay que regenerarlo: la vida del público cambió en BALANCE-1.
8. Feedback: el botón de la pausa.

## ECON-3b: pegar en la sesión de la noche, con Matías

```
Mode: GAME DESIGN + TESTING. ECON-3b: fijar la fábrica con Matías, en vivo por Discord.

Contexto: ECON-3a cerrada y subida el 1-dic. Claudio enseña el juego a Matías en el editor, por videollamada;
la build 0.11.2-pre se hace después de la reunión. Leer primero «Resultado de ECON-3a» en
Docs/planning/active/ARRANQUE_ECON-3.md y SSoT_Scoring_and_Meters §3.5.
Ya cerrado: D53 = B, D54 = B, D55, D56 = A, D57, D58 = A, D59, D60 = A, D61 = A, D62 = A; D40 es un interruptor de F5.
Abierto, a decidir con Matías:
- D63: tope del Big Num de fábrica (20 hoy; probar 30). Con 20 el Gran Cierre casi nunca suma.
- D64: si «cada Solo añade un loop» (D40) queda encendido de fábrica.
- D65: la fábrica de jugadas, robos e Inspiración (D50: medir el perfil «Matías» contra la fábrica).
- D66: nombres de las diez manos y cómo se ganan sus niveles en la run.
- D67: dificultad del gig 1 (se gana en 1 o 2 canciones de 3 con buena mano).
Objetivo de la fábrica: el gig 1 se gana con una canción de margen, Tentáculos en la última o penúltima,
y El jefe y su banda se puede ganar.
Herramientas: F5 ▸ Balance (tope), ▸ Combos y ▸ Niveles de combo, ▸ Solos, botón Perfil «Matías»; tabla de combos con C.
Los ajustes de F5 se pierden al salir de Play si no se pulsa Guardar.
Método: cada gig jugado se registra con
  python Tools/telemetria/registro.py --carpeta DevTelemetry --origen claudio --sesion ECON-3b
y se compara con ECON-3 (--comparar ECON-3 ECON-3b). Proponer los números como decisión.
Restricciones: logs [ECON-3]; no escribir .meta; no editar MidiGenPlay; sin commit ni push sin pedirlo; pasos uno a uno;
respuestas muy cortas, Claudio está en llamada. El árbol tiene cambios sin commitear de ETEREA-2: no tocarlos.
Cierre: aplicar la fábrica decidida a los assets, registrar la telemetría, actualizar §3.5 y este arranque, commit si se pide.
```

### Guion de la noche

1. **Enseñar lo nuevo (10 min):** una canción con mazo fijo `econ3-smoke`: pareja, trío, banda y Gran Cierre; la tabla con C.
2. **El tope:** la misma canción con F5 ▸ Balance ▸ tope 30. Comparar lo que suma el Gran Cierre.
3. **D40:** mazo `econ3-solos`, interruptor encendido y tope 30: dos solos encadenados.
4. **Medir (D50):** Ranas y Rayas y El jefe con el perfil «Matías» y de fábrica, sin mazo fijo.
5. **Decidir juntos:**
   - la fábrica nueva (tope, jugadas por turno, robos, Inspiración inicial, vida del público);
   - si D40 queda encendido de fábrica;
   - los nombres de las manos y cómo se ganan los niveles;
   - colores y estilos: si el verde es Funk y el azul Jazz, y si los estilos sustituyen a los moods;
   - el pedido de marcos de color como PNG sueltos, antes del 7-dic.
6. **Cerrar:** aplicar la fábrica, registrar la telemetría, commit.

Mazos fijos (`GigDevSettings` ▸ Fixed Deck Json):
- `{ "name": "econ3-smoke", "cards": ["starter_default_mode", "conito_root_line", "starter_wormus_major", "starter_rise_up", "c2_redoble_final", "starter_showtime"] }`
- `{ "name": "econ3-solos", "cards": ["starter_default_mode", "conito_root_line", "starter_wormus_major", "starter_rise_up", "c2_redoble_final", "zig_gran_final"] }`

## Línea base: telemetría de Claudio del 30-nov (de fábrica, después de BALANCE-1b)

Fuente: `DevTelemetry/gig_runs_2026-11-30.jsonl` (fuera de git), resumida con `Tools/telemetria/resumen.py --carpeta DevTelemetry --fecha 2026-11-30`.

| Gig | Hora | Resultado | Big Num por canción (final) | Manos cobradas |
| --- | --- | --- | --- | --- |
| Ranas y Rayas (antes de BALANCE-1b) | 13:10 | Ganado, 2 de 3 | 11 · 17 | 1 |
| Ranas y Rayas | 21:59 | Ganado, 2 de 3 | 11 · 20 | 3 |
| Tentáculos | noche | Ganado, 4 de 4 | 15 · 15 · 19 · 20 | 6 |

Previsto = real en todos los loops de los tres gigs.

### Lo que se ve

- **El jefe y su banda sigue sin ganarse:** un intento a las 22:06 (sesión ETEREA-1, con una carta de prueba), perdido con 2 de 4 convencidos y 82 % de margen.
- **Ranas y Rayas quedó fácil** y ya lo era antes de BALANCE-1b: lo abarató la vida del público de BALANCE-1. D52 = A: no se toca hasta medir en ECON-3.
- **Tentáculos quedó justo:** se ganó en el loop 1 de la última canción, con Tentáculos a 4 de 60 al acabar la canción 3. Es el único gig medido que aprieta.
- **Los gustos pesan:** a Tentáculos no le gustaron las canciones 2 a 4 (impresión −1) y cobró 12 de 15, 15 de 19 y 15 de 20.
- **El Big Num tocó el tope de 20** en dos canciones. Lo que Capas y Gran Cierre suman por encima se pierde.
- **Todas las canciones repiten la misma forma:** dos entran antes de Tocar, el resto en el loop 1, cadena 2. Capas nunca pasó de ×1,75 porque con 2 loops no hay sitio para una cadena de 3. D40 lo cambia.
- **La Inspiración es el cuello de botella:** Ondas Psíquicas y Sobrecarga estuvieron tres canciones en la mano sin poder jugarse (★0 a ★2 al llegar al último loop). En la canción 3 no hubo Finisher.
- **La regla de la pareja (D46) funcionó en juego:** en la canción 3 de Tentáculos entraron batería, bajo y Wormus antes de Tocar y se cobró Sección Rítmica.

### Avisos del log, sin investigar

- **`LABEL MISS ch=1 track=3`**, unas 35 veces durante el loop del Gran Final (canción 2 de Tentáculos), justo después de `[WALKBASS] Singer moved ch0 → ch9`.
- **`Drum-channel note 82…91 is outside the GM percussion range`** en ese mismo loop. Hipótesis sin comprobar: la voz pasa al canal 9 y las partículas de batería leen sus notas.
- **Nombres que faltan en el glosario en español:** `conito_root_line`, `conito_ballad_hold`, `conito_jazz_funk`.
- **«Pistas que entran este loop»** muestra ids de músico en lugar de nombres.
- **`No clips for SensorySfxType.RewardOpened`:** la recompensa se abre sin sonido.

## La telemetría de Matías

Resumen en `reference/ideas/2026-11-30_estilos_niveles_y_protagonismo.md`; copia local en `DevTelemetry/matias/`.
