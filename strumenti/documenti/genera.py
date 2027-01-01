#!/usr/bin/env python3
"""Genera i documenti contrattuali e di trasparenza di Beactive (offerte FiberEvolution) in PDF.

Uso:  python3 strumenti/documenti/genera.py          (PDF + pagina)
      python3 strumenti/documenti/genera.py pagina   (solo la pagina /informativa-consumatori/)
      python3 strumenti/documenti/genera.py portali  (solo i contratti Facile.it e MutuiOnline)
Scrive in sito/www/normecontratti/:
  - Fiberevolution_condizioni_di_contratto.pdf (e la copia con lo spazio nel nome, usata da vecchi link)
  - Fiberevolution_cdc_facile.pdf e Fiberevolution_cdc_mutuionline.pdf (articoli propri in condizioni-portali.txt)
  - Sintesi_contrattuale_<offerta>.pdf   (modello del Regolamento di esecuzione UE 2019/2243)
  - Scheda_offerta_<offerta>.pdf         (campi della scheda offerta AGCOM, come gli "Allegato 1" di Active Network)

Prezzi e condizioni stanno tutti in OFFERTE e COMUNI qui sotto: cambiare qui e rilanciare lo script.
Richiede Python 3 con Playwright (Chromium) per la stampa in PDF.
"""
import base64, html, re, shutil, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'sito' / 'www' / 'normecontratti'
TXT_CONDIZIONI = Path(__file__).with_name('condizioni-fiberevolution.txt')
LOGO = ROOT / 'sito' / 'www' / 'internet-casa' / 'loghi' / 'logo-beactive.png'

AGGIORNAMENTO = '30/12/2026'
AGGIORNAMENTO_CONDIZIONI = '31/12/2026'   # le Condizioni generali hanno una data propria
AGGIORNAMENTO_PORTALI = '01/01/2027'   # i contratti Facile.it e MutuiOnline hanno una data propria
AGGIORNAMENTO_CARTA = '30/12/2026'   # la Carta dei servizi ha una data propria

SOCIETA = {
    'nome': 'Active Network S.p.A.',
    'marchio': 'Beactive',
    'sede': 'Via Caldera 21, 20153 Milano',
    'piva': '01599530563',
    'rea': 'Registro delle imprese di Milano n. 209537',
    'capitale': 'Capitale sociale euro 536.650,00 i.v.',
    'tel': '800 131010',
    'email': 'info@activenetwork.it',
    'pec_contratti': 'contratti.active@pec.it',
    'area': 'accedi.beactive.it',
    'sito': 'www.beactive.it',
}

# Condizioni comuni a tutte le offerte FiberEvolution (Condizioni generali, artt. 1.8-7.3)
COMUNI = {
    'mesi_promo': 6,
    'sconto_attivazione': 80.00,      # listino = promo + 80 (art. 3.2)
    'mesi_restituzione': 36,
    'gestione_recesso': 39.00,
    'deposito': 20.00,                # non per Base (art. 5.9)
    'contributo_incasso': 1.90,       # al mese, esente IVA art. 10 (art. 5.3)
    'scatto': 0.20,
    'ip_dinamico': 1.00,
    'ip_statico': 5.00,
    'gaming': 1.50,
    'mancata_restituzione_modem': 120.00,
    'sostituzione_modem': 12.00,
    'insoluto': 2.50,
}

OFFERTE = [
    {
        'id': 'Base', 'nome': 'FiberEvolution Base', 'pagina': '/offerta-internet-casa-base/',
        'promo': 13.90, 'regime': 21.90, 'regime_ab': 20.90, 'attivazione': 29.90, 'attivazione_ab': 9.90,
        'tecnologie': 'FTTH e FTTC (VDSL/EVDSL)', 'solo_ftth': False,
        'down': 1000, 'up': 1000, 'voce': False, 'modem': None, 'deposito': False,
        'assistenza': 'presa in carico delle segnalazioni entro 4 ore', 'app': 'MyBeactive Smart',
        'flexy': False, 'mobile': False, 'gaming': False,
        'tipo': 'Solo internet, senza modem (si usa un apparato proprio)', 'mercato': 'Internet fisso',
    },
    {
        'id': 'Full', 'nome': 'FiberEvolution Full', 'pagina': '/offerta-internet-casa-full/',
        'promo': 15.90, 'regime': 23.90, 'regime_ab': 22.90, 'attivazione': 29.90, 'attivazione_ab': 9.90,
        'tecnologie': 'FTTH e FTTC (VDSL/EVDSL)', 'solo_ftth': False,
        'down': 1000, 'up': 1000, 'voce': True,
        'modem': 'FRITZ!Box 4630 Wi-Fi 7 (FTTH) o FRITZ!Box 7630 (FTTC), in comodato d\'uso gratuito', 'deposito': True,
        'assistenza': 'presa in carico delle segnalazioni entro 4 ore', 'app': 'MyBeactive Smart',
        'flexy': False, 'mobile': False, 'gaming': True,
        'tipo': 'Internet e voce fissa con modem in comodato', 'mercato': 'Internet + voce fisso',
    },
    {
        'id': 'IperFiber', 'nome': 'IperFiber', 'pagina': '/offerta-internet-casa-plus/',
        'promo': 17.90, 'regime': 25.90, 'regime_ab': 24.90, 'attivazione': 29.90, 'attivazione_ab': 29.90,
        'tecnologie': 'FTTH e FTTC (VDSL/EVDSL)', 'solo_ftth': False,
        'down': 2500, 'up': 1000, 'voce': True,
        'modem': 'FRITZ!Box 4630 Wi-Fi 7 (FTTH) o FRITZ!Box 7630 (FTTC), in comodato d\'uso gratuito', 'deposito': True,
        'assistenza': 'presa in carico delle segnalazioni entro 1 ora, anche in modo proattivo', 'app': 'MyBeactive Evoluta (con assistente AI)',
        'flexy': True, 'mobile': False, 'gaming': True,
        'tipo': 'Internet premium e voce fissa con modem in comodato', 'mercato': 'Internet + voce fisso',
    },
    {
        'id': 'IperFiber_Mobile', 'nome': 'IperFiber Mobile', 'pagina': '/offerta-internet-casa-plus/',
        'promo': 19.90, 'regime': 29.90, 'regime_ab': 28.90, 'attivazione': 29.90, 'attivazione_ab': 29.90,
        'tecnologie': 'FTTH e FTTC (VDSL/EVDSL)', 'solo_ftth': False,
        'down': 2500, 'up': 1000, 'voce': True,
        'modem': 'FRITZ!Box 4630 Wi-Fi 7 (FTTH) o FRITZ!Box 7630 (FTTC), in comodato d\'uso gratuito', 'deposito': True,
        'assistenza': 'presa in carico delle segnalazioni entro 1 ora, anche in modo proattivo', 'app': 'MyBeactive Evoluta (con assistente AI)',
        'flexy': True, 'mobile': True, 'gaming': True,
        'tipo': 'Internet premium, voce fissa e SIM o eSIM, con modem in comodato', 'mercato': 'Internet + voce fisso + mobile',
    },
]


