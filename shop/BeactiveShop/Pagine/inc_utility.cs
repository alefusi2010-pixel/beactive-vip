using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Web;
using System.Xml;
using System.Xml.Serialization;
using static ECommerce.inc_utility;


namespace ECommerce
{
    public class inc_utility
    {
        private static string myConnectionString = ConfigurationManager.ConnectionStrings["WooowConnectionString"].ConnectionString;

        public static string[] provinceDelSudAcronimi = {
            "NA","BA","PA","SA","CT","CE","LE","CS","FG","ME","TA","RC","AG","AV","TP","BR","SR","PZ","CZ","RG","BN","CL","MT","EN","KR","VV","BT"
        };

        public static void ControlloIP(string sTipoServizio, ObjCopertura objCopertura, string intervallo = "")
        {
            // Controllo Sicurezza su ip
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_ControlloIpAddress @sTipoServizio, @sIPAddress, @sProdotto, @sIndirizzo, @sResult, @sEDR_SLU, @sEDR_bts_vula_nga, @sEDR_bts_asimm_atm, @sEDR_bts_asimm_eth, " +
                        "@iCopertura_Fastweb_ADSL, @iCopertura_Fastweb_FTTCAB," +
                        "@iCopertura_Fastweb_VULA,@iCopertura_Fastweb_GPON,@iCopertura_OpenFiber,@iCopertura_FTTH_Telecom," +
                        " @iBloccato OUT";
                    cmd.Parameters.Add("@sTipoServizio", SqlDbType.VarChar);
                    cmd.Parameters["@sTipoServizio"].Value = "NEW-ECOMM";
                    cmd.Parameters.Add("@sIPAddress", SqlDbType.VarChar);
                    cmd.Parameters["@sIPAddress"].Value = GetIP().ToString();
                    cmd.Parameters.Add("@sProdotto", SqlDbType.VarChar);
                    //cmd.Parameters["@sProdotto"].Value = CodProd;
                    cmd.Parameters["@sProdotto"].Value =
                        HttpContext.Current.Session["ProdottoControlloIP"] != null && HttpContext.Current.Session["ProdottoControlloIP"].ToString() != "" ?
                            HttpContext.Current.Session["ProdottoControlloIP"].ToString() :
                            HttpContext.Current.Session["CodProd"] + " [" + objCopertura.MaxVelocitaCopertura.ToString() + " (" + intervallo + " ms)]" + " (" + HttpContext.Current.Session["CodRiv"].ToString() + ")";

                    cmd.Parameters.Add("@sIndirizzo", SqlDbType.VarChar);
                    cmd.Parameters["@sIndirizzo"].Value = objCopertura.ComuneIN.ToUpper() + "|" + objCopertura.IndirizzoIN.ToUpper() + "|" + objCopertura.CivicoIN.ToUpper();
                    cmd.Parameters.Add("@sResult", SqlDbType.VarChar);
                    cmd.Parameters["@sResult"].Value = sTipoServizio;
                    cmd.Parameters.Add("@sEDR_SLU", SqlDbType.VarChar);
                    cmd.Parameters["@sEDR_SLU"].Value = objCopertura.clli_centrale_olt_bts_vula_nga.ToString(); // clli_centrale_olt_bts_vula_nga
                    cmd.Parameters.Add("@sEDR_bts_vula_nga", SqlDbType.VarChar);
                    cmd.Parameters["@sEDR_bts_vula_nga"].Value = objCopertura.copertura_bts_asimm_eth.ToString(); // ADSL TELECOM
                    cmd.Parameters.Add("@sEDR_bts_asimm_atm", SqlDbType.VarChar);
                    cmd.Parameters["@sEDR_bts_asimm_atm"].Value = objCopertura.copertura_bts_vula_nga.ToString(); // VDSL TELECOM
                    cmd.Parameters.Add("@sEDR_bts_asimm_eth", SqlDbType.VarChar);
                    cmd.Parameters["@sEDR_bts_asimm_eth"].Value = objCopertura.copertura_evsdl_bts_vula_nga.ToString(); // EVDSL TELECOM
                    cmd.Parameters.Add("@iCopertura_Fastweb_ADSL", SqlDbType.VarChar);
                    cmd.Parameters["@iCopertura_Fastweb_ADSL"].Value = objCopertura.Copertura_Fastweb_ADSL.ToString();
                    cmd.Parameters.Add("@iCopertura_Fastweb_FTTCAB", SqlDbType.VarChar);
                    cmd.Parameters["@iCopertura_Fastweb_FTTCAB"].Value = objCopertura.Copertura_Fastweb_FTTCAB.ToString();

                    cmd.Parameters.Add("@iCopertura_Fastweb_VULA", SqlDbType.VarChar);
                    cmd.Parameters["@iCopertura_Fastweb_VULA"].Value = objCopertura.Copertura_Fastweb_FTTCAB_VULA.ToString();
                    cmd.Parameters.Add("@iCopertura_Fastweb_GPON", SqlDbType.VarChar);
                    cmd.Parameters["@iCopertura_Fastweb_GPON"].Value = objCopertura.Copertura_Fastweb_GPON.ToString() + "|" + objCopertura.sGPONseamless;
                    cmd.Parameters.Add("@iCopertura_OpenFiber", SqlDbType.VarChar);
                    cmd.Parameters["@iCopertura_OpenFiber"].Value = objCopertura.OpenFiber_ValoreCompleto.ToString() + "|" + objCopertura.OpenFiber_POP;
                    cmd.Parameters.Add("@iCopertura_FTTH_Telecom", SqlDbType.VarChar);
                    cmd.Parameters["@iCopertura_FTTH_Telecom"].Value = objCopertura.copertura_bts_nga_vula_ftth.ToString();


                    SqlParameter iBloccato = cmd.Parameters.Add("@iBloccato", SqlDbType.Int);
                    iBloccato.Direction = ParameterDirection.Output;
                    cmd.Connection = con;
                    con.Open();
                    try
                    {
                        cmd.ExecuteNonQuery();
                        if (iBloccato.Value.ToString() == "1")
                        {
                            HttpContext.Current.Response.Redirect("Error.aspx?err=erripcheck");
                        }
                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch EXEC spWEB_ControlloIpAddress", ex.Message.ToString());
                        HttpContext.Current.Response.Redirect(HttpContext.Current.Request.RawUrl.Replace(HttpContext.Current.Request.RawUrl, "Error.aspx?err=erripcheck"));
                    }
                }
            }
        }

        public static string GetIP()
        {
            string IP = HttpContext.Current.Request.ServerVariables["HTTP_X_FORWARDED_FOR"] == null ? HttpContext.Current.Request.ServerVariables["REMOTE_ADDR"] : HttpContext.Current.Request.ServerVariables["HTTP_X_FORWARDED_FOR"];
            return IP;
        }

        public static int SendSYSAdmin(string oggetto, string body)
        {
            // SHOP PROVA: niente email a sysadmin@ e niente registro eventi di Windows, solo il log dello shop di prova
            System.Diagnostics.Trace.TraceWarning("SendSYSAdmin " + oggetto + ": " + body);
            if (!ShopProva.EmailSysAdmin) return 1;
            EventLog eventLog = new EventLog();
            eventLog.Source = "Application";
            eventLog.WriteEntry(body, EventLogEntryType.Information);

            int result;
            try
            {
                MailMessage mail = new MailMessage();
                mail.To.Add("sysadmin@activenetwork.it");
                mail.From = new MailAddress("sysadmin@activenetwork.it");
                mail.Subject = "New ECommerce" + " - " + oggetto;
                mail.Body = body;
                mail.IsBodyHtml = true;
                SmtpClient smtp = new SmtpClient();

                smtp.Host = "bulksmtp.activenetwork.it";
                smtp.Port = 25;

                //Or your Smtp Email ID and Password
                //smtp.EnableSsl = true;

                smtp.Send(mail);
                result = 1;
            } catch (Exception ex)
            {
                //print("Exception in sendEmail:" + ex.Message);
                result = 0;
            }
            return result;
        }

        public static string FunctionErroreiRetVal(int CodiceErrore)
        {
            string StringaErrore = "";



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "SELECT* FROM WooowEcomm.dbo.qryErroriECommerce WHERE Codice = @CodiceErrore";
                    cmd.Parameters.Add("@CodiceErrore", SqlDbType.Int);
                    cmd.Parameters["@CodiceErrore"].Value = CodiceErrore;

                    cmd.Connection = con;
                    con.Open();




                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();

                        while (dr.Read())
                        {
                            StringaErrore = dr["Descrizione"].ToString();

                        }

                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch Select CPE qryErroriECommerce", ex.Message.ToString());
                    }

                }
            }


            return StringaErrore;
        }


        public static ObjCopertura FunctionAPI_VerificaCopertura(string Comune, string Indirizzo, string Civico)
        {
            ObjCopertura objCopertura = new ECommerce.inc_utility.ObjCopertura();


            objCopertura.ComuneIN = Comune.Trim().ToUpper();
            objCopertura.IndirizzoIN = Indirizzo.Trim().ToUpper();
            objCopertura.CivicoIN = Civico.Trim().ToUpper();

            objCopertura.NumRisposte = 0;


            string sUrl_API = "https://copertura.beactive.it/api/Copertura/?type=json&comune=" + objCopertura.ComuneIN + "&indirizzo=" + objCopertura.IndirizzoIN + "&civico=" + objCopertura.CivicoIN;


            WebRequest requestDati = WebRequest.Create(sUrl_API);
            requestDati.Method = "GET";
            requestDati.ContentType = "application/json; charset=utf-8";
            string responseContentDati = null;

            try
            {
                using (WebResponse responseDati = requestDati.GetResponse())
                {
                    using (Stream streamDati = responseDati.GetResponseStream())
                    {
                        using (StreamReader srDati = new StreamReader(streamDati))
                        {
                            responseContentDati = srDati.ReadToEnd();


                            ECommerce.inc_utility.Copertura objResponseCopertura = JsonConvert.DeserializeObject<ECommerce.inc_utility.Copertura>(responseContentDati);



                            if (objResponseCopertura.Result == "OK" && objResponseCopertura.DescResult == "")
                            {
                                objCopertura.NumRisposte = 1;
                            }

                            objCopertura.ComuneOUT = objResponseCopertura.ComuneOUT;
                            objCopertura.IndirizzoOUT = objResponseCopertura.IndirizzoOUT;
                            objCopertura.CivicoOUT = objResponseCopertura.CivicoOUT;
                            objCopertura.ParticellaOUT = objResponseCopertura.ParticellaOUT;
                            objCopertura.CodiceISTAT = objResponseCopertura.ComuneOpenFiber == "SI" ? "12345" : "";

                            objCopertura.copertura_bts_simm_eth = objResponseCopertura.copertura_bts_simm_eth;
                            objCopertura.EDR_bts_asimm_eth = objResponseCopertura.EDR_bts_asimm_eth;
                            objCopertura.EDR_bts_vula_nga = objResponseCopertura.EDR_bts_vula_nga;
                            objCopertura.EDR_SLU = objResponseCopertura.EDR_SLU;

                            objCopertura.MaxVelocitaCopertura = objResponseCopertura.MaxVelocitaCopertura != "" ? Convert.ToDouble(objResponseCopertura.MaxVelocitaCopertura) : 0;

                            objCopertura.containsADSL = objResponseCopertura.copertura_bts_asimm_eth.ToUpper().Contains("ATTIV") || objResponseCopertura.copertura_bts_asimm_eth.ToUpper().Contains("SATURO");


                            if (objCopertura.containsADSL)
                            {
                                objCopertura.maxVelocitaADSL = objResponseCopertura.VelocitaADSL != "" ? Convert.ToDouble(objResponseCopertura.VelocitaADSL) : 0;
                                objCopertura.DistanzaADSL = objResponseCopertura.distanza_bts_asimm_eth != "" ? Convert.ToDouble(objResponseCopertura.distanza_bts_asimm_eth) : 0;
                                objCopertura.copertura_bts_asimm_eth = "Attiva";
                                if (objResponseCopertura.copertura_bts_asimm_eth.ToUpper().Contains("SATURO"))
                                {
                                    objCopertura.copertura_bts_asimm_eth = "SATURO";
                                }

                                if (objCopertura.maxVelocitaADSL == 0)
                                {
                                    objCopertura.maxVelocitaADSL = 3;
                                }
                            }

                            // COMMENTATO IL 22/04/2022
                            //if (objCopertura.containsADSL && objCopertura.maxVelocitaADSL == 0)
                            //{
                            //    objCopertura.containsADSL = false;
                            //    objCopertura.copertura_bts_asimm_eth = "Non Attiva";
                            //}

                            //VDSL
                            objCopertura.containsVDSL = objResponseCopertura.copertura_bts_vula_nga.ToUpper() == "ATTIVO";
                            objCopertura.copertura_bts_vula_nga = objResponseCopertura.copertura_bts_vula_nga.ToUpper();

                            if (!objCopertura.containsVDSL) //IF PIANIFICATO 22/10/21
                            {
                                objCopertura.containsVDSL = objResponseCopertura.copertura_bts_vula_nga.ToUpper() == "PIANIFICATO";
                                objCopertura.bitcontainsVDSLPianificato = objResponseCopertura.copertura_bts_vula_nga.ToUpper() == "PIANIFICATO";
                            }

                            if (objCopertura.containsVDSL)
                            {
                                objCopertura.maxVelocitaVDSL = objResponseCopertura.VelocitaVDSL != "" ? Convert.ToDouble(objResponseCopertura.VelocitaVDSL) : 0;
                                objCopertura.DistanzaVDSL = objResponseCopertura.distanza_bts_vula_nga != "" ? Convert.ToDouble(objResponseCopertura.distanza_bts_vula_nga) : 0;
                                if (objCopertura.maxVelocitaVDSL == 0)
                                {
                                    objCopertura.maxVelocitaVDSL = 15;
                                }
                            }

                            // COMMENTATO IL 22/04/2022
                            //if (objCopertura.containsVDSL && objCopertura.maxVelocitaVDSL == 0)
                            //{
                            //    objCopertura.containsVDSL = false;
                            //    objCopertura.copertura_bts_vula_nga = "NON ATTIVO";
                            //}

                            //EVDSL
                            objCopertura.containsEVDSL = objResponseCopertura.copertura_evsdl_bts_vula_nga.ToUpper() == "ATTIVO";
                            objCopertura.copertura_evsdl_bts_vula_nga = objResponseCopertura.copertura_evsdl_bts_vula_nga.ToUpper();

                            if (!objCopertura.containsEVDSL) //IF PIANIFICATO 22/10/21
                            {
                                objCopertura.containsEVDSL = objResponseCopertura.copertura_evsdl_bts_vula_nga.ToUpper() == "PIANIFICATO";
                                objCopertura.bitcontainsEVDSLPianificato = objResponseCopertura.copertura_evsdl_bts_vula_nga.ToUpper() == "PIANIFICATO";
                            }

                            if (objCopertura.containsEVDSL)
                            {
                                objCopertura.maxVelocitaEVDSL = objResponseCopertura.VelocitaEVDSL != "" ? Convert.ToDouble(objResponseCopertura.VelocitaEVDSL) : 0;
                                if (objCopertura.maxVelocitaEVDSL == 0)
                                {
                                    objCopertura.maxVelocitaEVDSL = 30;
                                }
                            }

                            // COMMENTATO IL 22/04/2022
                            //if (objCopertura.containsEVDSL && objCopertura.maxVelocitaEVDSL == 0)
                            //{
                            //    objCopertura.containsEVDSL = false;
                            //    objCopertura.copertura_evsdl_bts_vula_nga = "NON ATTIVO";
                            //}

                            //FTTH
                            objCopertura.containsFTTH = objResponseCopertura.copertura_bts_nga_vula_ftth.ToUpper() == "ATTIVO";
                            objCopertura.copertura_bts_nga_vula_ftth = objResponseCopertura.copertura_bts_nga_vula_ftth.ToUpper();

                            if (!objCopertura.containsFTTH) //IF PIANIFICATO 22/10/21
                            {
                                objCopertura.containsFTTH = objResponseCopertura.copertura_bts_nga_vula_ftth.ToUpper().Contains("PIANI");
                                objCopertura.bitcontainsFTTHPianificato = objResponseCopertura.copertura_bts_nga_vula_ftth.ToUpper().Contains("PIANI");
                            }

                            if (objCopertura.containsFTTH)
                            {
                                objCopertura.maxVelocitaFtth = objResponseCopertura.VelocitaFTTH != "" ? Convert.ToDouble(objResponseCopertura.VelocitaFTTH) : 0;
                                if (objCopertura.maxVelocitaFtth == 0)
                                {
                                    objCopertura.maxVelocitaFtth = 100;
                                }
                            }

                            // COMMENTATO IL 22/04/2022
                            //if (objCopertura.containsFTTH && objCopertura.maxVelocitaFtth == 0)
                            //{
                            //    objCopertura.containsFTTH = false;
                            //    objCopertura.copertura_bts_nga_vula_ftth = "NON ATTIVO";
                            //}

                            //FIBRA OTTICA
                            objCopertura.containsFibraOttica = objResponseCopertura.copertura_circuiti_term_eth_fibra_ottica.ToUpper() == "SI";

                            //if (CodProd.Contains("DPRO") && !objCopertura.containsFibraOttica)
                            //{
                            //    objResponseCopertura.copertura_circuiti_term_eth_fibra_ottica = "SI";
                            //    objResponseCopertura.FasciaFibraOtticaInt = "0";
                            //    objCopertura.containsFibraOttica = true;
                            //}

                            objCopertura.FasciaFibraOtticaInt = 100;

                            if (objCopertura.containsFibraOttica)
                            {
                                objCopertura.FasciaFibraOtticaInt = objResponseCopertura.FasciaFibraOtticaInt != "" ? Convert.ToInt32(objResponseCopertura.FasciaFibraOtticaInt) : 0;
                                objCopertura.copertura_circuiti_term_eth_fibra_ottica = objResponseCopertura.copertura_circuiti_term_eth_fibra_ottica;

                            }
                            objCopertura.maxVelocitaFtth = objResponseCopertura.VelocitaFTTH != "" ? Convert.ToDouble(objResponseCopertura.VelocitaFTTH) : 0;

                            objCopertura.ibitCopertura_Fastweb_FTTH = objResponseCopertura.bitCopertura_Fastweb_FTTH != "" ? Convert.ToInt32(objResponseCopertura.bitCopertura_Fastweb_FTTH) : 0;

                            if (objCopertura.maxVelocitaFtth == 0 && objResponseCopertura.VelocitaFibraOttica != "")
                            {
                                objCopertura.maxVelocitaFtth = Convert.ToDouble(objResponseCopertura.VelocitaFibraOttica);
                            }



                            objCopertura.MiniDSLAM = objResponseCopertura.ULLFastwebADSLMiniDSLAM != "" ? Convert.ToInt32(objResponseCopertura.ULLFastwebADSLMiniDSLAM) : 0;
                            objCopertura.Copertura_Fastweb_ADSL = objResponseCopertura.ULLFastwebADSL != "" ? Convert.ToInt32(objResponseCopertura.ULLFastwebADSL) : 0;
                            objCopertura.Copertura_Fastweb_FTTCAB = objResponseCopertura.ULLFastwebFTTCab != "" ? Convert.ToInt32(objResponseCopertura.ULLFastwebFTTCab) : 0;
                            objCopertura.Copertura_Fastweb_FTTCAB_VULA = objResponseCopertura.FastwebVULA;
                            objCopertura.Copertura_Fastweb_GPON = objResponseCopertura.FastwebGPON;
                            objCopertura.sGPONseamless = objResponseCopertura.FastwebGPONseamless;

                            if (objCopertura.copertura_evsdl_bts_vula_nga == "ATTIVO" && objCopertura.DistanzaVDSL > 230 && objCopertura.Copertura_Fastweb_FTTCAB == 1)
                            {
                                //objCopertura.Copertura_Fastweb_FTTCAB = 0;
                                objCopertura.copertura_evsdl_bts_vula_nga = "NON ATTIVO";
                                objCopertura.containsEVDSL = false;
                            } else if (objCopertura.copertura_evsdl_bts_vula_nga == "ATTIVO" && objCopertura.DistanzaVDSL > 230 && objCopertura.Copertura_Fastweb_FTTCAB_VULA == "SI")
                            {
                                //objCopertura.Copertura_Fastweb_FTTCAB = 0;
                                objCopertura.copertura_evsdl_bts_vula_nga = "NON ATTIVO";
                                objCopertura.containsEVDSL = false;
                            }

                            objCopertura.clli_centrale_olt_bts_vula_nga = objResponseCopertura.clli_centrale_olt_bts_vula_nga;

                            //OPENFIBER
                            objCopertura.OpenFiber = objResponseCopertura.OpenFiber;
                            objCopertura.ComuneOpenFiber = objResponseCopertura.ComuneOpenFiber;
                            objCopertura.STATO_BUILDING = objResponseCopertura.STATO_BUILDING;
                            objCopertura.STATO_SCALA_PALAZZINA = objResponseCopertura.STATO_SCALA_PALAZZINA;
                            objCopertura.AreaBiancaOpen = objResponseCopertura.AreaBianca;


                            if (objCopertura.OpenFiber == "SI")
                            {
                                objCopertura.OpenFiber_POP = objResponseCopertura.POP;
                                if (objCopertura.AreaBiancaOpen != "" && objCopertura.AreaBiancaOpen == "SI")
                                {
                                    if (objResponseCopertura.STATO_BUILDING == "202" || objResponseCopertura.STATO_SCALA_PALAZZINA == "202"
                                        || objResponseCopertura.STATO_BUILDING == "205" || objResponseCopertura.STATO_SCALA_PALAZZINA == "205")
                                    {
                                        objCopertura.OpenFiber_ValoreCompleto = "SI2_" + objResponseCopertura.STATO_BUILDING + "_" + objResponseCopertura.STATO_SCALA_PALAZZINA;
                                        objCopertura.maxVelocitaFWA = 30;
                                        objCopertura.OpenFiber_FWA = "SI";
                                    } else if (objResponseCopertura.STATO_BUILDING == "110" || objResponseCopertura.STATO_SCALA_PALAZZINA == "110"
                                          || objResponseCopertura.STATO_BUILDING == "104" || objResponseCopertura.STATO_SCALA_PALAZZINA == "104"
                                          || objResponseCopertura.STATO_BUILDING == "102" || objResponseCopertura.STATO_SCALA_PALAZZINA == "102"
                                          || objResponseCopertura.STATO_BUILDING == "602" || objResponseCopertura.STATO_SCALA_PALAZZINA == "602" // in prod su solr dal 01/02/2025 
                                          || objResponseCopertura.STATO_BUILDING == "105" || objResponseCopertura.STATO_SCALA_PALAZZINA == "105"
                                          || objResponseCopertura.STATO_BUILDING == "106" || objResponseCopertura.STATO_SCALA_PALAZZINA == "106")
                                    {
                                        objCopertura.OpenFiber_ValoreCompleto = "SI2_" + objResponseCopertura.STATO_BUILDING + "_" + objResponseCopertura.STATO_SCALA_PALAZZINA;
                                        objCopertura.maxVelocitaFtth = 1000;
                                    } else
                                    {
                                        objCopertura.OpenFiber = "NO";
                                    }
                                } else
                                {
                                    if (objResponseCopertura.STATO_BUILDING == "110" || objResponseCopertura.STATO_SCALA_PALAZZINA == "110"
                                        || objResponseCopertura.STATO_BUILDING == "104" || objResponseCopertura.STATO_SCALA_PALAZZINA == "104"
                                        || objResponseCopertura.STATO_BUILDING == "105" || objResponseCopertura.STATO_SCALA_PALAZZINA == "105" // indicazioni silvia 09/12/2024
                                        || objResponseCopertura.STATO_BUILDING == "102" || objResponseCopertura.STATO_SCALA_PALAZZINA == "102"
                                        || objResponseCopertura.STATO_BUILDING == "602" || objResponseCopertura.STATO_SCALA_PALAZZINA == "602" // in prod su solr dal 01/02/2025 
                                        )
                                    {
                                        objCopertura.OpenFiber_ValoreCompleto = "SI1_" + objResponseCopertura.STATO_BUILDING + "_" + objResponseCopertura.STATO_SCALA_PALAZZINA;
                                        objCopertura.maxVelocitaFtth = 1000;
                                    } else if (objResponseCopertura.STATO_BUILDING == "101" || objResponseCopertura.STATO_SCALA_PALAZZINA == "101"
                                          //|| objResponseCopertura.STATO_BUILDING == "105" || objResponseCopertura.STATO_SCALA_PALAZZINA == "105" // indicazioni silvia 09/12/2024
                                          || objResponseCopertura.STATO_BUILDING == "106" || objResponseCopertura.STATO_SCALA_PALAZZINA == "106"
                                          || objResponseCopertura.STATO_BUILDING == "107" || objResponseCopertura.STATO_SCALA_PALAZZINA == "107")
                                    {
                                        //PIANIFICATO
                                        objCopertura.OpenFiber_ValoreCompleto = "SI1_" + objResponseCopertura.STATO_BUILDING + "_" + objResponseCopertura.STATO_SCALA_PALAZZINA;
                                        objCopertura.maxVelocitaFtth = 1000;
                                        objCopertura.bitcontainsOpenFiberPianificato = true;
                                    } else
                                    {
                                        objCopertura.OpenFiber = "NO";
                                        objCopertura.OpenFiber_ValoreCompleto = "";
                                    }
                                }

                                objCopertura.RemapOF = objResponseCopertura.RemapOF;
                                objCopertura.RemapOFComune = objResponseCopertura.RemapOFComune;
                                objCopertura.RemapOFIndirizzo = objResponseCopertura.RemapOFIndirizzo;
                                objCopertura.RemapOFParticella = objResponseCopertura.RemapOFParticella;

                                objCopertura.easydelivery = ComuneEasyDelivery(objCopertura.ComuneIN);
                            }

                            objCopertura.Copertura_FWA = objResponseCopertura.Copertura_FWA;
                            objCopertura.Copertura_WILL = objResponseCopertura.Copertura_WILL;

                            objCopertura.FibreConnect = objResponseCopertura.FibreConnect;
                            //if (objCopertura.NumRisposte > 0 && CodProd.ToUpper().Contains("PLUS") && objCopertura.ComuneOUT.ToUpper() == "VITERBO")
                            //{
                            //    objCopertura.OpenFiber = "SI";
                            //    objResponseCopertura.MaxVelocitaCopertura = "1000";
                            //    objCopertura.maxVelocitaFtth = 1000;
                            //}

                            //Session["ObjCopertura"] = objCopertura;

                            if (objCopertura.ComuneOUT != "")
                            {
                                objCopertura.ProvinciaOUT = Datifromcomune(objCopertura.ComuneOUT, "PROVINCIA");
                                objCopertura.CapOUT = Datifromcomune(objCopertura.ComuneOUT, "CAP");
                            }

                        }
                    }
                }

            } catch (Exception ex)
            {
                SendSYSAdmin("Catch Chiamata API Copertura.Beactive", "Url Copertura: " + sUrl_API + " -- \n \n" + ex.Message.ToString());
                objCopertura.Result = "KO";

            }

            return objCopertura;
        }

        public static ObjCopertura FunctionAPI_VerificaCopertura_Wireless(string Comune, string Indirizzo, string Civico, string latitudine = "0", string longitudine = "0")
        {
            ObjCopertura objCopertura = new ObjCopertura();

            objCopertura.ComuneIN = Comune.Trim();
            objCopertura.IndirizzoIN = Indirizzo.Trim();
            objCopertura.CivicoIN = Civico.Trim();
            objCopertura.NumRisposte = 0;

            string sUrl_API = "https://copertura.beactive.it/api/CoperturaWireless/?type=json&" +
                "comune=" + objCopertura.ComuneIN +
                "&indirizzo=" + objCopertura.IndirizzoIN +
                "&civico=" + objCopertura.CivicoIN +
                "&latitude=" + latitudine +
                "&longitude=" + longitudine;

            WebRequest requestDati = WebRequest.Create(sUrl_API);
            requestDati.Method = "GET";
            requestDati.ContentType = "application/json; charset=utf-8";
            string responseContentDati = null;



            try
            {
                using (WebResponse responseDati = requestDati.GetResponse())
                {
                    using (Stream streamDati = responseDati.GetResponseStream())
                    {
                        using (StreamReader srDati = new StreamReader(streamDati))
                        {
                            responseContentDati = srDati.ReadToEnd();



                            CoperturaWireless objResponseCopertura = JsonConvert.DeserializeObject<CoperturaWireless>(responseContentDati);

                            if (objResponseCopertura.Result == "OK" && objResponseCopertura.DescResult == "")
                            {
                                objCopertura.NumRisposte = 1;
                            }

                            objCopertura.ComuneOUT = objResponseCopertura.ComuneOUT;
                            objCopertura.IndirizzoOUT = objResponseCopertura.ParticellaOUT + " " + objResponseCopertura.IndirizzoOUT;
                            objCopertura.CivicoOUT = objResponseCopertura.CivicoOUT;
                            objCopertura.ParticellaOUT = objResponseCopertura.ParticellaOUT;

                            if (objCopertura.ComuneOUT != "")
                            {
                                objCopertura.CapOUT = Datifromcomune(objCopertura.ComuneOUT, "CAP");
                                objCopertura.ProvinciaOUT = Datifromcomune(objCopertura.ComuneOUT, "PROVINCIA");
                            }

                            objCopertura.eolocoveredstring = objResponseCopertura.eolocoveredstring; // SI o NO
                            objCopertura.eolocovered30string = objResponseCopertura.eolocovered30string; // SI o NO
                            objCopertura.eolocovered100string = objResponseCopertura.eolocovered100string; // SI o NO
                            objCopertura.eolocovered200string = objResponseCopertura.eolocovered200string; // SI o NO
                            //objCopertura.eolocovered300string = objResponseCopertura.eolocovered300string; // SI o NO

                            //if (objCopertura.eolocoveredstring == "SI" ) {
                            //    objCopertura.maxVelocitaFWA = 30;
                            //}
                            if (objCopertura.eolocovered30string == "SI")
                            {
                                objCopertura.maxVelocitaFWA = 30;
                            }
                            if (objCopertura.eolocovered100string == "SI")
                            {
                                objCopertura.maxVelocitaFWA = 100;
                            }
                            if (objCopertura.eolocovered200string == "SI")
                            {
                                objCopertura.maxVelocitaFWA = 200;
                            }
                            //if ( objCopertura.eolocovered300string == "SI" ) {
                            //    objCopertura.maxVelocitaFWA = 300;
                            //}

                            if (objCopertura.eolocoveredstring == "NO")
                            {
                                objCopertura.NumRisposte = 0;
                            }
                        }
                    }
                }

            } catch (Exception ex)
            {
                objCopertura.NumRisposte = 999;
                SendSYSAdmin("Catch Chiamata API CoperturaWireless", "Url Copertura: " + sUrl_API + "; \n \n" + ex.Message.ToString());


            }


            return objCopertura;
        }



        public static DataTable GetProdotti_FromCopertura(ObjProdottiFromCoperturaIN ObjProdotto)
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {

                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_ProdottiFromCopertura @sTipoProdotto,@sTipoListino,@sTipoClientela,@sCodiceProdotto,@sSottoCodice," +
                        "@iByPassCopertura,@ibitCopertura_Fastweb_ADSL,@ibitCopertura_Fastweb_FTTCAB,@ibitCopertura_Fastweb_FTTH,@ibitMiniDSLAM,@sVULA,@sGPON,@sOpenFiber," +
                        "@sComune,@mdownstream_bts_6db_asimm_eth,@mdownstream_bts_12db_asimm_eth,@mdownstream_bts_vula_nga,@mdownstream_evsdl_bts_vula_nga," +
                        "@ifascia_circuiti_term_eth_fibra_ottica,@scopertura_bts_vula_nga,@scopertura_bts_nga_vula_ftth,	" +
                        "@scopertura_bts_asimm_eth,@scopertura_evsdl_bts_vula_nga,@scopertura_circuiti_term_eth_fibra_ottica,@iLineaNaked,@scopertura_bts_simm_eth,@sGPONseamless,@sCLLICentraleOLT ,@sCopertura_FibreConnect  ";
                    cmd.Connection = con;
                    con.Open();

                    //Workaround per aree bianche
                    HttpContext.Current.Session["CodiceProdottoCorretto"] = "";
                    if (ObjProdotto.sOpenFiber.StartsWith("SI") && (ObjProdotto.sTipoClientela == "5" || ObjProdotto.sTipoClientela == "4"))
                    {
                        ObjProdotto.sOpenFiber = ComuneEasyDelivery(ObjProdotto.sComune)
                            ? "SI2_" + ObjProdotto.sOpenFiber.Split(new[] { '_' }, 2)[1]
                            : "SI1_" + ObjProdotto.sOpenFiber.Split(new[] { '_' }, 2)[1];
                        HttpContext.Current.Session["CodiceProdottoCorretto"] = ObjProdotto.sOpenFiber;
                    }

                    cmd.Parameters.Add("@sTipoProdotto", SqlDbType.VarChar);
                    cmd.Parameters["@sTipoProdotto"].Value = ObjProdotto.sTipoProdotto;
                    cmd.Parameters.Add("@sTipoListino", SqlDbType.VarChar);
                    cmd.Parameters["@sTipoListino"].Value = ObjProdotto.sTipoListino;
                    cmd.Parameters.Add("@sTipoClientela", SqlDbType.VarChar);
                    cmd.Parameters["@sTipoClientela"].Value = ObjProdotto.sTipoClientela;
                    cmd.Parameters.Add("@sCodiceProdotto", SqlDbType.VarChar);
                    cmd.Parameters["@sCodiceProdotto"].Value = ObjProdotto.sCodiceProdotto;
                    cmd.Parameters.Add("@sSottoCodice", SqlDbType.VarChar);
                    cmd.Parameters["@sSottoCodice"].Value = ObjProdotto.sSottoCodice;
                    cmd.Parameters.Add("@iByPassCopertura", SqlDbType.Int);
                    cmd.Parameters["@iByPassCopertura"].Value = ObjProdotto.iByPassCopertura;
                    cmd.Parameters.Add("@ibitCopertura_Fastweb_ADSL", SqlDbType.Int);
                    cmd.Parameters["@ibitCopertura_Fastweb_ADSL"].Value = ObjProdotto.ibitCopertura_Fastweb_ADSL;
                    cmd.Parameters.Add("@ibitCopertura_Fastweb_FTTCAB", SqlDbType.Int);
                    cmd.Parameters["@ibitCopertura_Fastweb_FTTCAB"].Value = ObjProdotto.ibitCopertura_Fastweb_FTTCAB;
                    cmd.Parameters.Add("@ibitCopertura_Fastweb_FTTH", SqlDbType.Int);
                    cmd.Parameters["@ibitCopertura_Fastweb_FTTH"].Value = ObjProdotto.ibitCopertura_Fastweb_FTTH;
                    cmd.Parameters.Add("@ibitMiniDSLAM", SqlDbType.Int);
                    cmd.Parameters["@ibitMiniDSLAM"].Value = ObjProdotto.ibitMiniDSLAM;
                    cmd.Parameters.Add("@sVULA", SqlDbType.VarChar);
                    cmd.Parameters["@sVULA"].Value = ObjProdotto.sVULA;
                    cmd.Parameters.Add("@sGPON", SqlDbType.VarChar);
                    cmd.Parameters["@sGPON"].Value = ObjProdotto.sGPON;
                    cmd.Parameters.Add("@sOpenFiber", SqlDbType.VarChar);
                    cmd.Parameters["@sOpenFiber"].Value = ObjProdotto.sOpenFiber;
                    cmd.Parameters.Add("@sComune", SqlDbType.VarChar);
                    cmd.Parameters["@sComune"].Value = ObjProdotto.sComune;
                    cmd.Parameters.Add("@mdownstream_bts_6db_asimm_eth", SqlDbType.Money);
                    cmd.Parameters["@mdownstream_bts_6db_asimm_eth"].Value = ObjProdotto.mdownstream_bts_6db_asimm_eth;
                    cmd.Parameters.Add("@mdownstream_bts_12db_asimm_eth", SqlDbType.Money);
                    cmd.Parameters["@mdownstream_bts_12db_asimm_eth"].Value = ObjProdotto.mdownstream_bts_12db_asimm_eth;
                    cmd.Parameters.Add("@mdownstream_bts_vula_nga", SqlDbType.Money);
                    cmd.Parameters["@mdownstream_bts_vula_nga"].Value = ObjProdotto.mdownstream_bts_vula_nga;
                    cmd.Parameters.Add("@mdownstream_evsdl_bts_vula_nga", SqlDbType.Money);
                    cmd.Parameters["@mdownstream_evsdl_bts_vula_nga"].Value = ObjProdotto.mdownstream_evsdl_bts_vula_nga;
                    cmd.Parameters.Add("@ifascia_circuiti_term_eth_fibra_ottica", SqlDbType.Int);
                    cmd.Parameters["@ifascia_circuiti_term_eth_fibra_ottica"].Value = ObjProdotto.ifascia_circuiti_term_eth_fibra_ottica;
                    cmd.Parameters.Add("@scopertura_bts_vula_nga", SqlDbType.VarChar);
                    cmd.Parameters["@scopertura_bts_vula_nga"].Value = ObjProdotto.scopertura_bts_vula_nga;
                    cmd.Parameters.Add("@scopertura_bts_nga_vula_ftth", SqlDbType.VarChar);
                    cmd.Parameters["@scopertura_bts_nga_vula_ftth"].Value = ObjProdotto.scopertura_bts_nga_vula_ftth;
                    cmd.Parameters.Add("@scopertura_bts_asimm_eth", SqlDbType.VarChar);
                    cmd.Parameters["@scopertura_bts_asimm_eth"].Value = ObjProdotto.scopertura_bts_asimm_eth;
                    cmd.Parameters.Add("@scopertura_evsdl_bts_vula_nga", SqlDbType.VarChar);
                    cmd.Parameters["@scopertura_evsdl_bts_vula_nga"].Value = ObjProdotto.scopertura_evsdl_bts_vula_nga;
                    cmd.Parameters.Add("@scopertura_circuiti_term_eth_fibra_ottica", SqlDbType.VarChar);
                    cmd.Parameters["@scopertura_circuiti_term_eth_fibra_ottica"].Value = ObjProdotto.scopertura_circuiti_term_eth_fibra_ottica;
                    cmd.Parameters.Add("@iLineaNaked", SqlDbType.Int);
                    cmd.Parameters["@iLineaNaked"].Value = ObjProdotto.iLineaNaked;
                    cmd.Parameters.Add("@scopertura_bts_simm_eth", SqlDbType.VarChar);
                    cmd.Parameters["@scopertura_bts_simm_eth"].Value = ObjProdotto.scopertura_bts_simm_eth;
                    cmd.Parameters.Add("@sGPONseamless", SqlDbType.VarChar);
                    cmd.Parameters["@sGPONseamless"].Value = ObjProdotto.sGPONseamless;

                    cmd.Parameters.Add("@sCLLICentraleOLT", SqlDbType.VarChar);
                    cmd.Parameters["@sCLLICentraleOLT"].Value = ObjProdotto.scopertura_bts_olt_nga;
                    cmd.Parameters.Add("@sCopertura_FibreConnect", SqlDbType.VarChar);
                    cmd.Parameters["@sCopertura_FibreConnect"].Value = ObjProdotto.FibreConnect;

                    try
                    {

                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);


                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch inc_utility EXEC spWEB_ProdottiFromCopertura", ex.Message.ToString() + " " + ObjProdotto.sCodiceProdotto);
                    }
                }
            }


            return dt;
        }

        public static bool ComuneEasyDelivery(string sNomeComune)
        {
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "SelecT * from Wooowecomm.dbo.tblOpenFiber_CD_InPromo WHERE Comune = @sComune";
                    cmd.Connection = con;
                    con.Open();
                    cmd.Parameters.Add("@sComune", SqlDbType.VarChar, 100).Value = sNomeComune;
                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        var dt = new DataTable();
                        dt.Load(dr);

                        return dt.Rows.Count > 0;
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch inc_utility SelecT from tblOpenFiber_CD_InPromo", ex.Message.ToString());
                    }
                }
            }

            return false;
        }

        public static DataTable FunctionDatiProfilo(string sCodiceProdotto)
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC spWEB_Vox_DatiProfilo @sCodice";
                    cmd.Connection = con;
                    con.Open();
                    cmd.Parameters.Add("@sCodice", SqlDbType.VarChar);
                    cmd.Parameters["@sCodice"].Value = sCodiceProdotto;
                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);

                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch inc_utility EXEC spWEB_Vox_DatiProfilo", ex.Message.ToString());
                    }
                }
            }

            return dt;
        }

        public static DataTable FunctionDatiCliente(int RifCliente)
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_GetDatiCliente  @iRifCliente";
                    cmd.Connection = con;
                    con.Open();
                    cmd.Parameters.Add("@iRifCliente", SqlDbType.Int);
                    cmd.Parameters["@iRifCliente"].Value = RifCliente;



                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);

                        con.Close();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch inc_utility EXEC spWEB_GetDatiCliente", ex.Message.ToString());
                    }
                }
            }

            return dt;
        }

        public static DataTable FunctionGetApparati(int RifListinoCPE, string CodiceProdotto, int sCodProdMobileBundle, int RifProdottoADSL, int CanaliRichiesti, int RifIP, int iContaISDN, int iServiziABordo, string sTipoClientela)
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Prodotto_CPE_NEW @iRifListinoCPE,@sCodProd,@sCodProdMobileBundle,@iRifProdottoADSL,@iNUmeroCanaliVOIP,@iNumeroISDN,@iRifIP,@iServiziABordo,@sTipoClientela";

                    cmd.Connection = con;
                    con.Open();
                    cmd.Parameters.Add("@iRifListinoCPE", SqlDbType.Int);
                    cmd.Parameters["@iRifListinoCPE"].Value = RifListinoCPE;
                    cmd.Parameters.Add("@sCodProd", SqlDbType.VarChar);
                    cmd.Parameters["@sCodProd"].Value = CodiceProdotto;
                    cmd.Parameters.Add("@sCodProdMobileBundle", SqlDbType.Int);
                    cmd.Parameters["@sCodProdMobileBundle"].Value = sCodProdMobileBundle;
                    cmd.Parameters.Add("@iRifProdottoADSL", SqlDbType.Int);
                    cmd.Parameters["@iRifProdottoADSL"].Value = RifProdottoADSL;
                    cmd.Parameters.Add("@iNUmeroCanaliVOIP", SqlDbType.Int);
                    cmd.Parameters["@iNUmeroCanaliVOIP"].Value = CanaliRichiesti;
                    cmd.Parameters.Add("@iNumeroISDN", SqlDbType.Int);
                    cmd.Parameters["@iNumeroISDN"].Value = iContaISDN;
                    cmd.Parameters.Add("@iRifIP", SqlDbType.Int);
                    cmd.Parameters["@iRifIP"].Value = RifIP;

                    cmd.Parameters.Add("@iServiziABordo", SqlDbType.Int);
                    cmd.Parameters["@iServiziABordo"].Value = iServiziABordo;

                    cmd.Parameters.Add("@sTipoClientela", SqlDbType.VarChar);
                    cmd.Parameters["@sTipoClientela"].Value = sTipoClientela;

                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);

                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch inc_utility EXEC spWEB_Prodotto_CPE_NEW", ex.Message.ToString());
                    }
                }
            }

            return dt;
        }

        public static DataTable FunctionGetPagamenti(string CodiceProdotto)
        {
            DataTable dt = new DataTable();
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Prodotto_MetodiPagamento @sCopdProdVox ";
                    cmd.Connection = con;
                    con.Open();
                    cmd.Parameters.Add("@sCopdProdVox ", SqlDbType.VarChar, 50);
                    cmd.Parameters["@sCopdProdVox "].Value = CodiceProdotto;



                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);
                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch inc_utility EXEC spWEB_Prodotto_MetodiPagamento", ex.Message.ToString());
                    }
                }
            }

            return dt;
        }

        public static DataTable FunctionGetPagamenti_WORK(string CodiceProdotto)
        {
            DataTable dt = new DataTable();
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "SELECT\r\n\t\tID,\r\n\t\tCASE WHEN ID = 10 THEN 'SDD/RID' ELSE Pagamento END AS Pagamento,\r\n\t\tCASE WHEN ID = 2 THEN 1 ELSE 0 END AS Anticipato,\r\n\t\t'' AS Descrizione,\r\n\t\t0 AS AumentoFuoriPromoII,\r\n\t\t0 AS AttivazioneFuoriPromoII,\r\n\t\tCASE WHEN ID = 10 THEN 1 ELSE 0 END AS selected\r\n\tFROM\r\n\t\ttblPagamenti P\r\n\tWHERE\r\n\t\tID IN (1,10,2,18)";
                    cmd.Connection = con;
                    con.Open();




                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);
                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch inc_utility EXEC spWEB_Prodotto_MetodiPagamento", ex.Message.ToString());
                    }
                }
            }

            return dt;
        }

        public static int FunctionInserisciCliWork(ObjCliWorkIN objCli, ref int NewWorkID)
        {
            int RetVal = 11048;

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Ordini_Vox_PreparaListaCLI @sPrefisso,@sTipoFonia,@iNumeroCanali,@iFax,@iGNR,@sCodiceMigrazione,@sNumeroDaPortare,@sNumeroAggiuntivo1,@sNumeroAggiuntivo2,@sNumeroAggiuntivo3,@sNumeroAggiuntivo4,@sNumeroAggiuntivo5,@sNumeroAggiuntivo6,@sNumeroAggiuntivo7,@iFaxNumeroAggiuntivo1,@iFaxNumeroAggiuntivo2,@iFaxNumeroAggiuntivo3,@iFaxNumeroAggiuntivo4,@iFaxNumeroAggiuntivo5,@iFaxNumeroAggiuntivo6,@iFaxNumeroAggiuntivo7,@iWorkID,@iNewWorkID  OUT,@iRetVal OUT ";


                    cmd.Connection = con;
                    con.Open();

                    cmd.Parameters.Add("@iWorkID", SqlDbType.Int);
                    cmd.Parameters["@iWorkID"].Value = objCli.iWorkID;

                    cmd.Parameters.Add("@sPrefisso", SqlDbType.VarChar);
                    cmd.Parameters["@sPrefisso"].Value = objCli.sPrefisso;

                    cmd.Parameters.Add("@sTipoFonia", SqlDbType.VarChar);
                    cmd.Parameters["@sTipoFonia"].Value = objCli.sTipoFonia;

                    cmd.Parameters.Add("@iNumeroCanali", SqlDbType.Int);
                    cmd.Parameters["@iNumeroCanali"].Value = objCli.iNumeroCanali;

                    cmd.Parameters.Add("@iFax", SqlDbType.Int);
                    cmd.Parameters["@iFax"].Value = objCli.iFax;

                    cmd.Parameters.Add("@iGNR", SqlDbType.Int);
                    cmd.Parameters["@iGNR"].Value = objCli.iGNR;

                    cmd.Parameters.Add("@sCodiceMigrazione", SqlDbType.VarChar);
                    cmd.Parameters["@sCodiceMigrazione"].Value = objCli.sCodiceMigrazione;

                    cmd.Parameters.Add("@sNumeroDaPortare", SqlDbType.VarChar);
                    cmd.Parameters["@sNumeroDaPortare"].Value = objCli.sNumeroDaPortare;

                    cmd.Parameters.Add("@sNumeroAggiuntivo1", SqlDbType.VarChar);
                    cmd.Parameters["@sNumeroAggiuntivo1"].Value = objCli.sNumeroAggiuntivo1;
                    cmd.Parameters.Add("@sNumeroAggiuntivo2", SqlDbType.VarChar);
                    cmd.Parameters["@sNumeroAggiuntivo2"].Value = objCli.sNumeroAggiuntivo2;
                    cmd.Parameters.Add("@sNumeroAggiuntivo3", SqlDbType.VarChar);
                    cmd.Parameters["@sNumeroAggiuntivo3"].Value = objCli.sNumeroAggiuntivo3;
                    cmd.Parameters.Add("@sNumeroAggiuntivo4", SqlDbType.VarChar);
                    cmd.Parameters["@sNumeroAggiuntivo4"].Value = objCli.sNumeroAggiuntivo4;
                    cmd.Parameters.Add("@sNumeroAggiuntivo5", SqlDbType.VarChar);
                    cmd.Parameters["@sNumeroAggiuntivo5"].Value = objCli.sNumeroAggiuntivo5;
                    cmd.Parameters.Add("@sNumeroAggiuntivo6", SqlDbType.VarChar);
                    cmd.Parameters["@sNumeroAggiuntivo6"].Value = objCli.sNumeroAggiuntivo6;
                    cmd.Parameters.Add("@sNumeroAggiuntivo7", SqlDbType.VarChar);
                    cmd.Parameters["@sNumeroAggiuntivo7"].Value = objCli.sNumeroAggiuntivo7;

                    cmd.Parameters.Add("@iFaxNumeroAggiuntivo1", SqlDbType.Int);
                    cmd.Parameters["@iFaxNumeroAggiuntivo1"].Value = objCli.iFaxNumeroAggiuntivo1;
                    cmd.Parameters.Add("@iFaxNumeroAggiuntivo2", SqlDbType.Int);
                    cmd.Parameters["@iFaxNumeroAggiuntivo2"].Value = objCli.iFaxNumeroAggiuntivo2;
                    cmd.Parameters.Add("@iFaxNumeroAggiuntivo3", SqlDbType.Int);
                    cmd.Parameters["@iFaxNumeroAggiuntivo3"].Value = objCli.iFaxNumeroAggiuntivo3;
                    cmd.Parameters.Add("@iFaxNumeroAggiuntivo4", SqlDbType.Int);
                    cmd.Parameters["@iFaxNumeroAggiuntivo4"].Value = objCli.iFaxNumeroAggiuntivo4;
                    cmd.Parameters.Add("@iFaxNumeroAggiuntivo5", SqlDbType.Int);
                    cmd.Parameters["@iFaxNumeroAggiuntivo5"].Value = objCli.iFaxNumeroAggiuntivo5;
                    cmd.Parameters.Add("@iFaxNumeroAggiuntivo6", SqlDbType.Int);
                    cmd.Parameters["@iFaxNumeroAggiuntivo6"].Value = objCli.iFaxNumeroAggiuntivo6;
                    cmd.Parameters.Add("@iFaxNumeroAggiuntivo7", SqlDbType.Int);
                    cmd.Parameters["@iFaxNumeroAggiuntivo7"].Value = objCli.iFaxNumeroAggiuntivo7;

                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;
                    SqlParameter iNewWorkID = cmd.Parameters.Add("@iNewWorkID", SqlDbType.Int);
                    iNewWorkID.Direction = ParameterDirection.Output;
                    try
                    {
                        cmd.ExecuteNonQuery();

                        RetVal = Convert.ToInt32(iRetVal.Value);

                        if (iRetVal.Value.ToString() == "0")
                        {
                            NewWorkID = Convert.ToInt32(iNewWorkID.Value);
                        }

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch EXEC spWEB_Ordini_Vox_PreparaListaCLI", ex.Message.ToString());
                    }



                }
            }

            return RetVal;
        }

        public static DataTable FunctionTuttiPrefissi()
        {
            DataTable dt = new DataTable();
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "SELECT DISTINCT prefisso,Comune FROM CommonData.dbo.tblComuni_prefissi order by Comune";
                    cmd.Connection = con;
                    con.Open();



                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);
                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch Select tutti i prefissi", ex.Message.ToString());
                    }



                }
            }
            return dt;
        }

        public static DataTable FunctionPrefissiCap(string CAPIndirizzo)
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "SELECT DISTINCT Prefisso FROM CommonData.dbo.tblComuni_prefissi WHERE Cap = @CapIndirizzo AND ISNULL( Prefisso, '' ) <> ''";
                    cmd.Parameters.Add("@CapIndirizzo", SqlDbType.VarChar, 5);
                    cmd.Parameters["@CapIndirizzo"].Value = CAPIndirizzo;
                    cmd.Connection = con;
                    con.Open();





                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);

                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch Select Prefisso da CAP", ex.Message.ToString());
                    }


                }
            }
            return dt;
        }

        public static void FunctionProceduraSSO_NuovaIscrizione(ObjSSO objSSO, ref int RetVal, ref int RifCliente)
        {


            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();

                using (SqlCommand cmd = con.CreateCommand())
                {
                    SqlCommand sql = new SqlCommand("EXEC WooowEComm.dbo.spSSO_NuovaIscrizione @sNome,@sCognome,@sIndirizzo,@sCAP,@sCitta,@sProvincia,@sCodiceFiscale,@sRagioneSociale," +
                        "@sSedeLegaleIndirizzo,@sSedeLegaleCAP,@sSedeLegaleCitta,@sSedeLegaleProvincia,@sTelefono,@sEMail,@sProdotto,@sIPAddress,@sAccettazionePrivacy," +
                        "@TipoDocumento, @NumeroDocumento, @DataRilascioDocumento, @DataScadenzaDocumento, @EnteRilascioDocumento, @DataDiNascita, @ComuneDiNascita, @ProvinciaDiNascita," +
                        "@iRetVal OUT,@iID OUT,@UID OUT, @sPassWord OUT", con);
                    SqlDataAdapter sda = new SqlDataAdapter(sql);
                    sql.Parameters.Add("@sNome", SqlDbType.VarChar).Value = objSSO.sNome;
                    sql.Parameters.Add("@sCognome", SqlDbType.VarChar).Value = objSSO.sCognome;
                    sql.Parameters.Add("@sIndirizzo", SqlDbType.VarChar).Value = objSSO.sIndirizzo;
                    sql.Parameters.Add("@sCAP", SqlDbType.VarChar).Value = objSSO.sCAP;
                    sql.Parameters.Add("@sCitta", SqlDbType.VarChar).Value = objSSO.sCitta;
                    sql.Parameters.Add("@sProvincia", SqlDbType.VarChar).Value = objSSO.sProvincia;
                    sql.Parameters.Add("@sCodiceFiscale", SqlDbType.VarChar).Value = objSSO.sCodiceFiscale;
                    sql.Parameters.Add("@sRagioneSociale", SqlDbType.VarChar).Value = objSSO.sRagioneSociale;
                    sql.Parameters.Add("@sSedeLegaleIndirizzo", SqlDbType.VarChar).Value = objSSO.sSedeLegaleIndirizzo;
                    sql.Parameters.Add("@sSedeLegaleCAP", SqlDbType.VarChar).Value = objSSO.sSedeLegaleCAP;
                    sql.Parameters.Add("@sSedeLegaleCitta", SqlDbType.VarChar).Value = objSSO.sSedeLegaleCitta;
                    sql.Parameters.Add("@sSedeLegaleProvincia", SqlDbType.VarChar).Value = objSSO.sSedeLegaleProvincia;
                    sql.Parameters.Add("@sTelefono", SqlDbType.VarChar).Value = objSSO.sTelefono;
                    sql.Parameters.Add("@sEMail", SqlDbType.VarChar).Value = objSSO.sEMail;
                    sql.Parameters.Add("@sProdotto", SqlDbType.VarChar).Value = objSSO.sProdotto;
                    sql.Parameters.Add("@sIPAddress", SqlDbType.VarChar).Value = objSSO.sIPAddress;
                    sql.Parameters.Add("@sAccettazionePrivacy", SqlDbType.VarChar).Value = objSSO.sAccettazionePrivacy;

                    sql.Parameters.Add("@TipoDocumento", SqlDbType.VarChar).Value = objSSO.TipoDocumento;
                    sql.Parameters.Add("@NumeroDocumento", SqlDbType.VarChar).Value = objSSO.NumeroDocumento;

                    sql.Parameters.Add("@DataRilascioDocumento", SqlDbType.VarChar).Value = objSSO.DataRilascioDocumento;
                    sql.Parameters.Add("@DataScadenzaDocumento", SqlDbType.VarChar).Value = objSSO.DataScadenzaDocumento;

                    sql.Parameters.Add("@DataDiNascita", SqlDbType.DateTime).Value = DBNull.Value;

                    sql.Parameters.Add("@EnteRilascioDocumento", SqlDbType.VarChar).Value = objSSO.EnteRilascioDocumento;
                    sql.Parameters.Add("@ComuneDiNascita", SqlDbType.VarChar).Value = objSSO.ComuneDiNascita;
                    sql.Parameters.Add("@ProvinciaDiNascita", SqlDbType.VarChar).Value = objSSO.ProvinciaDiNascita;


                    SqlParameter iRetVal = sql.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;
                    SqlParameter iID = sql.Parameters.Add("@iID", SqlDbType.Int);
                    iID.Direction = ParameterDirection.Output;
                    SqlParameter UID = sql.Parameters.Add("@UID", SqlDbType.VarChar, 50);//SqlDbType.UniqueIdentifier);
                    UID.Direction = ParameterDirection.Output;
                    SqlParameter sPassWord = sql.Parameters.Add("@sPassWord", SqlDbType.VarChar, 50);//SqlDbType.UniqueIdentifier);
                    sPassWord.Direction = ParameterDirection.Output;

                    try
                    {
                        sql.ExecuteNonQuery();

                        RetVal = (int)iRetVal.Value;

                        if (RetVal == 0)
                        {
                            RifCliente = (int)iID.Value;
                        }


                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch EXEC spSSO_NuovaIscrizione incutility", ex.Message.ToString());
                        RetVal = 1;
                    }

                }
            }
        }

        public static void FunctionClientiAggiornaCampo(int rifCliente, string sCampo, string sValore)
        {

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Clienti_Aggiorna_Campo @iRifCliente,@sCampo,@sValore,@iRetVal OUT";
                    cmd.Parameters.Add("@iRifCliente", SqlDbType.Int);
                    cmd.Parameters["@iRifCliente"].Value = rifCliente;
                    cmd.Parameters.Add("@sCampo", SqlDbType.VarChar, 50);
                    cmd.Parameters["@sCampo"].Value = sCampo;
                    cmd.Parameters.Add("@sValore", SqlDbType.VarChar, 100);
                    cmd.Parameters["@sValore"].Value = sValore;

                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;

                    cmd.Connection = con;
                    con.Open();


                    try
                    {
                        cmd.ExecuteNonQuery();

                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch spWEB_Clienti_Aggiorna_Campo " + sCampo, ex.Message.ToString());
                    }


                }
            }
        }

        public static DataTable FunctionGetDownloadProdottoAdsl(int RifProdADSL)
        {
            DataTable dt = new DataTable();
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "SELECT PF.PiccoMbps  " +
                        "FROM WooowEComm.dbo.tblProdotti Prod " +
                        "INNER JOIN WooowEComm.dbo.tblProdotti_ADSL_MappingCodProdProfiloCarrier Map ON Map.CodProd = Prod.Codice " +
                        "INNER JOIN WooowEComm.dbo.tblADSL_ProfiliCarrier PF ON PF.IDProfiloADSL = Map.RifProfiloADSL AND Map.Carrier = PF.Carrier " +
                        "WHERE  Prod.ID = @ProdID";
                    cmd.Connection = con;

                    cmd.Parameters.Add("@ProdID", SqlDbType.Int);
                    cmd.Parameters["@ProdID"].Value = RifProdADSL;

                    con.Open();



                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);
                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch Select picco ", ex.Message.ToString());
                    }



                }
            }
            return dt;
        }

        public static string Datifromcomune(String Comune, String DatoIN)
        {
            // valori DatoIN : PROVINCIA|CAP
            String DatoOUT = "";

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "SELECT TOP 1 Provincia, REPLACE(CAP, 'x', '0') AS CAP from Commondata.dbo.tblComuni_Prefissi where Comune = @sComune";
                    cmd.Connection = con;
                    cmd.Parameters.Add("@sComune", SqlDbType.VarChar);
                    cmd.Parameters["@sComune"].Value = Comune;
                    con.Open();

                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();

                        while (dr.Read())
                        {
                            if (DatoIN == "PROVINCIA")
                            {
                                DatoOUT = dr["Provincia"].ToString();
                            }
                            if (DatoIN == "CAP")
                            {
                                DatoOUT = dr["CAP"].ToString();
                            }
                        }

                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch EXEC Datifromcomune", ex.Message.ToString());
                    }
                }
            }

            if (DatoOUT == "")
            {
                SendSYSAdmin("SYS Comune non trovato", "Campo " + DatoIN + " non trovato per il comune: " + Comune);
            }

            return DatoOUT;
        }

        public static void FunctionConfermaOrdine(ref ObjOrdineFinale objOrdine, ref int RetVal)
        {

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Ordini_CreaNuovo_Vox_Profilo " +
                        "@iClienteID,@iPagamentoID,@sCodRiv,@iProdottoVoxID,@sCodiceOffertaTrafficoStartup,@iWorkID_EMail," +
                        "@sPrefisso,@sNumero,@iRifTipoLinea,@iRifTipoPresa," +
                        "@sSedeIndirizzo,@sSedeCitta,@sSedeCAP,@sSedeProv,@sIntestatario," +
                        "@sPartitaIVA,@sCodiceFiscale,@sContatto,@sContattoRecapito,@bitFast,@iVDSL30,@iVDSL50,@iVDSL100," +
                        "@mImportoSetupII,@mCanoneAggiuntivoII,@iRifIPStatici,@sCodiceMigrazione," +
                        "@iListaDirectoryNumbersID,@iNumCLIAggiuntivi,@iVox_CLI_WorkID,@iCPEPrimariaID,@sPrefissoCLI," +
                        "@sSpedNome,@sSpedIndirizzo,@sSpedCitta,@sSpedCAP,@sSpedProv,@bitPagamVoxAnticipato,@iTipoPagamVoxDilazionato,@bitPagamTrafficoPrepagato,@iTipoPagamTrafficoPosticipato," +
                        "@iMetodoPagamentoCPE,@iCanaleDistribuzioneID,@iRifAzienda,@iNumeroCanali,@sTipoFonia,@sCarrier," +
                        "@sDownload_ADSL_MIN,@sDownload_ADSL_MAX,@sDownload_VDSL_MIN,@sDownload_VDSL_MAX," +
                        "@iCopertura_Fastweb_ADSL,@iCopertura_Fastweb_FTTCAB,@sEmail_rf_tecnico_voip,@sTelefono_rf_tecnico_voip," +
                        "@iRifOrdinePadre,@iRifProdottoADSLID,@sbyPassRecesso,@IDLineaDaMigrare,@iRifSottoscrizioneWLR,@sNumeroTC_migrazioneWLR,@iTipoMigrazione," +
                        "@iTotIVAEsclusa OUT,@iTotIVAInclusa OUT,@guidCodiceOrdine OUT,@iOrdineID OUT,@iRetVal OUT";
                    cmd.Connection = con;
                    con.Open();


                    cmd.Parameters.Add("@iClienteID", SqlDbType.Int); cmd.Parameters["@iClienteID"].Value = objOrdine.iClienteID;
                    cmd.Parameters.Add("@iPagamentoID", SqlDbType.Int); cmd.Parameters["@iPagamentoID"].Value = objOrdine.iPagamentoID;
                    cmd.Parameters.Add("@sCodRiv", SqlDbType.VarChar); cmd.Parameters["@sCodRiv"].Value = objOrdine.sCodRiv;
                    cmd.Parameters.Add("@iProdottoVoxID", SqlDbType.Int); cmd.Parameters["@iProdottoVoxID"].Value = objOrdine.iProdottoVoxID;
                    cmd.Parameters.Add("@sCodiceOffertaTrafficoStartup", SqlDbType.VarChar); cmd.Parameters["@sCodiceOffertaTrafficoStartup"].Value = objOrdine.sCodiceOffertaTrafficoStartup;
                    cmd.Parameters.Add("@iWorkID_EMail", SqlDbType.Int); cmd.Parameters["@iWorkID_EMail"].Value = objOrdine.iWorkID_EMail; // CAMPO UTILIZZATO PER INFORMAZIONI DELIVERY
                    cmd.Parameters.Add("@sPrefisso", SqlDbType.VarChar); cmd.Parameters["@sPrefisso"].Value = objOrdine.sPrefisso;
                    cmd.Parameters.Add("@sNumero", SqlDbType.VarChar); cmd.Parameters["@sNumero"].Value = objOrdine.sNumero;
                    cmd.Parameters.Add("@iRifTipoLinea", SqlDbType.Int); cmd.Parameters["@iRifTipoLinea"].Value = objOrdine.iRifTipoLinea;
                    cmd.Parameters.Add("@iRifTipoPresa", SqlDbType.Int); cmd.Parameters["@iRifTipoPresa"].Value = objOrdine.iRifTipoPresa;
                    cmd.Parameters.Add("@sSedeIndirizzo", SqlDbType.VarChar); cmd.Parameters["@sSedeIndirizzo"].Value = objOrdine.sSedeIndirizzo;
                    cmd.Parameters.Add("@sSedeCitta", SqlDbType.VarChar); cmd.Parameters["@sSedeCitta"].Value = objOrdine.sSedeCitta;
                    cmd.Parameters.Add("@sSedeCAP", SqlDbType.VarChar); cmd.Parameters["@sSedeCAP"].Value = objOrdine.sSedeCAP;
                    cmd.Parameters.Add("@sSedeProv", SqlDbType.VarChar); cmd.Parameters["@sSedeProv"].Value = objOrdine.sSedeProv;
                    cmd.Parameters.Add("@sIntestatario", SqlDbType.VarChar); cmd.Parameters["@sIntestatario"].Value = objOrdine.sIntestatario;
                    cmd.Parameters.Add("@sPartitaIVA", SqlDbType.VarChar); cmd.Parameters["@sPartitaIVA"].Value = objOrdine.sPartitaIVA;
                    cmd.Parameters.Add("@sCodiceFiscale", SqlDbType.VarChar); cmd.Parameters["@sCodiceFiscale"].Value = objOrdine.sCodiceFiscale;
                    cmd.Parameters.Add("@sContatto", SqlDbType.VarChar); cmd.Parameters["@sContatto"].Value = objOrdine.sContatto;
                    cmd.Parameters.Add("@sContattoRecapito", SqlDbType.VarChar); cmd.Parameters["@sContattoRecapito"].Value = objOrdine.sContattoRecapito;
                    cmd.Parameters.Add("@bitFast", SqlDbType.Int); cmd.Parameters["@bitFast"].Value = objOrdine.bitFast;
                    cmd.Parameters.Add("@iVDSL30", SqlDbType.Money); cmd.Parameters["@iVDSL30"].Value = objOrdine.iVDSL30;
                    cmd.Parameters.Add("@iVDSL50", SqlDbType.Money); cmd.Parameters["@iVDSL50"].Value = objOrdine.iVDSL50;
                    cmd.Parameters.Add("@iVDSL100", SqlDbType.Money); cmd.Parameters["@iVDSL100"].Value = objOrdine.iVDSL100;
                    cmd.Parameters.Add("@mImportoSetupII", SqlDbType.Money); cmd.Parameters["@mImportoSetupII"].Value = objOrdine.mImportoSetupII;
                    cmd.Parameters.Add("@mCanoneAggiuntivoII", SqlDbType.Money); cmd.Parameters["@mCanoneAggiuntivoII"].Value = objOrdine.mCanoneAggiuntivoII;
                    cmd.Parameters.Add("@iRifIPStatici", SqlDbType.Int); cmd.Parameters["@iRifIPStatici"].Value = objOrdine.iRifIPStatici;
                    cmd.Parameters.Add("@sCodiceMigrazione", SqlDbType.VarChar); cmd.Parameters["@sCodiceMigrazione"].Value = objOrdine.sCodiceMigrazione;
                    cmd.Parameters.Add("@iListaDirectoryNumbersID", SqlDbType.Int); cmd.Parameters["@iListaDirectoryNumbersID"].Value = objOrdine.iListaDirectoryNumbersID;
                    cmd.Parameters.Add("@iNumCLIAggiuntivi", SqlDbType.Int); cmd.Parameters["@iNumCLIAggiuntivi"].Value = objOrdine.iNumCLIAggiuntivi;
                    cmd.Parameters.Add("@iVox_CLI_WorkID", SqlDbType.Int); cmd.Parameters["@iVox_CLI_WorkID"].Value = objOrdine.iVox_CLI_WorkID;
                    cmd.Parameters.Add("@iCPEPrimariaID", SqlDbType.Int); cmd.Parameters["@iCPEPrimariaID"].Value = objOrdine.iCPEPrimariaID;
                    cmd.Parameters.Add("@sPrefissoCLI", SqlDbType.VarChar); cmd.Parameters["@sPrefissoCLI"].Value = objOrdine.sPrefissoCLI;
                    cmd.Parameters.Add("@sSpedNome", SqlDbType.VarChar); cmd.Parameters["@sSpedNome"].Value = objOrdine.sSpedNome;
                    cmd.Parameters.Add("@sSpedIndirizzo", SqlDbType.VarChar); cmd.Parameters["@sSpedIndirizzo"].Value = objOrdine.sSpedIndirizzo;
                    cmd.Parameters.Add("@sSpedCitta", SqlDbType.VarChar); cmd.Parameters["@sSpedCitta"].Value = objOrdine.sSpedCitta;
                    cmd.Parameters.Add("@sSpedCAP", SqlDbType.VarChar); cmd.Parameters["@sSpedCAP"].Value = objOrdine.sSpedCAP;
                    cmd.Parameters.Add("@sSpedProv", SqlDbType.VarChar); cmd.Parameters["@sSpedProv"].Value = objOrdine.sSpedProv;
                    cmd.Parameters.Add("@bitPagamVoxAnticipato", SqlDbType.Int); cmd.Parameters["@bitPagamVoxAnticipato"].Value = objOrdine.bitPagamVoxAnticipato;
                    cmd.Parameters.Add("@iTipoPagamVoxDilazionato", SqlDbType.Int); cmd.Parameters["@iTipoPagamVoxDilazionato"].Value = objOrdine.iTipoPagamVoxDilazionato;
                    cmd.Parameters.Add("@bitPagamTrafficoPrepagato", SqlDbType.Int); cmd.Parameters["@bitPagamTrafficoPrepagato"].Value = objOrdine.bitPagamTrafficoPrepagato;
                    cmd.Parameters.Add("@iTipoPagamTrafficoPosticipato", SqlDbType.Int); cmd.Parameters["@iTipoPagamTrafficoPosticipato"].Value = objOrdine.iTipoPagamTrafficoPosticipato;
                    cmd.Parameters.Add("@iMetodoPagamentoCPE", SqlDbType.Int); cmd.Parameters["@iMetodoPagamentoCPE"].Value = objOrdine.iMetodoPagamentoCPE;
                    cmd.Parameters.Add("@iCanaleDistribuzioneID", SqlDbType.Int); cmd.Parameters["@iCanaleDistribuzioneID"].Value = objOrdine.iCanaleDistribuzioneID;
                    cmd.Parameters.Add("@iRifAzienda", SqlDbType.Int); cmd.Parameters["@iRifAzienda"].Value = objOrdine.iRifAzienda;
                    cmd.Parameters.Add("@iNumeroCanali", SqlDbType.Int); cmd.Parameters["@iNumeroCanali"].Value = objOrdine.iNumeroCanali;
                    cmd.Parameters.Add("@sTipoFonia", SqlDbType.Int); cmd.Parameters["@sTipoFonia"].Value = objOrdine.iTipoFonia;
                    cmd.Parameters.Add("@sCarrier", SqlDbType.VarChar); cmd.Parameters["@sCarrier"].Value = objOrdine.sCarrier;
                    cmd.Parameters.Add("@sDownload_ADSL_MIN", SqlDbType.VarChar); cmd.Parameters["@sDownload_ADSL_MIN"].Value = objOrdine.sDownload_ADSL_MIN;
                    cmd.Parameters.Add("@sDownload_ADSL_MAX", SqlDbType.VarChar); cmd.Parameters["@sDownload_ADSL_MAX"].Value = objOrdine.sDownload_ADSL_MAX;
                    cmd.Parameters.Add("@sDownload_VDSL_MIN", SqlDbType.VarChar); cmd.Parameters["@sDownload_VDSL_MIN"].Value = objOrdine.sDownload_VDSL_MIN;
                    cmd.Parameters.Add("@sDownload_VDSL_MAX", SqlDbType.VarChar); cmd.Parameters["@sDownload_VDSL_MAX"].Value = objOrdine.sDownload_VDSL_MAX;
                    cmd.Parameters.Add("@iCopertura_Fastweb_ADSL", SqlDbType.Int); cmd.Parameters["@iCopertura_Fastweb_ADSL"].Value = objOrdine.iCopertura_Fastweb_ADSL;
                    cmd.Parameters.Add("@iCopertura_Fastweb_FTTCAB", SqlDbType.Int); cmd.Parameters["@iCopertura_Fastweb_FTTCAB"].Value = objOrdine.iCopertura_Fastweb_FTTCAB;
                    cmd.Parameters.Add("@sEmail_rf_tecnico_voip", SqlDbType.VarChar); cmd.Parameters["@sEmail_rf_tecnico_voip"].Value = objOrdine.sEmail_rf_tecnico_voip;
                    cmd.Parameters.Add("@sTelefono_rf_tecnico_voip", SqlDbType.VarChar); cmd.Parameters["@sTelefono_rf_tecnico_voip"].Value = objOrdine.sTelefono_rf_tecnico_voip;
                    cmd.Parameters.Add("@iRifOrdinePadre", SqlDbType.Int); cmd.Parameters["@iRifOrdinePadre"].Value = objOrdine.iRifOrdinePadre;
                    cmd.Parameters.Add("@iRifProdottoADSLID", SqlDbType.Int); cmd.Parameters["@iRifProdottoADSLID"].Value = objOrdine.iRifProdottoADSLID;
                    cmd.Parameters.Add("@sbyPassRecesso", SqlDbType.VarChar); cmd.Parameters["@sbyPassRecesso"].Value = objOrdine.sbyPassRecesso;
                    cmd.Parameters.Add("@IDLineaDaMigrare", SqlDbType.Int); cmd.Parameters["@IDLineaDaMigrare"].Value = objOrdine.IDLineaDaMigrare;
                    cmd.Parameters.Add("@iRifSottoscrizioneWLR", SqlDbType.Int); cmd.Parameters["@iRifSottoscrizioneWLR"].Value = objOrdine.iRifSottoscrizioneWLR;

                    if (objOrdine.DescrizioneFattura != "")
                    {
                        cmd.Parameters.Add("@sNumeroTC_migrazioneWLR", SqlDbType.VarChar); cmd.Parameters["@sNumeroTC_migrazioneWLR"].Value = objOrdine.DescrizioneFattura;
                    } else
                    {
                        cmd.Parameters.Add("@sNumeroTC_migrazioneWLR", SqlDbType.VarChar); cmd.Parameters["@sNumeroTC_migrazioneWLR"].Value = objOrdine.sNumeroTC_migrazioneWLR;
                    }
                    cmd.Parameters.Add("@iTipoMigrazione", SqlDbType.Int); cmd.Parameters["@iTipoMigrazione"].Value = objOrdine.iTipoMigrazione;

                    SqlParameter iTotIVAEsclusa = cmd.Parameters.Add("@iTotIVAEsclusa", SqlDbType.Money);
                    iTotIVAEsclusa.Direction = ParameterDirection.Output;
                    SqlParameter iTotIVAInclusa = cmd.Parameters.Add("@iTotIVAInclusa", SqlDbType.Money);
                    iTotIVAInclusa.Direction = ParameterDirection.Output;
                    SqlParameter iOrdineID = cmd.Parameters.Add("@iOrdineID", SqlDbType.Int);
                    iOrdineID.Direction = ParameterDirection.Output;
                    SqlParameter guidCodiceOrdine = cmd.Parameters.Add("@guidCodiceOrdine", SqlDbType.UniqueIdentifier);
                    guidCodiceOrdine.Direction = ParameterDirection.Output;
                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;
                    try
                    {
                        cmd.ExecuteNonQuery();
                        RetVal = Convert.ToInt32(iRetVal.Value.ToString());

                        if (RetVal == 0)
                        {
                            objOrdine.iOrdineID = Convert.ToInt32(iOrdineID.Value);
                            objOrdine.guidCodiceOrdine = guidCodiceOrdine.Value.ToString();
                        }


                        con.Close();


                    } catch (SqlException ex)
                    {
                        SendSYSAdmin("Catch EXEC spWEB_Ordini_CreaNuovo_Vox_Profilo", ex.Message.ToString());
                        RetVal = 1;

                    }
                }
            }
        }

        // ===================== SIM IN BUNDLE (IperFiber Mobile, dic 2026) =====================
        // Stesso schema del vecchio shop (Product.aspx.cs: ButtonConfermaPersonalizzaSIM_Click,
        // FunctionInserisciOrdineMobile, InserisciOrdineInBundle).

        public class ObjSimBundle
        {
            public string Intestatario { get; set; } = "";
            public string CodiceFiscale { get; set; } = "";
            public string PartitaIVA { get; set; } = "";
            public string Contatto { get; set; } = "";
            public string ContattoRecapito { get; set; } = "";
            public string TipoDocumento { get; set; } = "";
            public string NumeroDocumento { get; set; } = "";
            public string Note { get; set; } = "";            // es. "eSIM" / "SIM fisica"
            public int TipoSim { get; set; } = 1;             // 1 Human, 2 Machine To Machine
            public string NumeroPortato { get; set; } = "";
            public string Operatore { get; set; } = "";
            public string ICCID { get; set; } = "";
            public string UbicazioneComune { get; set; } = "";
            public string UbicazioneIndirizzo { get; set; } = "";
            public string UbicazioneProvincia { get; set; } = "";
            public string UbicazioneCAP { get; set; } = "";
        }

        // spWEB_Ordini_Mobile_PreparaListaNumeri: una chiamata per SIM, restituisce il WorkID (0 = errore)
        public static int FunctionMobilePreparaSIM(ObjSimBundle sim, int iWorkID)
        {
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Ordini_Mobile_PreparaListaNumeri " +
                        "@sIntestatario,@sIntestatario_CF,@sIntestatario_PIVA" +
                        ",@sContatto,@sContattoRecapito,@sNumeroDocumento,@sTipoDocumento," +
                        "@sMarcaTelefono,@sModelloTelefono,@sNote,@iTipoSim" +
                        ",@sMigrazione_Portato,@sMigrazione_Carrier,@sMigrazione_iccid," +
                        "@UbicazioneComune,@UbicazioneIndirizzo,@UbicazioneProvincia,@UbicazioneCAP" +
                        ",@iWorkID,@iNewWorkID OUT,@iRetVal OUT ";
                    cmd.Connection = con;
                    cmd.Parameters.Add("@iWorkID", SqlDbType.Int).Value = iWorkID;
                    cmd.Parameters.Add("@sIntestatario", SqlDbType.VarChar).Value = sim.Intestatario;
                    cmd.Parameters.Add("@sIntestatario_CF", SqlDbType.VarChar).Value = sim.CodiceFiscale;
                    cmd.Parameters.Add("@sIntestatario_PIVA", SqlDbType.VarChar).Value = sim.PartitaIVA;
                    cmd.Parameters.Add("@sContatto", SqlDbType.VarChar).Value = sim.Contatto;
                    cmd.Parameters.Add("@sContattoRecapito", SqlDbType.VarChar).Value = sim.ContattoRecapito;
                    cmd.Parameters.Add("@sNumeroDocumento", SqlDbType.VarChar).Value = sim.NumeroDocumento;
                    cmd.Parameters.Add("@sTipoDocumento", SqlDbType.VarChar).Value = sim.TipoDocumento;
                    cmd.Parameters.Add("@sMarcaTelefono", SqlDbType.VarChar).Value = "";
                    cmd.Parameters.Add("@sModelloTelefono", SqlDbType.VarChar).Value = "";
                    cmd.Parameters.Add("@sNote", SqlDbType.VarChar).Value = sim.Note;
                    cmd.Parameters.Add("@iTipoSim", SqlDbType.Int).Value = sim.TipoSim;
                    cmd.Parameters.Add("@sMigrazione_Portato", SqlDbType.VarChar).Value = sim.NumeroPortato;
                    cmd.Parameters.Add("@sMigrazione_Carrier", SqlDbType.VarChar).Value = sim.Operatore;
                    cmd.Parameters.Add("@sMigrazione_iccid", SqlDbType.VarChar).Value = sim.ICCID;
                    cmd.Parameters.Add("@UbicazioneComune", SqlDbType.VarChar).Value = sim.UbicazioneComune;
                    cmd.Parameters.Add("@UbicazioneIndirizzo", SqlDbType.VarChar).Value = sim.UbicazioneIndirizzo;
                    cmd.Parameters.Add("@UbicazioneProvincia", SqlDbType.VarChar).Value = sim.UbicazioneProvincia;
                    cmd.Parameters.Add("@UbicazioneCAP", SqlDbType.VarChar).Value = sim.UbicazioneCAP;
                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;
                    SqlParameter iNewWorkID = cmd.Parameters.Add("@iNewWorkID", SqlDbType.Int);
                    iNewWorkID.Direction = ParameterDirection.Output;
                    try
                    {
                        con.Open();
                        cmd.ExecuteNonQuery();
                        if (iRetVal.Value.ToString() != "0")
                        {
                            SendSYSAdmin("iRetVal <> 0 EXEC spWEB_Ordini_Mobile_PreparaListaNumeri ShopPlus", "iRetVal : " + iRetVal.Value.ToString());
                            return 0;
                        }
                        return iNewWorkID.Value != DBNull.Value ? Convert.ToInt32(iNewWorkID.Value) : 0;
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch EXEC spWEB_Ordini_Mobile_PreparaListaNumeri ShopPlus", ex.Message);
                        return 0;
                    }
                }
            }
        }

        // spWEB_Ordini_CreaNuovo_Mobile legato all'ordine Vox, poi spWEB_Ordini_OrdineInBundle. Restituisce l'ID ordine mobile (0 = errore)
        public static int FunctionCreaOrdineMobileInBundle(int iClienteID, int iPagamentoID, string sCodRiv, int iProdottoMobileID, int iWorkID_SIM,
            int bitPagamentoAnticipato, int iOrdineVoxID)
        {
            int iOrdineMobileID = 0;
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Ordini_CreaNuovo_Mobile @iClienteID,@iPagamentoID,@sCodRiv,@iProdottoMobileID," +
                        "@iWorkID_SIM,@iWorkID_Magazzino,@sSpedIndirizzo,@sSpedCitta,@sSpedCAP,@sSpedProv," +
                        "@iTipoPagamTrafficoPosticipato,@bitPagamentoAnticipato,@iRifAzienda," +
                        "@iOrdineVoxID,@iConvergenza," +
                        "@iTotIVAEsclusa OUT,@iTotIVAInclusa OUT,@guidCodiceOrdine OUT,@iOrdineID OUT,@iRetVal OUT";
                    cmd.Connection = con;
                    cmd.Parameters.Add("@iClienteID", SqlDbType.Int).Value = iClienteID;
                    cmd.Parameters.Add("@iPagamentoID", SqlDbType.Int).Value = iPagamentoID;
                    cmd.Parameters.Add("@sCodRiv", SqlDbType.VarChar).Value = string.IsNullOrEmpty(sCodRiv) ? "GOOGLEORG" : sCodRiv;
                    cmd.Parameters.Add("@iProdottoMobileID", SqlDbType.Int).Value = iProdottoMobileID;
                    cmd.Parameters.Add("@iWorkID_SIM", SqlDbType.Int).Value = iWorkID_SIM;
                    cmd.Parameters.Add("@iWorkID_Magazzino", SqlDbType.Int).Value = 0;
                    // come il vecchio shop: la SIM viaggia con l'ordine Vox, indirizzo di spedizione mobile vuoto
                    cmd.Parameters.Add("@sSpedIndirizzo", SqlDbType.VarChar).Value = "";
                    cmd.Parameters.Add("@sSpedCitta", SqlDbType.VarChar).Value = "";
                    cmd.Parameters.Add("@sSpedCAP", SqlDbType.VarChar).Value = "";
                    cmd.Parameters.Add("@sSpedProv", SqlDbType.VarChar).Value = "";
                    cmd.Parameters.Add("@iTipoPagamTrafficoPosticipato", SqlDbType.Int).Value = 15;
                    cmd.Parameters.Add("@bitPagamentoAnticipato", SqlDbType.Int).Value = bitPagamentoAnticipato;
                    cmd.Parameters.Add("@iRifAzienda", SqlDbType.Int).Value = 1;
                    cmd.Parameters.Add("@iOrdineVoxID", SqlDbType.Int).Value = iOrdineVoxID;
                    cmd.Parameters.Add("@iConvergenza", SqlDbType.Int).Value = 0;
                    cmd.Parameters.Add("@iTotIVAEsclusa", SqlDbType.Money).Direction = ParameterDirection.Output;
                    cmd.Parameters.Add("@iTotIVAInclusa", SqlDbType.Money).Direction = ParameterDirection.Output;
                    cmd.Parameters.Add("@guidCodiceOrdine", SqlDbType.UniqueIdentifier).Direction = ParameterDirection.Output;
                    SqlParameter iOrdineID = cmd.Parameters.Add("@iOrdineID", SqlDbType.Int);
                    iOrdineID.Direction = ParameterDirection.Output;
                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;
                    try
                    {
                        con.Open();
                        cmd.ExecuteNonQuery();
                        if (iRetVal.Value.ToString() != "0")
                        {
                            SendSYSAdmin("iRetVal <> 0 EXEC spWEB_Ordini_CreaNuovo_Mobile ShopPlus", "Ordine Vox " + iOrdineVoxID + " - iRetVal : " + iRetVal.Value.ToString());
                            return 0;
                        }
                        iOrdineMobileID = Convert.ToInt32(iOrdineID.Value);
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch EXEC spWEB_Ordini_CreaNuovo_Mobile ShopPlus", "Ordine Vox " + iOrdineVoxID + " - " + ex.Message);
                        return 0;
                    }
                }
            }

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Ordini_OrdineInBundle @iOrdinePrincipale,@iOrdineInBundle";
                    cmd.Connection = con;
                    cmd.Parameters.Add("@iOrdinePrincipale", SqlDbType.Int).Value = iOrdineVoxID;
                    cmd.Parameters.Add("@iOrdineInBundle", SqlDbType.Int).Value = iOrdineMobileID;
                    try
                    {
                        con.Open();
                        cmd.ExecuteNonQuery();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch spWEB_Ordini_OrdineInBundle ShopPlus", "Ordine Vox " + iOrdineVoxID + " / mobile " + iOrdineMobileID + " - " + ex.Message);
                    }
                }
            }
            return iOrdineMobileID;
        }

        public static int FunctionAggiornaDettaglioCosti(int iOrdine, int RifProdottoVox)
        {
            int iRetValProc = 0;
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Ordini_AggiornaImporti @iRifOrdine,@iRifProdottoVox,@iRetVal OUT";
                    cmd.Connection = con;
                    con.Open();
                    cmd.Parameters.Add("@iRifOrdine", SqlDbType.Int);
                    cmd.Parameters["@iRifOrdine"].Value = iOrdine;
                    cmd.Parameters.Add("@iRifProdottoVox", SqlDbType.Int);
                    cmd.Parameters["@iRifProdottoVox"].Value = RifProdottoVox;


                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;


                    try
                    {
                        cmd.ExecuteNonQuery();

                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch EXEC spWEB_Ordini_AggiornaImporti", ex.Message.ToString());
                        iRetValProc = 1;
                    }
                }
            }
            return iRetValProc;
        }

        public static int FunctionInserisciDettaglioCosti(int iOrdineID, string TipoElemento, decimal Importo, int Qta)
        {
            int iRetValProc = 0;
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Ordini_DettaglioCosti_Inserisci @iRifOrdine,@sTipoElemento,@mImporto,@iQta,@iRetVal OUT";
                    cmd.Connection = con;
                    con.Open();
                    cmd.Parameters.Add("@iRifOrdine", SqlDbType.Int);
                    cmd.Parameters["@iRifOrdine"].Value = iOrdineID;
                    cmd.Parameters.Add("@sTipoElemento", SqlDbType.VarChar);
                    cmd.Parameters["@sTipoElemento"].Value = TipoElemento;
                    cmd.Parameters.Add("@mImporto", SqlDbType.Decimal);
                    cmd.Parameters["@mImporto"].Value = Importo;
                    cmd.Parameters.Add("@iQta", SqlDbType.Int);
                    cmd.Parameters["@iQta"].Value = Qta;

                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;


                    try
                    {
                        cmd.ExecuteNonQuery();

                        iRetValProc = (int)iRetVal.Value;
                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch EXEC spWEB_Ordini_DettaglioCosti_Inserisci", ex.Message.ToString());
                        iRetValProc = 1;
                    }
                }
            }
            return iRetValProc;
        }

        public static void InviaMailConfermaOrdineContratto(int iOrdineID)
        {
            // SHOP PROVA: l'email di conferma al cliente parte solo con ShopProva:EmailConferma = true
            if (!ShopProva.EmailConferma) { System.Diagnostics.Trace.TraceInformation("Shop di prova: email di conferma NON inviata per l'ordine " + iOrdineID); return; }
            int iRetValProc = 0;
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWeb_Ordini_InviaEmailConferma @iRifOrdine ,@iRetVal OUT";
                    cmd.Connection = con;
                    con.Open();
                    cmd.Parameters.Add("@iRifOrdine", SqlDbType.Int);
                    cmd.Parameters["@iRifOrdine"].Value = iOrdineID;
                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;

                    try
                    {
                        cmd.ExecuteNonQuery();

                        iRetValProc = (int)iRetVal.Value;
                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch EXEC spWeb_Ordini_InviaEmailConferma", ex.Message.ToString());
                    }
                }
            }
        }

        public static string GetPasswordOrdine(string iOrdineID)
        {
            string pass = "";
            if (iOrdineID != "")
            {
                using (SqlConnection con = new SqlConnection(myConnectionString))
                {
                    using (SqlCommand cmd = new SqlCommand())
                    {
                        cmd.CommandText = "SELECT PasswordContratto  from WooowEComm.dbo.qryOrdini_Vox_Dettagli where CodiceOrdine = @iCodOrd";
                        cmd.Parameters.Add("@iCodOrd", SqlDbType.VarChar);
                        cmd.Parameters["@iCodOrd"].Value = iOrdineID;
                        cmd.Connection = con;
                        con.Open();

                        try
                        {
                            SqlDataReader dr = cmd.ExecuteReader();

                            while (dr.Read())
                            {
                                pass = dr["PasswordContratto"].ToString();

                            }

                            con.Close();
                        } catch (Exception ex)
                        {
                            SendSYSAdmin("catch Select PasswordContratto ", ex.Message.ToString());
                        }

                    }
                }
            }
            return pass;
        }

        public static int FunctionControlloCliente_CF(string CodiceFiscale, string Comune, string Indirizzo, string Civico, ref int RetVal, ref int RetValProv)
        {

            int ris = 1;
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Ordini_Controllo_Cliente @sCF,@sComune,@sIndirizzo,@sCivico,@iValiditaCliente OUTPUT, @iRetVal OUTPUT";
                    cmd.Connection = con;
                    cmd.Parameters.Add("@sCF", SqlDbType.VarChar);
                    cmd.Parameters["@sCF"].Value = CodiceFiscale;
                    cmd.Parameters.Add("@sComune", SqlDbType.VarChar);
                    cmd.Parameters["@sComune"].Value = Comune;
                    cmd.Parameters.Add("@sIndirizzo", SqlDbType.VarChar);
                    cmd.Parameters["@sIndirizzo"].Value = Indirizzo;
                    cmd.Parameters.Add("@sCivico", SqlDbType.VarChar);
                    cmd.Parameters["@sCivico"].Value = Civico;

                    SqlParameter iValiditaCliente = cmd.Parameters.Add("@iValiditaCliente", SqlDbType.Int);
                    iValiditaCliente.Direction = ParameterDirection.Output;

                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;

                    con.Open();
                    try
                    {
                        cmd.ExecuteNonQuery();

                        RetVal = Convert.ToInt32(iRetVal.Value);
                        if (RetVal == 0)
                        {
                            ris = Convert.ToInt32(iValiditaCliente.Value);
                        }

                        con.Close();
                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch spWEB_Ordini_Controllo_Cliente", ex.Message.ToString());
                        RetVal = 11001;
                        RetValProv = 11001;
                    }

                }
                return ris;
            }
        }

        // Prima un errore tecnico (DB, timeout) restituiva false = "cliente già registrato"
        // e bloccava l'utente. Ora: 1 = ok, 0 = già registrato, -1 = errore tecnico.
        public static int CheckNumeroEsito(string sTelefono, string sPartitaIVA)
        {
            try
            {
                return CheckNumeroInterno(sTelefono, sPartitaIVA) ? 1 : 0;
            } catch (Exception ex)
            {
                SendSYSAdmin("Catch EXEC spWEB_DatiCliente_CheckContatto", ex.Message.ToString());
                return -1;
            }
        }

        // Compatibilità con eventuali altri chiamanti: stesso comportamento di prima
        public static bool CheckNumero(string sTelefono, string sPartitaIVA)
        {
            return CheckNumeroEsito(sTelefono, sPartitaIVA) == 1;
        }

        private static bool CheckNumeroInterno(string sTelefono, string sPartitaIVA)
        {
            // Controllo Numero se già esistente
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_DatiCliente_CheckContatto @sTelefono,@sCodRiv,@sPartitaIVA, @BitControllo OUT";
                    cmd.Parameters.Add("@sTelefono", SqlDbType.VarChar);
                    cmd.Parameters["@sTelefono"].Value = sTelefono;
                    cmd.Parameters.Add("@sCodRiv", SqlDbType.VarChar);
                    cmd.Parameters["@sCodRiv"].Value = HttpContext.Current.Session["CodRiv"] != null && HttpContext.Current.Session["CodRiv"].ToString() != "" && HttpContext.Current.Session["CodRiv"].ToString() != "GOOGLEMEGA" && HttpContext.Current.Session["CodRiv"].ToString() != "GOOGLEORG" && HttpContext.Current.Session["CodRiv"].ToString() != "TARIFFE" && HttpContext.Current.Session["CodRiv"].ToString() != "SOSTARIFFE" ? HttpContext.Current.Session["CodRiv"].ToString() : ""; //sPartitaIVA;
                    cmd.Parameters.Add("@sPartitaIVA", SqlDbType.VarChar);
                    cmd.Parameters["@sPartitaIVA"].Value = sPartitaIVA;

                    SqlParameter BitControllo = cmd.Parameters.Add("@BitControllo", SqlDbType.Int);
                    BitControllo.Direction = ParameterDirection.Output;
                    cmd.Connection = con;
                    con.Open();

                    // le eccezioni risalgono a CheckNumeroEsito, che le distingue da "già registrato"
                    cmd.ExecuteNonQuery();

                    con.Close();

                    return BitControllo.Value.ToString() != "1";
                }
            }
        }

        public static DataTable FunctionGetDatiMigrazione(string CodiceFiscalePIVA, string ComuneVerifcato, string IndirizzoVerificato, string CivicoVerificato, string CodiceProdotto, ref int RetVal, ref int RetValProv)
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = " EXEC spWEB_Ordini_GetDatiMigrazione @CodiceFiscale,@sComune,@sIndirizzo,@sCivico,@CodiceProdotto";

                    cmd.Parameters.Add("@CodiceFiscale", SqlDbType.VarChar);
                    cmd.Parameters["@CodiceFiscale"].Value = CodiceFiscalePIVA;
                    cmd.Parameters.Add("@sComune", SqlDbType.VarChar);
                    cmd.Parameters["@sComune"].Value = ComuneVerifcato;
                    cmd.Parameters.Add("@sIndirizzo", SqlDbType.VarChar);
                    cmd.Parameters["@sIndirizzo"].Value = IndirizzoVerificato;
                    cmd.Parameters.Add("@sCivico", SqlDbType.VarChar);
                    cmd.Parameters["@sCivico"].Value = CivicoVerificato;
                    cmd.Parameters.Add("@CodiceProdotto", SqlDbType.VarChar);
                    cmd.Parameters["@CodiceProdotto"].Value = CodiceProdotto;

                    cmd.Connection = con;



                    try
                    {
                        con.Open();

                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);

                        con.Close();
                    } catch (Exception ex)
                    {
                        inc_utility.SendSYSAdmin("catch spWEB_Ordini_GetDatiMigrazione", ex.Message.ToString());
                        RetVal = 11001;
                        RetValProv = 11001;
                    }


                }
            }
            return dt;
        }

        public static DataTable FunctionGetDatiContratto(int OrdineID)
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = " EXEC WooowEcomm.dbo.spWEB_Ordini_Vox_DatiPerContratto  @OrdineID";
                    cmd.Parameters.Add("@OrdineID", SqlDbType.Int);
                    cmd.Parameters["@OrdineID"].Value = OrdineID;

                    cmd.Connection = con;



                    try
                    {
                        con.Open();

                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);

                        con.Close();
                    } catch (Exception ex)
                    {
                        inc_utility.SendSYSAdmin("catch spWEB_Ordini_Vox_DatiPerContratto", ex.Message.ToString());

                    }


                }
            }
            return dt;
        }

        public static DataTable FunctionGetDatiFlussoRID(int iClienteID)
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = " EXEC WooowEcomm.dbo.spWEB_Ordini_DatiFlussoRID  @iClienteID";
                    cmd.Parameters.Add("@iClienteID", SqlDbType.Int);
                    cmd.Parameters["@iClienteID"].Value = iClienteID;

                    cmd.Connection = con;



                    try
                    {
                        con.Open();

                        SqlDataReader dr = cmd.ExecuteReader();
                        dt.Load(dr);

                        con.Close();
                    } catch (Exception ex)
                    {
                        inc_utility.SendSYSAdmin("catch spWEB_Ordini_Vox_DatiPerContratto", ex.Message.ToString());

                    }


                }
            }
            return dt;
        }


        public static int FunctionGetOrdineFromCodOrd(string CodOrd)
        {
            int idordine = 0;

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "SELECT ID FROM tblOrdini WHERE CodiceOrdine =  @CodOrd";
                    cmd.Parameters.Add("@CodOrd", SqlDbType.VarChar);
                    cmd.Parameters["@CodOrd"].Value = CodOrd;

                    cmd.Connection = con;



                    try
                    {
                        con.Open();

                        SqlDataReader dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            idordine = (int)dr["ID"];
                        }

                        con.Close();
                    } catch (Exception ex)
                    {
                        inc_utility.SendSYSAdmin("catch select ordine", ex.Message.ToString());

                    }


                }
            }
            return idordine;
        }



        //------- FUNZIONI CONTROLLO RID E CARTA E METODI PAG ------//

        public static int ControlloCartaDati(int RifCliente, ref string UrlCC)
        {
            int iResCC = 0;
            String guidAnagraficaUID = "";

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Ordini_Controllo_Carta @iRifCliente,@UID OUT,@iRetVal OUT";
                    cmd.Parameters.Add("@iRifCliente", SqlDbType.Int);
                    cmd.Parameters["@iRifCliente"].Value = RifCliente;


                    SqlParameter UID = cmd.Parameters.Add("@UID", SqlDbType.VarChar, 50);
                    UID.Direction = ParameterDirection.Output;
                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;

                    cmd.Connection = con;
                    con.Open();

                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        iResCC = (int)iRetVal.Value;
                        guidAnagraficaUID = UID.Value.ToString();

                        con.Close();

                        if (iResCC == 0 || iResCC == 110) // Carta non presente per il cliente indicato o presente ma scaduta
                        {
                            // URL Da cambiare
                            UrlCC = "https://shop.beactive.it/Carta?redir=ECOMMNEW&uid=" + guidAnagraficaUID + "&message=" + iResCC;   // dic 2026: prima http://beactive.it/../../cc/default.asp (vecchio server)

                        }


                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch spWEB_Ordini_Controllo_Carta ", ex.Message.ToString());
                        iResCC = 1;
                    }

                }
            }
            return iResCC;

        }

        public static int ControlloIBANPresente(int RifCliente)
        {
            int iResControlloRid = 0;
            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "EXEC WooowEcomm.dbo.spWEB_Ordini_Controllo_RID_Dati @iRifCliente,@iRifAzienda,@sIBAN OUT,@iRetVal OUT";
                    cmd.Parameters.Add("@iRifCliente", SqlDbType.Int);
                    cmd.Parameters["@iRifCliente"].Value = RifCliente;
                    cmd.Parameters.Add("@iRifAzienda", SqlDbType.Int);
                    cmd.Parameters["@iRifAzienda"].Value = 1;

                    SqlParameter sIBAN = cmd.Parameters.Add("@sIBAN", SqlDbType.VarChar, 50);
                    sIBAN.Direction = ParameterDirection.Output;
                    SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                    iRetVal.Direction = ParameterDirection.Output;

                    cmd.Connection = con;
                    con.Open();

                    try
                    {
                        SqlDataReader dr = cmd.ExecuteReader();
                        iResControlloRid = (int)iRetVal.Value;
                        if (iResControlloRid != 0)
                        {
                            //IBANPresente = sIBAN.Value.ToString();
                        }

                        con.Close();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("catch spWEB_Ordini_Controllo_RID_Dati ", ex.Message.ToString());
                        iResControlloRid = 1;
                    }

                }
            }
            return iResControlloRid;
        }

        public static void ControlloRidDati(int RifCliente, string IBAN, string CodiceFiscaleIBAN)
        {
            int iResControlloRid = 0;

            iResControlloRid = ControlloIBANPresente(RifCliente);

            if (iResControlloRid == 0) // Nessun IBAN Presente - Crea Flusso
            {
                int iRetValCreaFlusso = 0;
                int FlussoID = 0;
                using (SqlConnection con = new SqlConnection(myConnectionString))
                {
                    using (SqlCommand cmd = new SqlCommand())
                    {
                        cmd.CommandText = "EXEC WooowEcomm.dbo.spRID_CreaFlussoEdInviaACliente @iClienteID,@iRifAzienda,@iRetVal OUT,@iFlussoID OUT,@sCodiceFlusso OUT";
                        cmd.Parameters.Add("@iClienteID", SqlDbType.Int);
                        cmd.Parameters["@iClienteID"].Value = RifCliente;
                        cmd.Parameters.Add("@iRifAzienda", SqlDbType.Int);
                        cmd.Parameters["@iRifAzienda"].Value = 1;


                        SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                        iRetVal.Direction = ParameterDirection.Output;
                        SqlParameter iFlussoID = cmd.Parameters.Add("@iFlussoID", SqlDbType.Int);
                        iFlussoID.Direction = ParameterDirection.Output;
                        SqlParameter sCodiceFlusso = cmd.Parameters.Add("@sCodiceFlusso", SqlDbType.VarChar, 40);
                        sCodiceFlusso.Direction = ParameterDirection.Output;

                        cmd.Connection = con;

                        con.Open();

                        try
                        {
                            SqlDataReader dr = cmd.ExecuteReader();

                            con.Close();
                            iRetValCreaFlusso = (int)iRetVal.Value;

                            if ((int)iRetVal.Value != 0)
                            {
                                SendSYSAdmin("Error sp spRID_CreaFlussoEdInviaACliente ", "Errore creazione flusso iretval: " + iRetVal.Value);
                                iResControlloRid = 1;
                            } else
                            {
                                FlussoID = (int)iFlussoID.Value;
                            }

                        } catch (Exception ex)
                        {
                            SendSYSAdmin("catch spRID_CreaFlussoEdInviaACliente ", ex.Message.ToString());
                            iResControlloRid = 1;
                        }

                    }
                }





                if (iRetValCreaFlusso == 0 && IBAN.Trim() != "")
                {

                    string sC_cp = IBAN.Substring(0, 2);

                    string sC_CheckDigitIBAN = "";
                    string sC_CIN = "";
                    string sC_ABI = "";
                    string sC_CAB = "";
                    string sC_Conto = "";
                    string cp = "";

                    if (sC_cp == "IT")
                    {
                        sC_CheckDigitIBAN = IBAN.Substring(2, 2);
                        sC_CIN = IBAN.Substring(4, 1);
                        sC_ABI = IBAN.Substring(5, 5);
                        sC_CAB = IBAN.Substring(10, 5);
                        sC_Conto = IBAN.Substring(15, 12);
                    } else
                    {
                        cp = "#CP:" + sC_cp;
                        
                        sC_CheckDigitIBAN = IBAN.Substring(2, 2);
                        
                        sC_Conto = IBAN.Substring(4, Math.Min(12, IBAN.Length - 4));

                        if (IBAN.Length > 16)
                        {
                            sC_ABI = IBAN.Substring(16, Math.Min(5, IBAN.Length - 16));

                            if (IBAN.Length > 21)
                                sC_CAB = IBAN.Substring(21, Math.Min(5, IBAN.Length - 21));
                        }
                    }

                    using (SqlConnection con = new SqlConnection(myConnectionString))
                    {
                        using (SqlCommand cmd = new SqlCommand())
                        {
                            cmd.CommandText = "EXEC WooowEcomm.dbo.spRID_AggiornaDatiFlusso_WEB @iFlussoID ,@sABI ,@sCAB ,@sConto ,@sCIN ,@sCheckDigitIBAN ," +
                                "@sBanca ,@sFiliale ,@sAgenzia ,@sNomeCognomeSottoscrittore ,@sCodiceFiscaleSottoscrittore ,@sIndirizzoSottoscrittore ,@sLocalitaSottoscrittore " +
                                ",@sIntestatarioContoDebitore ,@sCodiceFiscaleDebitore ,@sIndirizzoDebitore ,@sCAPDebitore ,@sLocalitaDebitore ,@iRetVal OUT,@sErrDesc OUT";
                            cmd.Parameters.Add("@iFlussoID", SqlDbType.Int);
                            cmd.Parameters["@iFlussoID"].Value = FlussoID;
                            cmd.Parameters.Add("@sABI", SqlDbType.VarChar, 5);
                            cmd.Parameters["@sABI"].Value = sC_ABI;
                            cmd.Parameters.Add("@sCAB", SqlDbType.VarChar, 5);
                            cmd.Parameters["@sCAB"].Value = sC_CAB;
                            cmd.Parameters.Add("@sConto", SqlDbType.VarChar, 12);
                            cmd.Parameters["@sConto"].Value = sC_Conto;
                            cmd.Parameters.Add("@sCIN", SqlDbType.VarChar, 1);
                            cmd.Parameters["@sCIN"].Value = sC_CIN;
                            cmd.Parameters.Add("@sCheckDigitIBAN", SqlDbType.VarChar, 2);
                            cmd.Parameters["@sCheckDigitIBAN"].Value = sC_CheckDigitIBAN;
                            cmd.Parameters.Add("@sBanca", SqlDbType.VarChar);
                            cmd.Parameters["@sBanca"].Value = "";
                            cmd.Parameters.Add("@sFiliale", SqlDbType.VarChar);
                            cmd.Parameters["@sFiliale"].Value = "";
                            if (sC_cp != "IT")
                            {
                                cmd.Parameters.Add("@sAgenzia", SqlDbType.VarChar);
                                cmd.Parameters["@sAgenzia"].Value = cp;
                            } else
                            {
                                cmd.Parameters.Add("@sAgenzia", SqlDbType.VarChar);
                                cmd.Parameters["@sAgenzia"].Value = "";
                            }
                            cmd.Parameters.Add("@sNomeCognomeSottoscrittore", SqlDbType.VarChar);
                            cmd.Parameters["@sNomeCognomeSottoscrittore"].Value = "";
                            cmd.Parameters.Add("@sCodiceFiscaleSottoscrittore", SqlDbType.VarChar);
                            cmd.Parameters["@sCodiceFiscaleSottoscrittore"].Value = CodiceFiscaleIBAN;
                            cmd.Parameters.Add("@sIndirizzoSottoscrittore", SqlDbType.VarChar);
                            cmd.Parameters["@sIndirizzoSottoscrittore"].Value = "";
                            cmd.Parameters.Add("@sLocalitaSottoscrittore", SqlDbType.VarChar);
                            cmd.Parameters["@sLocalitaSottoscrittore"].Value = "";
                            cmd.Parameters.Add("@sIntestatarioContoDebitore", SqlDbType.VarChar);
                            cmd.Parameters["@sIntestatarioContoDebitore"].Value = "";
                            cmd.Parameters.Add("@sCodiceFiscaleDebitore", SqlDbType.VarChar);
                            cmd.Parameters["@sCodiceFiscaleDebitore"].Value = "";
                            cmd.Parameters.Add("@sIndirizzoDebitore", SqlDbType.VarChar);
                            cmd.Parameters["@sIndirizzoDebitore"].Value = "";
                            cmd.Parameters.Add("@sCAPDebitore", SqlDbType.VarChar);
                            cmd.Parameters["@sCAPDebitore"].Value = "";
                            cmd.Parameters.Add("@sLocalitaDebitore", SqlDbType.VarChar);
                            cmd.Parameters["@sLocalitaDebitore"].Value = "";



                            SqlParameter iRetVal = cmd.Parameters.Add("@iRetVal", SqlDbType.Int);
                            iRetVal.Direction = ParameterDirection.Output;

                            SqlParameter sErrDesc = cmd.Parameters.Add("@sErrDesc", SqlDbType.VarChar, 50);
                            sErrDesc.Direction = ParameterDirection.Output;

                            cmd.Connection = con;

                            con.Open();

                            try
                            {
                                SqlDataReader dr = cmd.ExecuteReader();

                                con.Close();
                                iRetValCreaFlusso = (int)iRetVal.Value;
                                if ((int)iRetVal.Value != 0)
                                {
                                    SendSYSAdmin("Error sp spRID_AggiornaDatiFlusso_WEB ", "Errore creazione flusso iretval: " + iRetVal.Value);
                                    iResControlloRid = 1;
                                }

                            } catch (Exception ex)
                            {
                                SendSYSAdmin("catch spRID_AggiornaDatiFlusso_WEB ", ex.Message.ToString());
                                iResControlloRid = 1;
                            }

                        }
                    }
                }
            } else // Già Presente - OK
            {
                // Chiedere se IBAN già presente eseguire qualche azione? far vedere qualcosa?
            }

        }

        public static bool IsNumeric(string value)
        {
            bool isNumeric = true;


            char[] letters = value.ToCharArray();
            for (int k = 0; k < letters.Length; k++)
            {
                if (!Char.IsNumber(letters[k]))
                {
                    isNumeric = false;
                }
            }


            return isNumeric;
        }


        //--------- sezione statistiche fiber -----//

        public static void FunctionInsertNuovoOrdineStat(string CodRiv, string Dispositivo, string userAgent, ref int RetVal, ref int IdStat)
        {
            // SHOP PROVA: niente statistiche in tblClienti_AccessiIP_Navigazione (ShopProva:Statistiche)
            if (!ShopProva.Statistiche) { RetVal = 1; IdStat = 0; return; }



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();

                string query = @"INSERT INTO tblClienti_AccessiIP_Navigazione (Dispositivo, DataOra,Agent, TipoServizio, Prodotto, IPAddress, CodRIV ,CoperturaDatiInseriti, Copertura_Esito,PassaggioPaginaDatiAnagrafici,InserimentoDatiAnagrafici, SceltaMetodoPagamento, OrdineEseguito, ContrattoFirmato, AnomaliaCopertura) " +
                        " VALUES (@Dispositivo, GETDATE(),@Agent,'', 'Fiberevolution', @IPAddress, @sCodRiv ,'NO','NO','NO','NO', 'NO', 'NO', 'NO', 'NO'); " +
                        " SELECT SCOPE_IDENTITY(); ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@IPAddress", SqlDbType.VarChar, 50).Value = GetIP().ToString();
                    cmd.Parameters.Add("@Dispositivo", SqlDbType.VarChar, 250).Value = Dispositivo;
                    cmd.Parameters.Add("@sCodRiv", SqlDbType.VarChar, 100).Value = CodRiv;
                    cmd.Parameters.Add("@Agent", SqlDbType.VarChar, 1000).Value = userAgent;

                    try
                    {

                        // Esecuzione della query e recupero dell'ID
                        IdStat = Convert.ToInt32(cmd.ExecuteScalar());
                        RetVal = 0;

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch INSERT INTO tblClienti_AccessiIP_Navigazione", ex.Message.ToString());
                        RetVal = 1;
                    }

                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_Prodotto(int IdStat, string TipoServizio)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();
                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET TipoServizio = @TipoServizio , CoperturaDatiDaInserire = 'SI' WHERE ID = @ID ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    cmd.Parameters.Add("@TipoServizio", SqlDbType.VarChar, 50).Value = TipoServizio;


                    try
                    {

                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione TipoServizio", ex.Message.ToString());

                    }

                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_KOCopertura(int IdStat, string Errore)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();
                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET AnomaliaCopertura = @Errore WHERE ID = @ID ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    cmd.Parameters.Add("@Errore", SqlDbType.VarChar, 50).Value = Errore;


                    try
                    {

                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione AnomaliaCopertura", ex.Message.ToString());

                    }

                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_AggiornaDati(int IdStat, string Campo, string Valore)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente


            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();


                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET " + Campo + " = @Valore WHERE ID = @ID  ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    cmd.Parameters.Add("@Valore", SqlDbType.VarChar, 50).Value = Valore;


                    try
                    {

                        // Esecuzione della query e recupero dell'ID
                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione TipoPagamentoScelto", ex.Message.ToString());
                    }

                }
            }
        }


        // Dic 2026: verifica copertura in anomalia (l'API non risponde): salva l'indirizzo provato senza toccare l'esito,
        // così il back office (Percorso utenti -> Copertura senza esito) può mostrarlo.
        public static void FunctionUpdateNuovoOrdineStat_IndirizzoAnomalia(int IdStat, string Comune, string Indirizzo, string Civico)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente

            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();
                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET Comune = @Comune, Indirizzo = @Indirizzo, Civico = @Civico WHERE ID = @ID AND ISNULL(Copertura_Esito, '') <> 'OK'";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    cmd.Parameters.Add("@Comune", SqlDbType.VarChar, 100).Value = (object)Comune ?? DBNull.Value;
                    cmd.Parameters.Add("@Indirizzo", SqlDbType.VarChar, 100).Value = (object)Indirizzo ?? DBNull.Value;
                    cmd.Parameters.Add("@Civico", SqlDbType.VarChar, 50).Value = (object)Civico ?? DBNull.Value;
                    try
                    {
                        cmd.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione indirizzo anomalia", ex.Message.ToString());
                    }
                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_Copertura(int IdStat, string Comune, string Indirizzo, string Civico, string CoperturaEsito, string Tecnologia)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();

                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET " +
                        "Comune = @Comune, Indirizzo = @Indirizzo, Civico = @Civico," +
                        "CoperturaDatiInseriti = 'SI',  Copertura_Esito = @Copertura_Esito, " +
                        "TipoServizio = @Tecnologia" +
                        "  WHERE ID = @ID  ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {


                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    cmd.Parameters.Add("@Comune", SqlDbType.VarChar, 100).Value = Comune;
                    cmd.Parameters.Add("@Indirizzo", SqlDbType.VarChar, 100).Value = Indirizzo;
                    cmd.Parameters.Add("@Civico", SqlDbType.VarChar, 50).Value = Civico;
                    cmd.Parameters.Add("@Copertura_Esito", SqlDbType.VarChar, 50).Value = CoperturaEsito;
                    cmd.Parameters.Add("@Tecnologia", SqlDbType.VarChar, 50).Value = Tecnologia;


                    try
                    {

                        // Esecuzione della query e recupero dell'ID
                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione copertura", ex.Message.ToString());
                    }

                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_PreDatiAnagrafici(int IdStat)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();
                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET PassaggioPaginaDatiAnagrafici = 'SI'  WHERE ID = @ID ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;


                    try
                    {

                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione PassaggioPaginaDatiAnagrafici", ex.Message.ToString());
                    }

                }
            }
        }


        public static void FunctionUpdateNuovoOrdineStat_DatiAnagrafici(int IdStat, int RifCliente)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();
                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET InserimentoDatiAnagrafici = 'SI', ErroreInserimentoDatiAnagrafici = NULL , SceltaMetodoPagamento = 'SI',  RifCliente = @RifCliente WHERE ID = @ID ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    cmd.Parameters.Add("@RifCliente", SqlDbType.Int).Value = RifCliente;

                    try
                    {

                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione InserimentoDatiAnagrafici", ex.Message.ToString());
                    }

                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_ErroreDatiAnagrafici(int IdStat, string ErroreDati)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();
                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET ErroreInserimentoDatiAnagrafici = @ErroreDati WHERE ID = @ID  ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    if (ErroreDati == "0")
                    {
                        cmd.Parameters.Add("@ErroreDati", SqlDbType.VarChar, 50).Value = DBNull.Value;
                    } else
                    {
                        cmd.Parameters.Add("@ErroreDati", SqlDbType.VarChar, 50).Value = ErroreDati;
                    }



                    try
                    {

                        // Esecuzione della query e recupero dell'ID
                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione ErroreInserimentoDatiAnagrafici", ex.Message.ToString());
                    }

                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_ErrorePagamento(int IdStat, string ErrorePagamento)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();
                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET MetodoPagamentoNonValido = @ErrorePagamento WHERE ID = @ID  ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    if (ErrorePagamento == "0")
                    {
                        cmd.Parameters.Add("@ErrorePagamento", SqlDbType.VarChar, 50).Value = DBNull.Value;
                    } else
                    {
                        cmd.Parameters.Add("@ErrorePagamento", SqlDbType.VarChar, 50).Value = ErrorePagamento;
                    }



                    try
                    {

                        // Esecuzione della query e recupero dell'ID
                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione MetodoPagamentoNonValido", ex.Message.ToString());
                    }

                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_Pagamento(int IdStat, string TipoPagamento)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();
                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET TipoPagamentoScelto = @TipoPagamento WHERE ID = @ID  ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    cmd.Parameters.Add("@TipoPagamento", SqlDbType.VarChar, 50).Value = TipoPagamento;


                    try
                    {

                        // Esecuzione della query e recupero dell'ID
                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione TipoPagamentoScelto", ex.Message.ToString());
                    }

                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_OrdineInserito(int IdStat, string CodiceOrdine)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();

                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET OrdineEseguito = 'SI' , CodiceOrdine = @CodiceOrdine WHERE ID = @ID  ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {


                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    cmd.Parameters.Add("@CodiceOrdine", SqlDbType.VarChar, 100).Value = CodiceOrdine;


                    try
                    {

                        // Esecuzione della query e recupero dell'ID
                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione OrdineEseguito", ex.Message.ToString());
                    }

                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_ContrattoFirmato(string CodiceOrdine)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();
                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET ContrattoFirmato = 'SI' WHERE CodiceOrdine = @CodiceOrdine ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@CodiceOrdine", SqlDbType.VarChar, 100).Value = CodiceOrdine;


                    try
                    {

                        // Esecuzione della query e recupero dell'ID
                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione ContrattoFirmato", ex.Message.ToString());
                    }

                }
            }
        }

        public static void FunctionUpdateNuovoOrdineStat_Error(int IdStat, string ErrorePagina)
        {
            if (!ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                con.Open();
                string query = @"UPDATE tblClienti_AccessiIP_Navigazione SET ErrorePagina = @ErrorePagina WHERE ID = @ID ";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {

                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = IdStat;
                    cmd.Parameters.Add("@ErrorePagina", SqlDbType.VarChar, 50).Value = ErrorePagina;


                    try
                    {

                        cmd.ExecuteNonQuery();

                    } catch (Exception ex)
                    {
                        SendSYSAdmin("Catch UPDATE tblClienti_AccessiIP_Navigazione ErrorePagina", ex.Message.ToString());

                    }

                }
            }
        }

        public class ObjCopertura
        {
            public string Result { get; set; } = "";
            public int NumRisposte { get; set; } = 0;
            public string ParticellaIN { get; set; } = "";
            public string IndirizzoIN { get; set; } = "";
            public string ComuneIN { get; set; } = "";
            public string CivicoIN { get; set; } = "";
            public string IndirizzoOUT { get; set; } = "";
            public string ComuneOUT { get; set; } = "";
            public string CivicoOUT { get; set; } = "";
            public string CapOUT { get; set; } = "";
            public string ProvinciaOUT { get; set; } = "";
            public string ParticellaOUT { get; set; } = "";
            public string IndirizzoOF { get; set; } = "";
            public string ParticellaOF { get; set; } = "";
            public string ComuneOF { get; set; } = "";
            public string CivicoOF { get; set; } = "";
            public String copertura_bts_vula_nga { get; set; } = "";
            public String copertura_bts_nga_vula_ftth { get; set; } = "";
            public String copertura_bts_asimm_eth { get; set; } = "";
            public String copertura_bts_simm_eth { get; set; } = "";
            public String copertura_evsdl_bts_vula_nga { get; set; } = "";
            public String copertura_circuiti_term_eth_fibra_ottica { get; set; } = "";
            public String Copertura_Fastweb_GPON { get; set; } = "";
            public string EDR_bts_asimm_eth { get; set; } = "";
            public string EDR_SLU { get; set; } = "";
            public string EDR_bts_vula_nga { get; set; } = "";
            public double maxVelocitaADSL { get; set; } = 0;
            public double maxVelocitaVDSL { get; set; } = 0;
            public double maxVelocitaEVDSL { get; set; } = 0;
            public double maxVelocitaFtth { get; set; } = 0;
            public double maxVelocitaFWA { get; set; } = 0;
            public int Copertura_Fastweb_ADSL { get; set; } = 0;
            public int Copertura_Fastweb_FTTCAB { get; set; } = 0;
            public int Copertura_Fastweb_ONNET { get; set; } = 0;
            public int Copertura_Fastweb_MIDNET { get; set; } = 0;
            public int bitCopertura_Fastweb_ONNET { get; set; } = 0;
            public int bitCopertura_Fastweb_MIDNET { get; set; } = 0;
            public int ibitCopertura_Fastweb_FTTH { get; set; } = 0;
            public int MiniDSLAM { get; set; } = 0;
            public String Copertura_Fastweb_FTTCAB_VULA { get; set; } = "";
            public double DistanzaADSL { get; set; } = 0;
            public double DistanzaVDSL { get; set; } = 0;
            public bool containsFTTH { get; set; } = false;
            public bool containsADSL { get; set; } = false;
            public bool containsVDSL { get; set; } = false;
            public bool containsVDSL_Pianificato { get; set; } = false;
            public bool bitcontainsVDSLPianificato { get; set; } = false;
            public bool bitcontainsEVDSLPianificato { get; set; } = false;
            public bool containsEVDSL { get; set; } = false;
            public bool containsFibraOttica { get; set; } = false;
            public bool bitcontainsFTTHPianificato { get; set; } = false;
            public String FasciaFibraOttica { get; set; } = "";
            public int FasciaFibraOtticaInt { get; set; } = 0;
            public string OpenFiber { get; set; } = "";
            public int RifNuovaLinea { get; set; } = 0;
            public int iRifCPESelezionata { get; set; } = 0;
            public string CodiceISTAT { get; set; } = "";
            public string AreaBiancaOpen { get; set; } = "";
            public string OpenFiber_ValoreCompleto { get; set; } = "";
            public string OpenFiber_FWA { get; set; } = "";
            public bool bitcontainsOpenFiberPianificato { get; set; } = false;
            public double MaxVelocitaCopertura { get; set; } = 0;
            public string ComuneOpenFiber { get; set; } = "";
            public string STATO_BUILDING { get; set; } = "";
            public string STATO_SCALA_PALAZZINA { get; set; } = "";
            public string Copertura_FWA { get; set; } = "";
            public string Copertura_WILL { get; set; } = "";
            public string sGPONseamless { get; set; } = "";
            public string OpenFiber_POP { get; set; } = "";
            public string RemapOF { get; set; } = "";
            public string RemapOFComune { get; set; } = "";
            public string RemapOFParticella { get; set; } = "";
            public string RemapOFIndirizzo { get; set; } = "";
            public string clli_centrale_olt_bts_vula_nga { get; set; } = "";

            public string eolocoveredstring { get; set; } = "";
            public string eolocovered30string { get; set; } = "";
            public string eolocovered100string { get; set; } = "";
            public string eolocovered200string { get; set; } = "";
            public string eolocovered300string { get; set; } = "";

            public bool easydelivery { get; set; } = false;
            public string scopertura_bts_olt_nga { get; set; } = "";
            public string FibreConnect { get; set; } = "";
        }

        public class Copertura
        {
            [XmlElement(Order = 1)]
            public string Result { get; set; }

            [XmlElement(Order = 2)]
            public string DescResult { get; set; }

            //DATI CUSTOM GENERALI
            [XmlElement(Order = 3)]
            public string ComuneIN { get; set; }

            [XmlElement(Order = 4)]
            public string IndirizzoIN { get; set; }

            [XmlElement(Order = 5)]
            public string CivicoIN { get; set; }

            [XmlElement(Order = 6)]
            public string ComuneOUT { get; set; }

            [XmlElement(Order = 7)]
            public string IndirizzoOUT { get; set; }

            [XmlElement(Order = 8)]
            public string CivicoOUT { get; set; }

            [XmlElement(Order = 9)]
            public string ParticellaOUT { get; set; }

            //ADSL
            [XmlElement(Order = 10)]
            public string copertura_bts_asimm_eth { get; set; }

            [XmlElement(Order = 11)]
            public string EDR_bts_asimm_eth { get; set; }

            [XmlElement(Order = 12)]
            public string distanza_bts_asimm_eth { get; set; }

            [XmlElement(Order = 13)]
            public string VelocitaADSL { get; set; }

            //VDSL
            [XmlElement(Order = 14)]
            public string copertura_bts_vula_nga { get; set; }

            [XmlElement(Order = 15)]
            public string EDR_SLU { get; set; }

            [XmlElement(Order = 16)]
            public string EDR_bts_vula_nga { get; set; }

            [XmlElement(Order = 17)]
            public string distanza_bts_vula_nga { get; set; }


            [XmlElement(Order = 18)]
            public string VelocitaVDSL { get; set; }


            //EVDSL
            [XmlElement(Order = 19)]
            public string copertura_evsdl_bts_vula_nga { get; set; }

            [XmlElement(Order = 20)]
            public string VelocitaEVDSL { get; set; }

            //FTTH
            [XmlElement(Order = 21)]
            public string copertura_bts_nga_vula_ftth { get; set; }

            [XmlElement(Order = 22)]
            public string VelocitaFTTH { get; set; }

            //Fibra Ottica
            [XmlElement(Order = 23)]
            public string copertura_circuiti_term_eth_fibra_ottica { get; set; }

            [XmlElement(Order = 24)]
            public string FasciaFibraOtticaInt { get; set; }

            [XmlElement(Order = 25)]
            public string VelocitaFibraOttica { get; set; }

            //DATI Copertura FASTWEB
            [XmlElement(Order = 26)]
            public string ULLFastwebADSL { get; set; }

            [XmlElement(Order = 27)]
            public string ULLFastwebADSLMiniDSLAM { get; set; }

            [XmlElement(Order = 28)]
            public string ULLFastwebFTTCab { get; set; }

            [XmlElement(Order = 29)]
            public string FastwebVULA { get; set; }

            [XmlElement(Order = 30)]
            public string FastwebGPON { get; set; }

            [XmlElement(Order = 31)]
            public string bitCopertura_Fastweb_FTTH { get; set; }

            //DATI copertura openfiber
            [XmlElement(Order = 32)]
            public string OpenFiber { get; set; }

            [XmlElement(Order = 33)]
            public string AreaBianca { get; set; }

            [XmlElement(Order = 34)]
            public string STATO_BUILDING { get; set; }

            [XmlElement(Order = 35)]
            public string STATO_SCALA_PALAZZINA { get; set; }

            [XmlElement(Order = 36)]
            public string COORDINATE_BUILDING { get; set; }

            [XmlElement(Order = 37)]
            public string POP { get; set; }

            [XmlElement(Order = 38)]
            public string TOTALE_UI { get; set; }

            [XmlElement(Order = 39)]
            public string ID_EGON_CIVICO { get; set; }

            [XmlElement(Order = 40)]
            public string ID_EGON_STRADA { get; set; }

            [XmlElement(Order = 41)]
            public string ComuneOpenFiber { get; set; }

            [XmlElement(Order = 42)]
            public string MaxVelocitaCopertura { get; set; }

            [XmlElement(Order = 43)]
            public string Distanza_Origine { get; set; }

            [XmlElement(Order = 44)]
            public string Copertura_FWA { get; set; }

            [XmlElement(Order = 45)]
            public string Copertura_WILL { get; set; }

            [XmlElement(Order = 46)]
            public string copertura_bts_simm_eth { get; set; }

            [XmlElement(Order = 47)]
            public string FastwebGPONseamless { get; set; }

            [XmlElement(Order = 53)]
            public string RemapOF { get; set; } = "";

            [XmlElement(Order = 54)]
            public string RemapOFComune { get; set; } = "";

            [XmlElement(Order = 55)]
            public string RemapOFParticella { get; set; } = "";

            [XmlElement(Order = 56)]
            public string RemapOFIndirizzo { get; set; } = "";
            public string clli_centrale_olt_bts_vula_nga { get; set; } = "";
            public string FibreConnect { get; set; } = "";
        }


        public class ObjOrdineFinale
        {
            public int iClienteID { get; set; } = 0;
            public int iPagamentoID { get; set; } = 0;
            public string sCodRiv { get; set; }
            public int iProdottoVoxID { get; set; } = 0;
            public string sCodiceOffertaTrafficoStartup { get; set; }
            public int iWorkID_EMail { get; set; } = 0;

            public string sPrefisso { get; set; }
            public string sNumero { get; set; }
            public int iRifTipoLinea { get; set; } = 0;
            public int iRifTipoPresa { get; set; } = 0;

            public string sSedeIndirizzo { get; set; }
            public string sSedeCitta { get; set; }
            public string sSedeCAP { get; set; }
            public string sSedeProv { get; set; }
            public string sIntestatario { get; set; }

            public string sPartitaIVA { get; set; }
            public string sCodiceFiscale { get; set; }
            public string sContatto { get; set; }
            public string sContattoRecapito { get; set; }
            public int bitFast { get; set; } = 0;
            public int iVDSL30 { get; set; } = 0;
            public int iVDSL50 { get; set; } = 0;
            public int iVDSL100 { get; set; } = 0;

            public decimal mImportoSetupII { get; set; } = 0;
            public decimal mCanoneAggiuntivoII { get; set; } = 0;
            public int iRifIPStatici { get; set; } = 0;
            public string sCodiceMigrazione { get; set; } = "";

            public int iListaDirectoryNumbersID { get; set; } = 0;
            public int iNumCLIAggiuntivi { get; set; } = 0;
            public int iVox_CLI_WorkID { get; set; } = 0;
            public int iCPEPrimariaID { get; set; } = 0;
            public string sPrefissoCLI { get; set; }

            public string sSpedNome { get; set; } = "";
            public string sSpedIndirizzo { get; set; } = "";
            public string sSpedCitta { get; set; } = "";
            public string sSpedCAP { get; set; } = "";
            public string sSpedProv { get; set; } = "";
            public int bitPagamVoxAnticipato { get; set; } = 0;
            public int iTipoPagamVoxDilazionato { get; set; } = 0;
            public int bitPagamTrafficoPrepagato { get; set; } = 0;
            public int iTipoPagamTrafficoPosticipato { get; set; } = 0;

            public int iMetodoPagamentoCPE { get; set; } = 0;
            public int iCanaleDistribuzioneID { get; set; } = 0;
            public int iRifAzienda { get; set; } = 1;
            public int iNumeroCanali { get; set; } = 0;
            public int iTipoFonia { get; set; } = 0;
            public string sCarrier { get; set; } = "";

            public string sDownload_ADSL_MIN { get; set; } = "";
            public string sDownload_ADSL_MAX { get; set; } = "";
            public string sDownload_VDSL_MIN { get; set; } = "";
            public string sDownload_VDSL_MAX { get; set; } = "";

            public int iCopertura_Fastweb_ADSL { get; set; } = 0;
            public int iCopertura_Fastweb_FTTCAB { get; set; } = 0;
            public string sEmail_rf_tecnico_voip { get; set; } = "";
            public string sTelefono_rf_tecnico_voip { get; set; }

            public int iRifOrdinePadre { get; set; } = 0;
            public int iRifProdottoADSLID { get; set; } = 0;
            public string sbyPassRecesso { get; set; }
            public int IDLineaDaMigrare { get; set; } = 0;
            public int iRifSottoscrizioneWLR { get; set; } = 0;
            public string sNumeroTC_migrazioneWLR { get; set; }
            public int iTipoMigrazione { get; set; } = 0;

            public string CodiceProdotto { get; set; } = "";
            public string TipoOfferta { get; set; } = "";
            public bool bProdottoConCPE { get; set; } = false;
            public bool bProdottoConVoIP { get; set; } = false;
            public string DescrizioneProdotto { get; set; } = "";
            public string IBAN { get; set; } = "";

            public int iOrdineID { get; set; } = 0;
            public string guidCodiceOrdine { get; set; } = "";
            public string PasswordContratto { get; set; } = "";

            public string CodiceFiscaleIBAN { get; set; } = "";

            public bool ProvaNMesi { get; set; } = false;
            public int MesiPromo { get; set; } = 0;
            public decimal PrezzoNMesi { get; set; } = 0;

            public string DepositoCauzionale { get; set; } = "";
            public string DescrizioneFattura { get; set; } = "";
        }



        public class ObjScontrino
        {

            public decimal AttivazioneAggiuntiva { get; set; } = 0;
            public decimal Attivazione { get; set; } = 0;
            public int NumeroRate { get; set; } = 0;
            public decimal Canone { get; set; } = 0;
            public decimal CanoneSecondoPeriodo { get; set; } = 0;
            public decimal CanoneAggiuntivo { get; set; } = 0;
            public decimal Totale
            {
                get
                {
                    decimal tot = Canone;
                    foreach (ServizioAggiuntivoScontrino ser in ServiziAggiuntivi)
                    {
                        tot += ser.Canone;
                    }
                    return tot;
                }
                set { this.Totale = value; }
            }
            public decimal TotaleSecondoPeriodo
            {
                get
                {
                    decimal tot = CanoneSecondoPeriodo;
                    foreach (ServizioAggiuntivoScontrino ser in ServiziAggiuntivi)
                    {
                        tot += ser.Canone;
                    }
                    return tot;
                }
                set { this.TotaleSecondoPeriodo = value; }
            }

            public int MesiPeriodo { get; set; } = 0;

            public List<ServizioAggiuntivoScontrino> ServiziAggiuntivi { get; set; }


            public string DescrizioneMetodoPag { get; set; } = "";
            public decimal CanoneGestioneMigrazione { get; set; } = -1;
            public string DescrizioneAggiuntiva { get; set; } = "";

        }

        public class ServizioAggiuntivoScontrino
        {
            public string Tipo { get; set; } = "";
            public string Descrizione { get; set; } = "";
            public decimal Canone { get; set; } = 0;
            public bool VisualizzaPrezzoInScontrino { get; set; } = true;
        }

        public class ObjProdottiFromCoperturaIN
        {
            public string sTipoProdotto { get; set; } = "";
            public string sTipoListino { get; set; } = "";
            public string sTipoClientela { get; set; } = "";
            public string sCodiceProdotto { get; set; } = "";
            public string sSottoCodice { get; set; } = "";
            public int iByPassCopertura { get; set; } = 0;
            public int ibitCopertura_Fastweb_ADSL { get; set; } = 0;
            public int ibitCopertura_Fastweb_FTTCAB { get; set; } = 0;
            public int ibitCopertura_Fastweb_FTTH { get; set; } = 0;
            public int ibitMiniDSLAM { get; set; } = 0;
            public string sVULA { get; set; } = "";
            public string sGPON { get; set; } = "";
            public string sOpenFiber { get; set; } = "";
            public string sComune { get; set; } = "";
            public decimal mdownstream_bts_6db_asimm_eth { get; set; } = 0;
            public decimal mdownstream_bts_12db_asimm_eth { get; set; } = 0;
            public decimal mdownstream_bts_vula_nga { get; set; } = 0;
            public decimal mdownstream_evsdl_bts_vula_nga { get; set; } = 0;
            public int ifascia_circuiti_term_eth_fibra_ottica { get; set; } = 0;
            public string scopertura_bts_vula_nga { get; set; } = "";
            public string scopertura_bts_nga_vula_ftth { get; set; } = "";
            public string scopertura_bts_asimm_eth { get; set; } = "";
            public string scopertura_evsdl_bts_vula_nga { get; set; } = "";
            public string scopertura_circuiti_term_eth_fibra_ottica { get; set; } = "";
            public int iLineaNaked { get; set; } = 0;
            public string scopertura_bts_simm_eth { get; set; } = "";
            public string sGPONseamless { get; set; } = "";

            public string scopertura_bts_olt_nga { get; set; } = "";
            public string FibreConnect { get; set; } = "";
        }

        public class ObjCliWorkIN
        {
            public string sPrefisso { get; set; } = "";
            public string sTipoFonia { get; set; } = "";
            public int iNumeroCanali { get; set; } = 0;
            public int iFax { get; set; } = 0;
            public int iGNR { get; set; } = 0;
            public string sCodiceMigrazione { get; set; } = "";
            public string sNumeroDaPortare { get; set; } = "";
            public string sNumeroAggiuntivo1 { get; set; } = "";
            public string sNumeroAggiuntivo2 { get; set; } = "";
            public string sNumeroAggiuntivo3 { get; set; } = "";
            public string sNumeroAggiuntivo4 { get; set; } = "";
            public string sNumeroAggiuntivo5 { get; set; } = "";
            public string sNumeroAggiuntivo6 { get; set; } = "";
            public string sNumeroAggiuntivo7 { get; set; } = "";
            public int iFaxNumeroAggiuntivo1 { get; set; } = 0;
            public int iFaxNumeroAggiuntivo2 { get; set; } = 0;
            public int iFaxNumeroAggiuntivo3 { get; set; } = 0;
            public int iFaxNumeroAggiuntivo4 { get; set; } = 0;
            public int iFaxNumeroAggiuntivo5 { get; set; } = 0;
            public int iFaxNumeroAggiuntivo6 { get; set; } = 0;
            public int iFaxNumeroAggiuntivo7 { get; set; } = 0;
            public int iWorkID { get; set; } = 0;
        }

        public class ObjSSO
        {
            public string sNome { get; set; } = "";
            public string sCognome { get; set; } = "";
            public string sIndirizzo { get; set; } = "";
            public string sCAP { get; set; } = "";
            public string sCitta { get; set; } = "";
            public string sProvincia { get; set; } = "";
            public string sCodiceFiscale { get; set; } = "";
            public string sRagioneSociale { get; set; } = "";
            public string sSedeLegaleIndirizzo { get; set; } = "";
            public string sSedeLegaleCAP { get; set; } = "";
            public string sSedeLegaleCitta { get; set; } = "";
            public string sSedeLegaleProvincia { get; set; } = "";
            public string sTelefono { get; set; } = "";
            public string sEMail { get; set; } = "";
            public string sProdotto { get; set; } = "";
            public string sIPAddress { get; set; } = "";
            public string sAccettazionePrivacy { get; set; } = "";
            public string TipoDocumento { get; set; } = "";
            public string NumeroDocumento { get; set; } = "";
            public string DataRilascioDocumento { get; set; } = "";
            public string DataScadenzaDocumento { get; set; } = "";
            public DateTime DataDiNascita { get; set; }
            public string EnteRilascioDocumento { get; set; } = "";
            public string ComuneDiNascita { get; set; } = "";
            public string ProvinciaDiNascita { get; set; } = "";
        }

        public class CoperturaWireless
        {
            [XmlElement(Order = 1)]
            public string Result { get; set; } = "";

            [XmlElement(Order = 2)]
            public string DescResult { get; set; } = "";

            [XmlElement(Order = 3)]
            public string ComuneIN { get; set; } = "";

            [XmlElement(Order = 4)]
            public string IndirizzoIN { get; set; } = "";

            [XmlElement(Order = 5)]
            public string CivicoIN { get; set; } = "";

            [XmlElement(Order = 6)]
            public string ComuneOUT { get; set; } = "";

            [XmlElement(Order = 7)]
            public string IndirizzoOUT { get; set; } = "";

            [XmlElement(Order = 8)]
            public string CivicoOUT { get; set; } = "";

            [XmlElement(Order = 9)]
            public string ParticellaOUT { get; set; } = "";

            [XmlElement(Order = 10)]
            public string ProvinciaOUT { get; set; } = "";


            public string eolocovered { get; set; } = "";  //true o false


            public string eolocoveredstring { get; set; } = ""; //SI/NO

            public string eolocovered30 { get; set; } = "";  //true o false
            public string eolocovered30string { get; set; } = ""; //SI/NO
            public string eolocovered100 { get; set; } = "";  //true o false
            public string eolocovered100string { get; set; } = ""; //SI/NO
            public string eolocovered200 { get; set; } = "";  //true o false
            public string eolocovered200string { get; set; } = ""; //SI/NO
            public string eolocovered300 { get; set; } = "";  //true o false
            public string eolocovered300string { get; set; } = ""; //SI/NO

        }

    }
}