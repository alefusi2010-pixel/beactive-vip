using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace BeactiveAdmin.Servizi;

public sealed record Categoria(string Id, string Nome);

/// <summary>Una news come file JSON in contenuti/news/&lt;categoria&gt;/&lt;slug&gt;.json.
/// Si tiene l'oggetto completo per non perdere i campi che il back office non modifica.</summary>
public sealed class News
{
    public required JsonObject Dati { get; init; }
    public string? Sha { get; init; }

    string S(string k) => Dati[k]?.GetValue<string>() ?? "";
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
    public bool Importata => Dati["importata"]?.GetValue<bool>() == true;
    public string Percorso => $"contenuti/news/{Categoria}/{Slug}.json";
    public string Url => $"/news/{Categoria}/{Slug}/";
}

/// <summary>Elenco delle news del sito, letto da GitHub e tenuto in memoria (si aggiorna solo ciò che cambia).</summary>
public sealed class ArchivioNews(GitHub gh, ILogger<ArchivioNews> log)
{
    public const string Cartella = "contenuti/news";
    readonly SemaphoreSlim _sem = new(1, 1);
    Dictionary<string, News> _news = new();
    List<Categoria> _categorie = new();
    string? _shaCommit;
    DateTime _letto = DateTime.MinValue;

    public static readonly JsonSerializerOptions JsonScrittura = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public async Task<(IReadOnlyList<News> News, IReadOnlyList<Categoria> Categorie)> Leggi(bool forza = false, CancellationToken ct = default)
    {
        await _sem.WaitAsync(ct);
        try
        {
            if (forza || DateTime.UtcNow - _letto > TimeSpan.FromSeconds(20))
            {
                var (sha, file) = await gh.Elenca(Cartella, ct);
                if (sha != _shaCommit)
                {
                    var nuovo = new Dictionary<string, News>();
                    var daLeggere = new List<VoceAlbero>();
                    foreach (var f in file.Where(f => f.Percorso.EndsWith(".json") && f.Percorso.Count(c => c == '/') == 3))
                    {
                        if (_news.TryGetValue(f.Percorso, out var n) && n.Sha == f.Sha) nuovo[f.Percorso] = n;
                        else daLeggere.Add(f);
                    }
                    foreach (var gruppo in daLeggere.Chunk(8))
                    {
                        var letti = await Task.WhenAll(gruppo.Select(async f =>
                        {
                            var json = JsonNode.Parse(await gh.LeggiBlob(f.Sha, ct))!.AsObject();
                            return new News { Dati = json, Sha = f.Sha };
                        }));
                        foreach (var (f, n) in gruppo.Zip(letti)) nuovo[f.Percorso] = n;
                    }
                    var cat = file.FirstOrDefault(f => f.Percorso == $"{Cartella}/_categorie.json");
                    if (cat != null)
                    {
                        var arr = JsonNode.Parse(await gh.LeggiBlob(cat.Sha, ct))!.AsArray();
                        _categorie = arr.Select(c => new Categoria(c!["id"]!.GetValue<string>(), c["nome"]!.GetValue<string>())).ToList();
                    }
                    _news = nuovo;
                    _shaCommit = sha;
                    log.LogInformation("News lette da GitHub: {N} ({L} file aggiornati)", nuovo.Count, daLeggere.Count);
                }
                _letto = DateTime.UtcNow;
            }
            return (_news.Values.ToList(), _categorie);
        }
        finally { _sem.Release(); }
    }

    public void Invalida() => _letto = DateTime.MinValue;

    public static byte[] Serializza(JsonObject dati) =>
        Encoding.UTF8.GetBytes(dati.ToJsonString(JsonScrittura) + "\n");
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
