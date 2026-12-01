# Estilos por color, niveles y protagonismo (idea de Claudio, 2026-11-30)

Planning, no autoridad. Surgió durante BALANCE-1, al cerrar el diseño de combos (D45–D47). Nada de esto está decidido ni implementado.

## Lo que dijo Claudio (tal cual)

> «Entiendo bien el plan y me gusta mucho. Solo me preocupa que sean muchos combos a la vez (15). Para la demo no haría todos. También habría que actualizar el tutorial para explicar esto, o eventualmente introducir tutorials in-game para la primera vez que se introduce una mecánica o sistema nuevo. La idea es que sea lo menos invasivo posible.»

> «Parece que la cosa va por introducir cartas de colores que simbolicen tipos. Los tipos, aún no estoy seguro de mantenerlos por la dirección actual (Happy, Sad, etc) o introducir géneros musicales: Pop, Rock, Punk, Metal. Matías y Maca (segunda artista del proyecto, aunque recien está entrando bajo el ala de Matías) ya dijeron que eso les gustaría mucho, poder diseñar cartas de distintos colores y ya tienen muchas hechas.»

> «Incluso, para probar antes de decidir nombres, podríamos crear un modo que las describa simplemente por el color. Luego, cada color podría aprovechar los diferentes estilos que estamos logrando con MidiGenPlay. Tenemos Bossa Nova, Jazz, Rock y podemos diseñar otros. Así, de hecho, sería fenomenal porque permitiría lucir lo genial que está quedando el motor de composición con todas sus posibilidades. Podemos así formalizar la idea de Estilos, y cada carta con 3 (o más) "niveles". Así, el jugador podría mezclar cartas de estilos diferentes, escuchar composiciones que realmente resalten esa mezcla de estilos, y además, darle más "protagonismo" a cada pista. De hecho, ese concepto es genius. Eso haces cuando les subes en niveles a las cartas, les suman protagonismo. De hecho, deberíamos aprovechar las luces que tenemos desde arriba para mostrarlo visualmente: cuando uno tiene lvl 3 por ejemplo, su foco se enciente más. Si 2 de tres músicos tiene lvl 3: ambos focos apuntan a ellos. Es una mecánica absolutamente perfecta para la fantasía que estamos buscando transmitir con el game design. Se imprime.»

> «Habría que pensar bien en los estilos. Me gustarían: Funk, Jazz, Rock, Pop, Metal/Dark, y así para comenzar, lo importante es que se distingan y tengan identidad. Luego, las cartas bossa nova podrían ir dentro de Jazz. Si es necesario, las de Metal podrían estar "dentro" de Rock. Algo así. […] Esto es una mezcla ideal entre el game design y el sound design.»

## Material

- Cartas nuevas de Matías y Maca: `D:\Users\cebus\Downloads\new cards` (10 PNG, sin copiar al repo). Se ven cuatro fondos de color (rosa-amarillo, rojo, verde, azul) y tres mazos rotulados a mano: «Mazo básico banda completa · Pop», «Mazo tutorial · Cono y Gusano» y «Mazo banda Rock». Roles rotulados: Voz, Bajo, Guitarra, Órgano, Batería.
- Referencia: el mapa «History of Rock» de *School of Rock* (misma carpeta, `eb866445….jpg`).

## Hechos comprobados que la apoyan (2026-11-30)

- MidiGenPlay ya tiene un enum `Genre` (`Runtime/CoreScripts/MIDITrack.cs`): Rock, Pop, Jazz, Electronic, Blues, Metal, Punk, Latin, HipHop, Folk, SoulRnb, Reggae, Country, Classical.
- ALWTTT tiene `MoodTag` (`Assets/Scripts/Enums/MoodTag.cs`): Happy, Sad, Funky, Dreamy, Groovy, Dark, Tense.
- Las cartas de bajo de Conito ya tienen 3–4 variantes etiquetadas básico/medio/avanzado (PALETTE-1, `CURRENT_STATE.md`, MUSICA-1b). Es el germen de los niveles.

## 💡 Jerarquía propuesta por el agente (borrador)

