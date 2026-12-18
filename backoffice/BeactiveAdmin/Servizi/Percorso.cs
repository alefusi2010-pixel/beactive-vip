using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Servizi;

// ============================================================================================================
// Percorso utenti sito -> shop (pagina Percorso, solo amministratori).
// - Statistiche dello shop: lo shop (shop.beactive.it, DB WooowEcomm, non raggiungibile da qui) invia ogni
//   10 minuti le righe di tblClienti_AccessiIP_Navigazione su POST /api/shop/statistiche, con la chiave
//   Percorso:ChiaveShop (in admin.json). Qui finiscono nella tabella ShopNavigazione.
// - Visite al sito: dai log di IIS di questo server (C:\inetpub\logs\LogFiles\W3SVC*), letti al momento e
//   tenuti in memoria (i file dei giorni passati non cambiano).
// ============================================================================================================

public sealed class OpzioniPercorso
{
    /// <summary>Chiave condivisa con lo shop (header X-Chiave-Shop). Vuota = ricezione spenta.</summary>
    public string? ChiaveShop { get; set; }
    /// <summary>Chiave per leggere gli ordini recenti (GET /api/shop/ordini, header Authorization: Bearer o X-Chiave-Ordini),
    /// usata dal controllo automatico dei nuovi ordini ogni 2 ore. Vuota = lettura spenta.</summary>
    public string? ChiaveOrdini { get; set; }
    /// <summary>Cartella dei log di IIS (una sottocartella W3SVC&lt;id&gt; per sito).</summary>
    public string RadiceLogIis { get; set; } = @"C:\inetpub\logs\LogFiles";
    /// <summary>Siti da mostrare (nome e cartella dei log). Vuoto = tutte le cartelle W3SVC*, con il nome del sito IIS se leggibile.</summary>
    public SitoLog[]? SitiLog { get; set; }
    /// <summary>Data del passaggio al nuovo sito, segnata sui grafici.</summary>
    public string DataPassaggio { get; set; } = "2026-12-09";
}

public sealed class SitoLog
{
    public string Nome { get; set; } = "";
    public string Cartella { get; set; } = "";
}

// ---------------------------------------------------------------- statistiche dello shop

/// <summary>Una riga di tblClienti_AccessiIP_Navigazione come la manda lo shop.</summary>
public sealed class RigaShop
{
    public int Id { get; set; }
    public DateTime DataOra { get; set; }
    public string? CodRiv { get; set; }
    public string? Dispositivo { get; set; }
    public string? TipoServizio { get; set; }
    public string? Comune { get; set; }
    /// <summary>Solo per le verifiche senza esito positivo (non coperto o anomalia).</summary>
    public string? Indirizzo { get; set; }
    public string? Civico { get; set; }
    public bool CoperturaDaInserire { get; set; }
    public bool CoperturaInserita { get; set; }
    public string? CoperturaEsito { get; set; }
    public string? AnomaliaCopertura { get; set; }
    public bool PaginaDatiAnagrafici { get; set; }
    public bool DatiAnagrafici { get; set; }
    public string? ErroreDatiAnagrafici { get; set; }
    public bool SceltaPagamento { get; set; }
    public string? TipoPagamento { get; set; }
    public string? PagamentoNonValido { get; set; }
    public bool Ordine { get; set; }
    public bool ContrattoFirmato { get; set; }
    /// <summary>Prove di correzione dell'indirizzo scritto male fatte in questa visita (tblShop_CorrezioniIndirizzo).</summary>
    public List<CorrezioneShop>? Correzioni { get; set; }
}

/// <summary>Una prova di correzione di un indirizzo scritto male nello shop (CorrezioneIndirizzo.cs).</summary>
public sealed class CorrezioneShop
{
    public int Id { get; set; }
    public DateTime DataOra { get; set; }
    /// <summary>AUTOMATICA, PROPOSTA, SCELTA, RIFIUTATA, ESISTENTE, NESSUNA.</summary>
    public string? Modo { get; set; }
    public string? ComuneOriginale { get; set; }
    public string? IndirizzoOriginale { get; set; }
    public string? CivicoOriginale { get; set; }
    public string? ComuneCorretto { get; set; }
    public string? IndirizzoCorretto { get; set; }
    public string? CivicoCorretto { get; set; }
    public int Punteggio { get; set; }
    public string? Proposte { get; set; }
    /// <summary>OK / KO della copertura dopo la correzione.</summary>
    public string? Esito { get; set; }
    // solo in lettura (scheda "Indirizzi corretti")
    [JsonIgnore] public string? CodRiv { get; set; }
    [JsonIgnore] public bool Mobile { get; set; }
    [JsonIgnore] public bool Ordine { get; set; }
}

public sealed class InvioShop
{
    [JsonPropertyName("righe")] public List<RigaShop>? Righe { get; set; }
}

