#!/usr/bin/env python3
"""Crea i modelli delle pagine news (strumenti/news/modelli/) a partire da pagine news del sito.

Va lanciato quando cambia l'aspetto del sito (menu, footer, offerte…): i modelli prendono header, footer,
riquadro offerte e sezione offerte dalle pagine attuali; genera.mjs ci inserisce i contenuti delle news.

Uso: python3 strumenti/news/aggiorna-modelli.py [cartella news, default sito/www/news]
"""
import re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
NEWS = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / 'sito/www/news'
OUT = ROOT / 'strumenti/news/modelli'
OUT.mkdir(parents=True, exist_ok=True)


def sostituisci(h, pattern, segnaposto, flags=re.S):
    nuovo, n = re.subn(pattern, lambda m: segnaposto, h, count=1, flags=flags)
    if n != 1:
        sys.exit(f'Modello: non trovo {pattern!r}')
    return nuovo


def testa(h):
    h = sostituisci(h, r'<title>.*?</title>', '<title>{{titoloSeo}}</title>')
    h = sostituisci(h, r'<meta name="description"[^>]*>\n?', '{{metaDescrizione}}')
    h = sostituisci(h, r'<link rel="canonical" href="[^"]*">', '<link rel="canonical" href="{{canonical}}">')
    # il BreadcrumbList lo aggiunge chi genera le pagine: nel modello non deve restare quello della pagina di partenza
    h = re.sub(r'<script type="application/ld\+json">\{"@context":"https://schema\.org","@type":"BreadcrumbList".*?</script>\n?', '', h, flags=re.S)
    h = sostituisci(h, r'<nav aria-label="Percorso" class="crumbs wrap">.*?</nav>', '{{briciole}}')
    return h


# Articolo: una pagina news qualsiasi con descrizione, sottotitolo e immagine
art = next(f for f in sorted(NEWS.glob('*/*/index.html'))
           if '<meta name="description"' in (t := f.read_text(encoding='utf-8')) and 'hero-media' in t)
h = testa(art.read_text(encoding='utf-8'))
h = sostituisci(h, r'<section class="hero">.*?</section>', '{{hero}}')
h = sostituisci(h, r'<article class="article-body">.*?</article><aside', '<article class="article-body">{{corpo}}</article><aside')
h = sostituisci(h, r'<div class="aside-box"><p class="h">Altre news [^<]*</p><ul>.*?</ul><p style="margin:12px 0 0"><a href="/news/[^/"]+/">Tutte le news [^<]*</a></p></div>', '{{altre}}')
(OUT / 'articolo.html').write_text(h, encoding='utf-8')

# Elenco di categoria
h = testa((NEWS / 'web/index.html').read_text(encoding='utf-8'))
h = sostituisci(h, r'<h1>.*?</h1>', '<h1>{{h1}}</h1>')
h = sostituisci(h, r'<div class="cta" style="margin-top:20px">.*?</div>', '<div class="cta" style="margin-top:20px">{{bottoni}}</div>')
h = sostituisci(h, r'<div class="cards">.*</article></div>', '<div class="cards">{{schede}}</div>')
(OUT / 'elenco.html').write_text(h, encoding='utf-8')

# Pagina /news/
h = testa((NEWS / 'index.html').read_text(encoding='utf-8'))
h = sostituisci(h, r'<h1>.*?</h1>', '<h1>{{h1}}</h1>')
h = sostituisci(h, r'<div class="cta" style="margin-top:20px">.*?</div>', '<div class="cta" style="margin-top:20px">{{bottoni}}</div>')
h = sostituisci(h, r'<div class="cards">.*</article></div>', '<div class="cards">{{schede}}</div>')
(OUT / 'indice.html').write_text(h, encoding='utf-8')
print(f'Modelli aggiornati in {OUT} (articolo da {art.relative_to(NEWS)})')
