using Microsoft.Data.SqlClient;

namespace BeactiveAdmin.Servizi;

/// <summary>Ordini fatti nello shop (dbo.ShopNavigazione con Ordine = 1), divisi per servizio, tecnologia e pagamento,
/// per la scheda "Dati reali" del business plan.
/// Lo shop scrive in TipoServizio prima l'offerta (BASE, FULL, PLUS, IPER, IPERMOBILE) e, dopo la verifica di copertura
/// andata bene, «offerta + tecnologia» (es. "IPER FTTH", "FULL FTTH CD", "BASE FTTC"): Shop_Plus.aspx.cs.
/// TipoPagamento è l'ID del metodo di pagamento scelto (tabella dei pagamenti dello shop).</summary>
public sealed class ArchivioOrdiniReali(Database database, ArchivioShop shop)
{
    public bool Disponibile => shop.Disponibile;

    public sealed record Gruppo(string Servizio, string Tecnologia, string Pagamento, bool Firmato, int Ordini);

    public sealed record Risultato(List<Gruppo> Gruppi, DateTime? Primo, DateTime? Ultimo)
    {
        public int Totale => Gruppi.Sum(g => g.Ordini);
    }

    /// <summary>Ordini nel periodo [da, a) (ora italiana, come lo shop); null = senza limite.</summary>
    public async Task<Risultato> Leggi(DateOnly? da, DateOnly? a, CancellationToken ct)
    {
        if (!Disponibile) return new([], null, null);
        await using var cn = await database.Apri(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT ISNULL(TipoServizio, ''), ISNULL(TipoPagamento, ''), ContrattoFirmato, COUNT(*), MIN(DataOra), MAX(DataOra)
            FROM dbo.ShopNavigazione
            WHERE Ordine = 1 AND (@da IS NULL OR DataOra >= @da) AND (@a IS NULL OR DataOra < @a)
            GROUP BY ISNULL(TipoServizio, ''), ISNULL(TipoPagamento, ''), ContrattoFirmato
            """;
        cmd.Parameters.Add(new SqlParameter("@da", System.Data.SqlDbType.DateTime2) { Value = da is { } d ? d.ToDateTime(TimeOnly.MinValue) : DBNull.Value });
        cmd.Parameters.Add(new SqlParameter("@a", System.Data.SqlDbType.DateTime2) { Value = a is { } x ? x.ToDateTime(TimeOnly.MinValue) : DBNull.Value });
        var l = new List<Gruppo>();
        DateTime? primo = null, ultimo = null;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var (servizio, tecnologia) = Dividi(r.GetString(0));
            l.Add(new(servizio, tecnologia, Pagamento(r.GetString(1)), r.GetBoolean(2), r.GetInt32(3)));
            var p = r.GetDateTime(4); var u = r.GetDateTime(5);
            if (primo is null || p < primo) primo = p;
            if (ultimo is null || u > ultimo) ultimo = u;
        }
        // stessi servizio/tecnologia/pagamento possono arrivare da testi scritti in modo diverso: si riuniscono
        l = l.GroupBy(g => (g.Servizio, g.Tecnologia, g.Pagamento, g.Firmato))
             .Select(g => new Gruppo(g.Key.Servizio, g.Key.Tecnologia, g.Key.Pagamento, g.Key.Firmato, g.Sum(x => x.Ordini))).ToList();
        return new(l, primo, ultimo);
    }

    public const string NonIndicato = "Non indicato";

    /// <summary>Servizi nell'ordine del business plan; "Plus" è la vecchia offerta (la sua pagina oggi è IperFiber).</summary>
    public static readonly string[] Servizi = ["Base", "Full", "IperFiber", "IperFiber Mobile", "Plus (vecchia offerta)"];
    public static readonly string[] Tecnologie = ["FTTC", "FTTH", "FTTH CD", "ADSL"];

    public static (string Servizio, string Tecnologia) Dividi(string tipoServizio)
    {
        var p = tipoServizio.Trim().ToUpperInvariant().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (p.Length == 0) return (NonIndicato, NonIndicato);
        var servizio = p[0] switch
        {
            "BASE" => "Base",
            "FULL" => "Full",
            "IPER" => "IperFiber",
            "IPERMOBILE" => "IperFiber Mobile",
            "PLUS" => "Plus (vecchia offerta)",
            _ => null,
        };
        // senza offerta riconosciuta il testo può essere la sola tecnologia
        var resto = servizio is null ? string.Join(' ', p) : p.Length > 1 ? p[1] : "";
        var tecnologia = System.Text.RegularExpressions.Regex.Replace(resto, @"\s+", " ") switch
        {
            "" => NonIndicato,
            "FTTH CD" => "FTTH CD",
            var t => t,
        };
        return (servizio ?? NonIndicato, tecnologia);
    }

    /// <summary>ID dei metodi di pagamento dello shop (Shop_Plus_Ok.aspx.cs e Shop_Plus.aspx).</summary>
    public static string Pagamento(string id) => id.Trim() switch
    {
        "" or "0" => NonIndicato,
        "1" => "Carta di credito",
        "2" => "Bonifico bancario",
        "9" => "Bonifico bancario, prova 4 mesi",
        "10" => "Addebito su conto (SDD)",
        "18" => "PayPal",
        "20" => "Carta di credito con pagamento anticipato",
        var x => $"Metodo n. {x}",
    };
}
