#!/usr/bin/env python3
"""Pagine comuni aree bianche: dai file attuali di beactive.it al nuovo sito.

Mantiene testi, dati, disegno del borgo, title, description, canonical, H1/H2 e FAQ di ogni comune.
Cambia: palette (verde del nuovo sito), menu, link al nuovo sito, sezione offerte (4 offerte con prezzi
di attivazione da area bianca), testi superati sulle offerte e link rotto alla mappa.

Uso: python3 trasforma.py comuni-beactive.json cartella_uscita
"""
import gzip, hashlib, json, re, sys
from pathlib import Path

SRC, OUT = Path(sys.argv[1]), Path(sys.argv[2])
raw = SRC.read_bytes()
if raw[:2] == b'\x1f\x8b':
    raw = gzip.decompress(raw)
D = json.loads(raw)
STYLE = D['style']
PAGES = D['pages']

# ---------- palette ----------
COLORI = {
    '#18b6d6': '#0f7a43',  # azzurro fibra -> verde
    '#14303a': '#0b3d2e',  # blu petrolio -> verde bosco profondo
    '#5b6b70': '#56675f',
    '#eef3f4': '#eef6f1',
    '#f6f9fa': '#f5faf7',
    '#e7f0f2': '#e4f2e9',
    '#2c4650': '#2a4a3c',
    '#3a525b': '#3a5248',
    '#2f4952': '#2e4a3e',
    '#e3e9eb': '#e1ebe5',
    '#d6e0e3': '#d4e3d9',
    '#cfdadd': '#cddcd2',
    '#ddf4f9': '#dcf5e6',
    '#0b7f97': '#0b6b3a',
    '#c7d6db': '#c6dccf',
    '#8fa6ad': '#8fb09d',
    '#9aabb0': '#9ab3a5',
    '#b8c7cb': '#b8cdbf',
    '#cfe0e4': '#d3e8da',
    '#b6ced4': '#b4d4bf',
    '#dde9ec': '#dcebe1',
    '#dfe8eb': '#dde9e1',
    '#9fdeec': '#a6e9c2',
}
HEX = re.compile(r'#[0-9a-fA-F]{6}\b')


def ricolora(s):
    return HEX.sub(lambda m: COLORI.get(m.group(0).lower(), m.group(0)), s)


CSS_EXTRA = """
/* Nuovo sito: segnali menta su fondo scuro */
.numeri strong{color:#7ee2a8}
:focus-visible{outline-color:#0f7a43}
/* Offerte: 4 schede compatte */
.offerte{grid-template-columns:repeat(4,1fr);gap:20px;align-items:stretch}
@media (max-width:1100px){.offerte{grid-template-columns:1fr 1fr}}
@media (max-width:640px){.offerte{grid-template-columns:1fr}}
.offerta{padding:30px 22px 24px;position:relative;background:#fff}
.offerta .nome{font-size:28px}
.offerta .per-chi{margin-bottom:14px;font-size:16px}
.offerta .prezzo{font-size:52px}
.offerta .prezzo-nota{margin:4px 0 14px}
.offerta .velo{display:flex;flex-wrap:wrap;gap:6px;margin:0 0 14px;padding:0;list-style:none}
.offerta .velo li{padding:5px 10px;border-radius:999px;background:#e4f2e9;color:#0b3d2e;font-weight:600;font-size:14px}
.offerta .velo li::before{display:none}
.offerta .tag{position:absolute;top:-13px;left:22px;background:var(--arancio);color:#fff;font:600 13px/1 Barlow,sans-serif;padding:7px 12px;border-radius:999px;letter-spacing:.02em}
.offerta .att{margin:0 0 18px;padding:10px 12px;border-radius:10px;background:#fff0e6;color:#7a2e04;font-size:15px;line-height:1.35}
.offerta .att b{font-size:17px}
.offerta ul.punti{font-size:16px;gap:8px;margin:0 0 22px}
.offerta .btn{align-self:stretch;justify-content:center;padding:15px 20px}
.offerta .dettagli{margin-top:12px;font-size:15px;font-weight:600;color:var(--notte);text-align:center}
.offerta.premium{background:#0b3d2e;border-color:#0b3d2e;color:#fff}
.offerta.premium .prezzo{color:#fff}
.offerta.premium .per-chi,.offerta.premium .prezzo-nota{color:#c6dccf}
.offerta.premium .velo li{background:rgba(126,226,168,.16);color:#7ee2a8}
.offerta.premium ul.punti li::before{background:#7ee2a8}
.offerta.premium .tag{background:#7ee2a8;color:#0b3d2e}
.offerta.premium .att{background:rgba(255,94,19,.16);color:#ffd9c4}
.offerta.premium .dettagli{color:#7ee2a8}
.offerta .prezzo{white-space:nowrap}
.offerta .prezzo small{font-size:22px}
.offerta .btn{font-size:17px}
"""

CSS_FILES = {}  # testo stile originale -> nome del file css nel nuovo sito


