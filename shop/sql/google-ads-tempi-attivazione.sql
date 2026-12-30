-- SOLO LETTURA, nessun dato personale: quanti ordini dei canali Google diventano clienti attivati, e in quanti giorni.
-- Serve a decidere se le campagne possono ottimizzare sulle attivazioni: Google accetta solo clic degli ultimi 90 giorni.
-- Si lancia su WooowEcomm (ACTDB009). Gli ordini degli ultimi 90 giorni sono esclusi: molti sono ancora in lavorazione.
USE WooowEcomm;
GO
SELECT
  CONVERT(varchar(7), d.DataOra, 120) AS MeseOrdine,
  d.CodRiv,
  COUNT(*) AS Ordini,
  SUM(CASE WHEN l.DataAttivazione IS NOT NULL THEN 1 ELSE 0 END) AS Attivati,
  SUM(CASE WHEN l.DataAttivazione IS NOT NULL AND d.Pagato = 1 THEN 1 ELSE 0 END) AS AttivatiEPagati,
  AVG(CASE WHEN l.DataAttivazione IS NOT NULL THEN DATEDIFF(day, d.DataOra, l.DataAttivazione) END) AS GiorniMedi,
  SUM(CASE WHEN DATEDIFF(day, d.DataOra, l.DataAttivazione) <= 30 THEN 1 ELSE 0 END) AS Entro30Giorni,
  SUM(CASE WHEN DATEDIFF(day, d.DataOra, l.DataAttivazione) <= 60 THEN 1 ELSE 0 END) AS Entro60Giorni,
  SUM(CASE WHEN DATEDIFF(day, d.DataOra, l.DataAttivazione) <= 90 THEN 1 ELSE 0 END) AS Entro90Giorni
FROM dbo.qryOrdini_Vox_Dettagli d
OUTER APPLY (
  SELECT MIN(a.DataAttivazione) AS DataAttivazione FROM dbo.tblADSL_LineeAttivate a
  WHERE a.IDOrdine = d.RifOrdineADSL AND a.DataAttivazione >= '20000101' AND a.DataAttivazione < '21000101'
) l
WHERE d.Prodotto = 'Fiberevolution' AND d.CodRiv LIKE 'GOOGLE%'
  AND d.DataOra >= DATEADD(day, -270, GETDATE()) AND d.DataOra < DATEADD(day, -90, GETDATE())
GROUP BY CONVERT(varchar(7), d.DataOra, 120), d.CodRiv
ORDER BY 1, 2;
