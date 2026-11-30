#!/usr/bin/env python3
"""Build a browsable item catalog (one HTML page, icons embedded) from Docs/Items.md and Assets/_Project/Art/Items.
Usage (from the repo root): python3 Tools/Docs/items_page.py <out.html>"""
import base64, html, json, os, re, sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
md = open(os.path.join(ROOT, 'Docs/Items.md')).read()
icons = os.path.join(ROOT, 'Assets/_Project/Art/Items')
body = md.split('\n---\n', 1)[1].split('## Planned items')[0]

def icon_for(name):
    base = re.sub(r"[^A-Za-z']", '', name)
    for cand in (base.replace("'s", ''), base.replace("'", ''), base.replace("'", '').replace('Raccoons', '')):
        p = os.path.join(icons, cand + '.png')
        if os.path.exists(p): return 'data:image/png;base64,' + base64.b64encode(open(p, 'rb').read()).decode()
    print('no icon for', name, file=sys.stderr)
    return ''

def inline(t):
    t = html.escape(t)
    t = re.sub(r'\*\*(.+?)\*\*', r'<strong>\1</strong>', t)
    t = re.sub(r'\*(.+?)\*', r'<em>\1</em>', t)
    return t

STATUS = {'✅': 'Tested', '🧪': 'Needs testing', '⚠️': 'Flagged', '❌': 'Cut'}
items = []
for sec in re.split(r'\n## ', '\n' + body)[1:]:
    lines = sec.split('\n')
    name = re.sub(r'\s*\*\(.*?\)\*', '', lines[0]).strip()
    head = next((l for l in lines[1:] if l.startswith('**')), '')
    parts = [p.strip() for p in head.strip('*').split('·')]
    rarity = parts[0]
    status = next((v for k, v in STATUS.items() if k in head), '')
    active = 'ACTIVE' in head
    build = next((p for p in parts[1:] if p and p != 'ACTIVE' and not any(k in p for k in STATUS)), 'General')
    family = 'General'
    for f in ('Shadow', 'Pogo', 'Riposte'):
        if f in build: family = f if 'Bridge' not in build else 'Bridge'
    if 'Bridge' in build: family = 'Bridge'
    fields, cur = [], None
    for l in lines[1:]:
        m = re.match(r'- \*\*(.+?):\*\*\s*(.*)', l)
        if m: cur = [m.group(1), m.group(2)]; fields.append(cur)
        elif cur and l.startswith('  ') and l.strip(): cur[1] += ' ' + l.strip()
        elif l.strip() and not l.startswith('**'): cur = None
    effect = next((v for k, v in fields if k == 'Effect'), '')
    works = next((v for k, v in fields if k == 'Works with'), '')
    extra = [(k, inline(v)) for k, v in fields if k not in ('Effect', 'Works with')]
    items.append(dict(name=name, rarity=rarity, build=build, family=family, status=status, active=active,
                      effect=inline(effect), works=inline(works), extra=extra, icon=icon_for(name)))

order = {'Common': 0, 'Uncommon': 1, 'Legendary': 2}
items.sort(key=lambda i: (order.get(i['rarity'], 9), i['name']))
counts = {r: sum(1 for i in items if i['rarity'] == r) for r in order}
tpl = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'items_page.html')).read()
out = tpl.replace('/*ITEMS*/[]', json.dumps(items, ensure_ascii=False)) \
         .replace('{{TOTAL}}', str(len(items))) \
         .replace('{{COMMON}}', str(counts['Common'])).replace('{{UNCOMMON}}', str(counts['Uncommon'])) \
         .replace('{{LEGENDARY}}', str(counts['Legendary']))
open(sys.argv[1], 'w').write(out)
print(f'{len(items)} items → {sys.argv[1]}')
