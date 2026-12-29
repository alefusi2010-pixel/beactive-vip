using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace BeactiveAdmin.Servizi;

/// <summary>Comportamento dei visitatori di www.beactive.it (back office → Visite).
/// Statistiche di prima parte equiparate ai cookie tecnici (assets/consenso.js): tutte le visite con un codice casuale della
/// sola visita; con il consenso alle statistiche anche il codice del browser che riconosce le visite successive.
/// Niente IP, niente testi digitati. Le scelte sul banner sono solo conteggi.</summary>
public sealed partial class Visite(Database database, ILogger<Visite> log)
{
    public const int GiorniConservati = 395;
    static readonly string[] Tipi = ["pagina", "scroll", "tempo", "clic", "copertura", "shop", "bea", "indietro",
        // dallo shop (shop.beactive.it, Scripts/traccia-shop.js), con lo stesso codice visita passato dal sito (?bv=)
        "shop-passo", "shop-tempo", "shop-campo", "shop-errore"];

    /// <summary>Passi dello shop, nell'ordine (Valore di "shop-passo").</summary>
    public static readonly string[] PassiShop = ["", "Offerte", "Indirizzo", "Esito copertura", "Dati personali", "Migrazione", "Pagamento", "Riepilogo", "Ordine fatto"];
    public const int PassoOrdine = 8;
    public static string PassoShop(int? n) => n is > 0 and < 9 ? PassiShop[n.Value] : "";
    static readonly string[] Scelte = ["mostrato", "accetta", "rifiuta", "personalizza"];

    bool? _ok;
    DateTime _controllo;

    public bool Disponibile
    {
        get
        {
            if (_ok == true) return true;
            if (_ok == false && DateTime.UtcNow < _controllo) return false;
            _controllo = DateTime.UtcNow.AddMinutes(5);
            if (!database.Configurato) return (_ok = false).Value;
            try
            {
                using var cn = new SqlConnection(database.Stringa);
                cn.Open();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = "SELECT CASE WHEN OBJECT_ID(N'dbo.VisiteSessioni', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.VisiteEventi', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.VisiteConsensi', N'U') IS NOT NULL THEN 1 ELSE 0 END";
                _ok = (int)cmd.ExecuteScalar()! == 1;
                if (_ok == false) log.LogWarning("Tabelle delle visite assenti: lanciare database/beactive-vip.sql");
            }
            catch (SqlException e) { log.LogWarning(e, "Database non raggiungibile per le visite"); _ok = false; }
            return _ok.Value;
        }
    }

    // ---------- raccolta ----------

    public sealed record EventoIn(string? T, long? O, string? P, string? D, int? X);
    public sealed record MetaIn(string? Ref, string? Ing, string? Us, string? Um, string? Uc, string? Cr, bool? G, int? W);
    public sealed record LottoIn(string? S, string? V, MetaIn? M, List<EventoIn>? E);

