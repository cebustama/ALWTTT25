# Arranque: build para Matías en itch.io

**✅ Cerrada el 2026-11-29.** Build 0.11.1 (Product Name «A Long Way To The Top», con `ALWTTT_DEV`; D33 = A; **backend por confirmar:** al cerrar, `ProjectSettings.asset` tenía Standalone en Mono, no en IL2CPP) subido a itch.io con la página restringida; Matías lo descargó y lo jugó sin problemas de antivirus (D34 no hizo falta). Su feedback: `reference/reuniones/2026-11-29_matias_build_0.11.1.md`. Los pasos de abajo sirven de receta para los builds siguientes. Siguiente: `ARRANQUE_BALANCE-1.md`.

Sesión corta de S11 (después del 2026-11-28). Objetivo: que Matías pueda descargar y jugar el build de hoy aunque su antivirus haya borrado el .exe del build anterior compartido por Drive. Después de esto sigue Pogo (D17).

## Pegar en la sesión nueva

```
Mode: TESTING / VALIDATION. BUILD-ITCH-1: build de Windows para Matías, subido a una página privada de itch.io.

Contexto: S11 cerró el 28-nov con el ritmo de la canción (D20–D28), la interfaz del público y de los músicos
(D29–D32) y LOOP-COMPASES-1 resuelto en MidiGenPlay. Todo jugado. Matías no puede abrir los builds por Drive
desde que el build usa IL2CPP (16-nov, VOZ-3): su antivirus borra el .exe o GameAssembly.dll.

Decisiones cerradas: compartir por itch.io con la página restringida (no pública).
Abierto: D33 (¿build con modo desarrollador, F12, para Matías?) y D34 (si el antivirus vuelve a borrarlo,
¿build Mono solo para él?).

Restricciones: pasos de editor uno a uno; sin commit ni push sin pedirlo; no escribir .meta.
Primero: leer este archivo y guiar a Claudio paso a paso, un objetivo inmediato cada vez.
```

## Decisiones abiertas

| | Qué decidir | Opciones | Recomendación |
| --- | --- | --- | --- |
| **D33** | ¿El build de Matías lleva el modo desarrollador (`ALWTTT_DEV`)? | **A:** sí, F12, F5 y atajos; sirve para probar diseño. **B:** no, como lo verá el público de la demo. | **A** para Matías, que diseña encuentros; **B** para la demo de Discord del 11-dic. |
| **D34** | Si el antivirus borra también el build de itch.io. | **A:** que Matías lo restaure de la cuarentena y añada una excepción. **B:** build con Mono solo para él. | **A** primero (dos minutos); **B** si no puede o no quiere. |

## Pasos

### 1. Dejar el proyecto listo para el build
1. `Assets/Settings/Gig/GigDevSettings`: desmarcar **Use Fixed Deck**, **Debug Instrument Picker** y **Debug Musician Volume**. Las cartas de prueba (Test Cards Mode) en **Off**.
2. El guardián de builds (`DevSettingsBuildGuard`) avisa si queda algún interruptor de prueba encendido: elegir «apagar y construir».
3. Jugar un gig de principio a fin en el editor (smoke de humo): suena, los números de Vibe y las barras se ven bien, Medio Tiempo acorta el loop a 4 compases sin silencio.

### 2. Construir
1. **File ▸ Build Profiles ▸ Windows**. Comprobar en **Player Settings**: Company «ALWTTT Team», Product «ALWTTT25» (quizá conviene «A Long Way To The Top»: es lo que verá Matías en la ventana) y la versión (`bundleVersion`, ahora 1.0; sugerencia: `0.11.1`).
2. Scripting Backend: **IL2CPP** (decisión D9 de VOZ-3: la voz gasta la mitad de CPU). Solo para D34 = B: Mono.
3. Carpeta de salida **fuera del proyecto**, por ejemplo `D:\Builds\ALWTTT_2026-11-28\`.
4. Al terminar, borrar de la carpeta las que **no se envían**: `ALWTTT25_BackUpThisFolder_ButDontShipItWithYourGame` y `ALWTTT25_BurstDebugInformation_DoNotShip` (si existen).
5. Abrir el .exe del build y jugar un minuto. El log del jugador está en `%USERPROFILE%\AppData\LocalLow\ALWTTT Team\ALWTTT25\Player.log`.
6. Comprimir la carpeta en un .zip (clic derecho ▸ Comprimir).

### 3. Subir a itch.io
1. Entrar en itch.io (crear cuenta si no hay) ▸ **Dashboard ▸ Create new project**.
2. Título «A Long Way To The Top» (o el de trabajo); **Kind of project: Downloadable**; **Classification: Games**; **Pricing: No payments**.
3. **Uploads ▸ Upload files**: el .zip; marcar **Windows**.
4. **Visibility & access: Restricted** con contraseña (o invitando a la cuenta de Matías). No «Public».
5. **Save**, abrir la página con el enlace y probar la descarga en el propio PC.
6. Mandar a Matías el enlace y la contraseña por el canal del equipo (no en público).

### 4. Si el antivirus de Matías lo borra (D34)
- Preguntarle qué antivirus y qué nombre de detección le sale (para saber si es un falso positivo conocido de IL2CPP).
- A: restaurar de la cuarentena + excepción para la carpeta del juego.
- B: build con Mono (paso 2.2) y subirlo como un segundo archivo en la misma página.
- Si Windows SmartScreen («Windows protegió su PC»): «Más información ▸ Ejecutar de todas formas». La solución de fondo (firmar el .exe) está apuntada en POST-DEMO.

## Cierre

- Matías abre el juego y juega un gig. Si algo falla, su `Player.log`.
- `proyectos.md`, `foco.md` y la página de frentes al día.
- Pendientes de S11 que siguen abiertos: Pogo y el resto de gigs (D17), zoom para mini jefes y la Reina (D19), textos ✦ IA a «Textos pendientes» (Escudo, gritos, «¡CONVENCIDO!», Medio Tiempo con compases), catálogo vivo (correr «ALWTTT ▸ Catálogo ▸ Exportar público y gigs del juego» y regenerar: los `Elenco_*.json` tienen números viejos), barra vertical de Matías (pedido), revisión sprite a sprite de Robot y Ziggy, y el cierre de S11 (CURRENT_STATE, SSoTs, arranque de S12).
