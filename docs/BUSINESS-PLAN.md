# Business plan nel back office

Sezione **Business plan** del back office (`/admin/BusinessPlan`, solo amministratori): lo stesso modello del file Excel «Beactive-business-plan-4-servizi.xlsx», con le variabili modificabili dal browser e i risultati ricalcolati a ogni apertura.

## Schede

- **Riepilogo**: indicatori (clienti, EBITDA, fabbisogno massimo di cassa, pareggio), grafico e conto economico annuale su 10 anni con flusso di cassa.
- **Margini per tecnologia**: margine mensile a regime, margine su N mesi e payback per ogni servizio × tecnologia/fornitore, con il dettaglio delle voci.
- **Piano mensile**: 120 mesi, scaricabile in CSV per Excel.
- **Variabili**: ipotesi generali, listino e costi per servizio, costi per tecnologia e fornitore, vendite, mix di reti. In alto l'importazione dal file Excel.
- **Versioni**: copia delle variabili a ogni salvataggio o importazione (ultime 50), con ripristino.

## Dati

- Le variabili stanno **solo** nel database `BeactiveVIP` (`dbo.BusinessPlan`, `dbo.BusinessPlanVersioni`, script `database/beactive-vip.sql`). Mai nel repository: i valori in `Servizi/BusinessPlan.cs` sono solo di esempio e si usano finché non si salva o importa.
- Il file Excel importato non viene conservato: si leggono solo i valori delle celle gialle.
- Aumenti nel tempo (scheda Variabili): costi variabili (industriali ricorrenti, una tantum, disattivazione) +0,4% l'anno dall'anno 2; ricavi ricorrenti (canoni, spese di incasso, Gaming) +2% ogni 2 anni, cioè dagli anni 3, 5, 7, 9. Si applicano a piano, riepilogo e cassa; la scheda Margini resta ai valori dell'anno 1. Il file Excel non li ha: all'importazione restano i valori già impostati.
- Risconto (scheda Variabili, «Mesi di risconto»): i costi una tantum di attivazione e commerciali (contributi e interventi, spedizione modem, attivazione SIM, marketing, commissioni, Gaming) entrano nel conto economico in quote uguali su 96 mesi (8 anni) dal mese di attivazione; nel riepilogo i risconti attivi a fine anno. La cassa resta al pagamento.
- Il calcolo (`CalcoloBp`) replica le formule dei fogli Margini, Coorti, Piano e Riepilogo del file Excel: se si cambia il modello nel file, va cambiato anche qui.

## Installazione

Una volta sul server, per creare le tabelle: `deploy\setup-admin.ps1 -Database`. Finché le tabelle mancano, la pagina lo segnala.

## Dati reali

La scheda **Dati reali** mostra come si sono distribuiti gli ordini fatti nello shop, per tipo di servizio, tecnologia e tipo di pagamento, con un filtro per periodo e la possibilità di contare solo i contratti firmati. Accanto alle quote reali di servizio e tecnologia c'è la quota prevista dal piano per i nuovi clienti del primo anno (Vendite: nuovi clienti e mix per tecnologia).

Fonte: `dbo.ShopNavigazione` (le statistiche che lo shop invia al back office), righe con `Ordine = 1`. Codice in `backoffice/BeactiveAdmin/Servizi/OrdiniReali.cs`.

- **Servizio e tecnologia:** dopo la verifica di copertura lo shop scrive in `TipoServizio` «offerta + tecnologia» (es. `IPER FTTH`, `FULL FTTH CD`, `BASE FTTC`; `Shop_Plus.aspx.cs`). PLUS è la vecchia offerta Plus.
- **Tecnologie del piano:** lo shop distingue solo FTTC, FTTH e FTTH CD; nel confronto le tecnologie del piano si raggruppano così: area bianca → FTTH CD, nome con FTTC → FTTC, nome con FTTH → FTTH (FiberCop GPON, FiberCop XGS-PON e Open Fiber insieme).
- **Pagamento:** `TipoPagamento` è l'ID del metodo dello shop: 1 carta di credito, 2 bonifico, 9 bonifico prova 4 mesi, 10 addebito su conto (SDD), 18 PayPal, 20 carta con pagamento anticipato; gli altri ID si mostrano come «Metodo n. X».
