# Registro de partidas (telemetría acumulada)

Se regenera con `python Tools/telemetria/registro.py`. No editar a mano: las notas van en `--nota` o en `partidas.jsonl` (`_registro.nota`). Datos en bruto: `partidas.jsonl`; tabla: `registro.csv`.

- **margen**: Vibe entregada / vida total del público (100 % = todos convencidos).
- **«sin etiquetar»**: gigs registrados sin `--sesion`; etiquétalos con `--etiquetar`.
- El commit es el del momento de registrar, no necesariamente el del build que se jugó.

## Por sesión y encuentro

| Sesión | Fechas (UTC) | Encuentro | Gigs | Ganados | Margen medio | Loops medios |
|---|---|---|---:|---:|---:|---:|
| histórico | 2026-07-16 → 2026-11-30 | Cool Dude & The Kids | 26 | 7 (26 %) | 57 % | 5.0 |
| histórico | 2026-07-16 → 2026-11-30 | El Megáfono | 2 | 0 (0 %) | 69 % | 8.0 |
| histórico | 2026-07-16 → 2026-11-30 | El jefe y su banda | 4 | 0 (0 %) | 72 % | 8.2 |
| histórico | 2026-07-16 → 2026-11-30 | La Reina Gusano | 3 | 2 (66 %) | 72 % | 10.7 |
| histórico | 2026-07-16 → 2026-11-30 | Ranas y Rayas | 18 | 6 (33 %) | 85 % | 8.8 |
| histórico | 2026-07-16 → 2026-11-30 | Tentáculos | 5 | 0 (0 %) | 62 % | 11.4 |
| matias-0.11.1 | 2026-11-28 → 2026-11-30 | El jefe y su banda | 3 | 0 (0 %) | 55 % | 7.3 |
| matias-0.11.1 | 2026-11-28 → 2026-11-30 | La Reina Gusano | 3 | 1 (33 %) | 66 % | 7.0 |
| matias-0.11.1 | 2026-11-28 → 2026-11-30 | Ranas y Rayas | 7 | 4 (57 %) | 86 % | 7.6 |
| matias-0.11.1 | 2026-11-28 → 2026-11-30 | Tentáculos | 5 | 3 (60 %) | 88 % | 10.2 |
| BALANCE-1b | 2026-11-30 → 2026-11-30 | Ranas y Rayas | 1 | 1 (100 %) | 100 % | 6.0 |
| BALANCE-1b | 2026-11-30 → 2026-11-30 | Tentáculos | 1 | 1 (100 %) | 100 % | 11.0 |
| ETEREA-1 | 2026-11-30 → 2026-12-01 | El jefe y su banda | 1 | 0 (0 %) | 82 % | 8.0 |
| ETEREA-1 | 2026-11-30 → 2026-12-01 | Kid | 2 | 2 (100 %) | 100 % | 4.0 |
| ETEREA-1 | 2026-11-30 → 2026-12-01 | Ranas y Rayas | 4 | 4 (100 %) | 100 % | 6.5 |
| ECON-3 | 2026-12-01 → 2026-12-01 | Ranas y Rayas | 4 | 4 (100 %) | 100 % | 4.5 |
| ECON-3 | 2026-12-01 → 2026-12-01 | Tentáculos | 4 | 4 (100 %) | 100 % | 9.8 |
| ETEREA-2 | 2026-12-01 → 2026-12-01 | El jefe y su banda | 6 | 3 (50 %) | 96 % | 8.5 |
| ETEREA-2 | 2026-12-01 → 2026-12-01 | La Reina Gusano | 1 | 1 (100 %) | 100 % | 9.0 |

## Últimos 20 gigs

| UTC | Sesión | Origen | Encuentro | Resultado | Canciones | Loops | Jugadas | Convencidos | Margen | Cartas test |
|---|---|---|---|---|---:|---:|---:|---:|---:|---|
| 2026-12-01T21:18 | ETEREA-2 | claudio | El jefe y su banda | ganado | 3/5 | 8 | 17 | 4/4 | 100 % |  |
| 2026-12-01T20:30 | ETEREA-2 | claudio | El jefe y su banda | ganado | 4/5 | 9 | 21 | 4/4 | 100 % |  |
| 2026-12-01T20:04 | ETEREA-2 | claudio | El jefe y su banda | ganado | 4/5 | 10 | 23 | 4/4 | 100 % |  |
| 2026-12-01T19:16 | ETEREA-2 | claudio | La Reina Gusano | ganado | 3/4 | 9 | 19 | 1/1 | 100 % | test_ethereal |
| 2026-12-01T19:09 | ETEREA-2 | claudio | El jefe y su banda | unconvinced_after_final_song | 3/3 | 7 | 10 | 2/4 | 84 % |  |
| 2026-12-01T18:42 | ETEREA-2 | claudio | El jefe y su banda | unconvinced_after_final_song | 3/3 | 8 | 17 | 3/4 | 96 % |  |
| 2026-12-01T17:58 | ETEREA-2 | claudio | El jefe y su banda | unconvinced_after_final_song | 3/3 | 9 | 17 | 3/4 | 99 % |  |
| 2026-12-01T17:54 | ECON-3 | claudio | Ranas y Rayas | ganado | 2/3 | 5 | 8 | 3/3 | 100 % |  |
| 2026-12-01T17:50 | ECON-3 | claudio | Ranas y Rayas | ganado | 2/3 | 6 | 10 | 3/3 | 100 % |  |
| 2026-12-01T17:24 | ECON-3 | claudio | Tentáculos | ganado | 3/4 | 10 | 18 | 2/2 | 100 % |  |
| 2026-12-01T17:18 | ECON-3 | claudio | Tentáculos | ganado | 3/4 | 9 | 17 | 2/2 | 100 % |  |
| 2026-12-01T17:13 | ECON-3 | claudio | Ranas y Rayas | ganado | 1/3 | 4 | 5 | 3/3 | 100 % |  |
| 2026-12-01T17:02 | ECON-3 | claudio | Tentáculos | ganado | 3/4 | 9 | 15 | 2/2 | 100 % |  |
| 2026-12-01T16:28 | ECON-3 | claudio | Tentáculos | ganado | 3/4 | 11 | 17 | 2/2 | 100 % |  |
| 2026-12-01T16:07 | ECON-3 | claudio | Ranas y Rayas | ganado | 1/3 | 3 | 5 | 3/3 | 100 % |  |
| 2026-12-01T14:39 | ETEREA-1 | claudio | Ranas y Rayas | ganado | 2/3 | 9 | 12 | 3/3 | 100 % | test_exhaust |
| 2026-12-01T14:21 | ETEREA-1 | claudio | Ranas y Rayas | ganado | 2/3 | 5 | 12 | 3/3 | 100 % |  |
| 2026-12-01T14:19 | ETEREA-1 | claudio | Ranas y Rayas | ganado | 3/3 | 7 | 18 | 3/3 | 100 % | test_ethereal test_exhaust |
| 2026-12-01T14:11 | ETEREA-1 | claudio | Kid | ganado | 1/2 | 2 | 7 | 1/1 | 100 % |  |
| 2026-12-01T12:35 | ETEREA-1 | claudio | Ranas y Rayas | ganado | 2/3 | 5 | 11 | 3/3 | 100 % |  |
