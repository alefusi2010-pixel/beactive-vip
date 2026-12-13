-- SHOP DI PROVA tramite API: controlla che l'utente SQL dell'API (api.beactive.it, stringa "WooowConnectionString"
-- del Web.config, oggi WooowProvisioningAPI) possa eseguire i comandi dello shop. SOLO LETTURA: non cambia nulla.
-- Da eseguire su ACTDB009 con un utente amministratore. Le righe con Permesso = 0 mancano:
-- in fondo ci sono i GRANT già scritti, da lanciare solo per quelle righe e solo se si vuole.

DECLARE @LoginApi sysname = N'WooowProvisioningAPI';   -- cambiare se l'API usa un altro utente

DECLARE @Oggetti TABLE (Nome nvarchar(300), Permesso nvarchar(20));
INSERT INTO @Oggetti VALUES
 (N'WooowEcomm.dbo.spWEB_ControlloIpAddress', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_ProdottiFromCopertura', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Vox_DatiProfilo', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Prodotto_CPE_NEW', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Prodotto_MetodiPagamento', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_GetDatiCliente', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_DatiCliente_CheckContatto', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Clienti_Aggiorna_Campo', N'EXECUTE'),
 (N'WooowEcomm.dbo.spSSO_NuovaIscrizione', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_Controllo_Cliente', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_GetDatiMigrazione', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_Vox_PreparaListaCLI', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_CreaNuovo_Vox_Profilo', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_DettaglioCosti_Inserisci', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_AggiornaImporti', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_Mobile_PreparaListaNumeri', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_CreaNuovo_Mobile', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_OrdineInBundle', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_Vox_DatiPerContratto', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_Controllo_RID_Dati', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_DatiFlussoRID', N'EXECUTE'),
 (N'WooowEcomm.dbo.spWEB_Ordini_Controllo_Carta', N'EXECUTE'),
 (N'WooowEcomm.dbo.qryErroriECommerce', N'SELECT'),
 (N'WooowEcomm.dbo.qryOrdini_Vox_Dettagli', N'SELECT'),
 (N'WooowEcomm.dbo.tblOpenFiber_CD_InPromo', N'SELECT'),
 (N'WooowEcomm.dbo.tblPagamenti', N'SELECT'),
 (N'WooowEcomm.dbo.tblProdotti', N'SELECT'),
 (N'WooowEcomm.dbo.tblProdotti_ADSL_MappingCodProdProfiloCarrier', N'SELECT'),
 (N'WooowEcomm.dbo.tblADSL_ProfiliCarrier', N'SELECT'),
 (N'WooowEcomm.dbo.tblOrdini', N'SELECT'),
 (N'CommonData.dbo.tblComuni_prefissi', N'SELECT'),
 (N'WooowProvisioning.dbo.tblErroriProvisioning', N'SELECT');

EXECUTE AS LOGIN = @LoginApi;
SELECT Nome, Permesso, HAS_PERMS_BY_NAME(Nome, N'OBJECT', Permesso) AS Permesso_OK   -- 1 = ok, 0 = manca, NULL = oggetto o database non accessibile
FROM @Oggetti
ORDER BY ISNULL(HAS_PERMS_BY_NAME(Nome, N'OBJECT', Permesso), -1), Nome;
REVERT;

-- Esempi di GRANT (da eseguire solo per le righe a 0, nel database giusto):
--   USE WooowEcomm;  GRANT EXECUTE ON dbo.spWEB_Ordini_CreaNuovo_Vox_Profilo TO WooowProvisioningAPI;
--   USE WooowEcomm;  GRANT SELECT  ON dbo.tblPagamenti TO WooowProvisioningAPI;
--   USE CommonData;  GRANT SELECT  ON dbo.tblComuni_prefissi TO WooowProvisioningAPI;
-- Volutamente NON servono (lo shop di prova non li chiama e l'API li rifiuta):
--   spWeb_Ordini_InviaEmailConferma, spRID_CreaFlussoEdInviaACliente, spRID_AggiornaDatiFlusso_WEB, statistiche.
