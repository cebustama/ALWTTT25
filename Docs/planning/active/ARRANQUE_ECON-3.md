# Arranque: ECON-3 · sentirse poderoso (martes 1-dic, tres tramos)

Sesiones 2 a 4 del replan del 30-nov (`DEMO-1211_Plan_de_Sesiones.md`, plan A). Vienen de BALANCE-1 y BALANCE-1b. Origen: Matías pasó de 0 de 7 a 8 de 11 gigs ganados con sus ajustes de F5 y propuso que cada Solo alargue la canción. La noche del 1-dic hay reunión con él por Discord.

| Tramo | Cuándo | Qué |
| --- | --- | --- |
| ECON-3a | Mañana | Interruptor de D40, perfil «Matías» en F5, smokes heredados |
| BUILD-PRE + guía | Tarde | Build de testers 0.11.2-pre en itch.io y guía de trabajo a distancia |
| ECON-3b | Noche, con Matías | Medir, fijar la fábrica y decidir |

## ECON-3a: pegar en la sesión de la mañana

```
Mode: GAME DESIGN + IMPLEMENTATION. ECON-3a: el interruptor de «la canción dura hasta el Finisher».

Contexto: BALANCE-1 y BALANCE-1b cerradas y commiteadas el 30-nov. El loop paga lo que suena (D45 = B),
tres manos con la regla de la pareja (D46) y la previsión «SIGUIENTE LOOP». Claudio ganó Ranas y Rayas en
2 de 3 canciones y Tentáculos en 4 de 4, de fábrica, con previsto = real en todos los loops.
Esta noche hay sesión con Matías por Discord (ECON-3b) y por la tarde sale la build 0.11.2-pre.

Decisiones cerradas: D45 = B, D46, D47 = A, D48, D49, D51 = A, D52 = A.
D40: interruptor de F5, apagado de fábrica: cada Solo añade un loop y el Finisher cierra la canción.
D50: los ajustes de Matías se miden esta noche, antes de cambiar la fábrica.

Restricciones: logs con la etiqueta [ECON-3]; no escribir .meta; no editar MidiGenPlay; sin commit ni
push sin pedirlo; pasos de editor uno a uno; mazo fijo (DEV-HAND-1) para los smokes con cartas concretas;
leer Docs/reference/Herramientas_de_prueba.md antes de diseñar pruebas.
Primero: leer Docs/planning/active/ARRANQUE_ECON-3.md y reference/ideas/2026-11-19_cancion_hasta_el_finisher.md,
y proponer el diseño del interruptor antes de tocar nada.
```

### Qué hay que hacer en ECON-3a

1. **Interruptor de D40 en F5:** cada Solo añade un loop y el Finisher cierra; decidir qué paga una canción que acaba sin Finisher. Apagado de fábrica. Previsto = real tiene que seguir cumpliéndose.
2. **Perfil «Matías» como botón de F5:** `jugadas.modo=2`, `mano.max=10`, `robo.inicial=6`, `robo.turno=4`, `robo.play=2`, `robo.loop=2`, `insp.inicio=1`.
3. **Mazo fijo en la build:** hoy se pega en `GigDevSettings`, dentro del editor. Comprobar si la build lo deja cambiar; si no, un campo en F12.
4. **Dos dudas del reporte de Matías:** qué cambió para tener «solos en cualquier momento» (no aparece en su cadena de ajustes) y por qué F5 se queda en 4 canciones.
5. **Smokes heredados de BALANCE-1:** el 4 (Megáfono 1/3), el 5 (F5 ▸ Balance) y el SFX de «Colarse» de Rayas.

## BUILD-PRE + guía: pegar en la sesión de la tarde

```
Mode: TESTING / VALIDATION. BUILD-PRE: build de testers 0.11.2-pre para la sesión de esta noche con Matías.

Contexto: ECON-3a cerrada esta mañana. Receta de la build en Docs/planning/active/ARRANQUE_BUILD_ITCH.md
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

Contexto: build 0.11.2-pre en itch.io desde esta tarde; Matías y Claudio la tienen. ECON-3a dejó el
interruptor de D40 y el perfil «Matías» en F5. Línea base de fábrica en ARRANQUE_ECON-3.md.
Objetivo de la fábrica: el gig 1 se gana con una canción de margen, Tentáculos en la última o penúltima,
y El jefe y su banda se puede ganar.
Método: cada gig jugado se registra con
  python Tools/telemetria/registro.py --carpeta DevTelemetry --origen claudio --sesion ECON-3b
y se compara con BALANCE-1b (--comparar BALANCE-1b ECON-3b). Proponer los números como decisión.
Restricciones: logs [ECON-3]; sin commit ni push sin pedirlo; pasos uno a uno; respuestas muy cortas,
Claudio está en llamada.
```

### Guion de la noche

1. **Medir (D50):** Claudio juega Ranas y Rayas y El jefe con el perfil «Matías»; Matías juega lo mismo de fábrica. Se intercambian.
2. **Probar D40** encendido, un gig cada uno.
3. **Decidir juntos:**
   - la fábrica nueva (jugadas por turno, robos, Inspiración inicial, vida del público);
   - si D40 queda encendido de fábrica;
   - colores y estilos: si el verde es Funk y el azul Jazz, y si los estilos sustituyen a los moods;
   - el pedido de marcos de color como PNG sueltos, antes del 7-dic.
4. **Cerrar:** aplicar la fábrica, registrar la telemetría, commit.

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
