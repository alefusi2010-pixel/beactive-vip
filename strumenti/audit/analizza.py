#!/usr/bin/env python3
"""Analizza il risultato di crawl.py e scrive i riepiloghi in una cartella (riepilogo.json e un .tsv per problema)."""
import collections, json, re, sys
from pathlib import Path
from urllib.parse import urljoin, urlparse, urldefrag

SRC, OUT = Path(sys.argv[1]), Path(sys.argv[2])
HOST = sys.argv[3] if len(sys.argv) > 3 else 'www.beactive.it'
OUT.mkdir(parents=True, exist_ok=True)

meta, pagine = {}, {}
for riga in SRC.open(encoding='utf-8'):
    r = json.loads(riga)
    if r['tipo'] == 'meta': meta = r
    else: pagine[r['url']] = r

def norm(base, href):
    u, _ = urldefrag(urljoin(base, href))
    p = urlparse(u)
    if p.scheme not in ('http', 'https'): return None
    if p.netloc.lower() in (HOST, HOST.replace('www.', '')):
        return 'https://' + HOST + (p.path or '/') + (('?' + p.query) if p.query else '')
    return None

def noindex(r):
    return 'noindex' in ((r.get('meta_robots') or '') + ' ' + (r.get('x_robots') or '')).lower()

def tsv(nome, intest, righe):
    with (OUT / nome).open('w', encoding='utf-8') as f:
        f.write('\t'.join(intest) + '\n')
        for r in righe: f.write('\t'.join(str(x).replace('\t', ' ').replace('\n', ' ') for x in r) + '\n')

ok = {u: r for u, r in pagine.items() if r.get('stato') == 200 and r.get('title') is not None}
stati = collections.Counter(r.get('stato') for r in pagine.values())
sitemap = set(meta.get('sitemap', []))
R = {'pagine_lette': len(pagine), 'pagine_html_200': len(ok), 'stati': dict(stati), 'url_in_sitemap': len(sitemap)}

# --- 1. noindex
ni = [r for r in ok.values() if noindex(r)]
R['noindex'] = {'totale': len(ni), 'in_sitemap': sum(1 for r in ni if r['in_sitemap']),
                'per_sezione': dict(collections.Counter('/' + (urlparse(r['url']).path.strip('/').split('/') or [''])[0] for r in ni).most_common(30))}
tsv('noindex.tsv', ['url', 'meta_robots', 'x_robots', 'in_sitemap', 'title'],
    [(r['url'], r.get('meta_robots'), r.get('x_robots'), r['in_sitemap'], r.get('title')) for r in sorted(ni, key=lambda r: r['url'])])

# --- 2. canonical
prob = []
for u, r in ok.items():
    c = r.get('canonical')
    if not c:
        prob.append((u, 'manca', '', '', noindex(r))); continue
    if not c.startswith('http'):
        prob.append((u, 'relativo', c, '', noindex(r)))
    cn = norm(u, c)
    p = urlparse(urljoin(u, c))
    if cn is None:
        prob.append((u, 'altro dominio', c, '', noindex(r))); continue
    if p.scheme != 'https' or p.netloc != HOST:
        prob.append((u, 'http o senza www', c, '', noindex(r)))
    if cn != u:
        dest = pagine.get(cn)
        stato = dest.get('stato') if dest else 'non letto'
        tipo = 'verso altra pagina'
        if dest and dest.get('stato') in (301, 302, 307, 308): tipo = 'verso un redirect'
        elif dest and dest.get('stato') not in (200, None): tipo = f'verso pagina {stato}'
        elif dest and noindex(dest): tipo = 'verso pagina noindex'
        elif cn.rstrip('/') == u.rstrip('/'): tipo = 'differenza di slash finale'
        elif cn.split('?')[0] == u.split('?')[0]: tipo = 'senza parametri (normale)'
        prob.append((u, tipo, c, stato, noindex(r)))
cc = collections.Counter(p[1] for p in prob)
R['canonical'] = {'pagine_controllate': len(ok), 'problemi': dict(cc),
                  'sitemap_con_canonical_altrove': sum(1 for p in prob if p[1].startswith('verso') and ok[p[0]]['in_sitemap'])}
tsv('canonical.tsv', ['url', 'problema', 'canonical', 'stato_destinazione', 'pagina_noindex'], sorted(prob, key=lambda p: (p[1], p[0])))

