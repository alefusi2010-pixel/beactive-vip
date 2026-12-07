using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Servizi;

/// <summary>Impostazioni del proxy indirizzi (autocomplete della verifica copertura).</summary>
public sealed class OpzioniIndirizzi
{
    /// <summary>Servizio di copertura: api/Comune, api/Indirizzo, api/Civico.</summary>
    public string Api { get; set; } = "https://copertura.beactive.it/api/";
    public int TimeoutSecondi { get; set; } = 10;
    /// <summary>Per quanto tenere in memoria una risposta (gli stradari cambiano raramente).</summary>
    public int CacheMinuti { get; set; } = 360;
}

/// <summary>Autocomplete di comune, via e civico per il modulo "Verifica copertura" del sito.
/// Il browser chiama /api/indirizzo/{comuni,vie,civici} del portale; qui si gira la richiesta a copertura.beactive.it
/// (così non serve il CORS sul servizio) e si restituisce un elenco di stringhe, senza altri campi.</summary>
public sealed partial class Indirizzi
{
    public const int MaxRisultati = 50;
    const int MaxLunghezza = 80;

    readonly HttpClient _http;
    readonly IMemoryCache _cache;
    readonly ILogger<Indirizzi> _log;
    readonly OpzioniIndirizzi _o;

    public Indirizzi(HttpClient http, IMemoryCache cache, IOptions<OpzioniIndirizzi> o, ILogger<Indirizzi> log)
    {
        _http = http; _cache = cache; _log = log; _o = o.Value;
        _http.Timeout = TimeSpan.FromSeconds(Math.Clamp(_o.TimeoutSecondi, 2, 30));
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    }

    /// <summary>Testo dell'utente pulito e in maiuscolo, come lo vuole il servizio; null se non valido.</summary>
    public static string? Pulisci(string? s, int minimo)
    {
        if (s is null) return null;
        s = Spazi().Replace(s, " ").Trim();
        if (s.Length < minimo || s.Length > MaxLunghezza || !Ammessi().IsMatch(s)) return null;
        return s.ToUpperInvariant();
    }

    public Task<List<string>?> Comuni(string comune, CancellationToken ct) =>
        Cerca($"Comune?type=json&comune={E(comune)}", "comune", ct);

    public Task<List<string>?> Vie(string comune, string via, CancellationToken ct) =>
        Cerca($"Indirizzo?type=json&comune={E(comune)}&indirizzo={E(via)}", "indirizzo", ct);

    public Task<List<string>?> Civici(string comune, string via, string civico, CancellationToken ct) =>
        Cerca($"Civico?type=json&comune={E(comune)}&indirizzo={E(via)}&civico={E(civico)}", "civico", ct);

    static string E(string s) => Uri.EscapeDataString(s);

    /// <summary>Esito della verifica al civico: le risposte di api/Copertura e api/CoperturaFibraVera così come arrivano
    /// (le legge copertura.js). Null se api/Copertura non risponde; FibraVera è facoltativa.</summary>
    public async Task<object?> Copertura(string comune, string via, string civico, CancellationToken ct)
    {
        var qs = $"type=json&comune={E(comune)}&indirizzo={E(via)}&civico={E(civico)}";
        var a = Grezzo("Copertura/?" + qs, ct);
        var b = Grezzo("CoperturaFibraVera?" + qs, ct);
        var cop = await a;
        if (cop is null) return null;
        return new { copertura = cop, fibraVera = await b };
    }

    /// <summary>Risposta JSON del servizio senza modifiche, in cache per 30 minuti.</summary>
    async Task<System.Text.Json.Nodes.JsonNode?> Grezzo(string percorso, CancellationToken ct)
    {
        var chiave = "grezzo:" + percorso;
        if (_cache.TryGetValue(chiave, out System.Text.Json.Nodes.JsonNode? salvato)) return salvato?.DeepClone();
        try
        {
            using var r = await _http.GetAsync(_o.Api.TrimEnd('/') + "/" + percorso, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!r.IsSuccessStatusCode)
            {
                _log.LogWarning("Servizio copertura: HTTP {Stato} per {Percorso}", (int)r.StatusCode, percorso);
                return null;
            }
            await using var flusso = await r.Content.ReadAsStreamAsync(ct);
            var nodo = await System.Text.Json.Nodes.JsonNode.ParseAsync(flusso, cancellationToken: ct);
            if (nodo is null) return null;
            _cache.Set(chiave, nodo, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30), Size = 1 });
            return nodo.DeepClone();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Servizio copertura non raggiungibile ({Percorso})", percorso);
            return null;
        }
    }

    /// <summary>Elenco dei valori del campo indicato, senza doppioni; null se il servizio non risponde.</summary>
    async Task<List<string>?> Cerca(string percorso, string campo, CancellationToken ct)
    {
        if (_cache.TryGetValue(percorso, out List<string>? salvato)) return salvato;
        var url = _o.Api.TrimEnd('/') + "/" + percorso;
        try
        {
            using var r = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!r.IsSuccessStatusCode)
            {
                _log.LogWarning("Servizio indirizzi: HTTP {Stato} per {Percorso}", (int)r.StatusCode, percorso);
                return null;
            }
            await using var flusso = await r.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(flusso, cancellationToken: ct);
            var elenco = Estrai(doc.RootElement, campo);
            _cache.Set(percorso, elenco, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(Math.Max(1, _o.CacheMinuti)),
                Size = 1
            });
            return elenco;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Servizio indirizzi non raggiungibile ({Percorso})", percorso);
            return null;
        }
    }

    /// <summary>Accetta sia un array di oggetti ({ "comune": "ROMA", ... }) sia un array di stringhe.</summary>
    internal static List<string> Estrai(JsonElement radice, string campo)
    {
        var fuori = new List<string>();
        var visti = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (radice.ValueKind != JsonValueKind.Array) return fuori;
        foreach (var el in radice.EnumerateArray())
        {
            string? v = el.ValueKind switch
            {
                JsonValueKind.String => el.GetString(),
                JsonValueKind.Object => Campo(el, campo),
                _ => null
            };
            v = v?.Trim();
            if (string.IsNullOrEmpty(v) || !visti.Add(v)) continue;
            fuori.Add(v);
            if (fuori.Count >= MaxRisultati) break;
        }
        return fuori;
    }

    static string? Campo(JsonElement o, string nome)
    {
        foreach (var p in o.EnumerateObject())
            if (p.Name.Equals(nome, StringComparison.OrdinalIgnoreCase))
                return p.Value.ValueKind switch
                {
                    JsonValueKind.String => p.Value.GetString(),
                    JsonValueKind.Number => p.Value.GetRawText(),
                    _ => null
                };
        return null;
    }

    [GeneratedRegex(@"\s+")] private static partial Regex Spazi();
    // lettere (anche accentate), cifre, spazio e la punteggiatura degli stradari: ' . , - / ( ) °
    [GeneratedRegex(@"^[\p{L}\p{M}0-9 '’.,\-/()°]+$")] private static partial Regex Ammessi();
}
