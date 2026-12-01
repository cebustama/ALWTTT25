# ARRANQUE · Voz: acento, respiro y catálogo de Pink Trombone

Planificación, no autoridad. Nace de la batería V7x de MidiGenPlay (2026-12-01): con la voz de Zig no se oyeron ni el ataque de la nota empujada ni el respiro anterior (pruebas 10–14 ✗, 17 ~). Resultados y causa: `D:\Projects\MidiGenPlay\MidiGenPlay\Documentation~\research\2026-12-01-v7x-pruebas\resultados-juego-2026-12-01.md`.

**No entra en la build 0.11.2 del vie 4-dic.**

## Lo que pidió Claudio

1. Averiguar cómo ajustar los parámetros de Pink Trombone para los respiros y otros efectos, como el volumen.
2. Catalogar lo que Pink Trombone permite: qué se cubre ya y qué no. La idea es cubrirlo todo.
3. «En MIDI y en el sintetizador de voz hay que pensar en diferentes parámetros y técnicas para los respiros.»

## Causa encontrada (leída en el código, sin medir audio)

- **Volumen:** `VoiceRenderer.RenderBlock` hace `loud = minLoudness + (1 − minLoudness) · vel/127`. +12 de velocidad son unos 0,9 dB.
- **Timbre:** la tensión va de `tensLo` a `tensHi` (0,40–0,60 en Zig) en todo el rango: +12 la mueve 0,02.
- **Respiro:** `Glottis.AdjustIntensity` baja 0,05 por bloque de 512 muestras al soltar: unos 210 ms hasta callar. El respiro del planificador es una semicorchea (127 ms a 118 BPM). Y con un hueco menor que `30 ms + 150 ms · legato` las notas se ligan.
- **Acento:** `MelodyListenPlanner` marca la nota (`atk`), pero al MIDI solo llega la velocidad. `attackPress` es del perfil entero, no de una nota.

## Orden propuesto

1. **Catálogo** (`Docs/reference/`): cada posibilidad del modelo y del fork (glotis, tracto, constricciones, velo, turbulencia, transitorios, growl, aspereza, aire, saturación), si se usa, desde dónde se controla (perfil, nota, en vivo) y qué falta. Parte de `PinkTrombone_Voice_Levers.md` (julio, motor V7) y de `ideas/2026-11-16_catalogo_modos_de_voz.md`.
2. **Página de oído** con la voz real (motor JS del Taller de melodías): acento por nota, curva de volumen y respiro real, cada uno apagado y encendido.
3. **Código**, según lo que apruebe el oído: acento por nota (ataque apretado y salto de volumen), curva de velocidad con más rango, caída rápida para el respiro y, opcional, ruido de aire al inspirar. Decidir cómo viaja el acento: umbral de velocidad o metadatos por nota.

Para empezar, pegar: «Sesión de voz: lee `Docs/planning/active/ARRANQUE_voz_acento_respiro.md` y empieza por el catálogo.»