# --- 3. anchor
GENERICI = re.compile(r'^(clicca qui|qui|clicca|leggi|leggi tutto|leggi di più|scopri|scopri di più|scopri di piu|di più|di piu|vai|vai qui|link|continua|continua a leggere|dettagli|altro|more|info|maggiori info|maggiori informazioni|vedi|vedi tutto|apri|>|»|→|›)$', re.I)
anchor_prob, testo_dest, dest_testi = [], collections.defaultdict(set), collections.defaultdict(set)
interni = esterni = 0
link_rotti = collections.Counter(); link_redirect = collections.Counter(); link_noindex = collections.Counter()
affiliati_senza_sponsored = []
AFF = re.compile(r'awin1\.com|tradedoubler|tradetracker|webgains|clk\.|zanox|anrdoezrs|dpbolvw|tkqlhce|jdoqocy|kqzyfj|go\.linkwi\.se|track\.|affiliat|/aff/|aff_id|utm_source=tariffe|amzn\.to|amazon\.it/.*tag=', re.I)
for u, r in ok.items():
    for l in r.get('link', []):
        href = l['href']
        if href.startswith(('mailto:', 'tel:', 'javascript:', '#')): continue
        testo = (l['testo'] or '').strip()
        nome = testo or (l.get('aria') or '').strip() or (l.get('alt') or '').strip() or (l.get('title') or '').strip()
        n = norm(u, href)
        if n:
            interni += 1
            testo_dest[testo.lower()].add(n) if testo else None
            dest_testi[n].add(testo.lower()) if testo else None
            d = pagine.get(n)
            if d:
                if d.get('stato') in (404, 410) or (d.get('stato') or 0) >= 500: link_rotti[(n, d.get('stato'))] += 1
                elif d.get('stato') in (301, 302, 307, 308): link_redirect[(n, d.get('location'))] += 1
                elif noindex(d): link_noindex[n] += 1
        else:
            esterni += 1
            if AFF.search(href) and 'sponsored' not in (l.get('rel') or ''):
                affiliati_senza_sponsored.append((u, href, testo, l.get('rel')))
        if not nome:
            anchor_prob.append((u, href, '', 'senza testo né alternativa (immagine senza alt, icona senza aria-label)'))
        elif GENERICI.match(testo):
            anchor_prob.append((u, href, testo, 'testo generico che non descrive la destinazione'))
        elif re.match(r'^(https?://|www\.)', testo):
            anchor_prob.append((u, href, testo, 'URL al posto del testo'))
        elif len(testo) > 120:
            anchor_prob.append((u, href, testo[:120] + '…', 'testo troppo lungo (oltre 120 caratteri)'))
ap = collections.Counter(a[3] for a in anchor_prob)
stesso_testo = sorted(((t, len(d)) for t, d in testo_dest.items() if len(d) >= 5 and not GENERICI.match(t)), key=lambda x: -x[1])
generici_top = collections.Counter(a[2].lower() for a in anchor_prob if a[3].startswith('testo generico')).most_common(20)
R['anchor'] = {'link_interni': interni, 'link_esterni': esterni, 'problemi': dict(ap), 'testi_generici_piu_usati': generici_top,
               'stesso_testo_verso_molte_pagine': stesso_testo[:25],
               'link_interni_verso_404_o_errori': sum(link_rotti.values()), 'destinazioni_rotte': len(link_rotti),
               'link_interni_verso_redirect': sum(link_redirect.values()), 'destinazioni_redirect': len(link_redirect),
               'link_interni_verso_noindex': sum(link_noindex.values()), 'destinazioni_noindex': len(link_noindex),
               'link_affiliati_senza_sponsored': len(affiliati_senza_sponsored)}
tsv('anchor.tsv', ['pagina', 'href', 'testo', 'problema'], sorted(anchor_prob, key=lambda a: (a[3], a[0])))
tsv('link-rotti.tsv', ['destinazione', 'stato', 'link'], [(k[0], k[1], v) for k, v in link_rotti.most_common()])
tsv('link-a-redirect.tsv', ['destinazione', 'reindirizza_a', 'link'], [(k[0], k[1], v) for k, v in link_redirect.most_common()])
tsv('link-a-noindex.tsv', ['destinazione', 'link'], link_noindex.most_common())
tsv('affiliati-senza-sponsored.tsv', ['pagina', 'href', 'testo', 'rel'], affiliati_senza_sponsored)

altri_domini = collections.Counter()
for u, r in ok.items():
    for l in r.get('link', []):
        h = urlparse(urljoin(u, l['href'])).netloc.lower()
        if h.endswith('beactive.vip') or h.endswith('beactive.it') and h not in (HOST, HOST.replace('www.', '')) or (h == HOST and urlparse(urljoin(u, l['href'])).scheme == 'http'):
            altri_domini[(h, urljoin(u, l['href'])[:150])] += 1
R['anchor']['link_verso_altri_domini_beactive'] = dict(collections.Counter(k[0] for k in altri_domini.elements()))
tsv('link-altri-domini-beactive.tsv', ['host', 'href', 'link'], [(k[0], k[1], v) for k, v in altri_domini.most_common()])

