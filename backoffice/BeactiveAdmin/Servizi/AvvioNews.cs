using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Servizi;

/// <summary>All'avvio, in background: se la tabella delle news è vuota la popola una volta dai file JSON
/// del repository (contenuti/news), poi legge le news in memoria e rigenera le pagine.
/// Così la prima apertura del back office non aspetta, e dopo ogni pubblicazione del back office
/// le pagine news tornano allineate ai modelli e al foglio di stile del sito.</summary>
public sealed class AvvioNews(ArchivioNews archivio, GeneratoreNews generatore, GitHub gh, Database db, IOptions<Opzioni> opzioni, ILogger<AvvioNews> log) : BackgroundService
{
    public const string CartellaGitHub = "contenuti/news";

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        // Lo stesso programma gira anche come applicazione IIS /api (solo indirizzi): lì niente news
        if (string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_APPL_PATH")?.TrimEnd('/'), "/api", StringComparison.OrdinalIgnoreCase)) return;
        // ...e come istanza pubblica del sito di produzione (solo assistente e indirizzi): le news le genera l'istanza dell'anteprima
        if (opzioni.Value.SoloPubblico) return;
        if (!db.Configurato) { log.LogWarning("Database non configurato: news non disponibili."); return; }
        for (var tentativo = 1; tentativo <= 5 && !ct.IsCancellationRequested; tentativo++)
        {
            try
            {
                if (await archivio.Conta(ct) == 0 && gh.Configurato) await ImportaDaGitHub(ct);
                await archivio.Leggi(true, ct);
                // Guide (blog e configurazione router) per la pagina /news/: la prima volta dal file pubblicato con l'applicazione
                // e alle pubblicazioni successive si aggiungono le guide nuove del file (quelle già nel database restano)
                var fileGuide = Path.Combine(AppContext.BaseDirectory, "ModelliNews", "guide.json");
                if (File.Exists(fileGuide))
                {
                    var daFile = JsonNode.Parse(await File.ReadAllTextAsync(fileGuide, ct))!.AsArray();
                    var inDb = (await archivio.Impostazione("guide", ct))?.AsArray();
                    static string Url(JsonNode? n) => n?["url"]?.GetValue<string>() ?? "";
                    if (inDb is null) await archivio.SalvaImpostazione("guide", daFile, ct);
                    else
                    {
                        var giaPresenti = inDb.Select(Url).ToHashSet();
                        if (daFile.Any(n => !giaPresenti.Contains(Url(n))))
                        {
                            var dalFile = daFile.Select(Url).ToHashSet();
                            var unite = new JsonArray(daFile.Select(n => n!.DeepClone())
                                .Concat(inDb.Where(n => !dalFile.Contains(Url(n))).Select(n => n!.DeepClone())).ToArray());
                            await archivio.SalvaImpostazione("guide", unite, ct);
                        }
                    }
                }
                await RendiIndicizzabili(ct);
                await generatore.GeneraTutto(ct);
                await SeguiFoglioDiStile(ct);
                return;
            }
            catch (OperationCanceledException) { return; }
            catch (Exception e)
            {
                log.LogError(e, "Avvio news non riuscito (tentativo {N})", tentativo);
                await Task.Delay(TimeSpan.FromSeconds(30 * tentativo), ct);
            }
        }
    }

