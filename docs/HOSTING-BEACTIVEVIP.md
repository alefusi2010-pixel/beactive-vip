# Collegare www.beactive.vip alla cartella BeactiveVIP su Hosting Solutions

Obiettivo: pubblicare l'**anteprima riservata** del nuovo sito su www.beactive.vip, in una cartella `BeactiveVIP` **completamente separata** dal progetto "tariffe" che sta sullo stesso hosting. L'anteprima deve essere protetta da password e non indicizzabile finché il rifacimento non è completo; il sito definitivo andrà poi online direttamente su www.beactive.it.

Il pannello di Hosting Solutions si chiama **ServerMate** (Area Clienti: https://pdc.hostingsolutions.it/MasterCP). I nomi esatti dei menu possono variare leggermente: se non trovi una voce, il supporto risponde allo 055 30312626.

---

## 1. Controlla il tipo di hosting (5 minuti)

Nel pannello apri il servizio di hosting e guarda se è **Linux (Apache)** o **Windows (IIS)**.

- **Linux**: il sito userà il file `.htaccess` (già pronto nel progetto).
- **Windows**: il sito userà il file `web.config` (già pronto nel progetto).

Il progetto li genera entrambi, quindi funziona in tutti e due i casi; cambia solo il modo di mettere la password (passo 5).

## 2. Crea la cartella BeactiveVIP

Con il File Manager del pannello (o con FileZilla) crea, nella radice dello spazio web, la cartella:

```
/BeactiveVIP/
```

Accanto, **fuori** dalla parte pubblica, crea anche una cartella per la password:

```
/private/        (se il pannello non permette di stare fuori dalla web root, usa /BeactiveVIP-private/ e proteggila: vedi passo 5)
```

Non spostare né rinominare niente della cartella di "tariffe".

## 3. Punta il dominio beactive.vip alla cartella

Dipende da come è fatto il piano:

**A. Piano multidominio** (Multi-Domain Hosting): nel pannello cerca la gestione domini / **Host Pointer** / "Multidomain". Aggiungi `beactive.vip` e `www.beactive.vip` e come cartella di destinazione indica `/BeactiveVIP`.

**B. Piano a dominio singolo** (quello di "tariffe"): serve il servizio aggiuntivo **Multidomain Property Host Pointer**. Si ordina da *Ordina servizi aggiuntivi* nel menu a sinistra del pannello; poi procedi come al punto A.

**DNS** del dominio beactive.vip:
- se il dominio è registrato su Hosting Solutions, i record vengono creati in automatico (verifica in *Gestione DNS*);
- se è registrato altrove, nel pannello del registrar imposta il record **A** di `beactive.vip` e il **CNAME** (o A) di `www` sull'indirizzo IP del tuo hosting, che trovi nei dati del servizio su ServerMate.

La propagazione DNS richiede da pochi minuti a qualche ora.

## 4. Attiva l'HTTPS gratuito (Let's Encrypt)

Quando il dominio risponde, attiva il certificato **Let's Encrypt** per `beactive.vip` **e** `www.beactive.vip` (guida ufficiale: https://www.hostingsolutions.it/en/guides/ssl-activation-letsencrypt). Il file `.htaccess` dell'anteprima forza già il passaggio da http a https.

## 5. Proteggi l'anteprima con password

**Linux (Apache)**
1. Genera il file con utente e password. Da un computer con Apache installato: `htpasswd -c BeactiveVIP.htpasswd anteprima`. In alternativa usa la funzione *Protezione cartelle / Directory protette* del pannello, se presente, che crea il file da sola.
2. Carica `BeactiveVIP.htpasswd` nella cartella `/private/`.
3. Nel file `public/htaccess.preview` del repository sostituisci `/PERCORSO/ASSOLUTO/private/BeactiveVIP.htpasswd` con il percorso completo reale (lo trovi nel pannello, di solito qualcosa come `/home/nomeutente/private/BeactiveVIP.htpasswd`). Fai commit: al deploy successivo la password è attiva.

**Windows (IIS)**
Usa la funzione del pannello per proteggere la cartella `/BeactiveVIP` con utente e password. Il `web.config` dell'anteprima aggiunge già l'header che blocca l'indicizzazione.

## 6. Crea un utente FTP dedicato (la separazione da "tariffe")

Nel pannello, sezione utenti FTP, crea un **nuovo** utente (es. `beactivevip`) con:
- cartella di accesso: **solo** `/BeactiveVIP`
- permessi di lettura e scrittura solo lì

Così il deploy del nuovo sito non può né vedere né toccare i file di "tariffe". Non riusare mai l'utente FTP di "tariffe". Se il pannello lo permette, scegli FTPS (FTP cifrato).

## 7. Collega GitHub per il deploy automatico

Il repository `beactive-vip` contiene già il workflow `.github/workflows/deploy-preview.yml`: a ogni modifica su `main` costruisce l'anteprima e la carica via FTP.

Su GitHub apri il repository → **Settings → Secrets and variables → Actions → New repository secret** e crea:

| Secret | Valore |
|---|---|
| `FTP_SERVER` | host FTP indicato dal pannello (es. `ftp.beactive.vip`) |
| `FTP_USERNAME` | l'utente creato al passo 6 |
| `FTP_PASSWORD` | la sua password |
| `FTP_SERVER_DIR` | `/` se l'utente è già chiuso dentro BeactiveVIP, altrimenti `/BeactiveVIP/` |
| `FTP_PROTOCOL` | `ftps` (oppure `ftp` se l'hosting non supporta FTPS) |

Poi vai su **Actions → Deploy anteprima beactive.vip → Run workflow**. Finché i secret non ci sono, il workflow fa solo la build e salta il caricamento, quindi non c'è rischio.

**Alternativa senza GitHub**: sul tuo computer `npm run build:preview` e carica il contenuto della cartella `dist/` dentro `/BeactiveVIP` con FileZilla (attiva la visualizzazione dei file nascosti per vedere `.htaccess`).

## 8. Verifica che sia tutto a posto

1. Apri https://www.beactive.vip: il browser deve chiedere utente e password.
2. Dopo il login vedi la barra gialla "Anteprima riservata".
3. Da terminale: `curl -I https://www.beactive.vip` deve rispondere **401**; con le credenziali (`curl -I -u anteprima:PASSWORD https://www.beactive.vip`) deve comparire `X-Robots-Tag: noindex, nofollow`.
4. Il sito di "tariffe" funziona come prima.
5. **Non** aggiungere beactive.vip a Search Console come sito da indicizzare e non inviare sitemap: l'anteprima non ne genera apposta.

Cosa protegge l'anteprima dall'indicizzazione (tre livelli): password, header `X-Robots-Tag: noindex, nofollow` su tutto il dominio, meta `robots noindex` in ogni pagina. Il `robots.txt` **non** blocca la scansione, perché altrimenti Google non vedrebbe il noindex. I canonical puntano già a www.beactive.it, quindi l'anteprima non può fare concorrenza al sito attuale. Google Analytics/GTM non viene caricato sull'anteprima, per non sporcare i dati.

---

## 9. Subito, sul sito attuale: tracciare le pagine dei comuni in Analytics

Oggi le pagine `/copertura-fibra-comuni/*.html` di www.beactive.it non hanno il container Google Tag Manager `GTM-MKSW3XG`, per questo in GA4 risultano a zero. Si può sistemare subito, senza aspettare il nuovo sito: nel template ASP che genera quelle pagine aggiungi questo codice.

Subito dopo `<head>`:

```html
<script>window.dataLayer=window.dataLayer||[];dataLayer.push({page_type:'copertura_comune'});</script>
<!-- Google Tag Manager -->
<script>(function(w,d,s,l,i){w[l]=w[l]||[];w[l].push({'gtm.start':new Date().getTime(),event:'gtm.js'});var f=d.getElementsByTagName(s)[0],j=d.createElement(s),dl=l!='dataLayer'?'&l='+l:'';j.async=true;j.src='https://www.googletagmanager.com/gtm.js?id='+i+dl;f.parentNode.insertBefore(j,f);})(window,document,'script','dataLayer','GTM-MKSW3XG');</script>
<!-- End Google Tag Manager -->
```

Subito dopo `<body>`:

```html
<noscript><iframe src="https://www.googletagmanager.com/ns.html?id=GTM-MKSW3XG" height="0" width="0" style="display:none;visibility:hidden"></iframe></noscript>
```

Nel nuovo sito questo è già incluso: tutte le pagine, comuni compresi, caricano GTM in produzione e inviano `page_type` (e per i comuni anche `comune`) nel dataLayer, così in GA4 puoi creare un report dedicato alle pagine comuni.

## 10. Più avanti: il passaggio a www.beactive.it

Quando il rifacimento è completo e approvato:
1. `npm run build` (versione produzione: indicizzabile, con sitemap e GTM).
2. Gli URL delle top 200 sono identici a quelli attuali, quindi non servono redirect per quelle pagine; i pochi vecchi `.asp` sono già rediretti in 301 (vedi `src/data/legacy.mjs` e `docs/top200-copertura.tsv`).
3. **Non cancellare** dal server di beactive.it l'area clienti e gli script ASP elencati come `keep` in `src/data/legacy.mjs` (login, SDD, PDF contrattuali).
4. Dopo il go-live, invia `https://www.beactive.it/sitemap.xml` in Search Console e controlla gli errori di copertura per 4-6 settimane.
