-- Pulizia delle prove automatiche dello shop nel back office: VPS, .\SQLEXPRESS, database BeactiveVIP.
-- Al posto di 0 incollare l'elenco di ID dato dal punto 2 di pulizia-WooowEcomm.sql.
DECLARE @id nvarchar(max) = N'0';
SELECT COUNT(*) AS DaCancellare FROM dbo.ShopNavigazione WHERE Id IN (SELECT TRY_CAST(value AS int) FROM STRING_SPLIT(@id, ','));
DELETE FROM dbo.ShopNavigazione WHERE Id IN (SELECT TRY_CAST(value AS int) FROM STRING_SPLIT(@id, ','));
SELECT @@ROWCOUNT AS Cancellate;
