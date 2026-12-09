"""Scansione del vecchio sito www.beactive.it per la migrazione: segue i link interni (solo pagine),
salva per ogni URL lo stato HTTP, l'eventuale redirect e il titolo in strumenti/migrazione/url-vecchio-sito.tsv.
Uso: python3 inventario.py [minuti_massimi]"""
import asyncio, re, sys, time, html
from urllib.parse import urljoin, urlsplit, urlunsplit
import aiohttp

BASE = 'https://www.beactive.it/'
UA = 'TariffeBeactive/1.0 (+https://www.beactive.it)'
SALTA = re.compile(r'\.(jpe?g|png|gif|webp|svg|ico|css|js|pdf|mp4|webm|woff2?|ttf|zip|xml|txt|doc|docx|xls|xlsx)$', re.I)
LIMITE = time.time() + 60 * float(sys.argv[1] if len(sys.argv) > 1 else 40)
OUT = 'strumenti/migrazione/url-vecchio-sito.tsv'

def norm(u):
    s = urlsplit(u)
    host = s.netloc.lower()
    if host in ('beactive.it', 'www.beactive.it'): host = 'www.beactive.it'
    else: return None
    path = s.path or '/'
    if SALTA.search(path): return None
    return urlunsplit(('https', host, path, s.query, ''))

async def main():
    visti, coda, risultati = {norm(BASE)}, asyncio.Queue(), []
    await coda.put(norm(BASE))
    conn = aiohttp.TCPConnector(limit=6)
    async with aiohttp.ClientSession(connector=conn, headers={'User-Agent': UA}, timeout=aiohttp.ClientTimeout(total=25)) as s:
        async def lavora():
            while time.time() < LIMITE:
                try: u = await asyncio.wait_for(coda.get(), 10)
                except asyncio.TimeoutError: return
                stato, dest, titolo = '', '', ''
                try:
                    async with s.get(u, allow_redirects=False) as r:
                        stato = r.status
                        if 300 <= r.status < 400:
                            dest = urljoin(u, r.headers.get('Location', ''))
                            n = norm(dest)
                            if n and n not in visti: visti.add(n); await coda.put(n)
                        elif r.status == 200 and 'html' in r.headers.get('Content-Type', ''):
                            t = await r.text(errors='ignore')
                            m = re.search(r'<title[^>]*>(.*?)</title>', t, re.S | re.I)
                            titolo = html.unescape(re.sub(r'\s+', ' ', m.group(1)).strip()) if m else ''
                            for h in re.findall(r'href=["\']([^"\'#]+)', t, re.I):
                                n = norm(urljoin(u, h.strip()))
                                if n and n not in visti: visti.add(n); await coda.put(n)
                except Exception as e:
                    stato = 'errore ' + type(e).__name__
                risultati.append((u, str(stato), dest, titolo))
                coda.task_done()
        await asyncio.gather(*[lavora() for _ in range(6)])
    with open(OUT, 'w', encoding='utf-8') as f:
        f.write('url\tstato\tredirect\ttitolo\n')
        for r in sorted(risultati): f.write('\t'.join(x.replace('\t', ' ') for x in r) + '\n')
    print(f'{len(risultati)} URL scansionati, {coda.qsize()} ancora in coda')

asyncio.run(main())
