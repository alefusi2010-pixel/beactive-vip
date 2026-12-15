#!/usr/bin/env python3
"""Controlla se sul vecchio server di www.beactive.it ci sono news non ancora nei contenuti del nuovo sito.
Chiama il vecchio server (IP in IP_VECCHI) con host www.beactive.it: home news, categorie e prime pagine di ogni categoria.
Solo lettura. Scrive l'elenco in nuove-news.txt (una riga: percorso<TAB>titolo)."""
import json, os, re, ssl, subprocess, sys, urllib.parse
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
CONT = ROOT / 'contenuti/news'
UA = 'BeactiveSito/1.0 (+https://www.beactive.it) controllo news'
IPS = os.environ.get('IP_VECCHI', '').split()
cat = [c['id'] for c in json.loads((CONT / '_categorie.json').read_text(encoding='utf-8'))]

def chiave(p):
    return urllib.parse.unquote(p).split('?')[0].rstrip('/').lower()

noti = set()
for f in CONT.glob('*/*.json'):
    noti.add(chiave(f'/news/{f.parent.name}/{f.stem}'))
for a in json.loads((CONT / '_archivio.json').read_text(encoding='utf-8'))['elenchi']:
    noti.add(chiave(a['url']))

def get(ip, path):
    for sch, port in (('https', 443), ('http', 80)):
        r = subprocess.run(['curl', '-skL', '--max-time', '30', '--resolve', f'www.beactive.it:{port}:{ip}', '-A', UA,
                            '-w', '\n%{http_code} %{url_effective}', f'{sch}://www.beactive.it{path}'], capture_output=True)
        out = r.stdout.decode('latin-1', 'replace')
        body, _, tail = out.rpartition('\n')
        code = tail.split(' ')[0]
        if code == '200' and '/news/' in body:
            return body, f'{sch} {code} {tail.split(" ",1)[-1]}'
    return None, f'nessuna risposta utile ({tail.strip()})'

server = None
for ip in IPS:
    body, info = get(ip, '/news/')
    print(f'{ip}: /news/ -> {info}')
    if body and 'beactive' in body.lower():
        server = ip; break
if not server:
    print('Il vecchio server non risponde con le news di www.beactive.it su nessuno degli IP.'); sys.exit(0)

pagine = ['/news/'] + [f'/news/{c}/' for c in cat] + [f'/news/{c}/?page={n}' for c in cat for n in (2, 3)] + [f'/news/{c}/default.asp?pag={n}' for c in cat for n in (2,)]
trovate = {}
for p in pagine:
    body, info = get(server, p)
    if not body: continue
    for m in re.finditer(r'href="(?:https?://(?:www\.)?beactive\.it)?(/news/([a-z-]+)/([^"/?#]+)/?)"[^>]*>(.*?)</a>', body, re.S | re.I):
        path, c, slug, testo = m.groups()
        if c.lower() not in cat: continue
        t = re.sub(r'<[^>]+>|\s+', ' ', testo).strip()
        k = chiave(path)
        if k not in trovate or (t and not trovate[k][1]):
            trovate[k] = (path, t)
nuove = {k: v for k, v in trovate.items() if k not in noti}
print(f'News elencate sul vecchio server: {len(trovate)}; già nel nuovo sito: {len(trovate)-len(nuove)}; NUOVE: {len(nuove)}')
with open(ROOT / 'nuove-news.txt', 'w', encoding='utf-8') as f:
    for k, (p, t) in sorted(nuove.items()):
        print(f'NUOVA  {p}  {t}'); f.write(f'{p}\t{t}\n')
