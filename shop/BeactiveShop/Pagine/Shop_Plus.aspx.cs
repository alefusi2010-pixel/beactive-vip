using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Services;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web.Configuration;
using System.Text.RegularExpressions;

namespace ECommerce
{
    public partial class Shop_Plus : System.Web.UI.Page
    {

        public inc_utility.ObjOrdineFinale objOrdineFinale = new inc_utility.ObjOrdineFinale();
        public inc_utility.ObjScontrino ObjScontrino = new inc_utility.ObjScontrino();
        public inc_utility.ObjCopertura objCopertura = new inc_utility.ObjCopertura();
        public DataRow drProdottoFromCopertura;
        public DataTable dtPagamenti = new DataTable();

        public string GraficoMaxVelocita = "";
        public string GraficoVelocitaPresunta = "";
        public string GraficoPercentualeVelocitaPresunta = "";
        public string GraficoVelocitaUpload = "";
        public string DescrizioneDettaglioCopertura = "";
        public string DescrizioneDettaglioCoperturaAreaBianca = "";
        public string imgBollinoCopetura = "";

        public string PrezzoProvaNMesi = "";
        public string PrezzoBiennale = "";

        public double IVA = 1.22;

        public bool ProvaNMesiDisponibile = false;
        public bool BiennaleDisponibile = false;

        // PREZZI BEACTIVE
        public double PrezzoPromoFiberBase = 13.90;
        public double PrezzoPromoFiberFull = 15.90;
        public double PrezzoPromoFiberPlus = 17.90;

        // f_4 / f_5 (dic 2026): IperFiber e IperFiber Mobile, solo canale Beactive (vedi CanaleIperAmmesso)
        public double PrezzoPromoIper = 17.90;
        public double PrezzoPromoIperMobile = 19.90;
        public decimal AttivazioneIper = 29.90m, AttivazioneIperAreaBianca = 29.90m; // GRIGLIA 12/12/2026 (prima 39 / 29,90)
        public decimal AttivazioneIperMobile = 29.90m, AttivazioneIperMobileAreaBianca = 29.90m; // GRIGLIA 12/12/2026 (prima 49 / 39,90)

        public double PrezzoPromoFiberBaseFacile = 15.50;
        public double PrezzoPromoFiberFullFacile = 15.50;
        public double PrezzoPromoFiberPlusFacile = 15.50;

        public double PrezzoPromoFiberBaseMol = 15.50;
        public double PrezzoPromoFiberFullMol = 15.50;
        public double PrezzoPromoFiberPlusMol = 15.50;

        public double? PrezzoPromoCDPrimoPeriodo = null; // 12.90; //PREZZO OFFERTA BASE
        public double? PrezzoPromoFTTCPrimoPeriodo = null; // 9.90; //PREZZO OFFERTA BASE
        public double? PrezzoPromoCDPrimoPeriodoFacile = 14.90; //PREZZO OFFERTA BASE
        public double? PrezzoPromoCDPrimoPeriodoMol = 14.90; //PREZZO OFFERTA BASE

        public double? PrezzoPromoCDSecondoPeriodo = null;// 21.90;   //PREZZO OFFERTA BASE
        public double? PrezzoPromoFTTCSecondoPeriodo = null;//21.90; //PREZZO OFFERTA BASE

        public double? PrezzoPromoCDSecondoPeriodoFacile = 21.90;   //PREZZO OFFERTA BASE
        public double? PrezzoPromoCDSecondoPeriodoMol = 21.90;   //PREZZO OFFERTA BASE

        public double? AttivazionePromoCD = null;
        public double? AttivazionePromoCDFacile = 29.50;
        public double? AttivazionePromoCDMol = 26.50;


        public double DepositoCauzionale = 20;
        public double DepositoCauzionaleFacile = 15;
        public double DepositoCauzionaleMol = 15;

        public double SpeseIncasso = 0.9;
        public double SpeseIncassoFacile = 0;
        public double SpeseIncassoMol = 0.9;

        public bool ProdottoBaseAbilitato = true;
        public bool ProdottoFullAbilitato = true;
        public bool ProdottoPlusAbilitato = false;

        // ---- IperFiber (f_4) e IperFiber Mobile (f_5) ----
        // Finché procedure SQL e profilo 2500 non sono pronti restano spente in produzione:
        // si vedono solo aprendo lo shop con ?test=1 (Session["ProdottoControlloIP"] = "TEST").
        // Al go-live: IperInVendita = true.
        public const bool IperInVendita = true;

