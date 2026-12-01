# -*- coding: utf-8 -*-
# Simula el Big Num de una cancion segun en que loop entra cada musico.
# Valores de Assets/Settings/Gig/GigMeterTuning.asset (1-dic-2026).
import itertools, sys
sys.stdout.reconfigure(encoding='utf-8')

STEP, PAIR, FULL, MULT_HYPE, FLOOR = 1.75, 2, 3, 1.5, 1
ROLES_POSSIBLE, BUDGET, DENS, LAST = 5, 12.0, 1.5, 2.0
PAIRS = [({'D', 'B'}, 'RIT'), ({'H', 'M'}, 'INT')]   # ritmica, intima
BAND = 'DBHM'


def step_delta(score):
    if score >= 25: return 15
    if score >= 15: return 8
    if score >= 5: return 3
    return 0


def big(h): return round(max(0, min(100, h)) / 5)


def play(assign, loops, rule):
    """assign: loop (0-based) en que entra cada musico de BAND. rule: now|pausa|rompe"""
    hype, chain, sounding, out = 25.0, 0, set(), []
    for k in range(loops):
        entering = {m for m, l in zip(BAND, assign) if l == k}
        prev = set(sounding)
        sounding |= entering
        n = len(sounding)
        score = n * DENS + BUDGET * min(1, n / ROLES_POSSIBLE) + (LAST if k == loops - 1 else 0)
        delta = step_delta(score) * MULT_HYPE
        if entering:
            target = min(20, big(hype) + len(entering) * FLOOR)
            delta = max(delta, target * 5 - hype)
        hands = []
        if len(sounding) == 4 and len(prev) < 4:
            hands.append('BANDA'); delta += FULL * 5
        elif len(entering) < 4:
            for pair, name in PAIRS:
                if pair <= sounding and pair & entering:
                    hands.append(name); delta += PAIR * 5
        if rule == 'now':
            c = chain + (1 if entering else 0)
        else:
            c = chain + 1 if entering else 0
        m = STEP ** (c - 1) if c > 1 else 1.0
        if delta > 0: delta *= m
        if entering: chain += 1
        elif rule == 'rompe': chain = 0
        hype = min(100, hype + delta)
        out.append((big(hype), hands, m))
    return out


def label(counts): return '-'.join(str(c) for c in counts)


for loops in (2, 3, 4):
    best = {}
    for assign in itertools.product(range(loops), repeat=4):
        counts = tuple(sum(1 for l in assign if l == k) for k in range(loops))
        if counts[0] == 0: continue
        res = {r: play(assign, loops, r) for r in ('now', 'pausa', 'rompe')}
        key = counts
        fin = res['now'][-1][0]
        if key not in best or fin > best[key][0]:
            best[key] = (fin, assign, res)
    print(f'\n=== {loops} loops ===')
    print('entradas | hoy (por loop) | pausa | rompe | manos')
    for counts, (fin, assign, res) in sorted(best.items(), key=lambda kv: -kv[1][0]):
        seq = lambda r: ' '.join(str(b) for b, _, _ in res[r])
        hands = ' / '.join('+'.join(h) if h else '·' for _, h, _ in res['now'])
        print(f'{label(counts)} | {seq("now")} | {seq("pausa")} | {seq("rompe")} | {hands}')
