# Capturas — noviembre de 2026

## 2026-11-28 · «Modo foto» de ALWTTT: guardar y compartir la canción del gig
- **Tipo y origen:** idea de Claudio, a partir del video GDC 2019 «Marvel's Spider-Man: A Technical Postmortem», Elan Ruskin (Insomniac), https://youtu.be/KDhKyIZd3O8, min. 45:36–48:30. Entrada principal en [`Islands/Documentation~/research/2026-11-capturas.md`](../../../../Islands/Documentation~/research/2026-11-capturas.md).
- **Lo que dijo Claudio:** «Me parece interesante la idea de "modo foto" pero adaptada a ALWTTT, podría ser una canción completa que puedas guardar y compartir.»
- **Qué cuenta el video:** el modo foto de *Spider-Man* empezó mínimo (cámara y unas pegatinas) y creció como una sopa de piedra: cada equipo aportó lo suyo (caras, luz para selfies, filtros). Salió desde el primer día y, como la gente lo compartía en redes justo cuando empezaba la publicidad, fue un gran impulso para el lanzamiento. Ruskin: los programadores lo infravaloran; «no es una historia técnica, es una historia social».
- 💡 agent · **Uso posible aquí:**
  - Al acabar un gig, guardar la canción que sonó (generada por las cartas jugadas) y poder escucharla o compartirla.
  - Dos caminos que ya tienen base: **(a)** como receta (semilla + cartas + ajustes), porque MidiGenPlay es determinista y la misma entrada da la misma canción: pesa poco, pero solo se oye dentro del juego; **(b)** como archivo `.mid`/audio, a partir del volcado `DevDumpMidi` que ya existe (`Docs/reference/Herramientas_de_prueba.md`): se comparte fuera del juego.
  - Sopa de piedra: empezar con lo mínimo (el MIDI) y dejar que crezca la «portada» del single: nombre de la canción con el generador de texto, la banda y el local del gig.
- **Te cuestiono:** compartir audio pide renderizar el soundfont, algo que la build todavía no hace; la receta es barata pero se rompe si cambia el generador (cualquier cambio de MidiGenPlay que no sea byte-idéntico cambia las canciones guardadas).
- **Estado:** semilla, después de la demo del 11-dic.

## 2026-11-28 · Lemmings: el tutorial hecho de niveles difíciles y el exceso de habilidades
- **Tipo y origen:** video, GDC 2019, «Classic Game Postmortem: Lemmings», Mike Dailly (DMA Design), https://youtu.be/ybs5FR-uUNI (52 min). Transcripción leída entera.
- **Lo que dijo Claudio:** «Perfecto. Guarda en todas tus recomendaciones».
- **Qué es:** el postmortem de primera mano de *Lemmings* (Amiga, 1991) y *Lemmings 2*.
- **En sencillo:**
  - Personajes diminutos (8×8 → ~10 píxeles) y 100 en pantalla a la vez (2:52, 8:47); 4 colores por velocidad (7:05).
  - **El tutorial salió de los niveles difíciles (14:58–16:28):** los diseñadores solo hacían niveles imposibles; Gary Timmons los repitió en versiones simples (una o dos habilidades, «justo en el clavo») y añadió niveles de entrada como «solo cavar». Sin flechas ni texto: se aprende jugando. Así lo jugaban niños de 5 años y familias enteras. Dailly cree que fue de los primeros tutoriales (no comprobado).
  - **Editor dentro del juego (16:56):** Escape para pasar de jugar a editar y volver; los niveles se ajustan píxel a píxel y necesitan esa vuelta rápida.
  - **Demasiadas habilidades en Lemmings 2 (31:04):** «se podían haber doblado las del primero y mantener el equilibrio»; acabaron añadiendo habilidades a niveles que no las necesitaban. *Lemmings 3* agrandó a los personajes y perdió el encanto (43:34).
  - **Emergencia no buscada (40:17):** la nieve decorativa se acumulaba y hacía de rampa, así que sobraban los constructores; hubo que quitarla.
  - Sonido: la madre de Scott Johnson grabó las voces, aceleradas (50:55).
