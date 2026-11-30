# Arranque: TALLER-CARTAS-1, el taller de cartas en la web

Sesión única, **en paralelo con BALANCE-1** (decisión de Claudio, 2026-11-30: D41 = hacerlo ya, si cabe en una
sesión). Idea completa: `reference/ideas/2026-11-30_taller_de_cartas_web.md`. Hogar en el plan: POST-DEMO A5.

## Pegar en la sesión nueva

```
Mode: IMPLEMENTATION (herramienta de editor + página web). TALLER-CARTAS-1: una web donde Matías y otros
diseñan cartas y mazos con las opciones exactas del juego y las exportan en JSON.

Contexto: el formato JSON de cartas y su importación ya existen en el editor de Unity
(Cards/LLMAuthoring/CardImportDtos.cs, Cards/Editor/CardEditorWindow.JsonImport.cs,
Cards/Editor/DeckJsonImportService.cs). Falta sacarlo de Unity. Hay un precedente del patrón «exportar del
juego y publicar una página»: el catálogo del público (memoria «catalogo-del-publico»).
En paralelo corre BALANCE-1 en otra sesión, con el editor de Unity abierto y en Play.

Decisiones cerradas: D41 = se hace ahora, en una sola sesión. Lo que no quepa vuelve a POST-DEMO A5.
Abierto: D42 (¿las ilustraciones van como miniaturas dentro de la página o solo por nombre?) y D43 (¿quién
puede escribir: enlace compartido con Matías, o cualquiera con el enlace?).

Alcance, en este orden; se corta por abajo si no cabe:
1. Exportador de opciones (menú de editor «ALWTTT ▸ Catálogo ▸ Exportar opciones de cartas»): un JSON con
   enums, tipos de efecto y sus campos, estados (StatusEffectSO), músicos e ilustraciones.
2. Página (artefacto con base de datos compartida): formulario generado desde ese JSON, vista previa,
   guardar, exportar en el formato de CardJsonImport.
3. «Otra… (proponer)» en cada desplegable: guarda una ficha de petición.
4. Mazos: cartas con cantidades, exportados en el formato del mazo fijo (DEV-HAND-1).
Fuera de alcance: cartas desde texto con LLM (queda en A5), editar cartas dentro del juego.

Restricciones: no tocar archivos que use BALANCE-1 (GigManager, MeterTuningSO, DevTuning, datos de gigs y de
público); solo archivos nuevos bajo Assets/Scripts/Cards/Editor/ y la página. Avisar a Claudio antes de crear
un .cs: Unity recompila y corta el Play de la otra sesión. No escribir .meta; no editar MidiGenPlay; sin
commit ni push sin pedirlo; pasos de editor uno a uno. Sesión de herramienta: se salta buscar-referencias, y
se dice.
Primero: leer este archivo y la idea, leer CardImportDtos.cs entero, y proponer el esquema del JSON de
opciones antes de escribir nada.
```

## Lo has logrado si

- Claudio corre el menú y sale `opciones_cartas.json` sin errores.
- En la página se arma una carta de acción y una de composición solo con desplegables, y el JSON exportado
  **se importa en el Card Editor sin tocarlo a mano**. Esta es la prueba que manda.
- Una petición («falta el efecto X») queda guardada y se ve en la lista.
- Un mazo exportado carga como mazo fijo.

## Riesgos

- El editor de efectos: cada tipo tiene campos distintos. Si se alarga, primera versión con los 3 o 4 tipos
  más usados y el resto como petición.
- Dos sesiones sobre el mismo repo: esta no hace commit de archivos ajenos; al cerrar, commit solo de lo suyo.

## Cierre

- `Herramientas_de_prueba.md`: una fila para el taller y el menú de exportar.
- POST-DEMO A5: marcar lo hecho y dejar lo que falte (LLM).
- Enlace a Matías; regenerar las opciones al cerrar cada sesión que añada cartas, estados o efectos.
- `proyectos.md`, `foco.md` y la página de frentes.
