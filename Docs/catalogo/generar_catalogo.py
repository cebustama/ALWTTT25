# Catálogo del público — generador de la página viva (S11, 2026-11-27).
#
# Lee, por orden de autoridad:
#   1. Docs/catalogo/export_juego.json  — si existe: TODO el público y los gigs tal como están en
#      Unity (menú ALWTTT ▸ Catálogo ▸ Exportar público y gigs del juego). Es la verdad del juego.
#   2. Assets/Settings/Audience/Elenco_*.json — los elencos importados (si no hay export, o para
#      personajes que el export no trae).
#   3. Docs/catalogo/disenos_publico.json — los diseños que aún no están en el juego (Matías).
# y escribe una página HTML autónoma (dibujos incrustados). Uso, desde la raíz del repo:
#   python Docs/catalogo/generar_catalogo.py [salida.html]
# Después se republica en la misma URL del artefacto (ver Docs/catalogo/README.md).

import base64, datetime, glob, html, io, json, os, re, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
os.chdir(ROOT)
OUT = sys.argv[1] if len(sys.argv) > 1 else 'Docs/catalogo/catalogo.html'

try:
    from PIL import Image
except ImportError:
    Image = None


def load(p):
    with open(p, encoding='utf-8-sig') as f:
        return json.load(f)


# ---------------------------------------------------------------- data
chars, encs, src = {}, {}, []
for f in sorted(glob.glob('Assets/Settings/Audience/Elenco_*.json')):
    d = load(f); src.append(os.path.basename(f))
    for c in d.get('characters', []): chars[c['characterId']] = c
    for e in d.get('encounters', []): encs[e.get('displayName') or e['path']] = e
EXPORT = 'Docs/catalogo/export_juego.json'
if os.path.exists(EXPORT):
    d = load(EXPORT); src.insert(0, 'export_juego.json (' + d.get('note', '') + ')')
    for c in d.get('characters', []):
        old = chars.get(c['characterId'], {})
        # the export has the real numbers; keep the cast file's shouts if the export lacks them
        for a in c.get('abilities', []):
            oa = next((x for x in old.get('abilities', []) if x.get('id') == a.get('id')), None)
            if oa and not a.get('shouts') and oa.get('shouts'): a['shouts'] = oa['shouts']
        chars[c['characterId']] = c
    for e in d.get('encounters', []): encs[e.get('displayName') or e['path']] = e
designs = load('Docs/catalogo/disenos_publico.json')
design_by_id = {c['inGameId']: c for c in designs['characters'] if c.get('inGameId')}

# guid -> asset path, for sprites only known through the prefab
_guid = None
def guid_map():
    global _guid
    if _guid is None:
        _guid = {}
        for m in glob.glob('Assets/Resources/Sprites/**/*.png.meta', recursive=True) + \
                 glob.glob('Assets/Art/**/*.png.meta', recursive=True):
            try:
                g = re.search(r'guid: ([0-9a-f]{32})', open(m, encoding='utf-8', errors='ignore').read())
                if g: _guid[g.group(1)] = m[:-5]
            except OSError: pass
    return _guid

def sprite_of(c):
    p = (c.get('prefab') or {}).get('sprite') or ''
    if p and os.path.exists(p): return p
    pp = (c.get('prefab') or {}).get('path') or ''
    if not pp:
        name = c.get('characterName', '')
        cand = [x for x in glob.glob(f'Assets/Prefabs/Characters/Audience/*{name}*.prefab') if 'TEST' not in x]
        pp = cand[0] if cand else ''
    if pp and os.path.exists(pp):
        txt = open(pp, encoding='utf-8', errors='ignore').read()
        pat = r'(?:m_Sprite: |propertyPath: m_Sprite\s+value:\s*\n\s+objectReference: )\{fileID: -?\d+, guid: ([0-9a-f]{32})'
        for g in re.findall(pat, txt):
            if g in guid_map(): return guid_map()[g]
    return ''

_img = {}
def img64(path, h=240):
    if not path or not os.path.exists(path): return ''
    if path in _img: return _img[path]
    if Image is None:
        data, mime = open(path, 'rb').read(), 'image/png'
    else:
        im = Image.open(path).convert('RGBA')
        bb = im.getbbox()
        if bb: im = im.crop(bb)
        if im.height > h: im = im.resize((max(1, round(im.width * h / im.height)), h), Image.LANCZOS)
        b = io.BytesIO(); im.save(b, 'WEBP', quality=88); data, mime = b.getvalue(), 'image/webp'
    _img[path] = f'data:{mime};base64,' + base64.b64encode(data).decode()
    return _img[path]

