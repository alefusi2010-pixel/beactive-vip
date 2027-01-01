using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Servizi;

/// <summary>All'avvio, in background: se la tabella delle news è vuota la popola una volta dai file JSON
/// del repository (contenuti/news), poi legge le news in memoria e rigenera le pagine.
/// Così la prima apertura del back office non aspetta, e dopo ogni pubblicazione del back office
/// le pagine news tornano allineate ai modelli e al foglio di stile del sito.</summary>
public sealed class AvvioNews(ArchivioNews archivio, GeneratoreNews generatore, GitHub gh, Database db, Registro registro, IOptions<Opzioni> opzioni, ILogger<AvvioNews> log) : BackgroundService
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
                await CorreggiAncore(ct);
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
    /// una volta per ogni "versione" del file. La versione già applicata resta nell'impostazione "indicizzateDaSearchConsole",
    /// così un noindex rimesso dal back office non viene tolto di nuovo alla pubblicazione successiva.
    /// Anche i file del repository (contenuti/news) hanno noindex false: l'importazione dal repository non lo rimette.
    /// L'esito va nel Registro del back office.</summary>
    async Task RendiIndicizzabili(CancellationToken ct)
    {
        var file = Path.Combine(AppContext.BaseDirectory, "ModelliNews", "da-indicizzare.json");
        if (!File.Exists(file)) { log.LogWarning("News da indicizzare: manca {File}", file); return; }
        var json = JsonNode.Parse(await File.ReadAllTextAsync(file, ct));
        var versione = json?["versione"]?.GetValue<string>() ?? "";
        var chiavi = (json?["news"]?.AsArray() ?? [])
            .Select(n => n?["chiave"]?.GetValue<string>()).OfType<string>().ToList();
        if (chiavi.Count == 0) return;
        var fatta = (await archivio.Impostazione("indicizzateDaSearchConsole", ct)) as JsonObject;
        if (fatta?["versione"]?.GetValue<string>() == versione) return;
        var (news, _) = await archivio.Leggi(false, ct);
        var perChiave = news.GroupBy(n => n.Chiave, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        int cambiate = 0, giaIndicizzabili = 0, mancanti = 0;
        foreach (var c in chiavi)
        {
            if (!perChiave.TryGetValue(c, out var n)) { mancanti++; continue; }
            if (!n.NonIndicizzata) { giaIndicizzabili++; continue; }
            var dati = n.Dati.DeepClone().AsObject();
            dati.Remove("noindex");
            await archivio.Salva(dati, n.Chiave, "Search Console", ct);
            cambiate++;
        }
        await archivio.SalvaImpostazione("indicizzateDaSearchConsole", new JsonObject
        {
            ["versione"] = versione,
            ["applicata"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            ["chiavi"] = new JsonArray(chiavi.Select(k => (JsonNode)JsonValue.Create(k)!).ToArray()),
        }, ct);
        if (cambiate > 0) await archivio.Leggi(true, ct);
        var esito = $"news rese indicizzabili da Search Console ({versione}): {cambiate} tolte dal noindex, {giaIndicizzabili} già indicizzabili, {mancanti} non trovate";
        registro.Scrivi("sistema", esito);
        log.LogInformation("{Esito}", esito);
    }

    /// <summary>Correzioni dei link nel testo delle news (ModelliNews/correzioni-ancore.json), applicate una volta per ogni
    /// "versione" del file. Una modifica si salta se il frammento non compare esattamente una volta: vuol dire che
    /// un redattore ha già cambiato quel punto. L'esito va nel Registro del back office.</summary>
    async Task CorreggiAncore(CancellationToken ct)
    {
        const string impostazione = "correzioniAncore";
        var file = Path.Combine(AppContext.BaseDirectory, "ModelliNews", "correzioni-ancore.json");
        if (!File.Exists(file)) return;
        var json = JsonNode.Parse(await File.ReadAllTextAsync(file, ct));
        var versione = json?["versione"]?.GetValue<string>() ?? "";
        if (versione.Length == 0) return;
        if ((await archivio.Impostazione(impostazione, ct) as JsonObject)?["versione"]?.GetValue<string>() == versione) return;
        var (news, _) = await archivio.Leggi(true, ct);
        var perChiave = news.GroupBy(n => n.Chiave, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        int cambiate = 0, applicate = 0, saltate = 0, mancanti = 0;
        foreach (var voce in json?["news"]?.AsArray() ?? [])
        {
            if (voce?["chiave"]?.GetValue<string>() is not { } chiave || !perChiave.TryGetValue(chiave, out var n)) { mancanti++; continue; }
            var modifiche = (voce["modifiche"]?.AsArray() ?? [])
                .Select(m => (Da: m?["da"]?.GetValue<string>() ?? "", A: m?["a"]?.GetValue<string>() ?? ""));
            var (corpo, fatte, no) = CorrezioniAncore.Applica(n.Corpo, modifiche);
            applicate += fatte;
            saltate += no;
            if (fatte == 0) continue;
            var dati = n.Dati.DeepClone().AsObject();
            dati["corpo"] = corpo;
            await archivio.Salva(dati, n.Chiave, "Correzione ancore", ct);
            cambiate++;
        }
        await archivio.SalvaImpostazione(impostazione, new JsonObject
        {
            ["versione"] = versione,
            ["applicata"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
        }, ct);
        if (cambiate > 0) await archivio.Leggi(true, ct);
        var esito = $"ancore corrette nelle news ({versione}): {applicate} modifiche in {cambiate} news, {saltate} saltate, {mancanti} news non trovate";
        registro.Scrivi("sistema", esito);
        log.LogInformation("{Esito}", esito);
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
