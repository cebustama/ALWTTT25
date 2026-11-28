# Arranque: S11b · los gigs que faltan

Segunda mitad de S11 (DEMO-1211, fila 11). Va **después de BUILD-ITCH-1** (`ARRANQUE_BUILD_ITCH.md`). S11a cerró el 2026-11-28: decisiones D1–D32 y su detalle en `ARRANQUE_S11_PULIDO.md`; resumen en `CURRENT_STATE.md` y en `changelog-ssot.md` (2026-11-28).

## Pegar en la sesión nueva

```
Mode: IMPLEMENTATION. DEMO-1211 S11b — GIGS: Pogo, Casa encantada, La fila de los raros y El Vinilo.

Contexto: S11a cerrada el 28-nov (commit de cierre de S11a). Ya están: público de Matías por JSON
(Elenco_S11.json + ALWTTT ▸ S11 ▸ Importar público de Matías), El Megáfono jugable (Trompa, Pino con
Escudo), «el público se hace notar», el ritmo de la canción (2 loops, tempo ±20 BPM y suelo 100, Vibe
por loop, robo 1 por loop, Medio Tiempo con 4 compases) y la interfaz del gig (números de Matías,
estados bajo la barra, tooltips con tope, barras sobre la cabeza). Estados que cuentan loops:
TickTiming.EndOfLoop baja en cada final de loop (D24); el primer usuario es el Bumerán de Pogo.
Catálogo vivo del público: https://claude.ai/artifact/HzEaSyYeVenvRfy6YJwK6G (Docs/catalogo/).

Decisiones cerradas (S11a): D15 = C (cinco gigs), D16 = A (nombres ✦ IA), D17 = B (orden Megáfono ✓ →
Pogo → Casa encantada → La fila de los raros → El Vinilo; cada tanda deja uno jugable), D18 = A (Escudo
es estado del catálogo), D19 = A (zoom solo para mini jefes y la Reina, pendiente), D24 = A (efectos
medidos en loops; el resto a POST-DEMO C14).

Abierto al empezar: cuánto cabe antes de la congelación (S12). Recomendación: Pogo seguro; los demás,
de uno en uno, recortando por el final de la lista.

Restricciones: logs con la etiqueta [S11]; no escribir .meta; no editar MidiGenPlay; sin commit ni push
sin pedirlo; pasos de editor uno a uno; smokes con Fixed Deck (DEV-HAND-1) cuando necesiten cartas
concretas; correr buscar-referencias --all al empezar.
Primero: leer ARRANQUE_S11_PULIDO.md (D15–D32) y Docs/catalogo/disenos_publico.json (gigs y personajes
de Matías), y proponer el plan de Pogo.
```

## Lo que hay que hacer

1. **Pogo** (Bumerán y compañía, de `disenos_publico.json`): el Bumerán lanza y el golpe vuelve en N loops, con la cuenta atrás en el icono (estado con `TickTiming.EndOfLoop` + `LinearStacks`). Si hace falta que una habilidad actúe durante la canción, es trabajo nuevo: hoy el público solo actúa en su turno (C14).
2. **Casa encantada**, **La fila de los raros**, **El Vinilo**, en ese orden, según lo que quepa.
3. **Zoom para mini jefes y la Reina** (D19, pendiente).
4. **Catálogo:** correr «ALWTTT ▸ Catálogo ▸ Exportar público y gigs del juego», regenerar y republicar en la misma URL. Los `Elenco_*.json` tienen números viejos (Tentáculos 40 / Rana Azul 18 en S7).
5. **Textos ✦ IA a «Textos pendientes»:** Escudo, gritos de loop, «¡CONVENCIDO!», nombres, y Medio Tiempo (ahora también acorta el loop).
6. **No urgente:** ancla del tooltip de Ziggy un poco a la izquierda (el micrófono estira su caja) y los brillos de Robot; barra vertical de Matías cuando llegue el PNG (marco y relleno), y entonces que el RectTransform de la barra mida lo mismo que el dibujo.

## Cierre de S11 (al terminar S11b)

Smokes jugados; `CURRENT_STATE.md`, changelog y SSoTs de estados, tooltips, gig y tempo (pendientes desde S11a); `proyectos.md`, `foco.md`, página de frentes, catálogo republicado y el arranque de **S12 (congelación)**.
