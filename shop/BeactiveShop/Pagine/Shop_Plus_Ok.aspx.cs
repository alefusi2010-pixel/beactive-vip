using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace ECommerce
{
    public partial class Shop_Plus_Ok : System.Web.UI.Page
    {

        public inc_utility.ObjOrdineFinale objOrdineFinale = new inc_utility.ObjOrdineFinale();
        public inc_utility.ObjScontrino ObjScontrino = new inc_utility.ObjScontrino();
        public DataRow drProdottoFromCopertura;
        public DataTable dtOrdine = new DataTable();

        protected void Page_Load(object sender, EventArgs e)
        {


            if (Session["objOrdineFinale"] != null)
            {
                objOrdineFinale = (inc_utility.ObjOrdineFinale)Session["objOrdineFinale"];

                dtOrdine = inc_utility.FunctionGetDatiContratto(objOrdineFinale.iOrdineID);

                if (Session["Ecomm_ObjScontrino"] != null)
                {
                    ObjScontrino = (inc_utility.ObjScontrino)Session["Ecomm_ObjScontrino"];
                }

                if ( Session["drProdottoFromCopertura"] != null ) {
                    drProdottoFromCopertura = (DataRow)Session["drProdottoFromCopertura"];
                }

                if (objOrdineFinale.iPagamentoID == 9)
                {
                    panelOrdineCompletoBonifico.Visible = true;
                }


                if (objOrdineFinale.IDLineaDaMigrare == 0)
                {

                    if ( objOrdineFinale.iPagamentoID == 10 )//RID
                    {
                        // SHOP PROVA: il flusso RID/SDD (spRID_CreaFlussoEdInviaACliente) parte solo con ShopProva:FlussoRid = true
                        if (ShopProva.FlussoRid) inc_utility.ControlloRidDati(objOrdineFinale.iClienteID, objOrdineFinale.IBAN, objOrdineFinale.CodiceFiscaleIBAN);
                    } 
                    else if ( objOrdineFinale.iPagamentoID == 2 )//bonifico
                      {
                        panelOrdineCompletoBonifico.Visible = true;
                    }
                    /*


                    if ( objOrdineFinale.iPagamentoID == 1 ) // CARTA
                    {
                        string URLCC = "";
                        int iResCC = inc_utility.ControlloCartaDati(objOrdineFinale.iClienteID, ref URLCC);

                        if ( iResCC == 0 || iResCC == 110 ) // Carta non presente per il cliente indicato o presente ma scaduta
                        {
                            // URL Da cambiare
                            LinkCC.NavigateUrl = URLCC;
                            LabelReindirizzaCarta.Text = "Verrai reindirizzato nella pagina di inserimento dati della tua Carta di Credito.";
                            ClientScript.RegisterStartupScript(GetType(), "Do-clickLinkCC", "window.setTimeout(function(){ document.getElementById('LinkCC').click()},1500);", true);

                        }
                    }
                    else if ( objOrdineFinale.iPagamentoID == 2 )//bonifico
                    {
                        panelOrdineCompletoBonifico.Visible = true;
                    }  
                    else if (objOrdineFinale.iPagamentoID == 20 )//Carta credito anticipato
                    {
                        LinkCC.NavigateUrl = "http://cc.activenetwork.it/wooow/wooow_cc.asp?codord=" + objOrdineFinale.guidCodiceOrdine;
                        Page.ClientScript.RegisterClientScriptBlock(typeof(Page), "Do-clickLinkCC", "window.setTimeout(function(){ document.getElementById('LinkCC').click()},0);", true);

                    } else if ( objOrdineFinale.iPagamentoID == 18 )//paypal
                    {
                        string importo = "0";

                        if(objOrdineFinale.PrezzoNMesi > 0 ) {
                            importo = objOrdineFinale.PrezzoNMesi.ToString();
                        } else {
                            importo = drProdottoFromCopertura["AttivazioneIVAEsclusa"].ToString();
                        }

                        string UrlPayPal = "https://www.paypal.com/it/cgi-bin/webscr?" + 
                            "cmd=_xclick" +
                            "&business=amministrazione@activenetwork.it" +
                            "&amount=" + importo.ToString().Replace(",", ".") +
                            "&currency_code=EUR" +
                            "&custom=beactive" +
                            "&item_name=Pagamento BeActive" +
                            "&item_number=" + HttpUtility.UrlEncode(objOrdineFinale.guidCodiceOrdine) +
                            "&rm=1" +
                            "&return=http://pp.activenetwork.it/wooow/wooow_pp_ok.asp";

                         

                        LinkCC.NavigateUrl = UrlPayPal;
                        Page.ClientScript.RegisterClientScriptBlock(typeof(Page), "Do-clickLinkCC", "window.setTimeout(function(){ document.getElementById('LinkCC').click()},100);", true);

                        //ClientScript.RegisterStartupScript(GetType(), "Do-clickLinkCC", "window.setTimeout(function(){ document.getElementById('LinkCC').click()},100);", true);
                    }
                    */
                }

            }
            else
            {
                PanelErrore.Visible = true;
                PanelOrdineCompletato.Visible = false;
                LabelErroreAlert.Text = "Non è stato trovato nessun ordine.";
            }
        }
    }
}