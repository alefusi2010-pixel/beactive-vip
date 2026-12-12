using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Net.Mail;
using System.Web;
using System.Web.Services;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web.Script.Serialization;
using System.Net;
using System.IO;
using System.Xml;
using Newtonsoft.Json;
using System.Xml.Serialization;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using static ECommerce.inc_utility;

namespace ECommerce
{
    public partial class Error : System.Web.UI.Page
    {
        private string myConnectionString = ConfigurationManager.ConnectionStrings["WooowConnectionString"].ConnectionString;

        // err=pda: pagina del contratto aperta senza dati (ricaricata, preferiti, link incompleto).
        // Non e' un errore tecnico: mostriamo un avviso informativo, senza mail al sysadmin
        // e senza segnare la statistica dell'ordine come "errore".
        public bool MostraInfoPda = false;
        public string TestoInfoPda = "";

        protected void Page_Load(object sender, EventArgs e)
        {

            
            String Errore = "";
            Errore = Request.QueryString["err"] != null ? Request.QueryString["err"].ToString() : "";

            if (Errore == "pda")
            {
                MostraInfoPda = true;
                TestoInfoPda = "Il contratto non può essere visualizzato da questo indirizzo.<br /><br />"
                    + "Se hai appena completato l'ordine, è già stato registrato correttamente: "
                    + "ti abbiamo inviato un'email con il link per visualizzare e firmare il contratto.<br /><br />"
                    + "Non trovi l'email? Controlla anche nella cartella spam oppure chiamaci al numero verde 800 131010.<br /><br />"
                    + "<a href='https://beactive.it/'>Torna su Beactive.it</a>";
                return;
            }
            if (Errore != "") {
                PanelErrore.Visible = true;

                if (Errore == "nocodprod") {
                    datierrore.Text = "Nessun codice prodotto indicato";
                }
                else if (Errore == "codprodfail")
                {
                    datierrore.Text = "Codice Prodotto NON valido";
                }
                else if (Errore == "nocodprodsso")
                {
                    datierrore.Text = "Codice Prodotto NON valido";
                }
                else if (Errore == "ErroreLogin")
                {
                    datierrore.Text = "Login Fallita.";
                }
                else if (Errore == "tipocliente")
                {
                    datierrore.Text = "Tipologia di cliente non valida!";
                }
                else if (Errore == "ErroreIscSso")
                {
                    datierrore.Text = "Si è verificato un problema sull'iscrizione, riprova più tardi!";
                }
                else if (Errore == "nocodprodpersonalizza")
                {
                    datierrore.Text = "Codice Prodotto NON valido";
                }
                else if (Errore == "rifclientenonvalido")
                {
                    datierrore.Text = "Cliente non valido!";
                }
                else if (Errore == "errworkid")
                {
                    if (Request.QueryString["retval"] != null && Request.QueryString["retval"].ToString() != "")
                    {
                        datierrore.Text = FunctionErroreiRetVal(Convert.ToInt32(Request.QueryString["retval"]));
                    }
                    else
                    {
                        datierrore.Text = "C'è stato un errore con l'inserimento dei CLI!";
                    }
                    
                    
                }
                else if (Errore == "errordinipadrefiglio")
                {
                    datierrore.Text = "C'è stato un errore con la scelta delle linee VoIP collegate a un ordine XDSL!";
                }
                else if (Errore == "errprefisso")
                {
                    datierrore.Text = "C'è stato un errore con la scelta del prefisso!";
                }
                else if (Errore == "errcpe")
                {
                    datierrore.Text = "C'è stato un errore con la scelta dell'apparato!";
                }
                else if (Errore == "errpag")
                {
                    datierrore.Text = "C'è stato un errore con la scelta del pagamento!";
                }
                else if (Errore == "erraggiornacampo")
                {
                    datierrore.Text = "C'è stato un errore con l'aggiornamento del campo: "+ Request.QueryString["campo"]+"!";
                }
                else if (Errore == "errordine")
                {
                    datierrore.Text = "C'è stato un errore con l'inserimento dell'ordine a sistema. Riprova più tardi.";
                }
                else if (Errore == "erripcheck")
                {
                    datierrore.Text = "Troppi tentativi eseguiti dal tuo IP. Riprova più tardi.";
                }
                else if(Errore == "errmagg")
                {
                    datierrore.Text = "C'è stato un errore con la maggiorazione.";
                }
                else if (Errore == "pda")
                {
                    datierrore.Text = "Nessun contratto trovato.";
                }
                else if (Errore == "pda_codord")
                {
                    datierrore.Text = "Codice Ordine non valido.";
                }
                else if (Errore == "pda_login")
                {
                    datierrore.Text = "Codice ordine e password contratti non validi.";
                }
                else if (Errore == "pda_sign")
                {
                    datierrore.Text = "Si è verificato un errore con la firma digitale del documento. Una segnalazione è già stata inoltrata alla sezione sviluppo. Riprovare più tardi.";
                }
                else if (Errore == "pda_recesso")
                {
                    datierrore.Text = "Si è verificato un errore con la proposta commerciale del recesso.";
                }
                else if (Errore == "pda_recesso_1000")
                {
                    datierrore.Text = "Proposta non esistente .";
                }
                else if (Errore == "pda_recesso_2000")
                {
                    datierrore.Text = "Proposta con preferenza gia espressa.";
                }
                else if (Errore == "pda_recesso_3000")
                {
                    datierrore.Text = "Valore Esito NON valido .";
                }
                else if (Errore == "session")
                {
                    datierrore.Text = "Siamo spiacenti, la sessione di lavoro è scaduta.";
                    ClientScript.RegisterStartupScript(GetType(), "Do-click", "window.setTimeout(window.location.replace('https://www.beactive.it'),0);", true);


                }
                else
                {
                    datierrore.Text = "Errore sconosciuto. Una segnalazione è già stata inoltrata alla sezione sviluppo.";
                }

                

                SendSYSAdmin("Pagina Errore ", Errore);


            }
            else if (Request.QueryString["retval"] != null && Request.QueryString["retval"].ToString() != "")
            {
                PanelErrore.Visible = true;
                datierrore.Text = FunctionErroreiRetVal(Convert.ToInt32(Request.QueryString["retval"]));
            }
            else if (Request.QueryString["succ"] != null && Request.QueryString["succ"].ToString() != "")
            {
                PanelSuccesso.Visible = true;
                String successo = "";
                successo = Request.QueryString["succ"] != null ? Request.QueryString["succ"].ToString() : "";

                if (successo == "pda_recesso_ok")
                {
                    LabelSuccesso.Text = "La tua scelta è stata registrata con successo! ";
                }
            }
            else
            {
                PanelErrore.Visible = true;
                datierrore.Text = "Si è verificato un problema. <a href='https://beactive.it/'>Clicca qui</a> per tornare su Beactive.it.";
            }



            if (Session["IdStatisticheFiber"] != null)
            {
                if(Errore == "")
                {
                    Errore = "SI";
                }
                else
                {
                    Errore = "SI " + Errore;
                }

                inc_utility.FunctionUpdateNuovoOrdineStat_Error(Convert.ToInt32(Session["IdStatisticheFiber"]), Errore);
            }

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
            }
            catch (Exception ex)
            {
                //print("Exception in sendEmail:" + ex.Message);
                result = 0;
            }
            return result;
        }

        protected void Page_Error(object sender, EventArgs e)
        {
            Exception ex = Server.GetLastError();
            SendSYSAdmin("Errore Sconosciuto Error.aspx", ex.ToString());
            
        }

        public string FunctionErroreiRetVal(int CodiceErrore)
        {
            string StringaErrore = "";



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "SELECT Descrizione FROM qryErroriECommerce WHERE Codice = @CodiceErrore";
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
                    }
                    catch (Exception ex)
                    {
                        SendSYSAdmin("catch Select CPE qryErroriECommerce", ex.Message.ToString());
                    }

                }
            }


            return StringaErrore;
        }

        public string FunctionErroreiRetValProv(int CodiceErrore)
        {
            string StringaErrore = "";



            using (SqlConnection con = new SqlConnection(myConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand())
                {
                    cmd.CommandText = "SELECT Descrizione FROM WooowProvisioning.dbo.tblErroriProvisioning WHERE Codice = @CodiceErrore";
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
                    }
                    catch (Exception ex)
                    {
                        SendSYSAdmin("catch Select CPE qryErroriECommerce", ex.Message.ToString());
                    }

                }
            }
            return StringaErrore;
        }
    }
}