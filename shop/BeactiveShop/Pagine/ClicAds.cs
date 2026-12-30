using System;
using System.Configuration;
using System.Data;
using Microsoft.Data.SqlClient; // SHOP PROVA: comandi SQL via API (Compat/SqlClient.cs); nello shop attuale: System.Data.SqlClient
using System.Text.RegularExpressions;
using System.Web;

namespace ECommerce
{
    // ===================== CLIC DEGLI ANNUNCI GOOGLE LEGATO ALL'ORDINE (gen 2027) =====================
    // Serve a dire a Google Ads quali ordini diventano clienti attivati (vedi docs/GOOGLE-ADS-ATTIVAZIONI.md).
    // Il sito (assets/provenienza.js) aggiunge ai link verso lo shop ?bgc=<tipo>.<codice del clic> SOLO se il visitatore
    // ha accettato i cookie di marketing: senza consenso il parametro non arriva e qui non si salva niente.
    // Non si legge il parametro "gclid" dell'indirizzo, che Google può aggiungere anche senza consenso.
    // Tabella: WooowEcomm.dbo.tblOrdini_ClicAds (shop/sql/google-ads-attivazioni.sql).
    public static class ClicAds
    {
        private const string SessionClic = "BeClicAds";
        private static readonly Regex ClicRe = new Regex("^(gclid|gbraid|wbraid)\\.([A-Za-z0-9_-]{10,250})$");

        // chiamata dal Master dopo il Page_Load della pagina (che al primo ingresso azzera la sessione)
        public static void Leggi(HttpContext ctx)
        {
            try
            {
                if (ctx.Session == null) return;
                string v = (ctx.Request["bgc"] ?? "").Trim();
                if (ClicRe.IsMatch(v)) ctx.Session[SessionClic] = v;
            } catch
            {
            }
        }

        // Dopo la creazione dell'ordine. Un errore qui non deve mai fermare l'ordine.
        public static void Registra(HttpContext ctx, int ordineID, string offerta)
        {
            // SHOP PROVA: l'API non accetta questo comando e gli ordini di prova non vanno a Google
            if (!ShopProva.Tracciamento) return;
            try
            {
                if (ordineID <= 0 || ctx.Session == null) return;
                Match m = ClicRe.Match(ctx.Session[SessionClic] as string ?? "");
                if (!m.Success) return;

                using (var con = new SqlConnection(ConfigurationManager.ConnectionStrings["WooowConnectionString"].ConnectionString))
                using (var cmd = new SqlCommand(@"IF NOT EXISTS (SELECT 1 FROM WooowEcomm.dbo.tblOrdini_ClicAds WHERE RifOrdine = @RifOrdine)
                    INSERT INTO WooowEcomm.dbo.tblOrdini_ClicAds (RifOrdine, TipoClic, CodiceClic, Offerta, Tecnologia)
                    VALUES (@RifOrdine, @TipoClic, @CodiceClic, @Offerta, @Tecnologia)", con))
                {
                    cmd.Parameters.Add("@RifOrdine", SqlDbType.Int).Value = ordineID;
                    cmd.Parameters.Add("@TipoClic", SqlDbType.VarChar, 10).Value = m.Groups[1].Value;
                    cmd.Parameters.Add("@CodiceClic", SqlDbType.VarChar, 250).Value = m.Groups[2].Value;
                    cmd.Parameters.Add("@Offerta", SqlDbType.VarChar, 10).Value = offerta ?? "";
                    cmd.Parameters.Add("@Tecnologia", SqlDbType.VarChar, 10).Value = ctx.Session["BeVisitaTecnologia"] as string ?? "";
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            } catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("ClicAds.Registra: " + ex.Message);
            }
        }
    }
}
