# Shop di prova (www.beactive.it/shop)

Copia dello shop attuale (Shop_Plus) che gira in .NET 10 sulla VPS, sotto **www.beactive.it/shop**, e scrive gli ordini
sullo **stesso database (WooowEcomm su ACTDB009) con le stesse procedure SQL**. Non è linkato dal sito: serve solo per le prove,
gli ordini di prova si cancellano con `sql/pulizia-ordini-prova.sql`.

La VPS **non si collega al database**: ogni comando SQL dello shop va all'API di api.beactive.it
(`POST /api/ShopProva/Esegui`, file `api/ShopProvaController.cs` da aggiungere al progetto api.beactive), che lo esegue su ACTDB009.
L'API accetta solo i 33 comandi dello shop (testo identico a `inc_utility.cs`), con una chiave lunga e, se impostato, solo dall'IP della VPS.

## Com'è fatto

| Cartella | Cosa c'è |
| --- | --- |
| `BeactiveShop/Pagine/` | i file dello shop attuale (Shop_Plus, Shop_Plus_Ok, Site_Plus.Master, Error, inc_utility, ApiCopertura, CorrezioneIndirizzo e le 3 chiamate di Shop.aspx). Codice **invariato** salvo i punti segnati `SHOP PROVA` |
| `BeactiveShop/Compat/` | le parti di System.Web (Session, Request, Response, controlli asp:, ViewState) rifatte sopra ASP.NET Core, così il codice originale compila così com'è. `SqlClient.cs`: SqlConnection/SqlCommand con lo stesso uso di quelle vere, ma che chiamano l'API |
| `api/ShopProvaController.cs` | il metodo dell'API api.beactive.it (ASP.NET Web API, .NET Framework) che esegue i comandi dello shop di prova |
| `BeactiveShop/Generato/` | il markup `.aspx` / `.Master` convertito in C# da `strumenti/aspx2cs.mjs` (come fa ASP.NET quando compila le pagine) |
| `BeactiveShop/wwwroot/` | Scripts/ e Content/ dello shop attuale |
| `sql/` | controllo dei permessi dell'utente SQL dell'API (solo lettura) e pulizia degli ordini di prova |

Dopo una modifica a un `.aspx` o al `.Master`: `node shop/strumenti/aspx2cs.mjs` e commit dei file in `Generato/`
(la verifica su GitHub lo controlla).

Per portare qui una modifica fatta allo shop attuale: si copia il file nuovo in `Pagine/` e si rimettono i punti `SHOP PROVA`
(`git diff` sul file mostra dove sono).

## Sessioni (ordine in corso)

La sessione (ordine, copertura, prezzi) resta in memoria come in ASP.NET, scade dopo 3 ore senza attività, e dopo ogni
richiesta se ne salva una copia nella tabella `dbo.ShopSessioni` del database BeactiveVIP della VPS (`Compat/SessioniDatabase.cs`).
Se il programma riparte (pubblicazione, riavvio del pool) la sessione si ricarica dal database alla prima richiesta con lo
stesso cookie, quindi il cliente non vede più "La sessione è scaduta". Tabella e accesso dell'application pool li prepara
`deploy/setup-shop-prova.ps1`; senza database (o in locale) lo shop funziona come prima, solo in memoria.

## Indirizzi

Niente `Shop_Plus.aspx` nel browser: `/shop/` (offerte e ordine), `/shop/conferma` (ordine inviato), `/shop/errore`.
Il codice delle pagine usa ancora i nomi `.aspx`: `Compat/UrlPuliti.cs` li traduce nei redirect, nei form e nei link;
i vecchi indirizzi rimandano (301) a quelli nuovi. Le chiamate AJAX (`Shop_Plus.aspx/API_...`) restano come sono, non si vedono.
Esempio di ingresso dal sito: `/shop/?o=f_2`.

## Impostazioni prudenti (shop.json, sezione `ShopProva`)

| Chiave | Predefinito | Effetto |
| --- | --- | --- |
| `CodRiv` | `GOOGLEORG` | canale di **tutti** gli ordini di prova, qualunque CodRiv arrivi nell'indirizzo (deve esistere tra i rivenditori, altrimenti l'ordine va in errore) (canale Beactive, prezzi vip) |
| `EmailConferma` | `false` | niente email di conferma al cliente (spWeb_Ordini_InviaEmailConferma) |
| `FlussoRid` | `false` | niente flusso SDD/RID inviato al cliente dopo l'ordine (spRID_CreaFlussoEdInviaACliente) |
| `Statistiche` | `false` | niente righe in tblClienti_AccessiIP_Navigazione né in tblShop_CorrezioniIndirizzo (gli indirizzi scritti male si correggono lo stesso, senza traccia) |
| `EmailSysAdmin` | `false` | gli errori vanno nel log (`C:\BeactiveVIP-shop\config\log`), non a sysadmin@ |
| `Tracciamento` | `false` | niente Google Tag Manager/Analytics, OpenAI Ads, sostariffe: gli ordini di prova non diventano conversioni |
| `Utente` / `Password` | vuoti | accesso con password del browser; senza, lo shop risponde "non configurato" |
| `SenzaPassword` | `false` | `true` = shop aperto a tutti, senza chiedere utente e password (resta `noindex, nofollow` e in `Disallow: /shop/` nel robots.txt del sito). Vale subito, senza riavvio |
| `ApiUrl` / `ApiChiave` | `https://api.beactive.it` / vuota | API che esegue i comandi SQL; la chiave è la stessa di `ShopProva_Chiave` nel Web.config dell'API |
| `SessioniDatabase` | vuota | stringa di connessione per la copia delle sessioni; vuota = SQL Server Express della VPS (`.\SQLEXPRESS`, database `BeactiveVIP`), `no` = solo in memoria come prima |

Inoltre l'API non accetta i comandi dell'email di conferma, del flusso RID e delle statistiche, anche se si accendessero qui.
Il pulsante "Accedi" al contratto nella pagina finale apre `PDA.aspx` dello shop attuale (shop.beactive.it).

## Messa in linea (solo a mano)

1. Nel progetto api.beactive: copiare `api/ShopProvaController.cs` in `Controllers/`, aggiungere
   `<Compile Include="Controllers\ShopProvaController.cs" />` in `API_ActiveNetwork.csproj` e in `Web.config` (appSettings)
   `<add key="ShopProva_Chiave" value="(stringa casuale di almeno 32 caratteri)" />` e `<add key="ShopProva_IP" value="51.38.185.23" />`;
   pubblicare l'API. Su ACTDB009, facoltativo: `sql/controlla-permessi-api.sql` dice se all'utente SQL dell'API manca qualche permesso.
2. Sulla VPS, come amministratore: `deploy/setup-shop-prova.ps1` (pool `BeactiveVIP-shop`, applicazione IIS `/shop`).
3. Su GitHub: Actions > **Shop di prova** > Run workflow.
4. Sulla VPS: `setup-shop-prova.ps1 -Configura` (utente, password, indirizzo e chiave dell'API).
5. Apri https://www.beactive.it/shop/

## Prova in locale (senza API)

```
cd shop/BeactiveShop
SHOPPROVA_ShopProva__Utente=prova SHOPPROVA_ShopProva__Password=provaprova123 dotnet run
```
Pagina offerte e verifica indirizzo si vedono; copertura e ordine richiedono l'API (`SHOPPROVA_ShopProva__ApiUrl`, `SHOPPROVA_ShopProva__ApiChiave`).