def css_per(stile):
    if stile not in CSS_FILES:
        nuovo = ricolora(stile) + CSS_EXTRA
        ver = hashlib.md5(nuovo.encode()).hexdigest()[:8]
        nome = 'comuni.css' if not CSS_FILES else f'comuni-{len(CSS_FILES) + 1}.css'
        CSS_FILES[stile] = (nome, ver, nuovo)
    nome, ver, _ = CSS_FILES[stile]
    return f'<link rel="stylesheet" href="{nome}?v={ver}">'


# ---------- offerte ----------
# Prezzi dei comuni in area bianca = listino FTTH CD (schema prezzi FiberEvolution, dic 2026)
OFFERTE = [
    dict(nome='FiberEvolution Base', per='Per chi ha già un suo modem', prezzo='13,90', poi='20,90',
         velo=['1 Giga ↓', '1 Giga ↑', 'Simmetrica'], att=('9,90', '29,90'),
         punti=['Assistenza: presa in carico in 4 ore', 'App dedicata Smart', 'Usi il tuo modem'],  # 12/12/2026 (silvia): Base senza VoIP
         shop='f_1', url='/offerta-internet-casa-base/', classe='', tag=''),
    dict(nome='FiberEvolution Full', per='Con FRITZ!Box 4630 Wi-Fi 7 incluso', prezzo='15,90', poi='22,90',
         velo=['1 Giga ↓', '1 Giga ↑', 'Simmetrica'], att=('9,90', '29,90'),
         punti=['FRITZ!Box 4630 Wi-Fi 7 incluso', 'Chiamate illimitate verso fissi e mobili', 'Assistenza: presa in carico in 4 ore', 'App dedicata Smart'],
         shop='f_2', url='/offerta-internet-casa-full/', classe=' consigliata', tag='La più scelta'),
    dict(nome='IperFiber', per='La fibra premium, con Flexy', prezzo='17,90', poi='24,90',
         velo=['2,5 Giga ↓', '1 Giga ↑', 'QoS prioritario'], att=('29,90', None),
         punti=['<strong>Assistenza in 1 ora</strong>, anche proattiva', '<strong>Flexy</strong>: fino a 40 giorni l\'anno senza canone', '<strong>App dedicata Evoluta</strong>', 'Chiamate illimitate e FRITZ!Box 4630 inclusi'],
         shop='f_4', url='/offerta-internet-casa-plus/', classe=' premium', tag='Premium'),
    dict(nome='IperFiber Mobile', per='IperFiber con SIM o eSIM inclusa', prezzo='19,90', poi='28,90',
         velo=['2,5 Giga ↓', '1 Giga ↑', '+ SIM 200 Giga'], att=('29,90', None),
         punti=['Tutto IperFiber, Flexy compreso', '<strong>SIM o eSIM</strong>: 200 Giga al mese', 'Minuti illimitati e 100 SMS', 'Assistenza in 1 ora e App Evoluta'],
         shop='f_5', url='/offerta-internet-casa-plus/', classe=' premium', tag='Fibra + Mobile'),
]


def scheda(o):
    velo = ''.join(f'<li>{v}</li>' for v in o['velo'])
    punti = ''.join(f'<li>{p}</li>' for p in o['punti'])
    tag = f'<span class="tag">{o["tag"]}</span>' if o['tag'] else ''
    return (f'<div class="offerta{o["classe"]}">{tag}'
            f'<p class="nome">{o["nome"]}</p><p class="per-chi">{o["per"]}</p>'
            f'<ul class="velo" aria-label="Velocità">{velo}</ul>'
            f'<p class="prezzo">{o["prezzo"]}<small> €/mese</small></p>'
            f'<p class="prezzo-nota">per i primi 6 mesi, poi {o["poi"]} €/mese</p>'
            + (f'<p class="att">Attivazione in area bianca: <b>{o["att"][0]} €</b> anziché {o["att"][1]} €</p>' if o['att'][1]
               else f'<p class="att">Attivazione: <b>{o["att"][0]} €</b></p>') +
            f'<ul class="punti">{punti}</ul>'
            f'<a class="btn btn-primario" href="https://shop.beactive.it/Shop_Plus.aspx?step=2&amp;o={o["shop"]}" rel="noopener" target="_blank">Scegli {o["nome"].replace("FiberEvolution ", "")}</a>'
            f'<a class="dettagli" href="{o["url"]}">Dettagli dell\'offerta</a></div>')


SCHEDE = '\n        '.join(scheda(o) for o in OFFERTE)
INTRO_OFF = ('Quattro offerte senza vincoli: Base e Full fino a 1 Giga simmetrico, '
             'IperFiber e IperFiber Mobile fino a 2,5 Giga con assistenza in 1 ora e servizio Flexy. '
             'Chiamate illimitate incluse con Full, IperFiber e IperFiber Mobile. '
             'Essendo un comune in area bianca, il canone dopo la promo è più basso e Base e Full si attivano a 9,90 €.')
