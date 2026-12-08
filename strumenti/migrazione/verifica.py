"""Verifica del sito di produzione prima della migrazione (su dist/ creato da `npm run build`).
Controlla SEO di base, link interni rotti, risorse mancanti, link verso il vecchio dominio e l'anteprima.
Uso: python3 strumenti/migrazione/verifica.py [dist] > rapporto.json"""
import os, re, sys, json, html, collections
from urllib.parse import unquote, urlsplit

D = sys.argv[1] if len(sys.argv) > 1 else 'dist'
WWW = 'https://www.beactive.it'
SUL_SERVER = re.compile(r'^/(news|img_news)(/|$)')

def esiste(p):
    p = unquote(p.split('#')[0].split('?')[0])
    if SUL_SERVER.match(p): return True
    f = os.path.join(D, p.lstrip('/'))
    if p.endswith('/'): f = os.path.join(f, 'index.html')
    return os.path.isfile(f) or os.path.isfile(os.path.join(f, 'index.html'))

pagine = []
for r, _, fs in os.walk(D):
    for n in fs:
        if n.endswith('.html'): pagine.append(os.path.join(r, n))

prob = collections.defaultdict(list)
titoli, descr = collections.defaultdict(list), collections.defaultdict(list)
esterni = collections.Counter()
rotti = collections.defaultdict(set)
risorse = collections.defaultdict(set)
vecchio = collections.defaultdict(set)
for f in sorted(pagine):
    rel = os.path.relpath(f, D).replace(os.sep, '/')
    url = '/' + re.sub(r'index\.html$', '', rel)
    if rel == '404.html': continue
    t = open(f, encoding='utf-8', errors='ignore').read()
    blog = rel.startswith('blog/')
    noindex = bool(re.search(r'name="robots" content="[^"]*noindex', t))
    if noindex: prob['noindex'].append(url)
    if re.search(r'http-equiv="refresh"', t): prob['redirect_html'].append(url); continue
    m = re.search(r'<title>(.*?)</title>', t, re.S)
    ti = html.unescape(m.group(1).strip()) if m else ''
    if not ti: prob['senza_title'].append(url)
    elif not noindex: titoli[ti].append(url)
    if ti and len(ti) > 70: prob['title_lungo'].append(f'{url} ({len(ti)})')
    m = re.search(r'<meta name="description" content="([^"]*)"', t)
    de = html.unescape(m.group(1).strip()) if m else ''
    if not de: prob['senza_description'].append(url)
    elif not noindex: descr[de].append(url)
    if de and len(de) > 170: prob['description_lunga'].append(f'{url} ({len(de)})')
    m = re.search(r'<link rel="canonical" href="([^"]*)"', t)
    ca = m.group(1) if m else ''
    if not ca: prob['senza_canonical'].append(url)
    elif not noindex and ca != (WWW + url if not blog else ca) : prob['canonical_diverso'].append(f'{url} -> {ca}')
    if ca and not ca.startswith('https://'): prob['canonical_relativo'].append(f'{url} -> {ca}')
    h1 = len(re.findall(r'<h1[\s>]', t))
    if h1 != 1: prob['h1_non_uno'].append(f'{url} ({h1})')
    if '<html lang="it"' not in t: prob['senza_lang_it'].append(url)
    for img in re.findall(r'<img\b[^>]*>', t):
        if 'alt=' not in img: prob['img_senza_alt'].append(url); break
    ids = set(re.findall(r'\bid="([^"]+)"', t))
    corpo = re.sub(r'<link rel="canonical"[^>]*>', '', t)
    for a, h in re.findall(r'\b(href|src|poster)="([^"]*)"', corpo):
        h = html.unescape(h)
        if h.startswith('#'):
            if len(h) > 1 and h[1:] not in ids and a == 'href': prob['ancora_mancante'].append(f'{url} {h}')
            continue
        if h.startswith('/') and not h.startswith('//'):
            if not esiste(h): (rotti if a == 'href' else risorse)[h.split('#')[0]].add(url)
            continue
        if re.match(r'https?://(www\.)?beactive\.it(/|$)', h): vecchio[h].add(url); continue
        if 'beactive.vip' in h: prob['link_anteprima'].append(f'{url} {h}'); continue
        if h.startswith('http://'): prob['http_non_sicuro'].append(f'{url} {h}')
        if h.startswith('http'): esterni[urlsplit(h).netloc] += 1

out = {
  'pagine': len(pagine),
  'problemi': {k: (len(v), v[:40]) for k, v in sorted(prob.items())},
  'title_duplicati': {k: v for k, v in titoli.items() if len(v) > 1},
  'description_duplicate': {k: v for k, v in descr.items() if len(v) > 1},
  'link_interni_rotti': {k: sorted(v)[:5] + ([f'... +{len(v)-5}'] if len(v) > 5 else []) for k, v in sorted(rotti.items())},
  'risorse_mancanti': {k: sorted(v)[:3] for k, v in sorted(risorse.items())},
  'link_vecchio_dominio': {k: len(v) for k, v in sorted(vecchio.items())},
  'domini_esterni': dict(esterni.most_common(40)),
}
# sitemap e redirect di produzione
sm = open(os.path.join(D, 'sitemap.xml'), encoding='utf-8').read() if os.path.isfile(os.path.join(D, 'sitemap.xml')) else ''
locs = re.findall(r'<loc>([^<]+)</loc>', sm)
out['sitemap'] = {'url': len(locs), 'inesistenti': [l for l in locs if not esiste(unquote(l.replace(WWW, '')))][:20]}
wc = open(os.path.join(D, 'web.config'), encoding='utf-8').read()
dest = re.findall(r'<action type="Redirect" url="([^"]+)"', wc)
out['redirect_web_config'] = {'regole': len(dest), 'destinazioni_inesistenti': [u for u in dest if u.startswith('/') and '{' not in u and not esiste(u)]}
json.dump(out, sys.stdout, ensure_ascii=False, indent=1)
