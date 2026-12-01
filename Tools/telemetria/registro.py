"""Registro acumulado de partidas: cada gig de la telemetría, guardado una sola vez y etiquetado
con la sesión de trabajo en la que se jugó, para medir el cambio real entre sesiones.

DevTelemetry/ está fuera de git y se borra o se pierde; este registro vive en git
(Docs/telemetria/) y no olvida nada:

  partidas.jsonl  cada gig en bruto, tal como lo escribió el juego, más un bloque "_registro"
                  (sesión, origen, cuándo se registró, commit). Sin duplicados: la clave es
                  sessionId + timestampUtc. Los indicadores nuevos se calculan sobre esto.
  registro.csv    una fila por gig con los números que se comparan (abre en Excel).
  REGISTRO.md     resumen por sesión y encuentro, y los últimos gigs. Se regenera solo.

Uso:
  python Tools/telemetria/registro.py                          # registra los gigs nuevos (sin etiqueta)
  python Tools/telemetria/registro.py --sesion ETEREA-1        # los nuevos, etiquetados con la sesión
  python Tools/telemetria/registro.py --carpeta <DevTelemetry de Matías> --origen matias
  python Tools/telemetria/registro.py --etiquetar 2026-11-30T22:06 ETEREA-1   # reetiqueta por prefijo de hora UTC
  python Tools/telemetria/registro.py --comparar BALANCE-1 ETEREA-1           # diferencias por encuentro

Para añadir una métrica: una entrada en METRICAS. Se recalcula para todas las partidas,
también las viejas (si el dato no existe en su esquema, queda vacío).
"""
import argparse
import csv
import datetime as dt
import glob
import io
import json
import os
import subprocess
import sys
from collections import OrderedDict, defaultdict

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CARPETA = os.path.join(RAIZ, "DevTelemetry")
DESTINO = os.path.join(RAIZ, "Docs", "telemetria")
PARTIDAS = os.path.join(DESTINO, "partidas.jsonl")
CSV = os.path.join(DESTINO, "registro.csv")
MD = os.path.join(DESTINO, "REGISTRO.md")
SIN = "sin etiquetar"


# ─── Métricas: (columna, función gig -> valor o None) ────────────────────────

def _songs(g):
    return [s for s in (g.get("balance") or {}).get("songs", []) if s.get("end")]


def _publico(g):
    """[(max, restante, convencido)] al final: del bloque balance (v4) o de audience (v1+)."""
    s = _songs(g)
    if s:
        return [(m["max"], m["remaining"], m["convinced"]) for m in s[-1]["end"]]
    return [(a.get("maxVibe", 0), a.get("endVibe", 0), a.get("convinced", False)) for a in g.get("audience") or []]


def m_margen(g):
    p = _publico(g)
    vida = sum(x[0] for x in p)
    return round(100 * sum(x[0] - x[1] for x in p) / vida) if vida else None


def m_jugadas_antes_play(g):
    if g.get("schemaVersion", 0) < 4:
        return None
    return sum(1 for p in g.get("plays", []) if p.get("loop", 0) == 0)


def m_bignum_fallos(g):
    if g.get("schemaVersion", 0) < 4:
        return None
    return sum(1 for s in (g.get("balance") or {}).get("songs", []) for l in s.get("loops", [])
               if l.get("bigNumPromised", -1) >= 0 and l["bigNumPromised"] != l["bigNumAfter"])


def m_finishers(g):
    if g.get("schemaVersion", 0) < 4:
        return None
    return sum(len(s.get("finishers", [])) for s in (g.get("balance") or {}).get("songs", []))


METRICAS = [
    ("encuentro", lambda g: g.get("encounterLabel")),
    ("ganado", lambda g: 1 if g.get("won") else 0),
    ("causa", lambda g: g.get("lossCause") or ""),
    ("canciones", lambda g: g.get("songsCompleted")),
    ("requeridas", lambda g: g.get("requiredSongCount")),
    ("loops", lambda g: g.get("loopsPlayed")),
    ("jugadas", lambda g: len(g.get("plays") or [])),
    ("jugadas_antes_play", m_jugadas_antes_play),
    ("convencidos", lambda g: sum(1 for x in _publico(g) if x[2])),
    ("publico", lambda g: len(_publico(g))),
    ("vida_publico", lambda g: sum(x[0] for x in _publico(g))),
    ("margen_pct", m_margen),
    ("finishers", m_finishers),
    ("bignum_fallos", m_bignum_fallos),
    # [ETEREA-1] cartas etéreas que se desvanecieron sin jugarse ("" = registro anterior a v5)
    ("desvanecidas", lambda g: "" if g.get("schemaVersion", 0) < 5 else len(g.get("fades") or [])),
    # [ETEREA-2] cartas que el público metió en la mano o el mazo ("" = registro anterior a v6)
    ("recibidas", lambda g: "" if g.get("schemaVersion", 0) < 6 else len(g.get("received") or [])),
    ("banda", lambda g: "+".join(g.get("roster") or [])),
    ("de_fabrica", lambda g: "" if g.get("factory") is None else (1 if g["factory"] else 0)),
    ("ajustes", lambda g: g.get("tuning") or ""),
    ("cartas_test", lambda g: " ".join(sorted({p["cardId"] for p in g.get("plays", [])
                                                if p["cardId"].lower().startswith(("test", "dev_"))}))),
]


