-- Ordini nati da un annuncio Google e diventati clienti attivati, da inviare a Google Ads (docs/GOOGLE-ADS-ATTIVAZIONI.md).
-- Database WooowEcomm su ACTDB009. Rieseguibile: crea solo quello che manca, non tocca tabelle esistenti e non cancella dati.
--   dbo.tblOrdini_ClicAds                clic dell'annuncio legato all'ordine: lo scrive lo shop, solo con il consenso marketing
--   dbo.tblGoogleAds_ValoriAttivazione   valore in euro di un cliente attivato per offerta e tecnologia (modificabile a mano)
--   dbo.vwGoogleAds_Attivazioni          righe pronte per Google Ads Data Manager (nessun nome, email o telefono)
USE WooowEcomm;
GO

IF OBJECT_ID(N'dbo.tblOrdini_ClicAds', N'U') IS NULL
CREATE TABLE dbo.tblOrdini_ClicAds (
  RifOrdine  int          NOT NULL CONSTRAINT PK_tblOrdini_ClicAds PRIMARY KEY,   -- tblOrdini.ID
  TipoClic   varchar(10)  NOT NULL,                                               -- gclid, gbraid, wbraid
  CodiceClic varchar(250) COLLATE Latin1_General_BIN NOT NULL,                    -- maiuscole e minuscole contano
  Offerta    varchar(10)  NOT NULL CONSTRAINT DF_tblOrdini_ClicAds_Offerta DEFAULT '',      -- f_1 Base, f_2 Full, f_4 IperFiber, f_5 IperFiber Mobile
  Tecnologia varchar(10)  NOT NULL CONSTRAINT DF_tblOrdini_ClicAds_Tecnologia DEFAULT '',   -- FTTC, FTTH, FTTH CD
  DataOra    datetime     NOT NULL CONSTRAINT DF_tblOrdini_ClicAds_DataOra DEFAULT GETDATE()
);
GO

IF OBJECT_ID(N'dbo.tblGoogleAds_ValoriAttivazione', N'U') IS NULL
CREATE TABLE dbo.tblGoogleAds_ValoriAttivazione (
  Offerta    varchar(10)  NOT NULL,
  Tecnologia varchar(10)  NOT NULL,
  Valore     decimal(9,2) NOT NULL,
  CONSTRAINT PK_tblGoogleAds_ValoriAttivazione PRIMARY KEY (Offerta, Tecnologia)
);
GO
-- Valori iniziali = quelli che Tag Manager manda già oggi per le azioni Conferma_Ordine_<rete>_<profilo>,
-- così il ROAS delle attivazioni si confronta con quello degli ordini. Un valore già presente non si sovrascrive.
INSERT INTO dbo.tblGoogleAds_ValoriAttivazione (Offerta, Tecnologia, Valore)
SELECT n.Offerta, n.Tecnologia, n.Valore
FROM (
  SELECT 'f_1' AS Offerta, 'FTTC' AS Tecnologia, 65.00 AS Valore
  UNION ALL SELECT 'f_1', 'FTTH', 40.00
  UNION ALL SELECT 'f_1', 'FTTH CD', 55.00
  UNION ALL SELECT 'f_2', 'FTTC', 50.00
  UNION ALL SELECT 'f_2', 'FTTH', 40.00
  UNION ALL SELECT 'f_2', 'FTTH CD', 60.00
  UNION ALL SELECT 'f_4', 'FTTH', 40.00
  UNION ALL SELECT 'f_4', 'FTTH CD', 65.00
  UNION ALL SELECT 'f_5', 'FTTH', 40.00
  UNION ALL SELECT 'f_5', 'FTTH CD', 65.00
) n
WHERE NOT EXISTS (SELECT 1 FROM dbo.tblGoogleAds_ValoriAttivazione v WHERE v.Offerta = n.Offerta AND v.Tecnologia = n.Tecnologia);
GO

IF OBJECT_ID(N'dbo.vwGoogleAds_Attivazioni', N'V') IS NOT NULL DROP VIEW dbo.vwGoogleAds_Attivazioni;
GO
-- Cliente attivato = linea attiva, ordine pagato, attivazione non rimborsata.
-- Ora fissa alle 12: DataAttivazione può non avere l'ora, e la stessa riga inviata due volte deve restare identica
-- (Google scarta i doppioni). Ora italiana senza fuso: in Data Manager si sceglie "Europe/Rome".
-- Google accetta solo clic degli ultimi 90 giorni: gli ordini più vecchi non escono.
CREATE VIEW dbo.vwGoogleAds_Attivazioni AS
SELECT
  o.ID AS [Order ID],
  CASE WHEN c.TipoClic = 'gclid'  THEN c.CodiceClic ELSE '' END AS [GCLID],
  CASE WHEN c.TipoClic = 'gbraid' THEN c.CodiceClic ELSE '' END AS [GBRAID],
  CASE WHEN c.TipoClic = 'wbraid' THEN c.CodiceClic ELSE '' END AS [WBRAID],
  CONVERT(varchar(10), l.DataAttivazione, 120) + ' 12:00:00' AS [Conversion date and time],
  CAST(COALESCE(v.Valore, 30.00) AS decimal(9,2)) AS [Conversion value],   -- 30 = valore di Ordine_eseguito, se manca la combinazione
  'EUR' AS [Currency]
FROM dbo.tblOrdini_ClicAds c
JOIN dbo.tblOrdini o ON o.ID = c.RifOrdine
JOIN dbo.qryOrdini_Vox_Dettagli d ON d.ID = o.ID
CROSS APPLY (
  SELECT MIN(a.DataAttivazione) AS DataAttivazione
  FROM dbo.tblADSL_LineeAttivate a JOIN dbo.tblADSL_StatoLinea s ON s.ID = a.RifStato
  WHERE a.IDOrdine = d.RifOrdineADSL AND s.LineaAttiva = 1
    AND a.DataAttivazione >= '20260101' AND a.DataAttivazione < CONVERT(varchar(8), GETDATE(), 112)
) l
LEFT JOIN dbo.tblGoogleAds_ValoriAttivazione v ON v.Offerta = c.Offerta AND v.Tecnologia = c.Tecnologia
WHERE l.DataAttivazione IS NOT NULL
  AND d.Pagato = 1
  AND ISNULL(o.RimborsoSetup, 0) = 0
  AND c.DataOra >= DATEADD(day, -90, GETDATE());
GO

-- Controllo: clic salvati e righe pronte
SELECT (SELECT COUNT(*) FROM dbo.tblOrdini_ClicAds) AS OrdiniConClic, (SELECT COUNT(*) FROM dbo.vwGoogleAds_Attivazioni) AS AttivazioniDaInviare;
