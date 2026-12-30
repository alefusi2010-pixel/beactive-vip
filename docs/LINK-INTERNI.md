# Link interni dalle news e dalle guide

Obiettivo: spingere su Google le pagine commerciali per le keyword che Search Console mostra con molte impressioni ma con una posizione da migliorare, usando come testo del link (ancora) proprio quelle keyword dentro news e guide.

## Come funziona

- **Regole:** `strumenti/news/modelli/link-interni.json`. Per ogni pagina da spingere (`url`) c'è l'elenco delle ancore, dalla più importante. Il campo `gsc` ricorda i dati di Search Console da cui è nata la regola (ultimi 90 giorni al 18/12/2026).
- **News:** il back office mette i link quando genera le pagine (`Servizi/LinkInterni.cs`, chiamato da `GeneratoreNews`). Il testo salvato nel database non cambia: togliendo una regola, il link sparisce alla rigenerazione successiva.
- **Guide del blog:** la pubblicazione del sito fa lo stesso (`strumenti/link-interni.mjs`, chiamato da `build-static.mjs`), solo nel testo dell'articolo, non nei commenti.
- **Limiti per non esagerare:**
  - al massimo 3 link automatici per pagina (`massimoPerPagina`);
  - una sola volta per destinazione;
  - la prima ricorrenza della prima ancora trovata;
  - mai dentro link, titoli, didascalie o codice;
  - mai verso la pagina stessa, né verso una pagina che il testo linka già (i link messi a mano dai redattori hanno sempre la precedenza).
- **Ordine delle regole = priorità:** con più keyword nello stesso testo vincono le pagine più in alto nel file.

## News da indicizzare

`strumenti/news/modelli/da-indicizzare.json` elenca le news in `noindex` (meno di 3 clic al mese nell'ultimo anno) che comunque compaiono su Google per keyword di fibra, Wi-Fi e connessione: almeno 300 impressioni e posizione media entro 20 negli ultimi 90 giorni.

All'avvio del back office (cioè dopo la pubblicazione) il `noindex` di quelle news viene tolto, con "Search Console" come autore della modifica, una volta per ogni valore di `versione` del file. La versione applicata è salvata nell'impostazione `indicizzateDaSearchConsole` e l'esito (quante tolte, già indicizzabili, non trovate) compare nel **Registro** del back office. Se un redattore rimette il `noindex` dal back office, resta; per riapplicare l'elenco basta cambiare `versione`.

Anche i file in `contenuti/news` di quelle news hanno `noindex: false`, così il pulsante "Importa dal repository" del back office (che allinea il noindex ai file) non lo rimette, e `strumenti/news/importa.py` le lascia sempre indicizzabili.

Le news rese indicizzabili entrano nella sitemap delle news e vengono segnalate a Bing con IndexNow come ogni news cambiata.

## Correzioni delle ancore scritte a mano

`strumenti/news/modelli/correzioni-ancore.json` corregge i link scritti a mano nei testi delle news: ancore fuori tema, generiche, spezzate, vuote, con un prezzo vecchio o verso pagine spostate. All'avvio il back office le applica al database una volta per ogni `versione` del file e scrive l'esito nel **Registro**. Se un redattore ha cambiato quel punto del testo, la modifica si salta. Anche i file in `contenuti/news` sono allineati.

Criteri: un link resta solo se la frase parla davvero della pagina di arrivo. Una sola volta per destinazione in ogni news.

| La frase parla di | Pagina |
|---|---|
| connessione internet, connessione domestica | `/offerte-internet-casa/` |
| fibra, connessione veloce, banda ultra larga | `/offerte-fibra/offerte-fibra-casa/` |
| rete domestica, Wi-Fi, mesh | `/wi-fi-casa/` |
| velocità o qualità della connessione | `/news/web/Qual-e-una-buona-velocita-per-la-fibra/` |
| un modello di router | la sua guida in `/configurazione-router/` |

## Aggiornare

Ogni 2-3 mesi, da Search Console (Rendimento, ultimi 3 mesi):

1. filtra le query senza "beactive";
2. cerca quelle con molte impressioni e posizione tra 5 e 30;
3. per ognuna guarda nella scheda Pagine quale pagina del sito dovrebbe salire;
4. aggiungi o aggiorna la regola, poi pubblica il back office (parte da solo con il merge su `main`) e il sito.
