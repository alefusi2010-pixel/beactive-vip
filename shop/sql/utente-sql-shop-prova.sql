-- Utente SQL dedicato allo SHOP DI PROVA (www.beactive.it/shop, VPS 51.38.185.23).
-- Da eseguire su ACTDB009 con un utente amministratore. Cambiare la password prima di eseguire.
-- Non riusa WooowProvisioningAPI. Elenco preso dal codice dello shop (inc_utility.cs, Shop_Plus.aspx.cs, Error.aspx.cs).
-- Per prudenza NON ha i permessi per inviare l'email di conferma né il flusso RID al cliente:
-- anche se qualcuno accendesse quelle opzioni in shop.json, il database le rifiuterebbe.

USE master;
GO
IF SUSER_ID(N'ShopProva') IS NULL
    CREATE LOGIN ShopProva
        WITH PASSWORD = N'CAMBIARE-con-password-lunga',
             DEFAULT_DATABASE = WooowEcomm,
             CHECK_POLICY = ON;
GO

USE WooowEcomm;
GO
IF USER_ID(N'ShopProva') IS NULL CREATE USER ShopProva FOR LOGIN ShopProva;
GO

-- Procedure usate dallo shop (stessa catena dello shop attuale)
GRANT EXECUTE ON dbo.spWEB_ControlloIpAddress                 TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_ProdottiFromCopertura              TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Vox_DatiProfilo                    TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Prodotto_CPE_NEW                   TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Prodotto_MetodiPagamento           TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_GetDatiCliente                     TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_DatiCliente_CheckContatto          TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Clienti_Aggiorna_Campo             TO ShopProva;
GRANT EXECUTE ON dbo.spSSO_NuovaIscrizione                    TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_Controllo_Cliente           TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_GetDatiMigrazione           TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_Vox_PreparaListaCLI         TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_CreaNuovo_Vox_Profilo       TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_DettaglioCosti_Inserisci    TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_AggiornaImporti             TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_Mobile_PreparaListaNumeri   TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_CreaNuovo_Mobile            TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_OrdineInBundle              TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_Vox_DatiPerContratto        TO ShopProva;  -- pagina di conferma (Shop_Plus_Ok)
GRANT EXECUTE ON dbo.spWEB_Ordini_Controllo_RID_Dati          TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_DatiFlussoRID               TO ShopProva;
GRANT EXECUTE ON dbo.spWEB_Ordini_Controllo_Carta             TO ShopProva;
-- volutamente NON concessi (email e flusso SDD al cliente):
--   GRANT EXECUTE ON dbo.spWeb_Ordini_InviaEmailConferma TO ShopProva;
--   GRANT EXECUTE ON dbo.spRID_CreaFlussoEdInviaACliente TO ShopProva;
--   GRANT EXECUTE ON dbo.spRID_AggiornaDatiFlusso_WEB    TO ShopProva;
GO

-- Tabelle e viste lette direttamente (solo lettura)
GRANT SELECT ON dbo.qryErroriECommerce                          TO ShopProva;
GRANT SELECT ON dbo.qryOrdini_Vox_Dettagli                      TO ShopProva;
GRANT SELECT ON dbo.tblOpenFiber_CD_InPromo                     TO ShopProva;
GRANT SELECT ON dbo.tblPagamenti                                TO ShopProva;
GRANT SELECT ON dbo.tblProdotti                                 TO ShopProva;
GRANT SELECT ON dbo.tblProdotti_ADSL_MappingCodProdProfiloCarrier TO ShopProva;
GRANT SELECT ON dbo.tblADSL_ProfiliCarrier                      TO ShopProva;
GRANT SELECT ON dbo.tblOrdini                                   TO ShopProva;  -- solo ID da CodiceOrdine
-- Statistiche (tblClienti_AccessiIP_Navigazione): spente nello shop di prova, nessun permesso.
GO

-- Altri database letti dallo shop
USE CommonData;
GO
IF USER_ID(N'ShopProva') IS NULL CREATE USER ShopProva FOR LOGIN ShopProva;
GRANT SELECT ON dbo.tblComuni_prefissi TO ShopProva;   -- prefissi e CAP
GO
USE WooowProvisioning;
GO
IF USER_ID(N'ShopProva') IS NULL CREATE USER ShopProva FOR LOGIN ShopProva;
GRANT SELECT ON dbo.tblErroriProvisioning TO ShopProva; -- testi della pagina Error.aspx
GO

-- Nota: se una procedura usa tabelle di un altro database (SSO, MailSystem...), il permesso EXECUTE
-- di WooowEcomm non basta: al primo errore "permission denied" nel log dello shop di prova si aggiunge lì.
