using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Servizi;

/// <summary>Pubblica le news programmate: ogni minuto cerca le bozze con «pubblicaIl» passato, le mette online
/// e rigenera le pagine. Gira solo nel back office completo (non nell'istanza pubblica né in /api).</summary>
public sealed class PubblicazioneProgrammata(ArchivioNews archivio, GeneratoreNews generatore, Database db, Registro registro,
    IOptions<Opzioni> opzioni, ILogger<PubblicazioneProgrammata> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_APPL_PATH")?.TrimEnd('/'), "/api", StringComparison.OrdinalIgnoreCase)) return;
        if (opzioni.Value.SoloPubblico || !db.Configurato) return;
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try { await Controlla(ct); }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "Controllo delle news programmate non riuscito"); }
        }
        while (await timer.WaitForNextTickAsync(ct));
    }

    async Task Controlla(CancellationToken ct)
    {
        var (news, _) = await archivio.Leggi(true, ct);
        var ora = DateTime.UtcNow;
        var pronte = news.Where(n => n.Programmata && n.PubblicaIl <= ora).ToList();
        if (pronte.Count == 0) return;
        foreach (var n in pronte)
        {
            var d = n.Dati.DeepClone().AsObject();
            d["stato"] = "pubblicata";
            d.Remove("pubblicaIl");
            d["modificata"] = ora.ToString("yyyy-MM-ddTHH:mm:ssZ");
            d["modificataDa"] = "pubblicazione programmata";
            await archivio.Salva(d, n.Chiave, "pubblicazione programmata", ct);
            await archivio.SalvaVersione(d, "pubblicazione programmata", "pubblicata all'ora programmata", ct);
            registro.Scrivi("sistema", $"pubblicazione programmata: {n.Chiave}");
            log.LogInformation("News programmata pubblicata: {Chiave}", n.Chiave);
        }
        await generatore.GeneraTutto(ct);
    }
}
