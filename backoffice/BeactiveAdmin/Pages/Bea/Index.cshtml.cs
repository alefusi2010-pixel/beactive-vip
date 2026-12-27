using System.Globalization;
using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages.Bea;

/// <summary>Bea → Conversazioni: le conversazioni con i visitatori del sito, giorno per giorno.</summary>
public class IndexModel(ConversazioniBea conversazioni, AddestramentoBea addestramento) : PageModel
{
    public static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    [BindProperty(SupportsGet = true)] public string? Giorno { get; set; }
    [BindProperty(SupportsGet = true)] public string? Tipo { get; set; }
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }

    public List<GiornoBea> Giorni { get; private set; } = new();
    public DateOnly? Scelto { get; private set; }
    public List<ConversazioneBea> Elenco { get; private set; } = new();
    public Dictionary<string, int> PerTipo { get; private set; } = new();
    public List<CategoriaBea> Categorie { get; private set; } = new();

    public void OnGet()
    {
        Categorie = addestramento.Leggi().Categorie;
        Giorni = conversazioni.Giorni();
        Scelto = DateOnly.TryParseExact(Giorno, "yyyy-MM-dd", out var g) ? g : Giorni.FirstOrDefault()?.Giorno;
        if (Scelto is not { } giorno) return;
        var tutte = conversazioni.Giorno(giorno);
        // le righe della versione precedente non hanno il tipo: si calcola dalle parole della domanda
        foreach (var t in tutte.SelectMany(c => c.Turni).Where(t => t.Tipo.Length == 0))
            t.Tipo = addestramento.Classifica(t.Domanda, t.Risposta, t.Copertura);
        PerTipo = tutte.SelectMany(c => c.Turni).GroupBy(t => t.Tipo).ToDictionary(x => x.Key, x => x.Count());
        IEnumerable<ConversazioneBea> q = tutte;
        if (!string.IsNullOrEmpty(Tipo)) q = q.Where(c => c.Turni.Any(t => t.Tipo == Tipo));
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(c => c.Turni.Any(t => t.Domanda.Contains(Q, StringComparison.OrdinalIgnoreCase) || t.Risposta.Contains(Q, StringComparison.OrdinalIgnoreCase)));
        Elenco = q.ToList();
    }

    public string NomeTipo(string id) => Categorie.FirstOrDefault(c => c.Id == id)?.Nome ?? id;
    public static string Ora(string iso) => DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)
        ? ConversazioniBea.Locale(d).ToString("HH:mm", It) : "";
    /// <summary>Ora della prima domanda e, se la conversazione è durata, dell'ultima.</summary>
    public static string Orario(ConversazioneBea c)
    {
        var (inizio, fine) = (Ora(c.Turni[0].T), Ora(c.Turni[^1].T));
        return inizio == fine ? inizio : $"{inizio} – {fine}";
    }
    /// <summary>Fino al 27/12/2026 i testi si salvavano tagliati a 600 caratteri più «…».</summary>
    public static bool Tagliato(string s) => s.Length == 601 && s[^1] == '…';
    public static string GiornoLungo(DateOnly g) => g.ToString("dddd d MMMM yyyy", It);
    /// <summary>Risposta senza i segnaposto tecnici, che diventano un'etichetta leggibile.</summary>
    public static string Leggibile(string r) => r
        .Replace("[[indirizzo]]", "⟨campi indirizzo⟩")
        .Replace("[[shop]]", "⟨pulsante shop⟩")
        .Replace("[[shop:f_1]]", "⟨pulsante shop: Base⟩").Replace("[[shop:f_2]]", "⟨pulsante shop: Full⟩")
        .Replace("[[shop:f_4]]", "⟨pulsante shop: IperFiber⟩").Replace("[[shop:f_5]]", "⟨pulsante shop: IperFiber Mobile⟩");
}
