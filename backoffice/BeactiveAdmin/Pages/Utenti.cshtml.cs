using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages;

public class UtentiModel(ArchivioUtenti utenti, Registro registro) : PageModel
{
    public List<Utente> Elenco { get; private set; } = new();
    public string? Errore { get; private set; }
    string Io => User.Identity!.Name!;

    public void OnGet() => Elenco = utenti.Tutti();

    IActionResult Fine(string? errore, string messaggio)
    {
        if (errore != null) { Errore = errore; Elenco = utenti.Tutti(); return Page(); }
        TempData["Messaggio"] = messaggio;
        return RedirectToPage();
    }

    public IActionResult OnPostCrea(string nome, string nomeCompleto, string ruolo, string password)
    {
        var e = utenti.Crea(nome, nomeCompleto, ruolo, password);
        if (e == null) registro.Scrivi(Io, $"utente creato: {ArchivioUtenti.Normalizza(nome)} ({ruolo})");
        return Fine(e, $"Utente {ArchivioUtenti.Normalizza(nome)} creato.");
    }

    public IActionResult OnPostPassword(string nome, string password)
    {
        var e = utenti.ImpostaPassword(nome, password);
        if (e == null) registro.Scrivi(Io, $"password reimpostata: {nome}");
        return Fine(e, $"Password di {nome} reimpostata.");
    }

    public IActionResult OnPostAttivo(string nome)
    {
        if (nome == Io) return Fine("Non puoi disattivare il tuo utente.", "");
        var u = utenti.Trova(nome);
        if (u == null) return Fine("Utente non trovato.", "");
        if (u.Attivo && u.Ruolo == Ruoli.Amministratore && utenti.AmministratoriAttivi() <= 1) return Fine("Deve restare almeno un amministratore attivo.", "");
        utenti.Aggiorna(nome, x => x.Attivo = !x.Attivo);
        registro.Scrivi(Io, $"utente {(u.Attivo ? "disattivato" : "riattivato")}: {nome}");
        return Fine(null, $"Utente {nome} {(u.Attivo ? "disattivato" : "riattivato")}.");
    }

    public IActionResult OnPostRuolo(string nome)
    {
        if (nome == Io) return Fine("Non puoi cambiare il tuo ruolo.", "");
        var u = utenti.Trova(nome);
        if (u == null) return Fine("Utente non trovato.", "");
        if (u.Ruolo == Ruoli.Amministratore && utenti.AmministratoriAttivi() <= 1) return Fine("Deve restare almeno un amministratore attivo.", "");
        var nuovo = u.Ruolo == Ruoli.Amministratore ? Ruoli.Redattore : Ruoli.Amministratore;
        utenti.Aggiorna(nome, x => x.Ruolo = nuovo);
        registro.Scrivi(Io, $"ruolo di {nome}: {nuovo}");
        return Fine(null, $"{nome} ora è {nuovo}.");
    }
}
