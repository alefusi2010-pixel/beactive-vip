#!/usr/bin/env python3
"""Importa nel nuovo sito le news elencate in strumenti/news/da-importare.txt, leggendole da www.beactive.it.

Per ogni news crea contenuti/news/<categoria>/<slug>.json (come le news gestite dal back office):
title, description, H1, H2, data, immagine e testo restano quelli del sito attuale; il podcast (lettore audio) va in cima al testo,
i link interni diventano relativi. Le pagine vengono poi generate da genera.mjs con l'aspetto del nuovo sito.
Una news già presente nei contenuti non viene toccata.

Uso: python3 strumenti/news/importa.py   (richiede beautifulsoup4)

Opzioni (variabili d'ambiente):
  LISTA=strumenti/news/da-importare-vecchio-sito.txt   elenco da importare (una news per riga)
  WAYBACK=1                                            legge le pagine dalla Wayback Machine (il vecchio server non è più su www.beactive.it)
  VECCHIO_IP=46.31.105.49                              legge le pagine dal vecchio server, ancora acceso su quell'indirizzo
  NUOVE_IN_ELENCHI=1                                   mette negli elenchi di categoria anche le news che non sono nell'archivio
  CLIC=strumenti/migrazione/gsc-news-clic-....tsv      clic da Search Console degli ultimi 12 mesi (fino a un mese fa):
                                                       sotto SOGLIA clic in tutto la news ha noindex (resta visibile sul sito),
                                                       tranne quelle pubblicate da meno di RECENTI giorni
  SOGLIA=36  RECENTI=60
"""
import os
from datetime import date, timedelta
import json, re, sys, time, urllib.parse, urllib.request
from pathlib import Path
from bs4 import BeautifulSoup, Comment

ROOT = Path(__file__).resolve().parents[2]
CONT = ROOT / 'contenuti/news'
UA = 'BeactiveSito/1.0 (+https://www.beactive.it) importazione news nel nuovo sito'
MESI = ['gennaio', 'febbraio', 'marzo', 'aprile', 'maggio', 'giugno', 'luglio', 'agosto', 'settembre', 'ottobre', 'novembre', 'dicembre']

archivio = json.loads((CONT / '_archivio.json').read_text(encoding='utf-8'))
schede = {a['url']: a for a in archivio['elenchi']}


WAYBACK = os.environ.get('WAYBACK') == '1'
# LOCALE=cartella: pagine del vecchio sito copiate dal server (…/news/<categoria>/<slug>/default.asp), trovate dal canonical
LOCALE = {}
if os.environ.get('LOCALE'):
    for f in (ROOT / os.environ['LOCALE']).rglob('default.asp'):
        m = re.search(rb'rel="canonical" href="https?://(?:www\.)?beactive\.it(/news/[^"]+)"', f.read_bytes())
        chiave = urllib.parse.unquote((m.group(1).decode('latin-1') if m else '/news/' + '/'.join(f.parts[-3:-1]))).rstrip('/').lower()
        LOCALE[chiave] = f


VECCHIO_IP = os.environ.get('VECCHIO_IP', '')


def get(url):
    if VECCHIO_IP:
        # vecchio server ancora acceso: lo si chiama con l'host www.beactive.it sul suo indirizzo IP
        import subprocess
        r = subprocess.run(['curl', '-skfL', '--max-time', '40', '--retry', '2', '--resolve', f'www.beactive.it:443:{VECCHIO_IP}',
                            '-A', UA, urllib.parse.quote(url, safe=':/?&=%,()-')], capture_output=True)
        if r.returncode != 0:
            raise RuntimeError(f'{url}: curl {r.returncode} dal vecchio server {VECCHIO_IP}')
        return decodifica(r.stdout)
    if LOCALE:
        k = urllib.parse.unquote(url.replace('https://www.beactive.it', '')).rstrip('/').lower()
        if k not in LOCALE:
            raise FileNotFoundError('pagina non presente nella copia del vecchio sito')
        return decodifica(LOCALE[k].read_bytes())
    if WAYBACK:
        # copia originale (id_) più vicina all'ultima versione del vecchio sito
        url = 'https://web.archive.org/web/20261208000000id_/' + url
    for t in range(5 if WAYBACK else 4):
        try:
            req = urllib.request.Request(urllib.parse.quote(url, safe=':/?&=%,()-'), headers={'User-Agent': UA})
            with urllib.request.urlopen(req, timeout=30) as r:
                return decodifica(r.read())
        except Exception as e:  # noqa: BLE001
            err = e
            time.sleep((5 if WAYBACK else 2) * (t + 1))
    raise RuntimeError(f'{url}: {err}')


