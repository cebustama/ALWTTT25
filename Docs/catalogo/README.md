# Catálogo del público

Página viva con todo el público y todos los gigs: lo que está en el juego (con sus números reales) y los diseños pendientes. Es para trabajar con Matías y con quien diseñe encuentros. **No es autoridad**: manda lo que hay en Unity y en los SSoTs. La página es una vista de esos datos.

- **Página publicada:** https://claude.ai/artifact/HzEaSyYeVenvRfy6YJwK6G (también en `URL.txt`).
- **Se actualiza al cerrar cada sesión que toque el público o los gigs** (Claudio, 2026-11-27).

| Archivo | Qué es |
| --- | --- |
| `export_juego.json` | Volcado de Unity: menú `ALWTTT ▸ Catálogo ▸ Exportar público y gigs del juego` (`Assets/Scripts/Editor/S11_CatalogoTool.cs`). Si existe, manda sobre los `Elenco_*.json`. |
| `disenos_publico.json` | Diseños que aún no están en el juego. Al implementar uno, rellenar `inGameId` (personaje) o `inGameEncounter` (gig). |
| `plantilla.html` | Diseño de la página. |
| `generar_catalogo.py` | `python Docs/catalogo/generar_catalogo.py [salida.html]` desde la raíz del repo. |

El HTML generado lleva los dibujos incrustados (~0,5 MB). Por eso no se versiona: se genera y se publica.
