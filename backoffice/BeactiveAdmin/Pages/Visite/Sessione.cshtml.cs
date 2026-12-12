using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages.Visite;

/// <summary>Visite → dettaglio di una visita: cosa ha fatto il visitatore, pagina per pagina.</summary>
public class SessioneModel(Servizi.Visite visite) : PageModel
{
    public Servizi.Visite.Sessione? S { get; private set; }
    public List<Servizi.Visite.Evento> Eventi { get; private set; } = [];
    public List<Servizi.Visite.Sessione> Altre { get; private set; } = [];

    public IActionResult OnGet(string id)
    {
        S = visite.Leggi(id);
        if (S is null) return NotFound();
        Eventi = visite.Eventi(id);
        Altre = visite.AltreSessioni(S.Visitatore, S.Id);
        return Page();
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
        _ => e.Tipo,
    };
}