def decodifica(b):
    """Le pagine attuali mescolano UTF-8 (testo) e Windows-1252 (title, description): ogni parte col suo."""
    t = b.decode('utf-8', errors='surrogateescape')
    return re.sub(r'[\udc80-\udcff]+', lambda m: m.group(0).encode('utf-8', 'surrogateescape').decode('cp1252', errors='replace'), t)


def data_iso(testo):
    m = re.search(r'(\d{1,2}) (\w+) (\d{4})', testo or '')
    if m and m.group(2).lower() in MESI:
        return f'{m.group(3)}-{MESI.index(m.group(2).lower()) + 1:02d}-{int(m.group(1)):02d}'
    return ''


def assoluto(src):
    return 'https:' + src if src.startswith('//') else src


def relativo(href):
    for pref in ('https://www.beactive.it', 'http://www.beactive.it', 'https://beactive.it', 'http://beactive.it', '//www.beactive.it', '//beactive.it'):
        if href.startswith(pref + '/') or href == pref:
            resto = href[len(pref):] or '/'
            # le immagini e i file restano sul sito attuale
            if resto.startswith('/img_news/') or re.search(r'\.(jpe?g|png|gif|webp|pdf|mp3)$', resto, re.I):
                return 'https:' + pref.split(':')[-1] + resto if pref.startswith('//') else href
            return resto
    return href


def figura_audio(src):
    return ('<figure><figcaption>Mettiti comodo e ascolta!</figcaption>'
            f'<audio controls="" preload="none" src="{urllib.parse.quote(urllib.parse.unquote(assoluto(src)), safe=":/")}"></audio></figure>')


def estrai(html, cat, slug):
    soup = BeautifulSoup(html, 'html.parser')
    h1 = soup.find('h1')
    if not h1:
        raise ValueError('H1 non trovato')
    hero = h1.find_parent(class_='row')
    h2 = hero.find('h2') if hero else None
    data = hero.find(class_='data') if hero else None
    img = hero.find('img') if hero else None
    # testo: il blocco con più paragrafi diretti
    blocchi = sorted(soup.find_all('div'), key=lambda d: len(d.find_all('p', recursive=False)), reverse=True)
    corpo = blocchi[0]
    # podcast: può stare anche fuori dal blocco del testo; si rimette in cima come figure con il solo lettore
    podcast = []
    for a in soup.find_all('audio'):
        s = a if a.get('src') else a.find('source', src=True)
        if s and s['src'].strip() and s['src'].strip() not in podcast:
            podcast.append(s['src'].strip())
    for x in corpo.select('#playeraudioeditor, script, style, iframe, audio, noscript'):
        x.decompose()
    for c in corpo.find_all(string=lambda s: isinstance(s, Comment)):
        c.extract()
    for a in corpo.find_all('a', href=True):
        a['href'] = relativo(a['href'].strip())
    for i in corpo.find_all('img', src=True):
        i['src'] = assoluto(i['src'].strip())
    # video rimasti fuori dal blocco del testo: in fondo
    for v in soup.find_all('video', src=True):
        if corpo not in v.parents:
            corpo.append(v.extract())
    # video dei tutorial: restano sul sito attuale, senza partenza automatica
    for v in corpo.find_all('video', src=True):
        v['src'] = urllib.parse.quote(assoluto(v['src'].strip()), safe=':/')
        for a in ('autoplay', 'class'):
            v.attrs.pop(a, None)
        v['controls'] = ''
        v['preload'] = 'metadata'
        v['playsinline'] = ''
    # i div rimasti vuoti (lettore audio) e i contenitori si sciolgono
    for d in corpo.find_all('div'):
        if not d.get_text(strip=True) and not d.find(['img', 'video']):
            d.decompose()
        else:
            d.unwrap()
    testo = corpo.decode_contents().strip()
    testo = re.sub(r'\n\s*\n+', '\n', testo)
    testo = ''.join(figura_audio(s) + '\n' for s in podcast) + testo
    meta = soup.find('meta', attrs={'name': 'description'})
    titolo = h1.get_text(' ', strip=True)
    url = f'/news/{cat}/{slug}/'
    sc = schede.get(url, {})
    return {
        'categoria': cat,
        'slug': slug,
        'titoloSeo': (soup.title.get_text(strip=True) if soup.title else titolo),
        'descrizione': (meta.get('content') or '').strip() if meta else '',
        'titolo': titolo,
        'sottotitolo': h2.get_text(' ', strip=True) if h2 else '',
        'data': data_iso(data.get_text(' ', strip=True) if data else '') or sc.get('data') or '',
        'immagine': assoluto(img['src'].strip()) if img and img.get('src') else '',
        'immagineAlt': titolo,
        'titoloElenco': sc.get('titolo') or '',
        'miniatura': sc.get('immagine') or '',
        'miniaturaAlt': sc.get('immagineAlt') or '',
        'corpo': testo,
        'stato': 'pubblicata',
        'ordine': sc.get('ordine', 9999),
        'importata': True,
        'inElenchi': url in schede,
    }


