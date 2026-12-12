-- PULIZIA degli ordini dello SHOP DI PROVA (CodRiv PROVAVIP) su WooowEcomm.
-- Prima parte: SOLO LETTURA, mostra ordini di prova e righe collegate.
-- Seconda parte: cancellazione dentro una transazione che finisce con ROLLBACK (non cancella nulla).
-- Per cancellare davvero: controlla l'elenco, poi sostituisci ROLLBACK con COMMIT in fondo.
-- I clienti creati da spSSO_NuovaIscrizione NON vengono toccati (potrebbero essere account veri con la stessa email):
-- sono solo elencati.
USE WooowEcomm;
GO
SET NOCOUNT ON;
DECLARE @CodRiv varchar(30) = 'PROVAVIP';

-- colonna del canale in tblOrdini (lo shop passa CodRiv@f_N@... a spWEB_Ordini_CreaNuovo_Vox_Profilo)
DECLARE @colRiv sysname = (SELECT TOP 1 name FROM sys.columns WHERE object_id = OBJECT_ID('dbo.tblOrdini') AND name LIKE '%CodRiv%' ORDER BY LEN(name));
IF @colRiv IS NULL BEGIN RAISERROR('In tblOrdini non trovo la colonna del CodRiv: va indicata a mano qui sopra.', 16, 1); RETURN; END

IF OBJECT_ID('tempdb..#OrdiniProva') IS NOT NULL DROP TABLE #OrdiniProva;
CREATE TABLE #OrdiniProva (ID int PRIMARY KEY);
DECLARE @sql nvarchar(max) = N'INSERT INTO #OrdiniProva (ID) SELECT ID FROM dbo.tblOrdini WHERE ' + QUOTENAME(@colRiv) + N' LIKE @r + ''%''';
EXEC sp_executesql @sql, N'@r varchar(30)', @r = @CodRiv;
-- ordini mobili in bundle (SIM di IperFiber Mobile) collegati agli ordini di prova
IF OBJECT_ID('dbo.tblOrdini_Bundle') IS NOT NULL AND COL_LENGTH('dbo.tblOrdini_Bundle', 'RifOrdineVox') IS NOT NULL AND COL_LENGTH('dbo.tblOrdini_Bundle', 'RifOrdineMobile') IS NOT NULL
    INSERT INTO #OrdiniProva (ID) SELECT DISTINCT b.RifOrdineMobile FROM dbo.tblOrdini_Bundle b JOIN #OrdiniProva p ON p.ID = b.RifOrdineVox
    WHERE b.RifOrdineMobile IS NOT NULL AND b.RifOrdineMobile NOT IN (SELECT ID FROM #OrdiniProva);

PRINT 'Colonna CodRiv: ' + @colRiv;
SELECT o.* FROM dbo.tblOrdini o JOIN #OrdiniProva p ON p.ID = o.ID ORDER BY o.ID;

-- tabelle con una colonna che punta all'ordine
IF OBJECT_ID('tempdb..#Collegate') IS NOT NULL DROP TABLE #Collegate;
SELECT s.name AS Schema_, t.name AS Tabella, c.name AS Colonna, CAST(0 AS int) AS Righe
INTO #Collegate
FROM sys.columns c JOIN sys.tables t ON t.object_id = c.object_id JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE t.name <> 'tblOrdini' AND c.name IN ('RifOrdine', 'IDOrdine', 'OrdineID', 'iRifOrdine', 'RifOrdineVox', 'RifOrdineMobile', 'RifOrdinePadre', 'Rif_Ordine')
  AND TYPE_NAME(c.user_type_id) IN ('int', 'bigint');

DECLARE @s sysname, @t sysname, @c sysname;
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT Schema_, Tabella, Colonna FROM #Collegate;
OPEN cur; FETCH NEXT FROM cur INTO @s, @t, @c;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'UPDATE #Collegate SET Righe = (SELECT COUNT(*) FROM ' + QUOTENAME(@s) + '.' + QUOTENAME(@t) + N' WHERE ' + QUOTENAME(@c) + N' IN (SELECT ID FROM #OrdiniProva)) WHERE Schema_ = @s AND Tabella = @t AND Colonna = @c';
    EXEC sp_executesql @sql, N'@s sysname, @t sysname, @c sysname', @s, @t, @c;
    FETCH NEXT FROM cur INTO @s, @t, @c;
END
CLOSE cur; DEALLOCATE cur;
SELECT * FROM #Collegate WHERE Righe > 0 ORDER BY Tabella;

-- clienti degli ordini di prova (solo elenco)
IF COL_LENGTH('dbo.tblOrdini', 'RifCliente') IS NOT NULL
    SELECT DISTINCT o.RifCliente AS ClienteDaControllare FROM dbo.tblOrdini o JOIN #OrdiniProva p ON p.ID = o.ID;

-- ===== cancellazione (in transazione, finisce con ROLLBACK) =====
BEGIN TRAN;
BEGIN TRY
    DECLARE cur2 CURSOR LOCAL FAST_FORWARD FOR SELECT Schema_, Tabella, Colonna FROM #Collegate WHERE Righe > 0;
    OPEN cur2; FETCH NEXT FROM cur2 INTO @s, @t, @c;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @sql = N'DELETE FROM ' + QUOTENAME(@s) + '.' + QUOTENAME(@t) + N' WHERE ' + QUOTENAME(@c) + N' IN (SELECT ID FROM #OrdiniProva)';
        EXEC sp_executesql @sql;
        PRINT CAST(@@ROWCOUNT AS varchar(10)) + ' righe cancellate da ' + @t + ' (' + @c + ')';
        FETCH NEXT FROM cur2 INTO @s, @t, @c;
    END
    CLOSE cur2; DEALLOCATE cur2;
    DELETE o FROM dbo.tblOrdini o JOIN #OrdiniProva p ON p.ID = o.ID;
    PRINT CAST(@@ROWCOUNT AS varchar(10)) + ' ordini di prova cancellati da tblOrdini';
END TRY
BEGIN CATCH
    PRINT 'Errore: ' + ERROR_MESSAGE() + ' (vincolo su un''altra tabella? aggiungila all''elenco delle colonne)';
END CATCH
ROLLBACK;  -- <== sostituire con COMMIT solo dopo aver controllato l'elenco qui sopra
GO