def eur(v):
    s = f'{v:,.2f}'.replace(',', 'X').replace('.', ',').replace('X', '.')
    return s + ' €'


def mb(v):
    return '2,5 Gbit/s (2.500 Mbit/s)' if v == 2500 else '1 Gbit/s (1.000 Mbit/s)'


E = html.escape

CSS = """
@font-face{font-family:'Doc';src:url('file:///usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf')}
@font-face{font-family:'Doc';font-weight:700;src:url('file:///usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf')}
@page{size:A4;margin:16mm 15mm 18mm}
*{box-sizing:border-box}
body{font-family:'Doc',Arial,sans-serif;font-size:9.6pt;line-height:1.42;color:#1d2a25;margin:0}
.head{display:flex;justify-content:space-between;align-items:flex-start;border-bottom:2.5px solid #145a43;padding-bottom:7px;margin-bottom:12px}
.head img{height:34px}
.head .co{text-align:right;font-size:8pt;color:#46564f;line-height:1.35}
h1{font-size:16pt;color:#145a43;margin:6px 0 2px}
.sub{color:#46564f;font-size:9pt;margin:0 0 10px}
h2{font-size:10.5pt;color:#fff;background:#145a43;padding:4px 8px;margin:14px 0 6px;break-after:avoid}
h3{font-size:9.8pt;color:#145a43;margin:9px 0 3px;break-after:avoid}
p{margin:0 0 6px}
ul{margin:0 0 6px;padding-left:16px}li{margin:0 0 2px}
.intro{border:1px solid #dbe5e0;background:#eef4f1;padding:7px 9px;font-size:8.8pt;margin-bottom:8px}
table{width:100%;border-collapse:collapse;margin:2px 0 8px;font-size:9pt}
tr{break-inside:avoid}
th,td{border:1px solid #c9d6d0;padding:4px 6px;text-align:left;vertical-align:top}
th{background:#eef4f1;width:44%;font-weight:700}
thead th{background:#145a43;color:#fff;width:auto}
.num{white-space:nowrap}
.eg{background:#fff6f1;border-left:3px solid #ff5e13;padding:3px 8px;margin:3px 0 6px;font-weight:700}
.note{font-size:8.2pt;color:#46564f}
.art{margin:0 0 4px}
.art b{color:#145a43}
b.n{color:#145a43}
"""


def pagina(titolo, corpo):
    logo = base64.b64encode(LOGO.read_bytes()).decode()
    s = SOCIETA
    return f"""<!DOCTYPE html><html lang="it"><head><meta charset="utf-8"><title>{E(titolo)}</title><style>{CSS}</style></head><body>
<div class="head"><img src="data:image/png;base64,{logo}" alt="Beactive"><div class="co"><b>{s['nome']}</b> · marchio {s['marchio']}<br>{s['sede']} · P. IVA {s['piva']}<br>Tel. {s['tel']} · {s['email']} · PEC {s['pec_contratti']}</div></div>
{corpo}
</body></html>"""


# ---------- Condizioni generali ----------

def testo_html(path, segnaposti=None, testo=None):
    """Converte un testo con la sintassi di condizioni-fiberevolution.txt in HTML; @@NOME@@ su una riga = blocco HTML."""
    segnaposti = segnaposti or {}
    righe = (testo or path.read_text(encoding='utf-8')).split('\n')
    out, lista, numero = [], False, None
    def chiudi():
        nonlocal lista
        if lista: out.append('</ul>'); lista = False
    for r in righe:
        if r.startswith('%'):
            continue
        r = r.rstrip()
        if not r:
            chiudi(); continue
        if r.startswith('@@') and r.endswith('@@'):
            chiudi(); out.append(segnaposti[r.strip('@')]); continue
        for k, v in segnaposti.items():
            r = r.replace('@@' + k + '@@', v)
        if r.startswith('# '):
            chiudi(); out.append(f'<h2>{E(r[2:])}</h2>')
        elif r.startswith('## ') and re.fullmatch(r'\d+(\.\d+)+', r[3:].strip()):
            chiudi(); numero = r[3:].strip()
        elif r.startswith('## '):
            chiudi(); out.append(f'<h3>{E(r[3:])}</h3>')
        elif r.startswith('- '):
            if not lista: out.append('<ul>'); lista = True
            out.append(f'<li>{E(r[2:])}</li>')
        elif r.startswith('> '):
            chiudi(); out.append(f'<div class="eg">{E(r[2:])}</div>')
        else:
            chiudi()
            pre = f'<b class="n">{numero}</b> ' if numero else ''
            numero = None
            out.append(f'<p>{pre}{E(r)}</p>')
    chiudi()
    return '\n'.join(out)


def condizioni_html():
    corpo = ('<h1>Condizioni generali di contratto – servizio FiberEvolution</h1>'
             '<p class="sub">Offerte Base, Full, IperFiber e IperFiber Mobile · versione aggiornata al ' + AGGIORNAMENTO_CONDIZIONI + '</p>'
             + testo_html(TXT_CONDIZIONI))
    return pagina('Condizioni generali FiberEvolution', corpo)


# ---------- Condizioni generali dei portali (Facile.it, MutuiOnline) ----------

TXT_PORTALI = Path(__file__).with_name('condizioni-portali.txt')
PORTALI = [
    {'id': 'facile', 'nome': 'Facile.it', 'shop': 'https://shop.beactive.it/Shop_plus?CodRIV=WEBFACILE'},
    {'id': 'mutuionline', 'nome': 'MutuiOnline', 'shop': 'https://shop.beactive.it/Shop_plus?CodRIV=WEBSEGMOL'},
]


def articoli(testo):
    """Divide il testo in blocchi [(numero o None, righe)]: ogni '## n.n' apre un blocco, '# ' o la fine lo chiude."""
    blocchi = [(None, [])]
    for r in testo.split('\n'):
        m = re.match(r'## (\d+\.\d+)\b', r)
        if m:
            blocchi.append((m.group(1), []))
        elif r.startswith('# '):
            blocchi.append((None, []))
        blocchi[-1][1].append(r)
    return blocchi


