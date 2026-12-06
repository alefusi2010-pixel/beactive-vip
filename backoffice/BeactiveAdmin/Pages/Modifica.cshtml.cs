using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Nodes;
using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Pages;

public class ModificaModel(ArchivioNews archivio, GitHub gh, Registro registro, IOptions<Opzioni> opzioni) : PageModel
{
    // Chiave della news esistente (vuota per una news nuova)
    [BindProperty(SupportsGet = true)] public string? Cat { get; set; }
    [BindProperty(SupportsGet = true)] public string? Slug { get; set; }

    [BindProperty] public string Categoria { get; set; } = "";
    [BindProperty] public string NuovoSlug { get; set; } = "";
    [BindProperty] public string Titolo { get; set; } = "";
    [BindProperty] public string Sottotitolo { get; set; } = "";
    [BindProperty] public string TitoloSeo { get; set; } = "";
    [BindProperty] public string Descrizione { get; set; } = "";
    [BindProperty] public string Data { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
    [BindProperty] public string ImmagineUrl { get; set; } = "";
    [BindProperty] public string ImmagineAlt { get; set; } = "";
    [BindProperty] public string TitoloElenco { get; set; } = "";
    [BindProperty] public string Corpo { get; set; } = "";
    [BindProperty] public IFormFile? FileImmagine { get; set; }
    [BindProperty] public string Azione { get; set; } = "";
    [BindProperty] public bool ConfermaEliminazione { get; set; }

    public bool Nuova => string.IsNullOrEmpty(Cat) || string.IsNullOrEmpty(Slug);
    public News? Esistente { get; private set; }
    public IReadOnlyList<Categoria> Categorie { get; private set; } = [];
    public List<string> Errori { get; } = new();
    public string UrlSito => opzioni.Value.UrlSito.TrimEnd('/');

    static string T(string? s) => (s ?? "").Trim();
    string NomeUtente => User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity!.Name!;

    async Task<bool> Carica(CancellationToken ct, bool forza = false)
    {
        if (!gh.Configurato) { TempData["Errore"] = "Manca il token GitHub nella configurazione del server."; return false; }
        var (news, cat) = await archivio.Leggi(forza, ct);
        Categorie = cat;
        if (!Nuova)
        {
            Esistente = news.FirstOrDefault(n => n.Categoria == Cat && n.Slug == Slug);
            if (Esistente == null) { TempData["Errore"] = "News non trovata: forse è stata eliminata."; return false; }
        }
        return true;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        try { if (!await Carica(ct)) return RedirectToPage("/Index"); }
        catch (ErroreGitHub e) { TempData["Errore"] = e.Message; return RedirectToPage("/Index"); }
        if (Esistente is { } n)
        {
            Categoria = n.Categoria; NuovoSlug = n.Slug; Titolo = n.Titolo; Sottotitolo = n.Sottotitolo;
            TitoloSeo = n.TitoloSeo; Descrizione = n.Descrizione; Data = n.Data; ImmagineUrl = n.Immagine;
            ImmagineAlt = n.ImmagineAlt; TitoloElenco = n.TitoloElenco; Corpo = n.Corpo;
        }
        else Categoria = Categorie.FirstOrDefault()?.Id ?? "";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        try
        {
            if (!await Carica(ct, forza: true)) return RedirectToPage("/Index");
            if (Azione == "anteprima") return Anteprima();
            if (Azione == "elimina") return await Elimina(ct);
            return await Salva(ct);
        }
        catch (ErroreGitHub e)
        {
            Errori.Add(e.Message + " Le modifiche non sono state salvate.");
            return Page();
        }
    }

    async Task<IActionResult> Salva(CancellationToken ct)
    {
        var (news, _) = await archivio.Leggi(false, ct);
        Titolo = T(Titolo); Sottotitolo = T(Sottotitolo); TitoloSeo = T(TitoloSeo); Descrizione = T(Descrizione);
        TitoloElenco = T(TitoloElenco); ImmagineAlt = T(ImmagineAlt); ImmagineUrl = T(ImmagineUrl); NuovoSlug = T(NuovoSlug);
        Data = T(Data); Categoria = T(Categoria);
        Corpo = PuliziaHtml.Pulisci((Corpo ?? "").Replace("\r\n", "\n"));
        var pubblica = Azione != "bozza";

        // La categoria e l'indirizzo di una news già pubblicata non cambiano (si perderebbe la posizione su Google)
        var cat = Esistente?.Categoria ?? Categoria;
        var slug = Esistente?.Slug ?? (string.IsNullOrWhiteSpace(NuovoSlug) ? Servizi.Slug.DaTitolo(Titolo) : NuovoSlug.Trim());
        if (Esistente is { Stato: "bozza" } && Esistente.Importata == false) { cat = Categoria; }

        if (Titolo.Length is < 5 or > 200) Errori.Add("Il titolo deve avere tra 5 e 200 caratteri.");
        if (!Categorie.Any(c => c.Id == cat)) Errori.Add("Scegli una categoria.");
        if (!Servizi.Slug.Valido(slug)) Errori.Add("L'indirizzo (slug) può contenere solo lettere senza accenti, numeri e trattini (3-100 caratteri).");
        if (!DateTime.TryParseExact(Data, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) Errori.Add("Data non valida.");
        if (Descrizione.Length > 300) Errori.Add("La descrizione per Google è troppo lunga (massimo 300 caratteri, ideale 150-160).");
        if (pubblica && Corpo.Length < 50) Errori.Add("Il testo della news è troppo corto per pubblicarla (puoi salvarla come bozza).");
        if (!string.IsNullOrWhiteSpace(ImmagineUrl) && !PuliziaHtml.UrlSicuro(ImmagineUrl, immagine: true)) Errori.Add("Indirizzo dell'immagine non valido.");
        var percorso = $"{ArchivioNews.Cartella}/{cat}/{slug}.json";
        var spostata = Esistente != null && Esistente.Percorso != percorso;
        if ((Esistente == null || spostata) && news.Any(n => n.Percorso == percorso))
            Errori.Add("Esiste già una news con questo indirizzo: cambia il titolo o lo slug.");

        var file = new List<FileDaSalvare>();
        string? nuovaImmagine = null;
        if (FileImmagine is { Length: > 0 })
        {
            var (byteImg, est, errImg) = await LeggiImmagine(FileImmagine, ct);
            if (errImg != null) Errori.Add(errImg);
            else
            {
                var nomeFile = $"{slug}-{DateTime.UtcNow:yyyyMMddHHmmss}{est}";
                file.Add(new FileDaSalvare($"sito/www/img_news/{nomeFile}", byteImg));
                nuovaImmagine = $"/img_news/{nomeFile}";
            }
        }
        if (Errori.Count > 0) { NuovoSlug = slug; return Page(); }

        var ora = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        var d = Esistente?.Dati.DeepClone().AsObject() ?? new JsonObject();
        d["categoria"] = cat; d["slug"] = slug;
        d["titoloSeo"] = string.IsNullOrEmpty(TitoloSeo) ? Titolo : TitoloSeo;
        d["descrizione"] = Descrizione;
        d["titolo"] = Titolo;
        d["sottotitolo"] = Sottotitolo;
        d["data"] = Data;
        d["immagine"] = nuovaImmagine ?? ImmagineUrl.Trim();
        d["immagineAlt"] = string.IsNullOrEmpty(ImmagineAlt) ? Titolo : ImmagineAlt;
        d["titoloElenco"] = string.IsNullOrEmpty(TitoloElenco) ? Titolo : TitoloElenco;
        if (nuovaImmagine != null && d.ContainsKey("miniatura")) { d["miniatura"] = nuovaImmagine; d["miniaturaAlt"] = d["titoloElenco"]!.GetValue<string>(); }
        if (string.IsNullOrEmpty(d["immagine"]!.GetValue<string>()) && d.ContainsKey("miniatura")) d["miniatura"] = "";
        d["corpo"] = Corpo;
        d["stato"] = pubblica ? "pubblicata" : "bozza";
        if (Esistente == null)
        {
            d["importata"] = false;
            d["creata"] = ora;
            d["creataDa"] = NomeUtente;
        }
        d["modificata"] = ora;
        d["modificataDa"] = NomeUtente;

        file.Insert(0, new FileDaSalvare(percorso, ArchivioNews.Serializza(d)));
        if (spostata) file.Add(new FileDaSalvare(Esistente!.Percorso, null));

        var azione = Esistente == null ? "nuova" : "modifica";
        var stato = pubblica ? "pubblicata" : "bozza";
        await gh.Commit(file, $"News {azione} ({stato}): {Titolo}\n\nDal back office, da {NomeUtente}.", NomeUtente, ct);
        archivio.Invalida();
        registro.Scrivi(User.Identity!.Name!, $"{azione} {stato}: {cat}/{slug}");
        TempData["Messaggio"] = pubblica
            ? $"News «{Titolo}» salvata. Sarà online tra 3-5 minuti su {UrlSito}/news/{cat}/{slug}/"
            : $"Bozza «{Titolo}» salvata. Non è visibile sul sito finché non la pubblichi.";
        return RedirectToPage("/Modifica", new { cat, slug });
    }

    async Task<IActionResult> Elimina(CancellationToken ct)
    {
        if (Esistente == null) return RedirectToPage("/Index");
        if (!ConfermaEliminazione) { Errori.Add("Per eliminare la news spunta la conferma."); return Page(); }
        await gh.Commit(new[] { new FileDaSalvare(Esistente.Percorso, null) },
            $"News eliminata: {Esistente.Titolo}\n\nDal back office, da {NomeUtente}.", NomeUtente, ct);
        archivio.Invalida();
        registro.Scrivi(User.Identity!.Name!, $"eliminata: {Esistente.Categoria}/{Esistente.Slug}");
        TempData["Messaggio"] = $"News «{Esistente.Titolo}» eliminata. Sparirà dal sito tra 3-5 minuti.";
        return RedirectToPage("/Index");
    }

    static async Task<(byte[]? Dati, string Est, string? Errore)> LeggiImmagine(IFormFile f, CancellationToken ct)
    {
        if (f.Length > 3 * 1024 * 1024) return (null, "", "L'immagine supera 3 MB: riducila prima di caricarla.");
        using var ms = new MemoryStream();
        await f.CopyToAsync(ms, ct);
        var b = ms.ToArray();
        string? est = b switch
        {
            [0xFF, 0xD8, 0xFF, ..] => ".jpg",
            [0x89, 0x50, 0x4E, 0x47, ..] => ".png",
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => ".webp",
            _ => null,
        };
        return est == null ? (null, "", "Formato immagine non supportato: usa JPG, PNG o WebP.") : (b, est, null);
    }

    IActionResult Anteprima()
    {
        var corpo = PuliziaHtml.Pulisci(Corpo);
        var cat = Categorie.FirstOrDefault(c => c.Id == (Esistente?.Categoria ?? Categoria))?.Nome ?? "";
        string E(string s) => WebUtility.HtmlEncode(s ?? "");
        var img = !string.IsNullOrWhiteSpace(ImmagineUrl) && PuliziaHtml.UrlSicuro(ImmagineUrl, true)
            ? $"<div class=\"hero-media\"><img alt=\"{E(ImmagineAlt)}\" src=\"{E(ImmagineUrl)}\"/></div>" : "";
        var html = new StringBuilder()
            .Append("<!DOCTYPE html><html lang=\"it\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">")
            .Append($"<title>Anteprima: {E(Titolo)}</title>")
            .Append("<link rel=\"stylesheet\" href=\"https://fonts.googleapis.com/css2?family=Barlow:wght@400;500;600;700&family=Barlow+Condensed:wght@600;700&display=swap\">")
            .Append("<link rel=\"stylesheet\" href=\"/assets/site.css\"></head><body>")
            .Append("<p style=\"background:#ff5e13;color:#fff;text-align:center;padding:8px;margin:0;font-weight:600\">Anteprima: la news non è ancora salvata</p><main id=\"main\">")
            .Append($"<section class=\"hero\"><div class=\"wrap\"><div class=\"hero-text\"><p class=\"eyebrow\">{E(cat)}</p><h1>{E(Titolo)}</h1>")
            .Append(string.IsNullOrWhiteSpace(Sottotitolo) ? "" : $"<h2>{E(Sottotitolo)}</h2>")
            .Append($"</div>{img}</div></section><div class=\"wrap\"><div class=\"article-grid\"><article class=\"article-body\">{corpo}</article></div></div></main></body></html>");
        return Content(html.ToString(), "text/html; charset=utf-8");
    }
}