# clic da Search Console: le news con meno di SOGLIA clic in 12 mesi vanno in noindex (tranne le recenti)
CLIC = {}
if os.environ.get('CLIC'):
    for riga in (ROOT / os.environ['CLIC']).read_text(encoding='utf-8').splitlines()[1:]:
        u, c = riga.split('\t')
        CLIC[u.rstrip('/') + '/'] = CLIC.get(u.rstrip('/') + '/', 0) + int(c)
SOGLIA = int(os.environ.get('SOGLIA', '36'))
LIMITE_RECENTI = (date.today() - timedelta(days=int(os.environ.get('RECENTI', '60')))).isoformat()


# news con keyword a potenziale scelte con Search Console (docs/LINK-INTERNI.md): restano sempre indicizzabili
DA_INDICIZZARE = {x['chiave'] for x in json.loads((ROOT / 'strumenti/news/modelli/da-indicizzare.json').read_text(encoding='utf-8'))['news']}


def noindex(n):
    if not CLIC:
        return None
    if f"{n['categoria']}/{n['slug']}" in DA_INDICIZZARE:
        return False
    if n.get('data') and n['data'] >= LIMITE_RECENTI:
        return False
    return CLIC.get(f"/news/{n['categoria']}/{n['slug']}/", 0) < SOGLIA


if os.environ.get('SOLO_NOINDEX') == '1':
    # aggiorna soltanto il noindex delle news già importate (senza rileggere le pagine)
    cambiate = 0
    for f in sorted(CONT.glob('*/*.json')):
        n = json.loads(f.read_text(encoding='utf-8'))
        if not n.get('importata'):
            continue
        v = noindex(n)
        if v is not None and n.get('noindex', False) != v:
            n['noindex'] = v
            f.write_text(json.dumps(n, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
            cambiate += 1
    tot = sum(1 for f in CONT.glob('*/*.json') if json.loads(f.read_text(encoding='utf-8')).get('noindex'))
    print(f'noindex aggiornato su {cambiate} news; in noindex ora {tot}')
    sys.exit(0)

righe = [r.strip() for r in (ROOT / os.environ.get('LISTA', 'strumenti/news/da-importare.txt')).read_text(encoding='utf-8').splitlines()
         if r.strip() and not r.startswith('#')]
fatte, saltate, errori = 0, 0, []
for r in righe:
    path = r.split('|')[0].strip('/')
    if path.startswith('news/'):
        path = path[5:]
    cat, slug = path.split('/', 1)
    dest = CONT / cat / f'{slug}.json'
    if dest.exists():
        saltate += 1
        continue
    try:
        n = estrai(get(f'https://www.beactive.it/news/{cat}/{slug}/'), cat, slug)
        if len(n['corpo']) < 300:
            raise ValueError(f'testo troppo corto ({len(n["corpo"])} caratteri)')
        if os.environ.get('NUOVE_IN_ELENCHI') == '1' and n['data']:
            n['inElenchi'] = True   # news pubblicate dopo la copia dell'archivio: vanno negli elenchi di categoria
        if not n['data']:
            n['inElenchi'] = False
        if (ni := noindex(n)) is not None:
            n['noindex'] = ni
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_text(json.dumps(n, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
        fatte += 1
        print(f'ok  {cat}/{slug}', flush=True)
    except Exception as e:  # noqa: BLE001
        errori.append(f'{cat}/{slug}: {e}')
        print(f'ERR {cat}/{slug}: {e}', flush=True)
    if not LOCALE:
        time.sleep(1.5 if WAYBACK else 0.3)
print(f'\nImportate {fatte}, già presenti {saltate}, errori {len(errori)}')
for e in errori:
    print('  ' + e)
if fatte == 0 and errori:
    sys.exit(1)
