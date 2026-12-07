using System.Globalization;
using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages;

public class IndexModel(ArchivioNews archivio, Database db) : PageModel
{
    static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Cat { get; set; }
    [BindProperty(SupportsGet = true)] public string? Stato { get; set; }
    public List<News> Elenco { get; private set; } = new();
    public IReadOnlyList<Categoria> Categorie { get; private set; } = [];
    public int Totale { get; private set; }
    public string? Errore { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        if (!db.Configurato) { Errore = "Manca la connessione al database nella configurazione del server: il back office non può leggere le news."; return; }
        try
        {
            var (news, cat) = await archivio.Leggi(ct: ct);
            Categorie = cat;
            Totale = news.Count;
            IEnumerable<News> q = news;
            if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(n => n.Titolo.Contains(Q, StringComparison.OrdinalIgnoreCase) || n.Slug.Contains(Q, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(Cat)) q = q.Where(n => n.Categoria == Cat);
            if (!string.IsNullOrEmpty(Stato)) q = q.Where(n => n.Stato == Stato);
            Elenco = q.OrderByDescending(n => n.Stato == "bozza").ThenByDescending(n => n.Data).ThenByDescending(n => n.Modificata).ToList();
        }
        catch (Exception e) when (e is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) { Errore = "Database non raggiungibile: " + e.Message; }
    }

    public string NomeCategoria(string id) => Categorie.FirstOrDefault(c => c.Id == id)?.Nome ?? id;

    public static string DataLeggibile(string iso) =>
        DateTime.TryParseExact(iso, "yyyy-MM-dd", It, DateTimeStyles.None, out var d) ? d.ToString("d MMM yyyy", It) : "—";

    public static string DataOra(string iso) =>
        DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)
            ? TimeZoneInfo.ConvertTimeFromUtc(d, Fuso).ToString("d MMM yyyy HH:mm", It) : "";

    static readonly TimeZoneInfo Fuso = TrovaFuso();
    static TimeZoneInfo TrovaFuso()
    {
        foreach (var id in new[] { "Europe/Rome", "W. Europe Standard Time" })
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { }
        return TimeZoneInfo.Utc;
    }
}
