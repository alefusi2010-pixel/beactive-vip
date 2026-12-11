#!/usr/bin/env python3
"""Elenco delle immagini di blog.beactive.it usate da guide e news, con il nome che avranno in img_news.

https://blog.beactive.it/wp-content/uploads/2022/12/foto.jpg  ->  blog-2022-12-foto.jpg
(stessa regola di GeneratoreNews.NomeImmagineBlog nel back office). Stampa «url<TAB>nome» per riga.
"""
import re, urllib.parse
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RE = re.compile(r'https?://blog\.beactive\.it/wp-content/uploads/(\d{4})/(\d{2})/([^"\'\s)<>\\]+)')
visti = {}
for f in [ROOT / 'strumenti/news/modelli/guide.json', *sorted((ROOT / 'contenuti/news').glob('*/*.json'))]:
    for m in RE.finditer(f.read_text(encoding='utf-8')):
        nome = urllib.parse.unquote(m.group(3))
        visti[m.group(0)] = f'blog-{m.group(1)}-{m.group(2)}-{nome}'
for u, n in sorted(visti.items()):
    print(f'{u}\t{n}')
