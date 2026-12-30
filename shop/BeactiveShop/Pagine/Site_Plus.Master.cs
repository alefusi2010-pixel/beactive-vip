using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace ECommerce
{
    public partial class Site_Plus : System.Web.UI.MasterPage
    {
        // ===================== TEMA GRAFICO PER ENTRY POINT (dic 2026) =====================
        // Chi arriva allo shop dal nuovo sito (beactive.vip) vede lo shop con la grafica del nuovo sito
        // (Content/css_plus/tema-vip.css). Tutti gli altri entry point restano come prima.
        //
        // Come si attiva, in ordine:
        //   1. parametro ?tema=vip nell'URL (o nel POST): forza il tema. ?tema=std lo spegne (utile per i test)
        //   2. referer da uno dei domini qui sotto (il nuovo sito manda l'origine: Referrer-Policy strict-origin-when-cross-origin)
        //   3. scelta già fatta nella sessione (postback, pagine successive, Shop_Plus_Ok)
        // La scelta vive solo nella Session: Shop_Plus fa Session.Clear() a ogni nuovo ingresso, quindi
        // chi poi rientra da un altro entry point ritrova la grafica standard.
        //
        // GO-LIVE: quando il nuovo sito passa da beactive.vip a www.beactive.it basta mettere
        // NuovoSitoSuBeactiveIt = true. Cambiano da soli il riconoscimento (referer) e i link di header e footer.
        // Il riconoscimento è sugli host esatti: shop.beactive.it, copertura.beactive.it ecc. non attivano il tema.
        // 09/12/2026 (silvia): DNS di beactive.it sulla VPS, il nuovo sito è su www.beactive.it (riconosciuto anche beactive.vip)
        public const bool NuovoSitoSuBeactiveIt = true;

        public const string SessionTema = "TemaShop";
        public const string TemaVipValore = "VIP";
        private static readonly string[] HostSitoVip = NuovoSitoSuBeactiveIt
            ? new[] { "www.beactive.it", "beactive.it", "www.beactive.vip", "beactive.vip" } // beactive.vip resta riconosciuto per la transizione (link vecchi, cache)
            : new[] { "www.beactive.vip", "beactive.vip" };

        // indirizzo del nuovo sito per header e footer del tema vip
        public const string UrlSitoVip = NuovoSitoSuBeactiveIt ? "https://www.beactive.it" : "https://www.beactive.vip";

        // fascia introduttiva solo nella pagina dell'ordine (non in Shop_Plus_Ok)
        public bool MostraIntroVip
        {
            get { return TemaVip && Page is Shop_Plus; }
        }

        // calcolato al momento del rendering, cioè dopo Page_Load ed eventi della pagina
        // (Shop_Plus: Session.Clear al primo accesso, ripristino della sessione persa)
        private bool? temaVip;
        public bool TemaVip { get { if (temaVip == null) temaVip = CalcolaTemaVip(Context); return temaVip.Value; } }

        protected void Page_Load(object sender, EventArgs e)
        {
            // registra subito nella sessione la scelta da parametro/referer (serve al cookie di contesto di Shop_Plus)
            CalcolaTemaVip(Context);

            // Visite (dic 2026): codice della visita del sito (?bv=) da tenere per tutto il giro nello shop
            LeggiCodiceVisita(Context);

            // Google Ads: codice del clic sull'annuncio, solo con il consenso marketing dato sul sito (?bgc=)
            ClicAds.Leggi(Context);
        }

        public static bool CalcolaTemaVip(HttpContext ctx)
        {
            try
            {
                var session = ctx.Session;
                var req = ctx.Request;

                // 09/12/2026 (silvia): per FiberEvolution lo shop è SEMPRE quello nuovo (tema, prezzi, IperFiber, Gaming),
                // da qualunque provenienza e con qualunque codice, tranne CodRiv LIKE '%FACILE%' o LIKE '%MOL%'.
                string codRiv = session != null && session["CodRiv"] != null ? session["CodRiv"].ToString().ToUpperInvariant() : "";
                if (codRiv.Contains("FACILE") || codRiv.Contains("MOL")) return false;

                // solo per i test: ?tema=std mostra lo shop standard (resta per la sessione), ?tema=vip lo riattiva
                string param = (req["tema"] ?? "").Trim().ToLowerInvariant();
                if (param == "std" || param == "vip")
                {
                    if (session != null) session[SessionTema] = param == "vip" ? TemaVipValore : "STD";
                    return param == "vip";
                }
                if (session != null && (session[SessionTema] as string) == "STD") return false;

                if (session != null) session[SessionTema] = TemaVipValore;
                return true;
            } catch
            {
                return false;
            }
        }

        // ===================== VISITE: STESSO CODICE VISITA DEL SITO (dic 2026) =====================
        // Il sito (www.beactive.it, assets/provenienza.js) aggiunge ai link verso lo shop il codice casuale della visita (?bv=)
        // e, solo se il visitatore ha accettato le statistiche, quello del browser (?bvv=). Lo shop li tiene in sessione e
        // Scripts/traccia-shop.js manda i passi dello shop (passo, tempo, nomi dei campi, errori) alla stessa visita
        // nel back office (www.beactive.vip/admin -> Visite). Chi entra direttamente nello shop riceve un codice nuovo.
        // Nessun dato del cliente: solo codici casuali. Indirizzo di invio in Web.config, VisiteVip_Url (vuoto = spento).
        public const string SessionBeVisita = "BeVisita";
        public const string SessionBeVisitatore = "BeVisitatore";
        public const string SessionBeVisitaSoloShop = "BeVisitaSoloShop";
        private static readonly System.Text.RegularExpressions.Regex IdVisitaRe = new System.Text.RegularExpressions.Regex("^[A-Za-z0-9_-]{10,24}$");

        // Shop_Plus fa Session.Clear al primo ingresso nel suo Page_Load, che gira prima di questo: il codice si rilegge dall'indirizzo
        public static void LeggiCodiceVisita(HttpContext ctx)
        {
            try
            {
                var session = ctx.Session;
                if (session == null) return;
                string bv = (ctx.Request["bv"] ?? "").Trim();
                if (IdVisitaRe.IsMatch(bv))
                {
                    if ((session[SessionBeVisita] as string) != bv)
                    {
                        string bvv = (ctx.Request["bvv"] ?? "").Trim();
                        session[SessionBeVisita] = bv;
                        session[SessionBeVisitatore] = IdVisitaRe.IsMatch(bvv) ? bvv : VisitatoreAnonimo(bv);
                        session[SessionBeVisitaSoloShop] = false;
                    }
                    return;
                }
                if (session[SessionBeVisita] == null)
                {
                    var b = new byte[12];
                    using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create()) rng.GetBytes(b);
                    string id = "sh" + Convert.ToBase64String(b).Replace('+', '-').Replace('/', '_').TrimEnd('=');
                    session[SessionBeVisita] = id;
                    session[SessionBeVisitatore] = VisitatoreAnonimo(id);
                    session[SessionBeVisitaSoloShop] = true;
                }
            } catch
            {
            }
        }

        // come sul sito: "-a" = visitatore non riconoscibile nelle visite successive
        private static string VisitatoreAnonimo(string s)
        {
            return (s.Length > 22 ? s.Substring(0, 22) : s) + "-a";
        }

        // configurazione per Scripts/traccia-shop.js; vuoto se spento o fuori da Shop_Plus/Shop_Plus_Ok
        public string ConfigVisita
        {
            get
            {
                try
                {
                    if (!(Page is Shop_Plus) && !(Page is Shop_Plus_Ok)) return "";
                    string url = (System.Configuration.ConfigurationManager.AppSettings["VisiteVip_Url"] ?? "").Trim();
                    if (url.Length == 0) return "";
                    var session = Context.Session;
                    if (session == null) return "";
                    LeggiCodiceVisita(Context); // ingressi senza Page_Load del master (ripristino sessione)
                    string s = session[SessionBeVisita] as string, v = session[SessionBeVisitatore] as string;
                    if (s == null || v == null) return "";
                    var ordine = session["objOrdineFinale"] as inc_utility.ObjOrdineFinale;
                    string offerta = ordine != null ? (ordine.TipoOfferta ?? "") : "";
                    string codRiv = session["CodRiv"] != null ? session["CodRiv"].ToString() : "";
                    bool soloShop = session[SessionBeVisitaSoloShop] is bool && (bool)session[SessionBeVisitaSoloShop];
                    Func<string, string> js = x => HttpUtility.JavaScriptStringEncode(x ?? "", true);
                    return "{s:" + js(s) + ",v:" + js(v) + ",u:" + js(url) + ",n:" + (soloShop ? "true" : "false")
                        + ",of:" + js(System.Text.RegularExpressions.Regex.IsMatch(offerta, "^f_[0-9]{1,2}$") ? offerta : "")
                        + ",cr:" + js(codRiv.Length > 40 ? codRiv.Substring(0, 40) : codRiv)
                        + ",tc:" + js(session["BeVisitaTecnologia"] as string ?? "") + "}";
                } catch
                {
                    return "";
                }
            }
        }

        private static bool DaDominioTemaVip(Uri rif)
        {
            if (rif == null) return false;
            string host = rif.Host.ToLowerInvariant();
            return HostSitoVip.Contains(host);
        }
    }
}