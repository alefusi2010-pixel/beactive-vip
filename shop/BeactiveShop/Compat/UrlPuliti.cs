// SHOP PROVA (silvia 13/12: "evitare Shop_Plus.aspx"): indirizzi puliti dello shop di prova.
//   www.beactive.it/shop/            = Shop_Plus.aspx
//   www.beactive.it/shop/conferma    = Shop_Plus_Ok.aspx
//   www.beactive.it/shop/errore      = Error.aspx
// Il codice dello shop continua a usare i nomi .aspx (Response.Redirect, form, link): qui vengono tradotti
// in uscita, così l'indirizzo nel browser resta sempre pulito. I vecchi nomi rimandano (301) a quelli nuovi.
#nullable disable
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace System.Web
{
    public static class UrlPuliti
    {
        // nome della pagina (con o senza .aspx) -> indirizzo pulito, relativo alla radice dello shop
        public static readonly Dictionary<string, string> Pagine = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Shop_Plus"] = "",
            ["Shop_Plus_Ok"] = "conferma",
            ["Error"] = "errore",
        };

        private static readonly Regex Inizio = new Regex(@"^(~/|\./|/)?(Shop_Plus_Ok|Shop_Plus|Error)(\.aspx)?(?=$|[?#])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // "Shop_Plus_Ok.aspx?x=1" -> "conferma?x=1", "Shop_Plus.aspx" -> "./"; altri indirizzi invariati
        public static string Pulisci(string url)
        {
            if (string.IsNullOrEmpty(url)) return url;
            var m = Inizio.Match(url);
            if (!m.Success) return url;
            string pulito = Pagine[m.Groups[2].Value];
            return (pulito.Length == 0 ? "./" : pulito) + url.Substring(m.Length);
        }

        // href="..." e action="..." nel markup delle pagine (le chiamate AJAX Shop_Plus.aspx/API_... non sono toccate)
        private static readonly Regex Attributi = new Regex(@"(\b(?:href|action)\s*=\s*)([""'])((?:~/|\./|/)?(?:Shop_Plus_Ok|Shop_Plus|Error)(?:\.aspx)?)(?=[?#""'])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        public static string PulisciHtml(string html)
        {
            if (string.IsNullOrEmpty(html)) return html;
            return Attributi.Replace(html, m => m.Groups[1].Value + m.Groups[2].Value + Pulisci(m.Groups[3].Value));
        }
    }
}