        private bool CanaleIperAmmesso()
        {
            if (Session == null || Session["CodRiv"] == null) return false;
            string cr = Session["CodRiv"].ToString().ToUpper();
            if (cr.Contains("FACILE") || cr.EndsWith("MOL")) return false; // solo Beactive
            if (Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"]) return false;
            // 08/12/2026 (silvia): finché beactive.vip non è pubblico IperFiber si vende solo a chi arriva dal sito vip (tema vip)
            return (IperInVendita && Site_Plus.CalcolaTemaVip(Context)) || (Session["ProdottoControlloIP"] as string) == "TEST";
        }
        public bool ProdottoIperAbilitato { get { return CanaleIperAmmesso(); } }
        public bool ProdottoIperMobileAbilitato { get { return CanaleIperAmmesso(); } }
        // ===================== OPZIONE GAMING (dic 2026) =====================
        // +1,50 euro al mese IVA inclusa e FRITZ!Box 4690 al posto del modem standard, come su beactive.vip.
        // Si sceglie nel risultato della copertura (Full, IperFiber, IperFiber Mobile in FTTH, canale Beactive).
        // CpeGaming4690 = ID del FRITZ!Box 4690 (246, confermato da silvia 7/12/2026). Con 0 l'opzione non compare.
        // Alla conferma lo shop chiede la riga del 4690 a spWEB_Prodotto_CPE_NEW con il tag '@GAMING@' (metodo di pagamento CPE).
        public const int CpeGaming4690 = 246;
        public const decimal CanoneGaming = 1.50m;

        // dic 2026: canale Beactive (non Facile, non MOL). Le novità di dicembre valgono solo qui.
        protected bool CanaleBeactive
        {
            get
            {
                string codRiv = Session["CodRiv"] != null ? Session["CodRiv"].ToString() : "";
                return !codRiv.Contains("FACILE") && !codRiv.EndsWith("MOL");
            }
        }

        protected bool GamingDisponibile
        {
            get
            {
                if (CpeGaming4690 <= 0 || objOrdineFinale == null || drProdottoFromCopertura == null) return false;
                if (!Site_Plus.CalcolaTemaVip(Context)) return false; // 08/12/2026 (silvia): solo per chi arriva da beactive.vip
                string o = objOrdineFinale.TipoOfferta ?? "";
                if (o != "f_2" && o != "f_4" && o != "f_5") return false;
                string codRiv = Session["CodRiv"] != null ? Session["CodRiv"].ToString() : "";
                if (codRiv.Contains("FACILE") || codRiv.EndsWith("MOL")) return false;
                if (Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"]) return false;
                int vel;
                return int.TryParse(drProdottoFromCopertura["MaxVelocitaProfilo"].ToString(), out vel) && vel >= 1000; // solo FTTH: il 4690 non ha modem
            }
        }

        // alla conferma: applica o toglie l'opzione secondo la scelta del cliente (casella OpzioneGaming)
        private void ApplicaOpzioneGaming()
        {
            bool scelta = GamingDisponibile && Request.Form["OpzioneGaming"] == "1";
            bool applicata = (Session["OpzioneGamingApplicata"] as bool?) == true;
            if (scelta == applicata) return;

            decimal delta = scelta ? CanoneGaming : -CanoneGaming;
            foreach (string col in new[] { "CanoneMensileIVAInclusa", "CanoneMensileIVAEsclusa", "CanoneMensileSecondoPeriodoIVAInclusa", "CanoneMensileSecondoPeriodoIVAEsclusa" })
            {
                decimal v;
                if (decimal.TryParse(drProdottoFromCopertura[col].ToString(), out v) && v > 0) drProdottoFromCopertura[col] = v + delta;
            }
            ObjScontrino.Canone += delta;
            if (ObjScontrino.CanoneSecondoPeriodo > 0) ObjScontrino.CanoneSecondoPeriodo += delta;

            if (scelta)
            {
                Session["CpePrimaPrimaDelGaming"] = objOrdineFinale.iCPEPrimariaID;
                Session["MetodoCpePrimaDelGaming"] = objOrdineFinale.iMetodoPagamentoCPE;
                objOrdineFinale.iCPEPrimariaID = CpeGaming4690;
                try
                {
                    // riga del 4690 dalla procedura CPE (tag '@GAMING@'): se la procedura non la restituisce resta il metodo di pagamento attuale
                    DataTable dtDP = inc_utility.FunctionDatiProfilo(objOrdineFinale.CodiceProdotto);
                    string codprod = "@GAMING@@" + objOrdineFinale.TipoOfferta + "@" + objOrdineFinale.CodiceProdotto + "#" + (objCopertura.Copertura_Fastweb_GPON.ToUpper() == "ATTIVO" || objCopertura.sGPONseamless.ToUpper() == "ATTIVO" ? "NO" : objCopertura.OpenFiber_ValoreCompleto);
                    DataTable dtGaming = inc_utility.FunctionGetApparati(Convert.ToInt32(dtDP.Rows[0]["RifListinoCPE"]), codprod, Convert.ToInt32(dtDP.Rows[0]["RifProdottoMobileBundle"]), objOrdineFinale.iRifProdottoADSLID, 1, 0, 0, 0, "P");
                    foreach (DataRow dr in dtGaming.Rows)
                    {
                        if (Convert.ToInt32(dr["RifProdottoCPE"]) == CpeGaming4690) { objOrdineFinale.iMetodoPagamentoCPE = Convert.ToInt32(dr["MetodoPagamentoCPE"]); break; }
                    }
                } catch (Exception ex)
                {
                    inc_utility.SendSYSAdmin("Opzione Gaming: riga FRITZ!Box 4690 non letta da spWEB_Prodotto_CPE_NEW", ex.Message);
                }
                ObjScontrino.ServiziAggiuntivi.Add(new inc_utility.ServizioAggiuntivoScontrino { Canone = 0, Descrizione = "Opzione Gaming (FRITZ!Box 4690)", Tipo = "INFO", VisualizzaPrezzoInScontrino = false });
                // 12/12/2026: anche la riga del modem nello scontrino diventa il 4690
                var cpeScontrino = ObjScontrino.ServiziAggiuntivi.FirstOrDefault(s => s.Tipo == "CPE");
                if (cpeScontrino != null && CanaleBeactive)
                {
                    Session["ModemScontrinoPrimaDelGaming"] = cpeScontrino.Descrizione;
                    cpeScontrino.Descrizione = "Modem " + NomeModemCpe(CpeGaming4690, "");
                }
            } else
            {
                if (Session["CpePrimaPrimaDelGaming"] != null) objOrdineFinale.iCPEPrimariaID = (int)Session["CpePrimaPrimaDelGaming"];
                if (Session["MetodoCpePrimaDelGaming"] != null) objOrdineFinale.iMetodoPagamentoCPE = (int)Session["MetodoCpePrimaDelGaming"];
                ObjScontrino.ServiziAggiuntivi.RemoveAll(s => s.Descrizione == "Opzione Gaming (FRITZ!Box 4690)");
                var cpeScontrino = ObjScontrino.ServiziAggiuntivi.FirstOrDefault(s => s.Tipo == "CPE");
                if (cpeScontrino != null && Session["ModemScontrinoPrimaDelGaming"] is string) cpeScontrino.Descrizione = (string)Session["ModemScontrinoPrimaDelGaming"];
            }

            Session["OpzioneGamingApplicata"] = scelta;
            Session["drProdottoFromCopertura"] = drProdottoFromCopertura;
            Session["Ecomm_ObjScontrino"] = ObjScontrino;
        }

        private bool OffertaIper { get { return objOrdineFinale != null && (objOrdineFinale.TipoOfferta == "f_4" || objOrdineFinale.TipoOfferta == "f_5"); } }
        // IPERFIBER dic 2026: testi velocità per la pagina (2,5 Giga per f_4/f_5)
        protected string TestoVelocitaFritz { get { return OffertaIper ? "2,5 Giga" : "1 Giga"; } }

        // ===================== BANNER VERDE E MODEM NELLO SCONTRINO (12/12/2026, silvia) =====================
        // Il banner verde del tema vip (Site_Plus.Master, sezione vip-intro) mostra le caratteristiche dell'offerta scelta,
        // con i testi delle card offerte di beactive.vip (fonte unica). Prima della scelta resta il testo generico.
        // Nello scontrino "Modem Evoluto" diventa il modello vero, preso dall'ID CPE restituito da spWEB_Prodotto_CPE_NEW
        // (FTTH 4630, FTTC 7630, Gaming 4690...). Facile e MOL restano come prima ("Modem Evoluto").
        public static string NomeModemCpe(int idCpe, string prodottoCpe)
        {
            switch (idCpe)
            {
                case 240: return "FRITZ!Box 4630 Wi-Fi 7";
                case 246: return "FRITZ!Box 4690 Wi-Fi 7";
                case 243: return "FRITZ!Box 7630";
                case 158: return "FRITZ!Box 7530 AX";
                case 120: return "FRITZ!Box 7530";
                case 122: return "FRITZ!Box 7590";
            }
            // altri apparati: nome della procedura CPE senza "Fon" (es. "FRITZ!Box Fon 7430" -> "FRITZ!Box 7430")
            return Regex.Replace(prodottoCpe ?? "", @"\bFon\s+", "").Trim();
        }

        private string DescrizioneModemScontrino(DataRow drCPE)
        {
            try
            {
                if (!CanaleBeactive) return "Modem Evoluto";
                string nome = NomeModemCpe(Convert.ToInt32(drCPE["RifProdottoCPE"]), drCPE.Table.Columns.Contains("ProdottoCPE") ? drCPE["ProdottoCPE"].ToString() : "");
                return nome.Length > 0 ? "Modem " + nome : "Modem Evoluto";
            } catch
            {
                return "Modem Evoluto";
            }
        }

        public class BannerOffertaVip
        {
            public string Titolo = "";
            public List<string> Chips = new List<string>(); // HTML già pronto
        }

        // null = nessuna offerta scelta (o elenco offerte a video): il master mostra il testo generico
        public BannerOffertaVip BannerOfferta
        {
            get
            {
                try
                {
                    if (PanelOfferte.Visible || PanelOfferteSpecial.Visible) return null;
                    var ord = objOrdineFinale ?? Session["objOrdineFinale"] as inc_utility.ObjOrdineFinale;
                    if (ord == null || string.IsNullOrEmpty(ord.DescrizioneProdotto)) return null;
                    string o = ord.TipoOfferta ?? "";
                    if (o != "f_1" && o != "f_2" && o != "f_3" && o != "f_4" && o != "f_5") return null;
                    bool iper = o == "f_4" || o == "f_5";

                    // dopo la verifica copertura: tecnologia e modem veri (con offerta appena scelta i dati vecchi non contano)
                    bool coperturaFatta = drProdottoFromCopertura != null && !PanelVerificaCoperturaNew.Visible && !PanelVerificaCopertura.Visible;
                    int vel = 0;
                    if (coperturaFatta) int.TryParse(drProdottoFromCopertura["MaxVelocitaProfilo"].ToString(), out vel);
                    bool fttc = vel > 0 && vel < 1000;

                    var b = new BannerOffertaVip { Titolo = ord.DescrizioneProdotto };
                    // 12/12/2026 (silvia): testi identici alle card offerte di beactive.vip
                    const string giu = "<i aria-hidden=\"true\">&darr;</i> ";
                    if (fttc)
                        b.Chips.Add(giu + "Fino a " + vel + " Mega in download"); // il sito non descrive la FTTC
                    else if (iper)
                        b.Chips.Add(giu + "2,5 Giga download &middot; &uarr; 1 Giga upload");
                    else if (o == "f_1" || o == "f_2")
                        b.Chips.Add(giu + "1 Giga download &middot; &uarr; 1 Giga upload &middot; Simmetrica");
                    else
                        b.Chips.Add(giu + "Fino a 1 Giga");

                    // modem: quello del sito (4630), oppure quello assegnato dalla procedura dopo la copertura (es. FTTC, Gaming)
                    string modem = coperturaFatta && ord.iCPEPrimariaID > 0 ? NomeModemCpe(ord.iCPEPrimariaID, "") : "";
                    if (modem.Length == 0) modem = "FRITZ!Box 4630 Wi-Fi 7";

                    if (o == "f_1")
                    {
                        // 12/12/2026 (silvia): Base senza VoIP, quindi niente "Chiamate illimitate" anche se la card del sito le indica
                        b.Chips.Add("Assistenza: presa in carico in 4 ore");
                        b.Chips.Add("App dedicata Smart");
                        b.Chips.Add("Usi il tuo modem");
                    } else if (o == "f_2")
                    {
                        b.Chips.Add("Chiamate illimitate verso fissi e mobili");
                        b.Chips.Add(HttpUtility.HtmlEncode(modem) + " incluso");
                        b.Chips.Add("Assistenza: presa in carico in 4 ore");
                        b.Chips.Add("App dedicata Smart");
                    } else if (o == "f_4")
                    {
                        // 12/12/2026 (silvia): una riga per concetto, senza ripetere la velocità
                        b.Chips.Add("QoS prioritario");
                        b.Chips.Add(HttpUtility.HtmlEncode(modem) + " e chiamate illimitate");
                        b.Chips.Add("Assistenza in 1 ora, anche proattiva");
                        b.Chips.Add("Flexy: fino a 40 giorni l'anno senza canone");
                        b.Chips.Add("App dedicata Evoluta");
                    } else if (o == "f_5")
                    {
                        b.Chips.Add("SIM o eSIM: 200 Giga, minuti illimitati, 100 SMS");
                        b.Chips.Add(HttpUtility.HtmlEncode(modem) + " e chiamate illimitate");
                        b.Chips.Add("QoS, Flexy e assistenza in 1 ora");
                        b.Chips.Add("App dedicata Evoluta");
                    } else
                    {
                        // f_3 Plus: non è sul sito, testi della card dello shop
                        if (ord.bProdottoConCPE) b.Chips.Add(coperturaFatta && ord.iCPEPrimariaID > 0 ? HttpUtility.HtmlEncode(modem) + " incluso" : "Modem FRITZ!Box incluso");
                        if (ord.bProdottoConVoIP) b.Chips.Add("Chiamate illimitate");
                    }
                    return b;
                } catch
                {
                    return null;
                }
            }
        }
        protected string VelocitaRiepilogoMega { get { return OffertaIper ? "2500" : (drProdottoFromCopertura != null ? drProdottoFromCopertura["MaxVelocitaProfilo"].ToString() : ""); } }

        // PREZZI BEACTIVE.VIP (dic 2026): chi arriva dal nuovo sito paga i prezzi pubblicati lì.
        // Per offerta: canone primi mesi, canone dopo, attivazione, attivazione in area bianca (IVA inclusa). Griglia silvia 12/12/2026.
        private static readonly Dictionary<string, decimal[]> PrezziVip = new Dictionary<string, decimal[]>
        {
            // GRIGLIA SECONDI PERIODI 12/12/2026: canone dopo i 6 mesi da griglia (FTTC = FTTH; Open Fiber CD 1 euro in meno, vedi ApplicaPrezziVip)
            { "f_1", new decimal[] { 13.90m, 21.90m, 29.90m, 9.90m } }, // FiberEvolution Base (prima 24,90; attivazione prima 29 / 19,90)
            { "f_2", new decimal[] { 15.90m, 23.90m, 29.90m, 9.90m } }, // FiberEvolution Full (prima 25,90; attivazione prima 29 / 19,90)
            { "f_4", new decimal[] { 17.90m, 25.90m, 29.90m, 29.90m } }, // IperFiber (prima 27,90; attivazione prima 39 / 29,90)
            { "f_5", new decimal[] { 19.90m, 29.90m, 29.90m, 29.90m } }, // IperFiber Mobile (attivazione prima 49 / 39,90)
        };

        // Mettere a true SOLO dopo aver aggiornato spWEB_Ordini_CreaNuovo_Vox_Profilo (riconosce @VIP@ / @VIPAB@ nel CodRiv).
        // Finché è false l'attivazione nel totale ordine resta quella calcolata dalla procedura attuale.
        public const bool SpOrdineGestisceVip = true;

        // Mettere a true SOLO dopo aver aggiornato spWEB_ProdottiFromCopertura (riconosce @f_4@ / @f_5@ davanti al codice prodotto).
        // Finché è false IperFiber usa le righe copertura di FiberEvolution (profilo 1000) come oggi.
        public const bool SpCoperturaGestisceIper = true;

        // IperFiber Mobile (f_5): ordine mobile in bundle al Vox (spWEB_Ordini_CreaNuovo_Mobile + spWEB_Ordini_OrdineInBundle).
        // Finché è false i dati SIM si raccolgono ma l'ordine mobile non si crea: arriva una mail a SYSAdmin per crearlo a mano.
        public const bool SimInBundleAttiva = true;
        // ID prodotto mobile della SIM 200 Giga (8454 confermato da silvia 7/12/2026, per ora)
        public const int ProdottoMobileIperMobile = 8454;

        // tag offerta da mettere davanti al codice prodotto nelle chiamate a spWEB_ProdottiFromCopertura
        private string TagOffertaCopertura()
        {
            return SpCoperturaGestisceIper && OffertaIper ? "@" + objOrdineFinale.TipoOfferta + "@" : "";
        }

        private bool IngressoVip
        {
            get
            {
                if (Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"]) return false;
                string codRiv = Session["CodRiv"] != null ? Session["CodRiv"].ToString() : "";
                if (codRiv.Contains("FACILE") || codRiv.EndsWith("MOL")) return false;
                return Site_Plus.CalcolaTemaVip(Context);
            }
        }

        // Ordine mobile della SIM di IperFiber Mobile, legato all'ordine Vox (stesso schema del vecchio shop Product.aspx)
        private void CreaSimInBundleIperMobile()
        {
            Func<string, string> campo = nome => (Request[nome] ?? "").Trim();
            bool portabilita = campo("SimIper_Portabilita") == "1";
            string riepilogo = "Ordine Vox " + objOrdineFinale.iOrdineID + " - " + objOrdineFinale.sIntestatario
                + " - " + (campo("SimIper_Tipo") == "esim" ? "eSIM" : "SIM fisica")
                + " - documento: " + campo("SimIper_TipoDocumento") + " " + campo("SimIper_NumeroDocumento")
                + (portabilita ? " - portabilita: " + campo("SimIper_Numero") + " " + campo("SimIper_Operatore") + " ICCID " + campo("SimIper_ICCID") : " - numero nuovo");

            if (!SimInBundleAttiva)
            {
                inc_utility.SendSYSAdmin("IperFiber Mobile: creare a mano l'ordine mobile della SIM", riepilogo);
                return;
            }

            var sim = new inc_utility.ObjSimBundle
            {
                Intestatario = objOrdineFinale.sIntestatario,
                CodiceFiscale = objOrdineFinale.sCodiceFiscale,
                PartitaIVA = objOrdineFinale.sPartitaIVA,
                Contatto = objOrdineFinale.sContatto,
                ContattoRecapito = objOrdineFinale.sContattoRecapito,
                TipoDocumento = campo("SimIper_TipoDocumento"),
                NumeroDocumento = campo("SimIper_NumeroDocumento"),
                Note = campo("SimIper_Tipo") == "esim" ? "eSIM" : "SIM fisica",
                TipoSim = 1,
                NumeroPortato = portabilita ? campo("SimIper_Numero") : "",
                Operatore = portabilita ? campo("SimIper_Operatore") : "",
                ICCID = portabilita ? campo("SimIper_ICCID") : "",
                UbicazioneComune = objOrdineFinale.sSedeCitta,
                UbicazioneIndirizzo = objOrdineFinale.sSedeIndirizzo,
                UbicazioneProvincia = objOrdineFinale.sSedeProv,
                UbicazioneCAP = objOrdineFinale.sSedeCAP
            };

            int workID = inc_utility.FunctionMobilePreparaSIM(sim, 0);
            int ordineMobile = workID == 0 ? 0 : inc_utility.FunctionCreaOrdineMobileInBundle(
                objOrdineFinale.iClienteID, objOrdineFinale.iPagamentoID, Session["CodRiv"] != null ? Session["CodRiv"].ToString() : "",
                ProdottoMobileIperMobile, workID, objOrdineFinale.bitPagamVoxAnticipato, objOrdineFinale.iOrdineID);

            // l'ordine Vox resta valido anche se la SIM non va: avviso per crearla a mano
            if (ordineMobile == 0)
            {
                inc_utility.SendSYSAdmin("IperFiber Mobile: ordine mobile NON creato, crearlo a mano", riepilogo);
            }
        }

        // per la pagina .aspx: true se la grafica e i prezzi sono quelli di beactive.vip
        protected bool TemaVipAttivo { get { return IngressoVip; } }

        // Dettagli delle card offerta come sul sito beactive.vip (velocità, etichetta, prezzo dopo i 6 mesi, attivazione).
        // Restituisce "" per gli altri ingressi, quindi le card standard non cambiano.
        protected string BoxVipExtra(string offerta)
        {
            if (!PrezziVip.ContainsKey(offerta) || !IngressoVip) return "";
            decimal[] p = PrezziVip[offerta];
            bool iper = offerta == "f_4" || offerta == "f_5";
            string pill = offerta == "f_5" ? "+ SIM 200 Giga" : (iper ? "Premium · QoS" : "Simmetrica");
            return "<div class=\"vip-box-extra\">"
                + "<div class=\"vip-speeds\"><span><b><i>&darr;</i> " + (iper ? "2,5 Giga" : "1 Giga") + "</b><small>download</small></span>"
                + "<span><b><i>&uarr;</i> 1 Giga</b><small>upload</small></span></div>"
                + "<div class=\"vip-pill" + (iper ? " vip-pill-iper" : "") + "\">" + pill + "</div>"
                + "<div class=\"vip-poi\">Poi da " + EuroVip(p[1] - 1m) + "/mese</div>" // GRIGLIA 12/12/2026: prima della copertura il secondo periodo più basso (Open Fiber CD)
                + "<div class=\"vip-att\">Attivazione " + EuroVip(p[2]) + (p[3] != p[2] ? " &middot; " + EuroVip(p[3]) + " in area bianca" : "") + "</div>"
                + "</div>";
        }

        private static string EuroVip(decimal importo)
        {
            var it = new System.Globalization.CultureInfo("it-IT");
            return (importo == Math.Floor(importo) ? importo.ToString("0", it) : importo.ToString("0.00", it)) + " &euro;";
        }

        // GRIGLIA SECONDI PERIODI 12/12/2026: Open Fiber CD = area bianca (SI2) e nessuna copertura Fastweb GPON/seamless attiva
        // (come il codice '#...' passato a spWEB_Prodotto_CPE_NEW)
        private bool OpenFiberCDGriglia
        {
            get
            {
                if (objCopertura == null) return false;
                if ((objCopertura.Copertura_Fastweb_GPON ?? "").ToUpper() == "ATTIVO" || (objCopertura.sGPONseamless ?? "").ToUpper() == "ATTIVO") return false;
                return (objCopertura.OpenFiber_ValoreCompleto ?? "").ToUpper().StartsWith("SI2");
            }
        }

        // Applica i prezzi di beactive.vip a riga prodotto e scontrino (chiamata da FunctionShowPanelDettagliCopertura)
        private void ApplicaPrezziVip()
        {
            Session["PrezziVip"] = null;
            if (objOrdineFinale == null || !PrezziVip.ContainsKey(objOrdineFinale.TipoOfferta ?? "") || !IngressoVip) return;

            decimal[] p = PrezziVip[objOrdineFinale.TipoOfferta];
            bool areaBianca = objCopertura != null && objCopertura.AreaBiancaOpen == "SI";
            decimal attivazione = areaBianca ? p[3] : p[2];
            // GRIGLIA SECONDI PERIODI 12/12/2026: Open Fiber CD (SI2, senza Fastweb attivo) 1 euro in meno sul secondo periodo,
            // stessa regola di spWEB_Prodotto_CPE_NEW / spWEB_ProdottiFromCopertura
            decimal secondoPeriodo = p[1] - (OpenFiberCDGriglia ? 1m : 0m);

            // come nel resto della pagina: per il privato i canoni IVA esclusa contengono lo stesso valore
            drProdottoFromCopertura["CanoneMensileIVAInclusa"] = p[0];
            drProdottoFromCopertura["CanoneMensileIVAEsclusa"] = p[0];
            drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAInclusa"] = secondoPeriodo;
            drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAEsclusa"] = secondoPeriodo;
            drProdottoFromCopertura["MesiPeriodo"] = NumMesiPrezzoScontato; // promo di 6 mesi come sul sito (finisce in CANONE_SECONDO_PERIODO e nella PDA)
            ObjScontrino.MesiPeriodo = NumMesiPrezzoScontato;
            drProdottoFromCopertura["AttivazioneIVAInclusa"] = attivazione;
            drProdottoFromCopertura["AttivazioneIVAEsclusa"] = Math.Round(attivazione / 1.22m, 2);

            // niente promo CD sopra i prezzi del sito
            Session["PromoCD"] = false;
            Session["PromoCD_CanonePrimoPeriodo"] = null;
            Session["PromoCD_CanoneSecondoPeriodo"] = null;
            PanelPromoCD.Visible = false;

            ObjScontrino.Canone = p[0];
            ObjScontrino.CanoneSecondoPeriodo = secondoPeriodo;
            ObjScontrino.Attivazione = attivazione;
            ObjScontrino.DescrizioneAggiuntiva = "€ " + secondoPeriodo.ToString("0.00") + " dopo i primi " + NumMesiPrezzoScontato.ToString() + " mesi";

            Session["PrezziVip"] = areaBianca ? "VIPAB" : "VIP";
        }



        public int NumMesiPrezzoScontato = 6;

        public int[] arrProdottiAdslOpenFiber = new int[] { 9156, 9324, 9325, 9327, 9508, 9510, 9512, 9513, 9514, 9515, 9516, 9517, 9520, 9541, 9542, 9543, 9544, 9637, 9639, 9688, 10483, 10484 };

        public DateTime dataPromo = DateTime.Now;


        protected void Page_Load(object sender, EventArgs e)
        {

            /* bool PostBack = IsPostBack;
            bool RedirectMezzora = false;
            if (dataPromo.Minute > 30 && dataPromo.Minute <= 59) {
            RedirectMezzora = true;
            }
            if (PostBack == false && RedirectMezzora) {
             Response.Redirect("https://shop2.beactive.it/");
            } */
            //INZIALIZZAZIONE PANNELLI TUTTI CHIUSI

            PanelOfferte.Visible = false;
            PanelOfferteSpecial.Visible = false;
            PanelVerificaCopertura.Visible = false;
            PanelVerificaCoperturaNew.Visible = false;
            PanelDettaglioCopertura.Visible = false;



            PanelErrore.Visible = false;
            LabelErroreAlert.Text = "";


            // Richieste automatiche (prefetch, estensioni, loop): non devono azzerare la sessione
            // né scrivere statistiche. Il 23/10 una sola sessione ne ha inviate 5.562 in 19 minuti.
            if (!Page.IsPostBack && GetDaScartare())
            {
                RichiestaScartata = true;
                Response.StatusCode = 429;
                Response.TrySkipIisCustomErrors = true;   // IIS non deve sostituire la risposta con la sua pagina di errore
                Response.AddHeader("Retry-After", "10");
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                if (!ScartoPerFrequenza)
                {
                    Response.SuppressContent = true;      // prefetch / estensioni: nessun contenuto
                }
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            dataPromo = GetDataPromo();

            // cookie di sessione persistente (vedi RinnovaCookieSessione)
            RinnovaCookieSessione();

            // Dic 2026: ingresso dal sito con indirizzo (step=3): i dati passano in sessione e il browser
            // viene rimandato a Shop_Plus.aspx senza indirizzo e offerta nell'URL
            if (!Page.IsPostBack && SalvaIngressoDaSitoERedirect())
            {
                return;
            }
            IngressoDaSito = Session[SessionIngressoDaSito] as IngressoSito;
            Session.Remove(SessionIngressoDaSito); // vale per una sola apertura
            if (IngressoDaSito == null && !Page.IsPostBack && Request["step"] == "3")
            {
                // step=3 in POST (o GET senza indirizzo completo): si usa direttamente la richiesta, senza redirect
                IngressoDaSito = IngressoDaRichiesta();
            }

            if (!Page.IsPostBack && IngressoDaSito == null && OrdineInCorsoDaRiprendere() && RiprendiOrdineInCorso())
            {
                // 25/11/2026: pagina ricaricata (o scheda ripristinata dal telefono) con un ordine in corso:
                // il cliente ritrova offerta e prezzi senza rifare la verifica (vedi OrdineInCorsoDaRiprendere)
            } else if (!Page.IsPostBack) //SE PRIMO ACCESSO ALLA PAGINA
            {

                // il contatore delle aperture recenti deve sopravvivere all'azzeramento
                object getRecenti = Session["ShopGetRecenti"];
                Session.Clear();
                if (getRecenti != null) Session["ShopGetRecenti"] = getRecenti;
                if (IngressoDaSito != null && IngressoDaSito.TemaVip) Session[Site_Plus.SessionTema] = Site_Plus.TemaVipValore;

                // identificativo del "giro" d'acquisto: serve a riconoscere un tab vecchio
                // dopo che il negozio è stato riaperto in un'altra finestra (Session.Clear qui sopra)
                Session["ShopGen"] = Guid.NewGuid().ToString("N");

                //INIZIALIZZAZIONE SESSIONE DI DEFAULT PRIVATO E CODICE PRODOTTO 
                Session["TipoCliente"] = "P";
                Session["CodProd"] = "MEGADSL-PLUS13";
                Session["CodProd_Plus"] = true;



                if (!(Request["CodRiv"] is null))
                {
                    Session["CodRiv"] = ShopProva.CodRiv; // SHOP PROVA: era Request["CodRiv"].ToString().ToUpper(), ora canale fisso degli ordini di prova



                    //PREZZI FACILE
                    if (Session["CodRiv"].ToString().ToUpper().Contains("FACILE"))
                    {
                        PrezzoPromoFiberBase = PrezzoPromoFiberBaseFacile;
                        PrezzoPromoFiberFull = PrezzoPromoFiberFullFacile;
                        PrezzoPromoFiberPlus = PrezzoPromoFiberPlusFacile;

                        NumMesiPrezzoScontato = 6;

                        ProvaNMesiDisponibile = false;
                        BiennaleDisponibile = false;
                    }

                    //PREZZI MOL 
                    if (Session["CodRiv"].ToString().ToUpper().EndsWith("MOL"))
                    {
                        PrezzoPromoFiberBase = PrezzoPromoFiberBaseMol;
                        PrezzoPromoFiberFull = PrezzoPromoFiberFullMol;
                        PrezzoPromoFiberPlus = PrezzoPromoFiberPlusMol;

                        NumMesiPrezzoScontato = 6;

                        ProvaNMesiDisponibile = false;
                        BiennaleDisponibile = false;
                    }
                } else
                {
                    Session["CodRiv"] = ShopProva.CodRiv; // SHOP PROVA: era "GOOGLEORG"
                }

                if (Session["CodRiv"].ToString() == "<%=SCODICERIV %>")
                {
                    Session["CodRiv"] = "GOOGLEMEGA";
                }

                if (!(Request.QueryString["c"] is null) && Request.QueryString["c"] == "1")
                {
                    Session["CodRiv"] = ShopProva.CodRiv; // SHOP PROVA: era "GOOGLEADV"
                    Session["ScontrinoCopertura"] = true;
                }

                if (Session["CodRiv"].ToString() == "COMPUTERHOUSE" || Session["CodRiv"].ToString() == "GEOBP")
                {
                    Session["AbilitatoProdottoSpecial"] = true;
                    PrezzoPromoFiberFull = 24.40;
                }

                if (!(Request.QueryString["codoff"] is null))
                {
                    Session["CodOff"] = Request.QueryString["codoff"].ToString().ToUpper();
                }
                if (!(Request["codoff"] is null))
                {
                    Session["CodOff"] = Request["codoff"].ToString().ToUpper();
                }

                //METTO VISIBILE PANNELLO FRITZ OPZIONALE DI DEFAULT 
                //if(Session["CodRiv"].ToString().Contains("FACILE") || Session["CodRiv"].ToString().EndsWith("MOL"))
                //{
                //    PanelDoppioRouter.Visible = true;
                //}
                //else
                //{
                //    PanelFritz5530.Visible = true;
                //}

                //PanelFritz7530AX.Visible = true; // messo dal 06/02/2024

                if (Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"] == true)
                {
                    PanelFritz7530AX.Visible = false;
                    Panel4630.Visible = true;//PanelFritz7530.Visible = true;
                }


                //CANONE AGGIUNTIVO
                if (Request["cagg"] != null && Request["cagg"].ToString() != "")
                {
                    if (Convert.ToDecimal(Request["cagg"]) > 0)
                    {
                        Session["ECOMM_Vox_CanoneAggiuntivo"] = Request["cagg"].ToString();
                        Session["CanoneAggII"] = Session["ECOMM_Vox_CanoneAggiuntivo"] != null ? Convert.ToDouble(Session["ECOMM_Vox_CanoneAggiuntivo"]) * IVA : 0;
                        Session["CanoneAggIE"] = Session["ECOMM_Vox_CanoneAggiuntivo"] != null ? Convert.ToDouble(Session["ECOMM_Vox_CanoneAggiuntivo"]) : 0;
                    }
                }

                //ATTIVAZIONE AGGIUNTIVA
                if (Request["att"] != null && Request["att"].ToString() != "")
                {
                    if (Convert.ToDecimal(Request["att"]) > 0)
                    {
                        Session["ECOMM_Vox_AttivazioneAggiuntiva"] = Request["att"].ToString();
                        Session["AttivazioneAggII"] = Session["ECOMM_Vox_AttivazioneAggiuntiva"] != null ? Convert.ToDouble(Session["ECOMM_Vox_AttivazioneAggiuntiva"]) * IVA : 0;
                        Session["AttivazioneAggIE"] = Session["ECOMM_Vox_AttivazioneAggiuntiva"] != null ? Convert.ToDouble(Session["ECOMM_Vox_AttivazioneAggiuntiva"]) : 0;
                    }
                }


                Session["ProdottoControlloIP"] = Request.QueryString["test"] == "1" ? "TEST" : (object)null;

                int iRetVal = 0;
                int IdStat = 0;

                string Dispositivo = Request.Browser.IsMobileDevice ? "Mobile" : "Desktop";
                Dispositivo += " | Os: " + GetOS() + " | Browser: " + GetBrowser();

                string userAgent = Request.UserAgent;

                inc_utility.FunctionInsertNuovoOrdineStat(Session["CodRiv"].ToString(), Dispositivo, userAgent, ref iRetVal, ref IdStat);

                Session["IdStatisticheFiber"] = iRetVal == 0 ? IdStat : (object)null;

                //SE VIENE CHIAMATA CON STEP 2 E CON IL TIPO OFFERTA VALORIZZATO VIENE MANDATO SUL PANNELLO DELLA COPERTURA
                if (Request["step"] != null && Request["step"].ToString() == "2")
                {
                    if (Request["o"] != null && Request["o"].ToString() != "")
                    {
                        FunctionShowPanelCopertura(Request["o"].ToString());
                    } else
                    {
                        FunctionShowPanelOfferte();
                    }

                }
                //SE VIENE CHIAMATA CON STEP 3 E CON TIPO OFFERTA E COMUNE INDIRIZZO E CIVICO VALORIZZATO ALLORA FA DIRETTAMENTE LA COPERTURA 
                // Dic 2026: usato anche dal nuovo sito (beactive.vip) dopo la verifica copertura fatta sul sito.
                // La copertura viene comunque RIFATTA qui lato server con comune/indirizzo/civico ricevuti:
                // dall'URL si prende solo l'indirizzo, mai l'esito (i parametri "ab" e "tec" del sito sono ignorati).
                // Senza offerta (o mancante o non attiva nello shop) si mostrano i box offerte e l'indirizzo resta
                // in sessione: alla scelta del box la verifica parte da sola (ButtonPanelVerifica_Click).
                else if (IngressoDaSito != null)
                {
                    string comuneUrl = IngressoDaSito.Comune;
                    string indirizzoUrl = IngressoDaSito.Indirizzo;
                    string civicoUrl = IngressoDaSito.Civico;

                    if (comuneUrl != null && indirizzoUrl != null && civicoUrl != null)
                    {
                        if (!string.IsNullOrEmpty(IngressoDaSito.Offerta))
                        {
                            FunctionShowPanelCopertura(IngressoDaSito.Offerta);
                        }

                        if (PanelOfferteVisibile() || string.IsNullOrEmpty(objOrdineFinale.TipoOfferta))
                        {
                            // offerta da scegliere: si mostrano i box e si ricorda l'indirizzo
                            FunctionShowPanelOfferte();
                            Session[SessionIndirizzoDaSito] = new[] { comuneUrl, indirizzoUrl, civicoUrl };
                        } else
                        {
                            PanelVerificaCoperturaNew.Visible = false;
                            FunctionVerificaCopertura(comuneUrl, indirizzoUrl, civicoUrl);
                        }
                    } else
                    {
                        FunctionShowPanelOfferte();
                    }

                } else
                {
                    FunctionShowPanelOfferte();
                }



            } else
            {
                //SE è POSTBACK ALLORA RIPRENDO I GLI OGGETTI IN SESSIONE PER L'ORDINE 

                objOrdineFinale = (inc_utility.ObjOrdineFinale)Session["objOrdineFinale"];

                if (Session["drProdottoFromCopertura"] != null)
                {
                    drProdottoFromCopertura = (DataRow)Session["drProdottoFromCopertura"];

                }

                if (Session["Ecomm_ObjScontrino"] != null)
                {
                    ObjScontrino = (inc_utility.ObjScontrino)Session["Ecomm_ObjScontrino"];
                }

                if (Session["Ecomm_dtPagamenti"] != null)
                {
                    dtPagamenti = (DataTable)Session["Ecomm_dtPagamenti"];
                }

                if (Session["ObjCopertura"] != null)
                {
                    objCopertura = (inc_utility.ObjCopertura)Session["ObjCopertura"];
                }

                // Pagina inviata da un tab "vecchio": nel frattempo il negozio è stato riaperto
                // (altro tab / ricarica) e la sessione azzerata. Non si tocca la sessione dell'altro tab.
                string genPagina = Request.Form["hfShopGen"];
                if (!string.IsNullOrEmpty(genPagina) && Session["ShopGen"] is string genSessione && genPagina != genSessione && objOrdineFinale != null)
                {
                    PaginaDiAltraFinestra = true;
                }

                // Sessione persa (scaduta, cookie di sessione non inviato dal browser, riavvio applicazione):
                // prima ogni pulsante andava in errore (NullReferenceException -> Error.aspx).
                if (objOrdineFinale == null || Session["CodRiv"] == null)
                {
                    RipristinaSessionePersa();
                }

            }

            if (Session["CodRiv"] != null && (Session["CodRiv"].ToString().Contains("FACILE") || Session["CodRiv"].ToString().EndsWith("MOL")))
            {
                ProvaNMesiDisponibile = false;
                BiennaleDisponibile = false;
            }



        }

        // ===================== GESTIONE SESSIONE PERSA =====================
        // I log del 21-22/10 mostrano conferme d'ordine finite in Error.aspx perché lo stato dell'ordine
        // (tenuto solo in sessione InProc) non c'era più: cookie di sessione non inviato dal browser
        // (tipico su mobile dopo un cambio app), sessione scaduta, oppure negozio riaperto in un altro tab.

        private bool SessioneOrdinePersa = false;
        private bool RichiestaScartata = false;
        private bool ScartoPerFrequenza = false;

        // GET da non trattare come "nuova apertura del negozio":
        // - prefetch/prerender del browser (header Sec-Purpose / Purpose)
        // - richieste non di navigazione (Sec-Fetch-Mode diverso da "navigate": fetch di estensioni, script, anteprime)
        // - più di 5 aperture in 10 secondi nella stessa sessione (loop automatici)
        // I browser vecchi che non inviano gli header Sec-Fetch-* vengono trattati come prima (solo il limite di frequenza).
        private bool GetDaScartare()
        {
            string purpose = (Request.Headers["Sec-Purpose"] ?? Request.Headers["Purpose"] ?? "").ToLowerInvariant();
            if (purpose.Contains("prefetch") || purpose.Contains("prerender")) return true;

            string mode = Request.Headers["Sec-Fetch-Mode"];
            if (!string.IsNullOrEmpty(mode) && !mode.Equals("navigate", StringComparison.OrdinalIgnoreCase)) return true;

            DateTime adesso = DateTime.UtcNow;
            var recenti = Session["ShopGetRecenti"] as List<DateTime> ?? new List<DateTime>();
            recenti.RemoveAll(x => (adesso - x).TotalSeconds > 10);
            recenti.Add(adesso);
            Session["ShopGetRecenti"] = recenti;
            ScartoPerFrequenza = recenti.Count > 5;
            return ScartoPerFrequenza;
        }

        protected override void Render(HtmlTextWriter writer)
        {
            if (RichiestaScartata)
            {
                // ricariche troppo rapide: breve messaggio e nuovo tentativo automatico (oltre la finestra di 10 s)
                if (ScartoPerFrequenza)
                {
                    writer.Write("<!DOCTYPE html><html lang=\"it\"><head><meta charset=\"utf-8\">" +
                        "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">" +
                        "<meta http-equiv=\"refresh\" content=\"11\"><title>Beactive</title></head>" +
                        "<body style=\"font-family:Arial,sans-serif;text-align:center;padding:40px 16px;color:#333\">" +
                        "<p style=\"font-size:18px\">Attendi qualche secondo&hellip;</p>" +
                        "<p>La pagina si ricaricher&agrave; automaticamente.</p></body></html>");
                }
                return;
            }
            base.Render(writer);
        }
        private bool PaginaDiAltraFinestra = false;
        private const string CookieContestoShop = "BeactiveShopCtx";

        private static string NomeCookieSessione()
        {
            try
            {
                var cfg = (SessionStateSection)WebConfigurationManager.GetSection("system.web/sessionState");
                if (cfg != null && !string.IsNullOrEmpty(cfg.CookieName)) return cfg.CookieName;
            } catch { }
            return "ASP.NET_SessionId";
        }

        // Il cookie di sessione di ASP.NET è "di sessione del browser": su mobile viene perso quando
        // il sistema chiude il browser in background. Lo rendiamo persistente (4 ore), rinnovandolo a ogni richiesta.
        private void RinnovaCookieSessione()
        {
            try
            {
                var c = new HttpCookie(NomeCookieSessione(), Session.SessionID);
                c.Path = "/";
                c.HttpOnly = true;
                c.Secure = Request.IsSecureConnection;
                c.SameSite = SameSiteMode.Lax;      // richiede .NET Framework 4.7.2+
                // più lungo della sessione lato server: le chiamate AJAX la tengono viva senza rinnovare il cookie.
                // Se la sessione lato server scade, il cookie con lo stesso ID non fa danni.
                c.Expires = DateTime.Now.AddHours(4);
                Response.Cookies.Set(c);
            } catch { }
        }

        private static string PulisciCodice(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return null;
            v = v.Trim().ToUpperInvariant();
            return Regex.IsMatch(v, "^[A-Z0-9_]{1,30}$") ? v : null;
        }

        private static string PulisciTipoOfferta(string v)
        {
            v = (v ?? "").Trim().ToLowerInvariant();
            return (v == "f_1" || v == "f_2" || v == "f_3" || v == "f_4" || v == "f_5") ? v : null;
        }

        // Ricostruisce il minimo indispensabile per non andare in errore e riporta il cliente
        // alla verifica indirizzo (stessa offerta e stesso canale/rivenditore, se noti).
        private void RipristinaSessionePersa()
        {
            if (SessioneOrdinePersa) return;
            SessioneOrdinePersa = true;

            HttpCookie ctx = Request.Cookies[CookieContestoShop];

            string codRiv = PulisciCodice(Request.QueryString["CodRiv"])
                            ?? (ctx != null ? PulisciCodice(ctx["cr"]) : null)
                            ?? "GOOGLEORG";
            codRiv = ShopProva.CodRiv; // SHOP PROVA: canale fisso degli ordini di prova
            string tipoOfferta = PulisciTipoOfferta(Request.QueryString["o"])
                            ?? (ctx != null ? PulisciTipoOfferta(ctx["o"]) : null);

            Session["TipoCliente"] = "P";
            Session["CodProd"] = "MEGADSL-PLUS13";
            Session["CodProd_Plus"] = true;
            Session["CodRiv"] = codRiv;
            Session["ShopGen"] = Guid.NewGuid().ToString("N");
            // tema grafico dell'entry point (es. beactive.vip), vedi Site_Plus.Master.cs
            if (ctx != null && ctx["tm"] == Site_Plus.TemaVipValore) Session[Site_Plus.SessionTema] = Site_Plus.TemaVipValore;

            objOrdineFinale = new inc_utility.ObjOrdineFinale();
            Session["objOrdineFinale"] = objOrdineFinale;

            if (tipoOfferta != null)
            {
                FunctionShowPanelCopertura(tipoOfferta);
            } else
            {
                FunctionShowPanelOfferte();
            }

            PanelErrore.Visible = true;
            LabelErroreAlert.Text = "La sessione è scaduta (pagina rimasta aperta a lungo o riaperta in un'altra finestra). " +
                                    "Ripeti la verifica dell'indirizzo per completare l'ordine: ci vuole un attimo.";

            System.Diagnostics.Trace.TraceWarning("Shop_Plus: sessione persa ripristinata. IP=" + inc_utility.GetIP() +
                " CodRiv=" + codRiv + " o=" + (tipoOfferta ?? "-") + " cookieSessione=" + (Request.Cookies[NomeCookieSessione()] != null));
        }

        // ===================== RICARICA PAGINA CON ORDINE IN CORSO (25/11/2026) =====================
        // Log 23-24/11: chi ricaricava la pagina (o tornava allo shop da un'altra app e il telefono
        // ricaricava la scheda) mandava di nuovo il primo POST, senza ViewState: per ASP.NET non era un
        // postback, quindi Session.Clear() e ritorno alla pagina iniziale. 5-6 clienti al giorno persi
        // proprio sulla pagina di pagamento.
        // Ora, se nella sessione c'è un ordine con copertura già verificata e la richiesta arriva dalla
        // pagina stessa (ricarica) o senza referer (scheda ripristinata), si mostra di nuovo il dettaglio
        // dell'offerta. Chi arriva da beactive.it o da un altro sito riparte da capo come prima.

        private bool RipresaOrdine = false;

        private bool OrdineInCorsoDaRiprendere()
        {
            string motivo = null;
            try
            {
                var ordine = Session["objOrdineFinale"] as inc_utility.ObjOrdineFinale;
                Uri rif = Request.UrlReferrer;

                if (ordine == null || string.IsNullOrEmpty(ordine.TipoOfferta)) motivo = "nessun ordine in sessione";
                else if (Session["CodRiv"] == null || Session["ObjCopertura"] == null
                    || Session["drProdottoFromCopertura"] == null || Session["Ecomm_ObjScontrino"] == null) motivo = "copertura non ancora verificata";
                else if (Session["UltimoOrdineID"] != null) motivo = "ordine gia' concluso";
                else if (Request["nuovo"] == "1") motivo = "nuovo giro richiesto";
                else if (Request["step"] != null && Request["step"].ToString() == "3") motivo = "verifica diretta step=3";
                else if (rif != null && !rif.Host.Equals(Request.Url.Host, StringComparison.OrdinalIgnoreCase)) motivo = "arriva da " + rif.Host;
                else if (Request["o"] != null && PulisciTipoOfferta(Request["o"]) != ordine.TipoOfferta) motivo = "offerta diversa";
                // SHOP PROVA: il CodRiv dell'indirizzo non conta (canale fisso), quindi niente controllo "CodRiv diverso"
            } catch (Exception ex)
            {
                motivo = "errore " + ex.Message;
            }

            // solo se c'era qualcosa da riprendere: le aperture normali non vengono tracciate
            if (motivo != null && motivo != "nessun ordine in sessione")
            {
                System.Diagnostics.Trace.TraceInformation("Shop_Plus: ordine in corso NON ripreso (" + motivo + "). IP=" + inc_utility.GetIP() +
                    " metodo=" + Request.HttpMethod + " referer=" + (Request.UrlReferrer != null ? Request.UrlReferrer.Host : "-"));
            }
            IntestazioneRipresa(motivo ?? "ripreso");
            return motivo == null;
        }

        // Diagnostica visibile da F12 > Rete > Intestazioni risposta (X-Shop-Ripresa): nessun dato personale
        private void IntestazioneRipresa(string testo)
        {
            try
            {
                string v = Regex.Replace(testo ?? "", "[^A-Za-z0-9 .:=_'()-]", "");
                if (v.Length > 150) v = v.Substring(0, 150);
                Response.AppendHeader("X-Shop-Ripresa", v);
            } catch { }
        }

        // Ridisegna il dettaglio dell'offerta come dopo la verifica copertura. false = qualcosa non torna,
        // si procede come prima (sessione azzerata e pagina iniziale).
        private bool RiprendiOrdineInCorso()
        {
            try
            {
                objOrdineFinale = (inc_utility.ObjOrdineFinale)Session["objOrdineFinale"];
                drProdottoFromCopertura = (DataRow)Session["drProdottoFromCopertura"];
                ObjScontrino = (inc_utility.ObjScontrino)Session["Ecomm_ObjScontrino"];
                objCopertura = (inc_utility.ObjCopertura)Session["ObjCopertura"];
                if (Session["Ecomm_dtPagamenti"] != null)
                {
                    dtPagamenti = (DataTable)Session["Ecomm_dtPagamenti"];
                }

                FunctionShowPanelDettagliCopertura();

                RipresaOrdine = true;
                System.Diagnostics.Trace.TraceInformation("Shop_Plus: ordine in corso ripreso dopo ricarica. IP=" + inc_utility.GetIP() +
                    " o=" + objOrdineFinale.TipoOfferta + " metodo=" + Request.HttpMethod);
                return true;
            } catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Shop_Plus: ripresa ordine non riuscita, nuovo giro. " + ex.Message);
                IntestazioneRipresa("errore ripresa " + ex.GetType().Name + " " + ex.Message);
                PanelDettaglioCopertura.Visible = false;
                PanelPromoCD.Visible = false;
                PanelPromoGenerale.Visible = false;
                PanelErrore.Visible = false;
                LabelErroreAlert.Text = "";
                objOrdineFinale = new inc_utility.ObjOrdineFinale();
                drProdottoFromCopertura = null;
                ObjScontrino = new inc_utility.ObjScontrino();
                objCopertura = new inc_utility.ObjCopertura();
                dtPagamenti = new DataTable();
                return false;
            }
        }
        // ==============================================================================================

        // Tutto ciò che serve a conferma ordine / dettaglio copertura
        private bool StatoOrdineCompleto()
        {
            return objOrdineFinale != null
                && Session["CodRiv"] != null
                && Session["ObjCopertura"] != null
                && drProdottoFromCopertura != null
                && Session["Ecomm_ObjScontrino"] != null
                && !string.IsNullOrEmpty(objOrdineFinale.TipoOfferta);
        }

        // Da chiamare all'inizio degli handler che usano lo stato dell'ordine. true = si può proseguire.
        private bool VerificaStatoPerHandler()
        {
            if (PaginaDiAltraFinestra)
            {
                PanelErrore.Visible = true;
                LabelErroreAlert.Text = "Il negozio è stato aperto in un'altra finestra o scheda: completa l'ordine da quella, " +
                                        "oppure ripeti qui la verifica dell'indirizzo.";
                PanelVerificaCoperturaNew.Visible = true;
                return false;
            }
            if (SessioneOrdinePersa || !StatoOrdineCompleto())
            {
                RipristinaSessionePersa();
                return false;
            }
            return true;
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (RichiestaScartata) return;

            // identificativo del giro d'acquisto nella pagina (confrontato al postback)
            if (Session["ShopGen"] is string gen)
            {
                ClientScript.RegisterHiddenField("hfShopGen", gen);
            }

            // 25/11/2026: la pagina ripresa dopo una ricarica ripristina i dati già scritti (ShopPlusJs.js)
            if (RipresaOrdine)
            {
                ClientScript.RegisterHiddenField("hfRipresaOrdine", "1");
            }

            // canale e offerta in un cookie: servono a ripristinare il giro se la sessione va persa
            try
            {
                var c = new HttpCookie(CookieContestoShop);
                c["cr"] = Session["CodRiv"] != null ? Session["CodRiv"].ToString() : "";
                c["o"] = objOrdineFinale != null && objOrdineFinale.TipoOfferta != null ? objOrdineFinale.TipoOfferta : "";
                c["tm"] = Session[Site_Plus.SessionTema] as string ?? "";
                c.Path = "/";
                c.HttpOnly = true;
                c.Secure = Request.IsSecureConnection;
                c.SameSite = SameSiteMode.Lax;
                c.Expires = DateTime.Now.AddHours(12);
                Response.Cookies.Set(c);
            } catch { }
        }

        // Firma di un ordine: stesso indirizzo, stesso prodotto, stesso cliente
        private string FirmaOrdine()
        {
            return string.Join("|", new[] {
                objCopertura != null ? objCopertura.ComuneOUT : "", objCopertura != null ? objCopertura.IndirizzoOUT : "",
                objCopertura != null ? objCopertura.CivicoOUT : "",
                objOrdineFinale.CodiceProdotto, objOrdineFinale.TipoOfferta, objOrdineFinale.iRifProdottoADSLID.ToString(),
                SSO_CodiceFiscale.Text, SSO_Email.Text }.Select(x => (x ?? "").Trim().ToUpperInvariant()));
        }
        // ====================================================================

        public void FunctionShowPanelOfferte()
        {
            PanelOfferte.Visible = true;
            PanelVerificaCopertura.Visible = false;
            PanelDettaglioCopertura.Visible = false;

            objOrdineFinale = new inc_utility.ObjOrdineFinale();

            if (Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"] == true)
            {
                PanelOfferte.Visible = false;
                PanelOfferteSpecial.Visible = true;
            }


            Session["objOrdineFinale"] = objOrdineFinale;
        }


        public void AzzeraPanelCPE()
        {

            PanelFritz.Visible = false;
            PanelFritz4040.Visible = false;
            PanelFritz5530.Visible = false;
            PanelFritz7530.Visible = false;
            Panel4630.Visible = false;
            PanelFritz7530AX.Visible = false;
            PanelZyxel8825.Visible = false;
            PanelDoppioRouter.Visible = false;

        }

        public void FunctionShowPanelCopertura(string TipoOfferta)
        {

            //inc_utility.ControlloIP("vox/copertura-adsl-fibra", new inc_utility.ObjCopertura());


            //IN BASE AL TIPO DI OFFERTA SCELTO VALORIZZO LE VARIABILI DELL'OGGETTO FINALE USATE DOPO LA COPERTURA 
            objOrdineFinale.CodiceProdotto = "MEGADSL-PLUS13";
            objOrdineFinale.TipoOfferta = TipoOfferta;

            AzzeraPanelCPE();

            if (objOrdineFinale.TipoOfferta == "f_1" && ProdottoBaseAbilitato)
            {
                objOrdineFinale.bProdottoConCPE = false;
                objOrdineFinale.bProdottoConVoIP = false;
                objOrdineFinale.DescrizioneProdotto = "FiberEvolution Base";

            } else if (objOrdineFinale.TipoOfferta == "f_2" && ProdottoFullAbilitato)
            {
                objOrdineFinale.bProdottoConCPE = true;
                objOrdineFinale.bProdottoConVoIP = true;
                objOrdineFinale.DescrizioneProdotto = "FiberEvolution Full";
                Panel4630.Visible = false;//PanelFritz7530.Visible = true;

                if (Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"])
                {
                    objOrdineFinale.bProdottoConVoIP = false;
                }

                if (!HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE"))
                {
                    AzzeraPanelCPE();
                    PanelFritz7530AX.Visible = true;
                }

            } else if (objOrdineFinale.TipoOfferta == "f_3" && ProdottoPlusAbilitato)
            {
                objOrdineFinale.bProdottoConCPE = true;
                objOrdineFinale.bProdottoConVoIP = true;
                objOrdineFinale.DescrizioneProdotto = "FiberEvolution Plus";
                //PanelFritz5530.Visible = true;
                PanelFritz7530AX.Visible = true;

                if (HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE") || Session["CodRiv"].ToString().ToUpper().EndsWith("MOL"))
                {
                    AzzeraPanelCPE();
                    //PanelDoppioRouter.Visible = true;
                    PanelFritz7530AX.Visible = true;
                }
            } else if (objOrdineFinale.TipoOfferta == "f_4" && ProdottoIperAbilitato)
            {
                // dic 2026: IperFiber. Modem FRITZ!Box 4630 e canone dalla procedura CPE (@f_4@)
                objOrdineFinale.bProdottoConCPE = true;
                objOrdineFinale.bProdottoConVoIP = true;
                objOrdineFinale.DescrizioneProdotto = "IperFiber";
                Panel4630.Visible = true;
            } else if (objOrdineFinale.TipoOfferta == "f_5" && ProdottoIperMobileAbilitato)
            {
                // IperFiber Mobile: come IperFiber + SIM (per ora gestita dal back office: tblOrdini.DescrizioneServizio = IPERMOBILE)
                objOrdineFinale.bProdottoConCPE = true;
                objOrdineFinale.bProdottoConVoIP = true;
                objOrdineFinale.DescrizioneProdotto = "IperFiber Mobile";
                Panel4630.Visible = true;
            } else
            {
                FunctionShowPanelOfferte();
                return;
            }



            Session["objOrdineFinale"] = objOrdineFinale;



            PanelVerificaCoperturaNew.Visible = true;

            if (Session["IdStatisticheFiber"] != null)
            {
                string tecnologia = "";
                if (objOrdineFinale.TipoOfferta == "f_1")
                {
                    tecnologia = "BASE";
                } else if (objOrdineFinale.TipoOfferta == "f_2")
                {
                    tecnologia = "FULL";
                } else if (objOrdineFinale.TipoOfferta == "f_3")
                {
                    tecnologia = "PLUS";
                } else if (objOrdineFinale.TipoOfferta == "f_4")
                {
                    tecnologia = "IPER";
                } else if (objOrdineFinale.TipoOfferta == "f_5")
                {
                    tecnologia = "IPERMOBILE";
                }

                inc_utility.FunctionUpdateNuovoOrdineStat_Prodotto(Convert.ToInt32(Session["IdStatisticheFiber"]), tecnologia);

            }

        }

        public void FunctionShowPanelDettagliCopertura(bool PromoCD = false)
        {

            PanelDettaglioCopertura.Visible = true;

            ObjScontrino = new inc_utility.ObjScontrino();


            ObjScontrino.Attivazione = drProdottoFromCopertura["AttivazioneIVAInclusa"].ToString() != "" ? Convert.ToDecimal(drProdottoFromCopertura["AttivazioneIVAInclusa"]) : 0;
            ObjScontrino.AttivazioneAggiuntiva = Session["AttivazioneAggII"] != null ? Convert.ToDecimal(Session["AttivazioneAggII"]) : 0;

            ObjScontrino.Canone = drProdottoFromCopertura["CanoneMensileIVAInclusa"].ToString() != "" ? Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileIVAInclusa"]) : 0;
            ObjScontrino.CanoneAggiuntivo = Session["CanoneAggII"] != null ? Convert.ToDecimal(Session["CanoneAggII"]) : 0;

            ObjScontrino.CanoneSecondoPeriodo = drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAInclusa"].ToString() != "" ? Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAInclusa"]) : 0;
            ObjScontrino.MesiPeriodo = drProdottoFromCopertura["MesiPeriodo"].ToString() != "" ? Convert.ToInt32(drProdottoFromCopertura["MesiPeriodo"]) : 0;

            ObjScontrino.ServiziAggiuntivi = new List<inc_utility.ServizioAggiuntivoScontrino>();

            //CHIAMO SP DATI PROFILO 
            DataTable dtDatiProfilo = inc_utility.FunctionDatiProfilo(objOrdineFinale.CodiceProdotto);

            //Modifica temporanea per promo aree bianche
            if (!string.IsNullOrEmpty(HttpContext.Current.Session["CodiceProdottoCorretto"].ToString()))
            {
                objCopertura.OpenFiber_ValoreCompleto =
                    HttpContext.Current.Session["CodiceProdottoCorretto"].ToString();
            }

            // SE PRODOTTO HA CPE E VOIP ALLORA AGGIUNGO I DUE SERVIZI ALLO SCONTRINO E SETTO CAMPI ORDINE FINALE
            if (objOrdineFinale.bProdottoConCPE && objOrdineFinale.bProdottoConVoIP)
            {
                var codprod = "@" + objOrdineFinale.TipoOfferta + "@" + objOrdineFinale.CodiceProdotto + "#" + (objCopertura.Copertura_Fastweb_GPON.ToUpper() == "ATTIVO" || objCopertura.sGPONseamless.ToUpper() == "ATTIVO" ? "NO" : objCopertura.OpenFiber_ValoreCompleto);

                if (HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE"))
                {
                    codprod = "<F>" + codprod;
                }

                if (HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL"))
                {
                    codprod = "<S>" + codprod;
                }


                DataTable dtCPE = inc_utility.FunctionGetApparati(Convert.ToInt32(dtDatiProfilo.Rows[0]["RifListinoCPE"]), codprod, Convert.ToInt32(dtDatiProfilo.Rows[0]["RifProdottoMobileBundle"]), objOrdineFinale.iRifProdottoADSLID, 1, 0, 0, 0, "P");

                ObjScontrino.ServiziAggiuntivi.Add(new inc_utility.ServizioAggiuntivoScontrino
                {
                    Canone = Convert.ToDecimal(dtCPE.Rows[0]["Prezzo"]),
                    Descrizione = DescrizioneModemScontrino(dtCPE.Rows[0]), // 12/12/2026: era "Modem Evoluto"
                    Tipo = "CPE",
                    VisualizzaPrezzoInScontrino = false
                });

                objOrdineFinale.iCPEPrimariaID = Convert.ToInt32(dtCPE.Rows[0]["RifProdottoCPE"]);
                objOrdineFinale.iMetodoPagamentoCPE = Convert.ToInt32(dtCPE.Rows[0]["MetodoPagamentoCPE"]);

                AzzeraPanelCPE();

                if (objOrdineFinale.iCPEPrimariaID == 162)
                {
                    Panel4630.Visible = true;
                    //PanelFritz7530.Visible = true; PanelFritz5530.Visible = true;
                } else if (objOrdineFinale.iCPEPrimariaID == 120 && objOrdineFinale.TipoOfferta == "f_3")
                {
                    PanelFritz7530AX.Visible = true;
                } else if (objOrdineFinale.iCPEPrimariaID == 120)
                {
                    Panel4630.Visible = true; //PanelFritz7530.Visible = true;
                } else if (objOrdineFinale.iCPEPrimariaID == 158)
                {
                    PanelFritz7530AX.Visible = true;
                } else
                {
                    Panel4630.Visible = true; //PanelFritz7530.Visible = true; //PanelFritz5530.Visible = true;
                }

                if (dtCPE.Rows[0]["CanoneMensile"].ToString() != "" && (Session["AbilitatoProdottoSpecial"] == null || (bool)Session["AbilitatoProdottoSpecial"] == false))
                {
                    /*Modifica del 12/08/26 su assegnazione canone mensile. Cambiato valore da 16,90(procedura) a 15,90
                    drProdottoFromCopertura["CanoneMensileIVAInclusa"] = drCPE["CanoneMensile"].ToString();
                    drProdottoFromCopertura["CanoneMensileIVAEsclusa"] = drCPE["CanoneMensile"].ToString();*/
                    // IperFiber / IperFiber Mobile: canone della procedura CPE (17,90 / 19,90), non il 15,90 di Full
                    object canonePrimoPeriodo = OffertaIper ? dtCPE.Rows[0]["CanoneMensile"] : "15,90";
                    drProdottoFromCopertura["CanoneMensileIVAInclusa"] = canonePrimoPeriodo;
                    drProdottoFromCopertura["CanoneMensileIVAEsclusa"] = canonePrimoPeriodo;
                    drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAInclusa"] = dtCPE.Rows[0]["CanoneMensileSecondoPeriodo"].ToString();
                    drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAEsclusa"] = dtCPE.Rows[0]["CanoneMensileSecondoPeriodo"].ToString();

                    Session["drProdottoFromCopertura"] = drProdottoFromCopertura;

                    ObjScontrino.Canone = Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileIVAInclusa"]);
                    ObjScontrino.CanoneSecondoPeriodo = Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAInclusa"]);
                }



                ObjScontrino.ServiziAggiuntivi.Add(new inc_utility.ServizioAggiuntivoScontrino
                {
                    Canone = 0,
                    Descrizione = "Chiamate Illimitate",
                    Tipo = "CLI",
                    VisualizzaPrezzoInScontrino = false
                });

                // voci informative di IperFiber nel riepilogo (Canone 0: non finiscono nel dettaglio costi dell'ordine)
                if (OffertaIper)
                {
                    foreach (string voce in new[] { "Assistenza in 1 ora", "Flexy" })
                    {
                        ObjScontrino.ServiziAggiuntivi.Add(new inc_utility.ServizioAggiuntivoScontrino { Canone = 0, Descrizione = voce, Tipo = "INFO", VisualizzaPrezzoInScontrino = false });
                    }
                    if (objOrdineFinale.TipoOfferta == "f_5")
                    {
                        ObjScontrino.ServiziAggiuntivi.Add(new inc_utility.ServizioAggiuntivoScontrino { Canone = 0, Descrizione = "SIM 200 Giga", Tipo = "INFO", VisualizzaPrezzoInScontrino = false });
                    }
                }

                if (ObjScontrino.CanoneSecondoPeriodo != 0)
                {


                    ObjScontrino.DescrizioneAggiuntiva = "€ " + (Convert.ToDecimal(dtCPE.Rows[0]["Prezzo"]) + ObjScontrino.CanoneSecondoPeriodo).ToString("0.00") + " dopo i primi " + NumMesiPrezzoScontato.ToString() + " mesi";

                }
            } else if (objOrdineFinale.bProdottoConCPE)
            {
                var codprod = "@" + objOrdineFinale.TipoOfferta + "@" + objOrdineFinale.CodiceProdotto + "#" + (objCopertura.Copertura_Fastweb_GPON.ToUpper() == "ATTIVO" || objCopertura.sGPONseamless.ToUpper() == "ATTIVO" ? "NO" : objCopertura.OpenFiber_ValoreCompleto);

                if (HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE"))
                {
                    codprod = "<F>" + codprod;
                }

                if (HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL"))
                {
                    codprod = "<S>" + codprod;
                }

                DataTable dtCPE = inc_utility.FunctionGetApparati(Convert.ToInt32(dtDatiProfilo.Rows[0]["RifListinoCPE"]), codprod, Convert.ToInt32(dtDatiProfilo.Rows[0]["RifProdottoMobileBundle"]), objOrdineFinale.iRifProdottoADSLID, 0, 0, 0, 0, "P");

                DataRow drCPE = Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"] == true ? dtCPE.Rows[0] : dtCPE.Rows[1];

                ObjScontrino.ServiziAggiuntivi.Add(new inc_utility.ServizioAggiuntivoScontrino
                {
                    Canone = Convert.ToDecimal(drCPE["Prezzo"]),
                    Descrizione = DescrizioneModemScontrino(drCPE), // 12/12/2026: era "Modem Evoluto"
                    Tipo = "CPE",
                    VisualizzaPrezzoInScontrino = false
                });
                objOrdineFinale.iCPEPrimariaID = Convert.ToInt32(drCPE["RifProdottoCPE"]);
                objOrdineFinale.iMetodoPagamentoCPE = Convert.ToInt32(drCPE["MetodoPagamentoCPE"]);

                if (drCPE["CanoneMensile"].ToString() != "" && (Session["AbilitatoProdottoSpecial"] == null || (bool)Session["AbilitatoProdottoSpecial"] == false))
                {
                    /*Modifica del 12/08/26 su assegnazione canone mensile. Cambiato valore da 16,90(procedura) a 15,90
                    drProdottoFromCopertura["CanoneMensileIVAInclusa"] = drCPE["CanoneMensile"].ToString();
                    drProdottoFromCopertura["CanoneMensileIVAEsclusa"] = drCPE["CanoneMensile"].ToString();*/
                    object canonePrimoPeriodo = OffertaIper ? drCPE["CanoneMensile"] : "15,90";
                    drProdottoFromCopertura["CanoneMensileIVAInclusa"] = canonePrimoPeriodo;
                    drProdottoFromCopertura["CanoneMensileIVAEsclusa"] = canonePrimoPeriodo;
                    drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAInclusa"] = drCPE["CanoneMensileSecondoPeriodo"].ToString();
                    drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAEsclusa"] = drCPE["CanoneMensileSecondoPeriodo"].ToString();

                    Session["drProdottoFromCopertura"] = drProdottoFromCopertura;

                    ObjScontrino.Canone = Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileIVAInclusa"]);
                    ObjScontrino.CanoneSecondoPeriodo = Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAInclusa"]);
                }

                AzzeraPanelCPE();

                if (objOrdineFinale.iCPEPrimariaID == 162)
                {
                    Panel4630.Visible = true; //PanelFritz7530.Visible = true; // PanelFritz5530.Visible = true;
                } else if (objOrdineFinale.iCPEPrimariaID == 158)
                {
                    PanelFritz7530AX.Visible = true;
                } else
                {
                    Panel4630.Visible = objOrdineFinale.iCPEPrimariaID == 120 ? true : true;//PanelFritz7530.Visible = objOrdineFinale.iCPEPrimariaID == 120 ? true : true;
                }

                if (ObjScontrino.CanoneSecondoPeriodo != 0)
                {

                    ObjScontrino.DescrizioneAggiuntiva = "€ " + (Convert.ToDecimal(drCPE["Prezzo"]) + ObjScontrino.CanoneSecondoPeriodo).ToString("0.00") + " dopo i primi " + NumMesiPrezzoScontato.ToString() + " mesi";

                }
            } else
            {
                objOrdineFinale.iCPEPrimariaID = 32;
                if (drProdottoFromCopertura["DescrizioneAggiuntiva"].ToString() != "")
                {
                    ObjScontrino.DescrizioneAggiuntiva = drProdottoFromCopertura["DescrizioneAggiuntiva"].ToString();
                }
            }

            int[] velocitafttc = { 30, 50, 100, 200 };
            int[] velocitaftth = { 1000, 2500 };




            // GESTIONE PROMO CD E FTTC NORD



            if ((Session["AbilitatoProdottoSpecial"] == null || (bool)Session["AbilitatoProdottoSpecial"] == false) &&

                velocitaftth.Contains(Convert.ToInt32(drProdottoFromCopertura["MaxVelocitaProfilo"])) &&
                objCopertura.OpenFiber_ValoreCompleto.StartsWith("SI2") &&
                objCopertura.Copertura_FWA != "SI" &&
                !PromoCD &&
                !Session["CodRiv"].ToString().Contains("FACILE") && !Session["CodRiv"].ToString().EndsWith("MOL")
                //&& (PrezzoPromoCDPrimoPeriodo != null || PrezzoPromoCDSecondoPeriodo != null)
                )
            {

                //SEZIONE PROMO OF CD NON FACILE NON MOL

                if (PrezzoPromoCDPrimoPeriodo != null)
                {
                    Session["PromoCD_CanonePrimoPeriodo"] = PrezzoPromoCDPrimoPeriodo;
                    ObjScontrino.Canone = Convert.ToDecimal(PrezzoPromoCDPrimoPeriodo);
                    Session["PromoCD"] = true;
                }

                if (PrezzoPromoCDSecondoPeriodo != null)
                {
                    Session["PromoCD_CanoneSecondoPeriodo"] = objOrdineFinale.TipoOfferta == "f_1" ? Convert.ToDecimal(PrezzoPromoCDSecondoPeriodo) : ObjScontrino.CanoneSecondoPeriodo;
                    ObjScontrino.DescrizioneAggiuntiva = "€ " + Convert.ToDecimal(Session["PromoCD_CanoneSecondoPeriodo"]).ToString("0.00") + " dopo i primi " + NumMesiPrezzoScontato.ToString() + " mesi";
                    Session["PromoCD"] = true;
                }

                if (AttivazionePromoCD != null)
                {
                    drProdottoFromCopertura["AttivazioneIVAInclusa"] = Convert.ToDecimal(AttivazionePromoCD);
                    ObjScontrino.Attivazione = Convert.ToDecimal(drProdottoFromCopertura["AttivazioneIVAInclusa"]);
                    Session["PromoCD"] = true;
                }


                DescrizioneDettaglioCoperturaAreaBianca = " in Area Bianca";
                if (Session["PromoCD"] is true)
                {
                    PanelPromoCD.Visible = true;
                } else
                {
                    //Se non è promo CD faccio apparire il Banner promo generale
                    if (!Session["CodRiv"].ToString().Contains("FACILE") && !Session["CodRiv"].ToString().EndsWith("MOL") && (Session["AbilitatoProdottoSpecial"] == null || (bool)Session["AbilitatoProdottoSpecial"] == false))
                    {
                        PanelPromoGenerale.Visible = true;
                    }
                }


            } else if ((Session["AbilitatoProdottoSpecial"] == null || (bool)Session["AbilitatoProdottoSpecial"] == false) &&

                  velocitafttc.Contains(Convert.ToInt32(drProdottoFromCopertura["MaxVelocitaProfilo"])) &&
                      (objCopertura.Copertura_Fastweb_FTTCAB == 1 ||
                      objCopertura.Copertura_Fastweb_FTTCAB_VULA.ToUpper() == "VDSL" ||
                      objCopertura.Copertura_Fastweb_FTTCAB_VULA.ToUpper() == "EVDSL") &&
                  !inc_utility.provinceDelSudAcronimi.Contains(objCopertura.ProvinciaOUT.ToUpper()) &&
                  !PromoCD &&
                  !Session["CodRiv"].ToString().Contains("FACILE") && !Session["CodRiv"].ToString().EndsWith("MOL") &&
                  (PrezzoPromoFTTCPrimoPeriodo != null || PrezzoPromoFTTCSecondoPeriodo != null))
            {
                //SEZIONE PROMO NON FACILE E NON MOL FTTC ULL/VULA FASTWEB NON SUD

                if (PrezzoPromoFTTCPrimoPeriodo != null)
                {
                    Session["PromoCD_CanonePrimoPeriodo"] = PrezzoPromoFTTCPrimoPeriodo;
                    ObjScontrino.Canone = Convert.ToDecimal(PrezzoPromoFTTCPrimoPeriodo);
                }

                if (PrezzoPromoFTTCSecondoPeriodo != null)
                {
                    Session["PromoCD_CanoneSecondoPeriodo"] = objOrdineFinale.TipoOfferta == "f_1" ? Convert.ToDecimal(PrezzoPromoFTTCSecondoPeriodo) : ObjScontrino.CanoneSecondoPeriodo;
                    ObjScontrino.DescrizioneAggiuntiva = "€ " + Convert.ToDecimal(Session["PromoCD_CanoneSecondoPeriodo"]).ToString("0.00") + " dopo i primi " + NumMesiPrezzoScontato.ToString() + " mesi";

                }

                if (AttivazionePromoCD != null)
                {
                    drProdottoFromCopertura["AttivazioneIVAInclusa"] = Convert.ToDecimal(AttivazionePromoCD);
                    ObjScontrino.Attivazione = Convert.ToDecimal(drProdottoFromCopertura["AttivazioneIVAInclusa"]);
                }

                PanelPromoCD.Visible = true;
                Session["PromoCD"] = true;


            } else if ((Session["AbilitatoProdottoSpecial"] == null || (bool)Session["AbilitatoProdottoSpecial"] == false) &&
                  velocitaftth.Contains(Convert.ToInt32(drProdottoFromCopertura["MaxVelocitaProfilo"])) &&
                  objCopertura.OpenFiber_ValoreCompleto.StartsWith("SI") && objCopertura.Copertura_FWA != "SI" && !PromoCD &&
                  Session["CodRiv"].ToString().Contains("FACILE") && objCopertura.easydelivery &&
                  (PrezzoPromoCDPrimoPeriodoFacile != null || PrezzoPromoCDSecondoPeriodoFacile != null))
            {
                //SEZIONE PROMO FACILE OF CD
                if (PrezzoPromoCDPrimoPeriodoFacile != null)
                {
                    Session["PromoCD_CanonePrimoPeriodo"] = PrezzoPromoCDPrimoPeriodoFacile;
                    ObjScontrino.Canone = Convert.ToDecimal(PrezzoPromoCDPrimoPeriodoFacile);
                }

                if (PrezzoPromoCDSecondoPeriodoFacile != null)
                {
                    Session["PromoCD_CanoneSecondoPeriodo"] = objOrdineFinale.TipoOfferta == "f_1" ? Convert.ToDecimal(PrezzoPromoCDSecondoPeriodoFacile) : ObjScontrino.CanoneSecondoPeriodo;
                    ObjScontrino.DescrizioneAggiuntiva = "€ " + Convert.ToDecimal(Session["PromoCD_CanoneSecondoPeriodo"]).ToString("0.00") + " dopo i primi " + NumMesiPrezzoScontato.ToString() + " mesi";

                }


                if (AttivazionePromoCDFacile != null)
                {
                    drProdottoFromCopertura["AttivazioneIVAInclusa"] = Convert.ToDecimal(AttivazionePromoCDFacile);
                    ObjScontrino.Attivazione = Convert.ToDecimal(drProdottoFromCopertura["AttivazioneIVAInclusa"]);
                }

                DescrizioneDettaglioCoperturaAreaBianca = " in Area Bianca";
                PanelPromoCD.Visible = true;


                Session["PromoCD"] = true;

            } else if ((Session["AbilitatoProdottoSpecial"] == null || (bool)Session["AbilitatoProdottoSpecial"] == false) &&
                 velocitaftth.Contains(Convert.ToInt32(drProdottoFromCopertura["MaxVelocitaProfilo"])) &&
                 objCopertura.OpenFiber_ValoreCompleto.StartsWith("SI") && objCopertura.Copertura_FWA != "SI" && !PromoCD &&
                 objCopertura.easydelivery && Session["CodRiv"].ToString().EndsWith("MOL"))
            {
                //SEZIONE PROMO MOL OF CD 


                if (PrezzoPromoCDPrimoPeriodoMol != null)
                {
                    Session["PromoCD_CanonePrimoPeriodo"] = PrezzoPromoCDPrimoPeriodoMol;
                    ObjScontrino.Canone = Convert.ToDecimal(PrezzoPromoCDPrimoPeriodoMol);
                }

                if (PrezzoPromoCDSecondoPeriodoMol != null)
                {
                    Session["PromoCD_CanoneSecondoPeriodo"] = objOrdineFinale.TipoOfferta == "f_1" ? Convert.ToDecimal(PrezzoPromoCDSecondoPeriodoMol) : ObjScontrino.CanoneSecondoPeriodo;
                    ObjScontrino.DescrizioneAggiuntiva = "€ " + Convert.ToDecimal(Session["PromoCD_CanoneSecondoPeriodo"]).ToString("0.00") + " dopo i primi " + NumMesiPrezzoScontato.ToString() + " mesi";

                }

                if (AttivazionePromoCDMol != null)
                {
                    drProdottoFromCopertura["AttivazioneIVAInclusa"] = Convert.ToDecimal(AttivazionePromoCDMol);
                    ObjScontrino.Attivazione = Convert.ToDecimal(drProdottoFromCopertura["AttivazioneIVAInclusa"]);
                }

                DescrizioneDettaglioCoperturaAreaBianca = " in Area Bianca";
                PanelPromoCD.Visible = true;
                Session["PromoCD"] = true;

            } else
            {
                PanelPromoCD.Visible = false;
                Session["PromoCD"] = false;
                Session["PromoCD_CanonePrimoPeriodo"] = null;
                Session["PromoCD_CanoneSecondoPeriodo"] = null;

                if (!Session["CodRiv"].ToString().Contains("FACILE") && !Session["CodRiv"].ToString().EndsWith("MOL") && (Session["AbilitatoProdottoSpecial"] == null || (bool)Session["AbilitatoProdottoSpecial"] == false))
                {
                    PanelPromoGenerale.Visible = true;
                }
            }

            /*
            if (!Session["CodRiv"].ToString().Contains("FACILE") && !Session["CodRiv"].ToString().EndsWith("MOL"))
            {
                drProdottoFromCopertura["CanoneMensileIVAInclusa"] = "13,90";
                drProdottoFromCopertura["CanoneMensileIVAEsclusa"] = "13,90";
                ObjScontrino.Canone = Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileIVAInclusa"]);
            }
            */

            //----zona per aggiunta modifiche forzate-----

            ApplicaPrezziVip(); // prezzi di beactive.vip per chi arriva dal sito
            Session["OpzioneGamingApplicata"] = null; // prezzi appena ricalcolati: l'Opzione Gaming si riapplica alla conferma

            Session["Ecomm_ObjScontrino"] = ObjScontrino;
            Session["drProdottoFromCopertura"] = drProdottoFromCopertura;

            // parte velocità grafico e descrizione e prezzo prova 

            PrezzoProvaNMesi = "159,00";
            PrezzoBiennale = "459,00";

            DataTable dtPicco = inc_utility.FunctionGetDownloadProdottoAdsl(objOrdineFinale.iRifProdottoADSLID);
            GraficoMaxVelocita = dtPicco.Rows.Count > 0 ? dtPicco.Rows[0]["PiccoMbps"].ToString() : "0";
            if (GraficoMaxVelocita == "20")
            {
                DescrizioneDettaglioCopertura = "ADSL Rame fino a 20 Mega";
                GraficoVelocitaPresunta = Convert.ToInt32(objCopertura.maxVelocitaADSL).ToString() + "<br>Mb/s";
                GraficoVelocitaUpload = "1<br>Mb/s";
                GraficoPercentualeVelocitaPresunta = (objCopertura.maxVelocitaADSL * 100 / 20).ToString();
                imgBollinoCopetura = "wd-r.png";
            }
            if (GraficoMaxVelocita == "30")
            {
                //DescrizioneDettaglioCopertura = "Fibra Misto Rame fino a 30 Mega";
                DescrizioneDettaglioCopertura = "Fibra Misto Rame fino a 100 Mega";
                GraficoMaxVelocita = Convert.ToInt32(100).ToString();
                GraficoVelocitaPresunta = Convert.ToInt32(objCopertura.maxVelocitaVDSL).ToString() + "<br>Mb/s";
                GraficoVelocitaUpload = "3<br>Mb/s";
                GraficoPercentualeVelocitaPresunta = (objCopertura.maxVelocitaVDSL * 100 / 30).ToString();
                imgBollinoCopetura = "ws-fr.png";
            }
            if (GraficoMaxVelocita == "50")
            {
                //DescrizioneDettaglioCopertura = "Fibra Misto Rame fino a 50 Mega";
                DescrizioneDettaglioCopertura = "Fibra Misto Rame fino a 100 Mega";
                GraficoMaxVelocita = Convert.ToInt32(100).ToString();
                GraficoVelocitaPresunta = Convert.ToInt32(objCopertura.maxVelocitaVDSL).ToString() + "<br>Mb/s";
                GraficoVelocitaUpload = "20<br>Mb/s";
                GraficoPercentualeVelocitaPresunta = (objCopertura.maxVelocitaVDSL * 100 / 50).ToString();
                imgBollinoCopetura = "ws-fr.png";
            }
            if (GraficoMaxVelocita == "100")
            {
                DescrizioneDettaglioCopertura = "Fibra Misto Rame fino a 100 Mega";
                GraficoVelocitaPresunta = Convert.ToInt32(objCopertura.maxVelocitaVDSL).ToString() + "<br>Mb/s";
                GraficoVelocitaUpload = "30<br>Mb/s";
                GraficoPercentualeVelocitaPresunta = (objCopertura.maxVelocitaVDSL * 100 / 100).ToString();
                imgBollinoCopetura = "ws-fr.png";
            }
            if (GraficoMaxVelocita == "200")
            {
                DescrizioneDettaglioCopertura = "Fibra Misto Rame fino a 200 Mega";
                GraficoVelocitaPresunta = Convert.ToInt32(objCopertura.maxVelocitaEVDSL).ToString() + "<br>Mb/s";
                GraficoVelocitaUpload = "20<br>Mb/s";
                GraficoPercentualeVelocitaPresunta = (objCopertura.maxVelocitaEVDSL * 100 / 200).ToString();
                imgBollinoCopetura = "ws-fr.png";
            }
            if (GraficoMaxVelocita == "1000")
            {
                DescrizioneDettaglioCopertura = "Fibra fino a 1 Gigabit/s";
                GraficoMaxVelocita = "1<br>Gb/s";
                GraficoVelocitaPresunta = "1<br>Gb/s";
                GraficoVelocitaUpload = "300<br>Mb/s";
                GraficoPercentualeVelocitaPresunta = "100";
                imgBollinoCopetura = "wd-f.png";

                PrezzoProvaNMesi = "199,00";
                PrezzoBiennale = "579,00";

            } else
            {
                GraficoMaxVelocita += "<br>Mb/s";
            }

            // IPERFIBER dic 2026: IperFiber e IperFiber Mobile (f_4/f_5) sono 2,5 Giga in download e 1 Giga in upload, come su beactive.vip.
            // Vale anche finché il profilo di linea è quello della 1000 (segnaposto) e quando arriverà il profilo 2500.
            if (OffertaIper && (GraficoMaxVelocita == "1<br>Gb/s" || GraficoMaxVelocita == "2500<br>Mb/s"))
            {
                DescrizioneDettaglioCopertura = "Fibra fino a 2,5 Gigabit/s";
                GraficoMaxVelocita = "2,5<br>Gb/s";
                GraficoVelocitaPresunta = "2,5<br>Gb/s";
                GraficoVelocitaUpload = "1<br>Gb/s";
                GraficoPercentualeVelocitaPresunta = "100";
                imgBollinoCopetura = "wd-f.png";
            }

            // beactive.vip dic 2026: per chi arriva dal sito Base e Full (f_1/f_2) sono 1 Giga simmetrico, come sul sito.
            if (IngressoVip && objOrdineFinale != null && (objOrdineFinale.TipoOfferta == "f_1" || objOrdineFinale.TipoOfferta == "f_2") && GraficoMaxVelocita == "1<br>Gb/s")
            {
                DescrizioneDettaglioCopertura = "Fibra fino a 1 Gigabit/s simmetrica";
                GraficoVelocitaUpload = "1<br>Gb/s";
            }

            if (Convert.ToDecimal(GraficoPercentualeVelocitaPresunta) > 100)
            {
                GraficoVelocitaPresunta = GraficoMaxVelocita;
                GraficoPercentualeVelocitaPresunta = "100";
            }


            Session["PrezzoNMesi"] = PrezzoProvaNMesi;
            Session["PrezzoBiennale"] = PrezzoBiennale;

            GraficoPercentualeVelocitaPresunta = Convert.ToInt32(Convert.ToDecimal(GraficoPercentualeVelocitaPresunta)).ToString();

            var bAbilitatoCarta = false; //disabilitato per tutti il 22/12/2022
            var bAbilitatoRID = true;

            //dtPagamenti = inc_utility.FunctionGetPagamenti(objOrdineFinale.CodiceProdotto);

            //if (!Session["CodRiv"].ToString().Contains("FACILE") && !Session["CodRiv"].ToString().EndsWith("MOL"))
            //{
            //    dtPagamenti = inc_utility.FunctionGetPagamenti_WORK(objOrdineFinale.CodiceProdotto);
            //    bAbilitatoCarta = true;
            //}

            dtPagamenti = inc_utility.FunctionGetPagamenti_WORK(objOrdineFinale.CodiceProdotto);
            bAbilitatoCarta = true;

            dtPagamenti.Columns.Add("bAbilitato");



            //if (Session["CodRiv"].ToString().Contains("FACILE") || Session["CodRiv"].ToString().EndsWith("MOL"))
            //{
            //    bAbilitatoCarta = false;
            //    divPromoButtonCodice.Visible = false;

            //}

            foreach (DataRow dr in dtPagamenti.Rows)
            {
                dr["bAbilitato"] = dr["ID"].ToString() == "1" && bAbilitatoCarta
                    ? true
                    : dr["ID"].ToString() == "1" && !bAbilitatoCarta
                        ? false
                        : dr["ID"].ToString() == "10" && bAbilitatoRID ? true : dr["ID"].ToString() == "10" && !bAbilitatoRID ? false : (object)true;
            }

            Session["Ecomm_dtPagamenti"] = dtPagamenti;

            //VALORIZZAZIONE DI DEFAULT DEI CAMPI DELL'INDIRIZZO DEL SSO 

            SSO_Indirizzo.Text = objCopertura.IndirizzoOUT + " " + objCopertura.CivicoOUT;
            SSO_Citta.Text = objCopertura.ComuneOUT;
            SSO_CAP.Text = objCopertura.CapOUT;
            SSO_Provincia.Text = objCopertura.ProvinciaOUT;


            Session["CodOff"] = null;

        }

        public void FunctionVerificaCopertura(string Comune, string Indirizzo, string Civico)
        {
            objCopertura = new inc_utility.ObjCopertura();

            System.Diagnostics.Stopwatch timer = new Stopwatch();

            timer.Start();

            objCopertura = inc_utility.FunctionAPI_VerificaCopertura(Comune, Indirizzo, Civico);

            timer.Stop();

            TimeSpan timeTaken = timer.Elapsed;

            inc_utility.ControlloIP("vox/ecomm_verificacopertura_do", objCopertura, timeTaken.TotalMilliseconds.ToString("0"));

            if (Comune.ToUpper() == "TORTORETO" && Indirizzo.ToUpper() == "VIA ALDO MORO" && Civico.ToUpper() == "13/A")
            {
                objCopertura.Copertura_Fastweb_FTTCAB = 1;
            }


            if (objCopertura.Result == "KO")
            {

                if (Session["IdStatisticheFiber"] != null)
                {
                    inc_utility.FunctionUpdateNuovoOrdineStat_KOCopertura(Convert.ToInt32(Session["IdStatisticheFiber"]), "SI");
                }

                System.Diagnostics.Stopwatch timer2 = new Stopwatch();

                timer2.Start();

                objCopertura = inc_utility.FunctionAPI_VerificaCopertura(Comune, Indirizzo, Civico);

                timer2.Stop();

                TimeSpan timeTaken2 = timer.Elapsed;

                inc_utility.ControlloIP("vox/ecomm_verificacopertura_do", objCopertura, timeTaken2.TotalMilliseconds.ToString("0"));

                if (objCopertura.Result == "KO")
                {
                    PanelErrore.Visible = true;
                    LabelErroreAlert.Text = "Si è verificata un'anomalia. Reinserire i dati qui sotto per riprovare di nuovo la copertura.";
                    PanelVerificaCoperturaNew.Visible = true;

                    if (Session["IdStatisticheFiber"] != null)
                    {
                        inc_utility.FunctionUpdateNuovoOrdineStat_KOCopertura(Convert.ToInt32(Session["IdStatisticheFiber"]), "SI2");
                        inc_utility.FunctionUpdateNuovoOrdineStat_IndirizzoAnomalia(Convert.ToInt32(Session["IdStatisticheFiber"]), Comune, Indirizzo, Civico); // dic 2026: indirizzo per "Copertura senza esito" nel back office
                    }

                    return;
                }
            }


            // Dic 2026: indirizzo scritto male (es. "20 SETTEMBRE" invece di "XX SETTEMBRE"): si cerca quello giusto.
            // Se ne trova uno solo molto simile, objCopertura diventa quello dell'indirizzo corretto (vedi CorrezioneIndirizzo.cs).
            GestisciCorrezioneIndirizzo(Comune, Indirizzo, Civico);

            if (objCopertura.NumRisposte == 0)
            {
                PanelErrore.Visible = true;
                LabelErroreAlert.Text = "Siamo spiacenti il tuo indirizzo non è coperto dai nostri servizi!";
                PanelVerificaCoperturaNew.Visible = true;

                if (Session["IdStatisticheFiber"] != null)
                {
                    inc_utility.FunctionUpdateNuovoOrdineStat_Copertura(Convert.ToInt32(Session["IdStatisticheFiber"]), Comune, Indirizzo, Civico, "KO", "");
                }
                return;
            }



            //INDICAZIONE 26/05/2023
            if (objCopertura.bitcontainsOpenFiberPianificato)
            {
                objCopertura.OpenFiber_ValoreCompleto = "NO";
            }

            Session["ObjCopertura"] = objCopertura;

            inc_utility.ObjProdottiFromCoperturaIN objProdottiIN = new inc_utility.ObjProdottiFromCoperturaIN();

            objProdottiIN.sTipoProdotto = "BUNDLE";
            objProdottiIN.sTipoListino = "ECOMMERCE";
            objProdottiIN.sTipoClientela = "0";
            objProdottiIN.sCodiceProdotto = TagOffertaCopertura() + objOrdineFinale.CodiceProdotto; // IperFiber: "@f_4@" / "@f_5@" davanti (vedi SpCoperturaGestisceIper)
            objProdottiIN.sSottoCodice = "";
            objProdottiIN.iByPassCopertura = 0;
            objProdottiIN.ibitCopertura_Fastweb_ADSL = objCopertura.Copertura_Fastweb_ADSL;
            objProdottiIN.ibitCopertura_Fastweb_FTTCAB = objCopertura.Copertura_Fastweb_FTTCAB;
            objProdottiIN.ibitCopertura_Fastweb_FTTH = objCopertura.ibitCopertura_Fastweb_FTTH;
            objProdottiIN.ibitMiniDSLAM = objCopertura.MiniDSLAM;
            objProdottiIN.sVULA = objCopertura.Copertura_Fastweb_FTTCAB_VULA;
            objProdottiIN.sGPON = objCopertura.Copertura_Fastweb_GPON;
            objProdottiIN.sOpenFiber = objCopertura.OpenFiber_ValoreCompleto;
            objProdottiIN.sComune = objCopertura.ComuneOUT;
            objProdottiIN.mdownstream_bts_6db_asimm_eth = Convert.ToDecimal(objCopertura.maxVelocitaADSL);
            objProdottiIN.mdownstream_bts_12db_asimm_eth = Convert.ToDecimal(objCopertura.maxVelocitaADSL);
            objProdottiIN.mdownstream_bts_vula_nga = Convert.ToDecimal(objCopertura.maxVelocitaVDSL);
            objProdottiIN.mdownstream_evsdl_bts_vula_nga = Convert.ToDecimal(objCopertura.maxVelocitaEVDSL);
            objProdottiIN.ifascia_circuiti_term_eth_fibra_ottica = objCopertura.FasciaFibraOtticaInt;
            objProdottiIN.scopertura_bts_vula_nga = objCopertura.copertura_bts_vula_nga;
            objProdottiIN.scopertura_bts_nga_vula_ftth = objCopertura.copertura_bts_nga_vula_ftth;
            objProdottiIN.scopertura_bts_asimm_eth = objCopertura.copertura_bts_asimm_eth;
            objProdottiIN.scopertura_evsdl_bts_vula_nga = objCopertura.copertura_evsdl_bts_vula_nga;
            objProdottiIN.scopertura_circuiti_term_eth_fibra_ottica = objCopertura.copertura_circuiti_term_eth_fibra_ottica;
            objProdottiIN.iLineaNaked = 1;
            objProdottiIN.scopertura_bts_simm_eth = objCopertura.copertura_bts_simm_eth;
            objProdottiIN.sGPONseamless = objCopertura.sGPONseamless;
            objProdottiIN.scopertura_bts_olt_nga = objCopertura.clli_centrale_olt_bts_vula_nga;


            if (HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE"))
            {
                objProdottiIN.sTipoClientela = "4";
            }

            if (HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL"))
            {
                objProdottiIN.sTipoClientela = "5";
            }


            DataTable dt = inc_utility.GetProdotti_FromCopertura(objProdottiIN);

            if (dt.Rows.Count == 0)
            {
                PanelErrore.Visible = true;
                LabelErroreAlert.Text = "Siamo spiacenti il tuo indirizzo non è coperto dai nostri servizi!";
                PanelVerificaCoperturaNew.Visible = true;
                return;
            }



            Session["TblProdottiPrimaChiamata"] = dt;


            objOrdineFinale.CodiceProdotto = dt.Rows[0]["Codice"].ToString();
            objOrdineFinale.iRifProdottoADSLID = Convert.ToInt32(dt.Rows[0]["RifProdottoADSL"]);

            Session["objOrdineFinale"] = objOrdineFinale;

            inc_utility.ObjProdottiFromCoperturaIN objProdottoIN = new inc_utility.ObjProdottiFromCoperturaIN();

            objProdottoIN.sTipoProdotto = "BUNDLE";
            objProdottoIN.sCodiceProdotto = TagOffertaCopertura() + dt.Rows[0]["Codice"].ToString();
            objProdottoIN.sSottoCodice = dt.Rows[0]["SottoCodice"].ToString();
            objProdottoIN.iByPassCopertura = 1;
            //dati copertura
            objProdottoIN.ibitCopertura_Fastweb_ADSL = objCopertura.Copertura_Fastweb_ADSL;
            objProdottoIN.ibitCopertura_Fastweb_FTTCAB = objCopertura.Copertura_Fastweb_FTTCAB;
            objProdottoIN.ibitCopertura_Fastweb_FTTH = objCopertura.ibitCopertura_Fastweb_FTTH;
            objProdottoIN.ibitMiniDSLAM = objCopertura.MiniDSLAM;
            objProdottoIN.sVULA = objCopertura.Copertura_Fastweb_FTTCAB_VULA;
            objProdottoIN.sGPON = objCopertura.Copertura_Fastweb_GPON;
            objProdottoIN.sOpenFiber = objCopertura.OpenFiber_ValoreCompleto;
            objProdottoIN.sComune = objCopertura.ComuneOUT;
            objProdottoIN.mdownstream_bts_6db_asimm_eth = Convert.ToDecimal(objCopertura.maxVelocitaADSL);
            objProdottoIN.mdownstream_bts_12db_asimm_eth = Convert.ToDecimal(objCopertura.maxVelocitaADSL);
            objProdottoIN.mdownstream_bts_vula_nga = Convert.ToDecimal(objCopertura.maxVelocitaVDSL);
            objProdottoIN.mdownstream_evsdl_bts_vula_nga = Convert.ToDecimal(objCopertura.maxVelocitaEVDSL);
            objProdottoIN.ifascia_circuiti_term_eth_fibra_ottica = objCopertura.FasciaFibraOtticaInt;
            objProdottoIN.scopertura_bts_vula_nga = objCopertura.copertura_bts_vula_nga;
            objProdottoIN.scopertura_bts_nga_vula_ftth = objCopertura.copertura_bts_nga_vula_ftth;
            objProdottoIN.scopertura_bts_asimm_eth = objCopertura.copertura_bts_asimm_eth;
            objProdottoIN.scopertura_evsdl_bts_vula_nga = objCopertura.copertura_evsdl_bts_vula_nga;
            objProdottoIN.scopertura_circuiti_term_eth_fibra_ottica = objCopertura.copertura_circuiti_term_eth_fibra_ottica;
            objProdottoIN.scopertura_bts_simm_eth = objCopertura.copertura_bts_simm_eth;
            objProdottoIN.sGPONseamless = objCopertura.sGPONseamless;
            objProdottoIN.scopertura_bts_olt_nga = objCopertura.clli_centrale_olt_bts_vula_nga;

            if (HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE"))
            {
                objProdottoIN.sTipoClientela = "4";
            }
            if (HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL"))
            {
                objProdottoIN.sTipoClientela = "5";
            }


            DataTable dtProdotto = inc_utility.GetProdotti_FromCopertura(objProdottoIN);

            if (dtProdotto.Rows.Count == 0)
            {
                PanelErrore.Visible = true;
                LabelErroreAlert.Text = "Siamo spiacenti il tuo indirizzo non è coperto dai nostri servizi!";
                PanelVerificaCoperturaNew.Visible = true;
                return;
            }

            foreach (System.Data.DataColumn col in dtProdotto.Columns) col.ReadOnly = false;

            drProdottoFromCopertura = dtProdotto.Rows[0];


            // ------ CANONE E ATTIVAZIONE FORZATI PER COMPUTERHOUSE --------- //

            if (Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"] == true)
            {
                drProdottoFromCopertura["AttivazioneIVAInclusa"] = "40";
                drProdottoFromCopertura["AttivazioneIVAEsclusa"] = "40";
                drProdottoFromCopertura["CanoneMensileIVAInclusa"] = "24,40";
                drProdottoFromCopertura["CanoneMensileIVAEsclusa"] = "24,40";
                drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAInclusa"] = 0;
                drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAEsclusa"] = 0;
                drProdottoFromCopertura["MesiPeriodo"] = 0;
                drProdottoFromCopertura["DescrizioneAggiuntiva"] = "";
            }

            if (objOrdineFinale.iRifProdottoADSLID == 9140 || objOrdineFinale.iRifProdottoADSLID == 9608)
            {
                drProdottoFromCopertura["AttivazioneIVAInclusa"] = "9,90";
                drProdottoFromCopertura["AttivazioneIVAEsclusa"] = "8,11";
            }

            // IperFiber / IperFiber Mobile: attivazione propria, ridotta in area bianca
            if (OffertaIper)
            {
                bool areaBianca = objCopertura.AreaBiancaOpen == "SI";
                decimal att = objOrdineFinale.TipoOfferta == "f_5"
                    ? (areaBianca ? AttivazioneIperMobileAreaBianca : AttivazioneIperMobile)
                    : (areaBianca ? AttivazioneIperAreaBianca : AttivazioneIper);
                drProdottoFromCopertura["AttivazioneIVAInclusa"] = att;
                drProdottoFromCopertura["AttivazioneIVAEsclusa"] = Math.Round(att / 1.22m, 2);
            }


            Session["drProdottoFromCopertura"] = drProdottoFromCopertura;


            /*
            if (objOrdineFinale.TipoOfferta == "f_2" && !HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE") && !HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL"))
            {
                drProdottoFromCopertura["AttivazioneIVAInclusa"] = Convert.ToDecimal(drProdottoFromCopertura["AttivazioneIVAInclusa"]) + 10;

            }
            */

            //if ( objOrdineFinale.TipoOfferta == "f_2" && HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE") ) {
            //    drProdottoFromCopertura["AttivazioneIVAInclusa"] = Convert.ToDecimal(drProdottoFromCopertura["AttivazioneIVAInclusa"]) + 3;

            //}

            //if (objOrdineFinale.TipoOfferta == "f_2" && HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL"))
            //{
            //    drProdottoFromCopertura["AttivazioneIVAInclusa"] = Convert.ToDecimal(drProdottoFromCopertura["AttivazioneIVAInclusa"]) ;

            //}


            FunctionShowPanelDettagliCopertura();

            if (Session["IdStatisticheFiber"] != null)
            {

                string tecnologia = "";
                if (objOrdineFinale.TipoOfferta == "f_1")
                {
                    tecnologia = "BASE ";
                } else if (objOrdineFinale.TipoOfferta == "f_2")
                {
                    tecnologia = "FULL ";
                } else if (objOrdineFinale.TipoOfferta == "f_3")
                {
                    tecnologia = "PLUS ";
                } else if (objOrdineFinale.TipoOfferta == "f_4")
                {
                    tecnologia = "IPER ";
                } else if (objOrdineFinale.TipoOfferta == "f_5")
                {
                    tecnologia = "IPERMOBILE ";
                }

                int velocita = Convert.ToInt32(drProdottoFromCopertura["MaxVelocitaProfilo"]);

                if (velocita <= 20)
                {
                    tecnologia += "ADSL";
                } else if (velocita > 20 && velocita < 1000)
                {
                    tecnologia += "FTTC";
                } else if (velocita >= 1000)
                {
                    tecnologia += "FTTH";

                    if (objCopertura.AreaBiancaOpen == "SI")
                    {
                        tecnologia += " CD";
                    }
                }

                inc_utility.FunctionUpdateNuovoOrdineStat_Copertura(Convert.ToInt32(Session["IdStatisticheFiber"]), objCopertura.ComuneOUT, objCopertura.IndirizzoOUT, objCopertura.CivicoOUT, "OK", tecnologia);
            }

            // SHOP PROVA (Visite): tecnologia della copertura per le visite nel back office (ADSL, FTTC, FTTH, FTTH CD), letta da Site_Plus.Master
            try
            {
                int velocitaVisita = Convert.ToInt32(drProdottoFromCopertura["MaxVelocitaProfilo"]);
                Session["BeVisitaTecnologia"] = velocitaVisita <= 20 ? "ADSL" : velocitaVisita < 1000 ? "FTTC" : (objCopertura.AreaBiancaOpen == "SI" ? "FTTH CD" : "FTTH");
            }
            catch { }

        }



        protected void ButtonPanelVerifica_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;

            // sessione ricostruita: la scelta dell'offerta riparte normalmente, senza messaggio
            if (SessioneOrdinePersa) { PanelErrore.Visible = false; }

            FunctionShowPanelCopertura(btn.CommandArgument);

            // indirizzo già verificato sul sito (step=3 senza offerta): niente form, verifica diretta
            if (Session[SessionIndirizzoDaSito] is string[] ind && ind.Length == 3
                && objOrdineFinale != null && !string.IsNullOrEmpty(objOrdineFinale.TipoOfferta) && !PanelOfferteVisibile())
            {
                Session.Remove(SessionIndirizzoDaSito); // una volta sola: se la verifica fallisce il cliente usa il form
                PaginaDiAltraFinestra = false;
                PanelVerificaCoperturaNew.Visible = false;
                FunctionVerificaCopertura(ind[0], ind[1], ind[2]);
            }
        }

        // ===================== INDIRIZZI SCRITTI MALE (dic 2026) =====================
        // Testi mostrati nella pagina (Shop_Plus.aspx): nota sopra l'esito positivo, "Forse intendevi..." sotto l'errore.
        protected string NotaIndirizzoCorretto { get { return Session[SessionNotaCorrezione] as string ?? ""; } }
        protected string ProposteIndirizzo = "";
        // true = sopra l'esito si scrive "Hai scritto ... abbiamo verificato ..." con il link "Non è il tuo indirizzo?"
        private const bool AvvisaClienteCorrezione = false;
        private const string SessionNotaCorrezione = "CorrezioneIndirizzoNota";
        private const string SessionUltimaCorrezione = "CorrezioneIndirizzoUltima";   // Risultato dell'ultima ricerca
        private const string SessionRifiutata = "CorrezioneIndirizzoRifiutata";       // originale per cui il cliente ha detto "non è il mio"

        private void GestisciCorrezioneIndirizzo(string Comune, string Indirizzo, string Civico)
        {
            try
            {
                Session.Remove(SessionNotaCorrezione);
                LinkIndirizzoNonMio.Visible = false;
                int? idStat = Session["IdStatisticheFiber"] != null ? (int?)Convert.ToInt32(Session["IdStatisticheFiber"]) : null;
                string codRiv = Session["CodRiv"] != null ? Session["CodRiv"].ToString() : null;
                var ultima = Session[SessionUltimaCorrezione] as CorrezioneIndirizzo.Risultato;

                // il cliente ha premuto uno dei "Forse intendevi..."
                if (Request.Form["beCorrezioneProposta"] == "1" && ultima != null && ultima.Modo == "PROPOSTA")
                {
                    var scelto = new CorrezioneIndirizzo.Indirizzo { Comune = Comune.Trim().ToUpper(), Via = Indirizzo.Trim().ToUpper(), Civico = Civico.Trim().ToUpper() };
                    CorrezioneIndirizzo.Registra(idStat, codRiv, "SCELTA", ultima.Originale, scelto, ultima.Punteggio, null, objCopertura.NumRisposte > 0 ? "OK" : "KO");
                    Session.Remove(SessionUltimaCorrezione);
                    return;
                }

                if (objCopertura.NumRisposte != 0 || objCopertura.Result == "KO" || !CorrezioneIndirizzo.Attiva) return;

                // lo stesso indirizzo per cui il cliente ha appena detto "non è il mio": si verifica così com'è
                string chiave = (Comune + "|" + Indirizzo + "|" + Civico).Trim().ToUpper();
                if (Session[SessionRifiutata] as string == chiave) return;

                var ris = CorrezioneIndirizzo.Cerca(Comune, Indirizzo, Civico);

                if (ris.Modo == "AUTOMATICA")
                {
                    var c = ris.Corretto;
                    var nuova = inc_utility.FunctionAPI_VerificaCopertura(c.Comune, c.Via, c.Civico);
                    bool ok = nuova.Result != "KO" && nuova.NumRisposte > 0;
                    ris.IdTraccia = CorrezioneIndirizzo.Registra(idStat, codRiv, "AUTOMATICA", ris.Originale, c, ris.Punteggio, null, ok ? "OK" : "KO");
                    Session[SessionUltimaCorrezione] = ris;
                    if (ok)
                    {
                        objCopertura = nuova; // da qui la verifica prosegue con l'indirizzo corretto
                        if (!AvvisaClienteCorrezione) return; // silvia 13/12: si sostituisce senza dire nulla (resta la traccia)
                        Session[SessionNotaCorrezione] = "Hai scritto <b>" + HttpUtility.HtmlEncode(ris.Originale.Testo) + "</b>: abbiamo verificato l'indirizzo più simile presente nello stradario, <b>"
                            + HttpUtility.HtmlEncode(c.Testo) + "</b>.";
                        LinkIndirizzoNonMio.Visible = true;
                    }
                    else
                    {
                        ProposteIndirizzo = "<div style=\"margin-top:8px\">Abbiamo provato anche <b>" + HttpUtility.HtmlEncode(c.Testo) + "</b>, l'indirizzo più simile a quello che hai scritto: neanche questo risulta coperto.</div>";
                    }
                    return;
                }

                ris.IdTraccia = CorrezioneIndirizzo.Registra(idStat, codRiv, ris.Modo, ris.Originale, null, ris.Punteggio, ris.Proposte, "KO");
                Session[SessionUltimaCorrezione] = ris;
                if (ris.Modo == "PROPOSTA") ProposteIndirizzo = CorrezioneIndirizzo.HtmlProposte(ris);
            }
            catch (Exception ex)
            {
                // la correzione è un aiuto: se qualcosa va storto la verifica resta quella di prima
                System.Diagnostics.Trace.TraceWarning("GestisciCorrezioneIndirizzo: " + ex.Message);
            }
        }

        // "Non è il mio indirizzo": si torna al modulo e lo stesso indirizzo non viene più corretto in questa sessione
        protected void LinkIndirizzoNonMio_Click(object sender, EventArgs e)
        {
            var ultima = Session[SessionUltimaCorrezione] as CorrezioneIndirizzo.Risultato;
            if (ultima != null && ultima.Modo == "AUTOMATICA")
            {
                int? idStat = Session["IdStatisticheFiber"] != null ? (int?)Convert.ToInt32(Session["IdStatisticheFiber"]) : null;
                string codRiv = Session["CodRiv"] != null ? Session["CodRiv"].ToString() : null;
                CorrezioneIndirizzo.Registra(idStat, codRiv, "RIFIUTATA", ultima.Originale, ultima.Corretto, ultima.Punteggio, null, null);
                Session[SessionRifiutata] = (ultima.Originale.Comune + "|" + ultima.Originale.Via + "|" + ultima.Originale.Civico).Trim().ToUpper();
            }
            Session.Remove(SessionUltimaCorrezione);
            Session.Remove(SessionNotaCorrezione);
            LinkIndirizzoNonMio.Visible = false;
            PanelDettaglioCopertura.Visible = false;
            PanelErrore.Visible = true;
            LabelErroreAlert.Text = "Inserisci di nuovo comune, indirizzo e civico: verificheremo l'indirizzo così come lo scrivi.";
            PanelVerificaCoperturaNew.Visible = true;
        }

        // ===================== INDIRIZZO PASSATO DAL SITO (step=3, dic 2026) =====================
        private const string SessionIndirizzoDaSito = "IndirizzoDaSito";

        // comune / indirizzo / civico dall'URL (o dal POST): spazi normalizzati, maiuscolo, lunghezza massima.
        // null se mancante o vuoto.
        private string ParametroIndirizzo(string nome)
        {
            string v = Request[nome];
            if (v == null) return null;
            v = Regex.Replace(v, @"\s+", " ").Trim().ToUpperInvariant();
            if (v.Length == 0 || v.Length > 120) return null;
            return v;
        }

        // ingresso dal sito memorizzato prima del redirect all'URL pulito
        [Serializable]
        private class IngressoSito
        {
            public string Offerta, Comune, Indirizzo, Civico;
            public bool TemaVip;
        }
        private const string SessionIngressoDaSito = "IngressoDaSito";
        private IngressoSito IngressoDaSito;

        // GET con step=3 e indirizzo completo: salva tutto in sessione e rimanda a Shop_Plus.aspx con i soli
        // parametri rimasti (es. CodRiv, codoff). true = redirect fatto, la pagina non va disegnata.
        private bool SalvaIngressoDaSitoERedirect()
        {
            if (!Request.HttpMethod.Equals("GET", StringComparison.OrdinalIgnoreCase)) return false;
            if (Request.QueryString["step"] != "3") return false;

            var ing = IngressoDaRichiesta();
            if (ing == null) return false;
            // il referer (beactive.vip) dopo il redirect non è garantito: il tema si decide adesso
            ing.TemaVip = Site_Plus.CalcolaTemaVip(Context);
            Session[SessionIngressoDaSito] = ing;

            string[] daTogliere = { "step", "o", "comune", "indirizzo", "civico", "tec", "ab", "tema" };
            var resto = HttpUtility.ParseQueryString(Request.QueryString.ToString());
            foreach (string k in daTogliere) resto.Remove(k);
            string url = Request.Url.AbsolutePath + (resto.Count > 0 ? "?" + resto.ToString() : "");

            RichiestaScartata = true; // niente rendering, OnPreRender e statistiche su questa richiesta
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Redirect(url, false);
            Context.ApplicationInstance.CompleteRequest();
            return true;
        }

        // null se manca uno tra comune, indirizzo e civico
        private IngressoSito IngressoDaRichiesta()
        {
            var ing = new IngressoSito
            {
                Comune = ParametroIndirizzo("comune"),
                Indirizzo = ParametroIndirizzo("indirizzo"),
                Civico = ParametroIndirizzo("civico"),
                Offerta = PulisciTipoOffertaIngresso(Request["o"])
            };
            return (ing.Comune == null || ing.Indirizzo == null || ing.Civico == null) ? null : ing;
        }

        private static string PulisciTipoOffertaIngresso(string v)
        {
            v = (v ?? "").Trim().ToLowerInvariant();
            return Regex.IsMatch(v, "^f_[0-9]{1,2}$") ? v : null;
        }

        private bool PanelOfferteVisibile()
        {
            return PanelOfferte.Visible || PanelOfferteSpecial.Visible;
        }

        protected void ButtonVerificaCopertura_Click(object sender, EventArgs e)
        {
            // sessione ricostruita: se l'offerta è nota la verifica prosegue normalmente
            if (SessioneOrdinePersa)
            {
                if (objOrdineFinale == null || string.IsNullOrEmpty(objOrdineFinale.TipoOfferta)) return; // resta la scelta offerta con il messaggio
                PanelErrore.Visible = false;
            }
            PaginaDiAltraFinestra = false; // una nuova verifica fa ripartire il giro da questa finestra
            if (Request["inputComune"] != null && Request["inputIndirizzo"] != null && Request["inputCivico"] != null)
            {
                FunctionVerificaCopertura(Request["inputComune"].Trim(), Request["inputIndirizzo"].Trim(), Request["inputCivico"].Trim());
                return;
            }


            FunctionVerificaCopertura(ComuneHidden.Value.Trim(), IndirizzoHidden.Value.Trim(), CivicoHidden.Value.Trim());

        }

        protected void ButtonConfermaDatiOrdine_Click(object sender, EventArgs e)
        {
            // prima: stato mancante -> NullReferenceException -> Error.aspx (13 casi il 22/10, 10 il 21/10)
            if (!VerificaStatoPerHandler()) return;

            // stesso ordine già confermato in questa sessione (doppio clic, tasto Indietro, rifacimento):
            // non se ne crea un secondo identico
            string firmaOrdine = FirmaOrdine();
            if (Session["UltimoOrdineFirma"] as string == firmaOrdine && Session["UltimoOrdineID"] != null)
            {
                Response.Redirect("Shop_Plus_Ok.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            DataTable dtDatiProfilo = inc_utility.FunctionDatiProfilo(objOrdineFinale.CodiceProdotto);

            ApplicaOpzioneGaming(); // Opzione Gaming: +1,50 al canone e FRITZ!Box 4690 (vedi CpeGaming4690)

            //INSERIMENTO DATI SSO REGISTRACLIENTE 

            int iClienteID = 0;


            inc_utility.ObjSSO objSSO = new inc_utility.ObjSSO();

            objSSO.sNome = SSO_Nome.Text.Trim();
            objSSO.sCognome = SSO_Cognome.Text.Trim();
            objSSO.sCodiceFiscale = SSO_CodiceFiscale.Text.Trim();
            objSSO.sTelefono = SSO_Telefono.Text.Trim();
            objSSO.sEMail = SSO_Email.Text.Trim();
            objSSO.sProdotto = objOrdineFinale.CodiceProdotto;
            objSSO.sIPAddress = inc_utility.GetIP();


            SSO_Indirizzo.Text = SSO_Indirizzo.Text.Trim() != "" ? SSO_Indirizzo.Text.Trim() : objCopertura.IndirizzoOUT + " " + objCopertura.CivicoOUT;
            SSO_Citta.Text = SSO_Citta.Text.Trim() != "" ? SSO_Citta.Text.Trim() : objCopertura.ComuneOUT;
            SSO_CAP.Text = SSO_CAP.Text.Trim() != "" ? SSO_CAP.Text.Trim() : objCopertura.CapOUT;
            SSO_Provincia.Text = SSO_Provincia.Text.Trim() != "" ? SSO_Provincia.Text.Trim() : objCopertura.ProvinciaOUT;



            if (Int64.TryParse(objSSO.sCodiceFiscale, out Int64 n)) //BUSINESS
            {
                objSSO.sRagioneSociale = SSO_RagioneSociale.Text.Trim();
                objSSO.sSedeLegaleIndirizzo = SSO_Indirizzo.Text.Trim();
                objSSO.sSedeLegaleCitta = SSO_Citta.Text.Trim();
                objSSO.sSedeLegaleProvincia = SSO_Provincia.Text.Trim();
                objSSO.sSedeLegaleCAP = SSO_CAP.Text.Trim();
            } else // PRIVATO
            {
                objSSO.sIndirizzo = SSO_Indirizzo.Text.Trim();
                objSSO.sCitta = SSO_Citta.Text.Trim();
                objSSO.sProvincia = SSO_Provincia.Text.Trim();
                objSSO.sCAP = SSO_CAP.Text.Trim();
            }

            if (P_CheckBoxPrivacy.Checked)
            {
                objSSO.sAccettazionePrivacy = "0;0;1";
            }




            // Cliente già registrato in questa sessione ma l'utente ha poi corretto i dati:
            // prima veniva riusato il cliente con i dati vecchi. Ora si riprova l'iscrizione con i dati attuali.
            if (objOrdineFinale.iClienteID != 0 &&
                Session["SSO_FirmaDatiRegistrati"] as string != null &&
                Session["SSO_FirmaDatiRegistrati"] as string != FirmaDatiCliente(objSSO))
            {
                RegistraClienteSeNecessario(objSSO, objOrdineFinale, "ConfermaOrdine");
            }

            if (objOrdineFinale.iClienteID == 0)
            {

                int retval = 0;

                inc_utility.FunctionProceduraSSO_NuovaIscrizione(objSSO, ref retval, ref iClienteID);

                if (retval == 0)
                {
                    Session["SSO_FirmaDatiRegistrati"] = FirmaDatiCliente(objSSO);
                }

                if (retval != 0)
                {
                    PanelErrore.Visible = true;
                    LabelErroreAlert.Text = "Si è verificato un errore con l'inserimento dell'ordine! " + inc_utility.FunctionErroreiRetVal(retval);

                    PanelDettaglioCopertura.Visible = true;
                    ClientScript.RegisterStartupScript(GetType(), "Do-clickPanelSSO", "window.setTimeout(function(){ ShowDatiInserimento()},0);", true);

                    return;
                }
            } else
            {
                iClienteID = objOrdineFinale.iClienteID;
            }




            string Privacy = Request["privacyFacoltativo3"] != null && Request["privacyFacoltativo3"] == "1" ? "0;0;1" : "0;0;0";

            inc_utility.FunctionClientiAggiornaCampo(iClienteID, "PRIVACY", Privacy);


            int VOXCliWorkID = 0;
            string Prefisso = "";

            // SE PRODOTTO CONTIENE UN CLI ALLORA CHIAMO LA WORK 

            if (ObjScontrino.ServiziAggiuntivi.Any(s => s.Tipo == "CLI"))
            {

                objOrdineFinale.iNumeroCanali = 1;

                DataTable dtPrefisso = inc_utility.FunctionPrefissiCap(objCopertura.CapOUT);


                if (dtPrefisso.Rows.Count > 0)
                {
                    Prefisso = dtPrefisso.Rows[0]["Prefisso"].ToString();
                } else
                {
                    DataTable dtPrefissi = inc_utility.FunctionTuttiPrefissi();
                    if (dtPrefissi.Rows.Count > 0)
                    {
                        foreach (DataRow dr in dtPrefissi.Rows)
                        {
                            if (dr["Comune"].ToString().ToUpper() == objCopertura.ComuneOUT.ToUpper())
                            {
                                Prefisso = dr["prefisso"].ToString();
                            }
                        }
                    }
                }

                if (Prefisso == "")
                {
                    inc_utility.SendSYSAdmin("Prefisso non trovato", "Prefisso non trovato per il comune: " + objCopertura.ComuneOUT);
                }

                inc_utility.ObjCliWorkIN objCli = new inc_utility.ObjCliWorkIN();

                objCli.iNumeroCanali = 1;
                objCli.sPrefisso = Prefisso;
                objCli.sTipoFonia = "0";

                if (Request["DomandaMigNumeroTelefono"] != null && Convert.ToInt16(Request["DomandaMigNumeroTelefono"]) == 1)
                {

                    if (NumeroDaPortare.Text != "")
                    {
                        objCli.sNumeroDaPortare = NumeroDaPortare.Text;
                    }

                    if (CodiceMigrazioneTelefono.Text != "")
                    {
                        objCli.sCodiceMigrazione = CodiceMigrazioneTelefono.Text;
                    }




                }




                inc_utility.FunctionInserisciCliWork(objCli, ref VOXCliWorkID);

            }


            string PagamentoID = Request["pagvox"].ToString();

            objOrdineFinale.iClienteID = iClienteID;

            objOrdineFinale.iPagamentoID = Convert.ToInt32(PagamentoID);
            objOrdineFinale.sCodRiv = Session["CodRiv"].ToString() + "@" + objOrdineFinale.TipoOfferta + "@";
            // prezzi beactive.vip: la procedura d'ordine applica l'attivazione del sito (sCodRiv è varchar(30))
            if (SpOrdineGestisceVip && Session["PrezziVip"] != null)
            {
                string marcatoreVip = "@" + Session["PrezziVip"].ToString() + "@";
                if ((objOrdineFinale.sCodRiv + marcatoreVip).Length <= 30) objOrdineFinale.sCodRiv += marcatoreVip;
            }
            objOrdineFinale.iProdottoVoxID = Convert.ToInt32(dtDatiProfilo.Rows[0]["RifProdottoVox"]);
            objOrdineFinale.sCodiceOffertaTrafficoStartup = Session["CodOff"] is null || Session["CodOff"].ToString() == "" ? "" : Session["CodOff"].ToString();
            objOrdineFinale.iWorkID_EMail = 0;
            objOrdineFinale.sPrefisso = "";
            objOrdineFinale.sNumero = Request["DomandaMigConnettivita"] != null && Convert.ToInt16(Request["DomandaMigConnettivita"]) == 1 ? "P" : "";
            objOrdineFinale.iRifTipoLinea = 1;
            objOrdineFinale.iRifTipoPresa = 1;

            objOrdineFinale.sSedeIndirizzo = objCopertura.IndirizzoOUT + " " + objCopertura.CivicoOUT;
            objOrdineFinale.sSedeCitta = objCopertura.ComuneOUT;
            objOrdineFinale.sSedeCAP = objCopertura.CapOUT;
            objOrdineFinale.sSedeProv = objCopertura.ProvinciaOUT;

            //REMAP OPENFIBER
            if (arrProdottiAdslOpenFiber.Contains(objOrdineFinale.iRifProdottoADSLID) && objCopertura.RemapOF == "SI")
            {
                objOrdineFinale.sSedeIndirizzo = objCopertura.RemapOFParticella + " " + objCopertura.RemapOFIndirizzo + " " + objCopertura.CivicoOUT;
            }

            objOrdineFinale.sSpedNome = SSO_Sped_Nome.Text.Trim() != "" ? SSO_Sped_Nome.Text.Trim().ToUpper() : (Int64.TryParse(objSSO.sCodiceFiscale, out Int64 x) ? objSSO.sRagioneSociale : objSSO.sNome + " " + objSSO.sCognome);
            objOrdineFinale.sSpedIndirizzo = SSO_Sped_Indirizzo.Text.Trim() != "" ? SSO_Sped_Indirizzo.Text.Trim().ToUpper() : objCopertura.IndirizzoOUT + " " + objCopertura.CivicoOUT;
            objOrdineFinale.sSpedCitta = SSO_Sped_Citta.Text.Trim() != "" ? SSO_Sped_Citta.Text.Trim().ToUpper() : objCopertura.ComuneOUT;
            objOrdineFinale.sSpedCAP = SSO_Sped_CAP.Text.Trim() != "" ? SSO_Sped_CAP.Text.Trim().ToUpper() : objCopertura.CapOUT;
            objOrdineFinale.sSpedProv = SSO_Sped_Provincia.Text.Trim() != "" ? SSO_Sped_Provincia.Text.Trim().ToUpper() : objCopertura.ProvinciaOUT;


            if (Int64.TryParse(objSSO.sCodiceFiscale, out Int64 a)) //BUSINESS
            {
                objOrdineFinale.sIntestatario = objSSO.sRagioneSociale;
                objOrdineFinale.sPartitaIVA = objSSO.sCodiceFiscale;
                objOrdineFinale.sCodiceFiscale = "";
            } else // SE PRIVATO
            {
                objOrdineFinale.sIntestatario = objSSO.sNome + " " + objSSO.sCognome;
                objOrdineFinale.sPartitaIVA = "";
                objOrdineFinale.sCodiceFiscale = objSSO.sCodiceFiscale;
            }

            objOrdineFinale.sContatto = objSSO.sNome + " " + objSSO.sCognome;
            objOrdineFinale.sContattoRecapito = objSSO.sTelefono;

            objOrdineFinale.mImportoSetupII = ObjScontrino.AttivazioneAggiuntiva;
            objOrdineFinale.mCanoneAggiuntivoII = ObjScontrino.CanoneAggiuntivo;

            objOrdineFinale.iRifIPStatici = 1;
            objOrdineFinale.sCodiceMigrazione = Request["DomandaMigConnettivita"] != null && Convert.ToInt16(Request["DomandaMigConnettivita"]) == 1 ? CodiceMigrazioneInternet.Text.Trim() : "";
            objOrdineFinale.iListaDirectoryNumbersID = 0;

            objOrdineFinale.iNumCLIAggiuntivi = 0;
            objOrdineFinale.iVox_CLI_WorkID = VOXCliWorkID;

            objOrdineFinale.sPrefissoCLI = Prefisso;


            string bitAnticipato = "0";
            foreach (DataRow dr in dtPagamenti.Rows)
            {
                if (dr["ID"].ToString() == PagamentoID)
                {
                    bitAnticipato = dr["Anticipato"].ToString();
                }
            }

            if (PagamentoID == "9")
            {
                bitAnticipato = "1";
            }

            objOrdineFinale.bitPagamVoxAnticipato = Convert.ToInt32(bitAnticipato);
            objOrdineFinale.iTipoPagamVoxDilazionato = Convert.ToInt32(PagamentoID);
            objOrdineFinale.bitPagamTrafficoPrepagato = 0;
            objOrdineFinale.iTipoPagamTrafficoPosticipato = Convert.ToInt32(PagamentoID);


            if (Session["ObjCopertura"] != null)
            {
                objCopertura = (inc_utility.ObjCopertura)Session["ObjCopertura"];

                objOrdineFinale.sCarrier = "";

                string MaxVelocitaProfilo = drProdottoFromCopertura["MaxVelocitaProfilo"].ToString();

                if (objCopertura.bitcontainsVDSLPianificato && (MaxVelocitaProfilo == "30" || MaxVelocitaProfilo == "50" || MaxVelocitaProfilo == "100"))
                {
                    objOrdineFinale.sCarrier += "-p";
                } else if (objCopertura.bitcontainsEVDSLPianificato && MaxVelocitaProfilo == "200")
                {
                    objOrdineFinale.sCarrier += "-p";
                } else if (objCopertura.bitcontainsFTTHPianificato && MaxVelocitaProfilo == "1000" && Session["CodiceProdotto"] != null && !Session["CodiceProdotto"].ToString().ToUpper().Contains("OF"))
                {
                    objOrdineFinale.sCarrier += "-p";
                } else if (objCopertura.bitcontainsOpenFiberPianificato && MaxVelocitaProfilo == "1000" && Session["CodiceProdotto"] != null && Session["CodiceProdotto"].ToString().ToUpper().Contains("OF"))
                {
                    objOrdineFinale.sCarrier += "-p";
                } else if (objCopertura.AreaBiancaOpen == "SI" &&
                      (objCopertura.STATO_BUILDING == "105" || objCopertura.STATO_SCALA_PALAZZINA == "105" || objCopertura.STATO_BUILDING == "106" || objCopertura.STATO_SCALA_PALAZZINA == "106") &&
                      objOrdineFinale.CodiceProdotto.ToString().ToUpper().Contains("OF"))
                {
                    objOrdineFinale.sCarrier += "-pa";
                }

                if (objCopertura.OpenFiber == "SI" && objCopertura.OpenFiber_POP.Trim() != "")
                {
                    objOrdineFinale.sCarrier += "-OFP:" + objCopertura.OpenFiber_POP;
                }


            }

            if (drProdottoFromCopertura["MaxVelocitaProfilo"].ToString() != "")
            {
                if (drProdottoFromCopertura["MaxVelocitaProfilo"].ToString() != "20")
                {
                    objOrdineFinale.sDownload_ADSL_MIN = objCopertura.maxVelocitaADSL.ToString();
                    objOrdineFinale.sDownload_ADSL_MAX = "20";
                } else
                {
                    objOrdineFinale.sDownload_ADSL_MIN = objCopertura.maxVelocitaADSL.ToString();
                    objOrdineFinale.sDownload_ADSL_MAX = drProdottoFromCopertura["MaxVelocitaProfilo"].ToString();
                }
                if (drProdottoFromCopertura["MaxVelocitaProfilo"].ToString() == "100" || drProdottoFromCopertura["MaxVelocitaProfilo"].ToString() == "30" || drProdottoFromCopertura["MaxVelocitaProfilo"].ToString() == "50")
                {
                    objOrdineFinale.sDownload_VDSL_MAX = drProdottoFromCopertura["MaxVelocitaProfilo"].ToString();
                    objOrdineFinale.sDownload_VDSL_MIN = objCopertura.maxVelocitaVDSL.ToString();
                }
                if (drProdottoFromCopertura["MaxVelocitaProfilo"].ToString() == "200")
                {
                    objOrdineFinale.sDownload_VDSL_MIN = objCopertura.maxVelocitaEVDSL.ToString();
                    objOrdineFinale.sDownload_VDSL_MAX = drProdottoFromCopertura["MaxVelocitaProfilo"].ToString();
                }

                if (drProdottoFromCopertura["MaxVelocitaProfilo"].ToString() == "1000")
                {
                    objOrdineFinale.sDownload_VDSL_MIN = objCopertura.maxVelocitaFtth.ToString();
                    objOrdineFinale.sDownload_VDSL_MAX = drProdottoFromCopertura["MaxVelocitaProfilo"].ToString();
                }
                // IPERFIBER dic 2026: profilo 2500 (quando sarà attivo) come la 1000
                if (drProdottoFromCopertura["MaxVelocitaProfilo"].ToString() == "2500")
                {
                    objOrdineFinale.sDownload_VDSL_MIN = objCopertura.maxVelocitaFtth.ToString();
                    objOrdineFinale.sDownload_VDSL_MAX = drProdottoFromCopertura["MaxVelocitaProfilo"].ToString();
                }
            }

            objOrdineFinale.iCopertura_Fastweb_ADSL = objCopertura.Copertura_Fastweb_ADSL;
            objOrdineFinale.iCopertura_Fastweb_FTTCAB = objCopertura.Copertura_Fastweb_FTTCAB;

            objOrdineFinale.sEmail_rf_tecnico_voip = SSO_Email.Text.Trim();
            objOrdineFinale.sTelefono_rf_tecnico_voip = SSO_Telefono.Text.Trim();
            objOrdineFinale.iRifOrdinePadre = 0;

            objOrdineFinale.sbyPassRecesso = Request["byPassRecesso"] != null ? Request["byPassRecesso"].ToString() : "0";
            objOrdineFinale.IDLineaDaMigrare = Request["selectMigrazioneLinea"] != null ? Convert.ToInt32(Request["selectMigrazioneLinea"]) : 0;
            objOrdineFinale.iRifSottoscrizioneWLR = 0;
            objOrdineFinale.sNumeroTC_migrazioneWLR = "";

            if (objOrdineFinale.IDLineaDaMigrare != 0)
            {
                objOrdineFinale.iTipoMigrazione = 2;
                objOrdineFinale.iPagamentoID = Request["MigrazionePagamentoID"] != null ? Convert.ToInt32(Request["MigrazionePagamentoID"]) : 10;
            } else
            {
                objOrdineFinale.iTipoMigrazione = 0;
            }


            if (objOrdineFinale.iPagamentoID == 10 && MetodoPag_IBAN.Text.Trim() != "")
            {
                objOrdineFinale.IBAN = MetodoPag_IBAN.Text.Trim();
                objOrdineFinale.CodiceFiscaleIBAN = CodiceFiscaleIBAN.Text.Trim();
            }

            if (!string.IsNullOrWhiteSpace(DescrizioneFattura.Text))
            {
                objOrdineFinale.DescrizioneFattura = "DESC:" + DescrizioneFattura.Text;
            }




            //------- PROVA N MESI ----//



            if (Request["modPag"] != null && Request["modPag"] == "1")
            {
                objOrdineFinale.ProvaNMesi = true;
                objOrdineFinale.MesiPromo = 8;
                objOrdineFinale.PrezzoNMesi = Convert.ToDecimal(Session["PrezzoNMesi"]);
                objOrdineFinale.iCanaleDistribuzioneID = 1000 + objOrdineFinale.iPagamentoID;
                objOrdineFinale.iPagamentoID = 9;
                objOrdineFinale.bitPagamVoxAnticipato = 0;

                drProdottoFromCopertura["CanoneMensileIVAEsclusa"] = Convert.ToDecimal(Session["PrezzoNMesi"]);
                drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAEsclusa"] = "0";
            }

            //----- PAGAMENTO 24 MESI ----//
            if (Request["modPag"] != null && Request["modPag"] == "2")
            {
                objOrdineFinale.MesiPromo = 24;
                objOrdineFinale.PrezzoNMesi = Convert.ToDecimal(Session["PrezzoBiennale"]);

                objOrdineFinale.iCanaleDistribuzioneID = 1000 + objOrdineFinale.iPagamentoID;
                objOrdineFinale.iPagamentoID = 2;
                objOrdineFinale.bitPagamVoxAnticipato = 0;
                drProdottoFromCopertura["CanoneMensileIVAEsclusa"] = Convert.ToDecimal(Session["PrezzoBiennale"]);
                drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAEsclusa"] = "0";
            }





            if (Session["CodRiv"].ToString().Contains("FACILE"))
            {
                objOrdineFinale.DepositoCauzionale = DepositoCauzionaleFacile.ToString("0,00");

                // if (Session["PromoCD"] != null && (bool)Session["PromoCD"])
                // {
                //     objOrdineFinale.DepositoCauzionale = "14,90";
                // }
            } else if (Session["CodRiv"].ToString().EndsWith("MOL"))
            {

                objOrdineFinale.DepositoCauzionale = DepositoCauzionaleMol.ToString("0,00");
            } else
            {
                //messo per tutti il 03/07/2024
                objOrdineFinale.DepositoCauzionale = DepositoCauzionale.ToString("0,00");
            }

            // dic 2026 (silvia): nessun deposito cauzionale per l'offerta Base (senza router), solo canale Beactive (Facile e MOL restano come prima)
            if (objOrdineFinale.TipoOfferta == "f_1" && CanaleBeactive)
            {
                objOrdineFinale.DepositoCauzionale = "0";
            }

            // FINE VALORIZZAZIONE OGGETTO ORDINE FINALE //

            int RetValOrdine = 0;

            inc_utility.FunctionConfermaOrdine(ref objOrdineFinale, ref RetValOrdine);


            if (RetValOrdine != 0)
            {
                inc_utility.SendSYSAdmin("iRetVal <> 0 EXEC spWEB_Ordini_CreaNuovo_Vox_Profilo ShopPlus", "iRetVal : " + RetValOrdine.ToString());
                PanelErrore.Visible = true;
                LabelErroreAlert.Text = "Siamo spiacenti si è verificato il seguente errore: " + inc_utility.FunctionErroreiRetVal(RetValOrdine) + "!";
                PanelDettaglioCopertura.Visible = true;
                ClientScript.RegisterStartupScript(GetType(), "Do-clickPanelSSO", "window.setTimeout(function(){ ShowDatiInserimento()},0);", true);

                return;
            }

            if (objOrdineFinale.iCanaleDistribuzioneID > 1000)
            { //--- campo utilizzato per il settaggio del vero pagamento scelto nel caso di biennale e prova n mesi
                objOrdineFinale.iPagamentoID = objOrdineFinale.iCanaleDistribuzioneID - 1000; // riporto pagid al valore scelto 
            }



            //inc_utility.ControlloIP("vox/ecomm_6b", new inc_utility.ObjCopertura());

            if (Session["IdStatisticheFiber"] != null)
            {
                inc_utility.FunctionUpdateNuovoOrdineStat_OrdineInserito(Convert.ToInt32(Session["IdStatisticheFiber"]), objOrdineFinale.guidCodiceOrdine);
            }



            // Google Ads: lega l'ordine al clic sull'annuncio (solo con consenso marketing), vedi ClicAds.cs
            ClicAds.Registra(Context, objOrdineFinale.iOrdineID, objOrdineFinale.TipoOfferta);

            PanelOrdineCompletato.Visible = true;
            if (objOrdineFinale.iPagamentoID == 9)
            {
                panelOrdineCompletoBonifico.Visible = true;
            }

            if (Session["CodRiv"].ToString().Contains("FACILE"))
            {
                inc_utility.FunctionInserisciDettaglioCosti(objOrdineFinale.iOrdineID, "SPESE_INCASSO", Convert.ToDecimal(SpeseIncassoFacile), 1);
            } else if (Session["CodRiv"].ToString().EndsWith("MOL"))
            {
                inc_utility.FunctionInserisciDettaglioCosti(objOrdineFinale.iOrdineID, "SPESE_INCASSO", Convert.ToDecimal(SpeseIncassoMol), 1);
            } else
            {
                inc_utility.FunctionInserisciDettaglioCosti(objOrdineFinale.iOrdineID, "SPESE_INCASSO", Convert.ToDecimal(SpeseIncasso), 1);
            }




            //if (Session["AttivazioneFuoriPromoIE"] != null && Convert.ToDecimal(Session["AttivazioneFuoriPromoIE"]) > 0)
            //{
            //    //FunctionInserisciDettaglioCosti((int)iOrdineID.Value, "RATEO_ATTIVAZIONE", Math.Round((Convert.ToDecimal(Session["AttivazioneFuoriPromoIE"])), 2), 1);
            //    FunctionInserisciDettaglioCosti((int)iOrdineID.Value, "RATEO_ATTIVAZIONE", (Convert.ToDecimal(Session["AttivazioneFuoriPromoIE"])), 1);

            //}
            //else 
            if (Convert.ToDecimal(drProdottoFromCopertura["AttivazioneIVAEsclusa"]) > 0 && Convert.ToInt32(drProdottoFromCopertura["NumeroRate"]) > 0)
            {
                decimal AggiuntivoAttivazione = Session["AttivazioneAggIE"] != null ? Convert.ToDecimal(Session["AttivazioneAggIE"]) : 0;
                inc_utility.FunctionInserisciDettaglioCosti(objOrdineFinale.iOrdineID, "RATEO_ATTIVAZIONE", Convert.ToDecimal(Session["AttivazioneIVAEsclusa"]), Convert.ToInt32(drProdottoFromCopertura["NumeroRate"]));

            }


            if (Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileIVAEsclusa"]) > 0)
            {
                decimal AggiuntivoCanone = Session["CanoneAggIE"] != null ? Convert.ToDecimal(Session["CanoneAggIE"]) : 0;

                if (Session["AumentoFuoriPromoIE"] != null && Convert.ToDecimal(Session["AumentoFuoriPromoIE"]) > 0)
                {
                    AggiuntivoCanone = AggiuntivoCanone + Convert.ToDecimal(Session["AumentoFuoriPromoIE"]);
                }

                if (objOrdineFinale.sCodiceMigrazione == "" && Session["PromoCD"] != null && (bool)Session["PromoCD"] && Session["PromoCD_CanonePrimoPeriodo"] != null && Session["PromoCD_CanonePrimoPeriodo"].ToString() != "")
                {

                    drProdottoFromCopertura["CanoneMensileIVAEsclusa"] = Session["PromoCD_CanonePrimoPeriodo"];
                }

                inc_utility.FunctionInserisciDettaglioCosti(objOrdineFinale.iOrdineID, "CANONE", Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileIVAEsclusa"]) + AggiuntivoCanone, 1);

            }

            if (drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAEsclusa"] != null && Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAEsclusa"]) > 0)
            {
                decimal AggiuntivoCanone = Session["CanoneAggIE"] != null ? Convert.ToDecimal(Session["CanoneAggIE"]) : 0;

                if (Session["AumentoFuoriPromoIE"] != null && Convert.ToDecimal(Session["AumentoFuoriPromoIE"]) > 0)
                {
                    AggiuntivoCanone = AggiuntivoCanone + Convert.ToDecimal(Session["AumentoFuoriPromoIE"]);
                }

                if (objOrdineFinale.sCodiceMigrazione == "" && Session["PromoCD"] != null && (bool)Session["PromoCD"] && Session["PromoCD_CanoneSecondoPeriodo"] != null && Session["PromoCD_CanoneSecondoPeriodo"].ToString() != "")
                {

                    drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAEsclusa"] = Session["PromoCD_CanoneSecondoPeriodo"];
                }

                inc_utility.FunctionInserisciDettaglioCosti(objOrdineFinale.iOrdineID, "CANONE_SECONDO_PERIODO", Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAEsclusa"]) + AggiuntivoCanone, Convert.ToInt32(drProdottoFromCopertura["MesiPeriodo"]));
            }


            if (objOrdineFinale.iNumeroCanali > 0 && ObjScontrino.ServiziAggiuntivi.Any(s => s.Tipo == "CLI" && s.Canone > 0))
            {
                Decimal CostoTotaliCanali = 0;

                foreach (inc_utility.ServizioAggiuntivoScontrino serv in ObjScontrino.ServiziAggiuntivi)
                {
                    if (serv.Tipo == "CLI" && serv.Canone > 0)
                    {
                        CostoTotaliCanali += serv.Canone;
                    }
                }

                inc_utility.FunctionInserisciDettaglioCosti(objOrdineFinale.iOrdineID, "CANONE_CANALI", Convert.ToDecimal(CostoTotaliCanali), 1);
            }

            if (objOrdineFinale.iRifIPStatici != 1 && ObjScontrino.ServiziAggiuntivi.Any(s => s.Tipo == "IP_STATICI" && s.Canone > 0))
            {
                Decimal CostoTotaliIP = 0;

                foreach (inc_utility.ServizioAggiuntivoScontrino serv in ObjScontrino.ServiziAggiuntivi)
                {
                    if (serv.Tipo == "IP_STATICI" && serv.Canone > 0)
                    {
                        CostoTotaliIP += serv.Canone;
                    }
                }

                inc_utility.FunctionInserisciDettaglioCosti(objOrdineFinale.iOrdineID, "CANONE_IP", Convert.ToDecimal(CostoTotaliIP), 1);
            }

            if (objOrdineFinale.iCPEPrimariaID != 0 && ObjScontrino.ServiziAggiuntivi.Any(s => s.Tipo == "CPE" && s.Canone > 0))
            {
                Decimal CanoneCPE = 0;

                foreach (inc_utility.ServizioAggiuntivoScontrino serv in ObjScontrino.ServiziAggiuntivi)
                {
                    if (serv.Tipo == "CPE" && serv.Canone > 0)
                    {
                        CanoneCPE += serv.Canone;
                    }
                }

                inc_utility.FunctionInserisciDettaglioCosti(objOrdineFinale.iOrdineID, "CANONE_CPE", Convert.ToDecimal(CanoneCPE), 1);
            }

            if (objOrdineFinale.DepositoCauzionale != "" && Convert.ToDecimal(objOrdineFinale.DepositoCauzionale) > 0)
            {
                Decimal DepositoCauzionale = Convert.ToDecimal(objOrdineFinale.DepositoCauzionale);



                inc_utility.FunctionInserisciDettaglioCosti(objOrdineFinale.iOrdineID, "DEPOSITO_CAUZIONALE", DepositoCauzionale, 1);
            }




            //if (Session["MantenimentoIPStaticoLTE"] != null && Session["MantenimentoIPStaticoLTE"].ToString() == "1")
            //{
            //    FunctionInserisciDettaglioCosti((int)iOrdineID.Value, "CANONE_MANTENIMENTOIP", Convert.ToDecimal(CanoneMantenimentoIPLTEIE), 1);
            //}

            //if (Session["Ecomm_BGP_Scelta"] != null && (bool)Session["Ecomm_BGP_Scelta"])
            //{
            //    FunctionInserisciDettaglioCosti((int)iOrdineID.Value, "CANONE_BGP", Convert.ToDecimal(Session["Ecomm_BGP_CanoneIE"]), 1);
            //}

            inc_utility.FunctionAggiornaDettaglioCosti(objOrdineFinale.iOrdineID, objOrdineFinale.iProdottoVoxID);

            // IperFiber Mobile: SIM in bundle all'ordine Vox appena creato
            if (objOrdineFinale.TipoOfferta == "f_5")
            {
                CreaSimInBundleIperMobile();
            }


            //inc_utility.ControlloIP("vox/ecomm_6b", new inc_utility.ObjCopertura());



            objOrdineFinale.PasswordContratto = inc_utility.GetPasswordOrdine(objOrdineFinale.guidCodiceOrdine);

            inc_utility.InviaMailConfermaOrdineContratto(objOrdineFinale.iOrdineID);

            //if(objOrdineFinale.IDLineaDaMigrare == 0)
            //{
            //    if (objOrdineFinale.iPagamentoID == 1) // CARTA
            //    {
            //        string URLCC = "";
            //        int iResCC = inc_utility.ControlloCartaDati(objOrdineFinale.iClienteID,ref URLCC);

            //        if (iResCC == 0 || iResCC == 110) // Carta non presente per il cliente indicato o presente ma scaduta
            //        {
            //            // URL Da cambiare
            //            LinkCC.NavigateUrl = URLCC;
            //            LabelReindirizzaCarta.Text = "Verrai reindirizzato nella pagina di inserimento dati della tua Carta di Credito.";
            //            ClientScript.RegisterStartupScript(GetType(), "Do-clickLinkCC", "window.setTimeout(function(){ document.getElementById('LinkCC').click()},1500);", true);

            //        }
            //    }
            //    else if (objOrdineFinale.iPagamentoID == 10)//RID
            //    {
            //        inc_utility.ControlloRidDati(objOrdineFinale.iClienteID,objOrdineFinale.IBAN, objOrdineFinale.CodiceFiscaleIBAN);
            //    }
            //    else if (objOrdineFinale.iPagamentoID == 20)//Carta credito anticipato
            //    {
            //        LinkCC.NavigateUrl = "http://cc.activenetwork.it/wooow/wooow_cc.asp?codord=" + objOrdineFinale.guidCodiceOrdine;
            //        ClientScript.RegisterStartupScript(GetType(), "Do-clickLinkCC", "window.setTimeout(function(){ document.getElementById('LinkCC').click()},0);", true);
            //    }
            //}

            Session["objOrdineFinale"] = objOrdineFinale;

            Session["UltimoOrdineFirma"] = firmaOrdine;
            Session["UltimoOrdineID"] = objOrdineFinale.iOrdineID;

            Response.Redirect("Shop_Plus_Ok.aspx");


            //if (Session["CodRiv"] != null && Session["CodRiv"].ToString() == "SOSTARIFFE" && CodiceProdotto.Contains("PLUS"))
            //{
            //    PanelFrameSOS.Visible = true;
            //}
            //else
            //{
            //    PanelFrameSOS.Visible = false;
            //}

        }

        protected void ButtonConfirmPromoCD_Click(object sender, EventArgs e)
        {
            if (!VerificaStatoPerHandler()) return;

            FunctionShowPanelDettagliCopertura(true);
        }


        [WebMethod]
        public static List<string> API_GetIndirizzo(string sComune, string sIndirizzo)
        {

            JavaScriptSerializer jserializer = new JavaScriptSerializer();
            String Comune = jserializer.Serialize(sIndirizzo).ToString();
            sComune = sComune.Replace("'", " ").ToString();

            String DatiJSON = "";
            String DatiPerDistinctIndirizzo = "";
            List<string> empResult = new List<string>();
            WebRequest request;
            if (HttpContext.Current.Request.IsLocal)
            {
                // per i test 
                request = WebRequest.Create("http://46.31.105.61:8983/solr/copertura/select?fl=comune,indirizzo&fq=comune:" + sComune + "&group.field=indirizzo&group=true&indent=on&q=indirizzo:*" + sIndirizzo + "*&rows=10&wt=json");
            } else
            {
                // per la prduzione su web
                request = WebRequest.Create("http://copertura.activenetwork.it/solr/copertura/select?fl=comune,indirizzo&fq=comune:" + sComune + "&group.field=indirizzo&group=true&indent=on&q=indirizzo:*" + sIndirizzo + "*&rows=10&wt=json");
            }


            //WebRequest request = WebRequest.Create("http://copertura.activenetwork.it/solr/copertura-new/select?df=indirizzo&fq=comune:" + empName2.ToString() + "&q=*" + empName + "*&rows=10000&wt=xml&fl=indirizzo&start=0");
            request.Method = "POST";
            request.ContentType = "application/json; charset=utf-8";
            string responseContent = null;
            using (WebResponse response = request.GetResponse())
            {
                using (Stream stream = response.GetResponseStream())
                {
                    using (StreamReader sr99 = new StreamReader(stream))
                    {
                        responseContent = sr99.ReadToEnd();


                        RispSolrIndirizzi obj = JsonConvert.DeserializeObject<RispSolrIndirizzi>(responseContent.ToString());

                        for (int i = 0; i < obj.grouped.indirizzo.groups.Length; i++)
                        {
                            empResult.Add(obj.grouped.indirizzo.groups[i].doclist.docs[0].indirizzo);
                        }

                        //XmlDocument xml = new XmlDocument();
                        //xml.LoadXml(DatiXML);
                        //XmlNodeList elemList = xml.GetElementsByTagName("str");

                        //for (int i = 0; i < elemList.Count; i++)
                        //{
                        //    if (!DatiPerDistinctIndirizzo.Contains("-" + elemList[i].InnerXml.ToString() + "-"))
                        //    {
                        //        DatiPerDistinctIndirizzo = DatiPerDistinctIndirizzo + "-" + elemList[i].InnerXml.ToString() + "-";
                        //        empResult.Add(elemList[i].InnerXml.ToString());
                        //    }
                        //}
                    }
                }
            }
            return empResult;
        }


        [WebMethod]
        public static string API_TrackActive(string TipoServizio)
        {

            inc_utility.ControlloIP(TipoServizio, new inc_utility.ObjCopertura());

            return "OK";
        }

        [WebMethod]
        public static string API_TrackActive_AggDati(string Tipo, string Valore)
        {

            if (HttpContext.Current.Session["IdStatisticheFiber"] != null)
            {
                string Campo = "";

                switch (Tipo)
                {

                    case "a":
                        Campo = "CoperturaComuneClick";
                        break;
                    case "b":
                        Campo = "CoperturaIndirizzoClick";
                        break;
                    case "c":
                        Campo = "CoperturaCivicoClick";
                        break;
                    case "d":
                        Campo = "CoperturaComuneInserito";
                        break;
                    case "e":
                        Campo = "CoperturaIndirizzoInserito";
                        break;
                    case "f":
                        Campo = "CoperturaCivicoInserito";
                        break;
                }

                if (Campo == "")
                {
                    return "KO";
                }

                inc_utility.FunctionUpdateNuovoOrdineStat_AggiornaDati(Convert.ToInt32(HttpContext.Current.Session["IdStatisticheFiber"]), Campo, Valore);
            }

            return "OK";
        }

        [WebMethod]
        public static string API_TrackActive_PreDatiAnagrafici()
        {

            if (HttpContext.Current.Session["IdStatisticheFiber"] != null)
            {
                inc_utility.FunctionUpdateNuovoOrdineStat_PreDatiAnagrafici(Convert.ToInt32(HttpContext.Current.Session["IdStatisticheFiber"]));
            }

            return "OK";
        }

        // Firma dei dati anagrafici principali: serve a capire se il cliente già registrato
        // in questa sessione ha gli stessi dati o se l'utente li ha corretti
        public static string FirmaDatiCliente(inc_utility.ObjSSO o)
        {
            string[] campi = { o.sNome, o.sCognome, o.sCodiceFiscale, o.sTelefono, o.sEMail, o.sRagioneSociale };
            return string.Join("|", campi.Select(x => (x ?? "").Trim().ToUpperInvariant()));
        }

        // Registra il cliente (creazione anticipata, voluta: serve per ricontattare chi abbandona).
        // Prima veniva creato un cliente nuovo a OGNI passaggio al pannello pagamento
        // (Procedi, click sul titolo "Pagamento", ramo migrazione): anagrafiche doppie e,
        // se la seconda iscrizione falliva, l'ordine restava legato al cliente con i dati vecchi.
        // Ora: stessi dati => nessuna nuova iscrizione; dati cambiati => nuova iscrizione come prima,
        // e se fallisce si avvisa SYSAdmin con entrambi gli ID.
        // Restituisce l'ID cliente da usare (0 se non disponibile).
        public static int RegistraClienteSeNecessario(inc_utility.ObjSSO objSSO, inc_utility.ObjOrdineFinale objOrdineFinale, string origine)
        {
            var session = HttpContext.Current.Session;
            string firma = FirmaDatiCliente(objSSO);
            string firmaRegistrata = session["SSO_FirmaDatiRegistrati"] as string;

            if (objOrdineFinale.iClienteID != 0 && firmaRegistrata == firma)
            {
                return objOrdineFinale.iClienteID;
            }

            int iClienteID = 0;
            int retval = 0;

            inc_utility.FunctionProceduraSSO_NuovaIscrizione(objSSO, ref retval, ref iClienteID);

            if (retval != 0)
            {
                inc_utility.SendSYSAdmin("retval != 0 EXEC spSSO_NuovaIscrizione (" + origine + ")",
                    "retval: " + retval +
                    "<br>Cliente già associato all'ordine (ID): " + objOrdineFinale.iClienteID +
                    "<br>Dati registrati: " + HttpUtility.HtmlEncode(firmaRegistrata ?? "") +
                    "<br>Dati nuovi: " + HttpUtility.HtmlEncode(firma));
                return objOrdineFinale.iClienteID;
            }

            objOrdineFinale.iClienteID = iClienteID;
            session["objOrdineFinale"] = objOrdineFinale;
            session["SSO_FirmaDatiRegistrati"] = firma;
            return iClienteID;
        }

        [WebMethod]
        public static string API_TrackActive_DatiAnagrafici(inc_utility.ObjSSO objSSO)
        {
            inc_utility.ObjOrdineFinale objOrdineFinale = (inc_utility.ObjOrdineFinale)HttpContext.Current.Session["objOrdineFinale"];

            // sessione scaduta o azzerata (es. pagina riaperta in un altro tab): prima NullReferenceException => 500
            if (objOrdineFinale == null || objSSO == null)
            {
                return "KO";
            }

            objSSO.sProdotto = objOrdineFinale.CodiceProdotto;
            objSSO.sIPAddress = inc_utility.GetIP();

            int iClienteID = RegistraClienteSeNecessario(objSSO, objOrdineFinale, "DatiAnagrafici");

            if (HttpContext.Current.Session["IdStatisticheFiber"] != null)
            {
                inc_utility.FunctionUpdateNuovoOrdineStat_DatiAnagrafici(Convert.ToInt32(HttpContext.Current.Session["IdStatisticheFiber"]), iClienteID);
            }

            return "OK";
        }

        [WebMethod]
        public static string API_TrackActive_Pag(string tipopag)
        {

            if (HttpContext.Current.Session["IdStatisticheFiber"] != null)
            {
                inc_utility.FunctionUpdateNuovoOrdineStat_Pagamento(Convert.ToInt32(HttpContext.Current.Session["IdStatisticheFiber"]), tipopag);
            }

            return "OK";
        }

        [WebMethod]
        public static string API_TrackActive_ErrPag(string errpag)
        {

            if (HttpContext.Current.Session["IdStatisticheFiber"] != null)
            {
                inc_utility.FunctionUpdateNuovoOrdineStat_ErrorePagamento(Convert.ToInt32(HttpContext.Current.Session["IdStatisticheFiber"]), errpag);
            }

            return "OK";
        }

        [WebMethod]
        public static string API_TrackActive_ErrDatiAna(string errana)
        {

            if (HttpContext.Current.Session["IdStatisticheFiber"] != null)
            {
                inc_utility.FunctionUpdateNuovoOrdineStat_ErroreDatiAnagrafici(Convert.ToInt32(HttpContext.Current.Session["IdStatisticheFiber"]), errana);
            }

            return "OK";
        }

        [WebMethod]
        public static string API_RicercaValiditaCF(string CodiceFiscale, string Comune, string Indirizzo, string Civico)
        {



            int iRetVal = 0;
            int iRetValProv = 0;


            int iValidita = inc_utility.FunctionControlloCliente_CF(CodiceFiscale, Comune, Indirizzo, Civico, ref iRetVal, ref iRetValProv);

            return iRetVal == 0 && iRetValProv == 0 ? iValidita == 1 ? "SI" : "NO" : "KO";


        }

        [WebMethod]
        public static string API_CheckNumeroRivenditore(string sTelefono, string sPartitaIVA)
        {


            int esito = inc_utility.CheckNumeroEsito(sTelefono, sPartitaIVA);

            // "KO" = errore tecnico: il browser chiede di riprovare invece di dire "già registrato"
            return esito == 1 ? "SI" : esito == 0 ? "NO" : "KO";


        }

        [WebMethod]
        public static string API_GetDatiMigrazione(string CodiceFiscale, string Comune, string Indirizzo, string Civico, string CodiceProdotto, string MaxVelocita)
        {


            string ResponseApi = "";


            int iRetVal = 0;
            int iRetValProv = 0;

            if (HttpContext.Current.Session["CodRiv"] != null &&
                (HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE") ||
                HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL")))
            {
                return "[]";
            }

            DataTable dt = inc_utility.FunctionGetDatiMigrazione(CodiceFiscale, Comune, Indirizzo, Civico, CodiceProdotto, ref iRetVal, ref iRetValProv);

            DataTable dtNew = dt.Clone();

            foreach (DataRow dr in dt.Rows)
            {
                if ((dr["Velocita"].ToString() == "2" || dr["Velocita"].ToString() == "7" || dr["Velocita"].ToString() == "20") && MaxVelocita != "20")
                {
                    dtNew.ImportRow(dr);
                } else if ((dr["Velocita"].ToString() == "30" || dr["Velocita"].ToString() == "50" || dr["Velocita"].ToString() == "100" || dr["Velocita"].ToString() == "200") && MaxVelocita == "1000")
                {
                    dtNew.ImportRow(dr);
                }
            }

            ResponseApi = JsonConvert.SerializeObject(dtNew, new IsoDateTimeConverter() { DateTimeFormat = "dd/MM/yyyy HH:mm:ss" });

            if (iRetVal != 0 || iRetValProv != 0)
            {
                ResponseApi = "999";
            }
            return ResponseApi;
        }

        [WebMethod]
        public static string API_AggiungiCodicePromo(string codice)
        {
            System.Threading.Thread.Sleep(2000);

            if (codice.ToUpper() == "GIULIAFARNESE")
            {
                HttpContext.Current.Session["CodOff"] = "GIULIAFARNESE";
                return "OK";
            }

            return "KO";
        }

        public string GetBrowser()
        {
            string userAgent = Request.UserAgent;
            string browserName = userAgent.Contains("Edg")
                ? "Microsoft Edge"
                : userAgent.Contains("Firefox")
                    ? "Firefox"
                    : userAgent.Contains("Chrome")
                                    ? "Chrome"
                                    : userAgent.Contains("Safari")
                                                    ? "Safari"
                                                    : userAgent.Contains("MSIE") || userAgent.Contains("Trident") ? "Internet Explorer" : "Unknown";
            return browserName;
        }

        public string GetOS()
        {
            string userAgent = Request.UserAgent;
            string osName = userAgent.Contains("Windows")
                ? "Windows"
                : userAgent.Contains("iPhone") || userAgent.Contains("iPad") || userAgent.Contains("iPod")
                    ? "iOS"
                    : userAgent.Contains("Macintosh") || userAgent.Contains("Mac OS")
                                    ? "Mac OS"
                                    : userAgent.Contains("Android") ? "Android" : userAgent.Contains("Linux") ? "Linux" : "Unknown";
            return osName;
        }

        public DateTime GetDataPromo()
        {
            var dtPromo = DateTime.Now;


            if (dtPromo.Day < 4)
            {
                dtPromo = new DateTime(dtPromo.Year, dtPromo.Month, 10);
            } else if (dtPromo.Day >= 4 && dtPromo.Day < 9)
            {
                dtPromo = new DateTime(dtPromo.Year, dtPromo.Month, 15);
            } else if (dtPromo.Day >= 9 && dtPromo.Day < 14)
            {
                dtPromo = new DateTime(dtPromo.Year, dtPromo.Month, 20);
            } else if (dtPromo.Day >= 14 && dtPromo.Day < 19)
            {
                dtPromo = new DateTime(dtPromo.Year, dtPromo.Month, 25);
            } else if (dtPromo.Day >= 19 && dtPromo.Day < 24)
            {
                dtPromo = new DateTime(dtPromo.Year, dtPromo.Month, DateTime.DaysInMonth(dtPromo.Year, dtPromo.Month));
            } else if (dtPromo.Day >= 24 && dtPromo.Day <= DateTime.DaysInMonth(dtPromo.Year, dtPromo.Month))
            {
                var y = dtPromo.Year;
                var m = dtPromo.Month + 1;
                if (m > 12)
                {
                    m = 1;
                    y++;
                }
                dtPromo = new DateTime(y, m, 5);
            }
            for (int i = 0; i < 6; i++)
            {
                if (dtPromo.DayOfWeek != DayOfWeek.Sunday)
                {
                    //dtPromo = new DateTime (dtPromo.Year,dtPromo.Month, dtPromo.Day +1) ;
                    dtPromo = dtPromo.AddDays(1);
                }
            }
            return dtPromo;
        }


        public class RispSolrIndirizzi
        {
            public Responseheader responseHeader { get; set; }
            public Grouped grouped { get; set; }
        }

        public class Responseheader
        {
            public int status { get; set; }
            public int QTime { get; set; }
        }

        public class Grouped
        {
            public Indirizzo indirizzo { get; set; }
        }

        public class Indirizzo
        {
            public int matches { get; set; }
            public Group[] groups { get; set; }
        }

        public class Group
        {
            public string groupValue { get; set; }
            public Doclist doclist { get; set; }
        }

        public class Doclist
        {
            public int numFound { get; set; }
            public int start { get; set; }
            public Doc[] docs { get; set; }
        }

        public class Doc
        {
            public string comune { get; set; }
            public string indirizzo { get; set; }
        }

        protected void BtnAggCoupon_Click(object sender, EventArgs e)
        {
            if (!VerificaStatoPerHandler()) return;
            FunctionShowPanelDettagliCopertura();

            if (CodicePromo.Text.Trim().ToUpper() == "GIULIAFARNESE")
            {
                HttpContext.Current.Session["CodOff"] = "GIULIAFARNESE";



                Session["PromoCD"] = false;
                Session["PromoCD_CanonePrimoPeriodo"] = null;
                Session["PromoCD_CanoneSecondoPeriodo"] = null;

                ObjScontrino.Canone = Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileIVAInclusa"]);
                ObjScontrino.CanoneSecondoPeriodo = Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileSecondoPeriodoIVAInclusa"]);

                Session["Ecomm_ObjScontrino"] = ObjScontrino;

                divPromoButtonCodice.Visible = false;
                LabelErrCodicePromo.Visible = false;

                PanelCodicePromoOk.Visible = true;
                LabelCodicePromoOk.Text = "<b>Codice promo <em>" + CodicePromo.Text.Trim().ToUpper() + "</em> valido : l'addebito del tuo canone mensile partirà da Settembre 2024!</b>";
            } else
            {
                PanelCodicePromoOk.Visible = false;
                LabelErrCodicePromo.Visible = true;
                LabelErrCodicePromo.Text = "Il codice promo inserito non risulta valido. ";
            }

            if (Request.Browser.IsMobileDevice)
            {
                ClientScript.RegisterStartupScript(GetType(), "Do-clickApriScontrino", "$(document).ready(function () { document.getElementById('btnScontrinoUp').click(); })", true); ;

            }

        }
    }
}