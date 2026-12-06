# Back office news

Il back office (`/admin`) serve a scrivere, modificare, togliere dal sito ed eliminare le news di beactive.it e a caricarne le immagini. L'accesso è protetto da utente e password. Ogni salvataggio diventa una modifica nel repository GitHub, che pubblica il sito in automatico in 3-5 minuti.

## Come funziona

- **Le news sono file di testo** in `contenuti/news/<categoria>/<slug>.json`, uno per news, con titolo, sottotitolo, title, description, data, immagine e testo. Le 135 news del nuovo sito sono già state importate.
- **Le pagine si generano a ogni pubblicazione.** `npm run build` lancia prima `strumenti/news/genera.mjs`, che crea in `sito/www/news/`:
  - le pagine delle news;
  - gli elenchi per categoria;
  - la pagina `/news/`.
- **Le pagine non stanno nel repository.** Per questo `sito/www/news/` è escluso da Git.
- **Le pagine generate dalle news importate sono identiche a quelle di prima**, con gli stessi URL, title, H1 e H2. Ho verificato 144 pagine su 144.
- **Le news nuove** finiscono in cima all'elenco della loro categoria, nel riquadro "Altre news" e nella pagina `/news/`.
- **Le news in bozza** non vengono pubblicate.
- **Le schede verso news che non sono ancora nel nuovo sito** restano negli elenchi come prima. Sono 732 e stanno in `contenuti/news/_archivio.json`.
- **Le immagini caricate** vanno in `sito/www/img_news/` e sono servite su `/img_news/…`, lo stesso percorso delle immagini attuali.
- **La grafica delle pagine news** (header, footer, offerte) viene dai modelli in `strumenti/news/modelli/`. Quando cambia l'aspetto del sito si aggiornano con:
  `python3 strumenti/news/aggiorna-modelli.py <cartella news del pacchetto>`

## Il programma

`backoffice/BeactiveAdmin` è un'applicazione ASP.NET Core (.NET 10) che gira in IIS come applicazione `/admin` del sito BeactiveVIP. Non usa pacchetti esterni.

- **Utenti.** Ogni redattore ha il proprio utente e la propria password. Le password sono salvate solo come hash (PBKDF2), in `C:\BeactiveVIP-admin\config\utenti.json`.
- **Ruoli.**
  - Redattore: crea, modifica e pubblica le news.
  - Amministratore: in più gestisce gli utenti e vede il registro.
- **Protezioni.**
  - Dopo 5 password sbagliate l'utente resta bloccato per 15 minuti, e da uno stesso indirizzo si possono fare al massimo 10 tentativi al minuto.
  - Il cookie di sessione è riservato al back office.
  - I moduli sono protetti contro l'invio da altri siti.
  - Il testo delle news viene ripulito: niente script, iframe o eventi.
  - Il back office passa sempre su HTTPS e manda intestazioni di sicurezza.
- **Registro.** Accessi, salvataggi e modifiche agli utenti finiscono in `config\registro.log`, senza indirizzi IP.
- **Salvataggio.**
  - Ogni salvataggio è un commit sul ramo `main`, con il nome del redattore come autore. Questo avvia la pubblicazione del sito.
  - Il token GitHub sta solo in `config\admin.json` sul server, mai nel repository.
- **Limiti per non perdere posizioni su Google.**
  - Una news pubblicata non può cambiare indirizzo né categoria.
  - Il title, la description e il titolo negli elenchi si possono invece modificare.

## Installazione sul server (una volta)

Da fare in Desktop remoto, in PowerShell "Esegui come amministratore":

1. **Hosting Bundle.** Installa l'**ASP.NET Core Hosting Bundle .NET 10** da https://dotnet.microsoft.com/download/dotnet/10.0 (sezione ASP.NET Core Runtime > Windows > Hosting Bundle), poi esegui `iisreset`. Se sulla VPS gira già un sito .NET 10 (per esempio tariffe), di solito è già installato e lo script lo verifica.
2. **Token GitHub.** Crea un token *fine-grained* su https://github.com/settings/personal-access-tokens/new:
   - accesso solo al repository `beactive-vip`;
   - permessi Contents "Read and write" e Actions "Read-only".
3. **Prima esecuzione dello script.** Lancia `deploy\setup-admin.ps1`. Lo script:
   - crea le cartelle, l'application pool e l'applicazione `/admin`;
   - chiede il token, senza mostrarlo, e lo salva in `config\admin.json`;
   - crea `publish-admin.ps1` per la pubblicazione automatica.
4. **Pubblicazione del programma.** Su GitHub lancia il workflow **"Pubblica back office"**. Parte da solo a ogni modifica di `backoffice/`.
5. **Primo amministratore.** Crealo con `deploy\setup-admin.ps1 -CreaAmministratore paolo`. Lo script chiede nome e cognome e la password. Gli altri utenti si creano dal back office, nella pagina Utenti.
6. **Accesso.** Entra su **https://www.beactive.vip/admin/**. Sull'anteprima il browser chiede prima la password del sito (utente `anteprima`) e poi quella del back office.

**Da riga di comando** (cartella `C:\BeactiveVIP-admin\app`):
- creare un utente: `dotnet BeactiveAdmin.dll utente <nome> [--amministratore]`
- reimpostare una password: `dotnet BeactiveAdmin.dll password <nome>`

## Al passaggio su www.beactive.it

Sul server di produzione valgono gli stessi passi:
- cambia `UrlSito` in `config\admin.json`;
- lo script del sito di produzione deve creare l'applicazione `/admin`.

Il repository resta l'unico punto in cui stanno le news: back office e pubblicazione funzionano allo stesso modo.
