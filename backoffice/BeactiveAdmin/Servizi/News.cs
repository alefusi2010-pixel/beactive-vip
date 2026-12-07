using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace BeactiveAdmin.Servizi;

public sealed record Categoria(string Id, string Nome);

/// <summary>Una news: riga della tabella dbo.News con la scheda completa in JSON (colonna Dati).
/// Si tiene l'oggetto completo per non perdere i campi che il back office non modifica.</summary>
public sealed class News
{
    public required JsonObject Dati { get; init; }

    string S(string k) => Dati[k] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";
    public string Categoria => S("categoria");
    public string Slug => S("slug");
    public string Titolo => S("titolo");
    public string Sottotitolo => S("sottotitolo");
    public string TitoloSeo => S("titoloSeo");
    public string Descrizione => S("descrizione");
    public string Data => S("data");
    public string Immagine => S("immagine");
    public string ImmagineAlt => S("immagineAlt");
    public string TitoloElenco => S("titoloElenco");
    public string Corpo => S("corpo");
    public string Stato => S("stato") == "bozza" ? "bozza" : "pubblicata";
    public string ModificataDa => S("modificataDa");
    public string Modificata => S("modificata");
    public bool Importata => Dati["importata"] is JsonValue v && v.TryGetValue<bool>(out var b) && b;
    public string Chiave => $"{Categoria}/{Slug}";
    public string Url => $"/news/{Categoria}/{Slug}/";
}

/// <summary>News, categorie e impostazioni nel database BeactiveVIP (SQL Server), tenute in memoria:
/// si rileggono solo dopo un salvataggio dal back office.</summary>
public sealed class ArchivioNews(Database db, ILogger<ArchivioNews> log)
{
    readonly SemaphoreSlim _sem = new(1, 1);
    List<News>? _news;
    List<Categoria> _categorie = new();
    readonly Dictionary<string, JsonNode> _impostazioni = new();

    public static readonly JsonSerializerOptions JsonScrittura = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public async Task<(IReadOnlyList<News> News, IReadOnlyList<Categoria> Categorie)> Leggi(bool forza = false, CancellationToken ct = default)
    {
        await _sem.WaitAsync(ct);
        try
        {
            if (forza || _news == null) await Carica(ct);
            return (_news!, _categorie);
        }
        finally { _sem.Release(); }
    }

    /// <summary>Impostazione in JSON (categorie, indice, archivio); null se manca.</summary>
    public async Task<JsonNode?> Impostazione(string nome, CancellationToken ct = default)
    {
        await Leggi(false, ct);
        return _impostazioni.TryGetValue(nome, out var n) ? n.DeepClone() : null;
    }