    /// <summary>Quando la pubblicazione del sito cambia foglio di stile o script, le pagine news si rigenerano
    /// (versione dei file aggiornata), dopo 15 secondi di calma.</summary>
    async Task SeguiFoglioDiStile(CancellationToken ct)
    {
        var dir = Path.Combine(opzioni.Value.RadiceSito, "assets");
        if (!Directory.Exists(dir)) return;
        using var w = new FileSystemWatcher(dir) { IncludeSubdirectories = false, NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size };
        foreach (var f in new[] { "site.css", "site.js", "assistente.js" }) w.Filters.Add(f);
        var cambiato = 0;
        void Segna(object? _, FileSystemEventArgs __) => Interlocked.Exchange(ref cambiato, 1);
        w.Changed += Segna; w.Created += Segna; w.Renamed += (o, e) => Segna(o, e);
        w.EnableRaisingEvents = true;
        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(15), ct);
            if (Interlocked.Exchange(ref cambiato, 0) == 0) continue;
            await Task.Delay(TimeSpan.FromSeconds(15), ct);
            Interlocked.Exchange(ref cambiato, 0);
            try { await generatore.GeneraTutto(ct); }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Rigenerazione news dopo l'aggiornamento del sito non riuscita"); }
        }
    }

    /// <summary>News in noindex scelte con Search Console (ModelliNews/da-indicizzare.json): diventano indicizzabili
    /// una volta sola. Le chiavi già trattate restano nell'impostazione "indicizzateDaSearchConsole",
    /// così un noindex rimesso dal back office non viene tolto di nuovo alla pubblicazione successiva.</summary>
    async Task RendiIndicizzabili(CancellationToken ct)
    {
        var file = Path.Combine(AppContext.BaseDirectory, "ModelliNews", "da-indicizzare.json");
        if (!File.Exists(file)) return;
        var chiavi = (JsonNode.Parse(await File.ReadAllTextAsync(file, ct))?["news"]?.AsArray() ?? [])
            .Select(n => n?["chiave"]?.GetValue<string>()).OfType<string>().ToList();
        var fatte = ((await archivio.Impostazione("indicizzateDaSearchConsole", ct))?.AsArray() ?? [])
            .Select(n => n?.GetValue<string>()).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var nuove = chiavi.Where(c => !fatte.Contains(c)).ToList();
        if (nuove.Count == 0) return;
        var (news, _) = await archivio.Leggi(false, ct);
        var perChiave = news.GroupBy(n => n.Chiave).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var cambiate = 0;
        foreach (var c in nuove)
        {
            if (!perChiave.TryGetValue(c, out var n) || !n.NonIndicizzata) continue;
            var dati = n.Dati.DeepClone().AsObject();
            dati.Remove("noindex");
            await archivio.Salva(dati, n.Chiave, "Search Console", ct);
            cambiate++;
        }
        fatte.UnionWith(nuove);
        await archivio.SalvaImpostazione("indicizzateDaSearchConsole", new JsonArray(fatte.Order(StringComparer.Ordinal).Select(c => (JsonNode)JsonValue.Create(c)!).ToArray()), ct);
        if (cambiate > 0) await archivio.Leggi(true, ct);
        log.LogInformation("News rese indicizzabili da Search Console: {N}", cambiate);
    }

    /// <summary>Copia una tantum le news e le impostazioni dai file del repository nella tabella.</summary>
    public async Task<int> ImportaDaGitHub(CancellationToken ct)
    {
        var (_, file) = await gh.Elenca(CartellaGitHub, ct);
        var n = 0;
        foreach (var gruppo in file.Where(f => f.Percorso.EndsWith(".json")).Chunk(8))
        {
            var letti = await Task.WhenAll(gruppo.Select(async f => (f, JsonNode.Parse(await gh.LeggiBlob(f.Sha, ct))!)));
            foreach (var (f, json) in letti)
            {
                var nome = Path.GetFileNameWithoutExtension(f.Percorso);
                if (f.Percorso.Count(c => c == '/') == 2 && nome.StartsWith('_'))
                    await archivio.SalvaImpostazione(nome.TrimStart('_'), json, ct);   // _categorie, _indice, _archivio
                else if (f.Percorso.Count(c => c == '/') == 3)
                {
                    await archivio.Salva(json.AsObject(), null, "import da GitHub", ct);
                    n++;
                }
            }
        }
        log.LogInformation("Importate {N} news dal repository nel database", n);
        return n;
    }
}