# --- 4. tracciamenti
gtm_ids, ga4_ids = collections.Counter(), collections.Counter()
senza_gtm, senza_ga, doppio, ua, senza_ns, senza_consenso = [], [], [], [], [], []
CONSENSO_JS = re.compile(r'/assets/consenso\.js')
script_tot = collections.Counter()
senza_consenso_js = []
for u, r in ok.items():
    sc = r.get('script') or []
    for s in sc: script_tot[re.sub(r'\?.*$', '', s)] += 1
    if any(CONSENSO_JS.search(s or '') for s in sc):
        # il banner carica GTM-MKSW3XG e GA4 solo dopo il consenso, con Consent Mode
        r['gtm'] = sorted(set((r.get('gtm') or []) + ['GTM-MKSW3XG (via consenso.js)']))
        r['consenso'] = True; r['gtm_noscript'] = r.get('gtm_noscript') or False
    else:
        senza_consenso_js.append(u)
for u, r in ok.items():
    for g in r.get('gtm', []): gtm_ids[g] += 1
    for g in r.get('ga4', []): ga4_ids[g] += 1
    if not r.get('gtm'): senza_gtm.append(u)
    if not r.get('gtm') and not r.get('ga4'): senza_ga.append(u)
    if r.get('gtm') and r.get('gtag_js'): doppio.append(u)
    if r.get('ua'): ua.append(u)
    if r.get('gtm') and not r.get('gtm_noscript'): senza_ns.append(u)
    if (r.get('gtm') or r.get('ga4')) and not r.get('consenso'): senza_consenso.append(u)
R['tracciamenti'] = {'id_tag_manager': dict(gtm_ids), 'id_ga4': dict(ga4_ids),
                     'pagine_senza_tag_manager': len(senza_gtm), 'pagine_senza_nessun_tracciamento': len(senza_ga),
                     'pagine_con_tag_manager_e_gtag_insieme': len(doppio), 'pagine_con_vecchio_universal_analytics': len(ua),
                     'pagine_tag_manager_senza_noscript': len(senza_ns), 'pagine_senza_consent_mode': len(senza_consenso),
                     'senza_tag_manager_per_sezione': dict(collections.Counter('/' + (urlparse(u).path.strip('/').split('/') or [''])[0] for u in senza_gtm).most_common(20))}
R['tracciamenti']['pagine_senza_consenso_js'] = len(senza_consenso_js)
R['tracciamenti']['senza_consenso_js_per_sezione'] = dict(collections.Counter('/' + (urlparse(u).path.strip('/').split('/') or [''])[0] for u in senza_consenso_js).most_common(20))
R['tracciamenti']['script_piu_usati'] = script_tot.most_common(25)
R['tracciamenti']['pagine_senza_datalayer'] = sum(1 for r in ok.values() if not r.get('datalayer'))
tsv('senza-consenso-js.tsv', ['url'], [(u,) for u in sorted(senza_consenso_js)])
tsv('senza-tag-manager.tsv', ['url'], [(u,) for u in sorted(senza_gtm)])
tsv('tracciamento-doppio.tsv', ['url'], [(u,) for u in sorted(doppio)])

# --- altri controlli utili
non200 = [(u, r.get('stato'), r.get('location') or r.get('errore') or '') for u, r in pagine.items() if r.get('stato') != 200]
sitemap_non_ok = [u for u in sitemap if (pagine.get(u) or {}).get('stato') != 200 or noindex(pagine.get(u) or {})]
titoli = collections.Counter(r.get('title') for r in ok.values() if not noindex(r))
R['altro'] = {'url_sitemap_non_200_o_noindex': len(sitemap_non_ok), 'title_duplicati': sum(1 for t, n in titoli.items() if n > 1),
              'pagine_senza_h1': sum(1 for r in ok.values() if not r.get('h1')), 'pagine_con_piu_h1': sum(1 for r in ok.values() if len(r.get('h1') or []) > 1)}
tsv('non-200.tsv', ['url', 'stato', 'destinazione_o_errore'], sorted(non200, key=lambda x: str(x[1])))
tsv('sitemap-da-correggere.tsv', ['url', 'stato', 'noindex'], [(u, (pagine.get(u) or {}).get('stato'), noindex(pagine.get(u) or {})) for u in sorted(sitemap_non_ok)])
tsv('title-duplicati.tsv', ['title', 'pagine'], [(t, n) for t, n in titoli.most_common() if n > 1])
(OUT / 'riepilogo.json').write_text(json.dumps(R, ensure_ascii=False, indent=1), encoding='utf-8')
print(json.dumps(R, ensure_ascii=False, indent=1)[:4000])