def testo_portale(p):
    propri = {n: '\n'.join(b) for n, b in articoli(TXT_PORTALI.read_text(encoding='utf-8')) if n}
    out = []
    for n, b in articoli(TXT_CONDIZIONI.read_text(encoding='utf-8')):
        testo = propri.pop(n, None) if n else None
        if testo is None:
            testo = '\n'.join(b)
            # frasi del contratto principale che riguardano offerte non vendute dai portali
            for a, c in [
                (', oppure dall\'app dedicata (Smart per Base e Full, Evoluta per IperFiber e IperFiber Mobile)', ''),
                ('entro 4 ore con le offerte Base e Full ed entro 1 ora, anche in modo proattivo, con le offerte IperFiber e IperFiber Mobile', 'entro 4 ore'),
                ('; l\'area riservata e l\'app sono sempre disponibili', '; l\'area riservata è sempre disponibile'),
                (' Il QoS prioritario delle offerte IperFiber (art. 1.10) non modifica questa natura best effort.', ''),
            ]:
                testo = testo.replace(a, c)
        elif testo.split('\n', 1)[1].strip() == 'ESCLUSO':
            continue
        out.append(testo)
    if propri:
        raise SystemExit(f'Articoli di condizioni-portali.txt assenti nel contratto principale: {sorted(propri)}')
    testo = '\n'.join(out)
    senza_note = '\n'.join(r for r in testo.split('\n') if not r.startswith('%'))
    if 'IperFiber' in senza_note:
        raise SystemExit('Nel contratto dei portali è rimasto un riferimento a IperFiber: aggiornare condizioni-portali.txt')
    return testo


def portale_html(p):
    corpo = (f"<h1>Condizioni generali di contratto – servizio FiberEvolution {E(p['nome'])}</h1>"
             f"<p class=\"sub\">Offerte Base e Full riservate ai clienti {E(p['nome'])} · versione aggiornata al {AGGIORNAMENTO_PORTALI}</p>"
             + testo_html(None, {'SHOP': p['shop']}, testo_portale(p)))
    return pagina(f"Condizioni generali FiberEvolution {p['nome']}", corpo)


# ---------- Carta dei servizi ----------

TXT_CARTA = Path(__file__).with_name('carta-servizi-2026.txt')
MASSIMALE = ('In ogni caso l\'importo complessivo degli indennizzi riconosciuti per ciascun evento non può superare sei mensilità '
             'del canone mensile dell\'offerta sottoscritta in vigore al momento dell\'evento; restano fermi i massimali inferiori indicati in tabella.')
ATT = 'entro 20 gg solari per servizi VDSL, 75 gg solari per servizi FTTH, 90 gg solari per servizi FTTH in aree bianche, dall\'attivazione amministrativa del contratto*'
TRASL = 'FTTH 25 gg; FTTC (fibra mista rame), ADSL rame, GPON 40 gg; ADSL rame fuori rete Active Network 50 gg'
RIP = 'Superato il tempo massimo di riparazione: quarto giorno solare successivo alla segnalazione'
# (caso, impegno, privati, professionali)
INDENNIZZI = [
    ('Attivazione del servizio', ATT + '. Non dovuto se, superati i termini, il cliente non chiede il rimborso e prosegue con l\'attivazione',
     '7,50 € per giorno di ritardo; 10,00 € per i servizi FTTH', '15,00 € per giorno di ritardo; 20,00 € per i servizi FTTH'),
    ('Trasloco del servizio', TRASL, '7,50 € per giorno di ritardo; 10,00 € per i servizi FTTH', '15,00 € per giorno di ritardo; 20,00 € per i servizi FTTH'),
    ('Sospensione o cessazione del servizio (in assenza di presupposti o del previsto preavviso)', '',
     '7,50 € per giorno; 10,00 € per i servizi FTTH', '15,00 € per giorno; 20,00 € per i servizi FTTH'),
    ('Mancata informativa su ritardo o impedimento dell\'attivazione o del trasloco', 'Nei termini di attivazione e trasloco indicati sopra',
     '2,50 € per giorno di ritardo, fino a 300 €', '2,50 € per giorno di ritardo, fino a 300 €'),
    ('Disservizio (completa interruzione) imputabile ad Active Network', RIP, '6,00 € per giorno di interruzione', '12,00 € per giorno di interruzione'),
    ('Malfunzionamento del servizio (irregolarità o discontinuità) imputabile ad Active Network', RIP, '3,00 € per giorno di malfunzionamento', '6,00 € per giorno di malfunzionamento'),
    ('Disservizi nelle procedure di passaggio tra operatori imputabili ad Active Network', 'ADSL rame fuori rete Active Network 50 gg', '1,50 € per giorno di ritardo', '3,00 € per giorno di ritardo'),
    ('Portabilità del numero (in Active Network o verso altro operatore)', 'Servizi ADSL contestualmente all\'attivazione; servizi in fibra FTTH e FTTN e linee non attive (LNA) con successiva portabilità entro circa 20 giorni lavorativi dall\'inoltro della domanda all\'operatore di accesso',
     '5,00 € per giorno di ritardo', '10,00 € per giorno di ritardo'),
    ('Attivazione di servizi non richiesti', '', '5,00 € per ogni giorno di attivazione', '5,00 € per ogni giorno di attivazione'),
    ('Attivazione di profili tariffari non richiesti', '', '2,50 € per ogni giorno di attivazione', '2,50 € per ogni giorno di attivazione'),
    ('Perdita del numero imputabile ad Active Network', '', '100 € per ogni anno di precedente utilizzo, fino a 1.500 €', '400 € per ogni anno di precedente utilizzo, fino a 6.000 €'),
    ('Omessa o errata pubblicazione negli elenchi telefonici imputabile ad Active Network', '', '200 € per ogni anno di disservizio', '800 € per ogni anno di disservizio'),
    ('Mancata o ritardata risposta al reclamo', 'Entro 45 gg dalla ricezione della segnalazione', '2,50 € per ogni giorno di ritardo, fino a 300 €', '2,50 € per ogni giorno di ritardo, fino a 300 €'),
]
NOTE_IND = ('<p class="note">* Allineamento SDD e incasso dell\'attivazione. ' + MASSIMALE + ' '
            'Si ricorda che l\'utente che ha utilizzato i servizi di comunicazione elettronica in maniera anomala o, comunque, non conforme alla causa '
            'o alle condizioni del contratto stipulato, è escluso dagli indennizzi previsti dal regolamento di cui alla delibera n. 347/18/CONS per i '
            'disservizi conseguenti o, comunque, collegati a tale utilizzo.</p>')


def tab_indennizzi(col):
    r = ''.join(f'<tr><td><b>{E(c)}</b></td><td>{E(i)}</td><td>{E(v[col])}</td></tr>' for c, i, *v in INDENNIZZI)
    return f'<table><thead><tr><th>Casi</th><th>Impegni</th><th>Indennizzi</th></tr></thead>{r}</table>' + NOTE_IND


