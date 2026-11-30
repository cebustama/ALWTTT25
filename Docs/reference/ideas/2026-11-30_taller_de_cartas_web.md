# Taller de cartas en la web (idea de Claudio, 2026-11-30)

**Tipo:** idea (registro, no autoridad). Hogar: POST-DEMO, Bloque A, sesión A5 (TOOLS-3). **Decisión de Claudio
(30-nov, D41):** se hace ya, en una sesión, en paralelo con BALANCE-1; arranque en
`planning/active/ARRANQUE_TALLER-CARTAS-1.md`. Las cartas desde texto con LLM quedan en A5.

## Lo que pidió Claudio

- Una web para que Matías y otros diseñen cartas con **exactamente** las opciones que hay hoy en el juego:
  ilustraciones, tipos, efectos, estados, músicos.
- Exportar a JSON y guardar ideas.
- Si una opción no existe (un efecto, una ilustración, un tipo), poder **proponerla o pedirla**, y que esas
  peticiones queden catalogadas.
- Crear, editar y exportar **mazos**.
- Como ampliación: conectar el asistente LLM de la web para crear cartas a partir de texto.

## Lo que ya existe (comprobado en el repo el 30-nov)

- Formato JSON de cartas e importación en el editor: `Assets/Scripts/Cards/LLMAuthoring/CardImportDtos.cs`
  (`CardJsonImport`, `CardBatchJsonImport`, `EffectJson`) y `Cards/Editor/CardEditorWindow.JsonImport.cs`.
- Importación de mazos: `Cards/Editor/DeckJsonImportService.cs`, `DeckEditorDtos.cs`; mazo fijo DEV-HAND-1.
- Cartas desde texto con LLM, dentro del editor de Unity: `CardEditorWindow.LLM.cs`,
  `CardLLMPromptBuilder.cs`.
- El patrón «exportar del juego y publicar una página»: el catálogo del público para Matías
  («ALWTTT ▸ Catálogo ▸ Exportar público y gigs del juego»).

## ✦ IA: cómo se haría

1. **Exportador de opciones** (Unity, menú de editor): un `opciones_cartas.json` con los enums, los
   `StatusEffectSO`, los tipos de efecto con sus campos, los músicos y las ilustraciones (miniaturas). Es la
   pieza que garantiza «exactamente lo que hay en el juego»; se regenera al cerrar sesión, como el catálogo.
2. **Página** (artefacto con base de datos compartida, como las hojas de oído): formulario generado desde ese
   JSON, vista previa de la carta, guardar, exportar en el formato de `CardJsonImport`.
3. **Peticiones**: cada desplegable con «otra… (proponer)», que guarda una ficha (qué, para qué carta, quién).
4. **Mazos**: lista de ids con cantidades, exportada en el formato del mazo fijo.
5. **Opcional, al final**: cartas desde texto, reutilizando el prompt de `CardLLMPromptBuilder`.

Riesgos: que la web y el juego se desincronicen (lo evita el paso 1); el editor de efectos es la parte cara;
y una carta de composición no se puede juzgar sin oírla (para eso están el Banco de Cartas y ENSAYO-1).
Estimación: 2 sesiones para 1–4; 1 más para el paso 5.

## Ampliación pedida el 30-nov, al cerrar TALLER-CARTAS-1 (Claudio)

- **Hecho en la página:** las ilustraciones van por músico (Ziggy: `Voz` y `Ziggy`; Conito: `Guitarra` y
  `Conito`; Sibi: `Organo` y `Sibi`; Robot C2: `Bateria` y `RobotC2`). Al elegir el músico se carga sola una
  suya (arte a toda la carta si es composición, dibujo de ventana si es habilidad o final) y la ventana de
  ilustraciones muestra solo las suyas, con un botón para ver las comunes. El mapa vive en la página
  (`MUS_ART` en `taller.html`): si se crea una carpeta nueva de arte, hay que añadirla ahí.
- **Idea, sin sesión todavía: cartas sin músico.** Cuando el músico sea «otro» o «cualquiera», el taller
  podría ofrecer dos familias nuevas:
  - **Cartas de SFX.**
  - **Cartas de enemigo:** el público (p. ej. el Jefe y sus Secuaces) las mete en tu mazo; si no las juegas,
    hacen efecto. Son como *Ethereal* con efectos (Ethereal hoy no tiene código detrás: solo es una
    etiqueta de tooltip). Ya hay arte de varias: `neutral3`, `neutral4`, `neutral5` en `_Shared`.
  - Necesita diseño y código antes que taller: qué pasa al final del turno con la carta no jugada, quién la
    añade y cuándo, y cómo se ve. Propuesta: va a POST-DEMO como sesión propia; el taller solo la ofrece
    cuando el juego la soporte.
