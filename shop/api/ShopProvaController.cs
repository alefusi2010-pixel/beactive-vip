using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Http;

namespace API_ActiveNetwork.Controllers
{
    /// <summary>
    /// SHOP DI PROVA (www.beactive.it/shop, VPS 51.38.185.23): esegue per conto dello shop le chiamate al database
    /// che lo shop attuale fa direttamente (inc_utility.cs), così la VPS non deve raggiungere ACTDB009.
    ///   POST api.beactive.it/api/ShopProva/Esegui   intestazione X-ShopProva-Chiave: (chiave)
    ///   { "Comando": "EXEC WooowEcomm.dbo.spWEB_Vox_DatiProfilo @sCodice", "Modo": "Reader",
    ///     "Parametri": [ { "Nome": "@sCodice", "Tipo": "VarChar", "Dimensione": 0, "Direzione": "Input", "Valore": "MEGADSL-PLUS13" } ] }
    ///   -> { "Esito": "OK", "Tabelle": [ { "Colonne": [ { "Nome", "Tipo" } ], "Righe": [ [ ... ] ] } ], "Uscita": { "@iRetVal": 0 }, "Righe": n, "Scalare": v }
    /// Sicurezza: chiave (Web.config ShopProva_Chiave, almeno 32 caratteri), IP chiamante in ShopProva_IP,
    /// e SOLO i comandi dell'elenco qui sotto (testo identico a quello dello shop). Mai SQL libero.
    /// Volutamente esclusi: email di conferma (spWeb_Ordini_InviaEmailConferma) e flusso RID al cliente (spRID_*).
    /// Web.config, in appSettings:
    ///   <add key="ShopProva_Chiave" value="(stringa casuale lunga, la stessa di shop.json sulla VPS)" />
    ///   <add key="ShopProva_IP" value="51.38.185.23" />
    /// </summary>
    public class ShopProvaController : ApiController
    {
        private static readonly HashSet<string> ComandiAmmessi = new HashSet<string>(new[]
        {
            "EXEC WooowEcomm.dbo.spWEB_ControlloIpAddress @sTipoServizio, @sIPAddress, @sProdotto, @sIndirizzo, @sResult, @sEDR_SLU, @sEDR_bts_vula_nga, @sEDR_bts_asimm_atm, @sEDR_bts_asimm_eth, @iCopertura_Fastweb_ADSL, @iCopertura_Fastweb_FTTCAB,@iCopertura_Fastweb_VULA,@iCopertura_Fastweb_GPON,@iCopertura_OpenFiber,@iCopertura_FTTH_Telecom, @iBloccato OUT",
            "SELECT* FROM WooowEcomm.dbo.qryErroriECommerce WHERE Codice = @CodiceErrore",
            "EXEC WooowEcomm.dbo.spWEB_ProdottiFromCopertura @sTipoProdotto,@sTipoListino,@sTipoClientela,@sCodiceProdotto,@sSottoCodice,@iByPassCopertura,@ibitCopertura_Fastweb_ADSL,@ibitCopertura_Fastweb_FTTCAB,@ibitCopertura_Fastweb_FTTH,@ibitMiniDSLAM,@sVULA,@sGPON,@sOpenFiber,@sComune,@mdownstream_bts_6db_asimm_eth,@mdownstream_bts_12db_asimm_eth,@mdownstream_bts_vula_nga,@mdownstream_evsdl_bts_vula_nga,@ifascia_circuiti_term_eth_fibra_ottica,@scopertura_bts_vula_nga,@scopertura_bts_nga_vula_ftth, @scopertura_bts_asimm_eth,@scopertura_evsdl_bts_vula_nga,@scopertura_circuiti_term_eth_fibra_ottica,@iLineaNaked,@scopertura_bts_simm_eth,@sGPONseamless,@sCLLICentraleOLT ,@sCopertura_FibreConnect",
            "SelecT * from Wooowecomm.dbo.tblOpenFiber_CD_InPromo WHERE Comune = @sComune",
            "EXEC spWEB_Vox_DatiProfilo @sCodice",
            "EXEC WooowEcomm.dbo.spWEB_GetDatiCliente @iRifCliente",
            "EXEC WooowEcomm.dbo.spWEB_Prodotto_CPE_NEW @iRifListinoCPE,@sCodProd,@sCodProdMobileBundle,@iRifProdottoADSL,@iNUmeroCanaliVOIP,@iNumeroISDN,@iRifIP,@iServiziABordo,@sTipoClientela",
            "EXEC WooowEcomm.dbo.spWEB_Prodotto_MetodiPagamento @sCopdProdVox",
            "SELECT ID, CASE WHEN ID = 10 THEN 'SDD/RID' ELSE Pagamento END AS Pagamento, CASE WHEN ID = 2 THEN 1 ELSE 0 END AS Anticipato, '' AS Descrizione, 0 AS AumentoFuoriPromoII, 0 AS AttivazioneFuoriPromoII, CASE WHEN ID = 10 THEN 1 ELSE 0 END AS selected FROM tblPagamenti P WHERE ID IN (1,10,2,18)",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_Vox_PreparaListaCLI @sPrefisso,@sTipoFonia,@iNumeroCanali,@iFax,@iGNR,@sCodiceMigrazione,@sNumeroDaPortare,@sNumeroAggiuntivo1,@sNumeroAggiuntivo2,@sNumeroAggiuntivo3,@sNumeroAggiuntivo4,@sNumeroAggiuntivo5,@sNumeroAggiuntivo6,@sNumeroAggiuntivo7,@iFaxNumeroAggiuntivo1,@iFaxNumeroAggiuntivo2,@iFaxNumeroAggiuntivo3,@iFaxNumeroAggiuntivo4,@iFaxNumeroAggiuntivo5,@iFaxNumeroAggiuntivo6,@iFaxNumeroAggiuntivo7,@iWorkID,@iNewWorkID OUT,@iRetVal OUT",
            "SELECT DISTINCT prefisso,Comune FROM CommonData.dbo.tblComuni_prefissi order by Comune",
            "SELECT DISTINCT Prefisso FROM CommonData.dbo.tblComuni_prefissi WHERE Cap = @CapIndirizzo AND ISNULL( Prefisso, '' ) <> ''",
            "EXEC WooowEComm.dbo.spSSO_NuovaIscrizione @sNome,@sCognome,@sIndirizzo,@sCAP,@sCitta,@sProvincia,@sCodiceFiscale,@sRagioneSociale,@sSedeLegaleIndirizzo,@sSedeLegaleCAP,@sSedeLegaleCitta,@sSedeLegaleProvincia,@sTelefono,@sEMail,@sProdotto,@sIPAddress,@sAccettazionePrivacy,@TipoDocumento, @NumeroDocumento, @DataRilascioDocumento, @DataScadenzaDocumento, @EnteRilascioDocumento, @DataDiNascita, @ComuneDiNascita, @ProvinciaDiNascita,@iRetVal OUT,@iID OUT,@UID OUT, @sPassWord OUT",
            "EXEC WooowEcomm.dbo.spWEB_Clienti_Aggiorna_Campo @iRifCliente,@sCampo,@sValore,@iRetVal OUT",
            "SELECT PF.PiccoMbps FROM WooowEComm.dbo.tblProdotti Prod INNER JOIN WooowEComm.dbo.tblProdotti_ADSL_MappingCodProdProfiloCarrier Map ON Map.CodProd = Prod.Codice INNER JOIN WooowEComm.dbo.tblADSL_ProfiliCarrier PF ON PF.IDProfiloADSL = Map.RifProfiloADSL AND Map.Carrier = PF.Carrier WHERE Prod.ID = @ProdID",
            "SELECT TOP 1 Provincia, REPLACE(CAP, 'x', '0') AS CAP from Commondata.dbo.tblComuni_Prefissi where Comune = @sComune",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_CreaNuovo_Vox_Profilo @iClienteID,@iPagamentoID,@sCodRiv,@iProdottoVoxID,@sCodiceOffertaTrafficoStartup,@iWorkID_EMail,@sPrefisso,@sNumero,@iRifTipoLinea,@iRifTipoPresa,@sSedeIndirizzo,@sSedeCitta,@sSedeCAP,@sSedeProv,@sIntestatario,@sPartitaIVA,@sCodiceFiscale,@sContatto,@sContattoRecapito,@bitFast,@iVDSL30,@iVDSL50,@iVDSL100,@mImportoSetupII,@mCanoneAggiuntivoII,@iRifIPStatici,@sCodiceMigrazione,@iListaDirectoryNumbersID,@iNumCLIAggiuntivi,@iVox_CLI_WorkID,@iCPEPrimariaID,@sPrefissoCLI,@sSpedNome,@sSpedIndirizzo,@sSpedCitta,@sSpedCAP,@sSpedProv,@bitPagamVoxAnticipato,@iTipoPagamVoxDilazionato,@bitPagamTrafficoPrepagato,@iTipoPagamTrafficoPosticipato,@iMetodoPagamentoCPE,@iCanaleDistribuzioneID,@iRifAzienda,@iNumeroCanali,@sTipoFonia,@sCarrier,@sDownload_ADSL_MIN,@sDownload_ADSL_MAX,@sDownload_VDSL_MIN,@sDownload_VDSL_MAX,@iCopertura_Fastweb_ADSL,@iCopertura_Fastweb_FTTCAB,@sEmail_rf_tecnico_voip,@sTelefono_rf_tecnico_voip,@iRifOrdinePadre,@iRifProdottoADSLID,@sbyPassRecesso,@IDLineaDaMigrare,@iRifSottoscrizioneWLR,@sNumeroTC_migrazioneWLR,@iTipoMigrazione,@iTotIVAEsclusa OUT,@iTotIVAInclusa OUT,@guidCodiceOrdine OUT,@iOrdineID OUT,@iRetVal OUT",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_Mobile_PreparaListaNumeri @sIntestatario,@sIntestatario_CF,@sIntestatario_PIVA,@sContatto,@sContattoRecapito,@sNumeroDocumento,@sTipoDocumento,@sMarcaTelefono,@sModelloTelefono,@sNote,@iTipoSim,@sMigrazione_Portato,@sMigrazione_Carrier,@sMigrazione_iccid,@UbicazioneComune,@UbicazioneIndirizzo,@UbicazioneProvincia,@UbicazioneCAP,@iWorkID,@iNewWorkID OUT,@iRetVal OUT",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_CreaNuovo_Mobile @iClienteID,@iPagamentoID,@sCodRiv,@iProdottoMobileID,@iWorkID_SIM,@iWorkID_Magazzino,@sSpedIndirizzo,@sSpedCitta,@sSpedCAP,@sSpedProv,@iTipoPagamTrafficoPosticipato,@bitPagamentoAnticipato,@iRifAzienda,@iOrdineVoxID,@iConvergenza,@iTotIVAEsclusa OUT,@iTotIVAInclusa OUT,@guidCodiceOrdine OUT,@iOrdineID OUT,@iRetVal OUT",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_OrdineInBundle @iOrdinePrincipale,@iOrdineInBundle",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_AggiornaImporti @iRifOrdine,@iRifProdottoVox,@iRetVal OUT",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_DettaglioCosti_Inserisci @iRifOrdine,@sTipoElemento,@mImporto,@iQta,@iRetVal OUT",
            "SELECT PasswordContratto from WooowEComm.dbo.qryOrdini_Vox_Dettagli where CodiceOrdine = @iCodOrd",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_Controllo_Cliente @sCF,@sComune,@sIndirizzo,@sCivico,@iValiditaCliente OUTPUT, @iRetVal OUTPUT",
            "EXEC WooowEcomm.dbo.spWEB_DatiCliente_CheckContatto @sTelefono,@sCodRiv,@sPartitaIVA, @BitControllo OUT",
            "EXEC spWEB_Ordini_GetDatiMigrazione @CodiceFiscale,@sComune,@sIndirizzo,@sCivico,@CodiceProdotto",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_Vox_DatiPerContratto @OrdineID",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_DatiFlussoRID @iClienteID",
            "SELECT ID FROM tblOrdini WHERE CodiceOrdine = @CodOrd",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_Controllo_Carta @iRifCliente,@UID OUT,@iRetVal OUT",
            "EXEC WooowEcomm.dbo.spWEB_Ordini_Controllo_RID_Dati @iRifCliente,@iRifAzienda,@sIBAN OUT,@iRetVal OUT",
            "SELECT Descrizione FROM qryErroriECommerce WHERE Codice = @CodiceErrore",
            "SELECT Descrizione FROM WooowProvisioning.dbo.tblErroriProvisioning WHERE Codice = @CodiceErrore"
        }.Select(Normalizza), StringComparer.Ordinal);

