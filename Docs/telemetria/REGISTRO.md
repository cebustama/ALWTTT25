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

## Últimos 20 gigs

| UTC | Sesión | Origen | Encuentro | Resultado | Canciones | Loops | Jugadas | Convencidos | Margen | Cartas test |
|---|---|---|---|---|---:|---:|---:|---:|---:|---|
| 2026-12-01T14:39 | ETEREA-1 | claudio | Ranas y Rayas | ganado | 2/3 | 9 | 12 | 3/3 | 100 % | test_exhaust |
| 2026-12-01T14:21 | ETEREA-1 | claudio | Ranas y Rayas | ganado | 2/3 | 5 | 12 | 3/3 | 100 % |  |
| 2026-12-01T14:19 | ETEREA-1 | claudio | Ranas y Rayas | ganado | 3/3 | 7 | 18 | 3/3 | 100 % | test_ethereal test_exhaust |
| 2026-12-01T14:11 | ETEREA-1 | claudio | Kid | ganado | 1/2 | 2 | 7 | 1/1 | 100 % |  |
| 2026-12-01T12:35 | ETEREA-1 | claudio | Ranas y Rayas | ganado | 2/3 | 5 | 11 | 3/3 | 100 % |  |
| 2026-12-01T11:18 | ETEREA-1 | claudio | Kid | ganado | 2/2 | 6 | 12 | 1/1 | 100 % |  |
| 2026-11-30T22:14 | BALANCE-1b | claudio | Tentáculos | ganado | 4/4 | 11 | 23 | 2/2 | 100 % |  |
| 2026-11-30T22:06 | ETEREA-1 | claudio | El jefe y su banda | unconvinced_after_final_song | 3/3 | 8 | 20 | 2/4 | 82 % | test_exhaust |
| 2026-11-30T21:59 | BALANCE-1b | claudio | Ranas y Rayas | ganado | 2/3 | 6 | 13 | 3/3 | 100 % |  |
| 2026-11-30T18:07 | matias-0.11.1 | matias | La Reina Gusano | cohesion_collapse | 3/4 | 9 | 38 | 0/1 | 99 % |  |
| 2026-11-30T18:04 | matias-0.11.1 | matias | Tentáculos | ganado | 3/4 | 9 | 38 | 2/2 | 100 % |  |
| 2026-11-30T17:59 | matias-0.11.1 | matias | Ranas y Rayas | ganado | 3/3 | 9 | 40 | 3/3 | 100 % |  |
| 2026-11-30T13:10 | histórico | claudio | Ranas y Rayas | ganado | 2/3 | 6 | 9 | 3/3 | 100 % |  |
| 2026-11-30T12:29 | histórico | claudio | Ranas y Rayas | unconvinced_after_final_song | 1/1 | 2 | 2 | 0/3 | 43 % |  |
| 2026-11-30T12:24 | histórico | claudio | Ranas y Rayas | unconvinced_after_final_song | 1/1 | 2 | 3 | 0/3 | 32 % |  |
| 2026-11-29T23:32 | matias-0.11.1 | matias | La Reina Gusano | cohesion_collapse | 0/4 | 0 | 3 | 0/1 | 0 % |  |
| 2026-11-29T23:31 | matias-0.11.1 | matias | Ranas y Rayas | ganado | 3/3 | 8 | 31 | 3/3 | 100 % |  |
| 2026-11-29T23:27 | matias-0.11.1 | matias | Tentáculos | ganado | 4/4 | 12 | 43 | 2/2 | 100 % |  |
| 2026-11-29T02:52 | matias-0.11.1 | matias | La Reina Gusano | ganado | 4/4 | 12 | 37 | 1/1 | 100 % |  |
| 2026-11-29T02:48 | matias-0.11.1 | matias | Ranas y Rayas | ganado | 2/3 | 6 | 21 | 3/3 | 100 % |  |
