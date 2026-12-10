#!/usr/bin/env python3
"""Pagine comuni: velocita' delle offerte aggiornate e due schede velocita' (stesso modello della pagina Flexy).

- Base e Full: fino a 1 Giga in download e 1 Giga in upload
- IperFiber e IperFiber Mobile: fino a 2,5 Giga in download e 1 Giga in upload
Sostituisce i testi "1,2/1,2 Giga" e "1 Giga" (title, description, testata, zone, passaggi, FAQ) e mette le due schede
nella fascia dei numeri. Rilanciabile: le pagine gia' aggiornate restano come sono.

Uso: python3 strumenti/comuni/velocita.py sito/www/copertura-fibra-comuni
"""
import hashlib, re, sys
from pathlib import Path

DIR = Path(sys.argv[1] if len(sys.argv) > 1 else 'sito/www/copertura-fibra-comuni')
MAX = 2500


def impronta(nome):
    return hashlib.sha1((DIR / nome).read_bytes()).hexdigest()[:8]


def scheda(etichetta, giu, su, piede1, piede2, top=False):
    def metrica(tag, v):
        return ('<div class="speed-metric"><div class="speed-metric-head">'
                f'<span class="speed-metric-tag">{tag}</span>'
                f'<span class="speed-value"><span class="speed-count" data-target="{v}">0</span><span class="speed-unit"> Mbps</span></span>'
                f'</div><div class="speed-bar"><div class="speed-bar-fill" data-bar style="--w:{round(v / MAX * 100)}%"></div></div></div>')
    return (f'<div class="speed-card{" top" if top else ""}">'
            f'<div class="speed-card-head"><span class="speed-label">{etichetta}</span><span class="speed-live">Live</span></div>'
            f'{metrica("Download", giu)}{metrica("Upload", su)}'
            f'<div class="speed-foot"><span>{piede1}</span><span>{piede2}</span></div></div>')


DUO = ('\n      <div class="speed-duo" role="group" aria-label="Velocit&#224; massime delle offerte Beactive">'
       + scheda('Base e Full', 1000, 1000, 'Fino a 1 Giga simmetrico', 'Download = upload')
       + scheda('IperFiber e IperFiber Mobile', 2500, 1000, 'Fino a 2,5 Giga', 'QoS + Flexy', top=True)
       + '</div>')

FAQ_NUOVA = ('Base e Full arrivano fino a 1 Gigabit/s in download e in upload; IperFiber e IperFiber Mobile '
             'fino a 2,5 Gigabit/s in download e 1 Gigabit/s in upload')

SOST = [
    # template con la scheda velocita' (1,2/1,2 Giga)
    ('fino a 1,2/1,2 Giga in download e upload', 'fino a 2,5 Giga in download e 1 Giga in upload'),
    ('le offerte FiberEvolution arrivano fino a 1,2/1,2 Gigabit/s, in download e in upload', FAQ_NUOVA),
    ('<strong>1,2/1,2 Giga</strong>', '<strong>2,5 Giga</strong>'),
    ("l'unico servizio di fibra vera che ti garantisce il massimo della velocit&#224; anche in upload",
     'velocit&#224; massima con IperFiber, e fino a 1 Giga anche in upload'),
    ('fino a 1,2/1,2 Giga', 'fino a 2,5 Giga'),
    # template semplice (1 Giga)
    ('fino a 1 Giga in download</span>', 'fino a 2,5 Giga in download e 1 Giga in upload</span>'),
    ('le offerte FiberEvolution arrivano fino a 1 Gigabit/s in download', FAQ_NUOVA),
    ('<strong>1 Giga</strong><span>velocit&#224; massima con Beactive</span>', '<strong>2,5 Giga</strong><span>velocit&#224; massima con Beactive</span>'),
    ('copertura Open Fiber fino a 1 Giga |', 'copertura Open Fiber fino a 2,5 Giga |'),
    ('fino a 1 Giga | Beactive', 'fino a 2,5 Giga | Beactive'),
    ('la fibra Beactive fino a 1 Giga.', 'la fibra Beactive fino a 2,5 Giga.'),
    ('navighi con Beactive fino a 1 Giga.', 'navighi con Beactive fino a 2,5 Giga.'),
    ('sei online fino a 1 Giga.', 'sei online fino a 2,5 Giga.'),
    ('naviga con Beactive fino a 1 Giga.', 'naviga con Beactive fino a 2,5 Giga.'),
]


def chiusura_div(s, inizio):
    """Posizione subito dopo il </div> che chiude il <div> che comincia in 'inizio'."""
    livello, i = 0, inizio
    for m in re.finditer(r'<div\b|</div>', s[inizio:]):
        livello += 1 if m.group(0) == '<div' else -1
        if livello == 0:
            return inizio + m.end()
    raise ValueError('div non chiuso')


def aggiorna(s, css, js):
    if 'speed-duo' in s:
        return s, 'gia'
    for a, b in SOST:
        s = s.replace(a, b)
    # vecchia scheda singola (1,2/1,2) e il suo script
    i = s.find('<div class="speed-card" id="speedCard">')
    if i >= 0:
        s = s[:i].rstrip() + s[chiusura_div(s, i):]
    s = re.sub(r'<script>\s*/\* Barre velocita\'[\s\S]*?</script>\s*', '', s)
    # due schede in fondo alla fascia dei numeri
    n = s.find('<div class="numeri"')
    if n < 0:
        return s, 'senza-numeri'
    w = s.find('<div class="wrap">', n)
    fine = chiusura_div(s, w) - len('</div>')
    s = s[:fine].rstrip() + DUO + '\n    ' + s[fine:]
    s = re.sub(r'(<link rel="stylesheet" href="comuni(?:-\d)?\.css\?v=[0-9a-f]+">)', r'\1\n<link rel="stylesheet" href="velocita.css?v=' + css + '">', s, count=1)
    s = s.replace('</body>', f'<script defer src="velocita.js?v={js}"></script>\n</body>', 1)
    return s, 'ok'


def main():
    css, js = impronta('velocita.css'), impronta('velocita.js')
    conta, residui = {}, []
    for f in sorted(DIR.glob('*.html')):
        s = f.read_text(encoding='utf-8')
        nuovo, esito = aggiorna(s, css, js)
        conta[esito] = conta.get(esito, 0) + 1
        if nuovo != s:
            f.write_text(nuovo, encoding='utf-8')
        if re.search(r'1,2/1,2|fino a 1 Giga(?! simmetrico| in upload)|arrivano fino a 1 Gigabit/s in download(?! e in upload; Iper)', nuovo):
            residui.append(f.name)
    print(conta, 'pagine con testi residui:', len(residui), residui[:10])


main()