# ---------------------------------------------------------------- words
E = html.escape
TYPE = {'AddStress': 'Stress', 'ApplyStatusEffect': 'Estado', 'BlockVibe': 'Bloquea Vibe',
        'LoseInspiration': 'Aspira Inspiración', 'MoveToFront': 'Se pone delante', 'RemoveVibe': 'Quita Vibe',
        'HealStress': 'Calma Stress', 'AddVibe': 'Da Vibe'}
TCLASS = {'AddStress': 'k-stress', 'ApplyStatusEffect': 'k-status', 'BlockVibe': 'k-shield',
          'LoseInspiration': 'k-insp', 'MoveToFront': 'k-move', 'RemoveVibe': 'k-vibe'}
TARGET = {'Self': 'a sí mismo', 'Musician': 'a un músico', 'RandomMusician': 'a un músico al azar',
          'AllMusicians': 'a toda la banda', 'AllAudienceCharacters': 'a todo el público',
          'AudienceLeader': 'al jefe', 'RandomAudienceCharacter': 'a alguien del público'}
STATUS = {'Hyped': 'Exaltado', 'Escudo': 'Escudo', 'Exposed': 'Expuesto', 'Choke': 'Ahogado', 'Shaken': 'Asustado',
          'Captivated': 'Cautivado', 'Composure': 'Compostura'}
ROLE = {'Rhythm': 'Ritmo', 'Bassline': 'Bajo', 'Backing': 'Acordes', 'Melody': 'Melodía', 'Lead': 'Solista',
        'Harmony': 'Armonía'}

def status_name(p):
    m = re.search(r'StatusEffect_([^_/.]+)', p or '')
    return STATUS.get(m.group(1), m.group(1)) if m else ''

def action_line(a):
    t = a.get('type', ''); v = a.get('value', 0)
    v = int(v) if float(v).is_integer() else v
    word = TYPE.get(t, t)
    if t == 'ApplyStatusEffect': word = status_name(a.get('status')) or 'Estado'
    num = '' if t == 'MoveToFront' else f' {v}'
    tgt = '' if t in ('MoveToFront', 'LoseInspiration') else TARGET.get(a.get('target'), a.get('target', ''))
    if t == 'LoseInspiration': tgt = 'a la banda (la próxima que tenga o gane)'
    return f'<span class="act {TCLASS.get(t, "")}">{E(word)}{num}</span> <span class="tgt">{E(tgt)}</span>'

def rich(t):
    t = E(t or '')
    return re.sub(r'&lt;link=[^&]*&gt;(.*?)&lt;/link&gt;', r'<b class="kw">\1</b>', t)

def tastes(c):
    t = c.get('taste') or {}
    likes, dis = [], []
    if t.get('tempoMatchOnFast'): likes.append('tempo rápido')
    if t.get('tempoMismatchOnSlow'): dis.append('tempo lento')
    if t.get('roleCountMatchOnRich'): likes.append(f'canciones llenas (≥{t.get("preferAtLeastRoles", 3)} roles)')
    likes += [ROLE.get(r, r) for r in t.get('preferredRoles', [])]
    dis += [ROLE.get(r, r) for r in t.get('dislikedRoles', [])]
    likes += [f'modo {x}' for x in t.get('preferredTonalities', [])]
    dis += [f'modo {x}' for x in t.get('dislikedTonalities', [])]
    likes += [f'compás {x}' for x in t.get('preferredTimeSignatures', [])]
    dis += [f'compás {x}' for x in t.get('dislikedTimeSignatures', [])]
    return likes, dis

def taste_axes(c):
    t = c.get('taste') or {}
    return {
        'Rápido': '+' if t.get('tempoMatchOnFast') else '',
        'Lento': '−' if t.get('tempoMismatchOnSlow') else '',
        'Roles': f'≥{t.get("preferAtLeastRoles")}' if t.get('roleCountMatchOnRich') else '',
        'Le gustan': ', '.join(ROLE.get(r, r) for r in t.get('preferredRoles', [])),
        'No le gustan': ', '.join(ROLE.get(r, r) for r in t.get('dislikedRoles', [])),
        'Modos': ', '.join(['+' + x for x in t.get('preferredTonalities', [])] + ['−' + x for x in t.get('dislikedTonalities', [])]),
        'Compás': ', '.join(['+' + x for x in t.get('preferredTimeSignatures', [])] + ['−' + x for x in t.get('dislikedTimeSignatures', [])]),
    }