        private static string Normalizza(string s)
        {
            return string.Join(" ", (s ?? "").Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

        public class Parametro
        {
            public string Nome { get; set; }
            public string Tipo { get; set; }
            public int Dimensione { get; set; }
            public string Direzione { get; set; }
            public object Valore { get; set; }
        }

        public class Richiesta
        {
            public string Comando { get; set; }
            public string Modo { get; set; }
            public List<Parametro> Parametri { get; set; }
        }

        [HttpPost]
        public IHttpActionResult Esegui([FromBody] Richiesta r)
        {
            // 1. chiave
            string chiave = ConfigurationManager.AppSettings["ShopProva_Chiave"] ?? "";
            IEnumerable<string> h;
            string inviata = Request.Headers.TryGetValues("X-ShopProva-Chiave", out h) ? h.FirstOrDefault() ?? "" : "";
            if (chiave.Length < 32 || !Uguali(chiave, inviata))
                return Content(System.Net.HttpStatusCode.Forbidden, new { Esito = "KO", Errore = "chiave non valida" });

            // 2. IP del chiamante (REMOTE_ADDR, non un parametro della richiesta). ShopProva_IP vuoto = nessun controllo IP.
            //    Se davanti all'API c'è un proxy, qui arriva l'IP del proxy: l'errore "IP non autorizzato" lo mostra.
            string ip = HttpContext.Current.Request.UserHostAddress ?? "";
            var ammessi = (ConfigurationManager.AppSettings["ShopProva_IP"] ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (ammessi.Length > 0 && !ammessi.Contains(ip))
                return Content(System.Net.HttpStatusCode.Forbidden, new { Esito = "KO", Errore = "IP non autorizzato: " + ip });

            // 3. solo i comandi dello shop
            if (r == null || !ComandiAmmessi.Contains(Normalizza(r.Comando)))
                return Content(System.Net.HttpStatusCode.BadRequest, new { Esito = "KO", Errore = "comando non ammesso" });

            try
            {
                var cs = ConfigurationManager.ConnectionStrings["WooowConnectionString"].ConnectionString;
                using (var con = new SqlConnection(cs))
                using (var cmd = new SqlCommand(r.Comando, con))
                {
                    con.Open();
                    con.ChangeDatabase("WooowEcomm"); // come la stringa di connessione dello shop (comandi senza nome del database)
                    cmd.CommandTimeout = 60;
                    var uscite = new List<SqlParameter>();
                    foreach (var p in r.Parametri ?? new List<Parametro>())
                    {
                        var tipo = TipoSql(p.Tipo);
                        var sp = p.Dimensione > 0 ? new SqlParameter(p.Nome, tipo, p.Dimensione) : new SqlParameter(p.Nome, tipo);
                        sp.Direction = p.Direzione == "Output" ? ParameterDirection.Output : p.Direzione == "InputOutput" ? ParameterDirection.InputOutput : ParameterDirection.Input;
                        if (sp.Direction != ParameterDirection.Output) sp.Value = Valore(p.Valore, tipo);
                        if (sp.Direction != ParameterDirection.Input) uscite.Add(sp);
                        cmd.Parameters.Add(sp);
                    }

                    var tabelle = new List<object>();
                    int righe = -1;
                    object scalare = null;
                    if (r.Modo == "Reader")
                    {
                        var ds = new DataSet();
                        using (var da = new SqlDataAdapter(cmd)) da.Fill(ds);
                        foreach (DataTable dt in ds.Tables)
                        {
                            tabelle.Add(new
                            {
                                Colonne = dt.Columns.Cast<DataColumn>().Select(c => new { Nome = c.ColumnName, Tipo = c.DataType.FullName }).ToList(),
                                Righe = dt.Rows.Cast<DataRow>().Select(row => row.ItemArray.Select(ValoreJson).ToArray()).ToList()
                            });
                        }
                    }
                    else if (r.Modo == "Scalar") scalare = ValoreJson(cmd.ExecuteScalar());
                    else righe = cmd.ExecuteNonQuery();

                    var uscita = new Dictionary<string, object>();
                    foreach (var sp in uscite) uscita[sp.ParameterName] = ValoreJson(sp.Value);
                    return Json(new { Esito = "OK", Tabelle = tabelle, Uscita = uscita, Righe = righe, Scalare = scalare });
                }
            }
            catch (SqlException ex)
            {
                return Json(new { Esito = "KO", Errore = ex.Message, Numero = ex.Number });
            }
            catch (Exception ex)
            {
                return Json(new { Esito = "KO", Errore = ex.Message });
            }
        }

        private static bool Uguali(string a, string b)
        {
            if (a.Length != b.Length) return false;
            int d = 0;
            for (int i = 0; i < a.Length; i++) d |= a[i] ^ b[i];
            return d == 0;
        }

        private static SqlDbType TipoSql(string t)
        {
            switch (t)
            {
                case "Int": return SqlDbType.Int;
                case "BigInt": return SqlDbType.BigInt;
                case "VarChar": return SqlDbType.VarChar;
                case "NVarChar": return SqlDbType.NVarChar;
                case "Money": return SqlDbType.Money;
                case "Decimal": return SqlDbType.Decimal;
                case "DateTime": return SqlDbType.DateTime;
                case "UniqueIdentifier": return SqlDbType.UniqueIdentifier;
                case "Bit": return SqlDbType.Bit;
                default: throw new ArgumentException("tipo non ammesso: " + t);
            }
        }

        private static object Valore(object v, SqlDbType tipo)
        {
            if (v == null) return DBNull.Value;
            string s = Convert.ToString(v, CultureInfo.InvariantCulture);
            switch (tipo)
            {
                case SqlDbType.Int: return Convert.ToInt32(v, CultureInfo.InvariantCulture);
                case SqlDbType.BigInt: return Convert.ToInt64(v, CultureInfo.InvariantCulture);
                case SqlDbType.Money:
                case SqlDbType.Decimal: return Convert.ToDecimal(v, CultureInfo.InvariantCulture);
                case SqlDbType.DateTime: return v is DateTime ? v : DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                case SqlDbType.UniqueIdentifier: return Guid.Parse(s);
                case SqlDbType.Bit: return Convert.ToBoolean(v, CultureInfo.InvariantCulture);
                default: return s;
            }
        }

        // valori per il JSON: DBNull -> null, date in formato ISO
        private static object ValoreJson(object v)
        {
            if (v == null || v is DBNull) return null;
            if (v is DateTime) return ((DateTime)v).ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture);
            if (v is byte[]) return Convert.ToBase64String((byte[])v);
            return v;
        }
    }
}
