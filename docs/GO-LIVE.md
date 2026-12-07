# Go-live: il nuovo sito da www.beactive.vip a www.beactive.it

Il nuovo sito oggi gira sulla VPS OVH Windows/IIS (51.38.185.23), sito IIS `BeactiveVIP`, cartella `C:\inetpub\BeactiveVIP`,
con password (Basic Auth) e `noindex`. Il back office (news, assistente, `/admin/api/indirizzo/...`) è l'applicazione `/admin` dello stesso sito.

L'idea più semplice è **spostare il dominio, non il sito**: lo stesso sito IIS riceve anche i nomi www.beactive.it e beactive.it,
il workflow pubblica la versione di produzione, poi si cambia il DNS. Così `/admin`, l'assistente e la verifica copertura continuano a funzionare senza toccarli.

Legenda: **[server]** sulla VPS da Desktop remoto, **[GitHub]** nel repository, **[DNS]** nel pannello del dominio beactive.it, **[shop]** nel progetto ASP.NET dello shop.

---

## 1. Da decidere prima (domande aperte)

1. **Dove gira oggi www.beactive.it** (server, IP) e se lo stesso server ospita anche shop.beactive.it e le pagine `.asp` dell'area clienti.
2. **Chi gestisce il DNS di beactive.it** (OVH, Aruba, altro) e chi può cambiare i record.
3. **PDF `/normecontratti/`**: la PDA dello shop linka `https://www.beactive.it/normecontratti/<NormeContrattoLink>`. Serve l'elenco completo dei file
   (es. `SELECT DISTINCT NormeContrattoLink FROM ...`): vanno messi nel repository in `sito/www/normecontratti/`, altrimenti dopo il cambio DNS danno 404.
   Stessa cosa per `/rassegnastampa/2014-2015/www.aranzulla.it-aprile2015.pdf`.
4. **Pagine ASP rimaste sul vecchio sito** (`/rid_login.asp`, `/sdd_dati.asp`, `/vox_areariservata.asp`, `/sso_iscriviti_new.asp`, `/sso_iscriviti_new_do.asp`):
   si usano ancora? Se sì, vanno spostate su un altro nome (es. il dominio dello shop) e qui si aggiunge un 301; se no, un 301 verso `https://accedi.beactive.it/app`.
5. **Blog**: il nuovo sito contiene 23 articoli sotto `/blog/`, ma blog.beactive.it resta online e il sito lo linka ancora. Lasciarlo com'è (contenuti doppi) oppure mandare in 301 gli articoli migrati verso `/blog/`?
6. **Certificato**: esiste già un certificato per www.beactive.it (anche wildcard `*.beactive.it`) da importare sulla VPS, o lo facciamo nuovo con win-acme?
7. **Cookie e Analytics**: il vecchio sito caricava GTM `GTM-MKSW3XG` più GA4 `G-TFFFV7HC9J` direttamente; il nuovo carica solo GTM. Verificare in Tag Manager che il tag GA4 e l'eventuale banner cookie siano nel container.

## 2. Preparazione (qualche giorno prima)

- [ ] **[GitHub]** Unire la PR del go-live. Il workflow "Scarica risorse" copia da www.beactive.it le 89 immagini/video ancora presi dal vecchio server (`strumenti/risorse/da-scaricare.txt`).
      Controllo: `npm run build` non deve più stampare righe "Attenzione: ... file sono ancora presi da www.beactive.it".
- [ ] **[GitHub]** Aggiungere i PDF di `/normecontratti/` e della rassegna stampa in `sito/www/` (punto 1.3).
- [ ] **[GitHub]** Completare `src/data/legacy.mjs` con i 301 delle pagine ASP (punto 1.4). La build li scrive da sola in `web.config` e `.htaccess`.
- [ ] **[DNS]** 24-48 ore prima abbassare il TTL dei record `beactive.it` e `www.beactive.it` a 300 secondi (cambio e eventuale ritorno indietro più veloci).
      Annotare i valori attuali dei record: servono per tornare indietro.
- [ ] **[DNS]** Controllare che `shop`, `accedi`, `copertura`, `blog` e la posta (MX, SPF, DKIM) abbiano record propri e **non** dipendano da `www` (niente CNAME verso www): non vanno toccati.
- [ ] **[server]** Backup del vecchio sito e di `C:\inetpub\BeactiveVIP`.
- [ ] **[server]** Certificato pronto per `beactive.it` e `www.beactive.it`: importato (punto 1.6) oppure con win-acme in validazione **DNS** (record TXT), così il certificato c'è già prima del cambio DNS e non ci sono minuti con l'errore HTTPS.

