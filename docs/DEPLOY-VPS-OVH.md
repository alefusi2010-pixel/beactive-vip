# Collegare www.beactive.vip alla VPS OVH (cartella BeactiveVIP)

Obiettivo: pubblicare l'**anteprima riservata** del nuovo sito su www.beactive.vip, sulla stessa VPS OVH di "tariffe" ma **completamente separata**: cartella, vhost, utente di deploy, chiave SSH e repository diversi. L'anteprima è protetta da password e non indicizzabile finché il rifacimento non è completo. Il sito definitivo andrà poi online direttamente su www.beactive.it.

Tempo stimato: circa 30 minuti, più l'attesa della propagazione DNS.

Ti servono: accesso SSH come root (o con sudo) alla VPS, l'accesso al pannello dove è registrato il dominio beactive.vip, e il repository GitHub `beactive-vip`.

---

## 1. DNS: punta beactive.vip alla VPS

Il collegamento DNS **non è ancora stato fatto**: va creato nel pannello di chi gestisce il dominio.

1. Trova l'IP della VPS: Area Clienti OVH → **Bare Metal Cloud → Virtual Private Servers** → la tua VPS → riquadro *IP* (oppure da SSH: `curl -4 ifconfig.me`).
2. Se beactive.vip è registrato su OVH: **Web Cloud → Nomi di dominio → beactive.vip → Zona DNS**. Se è registrato altrove, apri la gestione DNS di quel registrar.
3. Crea o modifica questi record (cancella eventuali record A/AAAA vecchi sugli stessi nomi):

| Tipo | Nome (sottodominio) | Valore | TTL |
|---|---|---|---|
| A | *(vuoto, cioè beactive.vip)* | IP IPv4 della VPS | 3600 |
| A | www | IP IPv4 della VPS | 3600 |
| AAAA | *(vuoto)* e www | IPv6 della VPS (solo se la VPS ha IPv6 configurato) | 3600 |

4. Controlla la propagazione: `dig +short beactive.vip` e `dig +short www.beactive.vip` devono restituire l'IP della VPS (di solito da pochi minuti a qualche ora).

Non toccare i record DNS di beactive.it né quelli di "tariffe".

## VPS Windows/IIS (la VPS OVH attuale, 51.38.185.23)

La VPS di "tariffe" è un **Windows Server con IIS 10**, senza SSH: i passi 2-5 Linux qui sotto non valgono. Si fa così, da **Desktop remoto** sulla VPS, in **PowerShell come amministratore**.

1. **Setup (una volta).** Copia `deploy/setup-iis.ps1` sulla VPS e lancialo passando la chiave **pubblica** di deploy:
   ```powershell
   powershell -ExecutionPolicy Bypass -File setup-iis.ps1 -DeployPublicKey "ssh-ed25519 AAAA... deploy beactive-vip"
   ```
   Lo script si ferma senza cambiare nulla se beactive.vip è già usato da un altro sito IIS. Poi crea il sito IIS `BeactiveVIP` (cartella `C:\inetpub\BeactiveVIP`, application pool proprio), gli utenti Windows `beactivevip` (solo deploy via chiave SSH, non amministratore) e `anteprima` (ti chiede la password del sito), attiva Basic Auth togliendo l'accesso anonimo, e installa OpenSSH Server aprendo la porta 22. Il sito di "tariffe" non viene toccato.
