using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages.Visite;

/// <summary>Visite → dettaglio di una visita: cosa ha fatto il visitatore, pagina per pagina.</summary>
public class SessioneModel(Servizi.Visite visite, Servizi.Registro registro) : PageModel
{
    public Servizi.Visite.Sessione? S { get; private set; }
    public List<Servizi.Visite.Evento> Eventi { get; private set; } = [];
    public List<Servizi.Visite.Sessione> Altre { get; private set; } = [];
    public PercorsoVisita Percorso { get; private set; } = new([]);

    public IActionResult OnGet(string id)
    {
        S = visite.Leggi(id);
        if (S is null) return NotFound();
        Eventi = visite.Eventi(id);
        Percorso = new(Eventi);
        Altre = visite.AltreSessioni(S.Visitatore, S.Id);
        return Page();
    }

    /// <summary>Cancella la visita (ordini di prova, visite interne) e torna all'elenco del giorno.</summary>
    public async Task<IActionResult> OnPostElimina(string id, bool conferma, CancellationToken ct)
    {
        var s = visite.Leggi(id);
        if (s is null) return NotFound();
        var giorno = DateOnly.FromDateTime(Servizi.Visite.Locale(s.Inizio)).ToString("yyyy-MM-dd");
        if (!conferma) return RedirectToPage("/Visite/Sessione", new { id });
        if (await visite.Elimina(id, ct)) registro.Scrivi(User.Identity?.Name ?? "?", $"visita cancellata: {id[..8]}… del {giorno}");
        return RedirectToPage("/Visite/Index", new { giorno });
    }

    public static string Descrivi(Servizi.Visite.Evento e) => e.Tipo switch
    {
        "pagina" => $"Apre la pagina{(e.Dettaglio is { Length: > 0 } d ? $" «{d}»" : "")}",
        "scroll" => $"Scorre fino al {e.Valore}% della pagina",
        "tempo" => $"Lascia la pagina dopo {IndexModel.Durata(e.Valore ?? 0)} di tempo attivo (scroll massimo {e.Dettaglio ?? "0"}%)",
        "clic" => $"Clic su «{e.Dettaglio}»",
        "copertura" => $"Verifica la copertura: {IndexModel.Esito(e.Dettaglio)}",
        "shop" => $"Va allo shop{(e.Dettaglio is { Length: > 0 } d2 ? $" ({d2})" : "")}",
        "bea" => "Apre Bea, l'assistente",
        "indietro" => "Torna indietro con il browser",
        "shop-passo" => $"Shop: {(e.Valore == Servizi.Visite.PassoOrdine ? "ordine completato" : $"passo «{Servizi.Visite.PassoShop(e.Valore)}»")}{(e.Dettaglio is { Length: > 0 } d3 && d3 != Servizi.Visite.PassoShop(e.Valore) ? $" ({d3})" : "")}",
        "shop-tempo" => $"Shop: resta {IndexModel.Durata(e.Valore ?? 0)} su «{Passo(e.Dettaglio)}»{UltimoCampo(e.Dettaglio)}",
        "shop-campo" => $"Shop: compila «{e.Dettaglio}»{(e.Valore == 0 ? " (lasciato vuoto)" : "")}",
        "shop-errore" => $"Shop: messaggio di errore «{e.Dettaglio}»",
        _ => e.Tipo,
    };

    // "shop-tempo": Dettaglio = "<numero passo> <nome>[ · ultimo campo: <campo>]"
    static string Passo(string? d)
    {
        if (string.IsNullOrEmpty(d)) return "";
        var n = int.TryParse(d.Split(' ')[0], out var x) ? x : 0;
        return n > 0 ? Servizi.Visite.PassoShop(n) : d;
    }
    static string UltimoCampo(string? d)
    {
        var i = d?.IndexOf(" · ", StringComparison.Ordinal) ?? -1;
        return i > 0 ? $", {d![(i + 3)..]}" : "";
    }
}
