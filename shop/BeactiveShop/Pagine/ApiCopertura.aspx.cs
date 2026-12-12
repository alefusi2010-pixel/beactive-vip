using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Web.Services;

namespace ECommerce
{
    /// <summary>
    /// Page method di autocompletamento indirizzi.
    /// EnableSessionState="False" sulla pagina: queste chiamate NON prendono il lock della sessione,
    /// quindi non si mettono in coda dietro alla verifica copertura o ad altre richieste dello stesso utente.
    /// NON usare HttpContext.Current.Session qui dentro (è null).
    /// </summary>
    public partial class ApiCopertura : System.Web.UI.Page
    {
        private const string BaseUrl = "https://copertura.beactive.it/api/";
        private const int TimeoutMs = 5000;

        // I parametri NON vengono codificati: l'URL resta identico a quello di oggi.
        // La codifica (Uri.EscapeDataString) verrà valutata a parte, dopo test con indirizzi reali.
        private static string E(string s)
        {
            return (s ?? "").Trim();
        }

        private static List<string> Chiama(string url, string campo)
        {
            var result = new List<string>();
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.Accept = "application/json";
                req.Timeout = TimeoutMs;
                req.ReadWriteTimeout = TimeoutMs;

                using (var resp = req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream()))
                {
                    var arr = JsonConvert.DeserializeObject(sr.ReadToEnd()) as JArray;
                    if (arr != null)
                    {
                        foreach (var item in arr)
                        {
                            var v = item[campo];
                            if (v != null && v.ToString().Trim() != "")
                                result.Add(v.ToString());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // niente 500 al browser: lista vuota. Traccia nell'Event Log per diagnosi.
                System.Diagnostics.Trace.TraceWarning("ApiCopertura " + url + " -> " + ex.GetType().Name + ": " + ex.Message);
            }
            return result;
        }

        [WebMethod]
        public static List<string> API_GetComune(string sComune)
        {
            return Chiama(BaseUrl + "Comune/?type=json&comune=" + E(sComune), "comune");
        }

        [WebMethod]
        public static List<string> API_GetIndirizzo(string sComune, string sIndirizzo)
        {
            return Chiama(BaseUrl + "Indirizzo/?type=json&comune=" + E(sComune) + "&indirizzo=" + E(sIndirizzo), "indirizzo");
        }

        [WebMethod]
        public static List<string> API_GetCivico(string sComune, string sIndirizzo, string sCivico)
        {
            var nums = "0123456789".ToCharArray();
            return Chiama(BaseUrl + "Civico/?type=json&comune=" + E(sComune) + "&indirizzo=" + E(sIndirizzo) + "&civico=" + E(sCivico), "civico")
                .OrderBy(x => x.LastIndexOfAny(nums))
                .ThenBy(x => x)
                .ToList();
        }
    }
}
