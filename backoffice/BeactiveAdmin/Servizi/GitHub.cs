using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Servizi;

/// <summary>Una modifica da salvare: contenuto nuovo del file, oppure null per eliminarlo.</summary>
public sealed record FileDaSalvare(string Percorso, byte[]? Contenuto);

public sealed record VoceAlbero(string Percorso, string Sha);

public sealed record StatoPubblicazione(string Stato, string? Esito, DateTime? Inizio, string? Url, string? Commit);

/// <summary>Lettura e scrittura del repository del sito tramite l'API di GitHub.
/// Ogni salvataggio è un commit sul ramo principale, che avvia la pubblicazione automatica.</summary>
public sealed class GitHub
{
    readonly HttpClient _http;
    readonly Opzioni _o;

    public GitHub(HttpClient http, IOptions<Opzioni> opzioni)
    {
        _o = opzioni.Value;
        _http = http;
        _http.BaseAddress = new Uri(_o.ApiGitHub.TrimEnd('/') + "/");
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("BeactiveBackOffice/1.0 (+https://www.beactive.it)");
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        _http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        if (!string.IsNullOrWhiteSpace(_o.TokenGitHub))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _o.TokenGitHub);
        _http.Timeout = TimeSpan.FromSeconds(60);
    }

    public bool Configurato => !string.IsNullOrWhiteSpace(_o.TokenGitHub);

    string R(string percorso) => $"repos/{_o.Repo}/{percorso}";

    async Task<JsonNode> Get(string url, CancellationToken ct)
    {
        using var r = await _http.GetAsync(url, ct);
        await Controlla(r, ct);
        return JsonNode.Parse(await r.Content.ReadAsStringAsync(ct))!;
    }

    async Task<JsonNode> Invia(HttpMethod metodo, string url, object corpo, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(metodo, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(corpo), Encoding.UTF8, "application/json"),
        };
        using var r = await _http.SendAsync(req, ct);
        await Controlla(r, ct);
        return JsonNode.Parse(await r.Content.ReadAsStringAsync(ct))!;
    }

    static async Task Controlla(HttpResponseMessage r, CancellationToken ct)
    {
        if (r.IsSuccessStatusCode) return;
        var testo = await r.Content.ReadAsStringAsync(ct);
        var msg = r.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Il token GitHub non è valido o è scaduto.",
            HttpStatusCode.Forbidden => "Il token GitHub non ha i permessi necessari (o limite di richieste raggiunto).",
            HttpStatusCode.NotFound => "Repository o file non trovato su GitHub.",
            HttpStatusCode.UnprocessableEntity or HttpStatusCode.Conflict => "Il sito è stato modificato nel frattempo: riprova.",
            _ => $"Errore GitHub {(int)r.StatusCode}.",
        };
        throw new ErroreGitHub(msg, r.StatusCode, testo.Length > 300 ? testo[..300] : testo);
    }

    /// <summary>File del ramo sotto una cartella (con lo sha di ogni file) e sha dell'albero.</summary>
    public async Task<(string ShaCommit, List<VoceAlbero> File)> Elenca(string cartella, CancellationToken ct = default)
    {
        var rif = await Get(R($"git/ref/heads/{_o.Ramo}"), ct);
        var shaCommit = rif["object"]!["sha"]!.GetValue<string>();
        var commit = await Get(R($"git/commits/{shaCommit}"), ct);
        var albero = await Get(R($"git/trees/{commit["tree"]!["sha"]!.GetValue<string>()}?recursive=1"), ct);
        var pref = cartella.TrimEnd('/') + "/";
        var file = albero["tree"]!.AsArray()
            .Where(n => n!["type"]!.GetValue<string>() == "blob" && n["path"]!.GetValue<string>().StartsWith(pref, StringComparison.Ordinal))
            .Select(n => new VoceAlbero(n!["path"]!.GetValue<string>(), n["sha"]!.GetValue<string>()))
            .ToList();
        return (shaCommit, file);
    }

    public async Task<byte[]> LeggiBlob(string sha, CancellationToken ct = default)
    {
        var b = await Get(R($"git/blobs/{sha}"), ct);
        return Convert.FromBase64String(b["content"]!.GetValue<string>().Replace("\n", ""));
    }

    /// <summary>Salva più file in un solo commit sul ramo. Riprova se nel frattempo il ramo è avanzato.</summary>
    public async Task<string> Commit(IReadOnlyList<FileDaSalvare> file, string messaggio, string autore, CancellationToken ct = default)
    {
        for (var tentativo = 1; ; tentativo++)
        {
            var rif = await Get(R($"git/ref/heads/{_o.Ramo}"), ct);
            var padre = rif["object"]!["sha"]!.GetValue<string>();
            var commitPadre = await Get(R($"git/commits/{padre}"), ct);
            var alberoBase = commitPadre["tree"]!["sha"]!.GetValue<string>();

            var voci = new List<object>();
            foreach (var f in file)
            {
                if (f.Contenuto is null)
                {
                    voci.Add(new Dictionary<string, object?> { ["path"] = f.Percorso, ["mode"] = "100644", ["type"] = "blob", ["sha"] = null });
                    continue;
                }
                var blob = await Invia(HttpMethod.Post, R("git/blobs"), new { content = Convert.ToBase64String(f.Contenuto), encoding = "base64" }, ct);
                voci.Add(new { path = f.Percorso, mode = "100644", type = "blob", sha = blob["sha"]!.GetValue<string>() });
            }
            var albero = await Invia(HttpMethod.Post, R("git/trees"), new { base_tree = alberoBase, tree = voci }, ct);
            var ora = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            var commit = await Invia(HttpMethod.Post, R("git/commits"), new
            {
                message = messaggio,
                tree = albero["sha"]!.GetValue<string>(),
                parents = new[] { padre },
                author = new { name = autore, email = _o.EmailCommit, date = ora },
            }, ct);
            var sha = commit["sha"]!.GetValue<string>();
            try
            {
                await Invia(HttpMethod.Patch, R($"git/refs/heads/{_o.Ramo}"), new { sha, force = false }, ct);
                return sha;
            }
            catch (ErroreGitHub e) when (e.Codice == HttpStatusCode.UnprocessableEntity && tentativo < 3)
            {
                await Task.Delay(800 * tentativo, ct); // il ramo è avanzato: si rifà il commit sopra l'ultimo
            }
        }
    }

    /// <summary>Ultima pubblicazione automatica (workflow di deploy) sul ramo.</summary>
    public async Task<StatoPubblicazione?> UltimaPubblicazione(CancellationToken ct = default)
    {
        var j = await Get(R($"actions/runs?branch={_o.Ramo}&per_page=1&event=push"), ct);
        var run = j["workflow_runs"]?.AsArray().FirstOrDefault();
        if (run is null) return null;
        return new StatoPubblicazione(
            run["status"]?.GetValue<string>() ?? "",
            run["conclusion"]?.GetValue<string>(),
            run["run_started_at"]?.GetValue<DateTime>(),
            run["html_url"]?.GetValue<string>(),
            run["head_sha"]?.GetValue<string>());
    }
}

public sealed class ErroreGitHub(string messaggio, HttpStatusCode codice, string dettaglio) : Exception(messaggio)
{
    public HttpStatusCode Codice { get; } = codice;
    public string Dettaglio { get; } = dettaglio;
}