    /// <summary>Salva un lotto di eventi di una sessione. false = lotto non valido (scartato).</summary>
    public async Task<bool> Registra(LottoIn l, string? userAgent, CancellationToken ct)
    {
        if (!Disponibile) return false;
        if (!Id(l.S) || !Id(l.V) || l.E is not { Count: > 0 and <= 60 }) return false;
        if (Bot(userAgent)) return true; // accettato ma non salvato

        var ora = DateTime.UtcNow;
        var eventi = new List<(DateTime Ora, string Tipo, string? Pagina, string? Det, int? Val)>();
        foreach (var e in l.E)
        {
            var tipo = (e.T ?? "").ToLowerInvariant();
            if (!Tipi.Contains(tipo)) continue;
            var quando = e.O is { } ms && ms > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(Math.Clamp(ms, 0, 253402300799000)).UtcDateTime : ora;
            if (quando > ora.AddMinutes(2) || quando < ora.AddHours(-6)) quando = ora;
            int? val = e.X is { } x ? Math.Clamp(x, 0, tipo is "tempo" or "shop-tempo" ? 7200 : 100000) : null;
            eventi.Add((quando, tipo, Percorso(e.P), Pulisci(e.D, 300), val));
        }
        if (eventi.Count == 0) return false;

        var m = l.M;
        var primo = eventi.Min(e => e.Ora);
        var ultimo = eventi.Max(e => e.Ora);
        int Conta(string t) => eventi.Count(e => e.Tipo == t);
        var copertura = eventi.LastOrDefault(e => e.Tipo == "copertura").Det;
        var scroll = eventi.Where(e => e.Tipo is "scroll" or "tempo").Select(e => e.Tipo == "scroll" ? e.Val ?? 0 : 0).DefaultIfEmpty(0).Max();
        var attivi = eventi.Where(e => e.Tipo == "tempo").Sum(e => e.Val ?? 0);
        var (disp, browser) = Dispositivo(userAgent, m?.W);

        try
        {
            await using var cn = await database.Apri(ct);
            await using var tx = (SqlTransaction)await cn.BeginTransactionAsync(ct);
            // Una visita non attraversa i giorni: se la scheda resta aperta (o lo shop riusa il codice) e gli eventi arrivano
            // in un giorno diverso da quello d'inizio, vanno in una visita nuova di quel giorno (codice + "-aaMMgg").
            var giorno = DateOnly.FromDateTime(Locale(primo));
            var sid = l.S!;
            await using (var cmd = cn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT Giorno FROM dbo.VisiteSessioni WITH (UPDLOCK, HOLDLOCK) WHERE Sessione = @s";
                cmd.Parameters.AddWithValue("@s", sid);
                if (await cmd.ExecuteScalarAsync(ct) is DateTime g && DateOnly.FromDateTime(g) != giorno)
                    sid = CodiceDelGiorno(sid, giorno);
            }
            var ingresso = Percorso(m?.Ing) ?? (sid != l.S ? eventi.FirstOrDefault(e => e.Tipo == "pagina").Pagina : null);
            await using (var cmd = cn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = """
                    UPDATE dbo.VisiteSessioni WITH (UPDLOCK, HOLDLOCK) SET
                      Fine = CASE WHEN @fine > Fine THEN @fine ELSE Fine END,
                      Inizio = CASE WHEN @inizio < Inizio THEN @inizio ELSE Inizio END,
                      Pagine = Pagine + @pagine, Verifiche = Verifiche + @verifiche, Shop = Shop + @shop, Bea = Bea + @bea,
                      Indietro = Indietro + @indietro, SecondiAttivi = SecondiAttivi + @attivi,
                      ScrollMax = CASE WHEN @scroll > ScrollMax THEN @scroll ELSE ScrollMax END,
                      Copertura = COALESCE(@copertura, Copertura),
                      -- lotto dello shop arrivato prima di quello del sito: i dati d'ingresso si completano dopo
                      Ingresso = COALESCE(Ingresso, @ingresso), Referrer = COALESCE(Referrer, @ref), Sorgente = COALESCE(Sorgente, @sorgente),
                      Mezzo = COALESCE(Mezzo, @mezzo), Campagna = COALESCE(Campagna, @campagna), CodRiv = COALESCE(CodRiv, @codriv),
                      Gclid = CASE WHEN @gclid = 1 THEN 1 ELSE Gclid END
                    WHERE Sessione = @s;
                    IF @@ROWCOUNT = 0
                      INSERT dbo.VisiteSessioni (Sessione, Visitatore, Giorno, Inizio, Fine, Pagine, Ingresso, Referrer, Sorgente, Mezzo, Campagna, CodRiv, Gclid,
                        Dispositivo, Browser, Copertura, Verifiche, Shop, Bea, Indietro, ScrollMax, SecondiAttivi)
                      VALUES (@s, @v, @giorno, @inizio, @fine, @pagine, @ingresso, @ref, @sorgente, @mezzo, @campagna, @codriv, @gclid,
                        @disp, @browser, @copertura, @verifiche, @shop, @bea, @indietro, @scroll, @attivi);
                    """;
                void P(string n, object? v) { var p = cmd.Parameters.AddWithValue(n, v ?? DBNull.Value); if (v is string) p.SqlDbType = System.Data.SqlDbType.NVarChar; }
                P("@s", sid); P("@v", l.V); P("@giorno", giorno.ToDateTime(TimeOnly.MinValue));
                P("@inizio", primo); P("@fine", ultimo);
                P("@pagine", Conta("pagina")); P("@verifiche", Conta("copertura")); P("@shop", Conta("shop")); P("@bea", Conta("bea"));
                P("@indietro", Conta("indietro")); P("@attivi", attivi); P("@scroll", scroll); P("@copertura", copertura);
                P("@ingresso", ingresso); P("@ref", Host(m?.Ref)); P("@sorgente", Pulisci(m?.Us, 100)); P("@mezzo", Pulisci(m?.Um, 60));
                P("@campagna", Pulisci(m?.Uc, 150)); P("@codriv", Pulisci(m?.Cr, 40)); P("@gclid", m?.G == true);
                P("@disp", disp); P("@browser", browser);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            foreach (var e in eventi)
            {
                await using var cmd = cn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT dbo.VisiteEventi (Sessione, Ora, Tipo, Pagina, Dettaglio, Valore) VALUES (@s, @o, @t, @p, @d, @x)";
                cmd.Parameters.AddWithValue("@s", sid);
                cmd.Parameters.AddWithValue("@o", e.Ora);
                cmd.Parameters.AddWithValue("@t", e.Tipo);
                cmd.Parameters.AddWithValue("@p", (object?)e.Pagina ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@d", (object?)e.Det ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@x", (object?)e.Val ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
            return true;
        }
        catch (SqlException e) { log.LogWarning(e, "Visite: lotto non salvato"); return false; }
    }

    /// <summary>Cancella una visita con tutti i suoi eventi (per esempio un ordine di prova). true = cancellata.</summary>
    public async Task<bool> Elimina(string id, CancellationToken ct)
    {
        if (!Disponibile || !Id(id)) return false;
        await using var cn = await database.Apri(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM dbo.VisiteEventi WHERE Sessione = @s; DELETE FROM dbo.VisiteSessioni WHERE Sessione = @s;";
        cmd.Parameters.AddWithValue("@s", id);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    /// <summary>Conteggio anonimo delle scelte sul banner (nessun identificativo).</summary>
    public async Task Consenso(string? scelta, string? userAgent, CancellationToken ct)
    {
        scelta = (scelta ?? "").ToLowerInvariant();
        if (!Scelte.Contains(scelta) || !Disponibile || Bot(userAgent)) return; // i crawler (Googlebot ecc.) vedono il banner ma non contano
        try
        {
            await using var cn = await database.Apri(ct);
            await using var cmd = cn.CreateCommand();
            cmd.CommandText = """
                UPDATE dbo.VisiteConsensi WITH (UPDLOCK, HOLDLOCK) SET Numero = Numero + 1 WHERE Giorno = @g AND Scelta = @s;
                IF @@ROWCOUNT = 0 INSERT dbo.VisiteConsensi (Giorno, Scelta, Numero) VALUES (@g, @s, 1);
                """;
            cmd.Parameters.AddWithValue("@g", DateOnly.FromDateTime(Locale(DateTime.UtcNow)).ToDateTime(TimeOnly.MinValue));
            cmd.Parameters.AddWithValue("@s", scelta);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException e) { log.LogWarning(e, "Visite: consenso non contato"); }
    }

    /// <summary>Codice della visita per un giorno diverso da quello d'inizio: al massimo 24 caratteri.</summary>
    static string CodiceDelGiorno(string sessione, DateOnly giorno)
    {
        var baseId = sessione.Length > 17 ? sessione[..17] : sessione;
        return $"{baseId}-{giorno:yyMMdd}";
    }

    /// <summary>Visite registrate prima della correzione con eventi di giorni diversi da quello d'inizio (scheda rimasta aperta,
    /// codice riusato dallo shop): gli eventi degli altri giorni passano a una visita di quel giorno e i totali si ricalcolano.</summary>
    public async Task SeparaGiorni(CancellationToken ct)
    {
        if (!Disponibile) return;
        await using var cn = await database.Apri(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandTimeout = 300;
        cmd.CommandText = """
            SET XACT_ABORT ON;
            BEGIN TRAN;
            SELECT e.Id, e.Sessione, g.G,
                   LEFT(e.Sessione, 17) + '-' + RIGHT(CONVERT(char(8), g.G, 112), 6) AS Nuova
            INTO #sposta
            FROM dbo.VisiteEventi e
            JOIN dbo.VisiteSessioni s ON s.Sessione = e.Sessione
            CROSS APPLY (SELECT CAST(CAST(e.Ora AS datetimeoffset) AT TIME ZONE 'W. Europe Standard Time' AS date) AS G) g
            WHERE g.G <> s.Giorno;

            IF EXISTS (SELECT 1 FROM #sposta)
            BEGIN
              INSERT dbo.VisiteSessioni (Sessione, Visitatore, Giorno, Inizio, Fine, Dispositivo, Browser)
              SELECT n.Nuova, MIN(s.Visitatore), n.G, MIN(e.Ora), MAX(e.Ora), MIN(s.Dispositivo), MIN(s.Browser)
              FROM #sposta n JOIN dbo.VisiteEventi e ON e.Id = n.Id JOIN dbo.VisiteSessioni s ON s.Sessione = n.Sessione
              WHERE NOT EXISTS (SELECT 1 FROM dbo.VisiteSessioni x WHERE x.Sessione = n.Nuova)
              GROUP BY n.Nuova, n.G;

              UPDATE e SET Sessione = n.Nuova FROM dbo.VisiteEventi e JOIN #sposta n ON n.Id = e.Id;

              ;WITH coinvolte AS (SELECT Sessione FROM #sposta UNION SELECT Nuova FROM #sposta),
              tot AS (
                SELECT e.Sessione, MIN(e.Ora) AS I, MAX(e.Ora) AS F,
                  SUM(CASE WHEN e.Tipo = 'pagina' THEN 1 ELSE 0 END) AS P, SUM(CASE WHEN e.Tipo = 'copertura' THEN 1 ELSE 0 END) AS V,
                  SUM(CASE WHEN e.Tipo = 'shop' THEN 1 ELSE 0 END) AS Sh, SUM(CASE WHEN e.Tipo = 'bea' THEN 1 ELSE 0 END) AS B,
                  SUM(CASE WHEN e.Tipo = 'indietro' THEN 1 ELSE 0 END) AS Ind, COALESCE(SUM(CASE WHEN e.Tipo = 'tempo' THEN e.Valore END), 0) AS T,
                  COALESCE(MAX(CASE WHEN e.Tipo = 'scroll' THEN e.Valore END), 0) AS Sc
                FROM dbo.VisiteEventi e WHERE e.Sessione IN (SELECT Sessione FROM coinvolte) GROUP BY e.Sessione)
              UPDATE s SET Inizio = t.I, Fine = t.F, Pagine = t.P, Verifiche = t.V, Shop = t.Sh, Bea = t.B, Indietro = t.Ind,
                SecondiAttivi = t.T, ScrollMax = t.Sc,
                Copertura = (SELECT TOP (1) c.Dettaglio FROM dbo.VisiteEventi c WHERE c.Sessione = s.Sessione AND c.Tipo = 'copertura' ORDER BY c.Ora DESC),
                Ingresso = COALESCE(s.Ingresso, (SELECT TOP (1) c.Pagina FROM dbo.VisiteEventi c WHERE c.Sessione = s.Sessione AND c.Tipo = 'pagina' ORDER BY c.Ora))
              FROM dbo.VisiteSessioni s JOIN tot t ON t.Sessione = s.Sessione;
            END
            COMMIT;
            SELECT COUNT(*) FROM #sposta;
            """;
        var spostati = (int)(await cmd.ExecuteScalarAsync(ct) ?? 0);
        if (spostati > 0) log.LogInformation("Visite: {N} eventi spostati nella visita del loro giorno", spostati);
    }

    /// <summary>Cancella i dati più vecchi di <see cref="GiorniConservati"/> giorni.</summary>
    public async Task Pulizia(CancellationToken ct)
    {
        if (!Disponibile) return;
        await using var cn = await database.Apri(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandTimeout = 300;
        cmd.CommandText = """
            DECLARE @limite datetime2(0) = DATEADD(day, -@giorni, SYSUTCDATETIME());
            DELETE TOP (50000) FROM dbo.VisiteEventi WHERE Ora < @limite;
            DELETE FROM dbo.VisiteSessioni WHERE Fine < @limite;
            DELETE FROM dbo.VisiteConsensi WHERE Giorno < CAST(@limite AS date);
            """;
        cmd.Parameters.AddWithValue("@giorni", GiorniConservati);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    // ---------- lettura per il back office ----------

    public sealed record GiornoVisite(DateOnly Giorno, int Sessioni, int Visitatori, int Verifiche, int Shop);
    public sealed record Consensi(int Mostrato, int Accetta, int Rifiuta, int Personalizza);
    public sealed record Sessione(string Id, string Visitatore, DateTime Inizio, DateTime Fine, int Pagine, string? Ingresso, string? Referrer,
        string? Sorgente, string? Mezzo, string? Campagna, string? CodRiv, bool Gclid, string? Dispositivo, string? Browser, string? Copertura,
        int Verifiche, int Shop, int Bea, int Indietro, int ScrollMax, int SecondiAttivi, int VisitePrecedenti, int ShopPasso, int ShopSecondi)
    {
        /// <summary>true = la visita è arrivata nello shop (shop.beactive.it), non solo un clic verso lo shop.</summary>
        public bool NelloShop => ShopPasso > 0;
        public bool Ordine => ShopPasso >= PassoOrdine;
        public TimeSpan Durata => Fine - Inizio;
        /// <summary>false = visitatore senza consenso alle statistiche: codice della sola visita, non riconoscibile nelle visite successive.</summary>
        public bool Riconoscibile => !Visitatore.EndsWith("-a", StringComparison.Ordinal);
        public string Origine => FonteMezzo(Sorgente, Mezzo, Referrer, Gclid);
    }

    /// <summary>Fonte / mezzo della visita, come in Analytics: parametri utm; altrimenti gclid = google / cpc;
    /// altrimenti il sito di provenienza (motori di ricerca = organic, social = social, altri = referral); altrimenti (direct) / (none).</summary>
    public static string FonteMezzo(string? sorgente, string? mezzo, string? referrer, bool gclid)
    {
        if (mezzo is { Length: > 0 } || sorgente is { Length: > 0 }) return $"{sorgente ?? "?"} / {mezzo ?? "?"}";
        if (gclid) return "google / cpc";
        if (referrer is not { Length: > 0 } r) return "(direct) / (none)";
        var h = r.ToLowerInvariant();
        foreach (var (motore, chiave) in Motori) if (h.Contains(chiave, StringComparison.Ordinal)) return $"{motore} / organic";
        foreach (var (social, chiave) in Social) if (h.Contains(chiave, StringComparison.Ordinal)) return $"{social} / social";
        return $"{(h.StartsWith("www.", StringComparison.Ordinal) ? h[4..] : h)} / referral";
    }
    static readonly (string, string)[] Motori = [("google", "google."), ("bing", "bing."), ("yahoo", "yahoo."), ("duckduckgo", "duckduckgo."),
        ("ecosia", "ecosia."), ("yandex", "yandex."), ("qwant", "qwant."), ("chatgpt", "chatgpt."), ("perplexity", "perplexity.")];
    static readonly (string, string)[] Social = [("facebook", "facebook."), ("instagram", "instagram."), ("linkedin", "linkedin."),
        ("tiktok", "tiktok."), ("youtube", "youtube."), ("x", "t.co"), ("whatsapp", "whatsapp.")];

    /// <summary>Visite per fonte / mezzo in un intervallo di giorni, con quante hanno verificato la copertura e cliccato verso lo shop.</summary>
    public sealed record Origine(string FonteMezzo, int Visite, int Verifiche, int Shop)
    {
        /// <summary>Gruppo del mezzo, per il colore nel grafico.</summary>
        public string Gruppo => FonteMezzo.Split(" / ").LastOrDefault() switch
        {
            "cpc" or "ppc" or "paid" or "paidsearch" => "a pagamento",
            "organic" => "ricerca organica",
            "referral" => "altri siti",
            "social" or "social-network" or "paid-social" => "social",
            "(none)" => "diretto",
            "email" or "newsletter" => "email",
            _ => "altro",
        };
    }
    public List<Origine> Origini(DateOnly da, DateOnly a)
    {
        if (!Disponibile) return [];
        var righe = Leggi("""
            SELECT Sorgente, Mezzo, Referrer, Gclid, COUNT(*), COALESCE(SUM(CASE WHEN Verifiche > 0 THEN 1 ELSE 0 END), 0), COALESCE(SUM(CASE WHEN Shop > 0 THEN 1 ELSE 0 END), 0)
            FROM dbo.VisiteSessioni WHERE Giorno BETWEEN @da AND @a
            GROUP BY Sorgente, Mezzo, Referrer, Gclid
            """, [("@da", da.ToDateTime(TimeOnly.MinValue)), ("@a", a.ToDateTime(TimeOnly.MinValue))],
            r => (Fm: FonteMezzo(r.IsDBNull(0) ? null : r.GetString(0), r.IsDBNull(1) ? null : r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2), r.GetBoolean(3)),
                  V: r.GetInt32(4), C: r.GetInt32(5), S: r.GetInt32(6)));
        return righe.GroupBy(x => x.Fm).Select(g => new Origine(g.Key, g.Sum(x => x.V), g.Sum(x => x.C), g.Sum(x => x.S)))
            .OrderByDescending(o => o.Visite).ThenBy(o => o.FonteMezzo, StringComparer.Ordinal).ToList();
    }
    public sealed record Evento(DateTime Ora, string Tipo, string? Pagina, string? Dettaglio, int? Valore);

    public List<GiornoVisite> Giorni(int quanti = 120) => !Disponibile ? [] : Leggi($"""
        SELECT TOP ({quanti}) Giorno, COUNT(*), COUNT(DISTINCT Visitatore), SUM(CASE WHEN Verifiche > 0 THEN 1 ELSE 0 END), SUM(CASE WHEN Shop > 0 THEN 1 ELSE 0 END)
        FROM dbo.VisiteSessioni GROUP BY Giorno ORDER BY Giorno DESC
        """, [], r => new GiornoVisite(DateOnly.FromDateTime(r.GetDateTime(0)), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4)));

    public Consensi ConsensiGiorno(DateOnly g)
    {
        if (!Disponibile) return new(0, 0, 0, 0);
        var d = Leggi("SELECT Scelta, Numero FROM dbo.VisiteConsensi WHERE Giorno = @g", [("@g", g.ToDateTime(TimeOnly.MinValue))],
            r => (r.GetString(0), r.GetInt32(1))).ToDictionary(x => x.Item1, x => x.Item2);
        int N(string k) => d.TryGetValue(k, out var n) ? n : 0;
        return new(N("mostrato"), N("accetta"), N("rifiuta"), N("personalizza"));
    }

    const string ColonneSessione = """
        s.Sessione, s.Visitatore, s.Inizio, s.Fine, s.Pagine, s.Ingresso, s.Referrer, s.Sorgente, s.Mezzo, s.Campagna, s.CodRiv, s.Gclid,
        s.Dispositivo, s.Browser, s.Copertura, s.Verifiche, s.Shop, s.Bea, s.Indietro, s.ScrollMax, s.SecondiAttivi,
        (SELECT COUNT(*) FROM dbo.VisiteSessioni p WHERE p.Visitatore = s.Visitatore AND p.Inizio < s.Inizio)
        """;

    // Passo e tempo dello shop con una ricerca per visita: va bene per poche visite (dettaglio), non per un giorno intero
    const string ColonneShop = """
        COALESCE((SELECT MAX(Valore) FROM dbo.VisiteEventi e WHERE e.Sessione = s.Sessione AND e.Tipo = 'shop-passo'), 0),
        COALESCE((SELECT SUM(Valore) FROM dbo.VisiteEventi e WHERE e.Sessione = s.Sessione AND e.Tipo = 'shop-tempo'), 0)
        """;

    static Sessione RigaSessione(SqlDataReader r)
    {
        string? S(int i) => r.IsDBNull(i) ? null : r.GetString(i);
        return new(r.GetString(0), r.GetString(1), r.GetDateTime(2), r.GetDateTime(3), r.GetInt32(4), S(5), S(6), S(7), S(8), S(9), S(10), r.GetBoolean(11),
            S(12), S(13), S(14), r.GetInt32(15), r.GetInt32(16), r.GetInt32(17), r.GetInt32(18), r.GetInt32(19), r.GetInt32(20), r.GetInt32(21),
            r.GetInt32(22), r.GetInt32(23));
    }

    /// <summary>Visite del giorno. Passo e tempo dello shop si sommano una volta sola per tutto il giorno: calcolati visita per
    /// visita SQL Server rileggeva migliaia di volte gli eventi, e la pagina rallentava a ogni giorno di dati in più.
    /// Nessun limite di righe: grafico e riquadri si calcolano da qui, e un tetto taglierebbe le prime ore dei giorni affollati.</summary>
    public List<Sessione> SessioniGiorno(DateOnly g) => !Disponibile ? [] : Leggi($"""
        WITH shop AS (
          SELECT e.Sessione, MAX(CASE WHEN e.Tipo = 'shop-passo' THEN e.Valore END) AS Passo, SUM(CASE WHEN e.Tipo = 'shop-tempo' THEN e.Valore END) AS Secondi
          FROM dbo.VisiteEventi e JOIN dbo.VisiteSessioni x ON x.Sessione = e.Sessione
          WHERE x.Giorno = @g AND e.Tipo IN ('shop-passo', 'shop-tempo')
          GROUP BY e.Sessione)
        SELECT {ColonneSessione}, COALESCE(shop.Passo, 0), COALESCE(shop.Secondi, 0)
        FROM dbo.VisiteSessioni s LEFT JOIN shop ON shop.Sessione = s.Sessione
        WHERE s.Giorno = @g ORDER BY s.Inizio DESC
        """, [("@g", g.ToDateTime(TimeOnly.MinValue))], RigaSessione);

    public Sessione? Leggi(string id) => !Disponibile || !Id(id) ? null : Leggi($"""
        SELECT {ColonneSessione}, {ColonneShop} FROM dbo.VisiteSessioni s WHERE s.Sessione = @s
        """, [("@s", id)], RigaSessione).FirstOrDefault();

    public List<Sessione> AltreSessioni(string visitatore, string esclusa) => !Disponibile || !Id(visitatore) ? [] : Leggi($"""
        SELECT TOP (30) {ColonneSessione}, {ColonneShop} FROM dbo.VisiteSessioni s WHERE s.Visitatore = @v AND s.Sessione <> @s ORDER BY s.Inizio DESC
        """, [("@v", visitatore), ("@s", esclusa)], RigaSessione);

    public List<Evento> Eventi(string id) => !Disponibile || !Id(id) ? [] : Leggi("""
        SELECT TOP (3000) Ora, Tipo, Pagina, Dettaglio, Valore FROM dbo.VisiteEventi WHERE Sessione = @s ORDER BY Ora, Id
        """, [("@s", id)], r => new Evento(r.GetDateTime(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2),
            r.IsDBNull(3) ? null : r.GetString(3), r.IsDBNull(4) ? null : r.GetInt32(4)));

    /// <summary>Tutte le pagine viste nel giorno, dalla più vista, con tempo medio e scroll medio.</summary>
    public List<(string Pagina, int Viste, int SecondiMedi, int ScrollMedio)> PagineGiorno(DateOnly g) => !Disponibile ? [] : Leggi("""
        SELECT e.Pagina, SUM(CASE WHEN e.Tipo = 'pagina' THEN 1 ELSE 0 END),
          COALESCE(AVG(CASE WHEN e.Tipo = 'tempo' THEN e.Valore END), 0), COALESCE(AVG(CASE WHEN e.Tipo = 'tempo' THEN TRY_CAST(e.Dettaglio AS int) END), 0)
        FROM dbo.VisiteEventi e JOIN dbo.VisiteSessioni s ON s.Sessione = e.Sessione
        WHERE s.Giorno = @g AND e.Pagina IS NOT NULL AND e.Tipo IN ('pagina', 'tempo')
        GROUP BY e.Pagina ORDER BY 2 DESC, e.Pagina
        """, [("@g", g.ToDateTime(TimeOnly.MinValue))], r => (r.GetString(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3)));

    /// <summary>Shop nel giorno, passo per passo: visite arrivate fin lì (passo massimo raggiunto) e tempo medio passato nel passo.</summary>
    public List<(int Passo, int Visite, int SecondiMedi)> ShopGiorno(DateOnly g) => !Disponibile ? [] : Leggi("""
        SELECT e.Valore, COUNT(DISTINCT e.Sessione),
          COALESCE((SELECT AVG(t.Sec) FROM (SELECT SUM(te.Valore) AS Sec FROM dbo.VisiteEventi te JOIN dbo.VisiteSessioni ts ON ts.Sessione = te.Sessione
             WHERE ts.Giorno = @g AND te.Tipo = 'shop-tempo' AND TRY_CAST(LEFT(te.Dettaglio, 1) AS int) = e.Valore GROUP BY te.Sessione) t), 0)
        FROM dbo.VisiteEventi e JOIN dbo.VisiteSessioni s ON s.Sessione = e.Sessione
        WHERE s.Giorno = @g AND e.Tipo = 'shop-passo' AND e.Valore BETWEEN 1 AND 8
        GROUP BY e.Valore ORDER BY e.Valore
        """, [("@g", g.ToDateTime(TimeOnly.MinValue))], r => (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2)));

    /// <summary>Visita ferma al riepilogo dello shop (passo 7, senza ordine) con le scelte fatte fin lì.</summary>
    public sealed record FermaRiepilogo(string Sessione, DateTime Ora, string Dispositivo, string Browser, int Indietro, string Offerta, string Tecnologia, string Numero, string Connettivita, string Pagamento);

    static readonly string[] OfferteFiberEvolution = ["Base", "Full", "IperFiber", "IperFiber Mobile"];

    /// <summary>Per le visite indicate (quelle con passo massimo 7): offerta, tecnologia della copertura, risposta a «numero da mantenere»
    /// e «connettività da migrare» e metodo di pagamento, ricostruiti dagli eventi dello shop. Le risposte valgono come ultima scelta fatta;
    /// per Base, Full, IperFiber e IperFiber Mobile lo shop parte da «No» su entrambe le domande, quindi senza un clic resta quella.</summary>
    public List<FermaRiepilogo> FermeAlRiepilogo(IEnumerable<Sessione> sessioni)
    {
        var elenco = sessioni.ToList();
        if (!Disponibile || elenco.Count == 0) return [];
        var ids = elenco.Select(x => x.Id).Where(Id).Take(500).ToList();
        if (ids.Count == 0) return [];
        var par = ids.Select((id, i) => ("@s" + i, (object?)id)).ToArray();
        var eventi = Leggi($"""
            SELECT Sessione, Tipo, Dettaglio, Valore FROM dbo.VisiteEventi
            WHERE Sessione IN ({string.Join(",", par.Select(p => p.Item1))}) AND Tipo IN ('shop-passo', 'shop-campo', 'shop-scelte')
            ORDER BY Sessione, Ora, Id
            """, par, r => (Sessione: r.GetString(0), Tipo: r.GetString(1), Dettaglio: r.IsDBNull(2) ? "" : r.GetString(2), Valore: r.IsDBNull(3) ? (int?)null : r.GetInt32(3)))
            .GroupBy(e => e.Sessione).ToDictionary(g => g.Key, g => g.ToList());
        var fuori = new List<FermaRiepilogo>();
        foreach (var se in elenco)
        {
            if (!eventi.TryGetValue(se.Id, out var ev)) ev = [];
            string offerta = "", tecnologia = "", pagamento = "", numero = "", conn = "";
            foreach (var e in ev)
            {
                foreach (var parte in e.Dettaglio.Split(" \u00b7 ", StringSplitOptions.TrimEntries))
                {
                    if (parte.StartsWith("tecnologia ", StringComparison.OrdinalIgnoreCase)) tecnologia = parte[11..];
                    else if (parte.StartsWith("pagamento ", StringComparison.OrdinalIgnoreCase)) pagamento = parte[10..];
                    else if (parte.StartsWith("numero da mantenere: ", StringComparison.OrdinalIgnoreCase)) numero = parte[21..];
                    else if (parte.StartsWith("connettività da migrare: ", StringComparison.OrdinalIgnoreCase)) conn = parte[25..];
                }
                if (e.Tipo == "shop-passo" && e.Valore >= 3)
                {
                    var p = e.Dettaglio.Split(" \u00b7 ", StringSplitOptions.TrimEntries);
                    if (p.Length > 1 && !p[1].StartsWith("pagamento ") && !p[1].StartsWith("tecnologia ")) offerta = p[1];
                }
                if (e.Tipo == "shop-campo")
                {
                    if (e.Dettaglio.StartsWith("DomandaMigNumeroTelefono = ")) numero = e.Dettaglio.EndsWith("= 1") ? "Sì" : "No";
                    else if (e.Dettaglio.StartsWith("DomandaMigConnettivita = ")) conn = e.Dettaglio.EndsWith("= 1") ? "Sì" : "No";
                }
            }
            var predefinito = OfferteFiberEvolution.Contains(offerta) ? "No (predefinito)" : "non risposto";
            fuori.Add(new(se.Id, se.Inizio, se.Dispositivo is { Length: > 0 } d ? d : "–", se.Browser ?? "", se.Indietro, offerta == "" ? "–" : offerta, tecnologia == "" ? "non registrata" : tecnologia,
                numero == "" ? predefinito : numero, conn == "" ? predefinito : conn, pagamento == "" ? "–" : pagamento));
        }
        return fuori;
    }

    /// <summary>Errori mostrati nello shop nel giorno (messaggi, mai dati del cliente).</summary>
    public List<(string Errore, int Volte, int Visite)> ErroriShopGiorno(DateOnly g) => !Disponibile ? [] : Leggi("""
        SELECT TOP (20) e.Dettaglio, COUNT(*), COUNT(DISTINCT e.Sessione)
        FROM dbo.VisiteEventi e JOIN dbo.VisiteSessioni s ON s.Sessione = e.Sessione
        WHERE s.Giorno = @g AND e.Tipo = 'shop-errore' AND e.Dettaglio IS NOT NULL
        GROUP BY e.Dettaglio ORDER BY 2 DESC
        """, [("@g", g.ToDateTime(TimeOnly.MinValue))], r => (r.GetString(0), r.GetInt32(1), r.GetInt32(2)));

    List<T> Leggi<T>(string sql, (string Nome, object? Valore)[] par, Func<SqlDataReader, T> riga)
    {
        try
        {
            using var cn = new SqlConnection(database.Stringa);
            cn.Open();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = sql;
            foreach (var (n, v) in par)
            {
                var p = cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
                // i codici di visita e visitatore sono colonne varchar: con un parametro nvarchar l'indice può non essere usato
                if (v is string) { p.SqlDbType = System.Data.SqlDbType.VarChar; p.Size = 24; }
            }
            using var r = cmd.ExecuteReader();
            var l = new List<T>();
            while (r.Read()) l.Add(riga(r));
            return l;
        }
        catch (SqlException e) { log.LogWarning(e, "Visite: lettura non riuscita"); return []; }
    }

    // ---------- utilità ----------

    static bool Id(string? s) => s is { Length: >= 10 and <= 24 } && IdRe().IsMatch(s);

    static string? Pulisci(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = Spazi().Replace(s, " ").Trim();
        s = Email().Replace(s, "[email]");
        s = Numeri().Replace(s, "[numero]");
        return s.Length > max ? s[..max] : s;
    }

    /// <summary>Solo il percorso della pagina, senza parametri (tranne il nome dei parametri utm/gclid, non i valori).</summary>
    static string? Percorso(string? p)
    {
        if (string.IsNullOrWhiteSpace(p)) return null;
        p = p.Trim();
        if (Uri.TryCreate(p, UriKind.Absolute, out var u) && u.Scheme.StartsWith("http"))
            p = (u.Host.Equals("www.beactive.it", StringComparison.OrdinalIgnoreCase) || u.Host.Equals("beactive.it", StringComparison.OrdinalIgnoreCase) ? "" : u.Host) + u.AbsolutePath;
        var q = p.IndexOf('?');
        if (q >= 0) p = p[..q];
        var h = p.IndexOf('#');
        if (h >= 0) p = p[..h];
        return Pulisci(p, 300);
    }

    static string? Host(string? r)
    {
        if (string.IsNullOrWhiteSpace(r) || !Uri.TryCreate(r, UriKind.Absolute, out var u)) return null;
        var h = u.Host.ToLowerInvariant();
        return h.EndsWith("beactive.it") && (h == "www.beactive.it" || h == "beactive.it") ? null : Pulisci(h, 150);
    }

    static bool Bot(string? ua) => string.IsNullOrEmpty(ua) || BotRe().IsMatch(ua);

    static (string, string) Dispositivo(string? ua, int? larghezza)
    {
        ua ??= "";
        var disp = ua.Contains("iPad") || ua.Contains("Tablet") ? "tablet"
            : ua.Contains("Mobi") || ua.Contains("Android") || larghezza is < 768 ? "smartphone" : "computer";
        var b = ua.Contains("Edg/") ? "Edge" : ua.Contains("OPR/") ? "Opera" : ua.Contains("SamsungBrowser") ? "Samsung Internet"
            : ua.Contains("Firefox/") ? "Firefox" : ua.Contains("CriOS") || ua.Contains("Chrome/") ? "Chrome" : ua.Contains("Safari/") ? "Safari" : "altro";
        var so = ua.Contains("iPhone") || ua.Contains("iPad") ? "iOS" : ua.Contains("Android") ? "Android" : ua.Contains("Windows") ? "Windows"
            : ua.Contains("Mac OS") ? "macOS" : ua.Contains("Linux") ? "Linux" : "";
        return (disp, so.Length > 0 ? $"{b} · {so}" : b);
    }

    static readonly TimeZoneInfo Roma = Fuso();
    static TimeZoneInfo Fuso()
    {
        foreach (var id in new[] { "Europe/Rome", "W. Europe Standard Time" })
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch (TimeZoneNotFoundException) { }
        return TimeZoneInfo.Utc;
    }
    public static DateTime Locale(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Roma);

    [GeneratedRegex("^[A-Za-z0-9_-]+$")] private static partial Regex IdRe();
    [GeneratedRegex(@"\s+")] private static partial Regex Spazi();
    [GeneratedRegex(@"[^\s@]+@[^\s@]+\.[a-z]{2,}", RegexOptions.IgnoreCase)] private static partial Regex Email();
    [GeneratedRegex(@"\d[\d\s.\-]{5,}\d")] private static partial Regex Numeri();
    [GeneratedRegex(@"bot|crawl|spider|slurp|headless|lighthouse|preview|facebookexternalhit|bingpreview|python|curl|wget", RegexOptions.IgnoreCase)] private static partial Regex BotRe();
}

/// <summary>Una volta al giorno cancella i dati delle visite più vecchi di 13 mesi.</summary>
public sealed class PuliziaVisite(Visite visite, ILogger<PuliziaVisite> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await Task.Delay(TimeSpan.FromMinutes(5), stop);
        while (!stop.IsCancellationRequested)
        {
            try { await visite.SeparaGiorni(stop); }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "Separazione delle visite per giorno non riuscita"); }
            try { await visite.Pulizia(stop); }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "Pulizia visite non riuscita"); }
            await Task.Delay(TimeSpan.FromHours(24), stop);
        }
    }
}
