using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages;

public class ProfiloModel(ArchivioUtenti utenti, Registro registro) : PageModel
{
    [BindProperty] public string Attuale { get; set; } = "";
    [BindProperty] public string Nuova { get; set; } = "";
    [BindProperty] public string Ripeti { get; set; } = "";
    public string? Errore { get; private set; }

    public void OnGet() { }

    public IActionResult OnPost()
    {
        var nome = User.Identity!.Name!;
        if (!utenti.VerificaPassword(nome, Attuale)) { Errore = "La password attuale non è corretta."; return Page(); }
        if (Nuova != Ripeti) { Errore = "Le due nuove password non coincidono."; return Page(); }
        if (utenti.ImpostaPassword(nome, Nuova) is { } e) { Errore = e; return Page(); }
        registro.Scrivi(nome, "password cambiata");
        TempData["Messaggio"] = "Password cambiata.";
        return RedirectToPage("/Index");
    }
}
