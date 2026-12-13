// Impostazioni prudenti dello shop di prova (sezione "ShopProva" di shop.json). Ogni punto in cui il codice
// dello shop attuale è stato cambiato per lo shop di prova è segnato con "SHOP PROVA".
#nullable disable
using Microsoft.Extensions.Configuration;

namespace ECommerce
{
    public static class ShopProva
    {
        public static IConfiguration Configurazione;
        private static string Leggi(string chiave) { return Configurazione == null ? null : Configurazione["ShopProva:" + chiave]; }
        private static bool Vero(string chiave, bool predefinito)
        {
            string v = Leggi(chiave);
            return string.IsNullOrEmpty(v) ? predefinito : v.Equals("true", System.StringComparison.OrdinalIgnoreCase);
        }

        // canale degli ordini di prova: sempre questo, qualunque CodRiv arrivi nell'URL (canale Beactive: niente FACILE/MOL).
        // 13/12 silvia: serve un CodRiv esistente, altrimenti la creazione dell'ordine va in errore -> GOOGLEORG, come lo shop attuale senza CodRiv
        public static string CodRiv { get { string v = Leggi("CodRiv"); return string.IsNullOrWhiteSpace(v) ? "GOOGLEORG" : v.Trim().ToUpperInvariant(); } }

        // email di conferma al cliente (spWeb_Ordini_InviaEmailConferma): spenta salvo ShopProva:EmailConferma = true
        public static bool EmailConferma { get { return Vero("EmailConferma", false); } }

        // statistiche dello shop (tblClienti_AccessiIP_Navigazione): spente salvo ShopProva:Statistiche = true
        public static bool Statistiche { get { return Vero("Statistiche", false); } }

        // flusso RID/SDD inviato al cliente dopo l'ordine (spRID_CreaFlussoEdInviaACliente): spento salvo ShopProva:FlussoRid = true
        public static bool FlussoRid { get { return Vero("FlussoRid", false); } }

        // email a sysadmin@ (SendSYSAdmin): spente, il testo va nel log dello shop di prova
        public static bool EmailSysAdmin { get { return Vero("EmailSysAdmin", false); } }

        // Google Tag Manager / Analytics: spenti, così gli ordini di prova non contano come conversioni
        public static bool Tracciamento { get { return Vero("Tracciamento", false); } }
    }
}