def carta_html():
    tecn = ('<table><thead><tr><th></th><th>Fibra</th><th>Fibra mista rame</th><th>ADSL rame</th></tr></thead>'
            '<tr><th>Tecnologia</th><td>FTTH e GPON</td><td>FTTN, VULA e Bitstream NGA</td><td>ADSL</td></tr>'
            '<tr><th>Download</th><td>fino a 2,5 Gbit/s (1 Gbit/s con Base e Full)</td><td>30/50/100/200 Mbit/s</td><td>20 Mbit/s</td></tr>'
            '<tr><th>Upload</th><td>fino a 1 Gbit/s</td><td>20 Mbit/s (30 Mbit/s ULL)</td><td>768 Kbit/s</td></tr></table>')
    obiettivi = ('<table>'
        '<tr><th>Tempo di attivazione del servizio (ordini con interventi tecnici sul campo)</th><td>Tempo tra la registrazione dell\'ordine e la disponibilità del servizio. Percentile 95%: 13,69 gg · percentile 99%: 16,89 gg · ordini validi completati entro la data concordata (60 gg): 96,45%</td></tr>'
        '<tr><th>Tasso di malfunzionamento per linea di accesso</th><td>Segnalazioni di malfunzionamenti effettivi su numero medio di linee in banda larga: 7,85% (annuale)</td></tr>'
        '<tr><th>Tempo minimo di funzionalità del servizio</th><td>Su base anno solare: 97%</td></tr>'
        '<tr><th>Tempo di riparazione dei malfunzionamenti</th><td>Tempo tra la segnalazione di un malfunzionamento effettivo e la sua eliminazione. Percentile 80%: 7,5 ore · percentile 95%: 8,1 ore · riparazioni completate entro il tempo massimo contrattualmente previsto: 91,20%</td></tr>'
        '<tr><th>Tempo di risposta alle chiamate al servizio clienti</th><td>Navigazione minima su IVR per l\'operatore umano: 34 s · tempo medio di risposta dell\'operatore: 48 s · chiamate con risposta entro 20 s: 59%</td></tr>'
        '<tr><th>Addebiti contestati</th><td>Fatture contestate sul totale emesso: 2,20%</td></tr></table>')
    seg = {'TECNOLOGIE': tecn, 'INDENNIZZI_PRIVATI': tab_indennizzi(0), 'INDENNIZZI_PROFESSIONALI': tab_indennizzi(1),
           'OBIETTIVI': obiettivi, 'TELEFONO': SOCIETA['tel']}
    corpo = ('<h1>Carta dei servizi 2026</h1><p class="sub">Active Network S.p.A. · servizi a marchio Beactive e Active Network · versione aggiornata al '
             + AGGIORNAMENTO_CARTA + '</p>' + testo_html(TXT_CARTA, seg))
    return pagina('Carta dei servizi 2026', corpo)


# ---------- Sintesi contrattuale (Reg. UE 2019/2243) ----------

def restituzione(o):
    c = COMUNI
    max_canoni = (o['regime'] - o['promo']) * c['mesi_promo']
    return (f"Se recedi entro {c['mesi_restituzione']} mesi dall'attivazione restituisci i benefici ricevuti: lo sconto sui canoni dei primi "
            f"{c['mesi_promo']} mesi rispetto al canone a regime ({eur(o['regime'] - o['promo'])} per ogni mese fruito, al massimo {eur(max_canoni)}) "
            f"e lo sconto di {eur(c['sconto_attivazione'])} sull'attivazione"
            + (", oltre al modem, da restituire integro e con l'imballo originale" if o['modem'] else '') + '.')


