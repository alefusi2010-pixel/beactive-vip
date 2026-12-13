// Solo le tre chiamate di Shop.aspx usate da Scripts/js_plus/ShopPlusJs.js (righe 1583-1722 di Shop.aspx.cs dello shop attuale, invariate).
// Il resto di Shop.aspx (vecchio shop) non serve allo shop di prova.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using Newtonsoft.Json;

namespace ECommerce
{
    public partial class Shop : System.Web.UI.Page
    {
        [System.Web.Services.WebMethod]
        public static List<string> API_GetComune(string sComune)
        {

            List<string> empResult = new List<string>();


            string sURL = "https://copertura.beactive.it/api/Comune/?type=json&comune=" + sComune;



            WebRequest requestDati = WebRequest.Create(sURL);
            requestDati.Method = "GET";
            requestDati.ContentType = "application/json; charset=utf-8";
            string responseContentDati = null;

            using (WebResponse responseDati = requestDati.GetResponse())
            {
                using (Stream streamDati = responseDati.GetResponseStream())
                {
                    using (StreamReader srDati = new StreamReader(streamDati))
                    {
                        responseContentDati = srDati.ReadToEnd();


                        dynamic dyn = JsonConvert.DeserializeObject<dynamic>(responseContentDati);

                        if (dyn.Count > 0)
                        {
                            for (int i = 0; i < dyn.Count; i++)
                            {
                                empResult.Add(dyn[i]["comune"].ToString());
                            }
                        }

                    }
                }
            }


            return empResult;



        }

        [System.Web.Services.WebMethod]
        public static List<string> API_GetIndirizzo(string sComune, string sIndirizzo)
        {

            List<string> empResult = new List<string>();


            string sURL = "https://copertura.beactive.it/api/Indirizzo/?type=json&comune=" + sComune + "&indirizzo=" + sIndirizzo;



            WebRequest requestDati = WebRequest.Create(sURL);
            requestDati.Method = "GET";
            requestDati.ContentType = "application/json; charset=utf-8";
            string responseContentDati = null;

            using (WebResponse responseDati = requestDati.GetResponse())
            {
                using (Stream streamDati = responseDati.GetResponseStream())
                {
                    using (StreamReader srDati = new StreamReader(streamDati))
                    {
                        responseContentDati = srDati.ReadToEnd();


                        dynamic dyn = JsonConvert.DeserializeObject<dynamic>(responseContentDati);

                        if (dyn.Count > 0)
                        {
                            for (int i = 0; i < dyn.Count; i++)
                            {
                                empResult.Add(dyn[i]["indirizzo"].ToString());
                            }
                        }

                    }
                }
            }


            return empResult;



        }

        [System.Web.Services.WebMethod]
        public static List<string> API_GetCivico(string sComune, string sIndirizzo, string sCivico)
        {

            List<string> empResult = new List<string>();


            string sURL = "https://copertura.beactive.it/api/Civico/?type=json&comune=" + sComune + "&indirizzo=" + sIndirizzo + "&civico=" + sCivico;



            WebRequest requestDati = WebRequest.Create(sURL);
            requestDati.Method = "GET";
            requestDati.ContentType = "application/json; charset=utf-8";
            string responseContentDati = null;

            using (WebResponse responseDati = requestDati.GetResponse())
            {
                using (Stream streamDati = responseDati.GetResponseStream())
                {
                    using (StreamReader srDati = new StreamReader(streamDati))
                    {
                        responseContentDati = srDati.ReadToEnd();


                        dynamic dyn = JsonConvert.DeserializeObject<dynamic>(responseContentDati);

                        if (dyn.Count > 0)
                        {
                            for (int i = 0; i < dyn.Count; i++)
                            {
                                empResult.Add(dyn[i]["civico"].ToString());
                            }
                        }

                    }
                }
            }

            var nums = "0123456789".ToCharArray();
            List<string> result = empResult
              .OrderBy(x => x.LastIndexOfAny(nums))
              .ThenBy(x => x).ToList<string>();
            return result;



        }
    }
}
