# Nuovo sito Beactive

Prototipo del nuovo www.beactive.it. Sito statico generato con un piccolo script Node (nessuna dipendenza), pubblicabile con rsync/SSH (o FTP) su qualsiasi server.

- **Anteprima riservata**: www.beactive.vip, cartella `/var/www/BeactiveVIP` sulla VPS OVH. Protetta da password, `noindex` ovunque, niente sitemap, niente GTM.
- **Produzione**: www.beactive.it, a rifacimento completato.

Progetto separato dal repository `tariffe-it`: cartella, vhost, utente SSH e secret sono diversi.

## Novità dicembre 2026: sito completo in `sito/`

La build ora pubblica le **201 pagine rifatte** con la nuova grafica (178 di www.beactive.it e 23 del blog), che stanno in `sito/` come HTML statico: stessi URL di oggi, prezzi reali (Base, Full e la nuova IperFiber), 1 Giga simmetrico in evidenza, recensioni Trustpilot, blocco "comuni aree bianche" in home. Dettagli in `sito/LEGGIMI.md`.

- `npm run build:preview` / `npm run build` usano `build-static.mjs`: copiano `sito/` in `dist/`, mettono il blog sotto `/blog/`, mandano al sito attuale i link e le immagini che non fanno parte delle 201 pagine e, in anteprima, aggiungono `noindex` a ogni pagina.
- Il vecchio generatore resta disponibile con `npm run build:generatore` (e `build:generatore:preview`).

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
| `seo/mappa-redirect.csv` | elenco master dei 289 URL da preservare (export del foglio "Mappa redirect", Search Console 16 mesi + GA4). Articoli `/news/...` e pagine `/copertura-fibra-comuni/*.html` vengono generati automaticamente da qui |
| `seo/top200-pagine.csv` | export della scheda "Top 200 pagine" (clic, impressioni, keyword, sessioni GA4, priorità) |
| `src/data/pages.mjs` | pagine istituzionali e commerciali, con lo stesso URL del sito attuale |
| `src/data/offers.mjs` | offerte FiberEvolution (prezzi da verificare prima del go-live) |
| `src/data/legacy.mjs` | URL non di contenuto: da mantenere sul server (area clienti, ASP, PDF) o da redirigere in 301 |
| `src/data/comuni.txt` | (facoltativo) altri slug di comuni da generare, uno per riga |
| `src/assets/` | CSS, JS, logo ufficiale (`logo.svg` per fondi chiari, `logo-white.svg` per fondi scuri), favicon |
| `public/` | `.htaccess` e `web.config` per anteprima e produzione |
| `docs/GO-LIVE.md` | checklist del passaggio da www.beactive.vip a www.beactive.it (DNS, IIS, back office, shop, SEO) |
| `docs/DEPLOY-VPS-OVH.md` | istruzioni passo passo: DNS, VPS OVH, SSL, password, deploy da GitHub |
| `deploy/` | script di preparazione VPS e vhost nginx/Apache per beactive.vip |
| `docs/copertura-url.tsv` | rigenerato a ogni build: stato di ciascuno dei 289 URL nel nuovo sito |

## SEO: regole da non rompere

1. Il `path` di una pagina deve essere **identico** all'URL attuale: stesso slash finale, stesse maiuscole, stessa estensione `.html`.
2. La build fallisce se uno degli URL di `seo/mappa-redirect.csv` non è né una pagina né una voce di `legacy.mjs`.
3. Il canonical punta sempre a www.beactive.it, anche nell'anteprima.

## Cosa manca (prossimi passi)

- Migrare i testi reali: articoli del magazine, pagine comuni, pagine legali, configurazione router. Ora contengono un segnaposto e un titolo ricavato dall'URL.
- Palette completa del brand (il logo è già quello ufficiale e `--brand` usa il suo arancio #F15A29; gli altri colori sono ancora provvisori).
- Collegare il modulo "Verifica copertura" al servizio esistente.
- Contatti ufficiali (telefono, email) in `src/data/site.mjs`.
- Generare tutti i comuni della sitemap attuale (oggi solo quelli presenti nella Top 200), aggiungendoli a `src/data/comuni.txt`.