def sintesi_html(o):
    c = COMUNI
    servizi = [f"Accesso a internet in fibra con traffico illimitato, tecnologia {o['tecnologie']}."]
    if o['voce']:
        servizi.append(f"Linea voce VoIP con chiamate illimitate verso fissi e mobili nazionali (scatto alla risposta {eur(c['scatto'])}). Portabilità del numero fisso disponibile.")
    else:
        servizi.append('Linea voce non inclusa.')
    if o['mobile']:
        servizi.append('SIM o eSIM con 200 Giga di traffico dati al mese, minuti illimitati e 100 SMS verso numeri nazionali.')
    servizi.append(f"Assistenza: {o['assistenza']}; app {o['app']}.")
    if o['flexy']:
        servizi.append('Servizio Flexy: fino a 40 giorni l\'anno con linea a 5 Mbit/s e quota giornaliera del canone scalata (1/30 del canone mensile).')
    servizi.append(f"Apparecchiature: {o['modem']}." if o['modem'] else 'Apparecchiature: nessun modem incluso; il cliente usa un proprio apparato.')
    if o['gaming']:
        servizi.append(f"Opzione Gaming (solo FTTH): FRITZ!Box 4690 al posto del 4630, {eur(c['gaming'])} al mese in più.")

    vel = f"""<table>
<tr><th>Fibra FTTH – velocità massima stimata</th><td>{mb(o['down'])} in download · {mb(o['up'])} in upload{' (simmetrica)' if o['down']==o['up'] else ''}</td></tr>"""
    if not o['solo_ftth']:
        vel += """<tr><th>Fibra misto rame FTTC – velocità massima stimata</th><td>fino a 100 Mbit/s in download e 20 Mbit/s in upload (VDSL), fino a 200/20 Mbit/s dove disponibile EVDSL; il valore stimato per il civico è indicato durante l'ordine</td></tr>"""
    if o['flexy']:
        vel += "<tr><th>Velocità nei giorni Flexy</th><td>5 Mbit/s</td></tr>"
    vel += "</table>"

    ab = o['regime_ab'] != o['regime'] or o['attivazione_ab'] != o['attivazione']
    prezzo = f"""<table><thead><tr><th>Voce</th><th>Comuni non in area bianca</th><th>Comuni in area bianca (FTTH CD)</th></tr></thead>
<tr><td>Canone mensile per i primi {c['mesi_promo']} mesi</td><td class="num">{eur(o['promo'])}</td><td class="num">{eur(o['promo'])}</td></tr>
<tr><td>Canone mensile dal 7° mese</td><td class="num">{eur(o['regime'])}</td><td class="num">{eur(o['regime_ab'])}</td></tr>
<tr><td>Attivazione (una tantum)</td><td class="num">{eur(o['attivazione'])} (listino {eur(o['attivazione'] + c['sconto_attivazione'])})</td><td class="num">{eur(o['attivazione_ab'])} (listino {eur(o['attivazione_ab'] + c['sconto_attivazione'])})</td></tr>
<tr><td>Contributo di incasso</td><td colspan="2">{eur(c['contributo_incasso'])} al mese, esente IVA (art. 10 DPR 633/72)</td></tr>
<tr><td>Deposito cauzionale</td><td colspan="2">{eur(c['deposito']) + ', addebitato con il primo canone' if o['deposito'] else 'non previsto'}</td></tr>
</table>
<p class="note">Prezzi IVA inclusa per i consumatori; per chi sottoscrive con partita IVA i corrispettivi sono maggiorati del 22%. Opzioni a pagamento: IP pubblico dinamico +{eur(c['ip_dinamico'])} al mese, IP pubblico statico +{eur(c['ip_statico'])} al mese.</p>"""

    corpo = f"""<h1>Sintesi contrattuale – {E(o['nome'])}</h1>
<p class="sub">Servizio FiberEvolution · {E(SOCIETA['nome'])} (marchio Beactive) · {E(SOCIETA['sito'])}{E(o['pagina'])} · aggiornata al {AGGIORNAMENTO}</p>
<div class="intro">La presente sintesi contrattuale riporta gli elementi principali di questa offerta di servizi come prescritto dal diritto dell'UE (Regolamento di esecuzione (UE) 2019/2243). Aiuta a confrontare le offerte di servizi. Informazioni complete sul servizio sono riportate nelle Condizioni generali di contratto FiberEvolution e nella scheda dell'offerta, disponibili su {E(SOCIETA['sito'])}/informativa-consumatori/.</div>
<h2>Servizi e apparecchiature</h2><ul>{''.join(f'<li>{E(s)}</li>' for s in servizi)}</ul>
<h2>Velocità del servizio internet e mezzi di ricorso</h2>{vel}
<p>Il servizio è di tipo <i>best effort</i>{' e il QoS prioritario non costituisce una banda minima garantita' if o['flexy'] else ''}. Non è prevista una banda minima garantita (art. 7.1 delle Condizioni generali). La velocità effettiva dipende dalla rete, dalla distanza, dal Wi-Fi e dagli apparati del cliente.</p>
<p>Se la velocità misurata con il software Ne.Me.Sys. di AGCOM (www.misurainternet.it) è inferiore a quanto dichiarato, il cliente può presentare reclamo allegando la misura; se entro 30 giorni non vengono ripristinati i livelli dichiarati, può recedere senza costi per la parte di servizio interessata.</p>
<h2>Prezzo</h2>{prezzo}
<h2>Durata, rinnovo e risoluzione</h2><ul>
<li>Contratto a tempo indeterminato: puoi recedere in qualsiasi momento dall'area riservata o via PEC a {SOCIETA['pec_contratti']}.</li>
<li>Ripensamento: entro 14 giorni dalla conclusione del contratto senza costi (art. 52 Codice del consumo).</li>
<li>{E(restituzione(o))}</li>
<li>Costo di gestione del recesso: {eur(c['gestione_recesso'])}, anche oltre i {c['mesi_restituzione']} mesi.</li>
{'<li>Mancata restituzione del modem: penale di ' + eur(c['mancata_restituzione_modem']) + '.</li>' if o['modem'] else ''}
<li>Modifiche unilaterali comunicate con almeno 30 giorni di preavviso: se sfavorevoli puoi recedere entro 90 giorni senza penali né costi di disattivazione.</li>
{'<li>La SIM o eSIM segue il contratto: con il recesso viene disattivata; il numero mobile può essere trasferito a un altro operatore.</li>' if o['mobile'] else ''}
</ul>
<h2>Funzionalità per gli utenti finali con disabilità</h2>
<p>I clienti non udenti o non vedenti, o con un familiare convivente in queste condizioni, possono chiedere le agevolazioni previste dalle delibere AGCOM in materia scrivendo dall'area riservata o al servizio clienti.</p>
<h2>Altre informazioni pertinenti</h2><ul>
<li>Pagamento con addebito diretto SEPA (SDD), carta di credito o PayPal; fatture mensili anticipate nell'area riservata {SOCIETA['area']}.</li>
<li>Reclami e segnalazioni: area riservata, app MyBeactive o PEC {SOCIETA['pec_contratti']}; obiettivo di soluzione 15 giorni, risposta entro 45 giorni. Indennizzi secondo la Carta dei servizi e l'art. 9.2 delle Condizioni generali (es. ritardo attivazione 7,50 € al giorno, 10 € per FTTH; interruzione 6 € al giorno; malfunzionamento 3 € al giorno), con un massimale di sei mensilità di canone per evento. Se l'attivazione supera i termini e il cliente prosegue senza chiedere il rimborso, l'indennizzo per ritardata attivazione non è dovuto.</li>
<li>Controversie: tentativo obbligatorio di conciliazione gratuito sulla piattaforma ConciliaWeb di AGCOM (conciliaweb.agcom.it).</li>
<li>Tempi massimi di attivazione dall'attivazione amministrativa del contratto (allineamento SDD e incasso dell'attivazione): 20 giorni solari per FTTC, 75 giorni solari per FTTH, 90 giorni solari per FTTH nei comuni in area bianca. Trasloco: 25 giorni FTTH, 40 giorni FTTC. Riparazione dei guasti entro il quarto giorno solare dalla segnalazione.</li>
</ul>"""
    return pagina('Sintesi contrattuale ' + o['nome'], corpo)


# ---------- Scheda offerta (campi AGCOM) ----------

