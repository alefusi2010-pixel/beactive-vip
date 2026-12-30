#!/usr/bin/env python3
"""Controlla (solo lettura) i media delle news: podcast (<audio>), video e altri lettori del vecchio sito.
Per ogni news dei contenuti prende la pagina originale (copia in strumenti/migrazione/vecchio-sito, altrimenti dal vecchio
server VECCHIO_IP), elenca i media, dice se mancano nel testo importato e verifica che il file esista sul vecchio server.
Scrive media-news.tsv: chiave, tipo, url, nel testo importato (si/no), esito http, byte."""
import json, os, re, subprocess, urllib.parse
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
IP = os.environ['VECCHIO_IP']
UA = 'BeactiveSito/1.0 (+https://www.beactive.it) controllo media news'


def curl(url, *extra):
    host = urllib.parse.urlsplit(url).netloc
    return subprocess.run(['curl', '-skL', '--connect-timeout', '8', '--max-time', '15', '--resolve', f'{host}:443:{IP}', '-A', UA, *extra,
                           urllib.parse.quote(url, safe=':/?&=%,()-')], capture_output=True).stdout


def testo(b):
    return re.sub(r'[\udc80-\udcff]+', lambda m: m.group(0).encode('utf-8', 'surrogateescape').decode('cp1252', 'replace'),
                  b.decode('utf-8', 'surrogateescape'))


originali = {}
for f in (ROOT / 'strumenti/migrazione/vecchio-sito').rglob('default.asp'):
    b = f.read_bytes()
    m = re.search(rb'rel="canonical" href="https?://(?:www\.)?beactive\.it(/news/[^"]+)"', b)
    originali[urllib.parse.unquote((m.group(1).decode('latin-1') if m else '/news/' + '/'.join(f.parts[-3:-1]))).rstrip('/').lower()] = b


def media(n):
    percorso = f"/news/{n['categoria']}/{n['slug']}"
    b = originali.get(percorso.lower())
    da = 'copia'
    if b is None:
        b, da = curl(f'https://www.beactive.it{percorso}/'), 'server'
    t = re.sub(r'<!--.*?-->|<noscript.*?</noscript>', '', testo(b), flags=re.S | re.I)
    trovati = [(m.group(1).lower(), m.group(2)) for m in re.finditer(r'<(audio|video|source|iframe|embed)\b[^>]*?\bsrc="([^"]+)"', t, re.I)]
    return percorso, n, da, len(t), sorted(set(trovati))


news = [json.loads(f.read_text(encoding='utf-8')) for f in sorted((ROOT / 'contenuti/news').glob('*/*.json')) if not f.name.startswith('_')]
with ThreadPoolExecutor(8) as ex:
    righe = list(ex.map(media, news))
print('Lette dal vecchio server:')
for p, n, da, lung, m in righe:
    if da == 'server':
        print(f'  {n.get("data")} {p} ({lung} caratteri): {m}', flush=True)


def verifica(r):
    percorso, n, da, tipo, src = r
    url = urllib.parse.unquote('https:' + src if src.startswith('//') else src)
    presente = f'<{tipo}' in n['corpo']
    if urllib.parse.urlsplit(url).netloc not in ('beactive.it', 'www.beactive.it'):
        return percorso, da, tipo, url, presente, 'esterno', 0
    # un solo byte: il codice 206 dice che il file c'è e Content-Range ne dà la dimensione
    h = curl(url, '-r', '0-0', '-o', '/dev/null', '-w', '%{http_code} %header{content-range}').decode().split()
    code = '200' if h and h[0] == '206' else h[0] if h else '000'
    return percorso, da, tipo, url, presente, code, int(h[-1].rpartition('/')[2] or 0) if len(h) > 1 else 0


with ThreadPoolExecutor(8) as ex:
    esiti = list(ex.map(verifica, [(p, n, da, t, s) for p, n, da, _, m in righe for t, s in m]))
with open(ROOT / 'media-news.tsv', 'w', encoding='utf-8') as out:
    for p, da, t, u, pres, code, size in esiti:
        out.write('\t'.join([p, t, u, 'si' if pres else 'no', code, str(size)]) + '\n')
for t in sorted({e[2] for e in esiti}):
    e = [x for x in esiti if x[2] == t]
    print(f'{t}: {len(e)} in {len({x[0] for x in e})} news; mancano nel testo importato: {sum(not x[4] for x in e)}; '
          f'esiti {({c: sum(x[5] == c for x in e) for c in {x[5] for x in e}})}; {sum(x[6] for x in e if x[5] == "200") / 1e6:.0f} MB')
for x in esiti:
    if x[5] not in ('200', 'esterno'):
        print('KO', x)