/// <summary>Passaggi dello shop contati per un gruppo (giorno, CodRiv, dispositivo...).</summary>
public sealed class ConteggioShop
{
    public string Chiave { get; set; } = "";
    public int Ingressi { get; set; }
    public int OffertaScelta { get; set; }
    public int CoperturaVerificata { get; set; }
    public int CoperturaOk { get; set; }
    public int DatiAnagrafici { get; set; }
    public int Pagamento { get; set; }
    public int Ordini { get; set; }
    public int Firmati { get; set; }
}

/// <summary>Un ordine FiberEvolution BeActive arrivato con le statistiche dello shop (GET /api/shop/ordini).</summary>
public sealed class OrdineShop
{
    public int Id { get; set; }
    /// <summary>Ingresso nello shop, ora italiana.</summary>
    public DateTime DataOra { get; set; }
    public string? CodRiv { get; set; }
    public string? TipoServizio { get; set; }
    public string? Comune { get; set; }
    public bool Mobile { get; set; }
    public bool ContrattoFirmato { get; set; }
    /// <summary>Ultimo invio della riga dallo shop (UTC).</summary>
    public DateTime Ricevuta { get; set; }
}

/// <summary>Un indirizzo verificato nello shop senza esito positivo, con quante volte è stato provato.</summary>
public sealed class IndirizzoSenzaEsito
{
    public string Comune { get; set; } = "";
    public string Indirizzo { get; set; } = "";
    public string Civico { get; set; } = "";
    /// <summary>Non coperto / Anomalia.</summary>
    public string Tipo { get; set; } = "";
    public int Volte { get; set; }
    public DateTime Ultima { get; set; }
    public string? CodRiv { get; set; }
    public bool Mobile { get; set; }
}

public sealed class ArchivioShop(Database database, ILogger<ArchivioShop> log)
{
    bool? _tabella;
    bool? _colIndirizzo;
    bool? _tabCorrezioni;

    /// <summary>C'è la tabella ShopCorrezioniIndirizzo (database/beactive-vip.sql aggiornato).</summary>
    public bool ConCorrezioni
    {
        get
        {
            if (_tabCorrezioni == true) return true;
            if (!Disponibile) return false;
            using var cn = new SqlConnection(database.Stringa);
            cn.Open();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = "SELECT CASE WHEN OBJECT_ID(N'dbo.ShopCorrezioniIndirizzo', N'U') IS NULL THEN 0 ELSE 1 END";
            var si = (int)cmd.ExecuteScalar()! == 1;
            if (si) _tabCorrezioni = true;
            return si;
        }
    }

    /// <summary>La tabella ha le colonne Indirizzo/Civico (database/beactive-vip.sql aggiornato).</summary>
    public bool ConIndirizzo
    {
        get
        {
            if (_colIndirizzo == true) return true;
            if (!Disponibile) return false;
            using var cn = new SqlConnection(database.Stringa);
            cn.Open();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = "SELECT CASE WHEN COL_LENGTH(N'dbo.ShopNavigazione', N'Indirizzo') IS NULL THEN 0 ELSE 1 END";
            var si = (int)cmd.ExecuteScalar()! == 1;
            if (si) _colIndirizzo = true;
            return si;
        }
    }
    DateTime _controllo;

    public bool Disponibile
    {
        get
        {
            if (_tabella == true) return true;
            if (_tabella == false && DateTime.UtcNow < _controllo) return false;
            _controllo = DateTime.UtcNow.AddMinutes(2);
            if (!database.Configurato) return (_tabella = false).Value;
            try
            {
                using var cn = new SqlConnection(database.Stringa);
                cn.Open();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = "SELECT CASE WHEN OBJECT_ID(N'dbo.ShopNavigazione', N'U') IS NULL THEN 0 ELSE 1 END";
                _tabella = (int)cmd.ExecuteScalar()! == 1;
            }
            catch (SqlException e) { log.LogWarning(e, "Database non raggiungibile per le statistiche dello shop"); _tabella = false; }
            return _tabella.Value;
        }
    }

