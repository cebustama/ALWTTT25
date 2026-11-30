"""[BAL-1] Resumen de telemetría de gigs: indicadores de balance calculados desde los datos en bruto.

El juego guarda hechos (DevTelemetry/gig_runs_*.jsonl y ultimo_gig.json, esquema v4).
Los indicadores viven aquí: para añadir uno, escribe una función en INDICADORES; no hace
falta tocar el juego ni recompilar, y funciona también con partidas viejas (v4).

Uso:
  python Tools/telemetria/resumen.py                 # último gig (ultimo_gig.json)
  python Tools/telemetria/resumen.py --hoy           # todos los gigs de hoy
  python Tools/telemetria/resumen.py --fecha 2026-11-30
  python Tools/telemetria/resumen.py --carpeta <ruta a DevTelemetry de Matías>
"""
import argparse
import datetime as dt
import io
import json
import math
import os
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CARPETA = os.path.join(RAIZ, "DevTelemetry")


# ─── Indicadores: una función por indicador, (gig) -> texto o None ───────────

def ind_resultado(g):
    b = g.get("balance") or {}
    estado = b.get("state") or ("ganado" if g.get("won") else "perdido")
    return f"{estado.upper()} · {len(b.get('songs', []))}/{g.get('requiredSongCount')} canciones · " \
           f"{'de fábrica' if g.get('factory') else 'ajustes: ' + (g.get('tuning') or '?')}"


def ind_pago_por_cancion(g):
    """Vibe que recibió cada miembro en cada canción (todas las fuentes)."""
    filas = []
    for s in (g.get("balance") or {}).get("songs", []):
        if not s.get("end"):
            continue
        ini = {m["index"]: m["remaining"] for m in s.get("start", [])}
        partes = [f"{m['name']} +{max(0, ini.get(m['index'], m['remaining']) - m['remaining'])}"
                  f" ({'✓' if m['convinced'] else str(m['remaining']) + '/' + str(m['max'])})"
                  for m in s["end"]]
        filas.append(f"  canción {s['song']}: " + " · ".join(partes))
    return "\n" + "\n".join(filas) if filas else None


def ind_proyeccion(g):
    """A este ritmo, ¿en qué canción cae el último miembro?"""
    b = g.get("balance") or {}
    songs = [s for s in b.get("songs", []) if s.get("end")]
    if not songs:
        return None
    n, req = len(songs), g.get("requiredSongCount") or b.get("requiredSongs")
    peor, quien = 0, None
    for m in songs[-1]["end"]:
        if m["convinced"]:
            continue
        por_cancion = (m["max"] - m["remaining"]) / n
        cae = math.inf if por_cancion <= 0 else n + math.ceil(m["remaining"] / por_cancion)
        if cae > peor:
            peor, quien = cae, m["name"]
    if quien is None:
        return "todos convencidos"
    if peor == math.inf:
        return f"PIERDE: {quien} no recibe nada"
    return f"{'gana' if peor <= req else 'PIERDE'}: el último ({quien}) cae en la canción {peor} de {req}"


def ind_margen(g):
    """Cuánto sobró o faltó: Vibe total entregada / vida total del público."""
    b = g.get("balance") or {}
    songs = [s for s in b.get("songs", []) if s.get("end")]
    if not songs:
        return None
    end = songs[-1]["end"]
    vida = sum(m["max"] for m in end)
    dado = sum(m["max"] - m["remaining"] for m in end)
    return f"{dado}/{vida} de la vida del público ({100 * dado / max(1, vida):.0f} %)"


def ind_big_num(g):
    """Big Num por loop y si lo previsto coincidió con lo cobrado."""
    filas, fallos = [], 0
    for s in (g.get("balance") or {}).get("songs", []):
        trozos = []
        for l in s.get("loops", []):
            p = l.get("bigNumPromised", -1)
            ok = "" if p < 0 else ("✓" if p == l["bigNumAfter"] else f"✗ previsto {p}")
            if p >= 0 and p != l["bigNumAfter"]:
                fallos += 1
            combos = f" [{l['combos']}]" if l.get("combos") else ""
            trozos.append(f"L{l['loop']}{'+' if l.get('bonus') else ''}: {l['bigNumBefore']}→{l['bigNumAfter']}{ok}{combos} ★{l['inspiration']}")
        if trozos:
            filas.append(f"  canción {s['song']} (empieza en {s.get('startBigNum')}): " + " | ".join(trozos))
    if not filas:
        return None
    return f"previsto≠real en {fallos} loop(s)\n" + "\n".join(filas)


def ind_finishers(g):
    fs = [(s["song"], f) for s in (g.get("balance") or {}).get("songs", []) for f in s.get("finishers", [])]
    if not fs:
        return "ninguno"
    return ", ".join(f"{f['card']} {f['perTarget']} (canción {n})" for n, f in fs)


def ind_jugadas(g):
    """Cartas jugadas por canción, y cuántas antes de Play."""
    por = {}
    for p in g.get("plays", []):
        por.setdefault(p["songIndex"] + 1, []).append(p)
    if not por:
        return "ninguna"
    return "; ".join(f"canción {k}: {len(v)} ({sum(1 for p in v if p.get('loop', 0) == 0)} antes de Play)"
                     for k, v in sorted(por.items()))


INDICADORES = [
    ("Resultado", ind_resultado),
    ("Proyección", ind_proyeccion),
    ("Margen", ind_margen),
    ("Pago por canción", ind_pago_por_cancion),
    ("Big Num", ind_big_num),
    ("Finishers", ind_finishers),
    ("Jugadas", ind_jugadas),
]


# ─── Lectura ─────────────────────────────────────────────────────────────────

def leer_jsonl(ruta):
    with io.open(ruta, encoding="utf-8-sig") as f:
        return [json.loads(l) for l in f if l.strip()]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--carpeta", default=CARPETA)
    ap.add_argument("--hoy", action="store_true")
    ap.add_argument("--fecha")
    a = ap.parse_args()

    if a.hoy or a.fecha:
        fecha = a.fecha or dt.date.today().isoformat()
        ruta = os.path.join(a.carpeta, f"gig_runs_{fecha}.jsonl")
        gigs = leer_jsonl(ruta)
    else:
        ruta = os.path.join(a.carpeta, "ultimo_gig.json")
        with io.open(ruta, encoding="utf-8-sig") as f:
            gigs = [json.load(f)]

    for g in gigs:
        v = g.get("schemaVersion", 0)
        print(f"── {g.get('encounterLabel')} · {g.get('timestampUtc', '')[:19]} · esquema v{v}")
        if v < 4:
            print("  (esquema anterior a BAL-1: solo resultado y vida final)")
        for nombre, fn in INDICADORES:
            try:
                r = fn(g)
            except Exception as ex:  # un indicador roto no tapa a los demás
                r = f"(error: {ex})"
            if r is not None:
                print(f"  {nombre}: {r}")
        print()


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main()
