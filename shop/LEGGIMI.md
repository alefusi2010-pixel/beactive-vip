# Shop di prova (www.beactive.it/shop)

Copia dello shop attuale (Shop_Plus) che gira in .NET 10 sulla VPS, sotto **www.beactive.it/shop**, e scrive gli ordini
sullo **stesso database (WooowEcomm su ACTDB009) con le stesse procedure SQL**. Non è linkato dal sito: serve solo per le prove,
gli ordini di prova si cancellano con `sql/pulizia-ordini-prova.sql`.

## Com'è fatto

| Cartella | Cosa c'è |
| --- | --- |
| `BeactiveShop/Pagine/` | i file dello shop attuale (Shop_Plus, Shop_Plus_Ok, Site_Plus.Master, Error, inc_utility, ApiCopertura e le 3 chiamate di Shop.aspx). Codice **invariato** salvo i punti segnati `SHOP PROVA` |
| `BeactiveShop/Compat/` | le parti di System.Web (Session, Request, Response, controlli asp:, ViewState) rifatte sopra ASP.NET Core, così il codice originale compila così com'è |
| `BeactiveShop/Generato/` | il markup `.aspx` / `.Master` convertito in C# da `strumenti/aspx2cs.mjs` (come fa ASP.NET quando compila le pagine) |
| `BeactiveShop/wwwroot/` | Scripts/ e Content/ dello shop attuale |
| `sql/` | utente SQL `ShopProva` e pulizia degli ordini di prova |

Dopo una modifica a un `.aspx` o al `.Master`: `node shop/strumenti/aspx2cs.mjs` e commit dei file in `Generato/`
(la verifica su GitHub lo controlla).

Per portare qui una modifica fatta allo shop attuale: si copia il file nuovo in `Pagine/` e si rimettono i punti `SHOP PROVA`
(`git diff` sul file mostra dove sono).

## Impostazioni prudenti (shop.json, sezione `ShopProva`)

| Chiave | Predefinito | Effetto |
| --- | --- | --- |
| `CodRiv` | `PROVAVIP` | canale di **tutti** gli ordini di prova, qualunque CodRiv arrivi nell'indirizzo (canale Beactive, prezzi vip) |
| `EmailConferma` | `false` | niente email di conferma al cliente (spWeb_Ordini_InviaEmailConferma) |
| `FlussoRid` | `false` | niente flusso SDD/RID inviato al cliente dopo l'ordine (spRID_CreaFlussoEdInviaACliente) |
| `Statistiche` | `false` | niente righe in tblClienti_AccessiIP_Navigazione |
| `EmailSysAdmin` | `false` | gli errori vanno nel log (`C:\BeactiveVIP-shop\config\log`), non a sysadmin@ |
| `Tracciamento` | `false` | niente Google Tag Manager/Analytics, OpenAI Ads, sostariffe: gli ordini di prova non diventano conversioni |
| `Utente` / `Password` | vuoti | accesso con password del browser; senza, lo shop risponde "non configurato" |

Inoltre l'utente SQL `ShopProva` non ha i permessi per l'email di conferma e per il flusso RID.
Il pulsante "Accedi" al contratto nella pagina finale apre `PDA.aspx` dello shop attuale (shop.beactive.it).

## Messa in linea (solo a mano)

1. Su ACTDB009: `sql/utente-sql-shop-prova.sql` (con una password nuova) e porta 1433 aperta solo all'IP della VPS.
2. Sulla VPS, come amministratore: `deploy/setup-shop-prova.ps1` (pool `BeactiveVIP-shop`, applicazione IIS `/shop`).
3. Su GitHub: Actions > **Shop di prova** > Run workflow.
4. Sulla VPS: `setup-shop-prova.ps1 -Configura` (utente, password, stringa di connessione con `TrustServerCertificate=True`).
5. Apri https://www.beactive.it/shop/Shop_Plus.aspx

## Prova in locale (senza database)

```
cd shop/BeactiveShop
SHOPPROVA_ShopProva__Utente=prova SHOPPROVA_ShopProva__Password=provaprova123 dotnet run
```
Pagina offerte e verifica indirizzo si vedono; copertura e ordine richiedono il database.