def scheda_html(o):
    c = COMUNI
    righe = [
        ('Operatore', SOCIETA['nome'] + ' (marchio Beactive)'),
        ('Stato dell\'offerta', 'Attiva'),
        ('Data di aggiornamento della scheda', AGGIORNAMENTO),
        ('Data di fine sottoscrivibilità', 'Non prevista'),
        ('Territorio di riferimento', 'Nazionale, dove la copertura lo consente'),
        ('Nome commerciale', o['nome']),
        ('Tipologia dell\'offerta', o['tipo']),
        ('Pagina web', SOCIETA['sito'] + o['pagina']),
        ('Mercato di riferimento', o['mercato']),
        ('Modalità di pagamento', 'Abbonamento (SDD, carta di credito, PayPal)'),
        ('Target clientela', 'Nuovi clienti, consumatori e partite IVA (+22% per le partite IVA)'),
        ('Tecnologia di rete', o['tecnologie']),
        ('Velocità di connessione FTTH', f"{mb(o['down'])} download / {mb(o['up'])} upload"),
    ]
    if not o['solo_ftth']:
        righe.append(('Velocità di connessione FTTC', 'fino a 100/20 Mbit/s (VDSL), fino a 200/20 Mbit/s (EVDSL); stima al civico in fase d\'ordine'))
    righe += [
        ('Prezzo attivazione', f"In promozione {eur(o['attivazione'])} (area bianca {eur(o['attivazione_ab'])}); listino {eur(o['attivazione'] + c['sconto_attivazione'])} (area bianca {eur(o['attivazione_ab'] + c['sconto_attivazione'])})"),
        ('Durata promozione', f"{c['mesi_promo']} mesi"),
        ('Canone mensile in promozione', eur(o['promo'])),
        ('Canone mensile a regime (dal 7° mese)', f"{eur(o['regime'])} · area bianca {eur(o['regime_ab'])}"),
        ('Contributo di incasso', f"{eur(c['contributo_incasso'])} al mese, esente IVA"),
        ('Deposito cauzionale', eur(c['deposito']) if o['deposito'] else 'Non previsto'),
        ('Durata minima del contratto', 'Nessuna: tempo indeterminato'),
        ('Costo di disattivazione (gestione recesso)', eur(c['gestione_recesso'])),
        ('Costo recesso entro 36 mesi', restituzione(o)),
        ('Apparato', o['modem'] or 'Non incluso'),
        ('Fonia: scatto alla risposta', eur(c['scatto']) if o['voce'] else 'Voce non inclusa'),
        ('Fisso verso fisso / fisso verso mobile', '0,00 €/min, illimitato' if o['voce'] else 'n.d.'),
        ('Mobile: dati, minuti, SMS', '200 GB/mese, minuti illimitati, 100 SMS nazionali' if o['mobile'] else 'n.d.'),
        ('Internet a volume / a tempo', 'Illimitato (0,00 €/GB, 0,00 €/min)'),
        ('Assistenza tecnica', o['assistenza']),
        ('App', o['app']),
        ('Servizio Flexy', 'Incluso: fino a 40 giorni l\'anno a 5 Mbit/s, canone giornaliero scalato' if o['flexy'] else 'Non previsto'),
        ('Opzioni a pagamento', (f"Opzione Gaming {eur(c['gaming'])}/mese (FTTH); " if o['gaming'] else '') + f"IP pubblico dinamico {eur(c['ip_dinamico'])}/mese; IP pubblico statico {eur(c['ip_statico'])}/mese"),
        ('Tempi massimi di attivazione', 'FTTC 20 giorni solari; FTTH 75 giorni solari; FTTH in area bianca 90 giorni solari, dall\'attivazione amministrativa del contratto (allineamento SDD e incasso dell\'attivazione)' if not o['solo_ftth'] else 'FTTH 75 giorni solari; FTTH in area bianca 90 giorni solari, dall\'attivazione amministrativa del contratto (allineamento SDD e incasso dell\'attivazione)'),
        ('Riparazione guasti', 'Entro il quarto giorno solare dalla segnalazione'),
        ('Indennizzi', 'Secondo la Carta dei servizi, con massimale di sei mensilità di canone per evento'),
        ('Sostituzione modem guasto', f"{eur(c['sostituzione_modem'])} di contributo spedizione" if o['modem'] else 'n.d.'),
    ]
    tab = ''.join(f'<tr><th>{E(k)}</th><td>{E(v)}</td></tr>' for k, v in righe)
    corpo = f"""<h1>Scheda offerta – {E(o['nome'])}</h1>
<p class="sub">Informazioni sull'offerta ai sensi della normativa AGCOM sulla trasparenza tariffaria · prezzi IVA inclusa · aggiornata al {AGGIORNAMENTO}</p>
<table>{tab}</table>
<p class="note">Le condizioni complete sono nelle Condizioni generali di contratto FiberEvolution e nella Sintesi contrattuale dell'offerta (www.beactive.it/informativa-consumatori/). L'esito della verifica di copertura è indicativo e viene confermato prima dell'attivazione.</p>"""
    return pagina('Scheda offerta ' + o['nome'], corpo)


PIEDE = ('<div style="width:100%;font-family:Arial,sans-serif;font-size:7px;color:#6a7a73;text-align:center;padding:0 14mm">'
         f"{SOCIETA['nome']} · sede in Milano, {SOCIETA['sede']} · {SOCIETA['capitale']} · {SOCIETA['rea']} · aggiornato al {AGGIORNAMENTO}"
         ' · pagina <span class="pageNumber"></span> di <span class="totalPages"></span></div>')


def piede(nome):
    """Piè di pagina con la data del documento: le Condizioni generali hanno la loro."""
    if nome == 'Fiberevolution_condizioni_di_contratto.pdf':
        return PIEDE.replace(AGGIORNAMENTO, AGGIORNAMENTO_CONDIZIONI)
    if nome.startswith('Fiberevolution_cdc_'):
        return PIEDE.replace(AGGIORNAMENTO, AGGIORNAMENTO_PORTALI)
    return PIEDE


def stampa(lavori):
    from playwright.sync_api import sync_playwright
    with sync_playwright() as p:
        b = p.chromium.launch()
        pg = b.new_page()
        for nome, doc in lavori:
            tmp = OUT / ('_tmp_' + nome + '.html')
            tmp.write_text(doc, encoding='utf-8')
            pg.goto(tmp.as_uri())
            pg.pdf(path=str(OUT / nome), format='A4', print_background=True,
                   display_header_footer=True, header_template='<span></span>', footer_template=piede(nome),
                   margin={'top': '14mm', 'bottom': '18mm', 'left': '14mm', 'right': '14mm'})
            tmp.unlink()
            print('scritto', OUT / nome)
        b.close()


# ---------- Pagina www.beactive.it/informativa-consumatori/ ----------

PAGINA = ROOT / 'sito' / 'www' / 'informativa-consumatori' / 'index.html'
GUSCIO = ROOT / 'sito' / 'www' / 'privacy' / 'index.html'   # header, menu e footer presi dalla pagina privacy
AN = 'https://www.activenetwork.it/adsl-fibra-voip-trasparenza-tariffaria/'
AN2 = 'https://activenetwork.it/'

# Documenti pubblicati sul vecchio server in /e-comm/contratti/: compaiono nella pagina solo quando i file
# sono stati copiati nella cartella sito/www/e-comm/contratti/ del repository (sul nuovo server oggi danno 404).
DOC_QUALITA = [
    ('Carta dei servizi 2026', '/normecontratti/Carta_dei_servizi_2026.pdf'),
    ('Obiettivi di qualità dell\'accesso a internet 2026', '/e-comm/contratti/obiettivi2026.pdf'),
    ('Obiettivi di qualità dell\'accesso a internet 2025', '/e-comm/contratti/obiettivi2025.pdf'),
    ('Resoconto della qualità, 1° semestre 2025', '/e-comm/contratti/QualitaActiveNetworkQ1_Q2_2025.pdf'),
    ('Resoconto della qualità, 2° semestre 2025', '/e-comm/contratti/QualitaActiveNetworkQ3_Q4_2025.pdf'),
    ('Resoconto delle rilevazioni annuali 2025', AN2 + 'adsl-fibra-voip-trasparenza-tariffaria/resoconto_rilevazioni_annuali_2025.pdf'),
    ('Relazione annuale sulla qualità 2025', AN2 + 'adsl-fibra-voip-trasparenza-tariffaria/Relazione_2025.pdf'),
    ('Condizioni generali di fornitura dei servizi Active Network', AN + 'condizioniFornitura.pdf'),
]
DOC_ARCHIVIO = [
    ('Condizioni generali FiberEvolution in vigore dal 30/12/2026 al 31/12/2026', '/normecontratti/Fiberevolution_condizioni_di_contratto_311226.pdf'),
    ('Condizioni generali FiberEvolution in vigore dal 12/12/2026 al 30/12/2026', '/normecontratti/Fiberevolution_condizioni_di_contratto_121226.pdf'),
    ('Carta dei servizi 2026 in vigore dal 12/12/2026 al 30/12/2026', '/normecontratti/Carta_dei_servizi_2026_121226.pdf'),
    ('Condizioni generali FiberEvolution in vigore dal 07/12/2026 al 12/12/2026', '/normecontratti/Fiberevolution_condizioni_di_contratto_071226.pdf'),
    ('Condizioni generali FiberEvolution in vigore dal 05/03/2020 al 20/12/2024', '/normecontratti/Fiberevolution_condizioni_di_contratto_201224.pdf'),
    ('Scheda FiberEvolution Base, dal 07/10/2025 al 12/12/2026', AN2 + 'profili/Allegato1_Fiberevolution_Base_07102025.pdf'),
    ('Scheda FiberEvolution Full, dal 07/10/2025 al 12/12/2026', AN2 + 'profili/Allegato1_Fiberevolution_Full_07102025.pdf'),
    ('Scheda FiberEvolution Base, dal 05/03/2020 al 07/10/2025', AN2 + 'profili/Allegato1_Fiberevolution_Base.pdf'),
    ('Scheda FiberEvolution Full, dal 05/03/2020 al 07/10/2025', AN2 + 'profili/Allegato1_Fiberevolution_Full.pdf'),
]
DOC_SOCIETARI = [
    ('Assemblea dei soci del 31/03/2026', '/e-comm/contratti/assemblea_310326.pdf'),
    ('Consiglio di amministrazione dell\'08/04/2026', '/e-comm/contratti/assemblea_080426.pdf'),
]