| Familia (color) | Subestilos dentro | Qué la distingue al oído |
| --- | --- | --- |
| Pop (rosa-amarillo) | Pop, Balada | Pulso recto, acordes mayores, melodía que se recuerda |
| Rock (rojo) | Rock, Punk, Metal/Dark | Guitarra y batería fuertes, quintas, tempo alto |
| Funk (verde) | Funk, Disco, Soul | Slap, síncopa, la batería y el bajo mandan |
| Jazz (azul) | Swing, Bossa Nova, Blues | Walking bass, séptimas, swing |

Metal/Dark empieza dentro de Rock y se separa cuando tenga cartas propias. El color de cada familia sale de los fondos que ya pintaron Matías y Maca; falta confirmarlo con ellos.

## Ideas de Matías (contadas por Claudio, 2026-11-30)

- Que un Solo alargue la canción un loop, y otro Solo otro loop más. La Inspiración pasa a decidir también el largo de la canción.
- El Finisher sería un tipo especial de Solo que siempre cierra. Si la canción termina sin Finisher, se gana mucho menos.
- «Menos limitaciones, dejar al jugador sentirse poderoso y crear música que realmente tenga identidad.»
- Le gustó: ganar, los solos, el zoom, las animaciones, el SFX de la pausa.

Conecta con `2026-11-19_cancion_hasta_el_finisher.md` y con D40 de BALANCE-1.

## Telemetría de Matías (build 0.11.1, 28–30 nov, 18 gigs)

Copia local en `DevTelemetry/matias/` (fuera de git).

- De fábrica: 0 de 7 ganados.
- Con sus ajustes de F5: 8 de 11. Ajustes: jugadas sin límite, mano de 10, robo inicial 6, robo por turno 4, +2 cartas por jugada, +2 por loop, Inspiración inicial 1.
- Jugadas por gig: de unas 17 a unas 38.
- El jefe y su banda: 0 de 3 (el intento con ajustes dejó a Big Guy con 15 de 85).
- La Reina Gusano: 1 ganado; 1 perdido por colapso de Cohesión con la Reina a 1 de 115.

## Combos: lo que quedó decidido y lo que se guarda para después (2026-11-30)

Presentación del diseño: «Entras cuando suenas», https://claude.ai/artifact/QdAPh3D6szv5NzNFuK8DkM (privada).

- **D45 = B, «entras cuando suenas»:** una entrada cuenta en el loop donde empieza a sonar. En código desde BALANCE-1b (2026-11-30), sin jugar todavía.
- **D46 (revisada):** la demo lleva tres manos con nombre (Sección Rítmica, A media luz, Toda la banda) más Capas. Regla: la pareja cobra si suenan los dos y entró al menos uno, aunque entre alguien más.
- **D47 = A:** con los cuatro tocando no hay más combos; se cierra con el Finisher.
- **D48:** los combos se enseñan con dos avisos reactivos de primera vez.
- **D51 = A:** sale Pogo del 0.11.2 y entran los estilos mínimos (ESTILOS-0).

Guardado para después de la demo:

- **Las 15 manos exactas** (4 solos, 6 parejas, 4 tríos, la banda), cada una como fila de datos con nombre, bonus y nivel, mejorables como las manos de *Balatro*. Se encienden de a una.
- **Niveles por relación:** si dos músicos se llevan bien, su pareja sube de nivel. La historia de la banda cambia los números.
- **Breaks** (idea de Claudio): una carta calla a un músico un loop; su vuelta es el drop y vuelve a contar como entrada.
- **Niveles de carta = protagonismo**, mostrado con los focos de arriba (el foco se enciende más con el nivel; dos músicos a nivel 3, dos focos).
  Referencia visual (2026-12-01): las reglas de foco del *blocking* de Kurosawa, en [`2026-12-capturas.md`](2026-12-capturas.md).
- **«Modo por color»:** describir las cartas solo por su color antes de decidir los nombres de los estilos.
- **Pendiente de decidir:** si los estilos sustituyen a los moods (Happy, Sad…) o son un eje aparte; los gustos del público podrían leerse por estilo.
- **La frase de Claudio que quedó cortada:** «Esto puede ser bueno ya que permitir…» (sobre mezclar estilos); retomarla con él.

## Estado

Semilla con primera rebanada en plan: ESTILOS-0 (lun 7-dic) en `planning/active/DEMO-1211_Plan_de_Sesiones.md`, «Replan del 30-nov». El resto, a POST-DEMO. Claudio, 2026-11-30: «creo que por ahí va el juego».