NOTE_OFF = ('Prezzi IVA inclusa, riservati ai comuni in area bianca. Attivazione: Base e Full 9,90 € (anziché 29,90 €), IperFiber e IperFiber Mobile 29,90 €. '
            'Deposito cauzionale per il modem: 20 € con Full, IperFiber e IperFiber Mobile. '
            'La velocità di 2,5 Giga è disponibile sui civici raggiunti dalla fibra FTTH Open Fiber. '
            'In caso di recesso entro 36 mesi si restituiscono il modem (se incluso nell'offerta), gli 80 € di sconto sull'attivazione e lo sconto sui canoni dei primi 6 mesi rispetto al prezzo a regime.')

# ---------- menu ----------
NAV = ('<nav aria-label="Menu principale">\n'
       '      <span class="nav-drop"><a href="/offerte-internet-casa/">Offerte</a><span class="nav-sub"><a href="/offerte-internet-casa/">Offerte internet casa</a><a href="/offerte-fibra/offerte-fibra-casa/">Offerte fibra</a><a href="/internet-senza-linea-telefonica/">Internet senza telefono</a><a href="/wi-fi-casa/">Wi-Fi casa</a></span></span>\n'
       '      <a href="/verifica-copertura/verifica-copertura-fibra/">Copertura</a>\n'
       '      <a href="/copertura-fibra-comuni/">Comuni aree bianche</a>\n'
       '      <a href="/news/">Guide e news</a>\n'
       '      <a href="/supporto-offerte-fibra-adsl/">Assistenza</a>\n'
       '      <a href="/accesso-areariservata/">Area clienti</a>\n'
       '    </nav>')

problemi = []


def trasforma_comune(slug, h):
    h = h.replace('<style>@@STYLE@@</style>', '<style>' + STYLE + '</style>')
    h, n = re.subn(r'<style>([\s\S]*?)</style>', lambda m: css_per(m.group(1)), h, count=1)
    if not n: problemi.append((slug, 'stile'))
    # menu
    h, n = re.subn(r'<nav aria-label="Menu principale">[\s\S]*?</nav>', NAV, h, count=1)
    if not n: problemi.append((slug, 'menu'))
    # offerte: sostituisce la griglia, l'intro e la nota (il titolo H2 resta)
    m = re.search(r'(<section id="offerte"[\s\S]*?<h2 id="offerte-titolo">[\s\S]*?</h2>)\s*<p>[\s\S]*?</p>([\s\S]*?)<div class="offerte">[\s\S]*?<p class="costi-note">[\s\S]*?</p>', h)
    if not m:
        problemi.append((slug, 'offerte'))
    else:
        nuovo = (m.group(1) + f'\n        <p>{INTRO_OFF}</p>' + m.group(2) + '<div class="offerte">\n        ' + SCHEDE +
                 f'\n      </div>\n      <p class="costi-note">{NOTE_OFF}</p>')
        h = h[:m.start()] + nuovo + h[m.end():]
    # passi: le offerte ora sono quattro
    h = h.replace('<p>Base o Full, e completa l\'ordine online in pochi minuti.</p>',
                  '<p>Base, Full, IperFiber o IperFiber Mobile: completi l\'ordine online in pochi minuti.</p>')
    # link alla mappa inesistente sul sito attuale -> pagina indice dei comuni
    h = h.replace('href="copertura-fibra-aree-bianche.html', 'href="/copertura-fibra-comuni/')
    # loghi: stessi file nel nuovo sito
    h = h.replace('src="https://www.beactive.it/internet-casa/', 'src="/internet-casa/').replace('src="https://www.beactive.it/offerte-fibra-img/', 'src="/offerte-fibra-img/')
    # informativa per i consumatori: pagina su beactive.it al posto di quella di activenetwork.it
    h = h.replace('href="https://activenetwork.it/informativa-consumatori.asp"', 'href="/informativa-consumatori/"')
    # palette nel corpo (disegno del borgo, stili in linea)
    h = ricolora(h)
    return h


def trasforma_indice(h):
    h = re.sub(r'<style>([\s\S]*?)</style>', lambda m: '<style>' + ricolora(m.group(1)) + '\n.numeri strong{color:#7ee2a8}\n</style>', h, count=1)
    h, n = re.subn(r'<nav aria-label="Menu principale">[\s\S]*?</nav>', NAV, h, count=1)
    h = h.replace('href="copertura-fibra-aree-bianche.html', 'href="/copertura-fibra-comuni/')
    h = h.replace('href="https://activenetwork.it/informativa-consumatori.asp"', 'href="/informativa-consumatori/"')
    return ricolora(h)


dest = OUT / 'copertura-fibra-comuni'
dest.mkdir(parents=True, exist_ok=True)
n = 0
for slug, h in PAGES.items():
    if slug == '__index__':
        (dest / 'index.html').write_text(trasforma_indice(h), encoding='utf-8')
    else:
        (dest / slug).write_text(trasforma_comune(slug, h), encoding='utf-8')
        n += 1
for nome, ver, testo in CSS_FILES.values():
    (dest / nome).write_text(testo, encoding='utf-8')
print(f'{n} pagine comune + indice in {dest}; fogli di stile: {[(v[0], v[1]) for v in CSS_FILES.values()]}')
from collections import Counter
print('problemi:', Counter(p for _, p in problemi), problemi[:10])
