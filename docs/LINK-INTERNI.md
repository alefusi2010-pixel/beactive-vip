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

All'avvio del back office (cioè dopo la pubblicazione) il `noindex` di quelle news viene tolto una sola volta, con "Search Console" come autore della modifica. Le chiavi già trattate sono salvate nell'impostazione `indicizzateDaSearchConsole`. Se un redattore rimette il `noindex` dal back office, resta.

Le news rese indicizzabili entrano nella sitemap delle news e vengono segnalate a Bing con IndexNow come ogni news cambiata.

## Aggiornare

Ogni 2-3 mesi, da Search Console (Rendimento, ultimi 3 mesi):

1. filtra le query senza "beactive";
2. cerca quelle con molte impressioni e posizione tra 5 e 30;
3. per ognuna guarda nella scheda Pagine quale pagina del sito dovrebbe salire;
4. aggiungi o aggiorna la regola, poi pubblica il back office (parte da solo con il merge su `main`) e il sito.