# ─── Lectura y escritura ─────────────────────────────────────────────────────

def clave(g):
    return f"{g.get('sessionId')}|{g.get('timestampUtc')}"


def leer_registro():
    if not os.path.exists(PARTIDAS):
        return []
    with io.open(PARTIDAS, encoding="utf-8") as f:
        return [json.loads(l) for l in f if l.strip()]


def leer_carpeta(carpeta):
    gigs = []
    for ruta in sorted(glob.glob(os.path.join(carpeta, "gig_runs_*.jsonl"))):
        with io.open(ruta, encoding="utf-8-sig") as f:
            gigs += [json.loads(l) for l in f if l.strip()]
    return gigs


def commit():
    try:
        h = subprocess.run(["git", "-C", RAIZ, "rev-parse", "--short", "HEAD"],
                           capture_output=True, text=True).stdout.strip()
        sucio = subprocess.run(["git", "-C", RAIZ, "status", "--porcelain", "--", "Assets"],
                               capture_output=True, text=True).stdout.strip()
        return h + ("+cambios" if sucio else "")
    except Exception:
        return ""


def guardar(todas):
    os.makedirs(DESTINO, exist_ok=True)
    todas.sort(key=lambda g: g.get("timestampUtc") or "")
    with io.open(PARTIDAS, "w", encoding="utf-8", newline="\n") as f:
        for g in todas:
            f.write(json.dumps(g, ensure_ascii=False, separators=(",", ":")) + "\n")
    with io.open(CSV, "w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f, delimiter=";")
        w.writerow(["utc", "sesion", "origen", "esquema"] + [c for c, _ in METRICAS] + ["commit", "nota"])
        for g in todas:
            r = g["_registro"]
            w.writerow([g.get("timestampUtc", "")[:19], r["sesion"], r["origen"], g.get("schemaVersion")]
                       + [_val(fn, g) for _, fn in METRICAS] + [r.get("commit", ""), r.get("nota", "")])
    with io.open(MD, "w", encoding="utf-8", newline="\n") as f:
        f.write(informe(todas))


def _val(fn, g):
    try:
        v = fn(g)
    except Exception:
        v = None
    return "" if v is None else v


def fila(g):
    return OrderedDict((c, _val(fn, g)) for c, fn in METRICAS)


# ─── Informe ─────────────────────────────────────────────────────────────────

def agregados(gigs):
    """Por encuentro: n, % ganados, margen medio, loops medios."""
    por = defaultdict(list)
    for g in gigs:
        por[g.get("encounterLabel") or "?"].append(fila(g))
    out = {}
    for enc, fs in por.items():
        marg = [f["margen_pct"] for f in fs if f["margen_pct"] != ""]
        loops = [f["loops"] for f in fs if f["loops"] != ""]
        out[enc] = dict(n=len(fs), ganados=sum(f["ganado"] for f in fs),
                        margen=sum(marg) / len(marg) if marg else None,
                        loops=sum(loops) / len(loops) if loops else None)
    return out


def informe(todas):
    L = ["# Registro de partidas (telemetría acumulada)", "",
         "Se regenera con `python Tools/telemetria/registro.py`. No editar a mano: las notas van en "
         "`--nota` o en `partidas.jsonl` (`_registro.nota`). Datos en bruto: `partidas.jsonl`; tabla: `registro.csv`.", "",
         "- **margen**: Vibe entregada / vida total del público (100 % = todos convencidos).",
         "- **«sin etiquetar»**: gigs registrados sin `--sesion`; etiquétalos con `--etiquetar`.",
         "- El commit es el del momento de registrar, no necesariamente el del build que se jugó.", ""]
    sesiones = OrderedDict()
    for g in todas:
        sesiones.setdefault(g["_registro"]["sesion"], []).append(g)
    L += ["## Por sesión y encuentro", "",
          "| Sesión | Fechas (UTC) | Encuentro | Gigs | Ganados | Margen medio | Loops medios |",
          "|---|---|---|---:|---:|---:|---:|"]
    for s, gs in sesiones.items():
        fechas = f"{gs[0].get('timestampUtc', '')[:10]} → {gs[-1].get('timestampUtc', '')[:10]}"
        for enc, a in sorted(agregados(gs).items()):
            marg = "" if a["margen"] is None else "%.0f %%" % a["margen"]
            loops = "" if a["loops"] is None else "%.1f" % a["loops"]
            L.append(f"| {s} | {fechas} | {enc} | {a['n']} | {a['ganados']} ({100 * a['ganados'] // a['n']} %) | "
                     f"{marg} | {loops} |")
    L += ["", "## Últimos 20 gigs", "",
          "| UTC | Sesión | Origen | Encuentro | Resultado | Canciones | Loops | Jugadas | Convencidos | Margen | Cartas test |",
          "|---|---|---|---|---|---:|---:|---:|---:|---:|---|"]
    for g in todas[-20:][::-1]:
        f, r = fila(g), g["_registro"]
        res = "ganado" if f["ganado"] else (f["causa"] or "perdido")
        L.append(f"| {g.get('timestampUtc', '')[:16]} | {r['sesion']} | {r['origen']} | {f['encuentro']} | {res} | "
                 f"{f['canciones']}/{f['requeridas']} | {f['loops']} | {f['jugadas']} | {f['convencidos']}/{f['publico']} | "
                 f"{f['margen_pct']}{' %' if f['margen_pct'] != '' else ''} | {f['cartas_test']} |")
    return "\n".join(L) + "\n"


def comparar(todas, a, b):
    ga = agregados([g for g in todas if g["_registro"]["sesion"] == a])
    gb = agregados([g for g in todas if g["_registro"]["sesion"] == b])
    print(f"{'Encuentro':28} {'gigs':>9} {'ganados %':>13} {'margen %':>15} {'loops':>13}")
    for enc in sorted(set(ga) | set(gb)):
        x, y = ga.get(enc), gb.get(enc)

        def c(d, k, pct=False):
            if not d:
                return "—"
            if k == "ganados":
                return f"{100 * d['ganados'] / d['n']:.0f}"
            v = d[k]
            return "—" if v is None else f"{v:.0f}" if pct else f"{v:.1f}"
        print(f"{enc:28} {(x or {}).get('n', 0):>4}→{(y or {}).get('n', 0):<4} "
              f"{c(x, 'ganados'):>6}→{c(y, 'ganados'):<6} {c(x, 'margen', True):>7}→{c(y, 'margen', True):<7} "
              f"{c(x, 'loops'):>6}→{c(y, 'loops'):<6}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--carpeta", default=CARPETA)
    ap.add_argument("--origen", default="claudio")
    ap.add_argument("--sesion", default=SIN)
    ap.add_argument("--nota", default="")
    ap.add_argument("--etiquetar", nargs=2, metavar=("PREFIJO_UTC", "SESION"))
    ap.add_argument("--comparar", nargs=2, metavar=("SESION_A", "SESION_B"))
    a = ap.parse_args()

    todas = leer_registro()
    if a.comparar:
        comparar(todas, *a.comparar)
        return
    if a.etiquetar:
        pref, ses = a.etiquetar
        n = 0
        for g in todas:
            if (g.get("timestampUtc") or "").startswith(pref):
                g["_registro"]["sesion"] = ses
                if a.nota:
                    g["_registro"]["nota"] = a.nota
                n += 1
        guardar(todas)
        print(f"{n} gig(s) etiquetados como {ses}.")
        return

    vistas = {clave(g) for g in todas}
    nuevas, ahora, ref = [], dt.datetime.now().isoformat(timespec="seconds"), commit()
    for g in leer_carpeta(a.carpeta):
        if clave(g) in vistas:
            continue
        vistas.add(clave(g))
        g["_registro"] = {"sesion": a.sesion, "origen": a.origen, "registrado": ahora, "commit": ref, "nota": a.nota}
        nuevas.append(g)
    guardar(todas + nuevas)
    print(f"{len(nuevas)} gig(s) nuevos registrados ({len(todas) + len(nuevas)} en total) → {os.path.relpath(DESTINO, RAIZ)}")
    for g in nuevas[-10:]:
        f = fila(g)
        print(f"  {g.get('timestampUtc', '')[:16]} {f['encuentro']}: {'ganado' if f['ganado'] else 'perdido'} · "
              f"margen {f['margen_pct']} % · {f['canciones']}/{f['requeridas']} canciones · {f['jugadas']} jugadas")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main()
