-- Pulizia delle prove automatiche dello shop (strumenti/prova-shop): da lanciare su ACTDB009, database WooowEcomm.
-- Le prove usano uno user agent che finisce con «BeactiveProvaAutomatica»: solo quelle righe vengono toccate.
-- 1) controllo: quante sono e da quando a quando (15/12/2026: circa 270 righe tra le 15:50 e le 17:10)
SELECT COUNT(*) AS Righe, MIN(DataOra) AS Prima, MAX(DataOra) AS Ultima
FROM dbo.tblClienti_AccessiIP_Navigazione WHERE Agent LIKE '%BeactiveProvaAutomatica%';

-- 2) elenco degli ID da cancellare anche nel back office (copiarlo nel file pulizia-BeactiveVIP.sql)
SELECT STUFF((SELECT ',' + CAST(ID AS varchar(12)) FROM dbo.tblClienti_AccessiIP_Navigazione
              WHERE Agent LIKE '%BeactiveProvaAutomatica%' ORDER BY ID FOR XML PATH('')), 1, 1, '') AS Id;

-- 3) cancellazione (togliere il commento quando i numeri del punto 1 tornano)
-- DELETE FROM dbo.tblClienti_AccessiIP_Navigazione WHERE Agent LIKE '%BeactiveProvaAutomatica%';
