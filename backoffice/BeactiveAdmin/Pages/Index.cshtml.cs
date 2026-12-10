using System.Globalization;
using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages;

public class IndexModel(ArchivioNews archivio, Database db, Microsoft.Extensions.Options.IOptions<Opzioni> opzioni, ImportazioneNews importazione, Registro registro) : PageModel
{
    static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Cat { get; set; }
    [BindProperty(SupportsGet = true)] public string? Stato { get; set; }
    [BindProperty(SupportsGet = true)] public string? Ord { get; set; }
    [BindProperty(SupportsGet = true)] public int P { get; set; } = 1;
    public const int PerPagina = 50;
    public int Pagine { get; private set; } = 1;
    public int Filtrate { get; private set; }
    public Dictionary<string, int> PerStato { get; private set; } = new();
    public string? UrlSito { get; private set; }
    public List<News> Elenco { get; private set; } = new();
    public IReadOnlyList<Categoria> Categorie { get; private set; } = [];
    public int Totale { get; private set; }
    public string? Errore { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        UrlSito = opzioni.Value.UrlSito.TrimEnd('/');
        if (!db.Configurato) { Errore = "Manca la connessione al database nella configurazione del server: il back office non può leggere le news."; return; }
        try
        {
            var (news, cat) = await archivio.Leggi(ct: ct);
            Categorie = cat;
            Totale = news.Count;
            IEnumerable<News> q = news;
            if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(n => n.Titolo.Contains(Q, StringComparison.OrdinalIgnoreCase) || n.Slug.Contains(Q, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(Cat)) q = q.Where(n => n.Categoria == Cat);
            var perStato = q.ToList();
            PerStato = new()
            {
                [""] = perStato.Count,
                ["pubblicata"] = perStato.Count(n => n.Stato == "pubblicata"),
                ["bozza"] = perStato.Count(n => n.Stato == "bozza" && !n.Programmata),
                ["programmata"] = perStato.Count(n => n.Programmata),
            };
            if (Stato == "programmata") q = q.Where(n => n.Programmata);
            else if (Stato == "bozza") q = q.Where(n => n.Stato == "bozza" && !n.Programmata);
            else if (!string.IsNullOrEmpty(Stato)) q = q.Where(n => n.Stato == Stato);
            q = Ord switch
            {
                "titolo" => q.OrderBy(n => n.Titolo, StringComparer.Create(It, true)),
                "data" => q.OrderByDescending(n => n.Data).ThenByDescending(n => n.Modificata),
                "data-asc" => q.OrderBy(n => n.Data),
                "modifica" => q.OrderByDescending(n => n.Modificata),
                "parole" => q.OrderBy(n => n.Parole),
                _ => q.OrderByDescending(n => n.Stato == "bozza").ThenByDescending(n => n.Data).ThenByDescending(n => n.Modificata),
            };
            var tutte = q.ToList();
            Filtrate = tutte.Count;
            Pagine = Math.Max(1, (Filtrate + PerPagina - 1) / PerPagina);
            P = Math.Clamp(P, 1, Pagine);
            Elenco = tutte.Skip((P - 1) * PerPagina).Take(PerPagina).ToList();
        }
        catch (Exception e) when (e is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) { Errore = "Database non raggiungibile: " + e.Message; }
    }

    /// <summary>Indirizzo della pagina dell'elenco con un parametro cambiato (filtri, ordine, pagina).</summary>
    public string Link(string? stato = "\u0001", string? ord = "\u0001", int? p = null)
    {
        var par = new List<string>();
        void A(string k, string? v) { if (!string.IsNullOrEmpty(v)) par.Add(k + "=" + Uri.EscapeDataString(v)); }
        A("q", Q); A("cat", Cat); A("stato", stato == "\u0001" ? Stato : stato); A("ord", ord == "\u0001" ? Ord : ord);
        if ((p ?? 1) > 1) par.Add("p=" + p);
        return "?" + string.Join("&", par);
    }

    /// <summary>Importa dal repository le news che nel database mancano (es. quelle del vecchio sito) e allinea il noindex.</summary>
    public IActionResult OnPostImporta()
    {
        if (!User.IsInRole(Ruoli.Amministratore)) return Forbid();
        // può durare qualche minuto (centinaia di file dal repository): gira in background, l'esito va nel registro
        var utente = User.Identity!.Name!;
        _ = Task.Run(async () =>
        {
            try { await importazione.Importa(utente, CancellationToken.None); }
            catch (Exception ex) { registro.Scrivi(utente, "import news dal repository non riuscito: " + ex.Message); }
        });
        TempData["Messaggio"] = "Importazione avviata: richiede qualche minuto. L'esito compare nel Registro; ricarica l'elenco per vedere le news nuove.";
        return RedirectToPage();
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
