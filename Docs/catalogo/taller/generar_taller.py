"""TALLER-CARTAS-1 (2026-11-30): builds the web card workshop from the Unity export.

Usage:  python Docs/catalogo/taller/generar_taller.py <out_dir>

Reads  Docs/catalogo/opciones_cartas.json  (menu ALWTTT > Catálogo > Exportar opciones de cartas)
Writes <out_dir>/index.html     (copy of taller.html, the page source)
       <out_dir>/opciones.json  (the export plus small thumbnails as data URIs: D42 = A)

Then publish <out_dir>/index.html with files {"opciones.json": <out_dir>/opciones.json}
to the URL in Docs/catalogo/taller/URL.txt (same URL every time).
"""
import base64
import io
import json
import shutil
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[3]          # D:/Projects/ALWTTT25
HERE = Path(__file__).resolve().parent
EXPORT = ROOT / "Docs" / "catalogo" / "opciones_cartas.json"

ART_BOX = (200, 200)    # illustration thumbnail, fits inside
ICON_BOX = (48, 48)     # status icon
FACE_SIZE = (306, 474)  # half of Matías's 612x948 card canvas: frames and full-card art
FULL_ASPECT = 612 / 948 # CardBase.IsFullArtSprite: this shape (±0.02) covers the whole card
ART = ROOT / "Assets" / "Art" / "Cards"
LABELS = ["bajo", "bateria", "guitarra", "organo", "voz"]


def thumb(asset_path: str, box) -> str:
    if not asset_path:
        return ""
    src = ROOT / asset_path
    if not src.is_file():
        return ""
    try:
        im = Image.open(src)
        im = im.convert("RGBA")
        bbox = im.getbbox()                          # trim transparent margins
        if bbox:
            im = im.crop(bbox)
        im.thumbnail(box, Image.LANCZOS)
        buf = io.BytesIO()
        im.save(buf, "WEBP", quality=80, method=6)
        return "data:image/webp;base64," + base64.b64encode(buf.getvalue()).decode("ascii")
    except Exception as ex:                          # a broken PNG must not stop the page
        print(f"  ! {asset_path}: {ex}")
        return ""


def face(src: Path, quality=78) -> str:
    """Uncropped, resized to the card canvas, so it lines up with the frames."""
    if not src.is_file():
        print(f"  ! falta {src}")
        return ""
    im = Image.open(src).convert("RGBA").resize(FACE_SIZE, Image.LANCZOS)
    buf = io.BytesIO()
    im.save(buf, "WEBP", quality=quality, method=6)
    return "data:image/webp;base64," + base64.b64encode(buf.getvalue()).decode("ascii")


def is_full_art(asset_path: str) -> bool:
    try:
        w, h = Image.open(ROOT / asset_path).size
        return h > 0 and abs(w / h - FULL_ASPECT) <= 0.02
    except Exception:
        return False


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)

    data = json.loads(EXPORT.read_text(encoding="utf-8-sig"))

    cache = {}
    for il in data.get("illustrations", []):
        il["thumb"] = cache.setdefault(il["path"], thumb(il["path"], ART_BOX))
        if is_full_art(il["path"]):
            il["face"] = face(ROOT / il["path"], 72)
    # The game's card face (CardCanvas.prefab, CardBase.ApplyFaceLayout): Matías's frames,
    # the track words and the cost glow.
    data["faceArt"] = {
        "frames": {k: face(ART / "Marcos" / f"marco_{k}.png") for k in ("habilidad", "composicion", "neutral")},
        "labels": {k: thumb(str((ART / "Rotulos" / f"rotulo_{k}.png").relative_to(ROOT)), (263, 55)) for k in LABELS},
        "brillo": thumb(str((ART / "Simbolos" / "brillo.png").relative_to(ROOT)), (55, 84)),
    }
    for st in data.get("statuses", []):
        st["icon"] = thumb(st.get("iconPath", ""), ICON_BOX)

    (out / "opciones.json").write_text(json.dumps(data, ensure_ascii=False, separators=(",", ":")),
                                       encoding="utf-8")
    shutil.copyfile(HERE / "taller.html", out / "index.html")

    size = (out / "opciones.json").stat().st_size
    print(f"OK: {len(data.get('illustrations', []))} ilustraciones, {len(data.get('statuses', []))} estados, "
          f"{len(data.get('cards', []))} cartas, {len(data.get('styleBundles', []))} estilos; "
          f"opciones.json = {size/1024:.0f} KB; exportado en Unity {data.get('exportedAt')}")
    for w in data.get("warnings", []):
        print("  aviso:", w)


if __name__ == "__main__":
    main()