- 💡 **Uso posible aquí:**
  - **S11 y después:** el botón Tutorial (S10) ya enseña jugando; la receta de Lemmings es una carta o regla nueva por gig, sin texto, y repetir un gig difícil en versión fácil como entrada.
  - **Antes de sumar cartas:** cada carta nueva necesita un gig que la pida; si no, es la lección de *Lemmings 2*.
  - **Card Bench** como «editor dentro del juego»: la vuelta rápida jugar ↔ ajustar es lo que lo hace valer.
- **Conecta con:** [banco-ideas-juego, idea #60 «Juego ovejero»](../../../../banco-ideas-juego/2026-10-24-desde-keep.md) (bandada que se pierde; Lemmings es su antecedente); [cuaderno-injusticia, nota del mito de los lemmings](../../../../cuaderno-injusticia/notas/2026-11-28-lemmings-mito-disney.md).
- **Estado:** semilla (después de la demo, salvo lo del tutorial si cabe en S11).

## 2026-11-02 · Sorpresa, incertidumbre y lo que siente el público
- **Tipo y origen:** artículo (Daikoku y Tanaka 2026, *Thinking Skills and Creativity* 60, 102103; doi:10.1016/j.tsc.2025.102103), visto en Instagram y leído entero.
- **Qué es:** las progresiones predecibles se oyen más bellas y agradables; las impredecibles suben la activación (arousal). El «sentirse creativo» apenas cambia.
- 💡 **Uso posible aquí (después de la demo):** dos tipos de público, uno que premia lo familiar y otro que premia la sorpresa, leyendo una medida de sorpresa de la progresión que suena. Nada decidido.
- **Nota principal:** [MidiGenPlay](../../../../MidiGenPlay/MidiGenPlay/Documentation~/research/2026-11-02_Daikoku_Tanaka_Creativity_Body_Maps.md)
- **Estado:** semilla.

## 2026-11-02 · Cheung y colegas (2019): incertidumbre × sorpresa
- **Tipo y origen:** artículo (*Current Biology* 29(23); doi:10.1016/j.cub.2019.09.067), leído entero.
- **Qué es:** el placer de un acorde depende de la sorpresa *y* de la incertidumbre previa (silla de montar): romper una expectativa clara agrada, resolver tras estar perdido agrada, sorprender cuando ya estás perdido desagrada.
- 💡 **Uso posible aquí (después de la demo):** que cada carta de composición declare qué quiere transmitir (familiar, remate, resolución, desconcierto) y que el público tenga gusto por esas zonas; hoy ningún eje de gusto lee la armonía (`SSoT_Audience_and_Reactions.md` §6.1).
- **Nota principal:** [MidiGenPlay](../../../../MidiGenPlay/MidiGenPlay/Documentation~/research/2026-11-02_Cheung_2019_Uncertainty_Surprise_Pleasure.md)
- **Estado:** semilla.

## 2026-11-17 · El público que «envía» a los músicos: Oliveros, *Sonic Meditations* (1971)
- **Tipo y origen:** enlace (PDF), partitura leída entera. Nota principal: [MidiGenPlay](../../../../MidiGenPlay/MidiGenPlay/Documentation~/research/2026-11-17-oliveros-sonic-meditations.md)
- **Qué es:** en *Telepathic Improvisation* (meditación III), el público intenta influir en los músicos deseando una altura, cuándo empezar o parar, el volumen, la calidad del sonido o un carácter emocional; los músicos tocan notas largas solo cuando «oyen» algo.
- 💡 **Uso posible aquí (después de la demo):** es casi literal el público con gustos que empuja a la banda ([público con rol](2026-10-30_publico_con_rol.md)). Para la nave ([música de ambiente](2026-11-17_musica_ambiente_nave.md)): *The Greeting* (IX), un tono por miembro de la banda que entra, y *Energy Changes* (XIII), sonidos que solo aparecen cuando algo los dispara.
- **Estado:** semilla.

## 2026-11-17 · Sonar hasta que sea palabra: Oliveros, *Deep Listening* (2005), para Zig
- **Tipo y origen:** archivo PDF de Claudio, leído entero. Nota principal: [MidiGenPlay](../../../../MidiGenPlay/MidiGenPlay/Documentation~/research/2026-11-17-oliveros-deep-listening.md)
- **Qué es:** *Cross Overs* (1996) pide sonar un sonido hasta que sea palabra y una palabra hasta que sea sonido; el *toning* sostiene una vocal todo un aliento.
- 💡 **Uso posible aquí (después de la demo):** un modo de Zig que pase del zigués sin sentido a sílabas que casi son palabras y vuelta, en el Taller de melodías; el *toning* como modo de voz. Y *Sound Cycles* (sola, en diálogo, juntos) como tres maneras de que la banda se escuche, ya en la cola de MidiGenPlay.
- **Estado:** semilla.

## 2026-11-28 · 33 standards de jazz: lecciones que podrían ser cartas
- **Tipo y origen:** vídeo (Learn Jazz Standards, «I Ranked EVERY Jazz Standard You Need to Know», https://youtu.be/zu1dTdB2-Ic). Nota principal: [Music Lab](../../../../Music%20Lab/Repertorio/2026-11-28-standards-de-jazz-candidatos.md); en el motor: [MidiGenPlay](../../../../MidiGenPlay/MidiGenPlay/Documentation~/research/2026-11-capturas.md) (misma fecha).
- **Lo que dijo Claudio:** «registrar que queremos aprender de ellos para MidiGenPlay y ALWTTT».
- **Qué es:** 33 standards clasificados por las lecciones de armonía que sirven para otros temas (ii–V, backdoor, disminuido de paso, rhythm changes, modal).
- 💡 **Uso posible aquí (después de la demo):**
  - **Cartas de recurso armónico**, hermanas de **Jazz Funk**: «Puerta de atrás» (backdoor: resuelve sin tensión), «Rhythm Changes», «Vamp modal», «Pasos de Coltrane». Cada una toca la regla, no la canción.
  - **La curva de aprendizaje del vídeo como progresión del mazo:** primero el ii–V, después el backdoor y el disminuido, al final *Giant Steps*. La banda «aprende» recursos como un músico.
  - **Público que reconoce standards:** un público de club de jazz que premia lo familiar (rhythm changes, ii–V) frente a otro que premia la sorpresa. Enlaza con Cheung 2019 y Daikoku y Tanaka, más arriba.
  - **Grooves** para gigs de club: bossa, 6/8, swing rápido.
- **Estado:** semilla. Después de la demo; no cambia el foco (S11).

## 2026-11-28 · La acción como conversación (*Fury Road*)
- **Tipo y origen:** video, *Just Write*, «What Writers Should Learn From Mad Max: Fury Road» (https://youtu.be/9u6DwJOs604, min. 6:46–7:42).
- **Qué es:** en *Fury Road* las peleas funcionan como diálogo, en una cadena clara de acción y reacción.
- 💡 **Uso posible aquí (criterio de pulido, S11 o después):** que cada jugada del gig se lea como una réplica. La banda juega, el público responde de forma visible, y el siguiente movimiento contesta a esa respuesta.
- **Nota principal:** [videojuego-colonizacion](../../../../videojuego-colonizacion/historia/2026-11-capturas.md) (entrada «Los objetos que cambian de manos»).
- **Estado:** semilla.

## 2026-11-28 · Vientos funk y wah (*Marvel vs Capcom 2*)
- **Tipo y origen:** video de Charles Cornell (https://youtu.be/E1cR1V7PRyU).
- 💡 **Uso posible aquí (después de la demo):** un instrumento de vientos funk en el soundfont del juego, por ejemplo para la carta Jazz Funk. Los sonidos del juego original son de Capcom, así que la demo no puede usarlos.
- **Nota principal:** [Music Lab, Tonos](../../../../Music%20Lab/Tonos/funk-wah-y-vientos.md).
- **Estado:** semilla.
