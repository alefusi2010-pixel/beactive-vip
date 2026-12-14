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

    // Il servizio copertura.beactive.it scarta le richieste contemporanee (risponde subito con un errore): mentre si digita
    // il browser ne manda diverse insieme. Le richieste partono quindi una alla volta (per processo) e, se falliscono, si riprovano.
    static readonly SemaphoreSlim Coda = new(1, 1);
    const int Tentativi = 3;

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

    /// <summary>Esito della verifica al civico: la risposta di api/Copertura così come arriva (la leggono copertura.js e
    /// l'assistente). Null se il servizio non risponde. La "fibra vera" (CoperturaFibraVera) per Beactive non si usa.</summary>
    public async Task<object?> Copertura(string comune, string via, string civico, CancellationToken ct)
    {
        var qs = $"type=json&comune={E(comune)}&indirizzo={E(via)}&civico={E(civico)}";
        var a = Grezzo("Copertura/?" + qs, ct);
        var cop = await a;
        if (cop is null) return null;
        return new { copertura = cop };
    }

    /// <summary>Risposta JSON del servizio senza modifiche, in cache per 30 minuti.</summary>
    async Task<System.Text.Json.Nodes.JsonNode?> Grezzo(string percorso, CancellationToken ct)
    {
        var chiave = "grezzo:" + percorso;
        if (_cache.TryGetValue(chiave, out System.Text.Json.Nodes.JsonNode? salvato)) return salvato?.DeepClone();
        var nodo = await Chiama(percorso, "copertura", async flusso => await System.Text.Json.Nodes.JsonNode.ParseAsync(flusso, cancellationToken: ct),
            () => _cache.TryGetValue(chiave, out System.Text.Json.Nodes.JsonNode? n) ? n : null, ct);
        if (nodo is null) return null;
        _cache.Set(chiave, nodo, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30), Size = 1 });
        return nodo.DeepClone();
    }

    /// <summary>Chiamata al servizio, una alla volta, con fino a <see cref="Tentativi"/> tentativi. <paramref name="giaPronto"/> si
    /// controlla dopo l'attesa in coda: se nel frattempo la stessa richiesta è stata servita a un altro utente si usa quella.</summary>
    async Task<T?> Chiama<T>(string percorso, string cosa, Func<Stream, Task<T?>> leggi, Func<T?> giaPronto, CancellationToken ct) where T : class
    {
        var url = _o.Api.TrimEnd('/') + "/" + percorso;
        await Coda.WaitAsync(ct);
        try
        {
            if (giaPronto() is { } pronto) return pronto;
            for (var i = 1; i <= Tentativi; i++)
            {
                try
                {
                    using var r = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
                    if (r.IsSuccessStatusCode)
                    {
                        await using var flusso = await r.Content.ReadAsStreamAsync(ct);
                        return await leggi(flusso);
                    }
                    _log.LogWarning("Servizio {Cosa}: HTTP {Stato} per {Percorso} (tentativo {N})", cosa, (int)r.StatusCode, percorso, i);
                    if ((int)r.StatusCode is >= 400 and < 500 and not 408 and not 429) return null; // errore della richiesta: inutile riprovare
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex) { _log.LogWarning(ex, "Servizio {Cosa} non raggiungibile ({Percorso}, tentativo {N})", cosa, percorso, i); }
                if (i < Tentativi) await Task.Delay(250 * i, ct);
            }
            return null;
        }
        finally { Coda.Release(); }
    }

    /// <summary>Elenco dei valori del campo indicato, senza doppioni; null se il servizio non risponde.</summary>
    async Task<List<string>?> Cerca(string percorso, string campo, CancellationToken ct)
    {
        if (_cache.TryGetValue(percorso, out List<string>? salvato)) return salvato;
        var elenco = await Chiama(percorso, "indirizzi", async flusso =>
        {
            using var doc = await JsonDocument.ParseAsync(flusso, cancellationToken: ct);
            return Estrai(doc.RootElement, campo);
        }, () => _cache.TryGetValue(percorso, out List<string>? l) ? l : null, ct);
        if (elenco is null) return null;
        _cache.Set(percorso, elenco, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(Math.Max(1, _o.CacheMinuti)),
            Size = 1
        });
        return elenco;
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
