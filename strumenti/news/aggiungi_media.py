#!/usr/bin/env python3
"""Rimette nelle news già importate i podcast e i video persi, in base a strumenti/news/media-news.tsv (solo quelli con esito ok).
Il podcast va in cima al testo, il video in fondo. Il resto del testo non cambia. Le news che hanno già il media non si toccano.
Uso: python3 strumenti/news/aggiungi_media.py"""
import json, urllib.parse
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
conta = {'audio': 0, 'video': 0}
for r in (ROOT / 'strumenti/news/media-news.tsv').read_text(encoding='utf-8').splitlines():
    percorso, tipo, file, esito = r.split('\t')
    f = ROOT / 'contenuti' / f'{percorso.strip("/")}.json'
    n = json.loads(f.read_text(encoding='utf-8'))
    if esito != 'ok' or f'<{tipo}' in n['corpo']:
        continue
    url = 'https://beactive.it/img_news/' + urllib.parse.quote(file)
    if tipo == 'audio':
        n['corpo'] = ('<figure><figcaption>Mettiti comodo e ascolta!</figcaption>'
                      f'<audio controls="" preload="none" src="{url}"></audio></figure>\n' + n['corpo'])
    else:
        n['corpo'] += f'\n<video controls="" playsinline="" preload="metadata" src="{url}"></video>'
    conta[tipo] += 1
    f.write_text(json.dumps(n, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(conta)
