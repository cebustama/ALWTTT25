# Matías juega el build 0.11.1, 2026-11-29

**Tipo:** minuta (registro, no autoridad). Lo que entra en la demo lo decide el plan
(`planning/active/DEMO-1211_Plan_de_Sesiones.md`). Fuente: chat de Instagram entre Claudio y Matías
(capturas del 29-nov) y las notas de Claudio. Análisis del agente marcado ✦ IA.

Build: 0.11.1, Windows, con modo desarrollador (BUILD-ITCH-1, D33 = A). **Backend por confirmar:** al cerrar
la sesión, `ProjectSettings.asset` tenía Standalone en Mono (0), no en IL2CPP. Si el build salió con Mono, eso
explicaría que el antivirus de Matías no lo borrara, y la voz gasta más CPU (VOZ-3, D9).

## Notas de Claudio (tal como las escribió)

1. **Lo más grave: está muy difícil.** Hay que hacer al jugador sentirse más poderoso. Bajar HP, o subir el
   daño, o el escalado de los combos.
2. **Que los Finishers hagan mucho más daño.**
3. **Los combos no se entienden ni se comunican bien visualmente todavía.** Va por buen camino. Ejemplo: las
   cartas podrían brillar del mismo color **o moverse al ritmo de la música** para transmitir que funcionarán
   como un combo.
4. **Distinguir con colores** cuando la carta que se va a jugar es la misma (y por lo tanto subirá el nivel de
   la pista) o… *(la frase quedó cortada; ✦ IA supone: «o una distinta, que la reemplaza»)*.
5. **Símbolo, filtro de color o luces** asociado a si la canción está en Happy, Sad, Dark, Funky, etc., para
   que el jugador las aprenda y las asocie a colores. Afecta a los SFX.
6. **Más énfasis en el botón de Play** entre canciones.
7. **Revisar:** a veces se empieza con una carta jugada (pista ocupada). *No está seguro.*

Foto de Matías: `2026-11-29_matias_build_0.11.1/cartas_con_flechas.jpg`. Flechas sobre la carta de Bajo
(`conito_root_line`) y la de Batería (Modo por Defecto), con la de Voz en medio sin flecha. ✦ IA supone que
ilustra el punto 3 o el 4: bajo + batería es el combo SECCIÓN RÍTMICA. Por confirmar con Claudio.

## Lo que se dijo en el chat (resumen en orden)

**Dificultad**
- Matías: no ha ganado; «está difícil». Claudio: «está muy difícil, sí».
- Claudio: ahora se usan más el escudo y la cura. Matías: le gusta.
- Claudio, sobre la causa: le subió mucho la vida al público y **después bajó el número de loops**, así que
  se llega con menos puntaje.
- Matías: los solos y el zoom «están bacanes», «le agregó caleta».

**Variedad de jugadas**
- Matías: «lo que me falta es sentir que no uso siempre la misma carta».
- Matías: que algunos combos sean **multiplicador en vez de sumar**, «o cosas así».
- Matías: **cartas de composición que den escudo**, quizá las verdes: «gusano verde da inspiración y escudo».
  Claudio: buena idea.

**El límite de canciones**
- Matías: lo otro que le limita son las canciones: «deberíamos dejar libre eso». Entras con 3 canciones y, si
  no lo logras en 3, pierdes. Quitar ese límite no debería dejar al público sin espacio de respuesta: juega
  la banda y después el público.
- Claudio: lo ha pensado como una **jam infinita**; el tema es que el público tiene que actuar en algún
  momento. Matías: así te quedas hasta conquistar al público.
- Claudio: que las canciones, en vez de un número fijo de loops, **sigan hasta que juegues un Finisher**; la
  vas armando hasta cuando quieras. Matías: buena, «te pegas un buen combo».
- Claudio: el público puede actuar **entre loops**.
- Matías: **habilidades que interrumpan** en medio del turno de la banda; «sus gritos que interrumpen».
- Matías: si ganas rápido al público, **entran otros**. Claudio: las oleadas ya están en la lista.
- Matías: **respuestas con consecuencias**: el cantante tiene una carta muy buena, pero en respuesta alguien
  del público tapa a los de más atrás. Claudio: «trade off».

**Herramientas**
- Matías va a probar más el F5: lo abrió un par de veces pero no lo usó.

## Dónde cae cada cosa (✦ IA, propuesta; decide Claudio)

| # | Qué | Hogar propuesto | Ya existe |
| --- | --- | --- | --- |
| 1, 2 | Dificultad: vida del público, daño, Finishers, escalado de combos | **Sesión nueva BALANCE-1, antes de S11b** (solo números) | F5: `combo.pareja`, `combo.capas`; la vida ×1,5 de MUSICA-1 y los 2 loops de S11a (D20) |
| 3 | Combos que se ven antes de jugar: cartas que brillan igual o laten juntas | **Sesión nueva COMBOS-VER-1, antes de la prueba M6** | Contornos naranja de COMBOS-1 |
| 4 | Color para «misma carta, sube de nivel» frente a «otra carta» | Con COMBOS-VER-1 si cabe; si no, POST-DEMO C10 (IDENTIDAD-CARTAS) | `Design_Track_Card_Levels_v0_1.md` |
| 5 | Color, símbolo o luces por carácter de la canción | POST-DEMO (nuevo, bloque B o D); pide arte y SFX | — |
| 6 | Más énfasis en Play | Con COMBOS-VER-1 (es un latido en un botón) | — |
| 7 | Pista ocupada al empezar | Comprobar con el `Player.log` o la telemetría antes de darle sesión | — |
| Chat | Multiplicador en vez de sumar | BALANCE-1 (las Capas ya multiplican ×1,5) o POST-DEMO C2 | COMBOS-1 |
| Chat | Cartas verdes con escudo e Inspiración | BALANCE-1 si es solo datos; si no, POST-DEMO C3 | Escudo como estado (D18) |
| Chat | Sin límite de canciones / jam infinita | F5 ya lo permite para probar; diseño en POST-DEMO | F5 «sin límite de canciones» (DEV-TUNING-1) |
| Chat | Canción hasta el Finisher | POST-DEMO (ya registrada) | `ideas/2026-11-19_cancion_hasta_el_finisher.md` |
| Chat | Público que actúa entre loops; habilidades que interrumpen | POST-DEMO C14 (LOOP-TIMERS-1) | Base `EndOfLoop` (D24) |
| Chat | Entran otros si ganas rápido | POST-DEMO C6 (OLEADAS-1) | `ideas/2026-11-11_oleadas_y_repertorio_de_gigs.md` |
| Chat | Respuestas con consecuencias (carta fuerte → el público tapa a los de atrás) | POST-DEMO C14, anotar como contenido | — |

## Decisiones de Claudio (2026-11-29)

- **D33 = A:** el build de Matías lleva el modo desarrollador.
- **D34:** no hizo falta. El build 0.11.1 de itch.io funcionó en el PC de Matías. BUILD-ITCH-1 cerrado.
- **D35 = A:** BALANCE-1 va antes de S11b (Pogo).
- **D36 = A:** los combos visibles en la mano entran antes de la demo (COMBOS-VER-1), con el énfasis en Play.
- **D37 = B:** el color por carácter de la canción entra antes de la demo en versión mínima (un tinte).

## Pendiente de esta minuta

- Confirmar con Claudio la foto de las flechas y la frase cortada del punto 4.
- Pedir a Matías su carpeta de telemetría (botón «Abrir carpeta de telemetría») para ver en qué gig y en qué
  canción pierde.
- El plan (`DEMO-1211` y `POST-DEMO`) no se ha tocado: espera la decisión de Claudio.
