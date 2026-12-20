# Back office news

Il back office (`/admin`) serve a scrivere, modificare, togliere dal sito ed eliminare le news di beactive.it e a caricarne le immagini. L'accesso è protetto da utente e password. Ogni salvataggio va **subito** online: le pagine news si rigenerano sul server in un secondo, senza passare da GitHub.

## Come funziona

- **Le news stanno nel database `BeactiveVIP`** (SQL Server `.\SQLEXPRESS` sul server, script `database/beactive-vip.sql`):
  - `dbo.News`: una riga per news, con la scheda completa in JSON (titolo, sottotitolo, title, description, data, immagine, testo);
  - `dbo.NewsImpostazioni`: categorie, impostazioni della pagina `/news/` e archivio delle 732 schede di news non ancora rifatte;
  - `dbo.NewsImmagini`: le immagini caricate dal back office.
- **Prima installazione:** se la tabella è vuota, all'avvio il back office la popola una volta dai file `contenuti/news/` del repository. Da lì in poi la fonte è solo il database.
- **Le pagine si generano sul server** dal back office (`Servizi/GeneratoreNews.cs`, stessa logica del vecchio `strumenti/news/genera.mjs`):
  - in `C:\inetpub\BeactiveVIP\news\` per l'anteprima www.beactive.vip (noindex);
  - in `C:\BeactiveVIP-deploy\pacchetto\news-produzione\` per il pacchetto di www.beactive.it, che il workflow "Pacchetto nuovo sito" aggiunge allo zip.
- **Quando si rigenerano:** a ogni salvataggio o eliminazione, a ogni avvio del back office e quando la pubblicazione del sito cambia foglio di stile o script.
- **La pubblicazione del sito non tocca** le cartelle `news` e `img_news` (robocopy con `/XD news img_news`).
- **Le immagini caricate** sono servite su `/img_news/…`, lo stesso percorso delle immagini attuali.
- **Le news in bozza** non vengono pubblicate. Le news nuove finiscono in cima all'elenco della loro categoria, nel riquadro "Altre news" e nella pagina `/news/`.
- **Link interni automatici:** nel testo delle news il generatore aggiunge fino a 3 link verso le pagine commerciali da spingere, con le keyword di Search Console come ancora; alla prima esecuzione toglie il noindex alle news con keyword a potenziale. Vedi `docs/LINK-INTERNI.md`.
- **La grafica delle pagine news** (header, footer, offerte) viene dai modelli in `strumenti/news/modelli/`, pubblicati con il back office.
- **Avvio rapido:** l'application pool non si spegne dopo 20 minuti di inattività e si precarica dopo ogni riavvio; le news si leggono dal database in background all'avvio.

## Il programma

`backoffice/BeactiveAdmin` è un'applicazione ASP.NET Core (.NET 10) che gira in IIS come applicazione `/admin` del sito BeactiveVIP. Usa un solo pacchetto esterno, Microsoft.Data.SqlClient (senza accesso a NuGet si compila con `-p:UseStubs=true`, mai in produzione).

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
- **Salvataggio.** Nel database, con il nome del redattore; il back office accede con l'utente dell'application pool (solo lettura e scrittura dei dati). Il token GitHub in `config\admin.json` serve solo per la prima copia delle news nel database.
- **Limiti per non perdere posizioni su Google.**
  - Una news pubblicata non può cambiare indirizzo né categoria.
  - Il title, la description e il titolo negli elenchi si possono invece modificare.

## Installazione sul server (una volta)

Per il database e l'avvio rapido: `setup-admin.ps1 -Database` (crea il database, l'accesso dell'application pool, le tabelle e i permessi sulle cartelle news; toglie lo spegnimento per inattività).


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
