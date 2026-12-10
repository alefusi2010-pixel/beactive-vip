using System.Text.Json.Nodes;

namespace BeactiveAdmin.Servizi;

/// <summary>Importa dal repository (contenuti/news) le news che nel database non ci sono ancora, per esempio quelle
/// del vecchio sito aggiunte dopo il primo avvio, e allinea il noindex delle news importate a quello dei file.
/// Le news già presenti non vengono toccate (a parte il noindex) e quelle create dal back office restano come sono.</summary>
public sealed class ImportazioneNews(ArchivioNews archivio, GeneratoreNews generatore, GitHub gh, Registro registro, ILogger<ImportazioneNews> log)
{
    public sealed record Esito(int Nuove, int NoindexAggiornati, int Errori);

    static readonly SemaphoreSlim Uno = new(1, 1);

    public async Task<Esito> Importa(string utente, CancellationToken ct)
    {
        if (!gh.Configurato) throw new InvalidOperationException("Accesso al repository GitHub non configurato.");
        if (!await Uno.WaitAsync(0, ct)) throw new InvalidOperationException("Un'importazione è già in corso.");
        try
        {
            var (news, _) = await archivio.Leggi(true, ct);
            var presenti = news.ToDictionary(n => n.Chiave, StringComparer.OrdinalIgnoreCase);
            var (_, file) = await gh.Elenca(AvvioNews.CartellaGitHub, ct);
            int nuove = 0, aggiornate = 0, errori = 0;
            var daLeggere = file.Where(f => f.Percorso.EndsWith(".json") && f.Percorso.Count(c => c == '/') == 3 && !Path.GetFileName(f.Percorso).StartsWith('_')).ToList();
            foreach (var gruppo in daLeggere.Chunk(8))
            {
                var letti = await Task.WhenAll(gruppo.Select(async f =>
                {
                    try { return (f, Json: JsonNode.Parse(await gh.LeggiBlob(f.Sha, ct))?.AsObject()); }
                    catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "News non leggibile: {File}", f.Percorso); return (f, Json: (JsonObject?)null); }
                }));
                foreach (var (f, json) in letti)
                {
                    if (json is null) { errori++; continue; }
                    var n = new News { Dati = json };
                    if (string.IsNullOrEmpty(n.Categoria) || string.IsNullOrEmpty(n.Slug)) { errori++; continue; }
                    try
                    {
                        if (!presenti.TryGetValue(n.Chiave, out var esistente))
                        {
                            await archivio.Salva(json, null, "import dal vecchio sito", ct);
                            presenti[n.Chiave] = n;
                            nuove++;
                        }
                        else if (esistente.Importata && json["noindex"] is JsonValue v && v.TryGetValue<bool>(out var ni) && esistente.NonIndicizzata != ni)
                        {
                            var d = esistente.Dati.DeepClone().AsObject();
                            d["noindex"] = ni;
                            await archivio.Salva(d, esistente.Chiave, utente, ct);
                            aggiornate++;
                        }
                    }
                    catch (Exception e) when (e is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
                    {
                        log.LogWarning(e, "News non importata: {Chiave}", n.Chiave);
                        errori++;
                    }
                }
            }
            if (nuove + aggiornate > 0) await generatore.GeneraTutto(ct);
            registro.Scrivi(utente, $"import news dal repository: {nuove} nuove, noindex aggiornato su {aggiornate}, errori {errori}");
            return new(nuove, aggiornate, errori);
        }
        finally { Uno.Release(); }
    }
}
