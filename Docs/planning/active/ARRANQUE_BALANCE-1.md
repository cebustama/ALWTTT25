# Arranque: BALANCE-1 · que se pueda ganar

Primera sesión del replan del 29-nov (`DEMO-1211_Plan_de_Sesiones.md`, «Replan del 29-nov»). Origen: Matías jugó el build 0.11.1 y no ganó ningún gig; Claudio: «lo más grave es que está muy difícil; hay que hacer al jugador sentirse más poderoso» (`reference/reuniones/2026-11-29_matias_build_0.11.1.md`).

## Pegar en la sesión nueva

```
Mode: GAME DESIGN + IMPLEMENTATION. BALANCE-1: que el gig se pueda ganar. Solo números.

Contexto: BUILD-ITCH-1 cerrada el 29-nov (build 0.11.1 en itch.io, Matías lo jugó). Matías no ganó ningún
gig. Hipótesis de Claudio: en MUSICA-1 (20-nov) la vida del público subió ×1,5 con canciones de 3 loops, y
en S11a (28-nov, D20) las canciones bajaron a 2 loops sin reajustar la vida. Sin medir todavía.
La prueba cerrada es el 11-dic (5 a 10 personas, itch.io + formulario); el build 0.11.2 sale el vie 4-dic.

Decisiones cerradas: D35 = A (balance antes que Pogo), D36 = A (COMBOS-VER-1 es la sesión siguiente),
D37 = B, D38 = A, D39 = A.
Abierto: D40, se decide al cerrar esta sesión: ¿basta con los números, o el lunes 7 entra «la canción dura
hasta el Finisher» detrás de un ajuste de F5 (ideas/2026-11-19_cancion_hasta_el_finisher.md)?

Restricciones: logs con la etiqueta [BAL-1]; no escribir .meta; no editar MidiGenPlay; sin commit ni push
sin pedirlo; pasos de editor uno a uno; mazo fijo (DEV-HAND-1) para los smokes que pidan cartas concretas;
leer Docs/reference/Herramientas_de_prueba.md antes de diseñar pruebas. Sesión de números: se salta
buscar-referencias, y se dice.
Primero: leer este archivo, medir (tabla de abajo) y proponer los números antes de tocar nada.
```

## Qué hay que hacer

1. **Medir antes de cambiar.** Una tabla por gig de la demo: vida total del público, canciones, loops por canción, y la Vibe que saca una partida normal y una buena (con combos, Capas y Finisher). Fuentes: los assets de los encuentros y `Elenco_S11.json`, `MeterTuningSO`, la telemetría local de Claudio (un JSONL por día) y **la de Matías, si la manda**.
2. **Comprobar la hipótesis** del ×1,5 de vida con 3 loops frente a los 2 loops actuales.
3. **Proponer los números** como decisión (opciones y recomendación), con un objetivo explícito: por ejemplo, «una partida normal gana el gig 1 con una canción de margen; el gig 2 se gana jugando combos».
4. **Palancas, de la más barata a la más cara:**
   - Vida del público (datos de los encuentros).
   - Daño de los Finishers (pedido expreso de Claudio: «mucho más daño»).
   - Escalado de combos: `comboPairBonusBigNum` y `layersMultiplierStep` (hoy 1,5) en `MeterTuningSO`; se prueban sin recompilar con F5 (`combo.pareja`, `combo.capas`).
   - Idea de Matías: que algún combo multiplique en vez de sumar.
   - Idea de Matías: cartas de composición verdes que den escudo e Inspiración; solo si sale con primitivas que ya existen.
5. **Comprobar la nota 7 de Claudio:** «a veces se empieza con una carta jugada (pista ocupada)»; no está seguro. Buscar en el `Player.log` o reproducirlo.
6. **Si hace falta un ajuste nuevo en F5** (por ejemplo, un multiplicador de vida del público), añadirlo: una clave en `DevTuning.Keys`, una línea en `DevTuningTab.Registry` y una lectura. Así Matías itera en su build. Actualizar `Herramientas_de_prueba.md`.

## Lo has logrado si…

- Claudio gana el gig 1 sin apurar, con una partida normal.
- El Finisher se nota: es la jugada que más Vibe da de la canción.
- La previsión del Big Num sigue siendo «previsto = real» (regresión de COMBOS-1).
- Hay build 0.11.2 para Matías el viernes 4-dic (receta: `ARRANQUE_BUILD_ITCH.md`), y Matías gana al menos un gig.

## Antes de la sesión (Claudio)

- Pedir a Matías su carpeta de telemetría (botón «Abrir carpeta de telemetría»).
- Decirle que pruebe F5 ▸ «sin límite de canciones» y cuente qué tal.
- Avisar a Matías, Macarena y Seba del cambio de fechas (11-dic prueba cerrada, 18-dic apertura).

## Después

COMBOS-VER-1 (las cartas que harían combo laten juntas, énfasis en Play, tinte por carácter de la canción), luego Pogo.
