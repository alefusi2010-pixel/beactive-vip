#!/usr/bin/env python3
"""Importazione una tantum: dalle pagine news del nuovo sito (sito/www/news) ai file di contenuto
gestiti dal back office (contenuti/news). Le pagine poi vengono rigenerate da genera.mjs.

  contenuti/news/<categoria>/<slug>.json   una news per file
  contenuti/news/_categorie.json           categorie (ordine del menu, title, description, H1)
  contenuti/news/_indice.json              title/description della pagina /news/
  contenuti/news/_archivio.json            schede verso news che non sono (ancora) nel nuovo sito

Uso (dalla radice del repository): python3 strumenti/news/estrai.py
"""
import html, json, re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
NEWS = ROOT / 'sito/www/news'
OUT = ROOT / 'contenuti/news'
MESI = ['gennaio', 'febbraio', 'marzo', 'aprile', 'maggio', 'giugno', 'luglio', 'agosto', 'settembre',
        'ottobre', 'novembre', 'dicembre']


def attr(tag_html, name):
    m = re.search(name + r'="([^"]*)"', tag_html)
    return html.unescape(m.group(1)) if m else None


def testo(s):
    return html.unescape(re.sub(r'<[^>]+>', '', s)).strip()


def data_da_testo(s):  # "martedì 24 novembre 2026" -> 2026-11-24
    m = re.search(r'(\d{1,2}) (\w+) (\d{4})', s or '')
    if not m or m.group(2) not in MESI:
        return None
    return f'{m.group(3)}-{MESI.index(m.group(2)) + 1:02d}-{int(m.group(1)):02d}'


def schede(pagina):
    h = pagina.read_text(encoding='utf-8')
    out = []
    for c in re.findall(r'<article class="card">.*?</article>', h, re.S):
        img = re.search(r'<img[^>]*>', c)
        h2 = re.search(r'<h2>(.*?)</h2>', c, re.S).group(1)
        d = re.search(r'<span class="d">(.*?)</span>', c)
        out.append({'url': attr(h2, 'href'), 'titolo': testo(h2), 'data': data_da_testo(d.group(1)) if d else None,
                    'immagine': attr(img.group(0), 'src') if img else None,
                    'immagineAlt': attr(img.group(0), 'alt') if img else None})
    return h, out


# --- categorie, nell'ordine dei pulsanti della pagina /news/
indice_html = (NEWS / 'index.html').read_text(encoding='utf-8')
bottoni = re.findall(r'<a class="btn btn-ghost btn-sm" href="/news/([^/]+)/">([^<]+)</a>', indice_html)
categorie, elenchi = [], {}
for cid, nome in bottoni:
    h, lista = schede(NEWS / cid / 'index.html')
    elenchi[cid] = lista
    categorie.append({'id': cid, 'nome': html.unescape(nome),
                      'titoloSeo': testo(re.search(r'<title>(.*?)</title>', h).group(1)),
                      'descrizione': attr(re.search(r'<meta name="description"[^>]*>', h).group(0), 'content'),
                      'h1': testo(re.search(r'<h1>(.*?)</h1>', h).group(1)),
                      'robots': attr(m.group(0), 'content') if (m := re.search(r'<meta name="robots"[^>]*>', h)) else ''})

# --- news presenti nel nuovo sito
n = 0
presenti = set()
for f in sorted(NEWS.glob('*/*/index.html')):
    cid, slug = f.parts[-3], f.parts[-2]
    h = f.read_text(encoding='utf-8')
    hero = re.search(r'<section class="hero">(.*?)</section>', h, re.S).group(1)
    h2 = re.search(r'<h2>(.*?)</h2>', hero, re.S)
    tm = re.search(r'<time class="date" datetime="([^"]+)"', hero)
    img = re.search(r'<div class="hero-media">(<img[^>]*>)', hero)
    corpo = re.search(r'<article class="article-body">(.*?)</article><aside', h, re.S).group(1)
    url = f'/news/{cid}/{slug}/'
    pos = next((i for i, s in enumerate(elenchi.get(cid, [])) if s['url'] == url), None)
    scheda = elenchi[cid][pos] if pos is not None else {}
    news = {
        'categoria': cid,
        'slug': slug,
        'titoloSeo': testo(re.search(r'<title>(.*?)</title>', h, re.S).group(1)),
        'descrizione': (attr(m.group(0), 'content') if (m := re.search(r'<meta name="description"[^>]*>', h)) else '') or '',
        'titolo': testo(re.search(r'<h1>(.*?)</h1>', hero, re.S).group(1)),
        'sottotitolo': testo(h2.group(1)) if h2 else '',
        'data': tm.group(1) if tm else (scheda.get('data') or ''),
        'immagine': attr(img.group(1), 'src') if img else '',
        'immagineAlt': attr(img.group(1), 'alt') if img else '',
        'titoloElenco': scheda.get('titolo') or '',
        'miniatura': scheda.get('immagine') or '',
        'miniaturaAlt': scheda.get('immagineAlt') or '',
        'corpo': corpo,
        'stato': 'pubblicata',
        'ordine': pos if pos is not None else 9999,
        'importata': True,
        'inElenchi': pos is not None,
    }
    (OUT / cid).mkdir(parents=True, exist_ok=True)
    (OUT / cid / f'{slug}.json').write_text(json.dumps(news, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    presenti.add(url)
    n += 1

# --- archivio: schede di categoria e della pagina /news/ verso news non presenti
archivio = []
for cid, lista in elenchi.items():
    for i, s in enumerate(lista):
        if s['url'] not in presenti:
            archivio.append({**s, 'categoria': cid, 'ordine': i})
_, in_indice = schede(NEWS / 'index.html')
date_note = {a['url']: a['data'] for a in archivio}
ultima = None
voci_indice = []
for i, s in enumerate(in_indice):
    d = date_note.get(s['url'])
    if d:
        ultima = d
    cid = s['url'].split('/')[2]
    voci_indice.append({'url': s['url'], 'categoria': cid, 'testoIndice': s['titolo'], 'immagine': s['immagine'],
                        'immagineAlt': s['immagineAlt'], 'data': d or ultima, 'ordineIndice': i})
idx = {'titoloSeo': testo(re.search(r'<title>(.*?)</title>', indice_html).group(1)),
       'descrizione': attr(re.search(r'<meta name="description"[^>]*>', indice_html).group(0), 'content'),
       'h1': testo(re.search(r'<h1>(.*?)</h1>', indice_html).group(1)),
       'quante': len(in_indice)}
(OUT / '_categorie.json').write_text(json.dumps(categorie, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
(OUT / '_indice.json').write_text(json.dumps(idx, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
(OUT / '_archivio.json').write_text(json.dumps({'elenchi': archivio, 'indice': voci_indice}, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
print(f'{n} news, {len(categorie)} categorie, {len(archivio)} schede in archivio, {len(voci_indice)} voci in /news/')
