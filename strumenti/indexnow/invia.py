#!/usr/bin/env python3
"""IndexNow: avvisa Bing (e gli altri motori IndexNow) delle pagine nuove, cambiate o tolte.
Confronta la sitemap pubblicata (prima della pubblicazione) con quella nuova in dist/: invia gli URL
aggiunti, quelli con lastmod cambiato e quelli tolti. Uso: invia.py <sitemap-vecchia.xml> <sitemap-nuova.xml>"""
import glob, json, os, re, sys, urllib.request

HOST = 'www.beactive.it'
SITO = os.path.join(os.path.dirname(__file__), '..', '..', 'sito', 'www')
chiavi = [os.path.basename(f)[:-4] for f in glob.glob(os.path.join(SITO, '*.txt')) if re.fullmatch(r'[0-9a-f]{32}\.txt', os.path.basename(f))]
if len(chiavi) != 1: sys.exit(f'Chiave IndexNow non trovata in sito/www (trovate: {chiavi})')
CHIAVE = chiavi[0]

def leggi(f):
    try: x = open(f, encoding='utf-8').read()
    except OSError: return None
    return {m.group(1): (m.group(2) or '') for m in re.finditer(r'<loc>([^<]+)</loc>(?:<lastmod>([^<]+)</lastmod>)?', x)}

vecchia, nuova = leggi(sys.argv[1]), leggi(sys.argv[2])
if nuova is None: sys.exit('Sitemap nuova mancante')
if vecchia is None or not vecchia:
    print('Sitemap pubblicata non disponibile: nessun invio (si confronterà dalla prossima pubblicazione)'); sys.exit(0)
cambiate = [u for u, lm in nuova.items() if u not in vecchia or (lm and lm != vecchia[u])]
tolte = [u for u in vecchia if u not in nuova]
urls = [u for u in cambiate + tolte if u.startswith(f'https://{HOST}/')]
print(f'IndexNow: {len(cambiate)} pagine nuove o cambiate, {len(tolte)} tolte')
if not urls: sys.exit(0)
for i in range(0, len(urls), 10000):
    corpo = json.dumps({'host': HOST, 'key': CHIAVE, 'keyLocation': f'https://{HOST}/{CHIAVE}.txt', 'urlList': urls[i:i + 10000]}).encode()
    req = urllib.request.Request('https://api.indexnow.org/indexnow', data=corpo, method='POST',
                                 headers={'Content-Type': 'application/json; charset=utf-8', 'User-Agent': 'BeactiveSito/1.0 (+https://www.beactive.it)'})
    try:
        with urllib.request.urlopen(req, timeout=30) as r: print(f'Inviati {len(urls[i:i + 10000])} indirizzi: HTTP {r.status}')
    except urllib.error.HTTPError as e:
        print(f'IndexNow ha risposto HTTP {e.code}: {e.read()[:300]!r}')  # non blocca la pubblicazione
for u in urls[:20]: print('  ', u)
