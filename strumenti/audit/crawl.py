#!/usr/bin/env python3
"""Analisi SEO e tracciamenti di un sito pubblicato: legge le sitemap, segue i link interni e salva per ogni pagina
stato, robots (meta e header), canonical, title, H1, tracciamenti (Tag Manager, Google Analytics) e tutti i link.

Uso: python3 crawl.py https://www.beactive.it uscita.jsonl   (richiede aiohttp e beautifulsoup4)
"""
import asyncio, json, re, sys, time
from urllib.parse import urljoin, urlparse, urldefrag
import aiohttp
from bs4 import BeautifulSoup

BASE = sys.argv[1].rstrip('/')
OUT = sys.argv[2]
HOST = urlparse(BASE).netloc
UA = 'BeactiveAudit/1.0 (+https://www.beactive.it)'
MAX = int(sys.argv[3]) if len(sys.argv) > 3 else 20000
SALTA = re.compile(r'\.(pdf|jpe?g|png|gif|webp|svg|ico|css|js|xml|zip|mp4|webm|woff2?)(\?|$)', re.I)
GTM = re.compile(r'GTM-[A-Z0-9]{4,10}')
GA4 = re.compile(r'\bG-[A-Z0-9]{6,12}\b')
UA_ID = re.compile(r'\bUA-\d{4,10}-\d{1,3}\b')


def norm(u):
    u, _ = urldefrag(u)
    p = urlparse(u)
    if p.scheme not in ('http', 'https'):
        return None
    if p.netloc.lower() in (HOST, HOST.replace('www.', '')):
        return 'https://' + HOST + (p.path or '/') + (('?' + p.query) if p.query else '')
    return None


async def sitemap(s, url, visti, urls):
    if url in visti:
        return
    visti.add(url)
    try:
        async with s.get(url) as r:
            t = await r.text()
    except Exception:
        return
    for loc in re.findall(r'<loc>\s*([^<\s]+)\s*</loc>', t):
        if loc.endswith('.xml') or 'sitemap' in loc.split('/')[-1]:
            await sitemap(s, loc, visti, urls)
        else:
            urls.add(loc)


async def main():
    conn = aiohttp.TCPConnector(limit=8)
    timeout = aiohttp.ClientTimeout(total=40)
    async with aiohttp.ClientSession(connector=conn, timeout=timeout, headers={'User-Agent': UA}) as s:
        nella_sitemap = set()
        robots = ''
        try:
            async with s.get(BASE + '/robots.txt') as r:
                robots = await r.text()
        except Exception:
            pass
        mappe = re.findall(r'(?im)^\s*sitemap:\s*(\S+)', robots) or [BASE + '/sitemap.xml']
        visti = set()
        for m in mappe:
            await sitemap(s, m, visti, nella_sitemap)
        coda = asyncio.Queue()
        visti_p = set()
        for u in [BASE + '/'] + sorted(nella_sitemap):
            n = norm(u)
            if n and n not in visti_p:
                visti_p.add(n); coda.put_nowait(n)
        out = open(OUT, 'w', encoding='utf-8')
        out.write(json.dumps({'tipo': 'meta', 'robots_txt': robots, 'sitemap': sorted(nella_sitemap), 'mappe': sorted(visti)}) + '\n')
        fatte = 0

        async def lavora():
            nonlocal fatte
            while True:
                u = await coda.get()
                try:
                    if fatte >= MAX or SALTA.search(u):
                        continue
                    rec = {'tipo': 'pagina', 'url': u, 'in_sitemap': u in nella_sitemap}
                    for tent in range(3):
                        try:
                            async with s.get(u, allow_redirects=False) as r:
                                rec['stato'] = r.status
                                rec['location'] = r.headers.get('Location')
                                rec['x_robots'] = r.headers.get('X-Robots-Tag')
                                ct = r.headers.get('Content-Type', '')
                                html = await r.text(errors='replace') if 'html' in ct and r.status == 200 else ''
                            break
                        except Exception as e:
                            rec['errore'] = str(e)[:200]; await asyncio.sleep(2 * (tent + 1)); html = ''
                    fatte += 1
                    if rec.get('location'):
                        dest = norm(urljoin(u, rec['location']))
                        rec['location_norm'] = dest
                        if dest and dest not in visti_p:
                            visti_p.add(dest); coda.put_nowait(dest)
                    if html:
                        sp = BeautifulSoup(html, 'html.parser')
                        rm = sp.find('meta', attrs={'name': re.compile('^robots$', re.I)})
                        rec['meta_robots'] = rm.get('content') if rm else None
                        can = sp.find('link', rel=lambda v: v and 'canonical' in (v if isinstance(v, list) else [v]))
                        rec['canonical'] = can.get('href') if can else None
                        rec['title'] = sp.title.get_text(strip=True) if sp.title else None
                        rec['h1'] = [h.get_text(' ', strip=True) for h in sp.find_all('h1')]
                        rec['gtm'] = sorted(set(GTM.findall(html)))
                        rec['ga4'] = sorted(set(GA4.findall(html)))
                        rec['ua'] = sorted(set(UA_ID.findall(html)))
                        rec['gtag_js'] = 'googletagmanager.com/gtag/js' in html
                        rec['gtm_js'] = 'googletagmanager.com/gtm.js' in html
                        rec['gtm_noscript'] = 'googletagmanager.com/ns.html' in html
                        rec['consenso'] = bool(re.search(r"gtag\(\s*['\"]consent['\"]", html))
                        rec['script'] = sorted({s.get('src') for s in sp.find_all('script', src=True)})[:40]
                        rec['datalayer'] = 'dataLayer' in html
                        link = []
                        for a in sp.find_all('a', href=True):
                            href = a['href'].strip()
                            testo = a.get_text(' ', strip=True)
                            img_alt = ' '.join(i.get('alt', '') for i in a.find_all('img')).strip()
                            link.append({'href': href, 'testo': testo[:200], 'alt': img_alt[:200],
                                         'aria': a.get('aria-label'), 'title': a.get('title'), 'rel': ' '.join(a.get('rel', []))})
                            n = norm(urljoin(u, href))
                            if n and n not in visti_p and not SALTA.search(n) and len(visti_p) < MAX:
                                visti_p.add(n); coda.put_nowait(n)
                        rec['link'] = link
                    out.write(json.dumps(rec, ensure_ascii=False) + '\n')
                    if fatte % 200 == 0:
                        print(f'{fatte} pagine, in coda {coda.qsize()}', flush=True)
                finally:
                    coda.task_done()

        ws = [asyncio.create_task(lavora()) for _ in range(8)]
        await coda.join()
        for w in ws:
            w.cancel()
        out.close()
        print(f'Fatto: {fatte} pagine')

asyncio.run(main())
