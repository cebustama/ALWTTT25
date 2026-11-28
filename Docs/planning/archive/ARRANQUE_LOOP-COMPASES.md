# Arranque: loops de menos de 8 compases se quedan en silencio

Handoff de S11 (2026-11-28). Sesión aparte. No bloquea la demo: Medio Tiempo vuelve a cambiar solo el tempo hasta que esto se arregle.

## Pegar en la sesión nueva

```
Mode: IMPLEMENTATION (diagnóstico). LOOP-COMPASES-1: loops de 4 compases suenan solo los primeros 2–3.

Contexto: en S11 (D28 = A) Medio Tiempo pasó a acortar el loop de 8 a 4 compases
(TempoEffect.loopMeasuresScale = 0.5). Claudio, 28-nov: el loop se acorta, pero deja de sonar a partir
del compás 2 o 3. Con F5 ▸ Ajustes ▸ Música ▸ «Compases por loop» = 4, sin Medio Tiempo, pasa
LO MISMO: el fallo no está en cambiar los compases a mitad de canción, sino en cualquier loop de 4
compases. Para el build, TempoEffect_HalfTime.asset volvió a loopMeasuresScale: 1 (el código queda).

Decisiones cerradas: D28 = A (Medio Tiempo = tempo ×0,66 + compases ×0,5), en pausa hasta este arreglo.
Abierto: si la causa está en MidiGenPlay, el arreglo va a una sesión de MidiGenPlay (no se edita el
paquete desde ALWTTT).

Restricciones: logs con [LOOP-1]; no escribir .meta; no editar MidiGenPlay desde ALWTTT; sin commit ni
push sin pedirlo; pasos de editor uno a uno.
```

## Lo que se sabe

- Los compases salen de `SongCompositionUI.PartEntry.measures` (8 por defecto) → `SongConfigBuilder` (`Measures`, con la clave de DevTuning `musica.compases`) → `MidiMusicManager.RenderSinglePart` → `SongOrchestrator.GenerateSinglePart` (MidiGenPlay).
- La duración del loop sale de los bytes MIDI (`ComputeDurationSeconds(render.merged)`). Por tanto, el silencio es contenido que falta dentro de un MIDI que dura 4 compases, no un temporizador mal calculado.
- La clave de caché (`ComputePartMeterHash`) incluye `Measures`: no se reutilizan pistas de 8 compases.
- Ocurre con 4 compases al empezar la canción, sin cartas de tempo. No se ha probado con 2, 6 ni 16.

## Hipótesis (por orden)

1. **Patrones o progresiones de 8 compases recortados mal.** Si un patrón de batería o una progresión de acordes está escrito para 8 compases y el compositor lo escala o lo trocea, podría quedar el contenido comprimido al principio. Mirar en MidiGenPlay cómo cada compositor adapta un patrón autoral a `Measures` distinto de su largo.
2. **Pistas que piensan en «2 compases por acorde».** Si el ritmo armónico es fijo (por ejemplo, 4 acordes en 8 compases) y con 4 compases solo caben 2 acordes, algún compositor podría dejar de escribir al acabarse la progresión.
3. **El lado de ALWTTT recorta algo.** Combos, solo o cola de canción (`CompositionSession`) que asuman 8 compases. Menos probable, porque el experimento sin cartas falla igual.

## Primer paso de la sesión

1. Repetir el experimento con «Compases por loop» = 4 y una sola pista (solo batería; luego solo bajo; luego solo acordes y solo melodía). Anotar qué pistas se cortan y en qué compás.
2. En F12 ▸ Composition usar **Copy part fingerprint** y **Dump chd: timeline** en un loop de 4 compases y en uno de 8. Comparar dónde acaban las notas de cada canal.
3. Con eso, leer en MidiGenPlay (solo lectura) el compositor de la pista que se corta. Si la causa está allí, escribir el arranque para la sesión de MidiGenPlay (`Sesiones_MidiGenPlay.md`).

## Cierre

- Medio Tiempo con `loopMeasuresScale: 0.5` suena entero en sus 4 compases.
- Smoke con «Compases por loop» = 2, 4, 6 y 8: las cuatro pistas suenan hasta el final del loop.
- Docs: changelog, la nota de D28 en `ARRANQUE_S11_PULIDO.md` y, si toca MidiGenPlay, `SSoT_ALWTTT_MidiGenPlay_Boundary.md`.
