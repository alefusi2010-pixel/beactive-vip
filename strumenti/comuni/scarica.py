#!/usr/bin/env python3
"""Scarica le pagine attuali dei comuni in area bianca da www.beactive.it (sito dell'azienda stessa).

L'elenco viene dalla pagina indice /copertura-fibra-comuni/. Tre richieste in parallelo con una breve pausa,
User-Agent dichiarato. Uscita: un file JSON compresso {generato, style, pages} letto da trasforma.py.

Uso: python3 scarica.py comuni-beactive.json.gz
"""
import gzip, json, re, sys, time, urllib.request
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone

BASE = 'https://www.beactive.it/copertura-fibra-comuni/'
UA = 'BeactiveSito/1.0 (+https://www.beactive.it) importazione pagine comuni nel nuovo sito'


def get(url):
    for tentativo in range(4):
        try:
            req = urllib.request.Request(url, headers={'User-Agent': UA})
            with urllib.request.urlopen(req, timeout=30) as r:
                return r.read().decode('utf-8')
        except Exception as e:  # noqa: BLE001
            err = e
            time.sleep(2 * (tentativo + 1))
    raise RuntimeError(f'{url}: {err}')


indice = get(BASE)
# i link ai comuni stanno nei blocchi data-id delle regioni
slugs = []
for blocco in re.findall(r'data-id="[^"]+"[\s\S]*?(?=data-id="|<template|$)', indice):
    slugs += re.findall(r'href="([a-z0-9-]+\.html)"', blocco)
slugs = list(dict.fromkeys(slugs))
print(f'{len(slugs)} comuni nell\'indice', flush=True)
if len(slugs) < 5000:
    sys.exit('Elenco comuni incompleto: mi fermo.')


def scarica(slug):
    h = get(BASE + slug)
    time.sleep(0.15)
    return slug, h


pages = {'__index__': indice}
with ThreadPoolExecutor(max_workers=3) as ex:
    for i, (slug, h) in enumerate(ex.map(scarica, slugs), 1):
        pages[slug] = h
        if i % 500 == 0:
            print(f'{i}/{len(slugs)}', flush=True)

# stile più comune: si toglie dalle pagine per alleggerire il file (trasforma.py lo rimette)
from collections import Counter
stili = Counter(m.group(1) for h in pages.values() if (m := re.search(r'<style>([\s\S]*?)</style>', h)))
STYLE = stili.most_common(1)[0][0]
for k, h in pages.items():
    if k != '__index__':
        pages[k] = h.replace('<style>' + STYLE + '</style>', '<style>@@STYLE@@</style>', 1)

with gzip.open(sys.argv[1], 'wt', encoding='utf-8') as f:
    json.dump({'generato': datetime.now(timezone.utc).isoformat(), 'style': STYLE, 'pages': pages}, f, ensure_ascii=False)
print(f'Scaricate {len(pages) - 1} pagine comune + indice in {sys.argv[1]}')