    static string? T(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : (s.Trim().Length > max ? s.Trim()[..max] : s.Trim());

    /// <summary>Ordini fatti nello shop negli ultimi giorni (per ingresso), canale BeActive: esclusi i CodRiv di
    /// Facile, MOL e ComputerHouse, come nei controlli SQL sugli ordini FiberEvolution.</summary>
    public async Task<List<OrdineShop>> OrdiniRecentiAsync(int giorni, CancellationToken ct)
    {
        const string sql = """
            SELECT Id, DataOra, CodRiv, TipoServizio, Comune, Mobile, ContrattoFirmato, Ricevuta
            FROM dbo.ShopNavigazione
            WHERE Ordine = 1 AND DataOra >= @da
              AND ISNULL(CodRiv, '') NOT LIKE '%FACILE%'
              AND ISNULL(CodRiv, '') NOT LIKE '%MOL'
              AND ISNULL(CodRiv, '') NOT LIKE '%COMPUTERHOUSE%'
            ORDER BY Id
            """;
        await using var cn = new SqlConnection(database.Stringa);
        await cn.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@da", DateTime.UtcNow.AddDays(-giorni));
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var l = new List<OrdineShop>();
        while (await r.ReadAsync(ct))
            l.Add(new OrdineShop
            {
                Id = r.GetInt32(0), DataOra = r.GetDateTime(1), CodRiv = r.IsDBNull(2) ? null : r.GetString(2),
                TipoServizio = r.IsDBNull(3) ? null : r.GetString(3), Comune = r.IsDBNull(4) ? null : r.GetString(4),
                Mobile = r.GetBoolean(5), ContrattoFirmato = r.GetBoolean(6), Ricevuta = r.GetDateTime(7),
            });
        return l;
    }

    /// <summary>Inserisce o aggiorna le righe ricevute (i passaggi cambiano mentre il cliente avanza). Restituisce l'ID più alto.</summary>
    public async Task<int> SalvaAsync(IReadOnlyList<RigaShop> righe, CancellationToken ct)
    {
        await using var cn = await database.Apri(ct);
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync(ct);
        var ind = ConIndirizzo;
        var sql = """
            MERGE dbo.ShopNavigazione WITH (HOLDLOCK) AS t
            USING (SELECT @Id AS Id) AS s ON t.Id = s.Id
            WHEN MATCHED THEN UPDATE SET DataOra=@DataOra, CodRiv=@CodRiv, Dispositivo=@Dispositivo, Mobile=@Mobile, TipoServizio=@TipoServizio,
                Comune=@Comune, CoperturaDaInserire=@CDI, CoperturaInserita=@CI, CoperturaEsito=@CE, AnomaliaCopertura=@AC,
                PaginaDatiAnagrafici=@PDA, DatiAnagrafici=@DA, ErroreDatiAnagrafici=@EDA, SceltaPagamento=@SP, TipoPagamento=@TP,
                PagamentoNonValido=@PNV, Ordine=@Ordine, ContrattoFirmato=@CF, Ricevuta=SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (Id, DataOra, CodRiv, Dispositivo, Mobile, TipoServizio, Comune, CoperturaDaInserire, CoperturaInserita,
                CoperturaEsito, AnomaliaCopertura, PaginaDatiAnagrafici, DatiAnagrafici, ErroreDatiAnagrafici, SceltaPagamento, TipoPagamento,
                PagamentoNonValido, Ordine, ContrattoFirmato)
              VALUES (@Id, @DataOra, @CodRiv, @Dispositivo, @Mobile, @TipoServizio, @Comune, @CDI, @CI, @CE, @AC, @PDA, @DA, @EDA, @SP, @TP, @PNV, @Ordine, @CF);
            """;
        if (ind)
            sql = sql.Replace("Ricevuta=SYSUTCDATETIME()", "Ricevuta=SYSUTCDATETIME(), Indirizzo=@Ind, Civico=@Civ")
                     .Replace("Ordine, ContrattoFirmato)", "Ordine, ContrattoFirmato, Indirizzo, Civico)")
                     .Replace("@Ordine, @CF);", "@Ordine, @CF, @Ind, @Civ);");
        var max = 0;
        foreach (var r in righe)
        {
            await using var cmd = cn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            void P(string n, object? v) => cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
            P("@Id", r.Id);
            P("@DataOra", r.DataOra);
            P("@CodRiv", T(r.CodRiv, 100)?.ToUpperInvariant());
            P("@Dispositivo", T(r.Dispositivo, 250));
            P("@Mobile", (r.Dispositivo ?? "").StartsWith("Mobile", StringComparison.OrdinalIgnoreCase));
            P("@TipoServizio", T(r.TipoServizio, 50));
            P("@Comune", T(r.Comune, 100));
            P("@CDI", r.CoperturaDaInserire);
            P("@CI", r.CoperturaInserita);
            P("@CE", T(r.CoperturaEsito, 50));
            P("@AC", T(r.AnomaliaCopertura, 50));
            P("@PDA", r.PaginaDatiAnagrafici);
            P("@DA", r.DatiAnagrafici);
            P("@EDA", T(r.ErroreDatiAnagrafici, 50));
            P("@SP", r.SceltaPagamento);
            P("@TP", T(r.TipoPagamento, 50));
            P("@PNV", T(r.PagamentoNonValido, 50));
            P("@Ordine", r.Ordine);
            P("@CF", r.ContrattoFirmato);
            if (ind)
            {
                // l'indirizzo serve solo per le verifiche senza esito positivo
                var senzaEsito = !string.Equals(r.CoperturaEsito?.Trim(), "OK", StringComparison.OrdinalIgnoreCase);
                P("@Ind", senzaEsito ? T(r.Indirizzo, 150)?.ToUpperInvariant() : null);
                P("@Civ", senzaEsito ? T(r.Civico, 30)?.ToUpperInvariant() : null);
            }
            await cmd.ExecuteNonQueryAsync(ct);
            if (r.Id > max) max = r.Id;
        }
        if (righe.Any(r => r.Correzioni is { Count: > 0 }) && ConCorrezioni)
            await SalvaCorrezioniAsync(cn, tx, righe, ct);
        await tx.CommitAsync(ct);
        return max;
    }

    const string SqlCorrezione = """
        MERGE dbo.ShopCorrezioniIndirizzo WITH (HOLDLOCK) AS t
        USING (SELECT @Id AS Id) AS s ON t.Id = s.Id
        WHEN MATCHED THEN UPDATE SET IdNavigazione=@Nav, DataOra=@DataOra, Modo=@Modo, ComuneOriginale=@CO, IndirizzoOriginale=@IO, CivicoOriginale=@NO,
            ComuneCorretto=@CC, IndirizzoCorretto=@IC, CivicoCorretto=@NC, Punteggio=@P, Proposte=@Prop, Esito=@Esito, Ricevuta=SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT (Id, IdNavigazione, DataOra, Modo, ComuneOriginale, IndirizzoOriginale, CivicoOriginale, ComuneCorretto,
            IndirizzoCorretto, CivicoCorretto, Punteggio, Proposte, Esito)
          VALUES (@Id, @Nav, @DataOra, @Modo, @CO, @IO, @NO, @CC, @IC, @NC, @P, @Prop, @Esito);
        """;

    static readonly HashSet<string> Modi = new(StringComparer.OrdinalIgnoreCase) { "AUTOMATICA", "PROPOSTA", "SCELTA", "RIFIUTATA", "ESISTENTE", "NESSUNA" };

    async Task SalvaCorrezioniAsync(SqlConnection cn, SqlTransaction tx, IReadOnlyList<RigaShop> righe, CancellationToken ct)
    {
        foreach (var r in righe)
            foreach (var c in (r.Correzioni ?? []).Where(c => c.Id > 0 && c.Modo is not null && Modi.Contains(c.Modo)).Take(50))
            {
                await using var cmd = cn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = SqlCorrezione;
                void P(string n, object? v) => cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
                P("@Id", c.Id);
                P("@Nav", r.Id);
                P("@DataOra", c.DataOra == default ? r.DataOra : c.DataOra);
                P("@Modo", c.Modo!.ToUpperInvariant());
                P("@CO", T(c.ComuneOriginale, 120)?.ToUpperInvariant());
                P("@IO", T(c.IndirizzoOriginale, 150)?.ToUpperInvariant());
                P("@NO", T(c.CivicoOriginale, 30)?.ToUpperInvariant());
                P("@CC", T(c.ComuneCorretto, 120)?.ToUpperInvariant());
                P("@IC", T(c.IndirizzoCorretto, 150)?.ToUpperInvariant());
                P("@NC", T(c.CivicoCorretto, 30)?.ToUpperInvariant());
                P("@P", Math.Clamp(c.Punteggio, 0, 100));
                P("@Prop", T(c.Proposte, 500));
                P("@Esito", T(c.Esito, 10)?.ToUpperInvariant());
                await cmd.ExecuteNonQueryAsync(ct);
            }
    }

    /// <summary>Correzioni degli indirizzi nel periodo [da, a), le più recenti prima. modo vuoto = tutte.</summary>
    public List<CorrezioneShop> Correzioni(DateOnly da, DateOnly a, string? modo)
    {
        if (!ConCorrezioni) return new();
        var filtro = modo is not null && Modi.Contains(modo) ? "AND c.Modo = @modo" : "";
        var sql = $"""
            SELECT TOP (1000) c.Id, c.DataOra, c.Modo, c.ComuneOriginale, c.IndirizzoOriginale, c.CivicoOriginale, c.ComuneCorretto,
              c.IndirizzoCorretto, c.CivicoCorretto, c.Punteggio, c.Proposte, c.Esito, n.CodRiv, ISNULL(n.Mobile, 0), ISNULL(n.Ordine, 0)
            FROM dbo.ShopCorrezioniIndirizzo c LEFT JOIN dbo.ShopNavigazione n ON n.Id = c.IdNavigazione
            WHERE c.DataOra >= @da AND c.DataOra < @a {filtro}
            ORDER BY c.DataOra DESC, c.Id DESC
            """;
        using var cn = new SqlConnection(database.Stringa);
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@da", da.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("@a", a.ToDateTime(TimeOnly.MinValue));
        if (filtro != "") cmd.Parameters.AddWithValue("@modo", modo!.ToUpperInvariant());
        using var r = cmd.ExecuteReader();
        string? S(int i) => r.IsDBNull(i) ? null : r.GetString(i);
        var l = new List<CorrezioneShop>();
        while (r.Read())
            l.Add(new CorrezioneShop
            {
                Id = r.GetInt32(0), DataOra = r.GetDateTime(1), Modo = r.GetString(2),
                ComuneOriginale = S(3), IndirizzoOriginale = S(4), CivicoOriginale = S(5),
                ComuneCorretto = S(6), IndirizzoCorretto = S(7), CivicoCorretto = S(8),
                Punteggio = r.GetInt32(9), Proposte = S(10), Esito = S(11), CodRiv = S(12),
                Mobile = Convert.ToBoolean(r.GetValue(13)), Ordine = Convert.ToBoolean(r.GetValue(14)),
            });
        return l;
    }

    /// <summary>Quante prove per modo nel periodo, e quante con copertura OK.</summary>
    public List<(string Modo, int Volte, int Ok)> CorrezioniPerModo(DateOnly da, DateOnly a)
    {
        if (!ConCorrezioni) return new();
        using var cn = new SqlConnection(database.Stringa);
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT Modo, COUNT(*), SUM(CASE WHEN Esito = 'OK' THEN 1 ELSE 0 END)
            FROM dbo.ShopCorrezioniIndirizzo WHERE DataOra >= @da AND DataOra < @a GROUP BY Modo
            """;
        cmd.Parameters.AddWithValue("@da", da.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("@a", a.ToDateTime(TimeOnly.MinValue));
        using var r = cmd.ExecuteReader();
        var l = new List<(string, int, int)>();
        while (r.Read()) l.Add((r.GetString(0), r.GetInt32(1), r.GetInt32(2)));
        return l;
    }

    /// <summary>Ultima riga ricevuta (per mostrare se lo shop sta inviando).</summary>
    public (int Righe, DateTime? UltimaRicevuta, DateTime? UltimoIngresso) Stato()
    {
        if (!Disponibile) return (0, null, null);
        using var cn = new SqlConnection(database.Stringa);
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*), MAX(Ricevuta), MAX(DataOra) FROM dbo.ShopNavigazione";
        using var r = cmd.ExecuteReader();
        r.Read();
        return (r.GetInt32(0), r.IsDBNull(1) ? null : DateTime.SpecifyKind(r.GetDateTime(1), DateTimeKind.Utc), r.IsDBNull(2) ? null : r.GetDateTime(2));
    }

    /// <summary>Passaggi contati nel periodo [da, a), raggruppati per: giorno | codriv | dispositivo | tutto.</summary>
    public List<ConteggioShop> Conta(DateOnly da, DateOnly a, string per)
    {
        if (!Disponibile) return new();
        var chiave = per switch
        {
            "giorno" => "CONVERT(char(10), CAST(DataOra AS date), 23)",
            "codriv" => "ISNULL(CodRiv, '(nessuno)')",
            "dispositivo" => "CASE WHEN Mobile = 1 THEN 'Mobile' ELSE 'Desktop' END",
            _ => "'tutto'",
        };
        var sql = $"""
            SELECT {chiave} AS K, COUNT(*),
              SUM(CASE WHEN CoperturaDaInserire = 1 OR CoperturaInserita = 1 THEN 1 ELSE 0 END),
              SUM(CASE WHEN CoperturaInserita = 1 THEN 1 ELSE 0 END),
              SUM(CASE WHEN CoperturaEsito = 'OK' THEN 1 ELSE 0 END),
              SUM(CASE WHEN PaginaDatiAnagrafici = 1 THEN 1 ELSE 0 END),
              SUM(CASE WHEN DatiAnagrafici = 1 OR SceltaPagamento = 1 THEN 1 ELSE 0 END),
              SUM(CASE WHEN Ordine = 1 THEN 1 ELSE 0 END),
              SUM(CASE WHEN ContrattoFirmato = 1 THEN 1 ELSE 0 END)
            FROM dbo.ShopNavigazione
            WHERE DataOra >= @da AND DataOra < @a
            {(per is "giorno" or "codriv" or "dispositivo" ? $"GROUP BY {chiave}" : "HAVING COUNT(*) > 0")}
            ORDER BY COUNT(*) DESC
            """;
        using var cn = new SqlConnection(database.Stringa);
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@da", da.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("@a", a.ToDateTime(TimeOnly.MinValue));
        using var r = cmd.ExecuteReader();
        var l = new List<ConteggioShop>();
        while (r.Read())
            l.Add(new ConteggioShop
            {
                Chiave = r.GetString(0), Ingressi = r.GetInt32(1), OffertaScelta = r.GetInt32(2), CoperturaVerificata = r.GetInt32(3),
                CoperturaOk = r.GetInt32(4), DatiAnagrafici = r.GetInt32(5), Pagamento = r.GetInt32(6), Ordini = r.GetInt32(7), Firmati = r.GetInt32(8),
            });
        return l;
    }

    /// <summary>Indirizzi verificati nel periodo [da, a) senza esito positivo (non coperti o in anomalia), raggruppati.</summary>
    public List<IndirizzoSenzaEsito> SenzaEsito(DateOnly da, DateOnly a, string? tipo)
    {
        if (!ConIndirizzo) return new();
        var filtro = tipo switch
        {
            "ko" => "AND CoperturaEsito = 'KO'",
            "anomalia" => "AND ISNULL(CoperturaEsito, '') <> 'KO'",
            _ => "",
        };
        var sql = $"""
            SELECT TOP (1000) ISNULL(Comune, ''), Indirizzo, ISNULL(Civico, ''),
              CASE WHEN CoperturaEsito = 'KO' THEN 'Non coperto' ELSE 'Anomalia' END AS Tipo,
              COUNT(*), MAX(DataOra), MAX(CodRiv), MAX(CAST(Mobile AS int))
            FROM dbo.ShopNavigazione
            WHERE DataOra >= @da AND DataOra < @a AND Indirizzo IS NOT NULL AND ISNULL(CoperturaEsito, '') <> 'OK' {filtro}
            GROUP BY ISNULL(Comune, ''), Indirizzo, ISNULL(Civico, ''), CASE WHEN CoperturaEsito = 'KO' THEN 'Non coperto' ELSE 'Anomalia' END
            ORDER BY MAX(DataOra) DESC
            """;
        using var cn = new SqlConnection(database.Stringa);
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@da", da.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("@a", a.ToDateTime(TimeOnly.MinValue));
        using var r = cmd.ExecuteReader();
        var l = new List<IndirizzoSenzaEsito>();
        while (r.Read())
            l.Add(new IndirizzoSenzaEsito
            {
                Comune = r.GetString(0), Indirizzo = r.GetString(1), Civico = r.GetString(2), Tipo = r.GetString(3),
                Volte = r.GetInt32(4), Ultima = r.GetDateTime(5), CodRiv = r.IsDBNull(6) ? null : r.GetString(6), Mobile = r.GetInt32(7) == 1,
            });
        return l;
    }

    /// <summary>Errori più frequenti nel periodo (copertura, dati anagrafici, pagamento).</summary>
    public List<(string Tipo, string Valore, int Volte)> Errori(DateOnly da, DateOnly a)
    {
        if (!Disponibile) return new();
        const string sql = """
            SELECT TOP (40) Tipo, Valore, COUNT(*) FROM (
              SELECT 'Anomalia copertura' AS Tipo, AnomaliaCopertura AS Valore FROM dbo.ShopNavigazione WHERE DataOra >= @da AND DataOra < @a AND AnomaliaCopertura IS NOT NULL AND AnomaliaCopertura <> 'NO'
              UNION ALL SELECT 'Copertura KO', ISNULL(TipoServizio, '') FROM dbo.ShopNavigazione WHERE DataOra >= @da AND DataOra < @a AND CoperturaEsito = 'KO'
              UNION ALL SELECT 'Dati anagrafici', ErroreDatiAnagrafici FROM dbo.ShopNavigazione WHERE DataOra >= @da AND DataOra < @a AND ErroreDatiAnagrafici IS NOT NULL
              UNION ALL SELECT 'Pagamento non valido', PagamentoNonValido FROM dbo.ShopNavigazione WHERE DataOra >= @da AND DataOra < @a AND PagamentoNonValido IS NOT NULL
            ) e GROUP BY Tipo, Valore ORDER BY COUNT(*) DESC
            """;
        using var cn = new SqlConnection(database.Stringa);
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@da", da.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("@a", a.ToDateTime(TimeOnly.MinValue));
        using var r = cmd.ExecuteReader();
        var l = new List<(string, string, int)>();
        while (r.Read()) l.Add((r.GetString(0), r.IsDBNull(1) ? "" : r.GetString(1), r.GetInt32(2)));
        return l;
    }
}

// ---------------------------------------------------------------- log di IIS

/// <summary>Riepilogo di un giorno di log di un sito.</summary>
public sealed class GiornoLog
{
    public DateOnly Giorno { get; init; }
    /// <summary>Pagine viste da persone (GET di pagine con esito 200/304, senza bot).</summary>
    public int Pagine { get; set; }
    /// <summary>Visitatori stimati: indirizzo + browser diversi nel giorno.</summary>
    public int Visitatori { get; set; }
    /// <summary>Ingressi (prima pagina con referer esterno o senza referer) per provenienza.</summary>
    public int DaMotori { get; set; }
    public int DaAltriSiti { get; set; }
    public int Diretti { get; set; }
    public int PagineBot { get; set; }
    /// <summary>Pagine d'ingresso dai motori di ricerca.</summary>
    public Dictionary<string, int> IngressiMotori { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Indirizzi non trovati o in errore: percorso -> (persone, Googlebot, esito).</summary>
    public Dictionary<string, (int Persone, int Google, int Esito)> NonTrovati { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> Referer { get; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed partial class LogIis(IOptionsMonitor<OpzioniPercorso> opzioni, ILogger<LogIis> log)
{
    readonly ConcurrentDictionary<string, (long Lunghezza, DateTime Modificato, List<GiornoLog> Giorni)> _cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Siti con log su questo server (dalla configurazione o dalle cartelle W3SVC*).</summary>
    public List<SitoLog> Siti()
    {
        var o = opzioni.CurrentValue;
        if (o.SitiLog is { Length: > 0 } s) return s.Where(x => Directory.Exists(x.Cartella)).ToList();
        if (!Directory.Exists(o.RadiceLogIis)) return new();
        var nomi = NomiSitiIis();
        try
        {
            return Directory.GetDirectories(o.RadiceLogIis, "W3SVC*")
                .Select(d => { var id = Path.GetFileName(d)[5..]; return new SitoLog { Nome = nomi.TryGetValue(id, out var n) ? n : Path.GetFileName(d), Cartella = d }; })
                .OrderBy(x => x.Nome).ToList();
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException)
        {
            log.LogWarning(e, "Log di IIS non leggibili in {Cartella}", o.RadiceLogIis);
            return new();
        }
    }

    /// <summary>id del sito -> nome, da applicationHost.config (se l'application pool può leggerlo).</summary>
    static Dictionary<string, string> NomiSitiIis()
    {
        var d = new Dictionary<string, string>();
        try
        {
            var f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "inetsrv", "config", "applicationHost.config");
            if (!File.Exists(f)) return d;
            foreach (Match m in SitoIis().Matches(File.ReadAllText(f))) d[m.Groups[2].Value] = m.Groups[1].Value;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException) { }
        return d;
    }

    /// <summary>Giorni (UTC, come i file di IIS) nel periodo [da, a) per i siti indicati (vuoto = tutti), sommati.</summary>
    public List<GiornoLog> Giorni(DateOnly da, DateOnly a, IEnumerable<SitoLog> siti)
    {
        var tutti = new Dictionary<DateOnly, GiornoLog>();
        foreach (var s in siti)
        {
            string[] file;
            try { file = Directory.GetFiles(s.Cartella, "u_ex*.log"); }
            catch (Exception e) when (e is UnauthorizedAccessException or IOException) { log.LogWarning(e, "Log non leggibili: {Cartella}", s.Cartella); continue; }
            foreach (var f in file)
            {
                // u_exAAMMGG.log (anche u_exAAMMGGHH.log se il rinnovo è orario)
                var nome = Path.GetFileNameWithoutExtension(f);
                if (nome.Length < 10 || !DateOnly.TryParseExact(nome.Substring(4, 6), "yyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var g)) continue;
                if (g < da.AddDays(-1) || g >= a.AddDays(1)) continue;
                foreach (var giorno in Leggi(f))
                {
                    if (giorno.Giorno < da || giorno.Giorno >= a) continue;
                    if (!tutti.TryGetValue(giorno.Giorno, out var t)) tutti[giorno.Giorno] = t = new GiornoLog { Giorno = giorno.Giorno };
                    Somma(t, giorno);
                }
            }
        }
        return tutti.Values.OrderBy(x => x.Giorno).ToList();
    }

    static void Somma(GiornoLog t, GiornoLog g)
    {
        t.Pagine += g.Pagine; t.Visitatori += g.Visitatori; t.DaMotori += g.DaMotori; t.DaAltriSiti += g.DaAltriSiti; t.Diretti += g.Diretti; t.PagineBot += g.PagineBot;
        foreach (var (k, v) in g.IngressiMotori) t.IngressiMotori[k] = t.IngressiMotori.GetValueOrDefault(k) + v;
        foreach (var (k, v) in g.Referer) t.Referer[k] = t.Referer.GetValueOrDefault(k) + v;
        foreach (var (k, v) in g.NonTrovati)
        {
            var o = t.NonTrovati.GetValueOrDefault(k);
            t.NonTrovati[k] = (o.Persone + v.Persone, o.Google + v.Google, v.Esito);
        }
    }

    List<GiornoLog> Leggi(string file)
    {
        FileInfo fi;
        try { fi = new FileInfo(file); } catch (Exception) { return new(); }
        if (_cache.TryGetValue(file, out var c) && c.Lunghezza == fi.Length && c.Modificato == fi.LastWriteTimeUtc) return c.Giorni;
        List<GiornoLog> giorni;
        try { giorni = Analizza(file); }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException)
        {
            log.LogWarning(e, "Log non leggibile: {File}", file);
            return c.Giorni ?? new();
        }
        _cache[file] = (fi.Length, fi.LastWriteTimeUtc, giorni);
        return giorni;
    }

    static readonly string[] Motori = ["google.", "bing.", "yahoo.", "duckduckgo.", "ecosia.", "qwant.", "yandex.", "libero.it", "virgilio.it", "chatgpt.com", "perplexity.ai"];

    /// <summary>Legge un file W3C di IIS (campi dalla riga #Fields) e riepiloga per giorno.</summary>
    static List<GiornoLog> Analizza(string file)
    {
        var giorni = new Dictionary<DateOnly, (GiornoLog G, HashSet<string> Visitatori)>();
        var campi = new Dictionary<string, int>();
        using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var sr = new StreamReader(fs, Encoding.UTF8);
        string? riga;
        while ((riga = sr.ReadLine()) != null)
        {
            if (riga.Length == 0) continue;
            if (riga[0] == '#')
            {
                if (riga.StartsWith("#Fields:", StringComparison.Ordinal))
                {
                    campi.Clear();
                    var nomi = riga[8..].Trim().Split(' ');
                    for (var i = 0; i < nomi.Length; i++) campi[nomi[i]] = i;
                }
                continue;
            }
            var p = riga.Split(' ');
            string C(string n) => campi.TryGetValue(n, out var i) && i < p.Length ? p[i] : "-";
            if (!DateOnly.TryParseExact(C("date"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var giorno)) continue;
            var metodo = C("cs-method");
            if (metodo != "GET" && metodo != "HEAD") continue;
            var percorso = C("cs-uri-stem");
            if (!int.TryParse(C("sc-status"), out var esito)) continue;
            if (!Pagina(percorso)) continue;
            var ua = C("cs(User-Agent)");
            var bot = Bot(ua);
            var google = ua.Contains("Googlebot", StringComparison.OrdinalIgnoreCase);

            if (!giorni.TryGetValue(giorno, out var g)) giorni[giorno] = g = (new GiornoLog { Giorno = giorno }, new HashSet<string>());
            var gl = g.G;

            if (esito == 404 || esito == 410 || esito >= 500)
            {
                var k = percorso.Length > 300 ? percorso[..300] : percorso;
                var o = gl.NonTrovati.GetValueOrDefault(k);
                if (gl.NonTrovati.Count < 5000 || gl.NonTrovati.ContainsKey(k))
                    gl.NonTrovati[k] = (o.Persone + (bot ? 0 : 1), o.Google + (google ? 1 : 0), esito);
                continue;
            }
            if (esito != 200 && esito != 304) continue;
            if (metodo != "GET") continue;
            if (bot) { gl.PagineBot++; continue; }

            gl.Pagine++;
            var visitatore = C("c-ip") + "|" + ua;
            var nuovo = g.Visitatori.Add(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(visitatore)))[..16]);

            // provenienza: si conta solo la prima pagina del visitatore nel giorno
            if (!nuovo) continue;
            var referer = C("cs(Referer)");
            var host = referer == "-" ? "" : (Uri.TryCreate(referer, UriKind.Absolute, out var u) ? u.Host.ToLowerInvariant() : "");
            if (host.StartsWith("www.")) host = host[4..];
            if (host == "") gl.Diretti++;
            else if (Motori.Any(m => host.Contains(m)))
            {
                gl.DaMotori++;
                var k = percorso.Length > 200 ? percorso[..200] : percorso;
                gl.IngressiMotori[k] = gl.IngressiMotori.GetValueOrDefault(k) + 1;
                gl.Referer[host] = gl.Referer.GetValueOrDefault(host) + 1;
            }
            else if (host.EndsWith("beactive.it") || host.EndsWith("beactive.vip")) gl.Diretti++; // ritorno dal sito stesso o dallo shop
            else
            {
                gl.DaAltriSiti++;
                gl.Referer[host] = gl.Referer.GetValueOrDefault(host) + 1;
            }
        }
        foreach (var (g, v) in giorni.Values) g.Visitatori = v.Count;
        return giorni.Values.Select(x => x.G).OrderBy(x => x.Giorno).ToList();
    }

    /// <summary>Solo pagine: niente file statici, back office, API.</summary>
    static bool Pagina(string percorso)
    {
        if (percorso.StartsWith("/admin", StringComparison.OrdinalIgnoreCase) || percorso.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
            || percorso.StartsWith("/assets/", StringComparison.OrdinalIgnoreCase)) return false;
        var ext = Path.GetExtension(percorso).ToLowerInvariant();
        return ext is "" or ".html" or ".htm" or ".asp" or ".aspx" or ".php" or ".pdf";
    }

    static bool Bot(string ua) => ua == "-" || BotUa().IsMatch(ua);

    /// <summary>Richieste automatiche che non sono pagine del vecchio sito: scansioni di bot in cerca di falle
    /// (WordPress, PHP, .git/.env, pannelli di debug, proxy) e file che i browser chiedono da soli (/.well-known/...).
    /// Nella scheda Pagine perse vanno a parte: non si reindirizzano.</summary>
    public static bool RichiestaAutomatica(string percorso) => Scansione().IsMatch(percorso);

    [GeneratedRegex(@"^/(.*\.php$|.*(wp-|wordpress|xmlrpc)|(.*/)?\.|.*%2e|(actuator|_profiler|_ignition|configprops|rails|rest/api|proxy|ipfs|curl|_next|app/etc|cgi-bin|manage|management|backend)(/|$)|(env|debug|_debug|__debug__|health|healthz|metrics|status|graphql|server-status|server-info|backup|bk|bc|old|new|main|wp|home|login|signin|redirect|nonexistent[^/]*)/?$)", RegexOptions.IgnoreCase)]
    private static partial Regex Scansione();

    [GeneratedRegex(@"bot|crawl|spider|slurp|facebookexternalhit|preview|monitor|curl|python|wget|headless|java/|go-http|okhttp|lighthouse|pingdom|uptime|scan|httpclient|axios|node-fetch|semrush|ahrefs|dataprovider", RegexOptions.IgnoreCase)]
    private static partial Regex BotUa();

    [GeneratedRegex("<site\\s+name=\"([^\"]+)\"\\s+id=\"(\\d+)\"", RegexOptions.IgnoreCase)]
    private static partial Regex SitoIis();
}
