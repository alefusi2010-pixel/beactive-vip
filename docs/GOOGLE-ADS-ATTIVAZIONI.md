# Google Ads: ordini che diventano clienti attivati

Le campagne oggi contano l'ordine. Qui si prepara il segnale successivo: ordine pagato e linea attiva, con il suo valore.

## Percorso

1. **Annuncio → sito.** `assets/provenienza.js` legge `gclid` (o `gbraid`/`wbraid`) solo se il visitatore ha accettato i cookie di marketing, lo ricorda 90 giorni (`be-clic`) e lo passa allo shop come `bgc=<tipo>.<codice>`.
2. **Shop → ordine.** `ClicAds.cs` tiene `bgc` in sessione e, creato l'ordine, scrive una riga in `WooowEcomm.dbo.tblOrdini_ClicAds` (ordine, clic, offerta, tecnologia). Un errore qui non ferma l'ordine.
3. **Attivazione.** La vista `dbo.vwGoogleAds_Attivazioni` unisce il clic alla linea (`tblADSL_LineeAttivate.DataAttivazione`, stato con `LineaAttiva = 1`), con ordine pagato e attivazione non rimborsata.
4. **Google Ads.** Data Manager riceve le righe della vista. Nessun nome, email o telefono.

Lo shop di prova riceve il codice ma non lo salva: `ShopProva:Tracciamento` è spento e l'API non accetta quel comando.

## Messa in linea

1. **Database** (WooowEcomm su ACTDB009): `shop/sql/google-ads-attivazioni.sql`, rieseguibile. L'utente SQL dello shop deve poter leggere e scrivere `tblOrdini_ClicAds`.
2. **Shop attuale** (progetto .NET Framework, non è in questo repository):
   - aggiungere `ClicAds.cs` al progetto (`<Compile Include="ClicAds.cs" />`), con `using System.Data.SqlClient;` al posto di `using Microsoft.Data.SqlClient;` e senza la riga `if (!ShopProva.Tracciamento) return;`;
   - in `Site_Plus.Master.cs`, in fondo a `Page_Load` dopo `LeggiCodiceVisita(Context);`: `ClicAds.Leggi(Context);`
   - in `Shop_Plus.aspx.cs`, dopo `FunctionConfermaOrdine` e il controllo di `RetValOrdine`, prima di `PanelOrdineCompletato.Visible = true;`: `ClicAds.Registra(Context, objOrdineFinale.iOrdineID, objOrdineFinale.TipoOfferta);`
3. **Sito**: workflow "Pubblica produzione". L'ordine dei passi non conta: un pezzo senza l'altro non dà errori, semplicemente non salva.
4. **Prova**: aprire `https://www.beactive.it/?gclid=PROVA_attivazioni_01`, accettare i cookie, andare allo shop e controllare che l'indirizzo contenga `bgc=gclid.PROVA_attivazioni_01`. Dopo un ordine di prova la riga deve comparire in `tblOrdini_ClicAds`; poi si cancella.

## Collegamento in Google Ads

1. Strumenti → Data Manager → Collega prodotto → Caricamento file (prima prova) o Google Sheets, con le righe di `SELECT * FROM dbo.vwGoogleAds_Attivazioni`, intestazioni comprese.
2. Uso: conversioni offline. Azione di conversione nuova `Cliente_attivato`, conteggio "Una", finestra di 90 giorni.
3. Tenerla **secondaria**: si vede nei rapporti ma non cambia le offerte. Le campagne con obiettivo `Ordine_eseguito_pers` non la usano finché non si aggiunge a quell'obiettivo.
4. Abbinare le colonne con lo stesso nome. Fuso orario di riserva: Europe/Rome (la data non lo contiene; senza, Google scarta le righe).

Le righe già inviate si possono rimandare: stesso clic, stessa azione, stessa data e ora sono contate una volta sola.

## Limiti

- Google accetta solo clic degli ultimi 90 giorni: le attivazioni più lente si perdono.
- Gli ordini fatti prima della messa in linea non hanno il codice del clic e non si recuperano.
- Chi rifiuta i cookie di marketing non viene contato.
- `shop/sql/google-ads-tempi-attivazione.sql` (solo lettura, dati aggregati) dice quanti ordini Google si attivano e in quanti giorni: va guardato prima di far ottimizzare le campagne sulle attivazioni.

I valori iniziali in `tblGoogleAds_ValoriAttivazione` sono quelli già inviati da Tag Manager per ogni offerta e rete; si cambiano nella tabella, senza toccare il codice.
