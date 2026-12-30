#!/usr/bin/env python3
"""Podcast (<audio>) e video delle news del vecchio sito: li elenca e scarica quelli che mancano sulla VPS.

Per ogni news dei contenuti prende la pagina originale (copia in strumenti/migrazione/vecchio-sito, altrimenti dal vecchio
server VECCHIO_IP), trova i media in img_news/audio_news e img_news/vid_news e scarica in USCITA quelli che non sono in
PRESENTI (elenco dei file già sulla VPS, uno per riga: audio_news/nome<TAB>byte). Il vecchio server smette di rispondere se
riceve troppe richieste insieme: una alla volta, con pause.
Scrive strumenti/news/media-news.tsv: percorso, tipo, file, esito (ok/manca).

Uso: VECCHIO_IP=… PRESENTI=presenti.txt USCITA=/tmp/media python3 strumenti/news/copia_media.py"""
import json, os, re, subprocess, sys, time, urllib.parse
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
IP = os.environ['VECCHIO_IP']
USCITA = Path(os.environ.get('USCITA', '/tmp/media'))
UA = 'BeactiveSito/1.0 (+https://www.beactive.it) media delle news nel nuovo sito'


def curl(url, *extra, tentativi=4):
    """Codice HTTP e corpo; riprova solo se il server non risponde."""
    host = urllib.parse.urlsplit(url).netloc
    for t in range(tentativi):
        r = subprocess.run(['curl', '-skL', '--connect-timeout', '15', '--max-time', '300', '--resolve', f'{host}:443:{IP}', '-A', UA,
                            '-w', '\n%{http_code}', *extra, urllib.parse.quote(url, safe=':/=&%,()-')], capture_output=True)
        corpo, _, code = r.stdout.rpartition(b'\n')
        if r.returncode == 0 and code not in (b'000', b'429', b'503'):
            return code.decode(), corpo
        time.sleep(20 * (t + 1))
    return '000', b''


def testo(b):
    return re.sub(r'[\udc80-\udcff]+', lambda m: m.group(0).encode('utf-8', 'surrogateescape').decode('cp1252', 'replace'),
                  b.decode('utf-8', 'surrogateescape'))


originali = {}
for f in (ROOT / 'strumenti/migrazione/vecchio-sito').rglob('default.asp'):
    b = f.read_bytes()
    m = re.search(rb'rel="canonical" href="https?://(?:www\.)?beactive\.it(/news/[^"]+)"', b)
    originali[urllib.parse.unquote((m.group(1).decode('latin-1') if m else '/news/' + '/'.join(f.parts[-3:-1]))).rstrip('/').lower()] = b

presenti = {}
for r in Path(os.environ['PRESENTI']).read_text(encoding='utf-8-sig').splitlines():
    if '\t' in r:
        nome, byte = r.split('\t')
        presenti[nome.lower()] = int(byte)
print(f'Media già sulla VPS: {len(presenti)}')

righe, visti = [], {}
for f in sorted((ROOT / 'contenuti/news').glob('*/*.json')):
    if f.name.startswith('_'):
        continue
    n = json.loads(f.read_text(encoding='utf-8'))
    percorso = f"/news/{n['categoria']}/{n['slug']}"
    b = originali.get(percorso.lower())
    if b is None:
        _, b = curl(f'https://www.beactive.it{percorso}/')
    t = re.sub(r'<!--.*?-->', '', testo(b), flags=re.S)
    for tipo, src in dict.fromkeys(re.findall(r'<(audio|video)\b[^>]*?\bsrc="([^"]+)"', t, re.I)):
        m = re.fullmatch(r'(?:https?:)?//(?:www\.)?beactive\.it/img_news/((?:audio|vid)_news/[^?#]+)', urllib.parse.unquote(src.strip()))
        if not m:
            print(f'NON GESTITO {percorso}: {src}')
            continue
        righe.append([percorso, tipo.lower(), m.group(1)])


def scarica(nome):
    if nome.lower() in presenti:
        return 'ok'
    dest = USCITA / nome
    dest.parent.mkdir(parents=True, exist_ok=True)
    # titoli che finiscono con "?": il file può avere uno spazio, un _ o un - al suo posto; altri iniziano con uno spazio
    base, est = nome.rsplit('.', 1)
    cart, solo = base.split('/', 1)
    for prova in (nome, f'{base} .{est}', f'{cart}/ {solo}.{est}', f'{cart}/ {solo} .{est}', f'{base}_.{est}', f'{base}-.{est}'):
        code, _ = curl(f'https://beactive.it/img_news/{prova}', '-o', str(dest))
        time.sleep(0.4)
        if code == '200' and dest.stat().st_size > 10000:
            if prova != nome:
                print(f'trovato con altro nome: {prova}')
            return 'ok'
        dest.unlink(missing_ok=True)
        if code == '000':
            return 'non risponde'
    return 'manca'


inizio, consecutivi = time.time(), 0
for i, r in enumerate(righe):
    if r[2] not in visti:
        visti[r[2]] = scarica(r[2]) if consecutivi < 3 else 'non risponde'
        consecutivi = consecutivi + 1 if visti[r[2]] == 'non risponde' else 0
    r.append(visti[r[2]])
    if r[3] != 'ok':
        print(f'{r[3]}: {r[0]} {r[2]}', flush=True)
    if i % 50 == 49:
        print(f'{i + 1}/{len(righe)} in {time.time() - inizio:.0f} s', flush=True)
(ROOT / 'strumenti/news/media-news.tsv').write_text(''.join('\t'.join(r) + '\n' for r in righe), encoding='utf-8')
for tipo in ('audio', 'video'):
    e = [r[3] for r in righe if r[1] == tipo]
    print(f'{tipo}: {len(e)}; ' + ', '.join(f'{x} {e.count(x)}' for x in sorted(set(e))))
nuovi = [f for f in USCITA.rglob('*') if f.is_file()]
print(f'Scaricati {len(nuovi)} file, {sum(f.stat().st_size for f in nuovi) / 1e6:.0f} MB')
