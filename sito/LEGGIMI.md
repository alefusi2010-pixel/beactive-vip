# Beactive – nuovo sito (pacchetto statico)

Versione del 6 dicembre 2026.
Pacchetto generato in automatico dal repository alefusi2010-pixel/beactive-vip a ogni pubblicazione su `main`
(workflow "Pacchetto nuovo sito", script `strumenti/pacchetto/crea.mjs`) e salvato sul server in
`C:\BeactiveVIP-deploy\pacchetto\`. È lo stesso contenuto dell'anteprima www.beactive.vip, con i link di produzione.

## Contenuto

- `www/` – 178 pagine di www.beactive.it, una cartella per URL (`/percorso/` → `percorso/index.html`). Stessi indirizzi di oggi, canonical su se stesse.
- `blog/` – 23 articoli di blog.beactive.it (`/index.php/AAAA/MM/GG/slug/` → stessa cartella con `index.html`).
- `www/assets/site.css`, `blog/assets/site.css` – foglio di stile unico della nuova grafica.
- `www/img/nuove/` – 57 illustrazioni SVG che sostituiscono le immagini mancanti (404 sul sito attuale o ospitate su siti esterni).
- `www/internet-casa/loghi/`, `www/offerte-fibra-img/loghi/`, `www/img/loghi/` – logo e favicon.
- `www/news/` – le news (rifatte e archivio), generate dalle schede gestite con il back office.
- `www/copertura-fibra-comuni/` – le pagine dei comuni in area bianca.
- `backoffice/` – sorgenti del back office (news e assistente virtuale), applicazione ASP.NET Core da pubblicare su `/admin`.
- `deploy/setup-admin.ps1` – installazione del back office su IIS e salvataggio della chiave dell'assistente (`-ChiaveAssistente`).
- `elenco-pagine.csv` – URL, file e titolo di ogni pagina (esclusi i singoli comuni).

Il pacchetto non contiene chiavi, token o password: stanno solo sul server, in `config\admin.json` del back office.

Le altre immagini puntano ai percorsi già presenti sul server attuale (`/internet-casa/img/...`, `/wp-content/uploads/...`): non vanno spostate.

## Modifiche rispetto al sito attuale

- **Prezzi reali ovunque**: Base 13,90 € per 6 mesi poi 24,90 €; Full 15,90 € per 6 mesi poi 25,90 € con FRITZ!Box Wi-Fi 7; attivazione 29 € (19,90 € nei comuni in area bianca). Contratto a tempo indeterminato; recesso entro 36 mesi = restituzione degli sconti della promo (canone e 80 € di attivazione). Tolta l'offerta Plus. Corrette anche meta description e dati strutturati con prezzi vecchi.
- **1 Giga simmetrico in evidenza**: 1 Giga in download e 1 Giga in upload mostrati nell'apertura della home, in ogni card offerta (Base e Full) e nel box offerta degli articoli, con una fascia che spiega cosa vuol dire simmetrico.
- **Nuova offerta IperFiber** (terza card in tutte le 42 pagine con il blocco offerte): connettività Premium 2500/1000 Mb/s con QoS prioritario; assistenza con presa in carico entro 1 ora, anche proattiva; servizio Flexy (fino a 40 giorni l'anno a 5 Mb/s senza pagare il canone); app dedicata con funzioni AI; chiamate illimitate e FRITZ!Box Wi-Fi 7. 17,90 € al mese per 6 mesi, poi 27,90 €; attivazione 39 € (29,90 € in area bianca). Il pulsante punta a `Shop_Plus.aspx?step=2&o=f_4`: **il codice prodotto f_4 (IperFiber) è nello shop, spento finché non sono pronte le procedure SQL; f_3 nello shop resta FiberEvolution Plus**.
- **Nuova offerta IperFiber Mobile** (quarta card in tutte le 43 pagine con il blocco offerte e sezione dedicata nella pagina IperFiber): tutto IperFiber più SIM o eSIM con 200 Giga al mese, minuti illimitati e 100 SMS. 19,90 € al mese per 6 mesi, poi 29,90 €; attivazione 49 € (39,90 € in area bianca). Il pulsante punta a `Shop_Plus.aspx?step=2&o=f_5`: **il codice prodotto f_5 (IperFiber Mobile) è nello shop, spento finché non sono pronte le procedure SQL**.
- **Comuni aree bianche**: fascia dedicata in home subito sotto l'apertura, con ricerca del comune che porta a `/copertura-fibra-comuni/<comune>.html`, e voce "Comuni aree bianche" nel menu di tutte le pagine. Le 5.915 pagine comune e l'indice `/copertura-fibra-comuni/` sono ora nel pacchetto (cartella `www/copertura-fibra-comuni/`): stessi URL, title, description, H1/H2, testi, disegni, mappe e FAQ di oggi, con la palette verde del nuovo sito, il menu nuovo e in fondo le 4 offerte con l'attivazione da area bianca (Base e Full 19,90 €, IperFiber 29,90 €, IperFiber Mobile 39,90 €). Corretti anche i link alla mappa `copertura-fibra-aree-bianche.html`, che sul sito attuale dà errore 404: ora portano all'indice dei comuni. Per riallinearle con il sito attuale: ramo `importa-comuni` del repository (strumenti/comuni/).
- **Recensioni Trustpilot** in home (testo statico: per tenerle aggiornate sostituire il blocco con il widget TrustBox ufficiale).
- **FAQ a fisarmonica** con `<details>`, senza JavaScript.
- Lo **shop** resta quello attuale.

## Da sapere prima della pubblicazione

- Le pagine `.asp` rifatte in HTML (es. `default.asp`) vanno servite al loro indirizzo attuale senza essere eseguite come script: da verificare con chi gestisce il server.
- I commenti sotto gli articoli sono quelli originali e possono citare prezzi vecchi: sono opinioni dei clienti, non sono stati modificati.
- La pagina `/offerta-internet-casa-plus/` è diventata la **pagina di IperFiber** (stesso URL, per non perdere il posizionamento): titolo, descrizione, caratteristiche, costi, confronto con Base e Full e FAQ.


## Verifica copertura (pagina /verifica-copertura/verifica-copertura-fibra/)

Il modulo comune → via → civico ha l'autocomplete su tutti e tre i campi, su computer e su telefono. Il codice è in `assets/copertura.js` e la build lo aggiunge da sola a ogni pagina che contiene il modulo (`strumenti/inserti.mjs`).

**Autocomplete**: il browser chiama solo il portale, che gira la richiesta lato server a copertura.beactive.it (niente CORS da configurare):

| Cosa | Il browser chiama (portale) | Il portale chiama (copertura.beactive.it) |
|---|---|---|
| Comuni | `/api/indirizzo/comuni?q=…` | `api/Comune?type=json&comune=…` |
| Vie | `/api/indirizzo/vie?comune=…&q=…` | `api/Indirizzo?type=json&comune=…&indirizzo=…` |
| Civici | `/api/indirizzo/civici?comune=…&via=…&q=…` | `api/Civico?type=json&comune=…&indirizzo=…&civico=…` |

Le rotte sono nel back office (`backoffice/BeactiveAdmin`, file `Servizi/Indirizzi.cs`), pubblicato anche come applicazione IIS `/api` con un suo application pool (`BeactiveVIP-api`), che risponde solo a `/api/indirizzo/...`. Rispondono con un elenco di nomi (JSON), tengono le risposte in memoria per 6 ore e limitano le richieste per indirizzo IP. Le stesse rotte rispondono anche sotto `/admin/api/indirizzo/...` (applicazione del back office, aggiornata dal workflow "Pubblica back office"): se `/api/indirizzo/` dà 404 perché l'applicazione `/api` non è ancora stata creata, il modulo passa da solo a quelle, quindi non serve nessun passaggio a mano. Per avere anche l'indirizzo `/api/indirizzo/...` basta lanciare una volta `deploy/setup-admin.ps1` come amministratore (l'utente di deploy del workflow non è amministratore e non può creare applicazioni IIS). L'indirizzo delle rotte si cambia con l'attributo `data-indirizzi` del modulo.

**Esito della verifica** (pulsante "Verifica copertura"): anche questo passa dal portale, `/api/indirizzo/copertura?comune=…&via=…&civico=…` (o `/admin/api/indirizzo/copertura`), che chiama lato server solo `api/Copertura` e restituisce la risposta così com'è (`{ copertura }`). La "fibra vera" (`api/CoperturaFibraVera`) per Beactive non si usa. Niente CORS da configurare su copertura.beactive.it. Solo se il portale non risponde il modulo prova a chiamare il servizio direttamente (attributo `data-api`).

**Passaggio allo shop**: dopo una verifica con fibra (FTTH o FTTC) l'indirizzo resta salvato nel browser per 24 ore (`localStorage` `be-indirizzo`). I pulsanti "Scegli" dell'esito e tutti i link `Shop_Plus.aspx` del sito portano allo shop con `step=3&comune=…&indirizzo=…&civico=…` (più `o=f_N` se l'offerta è scelta, e `ab`, `tec` indicativi), così lo shop non rifà chiedere l'indirizzo: con l'offerta parte da quella, senza mostra i box offerte. Lo shop rifà comunque la verifica lato server.

Regole di lettura (le stesse della vecchia pagina ASP di verifica, in `copertura.js` e in `backoffice/BeactiveAdmin/Servizi/EsitoCopertura.cs` per l'assistente): FTTH se `copertura_bts_nga_vula_ftth` contiene "ATTIV" (FiberCop), se `FastwebGPON` o `FastwebGPONseamless` è "ATTIVO", oppure Open Fiber con `OpenFiber`=SI e edificio attivabile (in area bianca `STATO_BUILDING` o `STATO_SCALA_PALAZZINA` 102 o 602; fuori area bianca `STATO_SCALA_PALAZZINA` 110, 104, 102, 602, 105 o 106). FTTH Open Fiber → tutte le offerte, IperFiber compresa; FTTH su altre reti → Base e Full; solo FTTC → Base e Full con velocità stimata; solo ADSL → offerte ADSL; campo AreaBianca valorizzato → prezzi di attivazione per area bianca.

## Assistente virtuale

Icona "Hai domande?" in basso a destra su tutte le pagine di www (script `www/assets/assistente.js`).
Le risposte arrivano dal back office (`/admin/api/assistente`, modello Claude Haiku) e si basano solo sulla scheda
`backoffice/BeactiveAdmin/Assistente/conoscenza.md`: aggiornarla quando cambiano offerte, prezzi o servizi.
Senza chiave API l'assistente risponde che non è attivo e rimanda a offerte e supporto.

## Opzione Gaming

Riquadro subito sotto le offerte in tutte le pagine che le mostrano: FRITZ!Box 4690 con firmware che riconosce
il traffico gaming, +1,50 € al mese IVA inclusa. Testo unico in `contenuti/parziali/opzione-gaming.html` del repository.