    async Task Carica(CancellationToken ct)
    {
        var news = new List<News>();
        await using var cn = await db.Apri(ct);
        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = "SELECT Dati FROM dbo.News";
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) news.Add(new News { Dati = JsonNode.Parse(r.GetString(0))!.AsObject() });
        }
        _impostazioni.Clear();
        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = "SELECT Nome, Dati FROM dbo.NewsImpostazioni";
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) _impostazioni[r.GetString(0)] = JsonNode.Parse(r.GetString(1))!;
        }
        _categorie = _impostazioni.TryGetValue("categorie", out var c)
            ? c.AsArray().Select(x => new Categoria(x!["id"]!.GetValue<string>(), x["nome"]!.GetValue<string>())).ToList()
            : new();
        _news = news;
        log.LogInformation("News lette dal database: {N}", news.Count);
    }

    public void Invalida() => _news = null;

    /// <summary>Salva (o sposta, se è cambiata la chiave) una news in un'unica transazione.</summary>
    public async Task Salva(JsonObject dati, string? chiavePrecedente, string utente, CancellationToken ct = default)
    {
        var n = new News { Dati = dati };
        await using var cn = await db.Apri(ct);
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync(ct);
        if (chiavePrecedente != null && chiavePrecedente != n.Chiave)
        {
            var parti = chiavePrecedente.Split('/', 2);
            await Esegui(cn, tx, "DELETE FROM dbo.News WHERE Categoria = @c AND Slug = @s", ct, ("@c", parti[0]), ("@s", parti[1]));
        }
        await Esegui(cn, tx, """
            MERGE dbo.News WITH (HOLDLOCK) AS t
            USING (SELECT @c AS Categoria, @s AS Slug) AS s ON t.Categoria = s.Categoria AND t.Slug = s.Slug
            WHEN MATCHED THEN UPDATE SET Titolo = @t, Stato = @st, Data = @d, Dati = @j, Modificata = SYSUTCDATETIME(), ModificataDa = @u
            WHEN NOT MATCHED THEN INSERT (Categoria, Slug, Titolo, Stato, Data, Dati, ModificataDa) VALUES (@c, @s, @t, @st, @d, @j, @u);
            """, ct, ("@c", n.Categoria), ("@s", n.Slug), ("@t", Tronca(n.Titolo, 250)), ("@st", n.Stato),
            ("@d", n.Data.Length == 10 ? n.Data : null), ("@j", dati.ToJsonString(JsonScrittura)), ("@u", utente));
        await tx.CommitAsync(ct);
        Invalida();
    }

    public async Task Elimina(string chiave, CancellationToken ct = default)
    {
        var parti = chiave.Split('/', 2);
        await using var cn = await db.Apri(ct);
        await Esegui(cn, null, "DELETE FROM dbo.News WHERE Categoria = @c AND Slug = @s", ct, ("@c", parti[0]), ("@s", parti[1]));
        Invalida();
    }

    public async Task SalvaImpostazione(string nome, JsonNode dati, CancellationToken ct = default)
    {
        await using var cn = await db.Apri(ct);
        await Esegui(cn, null, """
            MERGE dbo.NewsImpostazioni WITH (HOLDLOCK) AS t USING (SELECT @n AS Nome) AS s ON t.Nome = s.Nome
            WHEN MATCHED THEN UPDATE SET Dati = @j, Modificata = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (Nome, Dati) VALUES (@n, @j);
            """, ct, ("@n", nome), ("@j", dati.ToJsonString(JsonScrittura)));
        Invalida();
    }

    public async Task<int> Conta(CancellationToken ct = default)
    {
        await using var cn = await db.Apri(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM dbo.News";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    // --- immagini caricate (servite come /img_news/<nome>)
    public async Task SalvaImmagine(string nome, byte[] contenuto, string utente, CancellationToken ct = default)
    {
        await using var cn = await db.Apri(ct);
        await Esegui(cn, null, "IF NOT EXISTS (SELECT 1 FROM dbo.NewsImmagini WHERE Nome = @n) INSERT dbo.NewsImmagini (Nome, Contenuto, CreataDa) VALUES (@n, @b, @u)",
            ct, ("@n", nome), ("@b", contenuto), ("@u", utente));
    }

    public async Task<List<(string Nome, byte[] Contenuto)>> Immagini(CancellationToken ct = default)
    {
        var l = new List<(string, byte[])>();
        await using var cn = await db.Apri(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT Nome, Contenuto FROM dbo.NewsImmagini";
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) l.Add((r.GetString(0), (byte[])r.GetValue(1)));
        return l;
    }

    static string Tronca(string s, int max) => s.Length <= max ? s : s[..max];

    static async Task Esegui(SqlConnection cn, SqlTransaction? tx, string sql, CancellationToken ct, params (string Nome, object? Valore)[] par)
    {
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        if (tx != null) cmd.Transaction = tx;
        foreach (var (nome, valore) in par) cmd.Parameters.AddWithValue(nome, valore ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}

/// <summary>Connessione al database BeactiveVIP (stringa ConnectionStrings:BeactiveVIP, accesso integrato dell'app pool).</summary>
public sealed class Database(IConfiguration cfg)
{
    public string? Stringa => cfg.GetConnectionString("BeactiveVIP");
    public bool Configurato => !string.IsNullOrWhiteSpace(Stringa);

    public async Task<SqlConnection> Apri(CancellationToken ct = default)
    {
        if (!Configurato) throw new InvalidOperationException("Manca la stringa di connessione ConnectionStrings:BeactiveVIP.");
        var cn = new SqlConnection(Stringa);
        await cn.OpenAsync(ct);
        return cn;
    }
}

public static partial class Slug
{
    /// <summary>Slug nello stile degli URL attuali: parole con l'iniziale originale separate da trattini,
    /// senza accenti e punteggiatura (es. "Quando arriva la fibra a casa mia?" → Quando-arriva-la-fibra-a-casa-mia).</summary>
    public static string DaTitolo(string titolo)
    {
        var norm = (titolo ?? "").Replace("’", "").Replace("'", "").Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in norm)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) && c < 128 ? c : ' ');
        }
        var s = Spazi().Replace(sb.ToString().Trim(), "-");
        return s.Length > 90 ? s[..90].TrimEnd('-') : s;
    }

    public static bool Valido(string slug) => Regola().IsMatch(slug ?? "");

    [GeneratedRegex(@"\s+")] private static partial Regex Spazi();
    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9,\-]{2,99}$")] private static partial Regex Regola();
}