COST = {'data': ('solo datos', 'c-data'), 'small': ('código pequeño', 'c-small'), 'mid': ('código medio', 'c-mid')}

# ---------------------------------------------------------------- gigs
gig_of = {}
for name, e in encs.items():
    for cid in e.get('audience', []): gig_of.setdefault(cid, []).append(e.get('displayName') or name)

def mini(cid):
    c = chars.get(cid)
    if not c: return f'<span class="mini missing">{E(cid)}</span>'
    s = img64(sprite_of(c), 120)
    pic = f'<img src="{s}" alt="">' if s else '<span class="nopic">?</span>'
    return f'<a class="mini" href="#c-{E(cid)}">{pic}<span>{E(c.get("characterName", cid))}</span></a>'

def dmini(key):
    d = next((x for x in designs['characters'] if x['key'] == key), None)
    if not d: return ''
    if d.get('inGameId') in chars: return mini(d['inGameId'])
    s = img64(d['sprite'], 120)
    return f'<a class="mini design" href="#d-{E(key)}"><img src="{s}" alt=""><span>{E(d["name"])}</span></a>'

gig_cards = []
for name, e in encs.items():
    members = ''.join(mini(cid) for cid in e.get('audience', []))
    songs = e.get('numberOfSongs', 1)
    gig_cards.append(f'''<article class="gig" data-q="{E((name + ' ' + ' '.join(e.get('audience', []))).lower())}">
  <header><h3>{E(name)}</h3><span class="pill live">en el juego</span></header>
  <p class="meta">{songs} canción{"es" if songs != 1 else ""} · penalización de cohesión {e.get("cohesionPenaltyOnLoss", 0)} · {E(e.get("venueType", ""))}</p>
  <div class="minis">{members}</div></article>''')
order = designs.get('buildOrder', [])
for g in designs['gigs']:
    if g.get('inGameEncounter') in encs: continue
    pos = order.index(g['name']) + 1 if g['name'] in order else None
    lbl, cls = COST.get(g['cost'], (g['cost'], ''))
    gig_cards.append(f'''<article class="gig planned" data-q="{E(g['name'].lower())}">
  <header><h3>{E(g['name'])}</h3><span class="pill plan">en diseño{f" · turno {pos}" if pos else ""}</span></header>
  <p class="meta">{E(g['pitch'])} <span class="cost {cls}">{lbl}</span></p>
  <div class="minis">{''.join(dmini(k) for k in g['members'])}</div>
  <ul class="play">{''.join(f'<li>{E(x)}</li>' for x in g['play'])}</ul></article>''')

# ---------------------------------------------------------------- characters in game
def ability_block(i, a, follow):
    es = a.get('es') or {}
    acts = '<br>'.join(action_line(x) for x in a.get('actions', []))
    shouts = ((a.get('shouts') or {}).get('es') or [])[:2]
    sh = ''.join(f'<q>{E(s)}</q>' for s in shouts)
    n = f'<span class="step">{i + 1}</span>' if follow else ''
    return f'''<li>{n}<div><p class="abname">{E(es.get("name") or a.get("devName") or a.get("id"))}</p>
<p class="abdesc">{rich(es.get("description", ""))}</p><p class="acts">{acts}</p>{f'<p class="shouts">{sh}</p>' if sh else ''}</div></li>'''

def char_card(cid, c):
    s = img64(sprite_of(c))
    tags = []
    if c.get('isLeader'): tags.append('<span class="tag lead">jefe</span>')
    if c.get('isTall'): tags.append('<span class="tag">alto</span>')
    if cid in ('reina_gusano',) or 'Reina' in c.get('characterName', ''): tags.append('<span class="tag boss">jefa final</span>')
    likes, dis = tastes(c)
    follow = c.get('followAbilityPattern', True)
    abil = ''.join(ability_block(i, a, follow) for i, a in enumerate(c.get('abilities', [])))
    cyc = 'Ciclo fijo, en este orden' if follow else 'Elige al azar'
    d = design_by_id.get(cid)
    why = f'<p class="why"><b>Intención de diseño.</b> {E(d["why"])}</p>' if d else ''
    gigs = ', '.join(gig_of.get(cid, [])) or '—'
    return f'''<article class="char" id="c-{E(cid)}" data-q="{E((cid + ' ' + c.get('characterName', '') + ' ' + gigs).lower())}">
  <figure>{f'<img src="{s}" alt="{E(c.get("characterName", ""))}">' if s else '<span class="nopic">sin dibujo</span>'}</figure>
  <div class="body">
    <header><h3>{E(c.get("characterName", cid))}</h3><span class="vibe" title="Vibe para convencerlo">{c.get("maxVibe", 0)}<small>Vibe</small></span></header>
    <p class="ids"><code>{E(cid)}</code> {''.join(tags)} <span class="ingig">Gigs: {E(gigs)}</span></p>
    <p class="desc">{E(c.get("characterDescription", ""))}</p>
    <p class="label">{cyc}</p><ol class="abilities">{abil}</ol>
    <div class="taste"><p><span class="lk">Le gusta</span> {E(', '.join(likes) or '—')}</p><p><span class="dk">No le gusta</span> {E(', '.join(dis) or '—')}</p></div>
    {why}
  </div></article>'''

