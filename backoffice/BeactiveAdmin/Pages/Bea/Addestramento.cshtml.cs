using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages.Bea;

/// <summary>Bea → Addestramento: stile, istruzioni ed esempi per ogni tipo di richiesta, conoscenza e prova delle risposte.</summary>
public class AddestramentoModel(AddestramentoBea addestramento, Assistente assistente, Registro registro) : PageModel
{
    public sealed class EsempioModulo { public string? Domanda { get; set; } public string? Risposta { get; set; } }
    public sealed class CategoriaModulo
    {
        public string Id { get; set; } = "";
        public string? Nome { get; set; }
        public string? Parole { get; set; }
        public string? Istruzioni { get; set; }
        public List<EsempioModulo> Esempi { get; set; } = new();
    }

    [BindProperty] public string? Stile { get; set; }
    [BindProperty] public List<CategoriaModulo> Categorie { get; set; } = new();
    [BindProperty] public string? Conoscenza { get; set; }
    [BindProperty] public string? Prova { get; set; }

    /// <summary>Da «Migliora questa risposta» nelle conversazioni: categoria e domanda da cui creare un esempio.</summary>
    [BindProperty(SupportsGet = true)] public string? Categoria { get; set; }
    [BindProperty(SupportsGet = true)] public string? Domanda { get; set; }

    public DatiAddestramento Dati { get; private set; } = new();
    public string? RispostaProva { get; private set; }
    public string? TipoProva { get; private set; }
    public bool ConoscenzaModificata { get; private set; }
    public int LunghezzaPrompt { get; private set; }
    public List<VersioneBea> Versioni { get; private set; } = new();
    public bool NelDatabase { get; private set; }
    string Io => User.Identity!.Name!;

    public void OnGet() => Carica();

    void Carica(bool riempi = true)
    {
        Dati = addestramento.Leggi();
        ConoscenzaModificata = !string.IsNullOrEmpty(Dati.Conoscenza);
        LunghezzaPrompt = addestramento.TestoPrompt().Length + addestramento.Conoscenza().Length;
        NelDatabase = addestramento.NelDatabase;
        Versioni = addestramento.Versioni();
        if (!riempi) return;
        Stile = Dati.Stile;
        Conoscenza = addestramento.Conoscenza();
        Categorie = Dati.Categorie.Select(c => new CategoriaModulo
        {
            Id = c.Id, Nome = c.Nome, Parole = string.Join(", ", c.Parole), Istruzioni = c.Istruzioni,
            Esempi = c.Esempi.Select(e => new EsempioModulo { Domanda = e.Domanda, Risposta = e.Risposta }).ToList(),
        }).ToList();
    }

    public IActionResult OnPostSalva()
    {
        var d = addestramento.Leggi();
        d.Stile = (Stile ?? "").Trim();
        d.Conoscenza = Conoscenza;
        foreach (var m in Categorie)
        {
            var c = d.Categorie.FirstOrDefault(x => x.Id == m.Id);
            if (c is null) continue;
            if (!string.IsNullOrWhiteSpace(m.Nome)) c.Nome = m.Nome.Trim();
            c.Parole = (m.Parole ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
            c.Istruzioni = (m.Istruzioni ?? "").Trim();
            // un esempio con domanda o risposta vuota si toglie
            c.Esempi = m.Esempi.Where(e => !string.IsNullOrWhiteSpace(e.Domanda) && !string.IsNullOrWhiteSpace(e.Risposta))
                .Select(e => new EsempioBea { Domanda = e.Domanda!.Trim(), Risposta = e.Risposta!.Trim() }).ToList();
        }
        addestramento.Salva(d, Io, "modifica dal back office");
        registro.Scrivi(Io, "Bea: addestramento aggiornato");
        TempData["Messaggio"] = "Addestramento salvato: Bea usa le nuove istruzioni dalla prossima risposta.";
        return RedirectToPage();
    }

    public IActionResult OnPostRipristina(string id)
    {
        var d = addestramento.Leggi();
        if (id == "stile") d.Stile = AddestramentoBea.StilePredefinito();
        else if (id == "conoscenza") d.Conoscenza = null;
        else if (AddestramentoBea.CategoriaPredefinita(id) is { } p && d.Categorie.FirstOrDefault(c => c.Id == id) is { } c)
        { c.Nome = p.Nome; c.Parole = p.Parole; c.Istruzioni = p.Istruzioni; }
        else return RedirectToPage();
        addestramento.Salva(d, Io, $"testo predefinito: {id}");
        registro.Scrivi(Io, $"Bea: ripristinato il testo predefinito ({id})");
        TempData["Messaggio"] = "Testo predefinito ripristinato (gli esempi restano).";
        return RedirectToPage(null, null, id is "stile" or "conoscenza" ? id : "cat-" + id);
    }

    public IActionResult OnPostVersione(int versione)
    {
        if (addestramento.Ripristina(versione, Io))
        {
            registro.Scrivi(Io, $"Bea: rimessa in uso la versione {versione} dell'addestramento");
            TempData["Messaggio"] = $"Versione {versione} rimessa in uso.";
        }
        else TempData["Errore"] = "Versione non trovata.";
        return RedirectToPage(null, null, "versioni");
    }

    public async Task<IActionResult> OnPostProvaAsync(CancellationToken ct)
    {
        Carica();
        if (string.IsNullOrWhiteSpace(Prova)) return Page();
        if (!assistente.Configurato) { RispostaProva = "L'assistente non è configurato su questa istanza (manca la chiave API)."; return Page(); }
        var domanda = Prova.Trim();
        if (domanda.Length > 1000) domanda = domanda[..1000];
        var esito = await assistente.RispondiAsync([new MessaggioChat("utente", domanda)], ct);
        RispostaProva = IndexModel.Leggibile(esito.Testo);
        TipoProva = addestramento.NomeCategoria(addestramento.Classifica(domanda, esito.Testo, esito.Indirizzo != null));
        return Page();
    }
}
