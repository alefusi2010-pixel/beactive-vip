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

public class ModificaModel(ArchivioNews archivio, GeneratoreNews generatore, Database db, Registro registro, IOptions<Opzioni> opzioni) : PageModel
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
    [BindProperty] public string ParolaChiave { get; set; } = "";
    /// <summary>Non indicizzare su Google (la news resta visibile sul sito).</summary>
    [BindProperty] public bool NonIndicizzare { get; set; }
    /// <summary>Data e ora di pubblicazione programmata, ora italiana (input datetime-local).</summary>
    [BindProperty] public string PubblicaIl { get; set; } = "";
    /// <summary>Data dell'ultima modifica quando l'editor è stato aperto: serve a non sovrascrivere il lavoro di un collega.</summary>
    [BindProperty] public string ModificataCaricata { get; set; } = "";
    [BindProperty] public bool Forza { get; set; }
    /// <summary>Nuova news copiata da un'altra (?duplica=categoria/slug).</summary>
    [BindProperty(SupportsGet = true)] public string? Duplica { get; set; }

    public List<ArchivioNews.Versione> Versioni { get; private set; } = new();
    public int? VersioneAperta { get; private set; }
    public bool Conflitto { get; private set; }
    /// <summary>Titoli delle altre news (per segnalare i doppioni nei controlli SEO).</summary>
    public List<string> AltriTitoli { get; private set; } = new();

    public bool Nuova => string.IsNullOrEmpty(Cat) || string.IsNullOrEmpty(Slug);
    public News? Esistente { get; private set; }
    public IReadOnlyList<Categoria> Categorie { get; private set; } = [];
    public List<string> Errori { get; } = new();
    public string UrlSito => opzioni.Value.UrlSito.TrimEnd('/');

    static string T(string? s) => (s ?? "").Trim();
    string NomeUtente => User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity!.Name!;

    async Task<bool> Carica(CancellationToken ct, bool forza = false)
    {
        if (!db.Configurato) { TempData["Errore"] = "Manca la connessione al database nella configurazione del server."; return false; }
        var (news, cat) = await archivio.Leggi(forza, ct);
        Categorie = cat;
        if (!Nuova)
        {
            Esistente = news.FirstOrDefault(n => n.Categoria == Cat && n.Slug == Slug);
            if (Esistente == null) { TempData["Errore"] = "News non trovata: forse è stata eliminata."; return false; }
        }
        AltriTitoli = news.Where(n => n.Chiave != Esistente?.Chiave).Select(n => n.Titolo).ToList();
        return true;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        try { if (!await Carica(ct)) return RedirectToPage("/Index"); }
        catch (Exception e) when (e is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) { TempData["Errore"] = "Database non raggiungibile: " + e.Message; return RedirectToPage("/Index"); }
        if (Esistente is { } n)
        {
            Riempi(n);
            ModificataCaricata = n.Modificata;
            await CaricaVersioni(ct);
        }
        else if (!string.IsNullOrEmpty(Duplica) && (await archivio.Leggi(false, ct)).News.FirstOrDefault(x => x.Chiave == Duplica) is { } orig)
        {
            Riempi(orig);
            Titolo = "Copia di " + orig.Titolo; TitoloSeo = ""; TitoloElenco = ""; NuovoSlug = "";
            Data = DateTime.Today.ToString("yyyy-MM-dd"); PubblicaIl = "";
            if (orig.Importata) Categoria = orig.Categoria;
        }
        else Categoria = Categorie.FirstOrDefault()?.Id ?? "";
        return Page();
    }

    void Riempi(News n)
    {
        Categoria = n.Categoria; NuovoSlug = n.Slug; Titolo = n.Titolo; Sottotitolo = n.Sottotitolo;
        TitoloSeo = n.TitoloSeo; Descrizione = n.Descrizione; Data = n.Data; ImmagineUrl = n.Immagine;
        ImmagineAlt = n.ImmagineAlt; TitoloElenco = n.TitoloElenco; Corpo = n.Corpo; ParolaChiave = n.ParolaChiave; NonIndicizzare = n.NonIndicizzata;
        PubblicaIl = n.PubblicaIl is { } p ? ConversazioniBea.Locale(p).ToString("yyyy-MM-ddTHH:mm") : "";
    }

    async Task CaricaVersioni(CancellationToken ct)
    {
        if (Esistente == null) return;
        try { Versioni = await archivio.Versioni(Esistente.Categoria, Esistente.Slug, ct); }
        catch (Microsoft.Data.SqlClient.SqlException) { Versioni = new(); }
    }

    /// <summary>Apre nell'editor una versione precedente (non salvata: si salva con i soliti pulsanti).</summary>
    public async Task<IActionResult> OnGetVersioneAsync(int id, CancellationToken ct)
    {
        if (!await Carica(ct) || Esistente == null) return RedirectToPage("/Index");
        var d = await archivio.DatiVersione(id, ct);
        if (d == null || new News { Dati = d }.Chiave != Esistente.Chiave) { TempData["Errore"] = "Versione non trovata."; return RedirectToPage("/Modifica", new { cat = Cat, slug = Slug }); }
        Riempi(new News { Dati = d });
        ModificataCaricata = Esistente.Modificata;
        VersioneAperta = id;
        await CaricaVersioni(ct);
        return Page();
    }

    // ---------------------------------------------------------------- servizi per l'editor (JSON)

    /// <summary>Carica un'immagine da inserire nel testo: la salva nel database e subito in img_news del sito.</summary>
    public async Task<IActionResult> OnPostCaricaImmagineAsync(IFormFile? file, CancellationToken ct)
    {
        if (!db.Configurato) return new JsonResult(new { errore = "Database non configurato." });
        if (file is not { Length: > 0 }) return new JsonResult(new { errore = "Nessun file." });
        var (b, est, err) = await LeggiImmagine(file, ct);
        if (err != null) return new JsonResult(new { errore = err });
        var baseNome = Servizi.Slug.DaTitolo(Path.GetFileNameWithoutExtension(file.FileName));
        if (baseNome.Length < 3) baseNome = "immagine";
        if (baseNome.Length > 60) baseNome = baseNome[..60].TrimEnd('-');
        var nome = $"{baseNome}-{DateTime.UtcNow:yyyyMMddHHmmss}{est}";
        await archivio.SalvaImmagine(nome, b!, NomeUtente, ct);
        generatore.ScriviImmagine(nome, b!);
        registro.Scrivi(User.Identity!.Name!, $"immagine caricata: {nome}");
        return new JsonResult(new { url = "/img_news/" + nome, nome });
    }

    /// <summary>Libreria delle immagini: quelle caricate dal back office e quelle delle news del vecchio sito.</summary>
    public async Task<IActionResult> OnGetImmaginiAsync(string? q, CancellationToken ct)
    {
        var voci = new List<object>();
        var visti = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool Va(string nome) => string.IsNullOrWhiteSpace(q) || nome.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase);
        if (db.Configurato)
            foreach (var (nome, quando, da) in await archivio.ElencoImmagini(ct))
                if (Va(nome) && visti.Add(nome)) voci.Add(new { url = "/img_news/" + nome, nome, info = $"{ConversazioniBea.Locale(quando):d MMM yyyy}{(da is null ? "" : " · " + da)}" });
        var dir = Path.Combine(opzioni.Value.SitoProduzione, "img_news");
        if (!Directory.Exists(dir)) dir = Path.Combine(opzioni.Value.RadiceSito, "img_news");
        if (Directory.Exists(dir))
            foreach (var f in new DirectoryInfo(dir).EnumerateFiles().Where(f => f.Extension.ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" or ".webp" or ".gif").OrderByDescending(f => f.LastWriteTimeUtc))
                if (Va(f.Name) && visti.Add(f.Name)) voci.Add(new { url = "/img_news/" + Uri.EscapeDataString(f.Name), nome = f.Name, info = "archivio" });
        return new JsonResult(new { totale = voci.Count, voci = voci.Take(80) });
    }

    static List<string>? _pagine;
    static DateTime _pagineLette;

    /// <summary>Ricerca di pagine del sito e news per i link interni.</summary>
    public async Task<IActionResult> OnGetLinkAsync(string? q, CancellationToken ct)
    {
        q = (q ?? "").Trim();
        if (q.Length < 2) return new JsonResult(Array.Empty<object>());
        var (news, _) = await archivio.Leggi(false, ct);
        var risultati = news.Where(n => n.Stato == "pubblicata" && (n.Titolo.Contains(q, StringComparison.OrdinalIgnoreCase) || n.Slug.Contains(q, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(n => n.Data).Take(12).Select(n => (object)new { url = n.Url, titolo = n.Titolo, tipo = "news" }).ToList();
        var chiave = AddestramentoBea.SenzaAccenti(q.ToLowerInvariant()).Trim().Replace(' ', '-');
        foreach (var u in Pagine().Where(u => !u.StartsWith("/news/") && u.Contains(chiave, StringComparison.OrdinalIgnoreCase)).OrderBy(u => u.Length).Take(20 - Math.Min(risultati.Count, 12)))
            risultati.Add(new { url = u, titolo = u, tipo = "pagina" });
        return new JsonResult(risultati);
    }

    /// <summary>Percorsi delle pagine del sito, dalla sitemap della produzione (riletta ogni ora).</summary>
    List<string> Pagine()
    {
        if (_pagine != null && DateTime.UtcNow - _pagineLette < TimeSpan.FromHours(1)) return _pagine;
        var l = new List<string>();
        try
        {
            var f = Path.Combine(opzioni.Value.SitoProduzione, "sitemap.xml");
            if (System.IO.File.Exists(f))
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(f), "<loc>https?://[^/<]+(/[^<]*)</loc>"))
                    l.Add(Uri.UnescapeDataString(m.Groups[1].Value));
        }
        catch (IOException) { }
        _pagineLette = DateTime.UtcNow;
        return _pagine = l;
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
        catch (Microsoft.Data.SqlClient.SqlException e)
        {
            Errori.Add("Errore del database: " + e.Message + " Le modifiche non sono state salvate.");
            return Page();
        }
    }

    async Task<IActionResult> Salva(CancellationToken ct)
    {
        var (news, _) = await archivio.Leggi(false, ct);
        Titolo = T(Titolo); Sottotitolo = T(Sottotitolo); TitoloSeo = T(TitoloSeo); Descrizione = T(Descrizione);
        TitoloElenco = T(TitoloElenco); ImmagineAlt = T(ImmagineAlt); ImmagineUrl = T(ImmagineUrl); NuovoSlug = T(NuovoSlug);
        Data = T(Data); Categoria = T(Categoria); ParolaChiave = T(ParolaChiave); PubblicaIl = T(PubblicaIl);
        Corpo = PuliziaHtml.Pulisci((Corpo ?? "").Replace("\r\n", "\n"));
        var programma = Azione == "programma";
        var pubblica = Azione == "pubblica";
        DateTime? quando = null;
        if (programma)
        {
            if (!DateTime.TryParseExact(PubblicaIl, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var locale))
                Errori.Add("Per programmare la pubblicazione indica data e ora.");
            else
            {
                quando = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(locale, DateTimeKind.Unspecified), ConversazioniBea.Fuso);
                if (quando <= DateTime.UtcNow.AddMinutes(1)) Errori.Add("L'ora di pubblicazione deve essere nel futuro.");
                if (Corpo.Length < 50) Errori.Add("Il testo della news è troppo corto per programmarne la pubblicazione.");
            }
        }
        // un collega ha salvato la stessa news dopo che l'hai aperta?
        if (Esistente != null && !Forza && !string.IsNullOrEmpty(ModificataCaricata) && Esistente.Modificata != ModificataCaricata)
        {
            Conflitto = true;
            Errori.Add($"Nel frattempo {(string.IsNullOrEmpty(Esistente.ModificataDa) ? "qualcuno" : Esistente.ModificataDa)} ha salvato questa news ({IndexModel.DataOra(Esistente.Modificata)}). " +
                "Salvando ora sovrascrivi le sue modifiche: controlla e, se vuoi procedere, usa «Salva comunque».");
        }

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
        var chiave = $"{cat}/{slug}";
        var spostata = Esistente != null && Esistente.Chiave != chiave;
        if ((Esistente == null || spostata) && news.Any(n => n.Chiave == chiave))
            Errori.Add("Esiste già una news con questo indirizzo: cambia il titolo o lo slug.");

        (string Nome, byte[] Dati)? immagine = null;
        string? nuovaImmagine = null;
        if (FileImmagine is { Length: > 0 })
        {
            var (byteImg, est, errImg) = await LeggiImmagine(FileImmagine, ct);
            if (errImg != null) Errori.Add(errImg);
            else
            {
                var nomeFile = $"{slug}-{DateTime.UtcNow:yyyyMMddHHmmss}{est}";
                immagine = (nomeFile, byteImg!);
                nuovaImmagine = $"/img_news/{nomeFile}";
            }
        }
        if (Errori.Count > 0) { NuovoSlug = slug; await CaricaVersioni(ct); return Page(); }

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
        if (string.IsNullOrEmpty(ParolaChiave)) d.Remove("parolaChiave"); else d["parolaChiave"] = ParolaChiave;
        if (NonIndicizzare) d["noindex"] = true; else d.Remove("noindex");
        if (quando is { } q) d["pubblicaIl"] = q.ToString("yyyy-MM-ddTHH:mm:ssZ"); else d.Remove("pubblicaIl");
        if (Esistente == null)
        {
            d["importata"] = false;
            d["creata"] = ora;
            d["creataDa"] = NomeUtente;
        }
        d["modificata"] = ora;
        d["modificataDa"] = NomeUtente;

        if (immagine is { } im) await archivio.SalvaImmagine(im.Nome, im.Dati, NomeUtente, ct);
        await archivio.Salva(d, Esistente?.Chiave, NomeUtente, ct);

        var azione = Esistente == null ? "nuova" : "modifica";
        var stato = pubblica ? "pubblicata" : programma ? "programmata" : "bozza";
        await archivio.SalvaVersione(d, NomeUtente, $"{azione} ({stato})", ct);
        await generatore.GeneraTutto(ct);
        registro.Scrivi(User.Identity!.Name!, $"{azione} {stato}: {cat}/{slug}");
        TempData["Messaggio"] = pubblica
            ? $"News «{Titolo}» salvata e già online su {UrlSito}/news/{cat}/{slug}/"
            : programma ? $"News «{Titolo}» programmata: va online da sola {ConversazioniBea.Locale(quando!.Value):dddd d MMMM 'alle' HH:mm}."
            : $"Bozza «{Titolo}» salvata. Non è visibile sul sito finché non la pubblichi.";
        return RedirectToPage("/Modifica", new { cat, slug });
    }

    async Task<IActionResult> Elimina(CancellationToken ct)
    {
        if (Esistente == null) return RedirectToPage("/Index");
        if (!ConfermaEliminazione) { Errori.Add("Per eliminare la news spunta la conferma."); await CaricaVersioni(ct); return Page(); }
        await archivio.SalvaVersione(Esistente.Dati, NomeUtente, "eliminata (copia di sicurezza)", ct);
        await archivio.Elimina(Esistente.Chiave, ct);
        await generatore.GeneraTutto(ct);
        registro.Scrivi(User.Identity!.Name!, $"eliminata: {Esistente.Categoria}/{Esistente.Slug}");
        TempData["Messaggio"] = $"News «{Esistente.Titolo}» eliminata e tolta dal sito.";
        return RedirectToPage("/Index");
    }

    static async Task<(byte[]? Dati, string Est, string? Errore)> LeggiImmagine(IFormFile f, CancellationToken ct)
    {
        // sul server le immagini vengono alleggerite al caricamento: si accettano fino a 10 MB (3 MB altrove)
        var limite = OperatingSystem.IsWindows() ? 10 : 3;
        if (f.Length > limite * 1024 * 1024) return (null, "", $"L'immagine supera {limite} MB: riducila prima di caricarla.");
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
        if (est == null) return (null, "", "Formato immagine non supportato: usa JPG, PNG o WebP.");
        var (leggera, e) = RiduciImmagine.Riduci(b, est);
        return (leggera, e, null);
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