in_game = sorted(chars.items(), key=lambda kv: (kv[0] not in design_by_id, kv[1].get('characterName', '')))
char_cards = [char_card(cid, c) for cid, c in in_game]

# ---------------------------------------------------------------- designs (not yet in game)
design_cards = []
for d in designs['characters']:
    if d.get('inGameId') in chars: continue
    lbl, cls = COST.get(d['cost'], (d['cost'], ''))
    ab = ''.join(f'<li><div><p class="abname">{E(a["name"])}</p><p class="abdesc">{E(a["text"])}</p></div></li>' for a in d['abilities'])
    design_cards.append(f'''<article class="char design" id="d-{E(d['key'])}" data-q="{E(d['name'].lower())}">
  <figure><img src="{img64(d['sprite'])}" alt="{E(d['name'])}"></figure>
  <div class="body">
    <header><h3>{E(d['name'])}</h3><span class="vibe">{d['vibe']}<small>Vibe</small></span></header>
    <p class="ids">{'<span class="tag boss">mini jefe</span>' if d.get('boss') else ''}<span class="tag">{E(d['height'])}</span> <span class="cost {cls}">{lbl}</span></p>
    <p class="desc">{E(d['look'])}</p>
    <ol class="abilities plain">{ab}</ol>
    <div class="taste"><p><span class="lk">Le gusta</span> {E(d['likes'])}</p><p><span class="dk">No le gusta</span> {E(d['dislikes'])}</p></div>
    <p class="why"><b>Por qué.</b> {E(d['why'])}</p>
    <p class="todo"><b>Qué falta.</b> {E(d['costText'])}</p>
  </div></article>''')

# ---------------------------------------------------------------- taste matrix
cols = ['Rápido', 'Lento', 'Roles', 'Le gustan', 'No le gustan', 'Modos', 'Compás']
rows = []
for cid, c in in_game:
    ax = taste_axes(c)
    rows.append('<tr><th><a href="#c-%s">%s</a></th>%s</tr>' % (E(cid), E(c.get('characterName', cid)),
                ''.join(f'<td class="{"on" if ax[k] else ""}">{E(ax[k])}</td>' for k in cols)))
matrix = f'<table><thead><tr><th>Personaje</th>{"".join(f"<th>{k}</th>" for k in cols)}</tr></thead><tbody>{"".join(rows)}</tbody></table>'

today = datetime.date.today().isoformat()
n_live, n_design = len(char_cards), len(design_cards)
n_gl = len(encs); n_gp = len(gig_cards) - n_gl

PAGE = open(os.path.join(os.path.dirname(__file__), 'plantilla.html'), encoding='utf-8').read()
out = (PAGE.replace('{{DATE}}', today)
       .replace('{{SOURCES}}', E(' · '.join(src + ['disenos_publico.json'])))
       .replace('{{N_LIVE}}', str(n_live)).replace('{{N_DESIGN}}', str(n_design))
       .replace('{{N_GIG_LIVE}}', str(n_gl)).replace('{{N_GIG_PLAN}}', str(n_gp))
       .replace('{{GIGS}}', '\n'.join(gig_cards)).replace('{{CHARS}}', '\n'.join(char_cards))
       .replace('{{DESIGNS}}', '\n'.join(design_cards)).replace('{{MATRIX}}', matrix))
os.makedirs(os.path.dirname(os.path.abspath(OUT)), exist_ok=True)
open(OUT, 'w', encoding='utf-8').write(out)
print(f'catálogo: {n_live} en el juego, {n_design} en diseño, {n_gl}+{n_gp} gigs, {len(out)//1024} KB -> {OUT}')
