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
POST https://www.beactive.it/admin/api/shop/statistiche   (www.beactive.vip passa da Cloudflare e dallo shop dà 404)
X-Chiave-Shop: <chiave>
{ "righe": [ { "id": 123, "dataOra": "2026-12-10T10:00:00", "codRiv": "GOOGLEMEGA", "dispositivo": "Mobile | Os: ...", "coperturaInserita": true, "coperturaEsito": "OK", "ordine": false, ... } ] }
```

Risposta `{ "ricevute": n, "ultimoId": id }`. Le righe esistenti vengono aggiornate (tabella `ShopNavigazione`). Non arrivano IP, user agent, cliente né codice ordine. L'indirizzo (via e civico) arriva solo per le verifiche di copertura senza esito positivo (non coperto o anomalia) e si vede nella scheda **Copertura senza esito**; se la verifica poi va a buon fine, il back office lo cancella. Le colonne `Indirizzo`/`Civico` si aggiungono con `setup-admin.ps1 -Database`.

- Back office: la chiave sta nel secret GitHub `SHOP_STATISTICHE_CHIAVE` (valore = `InvioVip_Chiave` del Web.config dello shop); la pubblicazione la scrive in `percorso.json` accanto al programma. Sulla VPS, una volta, PowerShell come amministratore: `setup-admin.ps1 -Database` (tabella e lettura dei log). In alternativa al secret: `setup-admin.ps1 -ChiaveShop` (la salva in `admin.json`, che vince su percorso.json).
- Shop: classe `InvioStatisticheVip` (timer nell'applicazione), tabella `tblShop_InvioVip` su WooowEcomm, `appSettings` `InvioVip_Url`, `InvioVip_Chiave`, `InvioVip_DaData`. Il primo invio manda lo storico dalla data indicata.

## Sito e shop nella stessa visita (Visite → dettaglio)

Il sito (`assets/provenienza.js`) aggiunge a ogni link e modulo verso `shop.beactive.it/Shop_Plus.aspx` il codice casuale della visita (`bv`, da `sessionStorage` `be-sessione`) e, solo con il consenso alle statistiche, quello del browser (`bvv`, `be-visitatore`). Lo shop li tiene in sessione (`Site_Plus.Master.cs`, `LeggiCodiceVisita`/`ConfigVisita`) e `Scripts/traccia-shop.js` manda a `/admin/api/visite` (stesso endpoint e stesse tabelle del sito, `appSettings` `VisiteVip_Url`) questi eventi:

| Tipo | Dettaglio | Valore |
|---|---|---|
| `shop-passo` | nome del passo, offerta, tecnologia della copertura (ADSL, FTTC, FTTH, FTTH CD; dal passo 3), metodo di pagamento | 1 Offerte, 2 Indirizzo, 3 Esito copertura, 4 Dati personali, 5 Migrazione, 6 Pagamento, 7 Riepilogo, 8 Ordine fatto |
| `shop-tempo` | `<passo> <nome> · ultimo campo: <campo>` | secondi attivi sul passo |
| `shop-campo` | nome del campo (per le scelte: `campo = opzione`), mai il testo digitato | 1 compilato, 0 vuoto |
| `shop-errore` | messaggio mostrato (alert o riquadro di errore) | |
| `clic` | testo del pulsante | |
| `shop-scelte` | al riepilogo: `numero da mantenere: Sì/No · connettività da migrare: Sì/No · tecnologia FTTH` (anche le risposte proposte dallo shop) | |

Chi entra direttamente nello shop riceve un codice nuovo (`sh…`) e una visita con ingresso `shop.beactive.it/Shop_Plus.aspx`. In Visite: colonna/filtri «Arrivate nello shop», «Nello shop senza ordine», «Con ordine completato», tabella del giorno «Nello shop, passo per passo» (visite arrivate e tempo medio per passo) e «Messaggi di errore nello shop». Nessuna modifica alle tabelle: il passo massimo e il tempo nello shop si calcolano da `VisiteEventi`.

### Grafico del percorso di una visita

In testa al dettaglio della visita c'è il percorso per tappe (`Servizi/PercorsoVisita.cs`, `Pages/Visite/_Percorso.cshtml`), calcolato dagli eventi già salvati: ogni pagina del sito e ogni passo dello shop è una tappa numerata. Nel grafico le righe sono le pagine del sito, la copertura verificata sul sito e gli 8 passi dello shop; la linea che risale è un ritorno indietro, il tratteggio una pausa di almeno 5 minuti. Sotto, la tabella «Tappa per tappa» con tempo attivo, copertura, errori, clic e numero di campi compilati. L'elenco completo degli eventi resta in «Tutti gli eventi, uno per uno». Una visita con sole pagine del sito e senza verifica della copertura mostra solo la tabella.
