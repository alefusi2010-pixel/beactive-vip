# Percorso utenti sito → shop (back office)

Pagina **Percorso utenti** di www.beactive.vip/admin (solo amministratori). Tre schede, periodo scelto confrontato con il periodo precedente della stessa lunghezza; la linea arancione segna il passaggio al nuovo sito (`Percorso:DataPassaggio`, 2026-12-09).

| Scheda | Dati |
| --- | --- |
| Andamento | Visitatori, arrivi da motori/altri siti/diretti, pagine viste (log IIS della VPS, giorni UTC) + ingressi, copertura OK, ordini dello shop per giorno |
| Funnel shop | Passaggi dello shop (ingressi → offerta → copertura → dati → pagamento → ordine → firma), per dispositivo e CodRiv, ed errori |
| Pagine perse | Indirizzi che rispondono 404/410/5xx, con le richieste di Googlebot, e pagine d'ingresso dai motori |

## Dati del sito: log di IIS

Letti al momento da `C:\inetpub\logs\LogFiles\W3SVC*` (una cartella per sito IIS) e tenuti in memoria. `setup-admin.ps1 -Database` dà al pool del back office la lettura della cartella. I visitatori sono stimati da indirizzo + browser nel giorno, senza cookie; bot esclusi. A differenza di GA4 (che sul nuovo sito parte solo dopo il consenso) contano tutti.

Opzionale in `admin.json`: `"Percorso": { "SitiLog": [ { "Nome": "www.beactive.it", "Cartella": "C:\\inetpub\\logs\\LogFiles\\W3SVC3" } ] }` per dare un nome alle cartelle (altrimenti il nome del sito IIS, se leggibile, o W3SVCn).

## Dati dello shop: invio dallo shop

Il back office non raggiunge WooowEcomm: è lo shop a inviare, ogni 10 minuti, le righe di `tblClienti_AccessiIP_Navigazione` su

```
POST https://www.beactive.vip/admin/api/shop/statistiche
X-Chiave-Shop: <chiave>
{ "righe": [ { "id": 123, "dataOra": "2026-12-10T10:00:00", "codRiv": "GOOGLEMEGA", "dispositivo": "Mobile | Os: ...", "coperturaInserita": true, "coperturaEsito": "OK", "ordine": false, ... } ] }
```

Risposta `{ "ricevute": n, "ultimoId": id }`. Le righe esistenti vengono aggiornate (tabella `ShopNavigazione`). Non arrivano IP, user agent, indirizzo, cliente né codice ordine.

- Back office: la chiave sta nel secret GitHub `SHOP_STATISTICHE_CHIAVE` (valore = `InvioVip_Chiave` del Web.config dello shop); la pubblicazione la scrive in `percorso.json` accanto al programma. Sulla VPS, una volta, PowerShell come amministratore: `setup-admin.ps1 -Database` (tabella e lettura dei log). In alternativa al secret: `setup-admin.ps1 -ChiaveShop` (la salva in `admin.json`, che vince su percorso.json).
- Shop: classe `InvioStatisticheVip` (timer nell'applicazione), tabella `tblShop_InvioVip` su WooowEcomm, `appSettings` `InvioVip_Url`, `InvioVip_Chiave`, `InvioVip_DaData`. Il primo invio manda lo storico dalla data indicata.