def disponibili(docs):
    """Tiene i link esterni e i file locali presenti; segnala quelli mancanti."""
    ok = []
    for t, u in docs:
        if u.startswith('/') and not (ROOT / 'sito' / 'www' / u.lstrip('/')).exists():
            print('  manca, non pubblicato nella pagina:', u)
            continue
        ok.append((t, u))
    return ok


def lista_doc(docs):
    return '<ul class="doc-list">' + ''.join(
        f'<li><a href="{E(u)}"{" rel=\"noopener\" target=\"_blank\"" if u.startswith("http") else ""}>{E(t)}</a> <span class="pdf">PDF</span></li>'
        for t, u in disponibili(docs)) + '</ul>'


def pagina_web():
    c, s = COMUNI, SOCIETA
    g = GUSCIO.read_text(encoding='utf-8')
    testa, resto = g.split('<main', 1)
    piede = resto[resto.index('</main>') + len('</main>'):]
    testa = re.sub(r'<title>.*?</title>', '<title>Informativa per i consumatori: contratti, offerte e trasparenza | Beactive</title>', testa)
    testa = re.sub(r'<meta name="description" content="[^"]*">', '<meta name="description" content="Condizioni generali, sintesi contrattuali e schede delle offerte Beactive (Base, Full, IperFiber, IperFiber Mobile), carta dei servizi, qualità, recesso, reclami e conciliazione.">', testa)
    testa = testa.replace('href="https://www.beactive.it/privacy/"', 'href="https://www.beactive.it/informativa-consumatori/"')

    righe = ''
    for o in OFFERTE:
        righe += (f'<tr><td><a href="{o["pagina"]}"><b>{E(o["nome"])}</b></a><br><span class="mini">{"1 Giga / 1 Giga" if o["down"] == 1000 else "2,5 Giga / 1 Giga"}'
                  f'{" · solo FTTH" if o["solo_ftth"] else " · FTTH e FTTC"}{" · SIM 200 Giga" if o["mobile"] else ""}</span></td>'
                  f'<td class="num">{eur(o["promo"])}</td><td class="num">{eur(o["regime"])}<br><span class="mini">area bianca {eur(o["regime_ab"])}</span></td>'
                  f'<td class="num">{eur(o["attivazione"])}<br><span class="mini">area bianca {eur(o["attivazione_ab"])}</span></td>'
                  f'<td>{"FRITZ!Box incluso · deposito " + eur(c["deposito"]) if o["modem"] else "Tuo modem · nessun deposito"}</td>'
                  f'<td><a href="/normecontratti/Sintesi_contrattuale_{o["id"]}.pdf">Sintesi contrattuale</a><br>'
                  f'<a href="/normecontratti/Scheda_offerta_{o["id"]}.pdf">Scheda offerta</a></td></tr>')

    corpo = f"""<main id="main">
<nav aria-label="Percorso" class="crumbs wrap"><ol><li><a href="/">Home</a></li><li aria-current="page">Informativa per i consumatori</li></ol></nav><section class="hero pg-hero"><div class="wrap"><div class="hero-text pg-text"><p class="eyebrow">Trasparenza</p><h1>Informativa per i consumatori</h1></div></div></section><div class="content"><div class="wrap narrow"><section class="blk pg-legal">
<style>.doc-list{{list-style:none;padding:0}}.doc-list li{{padding:8px 0;border-bottom:1px solid var(--line)}}.doc-list .pdf,.pg-legal .mini{{font-size:12.5px;color:var(--muted)}}.pg-legal .num{{white-space:nowrap}}.pg-legal .tab-scroll{{overflow-x:auto}}.pg-legal .box{{background:var(--mist);border:1px solid var(--line);border-radius:10px;padding:14px 18px;margin:16px 0}}</style>

<p>In questa pagina trovi tutti i documenti delle offerte Beactive: condizioni di contratto, sintesi contrattuali, schede delle offerte, carta dei servizi e qualità del servizio, oltre alle informazioni su recesso, reclami e conciliazione. Documenti aggiornati al {AGGIORNAMENTO}.</p>

<div class="box"><b>{s['nome']}</b> · marchio Beactive · {s['sede']} · P. IVA e C.F. {s['piva']} · {s['rea']} · {s['capitale']}<br>
Numero verde {s['tel']} · {s['email']} · PEC contratti {s['pec_contratti']} · PEC società activenetwork@pec.it</div>

<h2>Le offerte in vendita</h2>
<p>Tutte le offerte FiberEvolution sono a tempo indeterminato e senza vincolo di durata. Prezzi IVA inclusa; per chi sottoscrive con partita IVA i corrispettivi sono maggiorati del 22%.</p>
<div class="tab-scroll"><table>
<tr><th>Offerta</th><th>Primi {c['mesi_promo']} mesi</th><th>Dal 7° mese</th><th>Attivazione</th><th>Modem</th><th>Documenti</th></tr>
{righe}
</table></div>
<p class="mini">A tutte le offerte si aggiunge il contributo di incasso di {eur(c['contributo_incasso'])} al mese, esente IVA. Opzione Gaming (Full, IperFiber e IperFiber Mobile in FTTH): {eur(c['gaming'])} al mese. IP pubblico dinamico {eur(c['ip_dinamico'])} al mese, IP pubblico statico {eur(c['ip_statico'])} al mese.</p>

<h2>Condizioni di contratto</h2>
<ul class="doc-list"><li><a href="/normecontratti/Fiberevolution_condizioni_di_contratto.pdf">Condizioni generali di contratto FiberEvolution (Base, Full, IperFiber, IperFiber Mobile), aggiornate al {AGGIORNAMENTO_CONDIZIONI}</a> <span class="pdf">PDF</span></li></ul>

<h2>Recesso, ripensamento e cambi di condizioni</h2>
<ul>
<li><b>Ripensamento</b>: entro 14 giorni dalla conclusione del contratto puoi recedere senza indicarne il motivo e senza costi.</li>
<li><b>Recesso</b>: puoi recedere quando vuoi dall'area riservata o via PEC a {s['pec_contratti']}. Il costo di gestione del recesso è {eur(c['gestione_recesso'])}.</li>
<li><b>Entro {c['mesi_restituzione']} mesi</b> dall'attivazione restituisci i benefici ricevuti: lo sconto sui canoni dei primi {c['mesi_promo']} mesi rispetto al canone a regime, lo sconto di {eur(c['sconto_attivazione'])} sull'attivazione e il modem, se incluso. Oltre i {c['mesi_restituzione']} mesi restituisci solo il modem.</li>
<li><b>Modifiche delle condizioni</b>: sono comunicate con almeno 30 giorni di preavviso; se sono a tuo svantaggio puoi recedere entro 90 giorni senza penali né costi di disattivazione.</li>
</ul>

<h2>Qualità del servizio e carta dei servizi</h2>
{lista_doc(DOC_QUALITA)}
<p>Puoi misurare la velocità della tua linea con il software gratuito Ne.Me.Sys. dell'AGCOM su <a href="https://www.misurainternet.it/" rel="noopener" target="_blank">misurainternet.it</a>. Se la velocità misurata è inferiore a quanto dichiarato puoi presentare reclamo allegando la misura; se entro 30 giorni i valori non vengono ripristinati puoi recedere senza costi.</p>

<h2>Assistenza, reclami e indennizzi</h2>
<ul>
<li>Segnalazioni di guasto e reclami: dall'<a href="https://accedi.beactive.it/app">area riservata</a>, dall'app MyBeactive o via PEC a {s['pec_contratti']}. Presa in carico entro 4 ore con Base e Full, entro 1 ora con IperFiber e IperFiber Mobile.</li>
<li>Tempi massimi di attivazione dall'attivazione amministrativa del contratto (allineamento SDD e incasso dell'attivazione): 20 giorni solari per la fibra misto rame (FTTC), 75 giorni solari per la fibra FTTH, 90 giorni solari per la FTTH nei comuni in area bianca. Trasloco: 25 giorni in FTTH, 40 giorni in FTTC. Portabilità del numero: di norma 20 giorni lavorativi.</li>
<li>Ripariamo i guasti entro il quarto giorno solare dalla segnalazione.</li>
<li>Puntiamo a risolvere i reclami entro 15 giorni e rispondiamo comunque entro 45 giorni; se rispondiamo in ritardo ti riconosciamo {eur(2.5)} per ogni giorno, fino a {eur(300)}.</li>
<li>Per i disservizi a noi imputabili riconosciamo gli indennizzi della Carta dei servizi, ripresi nell'art. 9.2 delle Condizioni generali e accreditati nella prima fattura utile. Clienti privati, per giorno: ritardo nell'attivazione o nel trasloco 7,50 € (10 € in FTTH); sospensione senza preavviso 7,50 € (10 € in FTTH); interruzione completa 6 €; malfunzionamento 3 €; ritardo nella portabilità 5 €. Per le partite IVA gli importi sono di norma doppi. Per ciascun evento l'indennizzo complessivo non supera sei mensilità del canone dell'offerta.</li>
<li>Se l'attivazione supera i termini massimi ti avvisiamo nell'area riservata: entro 10 giorni puoi chiedere il rimborso di quanto versato (lo riceverai entro 72 ore); se scegli di proseguire con l'attivazione, l'indennizzo per il ritardo non è dovuto.</li>
</ul>

<h2>Conciliazione delle controversie</h2>
<p>Se un reclamo non si risolve puoi presentare gratuitamente un'istanza di conciliazione sulla piattaforma <a href="https://conciliaweb.agcom.it/" rel="noopener" target="_blank">ConciliaWeb</a> dell'AGCOM, anche tramite un'associazione dei consumatori. Il tentativo di conciliazione è obbligatorio prima di rivolgersi al giudice.</p>

<h2>Utenti con disabilità</h2>
<p>I clienti non udenti o non vedenti, o con un familiare convivente in queste condizioni, possono chiedere le agevolazioni previste dalle delibere AGCOM scrivendo dall'area riservata.</p>

<h2>Documenti delle offerte non più in vendita</h2>
<p>Per chi ha sottoscritto in passato restano valide le condizioni accettate al momento del contratto.</p>
{lista_doc(DOC_ARCHIVIO)}

<h2>Privacy, cookie e documenti societari</h2>
<ul class="doc-list"><li><a href="/privacy/">Informativa sul trattamento dei dati personali</a></li><li><a href="/cookies/">Policy cookie</a></li>{lista_doc(DOC_SOCIETARI)[len('<ul class="doc-list">'):-len('</ul>')]}</ul>
<p>Le offerte per le aziende (D+ Fiber, FiberEvolution Pro, VoIP e servizi a valore aggiunto) e i relativi documenti sono su <a href="https://activenetwork.it/informativa-consumatori.asp" rel="noopener" target="_blank">activenetwork.it</a>.</p>
</section></div></div>
</main>"""
    PAGINA.parent.mkdir(parents=True, exist_ok=True)
    PAGINA.write_text(testa + corpo + piede, encoding='utf-8')
    print('scritta', PAGINA)


def lavori_portali():
    return [(f"Fiberevolution_cdc_{p['id']}.pdf", portale_html(p)) for p in PORTALI]


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    lavori = [('Fiberevolution_condizioni_di_contratto.pdf', condizioni_html()), ('Carta_dei_servizi_2026.pdf', carta_html())]
    lavori += lavori_portali()
    for o in OFFERTE:
        lavori.append((f"Sintesi_contrattuale_{o['id']}.pdf", sintesi_html(o)))
        lavori.append((f"Scheda_offerta_{o['id']}.pdf", scheda_html(o)))
    stampa(lavori)
    shutil.copyfile(OUT / 'Fiberevolution_condizioni_di_contratto.pdf', OUT / 'Fiberevolution_condizioni di contratto.pdf')
    pagina_web()


if __name__ == '__main__':
    if sys.argv[1:] == ['pagina']:
        pagina_web()
    elif sys.argv[1:] == ['portali']:
        stampa(lavori_portali())
    else:
        main()