2. **Firewall OVH.** Se nel pannello OVH c'è un firewall di rete attivo sull'IP, aggiungi una regola TCP 22 in ingresso (meglio se limitata agli IP di GitHub Actions).
3. **HTTPS gratuito con win-acme.** Scarica win-acme (wacs.exe, versione x64 trimmed) da https://www.win-acme.com, lancialo come amministratore, scegli *N: Create certificate (default settings)*, poi il sito **BeactiveVIP** e entrambi i nomi beactive.vip e www.beactive.vip. win-acme aggiunge il binding https con SNI solo a quel sito e crea il rinnovo automatico.
4. **GitHub.** Secret `VPS_HOST` = `51.38.185.23`, `VPS_USER` = `beactivevip`, `VPS_SSH_KEY` = chiave **privata** di deploy; in *Variables* (stessa pagina, scheda Variables) crea `VPS_TARGET` = `iis`. Poi *Actions → Deploy anteprima beactive.vip → Run workflow*.
5. **Verifica** come al punto 6: `curl -I https://www.beactive.vip` deve dare **401** e `X-Robots-Tag: noindex, nofollow` (header impostato dal `web.config` dell'anteprima).

## 2. Prepara la VPS (una volta sola)

Collegati in SSH alla VPS e copia lo script `deploy/setup-vps.sh` del repository, poi lancialo:

```bash
sudo bash setup-vps.sh
```

Lo script, senza toccare niente di "tariffe":
- rileva se usi **nginx** o **Apache**;
- crea l'utente `beactivevip`, senza sudo e con accesso solo tramite chiave SSH;
- crea la cartella `/var/www/BeactiveVIP`, scrivibile solo da quell'utente;
- ti chiede la password dell'anteprima e crea il file per l'utente `anteprima` (in `/etc/nginx/` o `/etc/apache2/`, fuori dalla cartella pubblica);
- installa `rsync` se manca.

## 3. Crea il sito (vhost) beactive.vip

Usa il file giusto per il tuo web server. Sono già nel repository, nella cartella `deploy/`.

**nginx**
```bash
sudo cp deploy/nginx-beactive.vip.conf /etc/nginx/sites-available/beactive.vip
sudo ln -s /etc/nginx/sites-available/beactive.vip /etc/nginx/sites-enabled/
sudo nginx -t && sudo systemctl reload nginx
```

**Apache**
```bash
sudo cp deploy/apache-beactive.vip.conf /etc/apache2/sites-available/beactive.vip.conf
sudo a2enmod headers rewrite
sudo a2ensite beactive.vip
sudo apachectl configtest && sudo systemctl reload apache2
```

Il vhost contiene già la password e l'header `X-Robots-Tag: noindex, nofollow` su tutto il dominio. Se `nginx -t` o `configtest` segnalano un errore, **non ricaricare**: il sito di "tariffe" resta come prima.

## 4. HTTPS gratuito (Let's Encrypt)

Quando il DNS punta alla VPS (passo 1):

```bash
sudo apt install -y certbot python3-certbot-nginx     # oppure python3-certbot-apache
sudo certbot --nginx -d beactive.vip -d www.beactive.vip   # oppure --apache
```

Certbot aggiunge il certificato solo al vhost di beactive.vip e imposta il rinnovo automatico. Quando lo chiede, scegli il redirect da http a https.

## 5. Collega GitHub per il deploy automatico

A ogni modifica su `main` il workflow `.github/workflows/deploy-preview.yml` costruisce l'anteprima, controlla che sia davvero non indicizzabile e la carica con rsync in `/var/www/BeactiveVIP`.

1. Crea una chiave dedicata solo a questo progetto (sul tuo computer):
   ```bash
   ssh-keygen -t ed25519 -C "deploy beactive-vip" -f beactivevip_deploy -N ""
   ```
2. Copia il contenuto di `beactivevip_deploy.pub` (chiave **pubblica**) sulla VPS, in `/home/beactivevip/.ssh/authorized_keys`.
3. Su GitHub: repository `beactive-vip` → **Settings → Secrets and variables → Actions → New repository secret**:

| Secret | Valore |
|---|---|
| `VPS_HOST` | IP della VPS (o il suo hostname OVH) |
| `VPS_USER` | `beactivevip` |
| `VPS_SSH_KEY` | contenuto di `beactivevip_deploy` (chiave **privata**) |
| `VPS_PORT` | solo se SSH non è sulla porta 22 |

4. **Actions → Deploy anteprima beactive.vip → Run workflow.** Finché i secret mancano, il workflow fa solo la build e salta il caricamento, quindi non c'è rischio.

Non usare la chiave o l'utente di "tariffe": se un giorno uno dei due progetti ha un problema, l'altro non viene toccato.

**Alternativa senza GitHub**: sul tuo computer `npm run build:preview`, poi
`rsync -rlz --delete dist/ beactivevip@IP_VPS:/var/www/BeactiveVIP/`.

## 6. Verifica

1. https://www.beactive.vip chiede utente (`anteprima`) e password.
2. Dopo il login compare la barra gialla "Anteprima riservata".
3. `curl -I https://www.beactive.vip` risponde **401** e mostra `X-Robots-Tag: noindex, nofollow`.
4. Il sito di "tariffe" funziona come prima.
5. **Non** aggiungere beactive.vip a Search Console e non inviare sitemap: l'anteprima non ne genera apposta.

L'anteprima è protetta su tre livelli: password, header `X-Robots-Tag: noindex, nofollow` su tutto il dominio, meta `robots noindex` in ogni pagina. Il `robots.txt` **non** blocca la scansione, altrimenti Google non vedrebbe il noindex. I canonical puntano già a www.beactive.it, quindi l'anteprima non fa concorrenza al sito attuale. Google Tag Manager non viene caricato sull'anteprima, per non sporcare i dati di Analytics. Le eventuali pagine shop resteranno anch'esse sotto questa protezione fino al go-live.

---

## 7. Subito, sul sito attuale: tracciare le pagine dei comuni in Analytics

Oggi le pagine `/copertura-fibra-comuni/*.html` di www.beactive.it non caricano il container `GTM-MKSW3XG`, per questo in GA4 risultano a zero. Si può sistemare subito, senza aspettare il nuovo sito: nel template ASP che genera quelle pagine aggiungi questo codice.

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

Nel nuovo sito questo è già incluso: in produzione tutte le pagine, comuni compresi, caricano GTM e inviano `page_type` (e per i comuni anche `comune`) nel dataLayer, così in GA4 puoi fare un report dedicato alle pagine comuni.

## 8. Più avanti: il passaggio a www.beactive.it

La checklist completa, passo per passo, è in [`docs/GO-LIVE.md`](GO-LIVE.md).

Quando il rifacimento è completo e approvato:
1. `npm run build` (versione produzione: indicizzabile, con sitemap e GTM).
2. I 289 URL della mappa (`seo/mappa-redirect.csv`) restano identici o hanno già il loro 301: vedi `src/data/legacy.mjs` e `docs/copertura-url.tsv`. Le destinazioni delle 3 vecchie news .asp sono state confermate il 30/11/2026.
3. L'area clienti e gli script ASP segnati `keep` in `src/data/legacy.mjs` (login, SDD, PDF contrattuali) devono continuare a funzionare: vanno lasciati sul server attuale o inoltrati lì.
4. Dopo il go-live invia `https://www.beactive.it/sitemap.xml` in Search Console e controlla gli errori di copertura per 4-6 settimane.
