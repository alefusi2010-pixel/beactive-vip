# Nuovo sito Beactive

Prototipo del nuovo www.beactive.it. Sito statico generato con un piccolo script Node (nessuna dipendenza), pubblicabile con rsync/SSH (o FTP) su qualsiasi server.

- **Anteprima riservata**: www.beactive.vip, cartella `/var/www/BeactiveVIP` sulla VPS OVH. Protetta da password, `noindex` ovunque, niente sitemap, niente GTM.
- **Produzione**: www.beactive.it, a rifacimento completato.

Progetto separato dal repository `tariffe-it`: cartella, vhost, utente SSH e secret sono diversi.

## Comandi

```bash
npm run build:preview   # anteprima per beactive.vip  -> dist/
npm run build           # produzione per beactive.it -> dist/
npm run serve           # vedi dist/ su http://localhost:8080
```

Richiede Node 18 o superiore.

## Come è fatto

| Percorso | Contenuto |
|---|---|
| `build.mjs` | generatore: template, SEO (canonical, meta, schema.org), sitemap, robots, controllo Top 200 |
| `src/data/top200.tsv` | le 200 pagine organiche principali da Search Console. Articoli `/news/...` e pagine `/copertura-fibra-comuni/*.html` vengono generati automaticamente da qui |
| `src/data/pages.mjs` | pagine istituzionali e commerciali, con lo stesso URL del sito attuale |
| `src/data/offers.mjs` | offerte FiberEvolution (prezzi da verificare prima del go-live) |
| `src/data/legacy.mjs` | URL non di contenuto: da mantenere sul server (area clienti, ASP, PDF) o da redirigere in 301 |
| `src/data/comuni.txt` | (facoltativo) altri slug di comuni da generare, uno per riga |
| `src/assets/` | CSS, JS, logo segnaposto |
| `public/` | `.htaccess` e `web.config` per anteprima e produzione |
| `docs/DEPLOY-VPS-OVH.md` | istruzioni passo passo: DNS, VPS OVH, SSL, password, deploy da GitHub |
| `deploy/` | script di preparazione VPS e vhost nginx/Apache per beactive.vip |
| `docs/top200-copertura.tsv` | rigenerato a ogni build: stato di ciascuna delle top 200 nel nuovo sito |

## SEO: regole da non rompere

1. Il `path` di una pagina deve essere **identico** all'URL attuale: stesso slash finale, stesse maiuscole, stessa estensione `.html`.
2. La build fallisce se una delle top 200 non è né una pagina né una voce di `legacy.mjs`.
3. Il canonical punta sempre a www.beactive.it, anche nell'anteprima.

## Cosa manca (prossimi passi)

- Migrare i testi reali: articoli del magazine, pagine comuni, pagine legali, configurazione router. Ora contengono un segnaposto e un titolo ricavato dall'URL.
- Colori e logo ufficiali (in `style.css` i colori sono token segnaposto).
- Collegare il modulo "Verifica copertura" al servizio esistente.
- Contatti ufficiali (telefono, email) in `src/data/site.mjs`.
- Generare tutti i comuni della sitemap attuale (oggi solo quelli presenti nella Top 200), aggiungendoli a `src/data/comuni.txt`.