## 3. Giorno del go-live (in quest'ordine)

1. **[server]** IIS → sito `BeactiveVIP` → *Binding*: aggiungere http e https (SNI, certificato del passo precedente) per `www.beactive.it` e `beactive.it`. Lasciare anche i binding di beactive.vip: dopo il go-live quei link finiscono con un 301 su www.beactive.it.
2. **[server]** Sito `BeactiveVIP` → *Autenticazione*: **abilitare Anonima**, disabilitare Base (togliere la password dell'anteprima). Il back office `/admin` ha il suo login e resta protetto.
3. **[server]** Back office, file `C:\BeactiveVIP-admin\config\admin.json`, aggiungere/cambiare:
   ```json
   { "Admin": {
       "UrlSito": "https://www.beactive.it",
       "UsciteNews": [ { "Cartella": "C:\\inetpub\\BeactiveVIP", "Anteprima": false } ] } }
   ```
   **Importante**: senza `UsciteNews` le news scritte nel sito restano in versione anteprima, cioè con `noindex`. Poi riciclare l'application pool del back office: al riavvio rigenera tutte le news.
4. **[GitHub]** *Settings → Secrets and variables → Actions → Variables*: creare `SITO_PRODUZIONE` = `true`. Poi *Actions → Deploy anteprima beactive.vip → Run workflow*.
   Il workflow pubblica la versione di produzione (indicizzabile, `sitemap.xml`, GTM, redirect 301, HTTPS e www obbligatori) e controlla che non sia rimasto nessun `noindex`.
5. **[DNS]** Record `A` di `beactive.it` (vuoto/@) e `www` → `51.38.185.23` (e `AAAA` solo se la VPS ha IPv6; altrimenti cancellare eventuali AAAA vecchi).
6. **[shop]** In `Site_Plus.Master.cs` mettere `NuovoSitoSuBeactiveIt = true` e pubblicare lo shop (grafica vip per chi arriva da www.beactive.it, link del tema verso www.beactive.it).

## 4. Verifiche subito dopo

- [ ] `https://www.beactive.it/` mostra il nuovo sito senza password; `http://beactive.it/` e `https://www.beactive.vip/` fanno 301 su `https://www.beactive.it/`.
- [ ] `https://www.beactive.it/robots.txt` e `/sitemap.xml` sono quelli nuovi; nessuna pagina ha `noindex` (anche una news: `/news/`).
- [ ] Verifica copertura: comune → via → civico → esito, poi "Scegli" porta allo shop con l'indirizzo.
- [ ] Assistente "Hai domande?" risponde.
- [ ] Shop da un pulsante "Scegli": grafica vip, un ordine di prova fino al riepilogo, PDA con il link `https://www.beactive.it/normecontratti/...` funzionante.
- [ ] Redirect: `/Shop_Plus.aspx?…` → shop.beactive.it (con la query), `/accesso-areariservata/` → accedi.beactive.it, `/company` → `/company/`, le vecchie news `.asp`.
- [ ] Immagini: nessun 404 nella console del browser su home, offerte, configurazione router.
- [ ] Tag Manager in modalità Anteprima: GTM e GA4 partono; in GA4 *Tempo reale* arrivano visite.

## 5. SEO, nelle settimane dopo

- Search Console (proprietà beactive.it): inviare `https://www.beactive.it/sitemap.xml`, controllare *Pagine* e *Ricerca* ogni settimana per 4-6 settimane; Controllo URL sulle pagine più importanti (home, offerte, verifica copertura, comuni).
- Non aggiungere mai beactive.vip a Search Console.
- I 289 URL della mappa (`seo/mappa-redirect.csv`, stato in `docs/copertura-url.tsv`) hanno stesso indirizzo o 301: controllare i 404 in Search Console e aggiungere i mancanti a `src/data/legacy.mjs`.
- Bing Webmaster Tools: stessa sitemap.

## 6. Se qualcosa va storto (ritorno indietro)

Rimettere nel DNS i valori annotati al passo 2 (con TTL 300 torna in pochi minuti). Il nuovo sito resta pronto su beactive.vip;
per riaverlo come anteprima: variabile `SITO_PRODUZIONE` = `false`, rilanciare il workflow e riattivare l'autenticazione Base. Nello shop rimettere `NuovoSitoSuBeactiveIt = false`.
