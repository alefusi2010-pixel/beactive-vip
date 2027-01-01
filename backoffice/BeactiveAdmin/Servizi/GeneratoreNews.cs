using System.Net.Http.Json;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Servizi;

/// <summary>Una cartella in cui scrivere le pagine news: il sito (anteprima, noindex) o il pacchetto di produzione.</summary>
public sealed class UscitaNews
{
    /// <summary>Radice del sito: le pagine vanno in &lt;Cartella&gt;\news, le immagini caricate in &lt;Cartella&gt;\img_news.</summary>
    public string Cartella { get; set; } = "";
    /// <summary>Anteprima (www.beactive.vip): noindex e link alle pagine non rifatte verso www.beactive.it.</summary>
    public bool Anteprima { get; set; }
}

/// <summary>Genera le pagine news dal database: articoli, elenchi di categoria e pagina /news/.
/// Stessa logica di strumenti/news/genera.mjs (che usava i file JSON del repository), con i modelli in ModelliNews.</summary>
public sealed partial class GeneratoreNews(ArchivioNews archivio, IOptions<Opzioni> opzioni, IWebHostEnvironment env, ILogger<GeneratoreNews> log, IHttpClientFactory http)
{
    const string Base = "https://www.beactive.it";
    static readonly string[] Mesi = ["gennaio", "febbraio", "marzo", "aprile", "maggio", "giugno", "luglio", "agosto", "settembre", "ottobre", "novembre", "dicembre"];
    static readonly string[] Giorni = ["domenica", "lunedì", "martedì", "mercoledì", "giovedì", "venerdì", "sabato"];
    static readonly string[] GiorniBrevi = ["dom", "lun", "mar", "mer", "gio", "ven", "sab"];
    readonly SemaphoreSlim _sem = new(1, 1);

    public DateTime? UltimaGenerazione { get; private set; }

    /// <summary>Rigenera tutte le pagine news in tutte le cartelle configurate. Restituisce un riepilogo.</summary>
    public async Task<string> GeneraTutto(CancellationToken ct = default)
    {
        await _sem.WaitAsync(ct);
        try
        {
            var (tutte, _) = await archivio.Leggi(false, ct);
            var categorie = (await archivio.Impostazione("categorie", ct))?.AsArray() ?? new JsonArray();
            var indiceCfg = (await archivio.Impostazione("indice", ct))?.AsObject() ?? new JsonObject();
            var archivioJson = (await archivio.Impostazione("archivio", ct))?.AsObject() ?? new JsonObject();
            var immagini = await archivio.Immagini(ct);
            var guide = (await archivio.Impostazione("guide", ct))?.AsArray();
            var riepilogo = GeneraDa(tutte, categorie, indiceCfg, archivioJson, immagini, guide);
            UltimaGenerazione = DateTime.UtcNow;
            return riepilogo;
        }
        finally { _sem.Release(); }
    }

    /// <summary>Scrive subito un'immagine caricata dal back office in img_news di tutte le cartelle del sito
    /// (così si vede nell'editor e nell'anteprima prima ancora di salvare la news).</summary>
    public void ScriviImmagine(string nome, byte[] contenuto)
    {
        if (nome.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
        foreach (var u in opzioni.Value.Uscite())
        {
            try
            {
                var dir = Path.Combine(u.Cartella, "img_news");
                Directory.CreateDirectory(dir);
                var f = Path.Combine(dir, nome);
                if (!File.Exists(f)) File.WriteAllBytes(f, contenuto);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { log.LogWarning(e, "Immagine non scritta in {Cartella}", u.Cartella); }
        }
    }

    /// <summary>Genera e scrive le pagine a partire dai dati già letti (usato anche dalle verifiche).</summary>
    public string GeneraDa(IReadOnlyList<News> tutte, JsonArray categorie, JsonObject indiceCfg, JsonObject archivioJson, List<(string Nome, byte[] Contenuto)> immagini, JsonArray? guide = null)
    {
        var pagine = Componi(tutte, categorie, indiceCfg, archivioJson, guide, out var riepilogo);
        var ultimaModifica = UltimeModifiche(tutte);
        foreach (var u in opzioni.Value.Uscite())
        {
            try { Scrivi(u, pagine, categorie, immagini, ultimaModifica); }
            catch (Exception e) { log.LogError(e, "Pagine news non scritte in {Cartella}", u.Cartella); }
        }
        log.LogInformation("{Riepilogo}", riepilogo);
        return riepilogo;
    }

    // ---------------------------------------------------------------- composizione (uguale a genera.mjs)

    static string EscTesta(string? s) => (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#x27;");
    static string EscTesto(string? s) => (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    static string EscAttr(string? s) => (s ?? "").Replace("&", "&amp;").Replace("\"", "&quot;").Replace("<", "&lt;");

    static DateTime Giorno(string iso) => DateTime.ParseExact(iso, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    static string DataLunga(string iso) { var d = Giorno(iso); return $"{Giorni[(int)d.DayOfWeek]} {d.Day} {Mesi[d.Month - 1]} {d.Year}"; }
    static string DataBreve(string iso) { var d = Giorno(iso); return $"{GiorniBrevi[(int)d.DayOfWeek]} {d.Day} {Mesi[d.Month - 1]} {d.Year}"; }

    static string? Str(JsonObject o, string k) => o[k] is JsonValue v ? (v.TryGetValue<string>(out var s) ? s : v.ToJsonString()) : null;
    static bool Ha(JsonObject o, string k) => o.ContainsKey(k);
    static bool Vero(string? s) => !string.IsNullOrEmpty(s);
    static bool BoolUguale(JsonObject o, string k, bool val) => o[k] is JsonValue v && v.TryGetValue<bool>(out var b) && b == val;
    static double Num(JsonObject o, string k)
    {
        if (o[k] is not JsonValue v) return 0;
        if (v.TryGetValue<double>(out var d)) return d;
        return v.TryGetValue<string>(out var s) && double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d) ? d : 0;
    }

    sealed class Voce
    {
        public required JsonObject D { get; init; }
        public required string Url { get; init; }
        public bool Archivio { get; init; }
        public string? this[string k] => Str(D, k);
    }

    // Ordine: data più recente prima; a parità di data prima le news nuove (le più recenti in cima), poi l'ordine originale
    static int Confronta(Voce a, Voce b)
    {
        int c = string.CompareOrdinal(b["data"] ?? "0000-00-00", a["data"] ?? "0000-00-00");
        if (c != 0) return c;
        int ka = BoolUguale(a.D, "importata", false) || !Ha(a.D, "ordine") ? 1 : 0;
        int kb = BoolUguale(b.D, "importata", false) || !Ha(b.D, "ordine") ? 1 : 0;
        if (ka != kb) return kb.CompareTo(ka);
        c = string.CompareOrdinal(b["creata"] ?? "", a["creata"] ?? "");
        if (c != 0) return c;
        return (-Num(b.D, "ordine")).CompareTo(-Num(a.D, "ordine"));
    }

    // ---------------------------------------------------------------- immagini mancanti
    // Alcune news del vecchio sito hanno immagini che sul server non ci sono più: al loro posto si usa
    // la miniatura della stessa news o, se manca anche quella, l'immagine di un'altra news della stessa categoria
    // (scelta fissa per news, così non cambia a ogni generazione).

    HashSet<string> ImmaginiPresenti()
    {
        var dir = new[] { opzioni.Value.SitoProduzione, opzioni.Value.RadiceSito }
            .Select(r => Path.Combine(r ?? "", "img_news")).FirstOrDefault(Directory.Exists);
        return dir == null ? new(StringComparer.OrdinalIgnoreCase)
            : Directory.EnumerateFiles(dir).Select(Path.GetFileName).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Nome del file se l'immagine è nella cartella img_news del sito (anche con l'indirizzo completo), altrimenti null.</summary>
    static string? NomeImgNews(string? url)
    {
        if (!Vero(url)) return null;
        var m = ImgNews().Match(url!);
        return m.Success ? Uri.UnescapeDataString(m.Groups[1].Value.Split('?', '#')[0]) : null;
    }

    HashSet<string> _presenti = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Nome in img_news di un'immagine di blog.beactive.it (…/uploads/2022/12/foto.jpg → blog-2022-12-foto.jpg),
    /// stessa regola di strumenti/immagini/blog.py; null se non è un'immagine del blog.</summary>
    static string? NomeImmagineBlog(string? url)
    {
        if (!Vero(url)) return null;
        var m = ImgBlog().Match(url!);
        return m.Success ? $"blog-{m.Groups[1].Value}-{m.Groups[2].Value}-{Uri.UnescapeDataString(m.Groups[3].Value)}" : null;
    }

    /// <summary>Le immagini del blog già copiate (e alleggerite) in img_news si prendono dal sito.</summary>
    string? ImmagineLocale(string? url) =>
        NomeImmagineBlog(url) is { } n && _presenti.Contains(n) ? "/img_news/" + Uri.EscapeDataString(n).Replace("%2C", ",") : url;

    string CorpoLocale(string corpo) => ImgBlog().Replace(corpo, m => ImmagineLocale(m.Value) ?? m.Value);

    void SostituisciImmaginiMancanti(List<Voce> news)
    {
        var presenti = _presenti = ImmaginiPresenti();
        if (presenti.Count == 0) return;   // cartella non raggiungibile: meglio non toccare nulla
        // immagini del blog portate in img_news: nelle news (immagine, miniatura e testo) si usano quelle del sito
        for (var i = 0; i < news.Count; i++)
        {
            var v = news[i];
            var corpo = v["corpo"] ?? "";
            if (NomeImmagineBlog(v["immagine"]) == null && NomeImmagineBlog(v["miniatura"]) == null && !corpo.Contains("blog.beactive.it/wp-content")) continue;
            var d = v.D.DeepClone().AsObject();
            if (Vero(v["immagine"])) d["immagine"] = ImmagineLocale(v["immagine"]);
            if (Vero(v["miniatura"])) d["miniatura"] = ImmagineLocale(v["miniatura"]);
            if (corpo.Length > 0) d["corpo"] = CorpoLocale(corpo);
            news[i] = new Voce { D = d, Url = v.Url, Archivio = v.Archivio };
        }
        bool Ok(string? url) => Vero(url) && (NomeImgNews(url) is not { } f || presenti.Contains(f));
        var perCategoria = news.Where(v => Ok(v["immagine"]) && NomeImgNews(v["immagine"]) != null)
            .GroupBy(v => v["categoria"] ?? "").ToDictionary(g => g.Key, g => g.ToList());
        var tutte = perCategoria.Values.SelectMany(l => l).ToList();
        var sostituite = 0;
        for (var i = 0; i < news.Count; i++)
        {
            var v = news[i];
            var imgOk = Ok(v["immagine"]);
            var minOk = !Vero(v["miniatura"]) || Ok(v["miniatura"]);
            if (imgOk && minOk) continue;
            var d = v.D.DeepClone().AsObject();   // copia: i dati in memoria restano quelli salvati
            if (imgOk) d["miniatura"] = v["immagine"];
            // prima scelta: la miniatura della stessa news (stessa foto, più piccola)
            else if (Vero(v["miniatura"]) && Ok(v["miniatura"])) d["immagine"] = v["miniatura"];
            else
            {
                var pool = perCategoria.TryGetValue(v["categoria"] ?? "", out var l) && l.Count > 0 ? l : tutte;
                if (pool.Count == 0) { d.Remove("immagine"); d.Remove("miniatura"); }
                else
                {
                    var scelta = pool[(int)(ImprontaTesto(v.Url) % (uint)pool.Count)];
                    if (scelta.Url == v.Url && pool.Count > 1) scelta = pool[(pool.IndexOf(scelta) + 1) % pool.Count];
                    d["immagine"] = scelta["immagine"];
                    d["miniatura"] = Ok(scelta["miniatura"]) && Vero(scelta["miniatura"]) ? scelta["miniatura"] : scelta["immagine"];
                }
            }
            news[i] = new Voce { D = d, Url = v.Url, Archivio = v.Archivio };
            sostituite++;
        }
        if (sostituite > 0) log.LogInformation("News con immagine sostituita da un'altra della stessa categoria: {N}", sostituite);
    }

    /// <summary>Impronta stabile (FNV-1a) di un testo: la stessa a ogni avvio, a differenza di GetHashCode.</summary>
    static uint ImprontaTesto(string t)
    {
        var h = 2166136261u;
        foreach (var b in System.Text.Encoding.UTF8.GetBytes(t)) { h ^= b; h *= 16777619u; }
        return h;
    }

    static List<Voce> Ordina(IEnumerable<Voce> v) => v.OrderBy(x => x, Comparer<Voce>.Create(Confronta)).ToList();

    string Modello(string nome) => File.ReadAllText(Path.Combine(env.ContentRootPath, "ModelliNews", nome));

    static string Riempi(string tpl, Dictionary<string, string> valori) =>
        Segnaposto().Replace(tpl, m => valori.TryGetValue(m.Groups[1].Value, out var v) ? v : throw new InvalidOperationException($"Segnaposto senza valore: {m.Groups[1].Value}"));

    /// <summary>Pagine news per percorso relativo a /news/ ("" = indice, "web" = elenco, "web/slug" = articolo).</summary>
    Dictionary<string, string> Componi(IReadOnlyList<News> tutte, JsonArray categorie, JsonObject indiceCfg, JsonObject archivioJson, JsonArray? guide, out string riepilogo)
    {
        var cats = categorie.OfType<JsonObject>().ToList();
        string NomeCat(string id) => cats.FirstOrDefault(c => Str(c, "id") == id) is { } c ? Str(c, "nome") ?? id : id;

        var news = new List<Voce>();
        foreach (var n in tutte)
        {
            var d = n.Dati;
            if (Str(d, "stato") != "pubblicata") continue;
            if (!BoolUguale(d, "inElenchi", false) && !DataValida().IsMatch(Str(d, "data") ?? ""))
            { log.LogWarning("News senza data valida, non pubblicata: {Chiave}", n.Chiave); continue; }
            news.Add(new Voce { D = d, Url = $"/news/{n.Categoria}/{n.Slug}/" });
        }
        SostituisciImmaginiMancanti(news);
        // categorie usate dalle news ma assenti dalle impostazioni: senza pagina di categoria /news/<categoria>/
        // il server rispondeva 403 (es. beactivelab, vintech)
        foreach (var id in news.Select(v => v["categoria"] ?? "").Where(id => id.Length > 0).Distinct(StringComparer.Ordinal).ToList())
        {
            if (cats.Any(c => Str(c, "id") == id)) continue;
            var nome = NomeCategoriaPredefinito(id);
            cats.Add(new JsonObject
            {
                ["id"] = id, ["nome"] = nome, ["h1"] = $"News {nome}",
                ["titoloSeo"] = $"News {nome} | Beactive",
                ["descrizione"] = $"Le news {nome} di Beactive: guide e approfondimenti su fibra ottica, tecnologia e connessione.",
            });
        }

        var arch = archivioJson["elenchi"]?.AsArray().OfType<JsonObject>().ToList() ?? new();
        var elenchi = new Dictionary<string, List<Voce>>();
        foreach (var c in cats)
        {
            var id = Str(c, "id")!;
            // solo le news del database: le schede d'archivio portavano a pagine che il nuovo sito non ha
            elenchi[id] = Ordina(news.Where(n => n["categoria"] == id && !BoolUguale(n.D, "inElenchi", false)));
        }

        string Bottoni(string? attiva) =>
            $"<a class=\"nx-chip{(attiva == null ? " on" : "")}\" href=\"/news/\">Tutte <span>{elenchi.Values.Sum(l => l.Count)}</span></a>" +
            string.Concat(cats.Where(c => elenchi[Str(c, "id")!].Count > 0).Select(c => $"<a class=\"nx-chip{(attiva == Str(c, "id") ? " on" : "")}\" href=\"/news/{Str(c, "id")}/\">{EscTesto(Str(c, "nome"))} <span>{elenchi[Str(c, "id")!].Count}</span></a>"));
        static string Meta(string? d) => Vero(d) ? $"<meta name=\"description\" content=\"{EscTesta(d)}\">\n" : "";
        static string Briciole(params (string T, string? U)[] voci) =>
            "<nav aria-label=\"Percorso\" class=\"crumbs wrap\"><ol>" + string.Concat(voci.Select(v => v.U != null
                ? $"<li><a href=\"{v.U}\">{EscTesto(v.T)}</a></li>" : $"<li aria-current=\"page\">{EscTesto(v.T)}</li>")) + "</ol></nav>";
        // lo stesso percorso per Google: BreadcrumbList in <head> (come aggiungiBriciole in strumenti/inserti.mjs);
        // l'ultima voce è la pagina stessa, con il titolo intero anche quando quello visibile è accorciato
        static string ConBriciole(string html, string canonical, params (string T, string? U)[] voci)
        {
            var elementi = new JsonArray();
            foreach (var (t, u) in voci)
                elementi.Add(new JsonObject { ["@type"] = "ListItem", ["position"] = elementi.Count + 1, ["name"] = Regex.Replace(t, @"\s+", " ").Trim(), ["item"] = u == null ? canonical : Base + u });
            var dati = new JsonObject { ["@context"] = "https://schema.org", ["@type"] = "BreadcrumbList", ["itemListElement"] = elementi };
            var fine = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
            // ToJsonString codifica < e > come \u003C e \u003E: un titolo non può chiudere lo script
            return fine < 0 ? html : html.Insert(fine, $"<script type=\"application/ld+json\">{dati.ToJsonString()}</script>\n");
        }

        string TitoloVoce(Voce x) => x.Archivio ? x["titolo"] ?? "" : (Vero(x["titoloElenco"]) ? x["titoloElenco"]! : x["titolo"] ?? "");
        string DataBreveSenzaGiorno(string iso) { var d = Giorno(iso); return $"{d.Day} {Mesi[d.Month - 1]} {d.Year}"; }
        static string Estratto(string? t, int max = 150)
        {
            t = (t ?? "").Trim();
            if (t.Length <= max) return t;
            var i = t.LastIndexOf(' ', max);
            return t[..(i > 60 ? i : max)].TrimEnd(',', ';', ':', '.', ' ') + "…";
        }
        string Scheda(Voce x, bool grande = false, bool conCategoria = true)
        {
            var img = Vero(x["miniatura"]) ? x["miniatura"] : x["immagine"];
            if (grande && Vero(x["immagine"])) img = x["immagine"];
            var alt = Vero(x["miniaturaAlt"]) ? x["miniaturaAlt"] : Vero(x["titoloElenco"]) ? x["titoloElenco"] : x["titolo"];
            var cat = x["categoria"] ?? "";
            var meta = (conCategoria ? $"<a class=\"nx-cat\" href=\"/news/{cat}/\">{EscTesto(NomeCat(cat))}</a>" : "")
                + (Vero(x["data"]) ? $"<time datetime=\"{x["data"]}\">{DataBreveSenzaGiorno(x["data"]!)}</time>" : "");
            var im = Vero(img) ? $"<a class=\"nx-img\" href=\"{x.Url}\" tabindex=\"-1\" aria-hidden=\"true\"><img alt=\"{EscAttr(alt)}\" src=\"{EscAttr(img)}\" loading=\"lazy\"/></a>" : "";
            var desc = Estratto(Vero(x["descrizione"]) ? x["descrizione"] : x["sottotitolo"], grande ? 220 : 150);
            return $"<article class=\"nx-card{(grande ? " nx-top" : "")}\">{im}<div class=\"nx-in\"><p class=\"nx-meta\">{meta}</p><h2><a href=\"{x.Url}\">{EscTesto(TitoloVoce(x))}</a></h2>"
                + (desc.Length > 0 ? $"<p class=\"nx-desc\">{EscTesto(desc)}</p>" : "") + $"<a class=\"nx-more\" href=\"{x.Url}\" aria-label=\"Leggi: {EscAttr(TitoloVoce(x))}\">Leggi →</a></div></article>";
        }
        // griglia: le prime 'visibili' subito, le altre dentro "Mostra altre" (sempre nella pagina, anche per Google)
        string Griglia(IEnumerable<Voce> voci, int visibili, bool conCategoria)
        {
            var l = voci.ToList();
            var html = $"<div class=\"nx-grid\">{string.Concat(l.Take(visibili).Select(v => Scheda(v, false, conCategoria)))}</div>";
            if (l.Count > visibili)
                html += $"<details class=\"nx-altre\"><summary>Mostra altre {l.Count - visibili} news</summary><div class=\"nx-grid\">{string.Concat(l.Skip(visibili).Select(v => Scheda(v, false, conCategoria)))}</div></details>";
            return html;
        }

        var pagine = new Dictionary<string, string>();

        // articoli
        var tplArt = Modello("articolo.html");
        // link interni automatici verso le pagine da spingere (keyword scelte con Search Console)
        var linkInterni = LinkInterni.DaFile(Path.Combine(env.ContentRootPath, "ModelliNews", "link-interni.json"), log);
        var titoliPerUrl = news.GroupBy(v => v.Url.ToLowerInvariant()).ToDictionary(g => g.Key, g => TitoloVoce(g.First()));
        foreach (var n in news)
        {
            var catId = n["categoria"]!;
            var cat = NomeCat(catId);
            var titolo = n["titolo"] ?? "";
            var hero = $"<section class=\"hero\"><div class=\"wrap\"><div class=\"hero-text\"><p class=\"eyebrow\">{EscTesto(cat)}</p><h1>{EscTesto(titolo)}</h1>"
                + (Vero(n["sottotitolo"]) ? $"<h2>{EscTesto(n["sottotitolo"])}</h2>" : "")
                + (Vero(n["data"]) ? $"<time class=\"date\" datetime=\"{n["data"]}\">{DataBreve(n["data"]!)}</time>" : "")
                + "</div>"
                + (Vero(n["immagine"]) ? $"<div class=\"hero-media\"><img alt=\"{EscAttr(Vero(n["immagineAlt"]) ? n["immagineAlt"] : titolo)}\" src=\"{EscAttr(n["immagine"])}\"/></div>" : "")
                + "</div></section>";
            var altre = (elenchi.TryGetValue(catId, out var el) ? el : new()).Where(x => x.Url != n.Url).Take(6);
            var boxAltre = $"<div class=\"aside-box\"><p class=\"h\">Altre news {EscTesto(cat)}</p><ul>{string.Concat(altre.Select(x => $"<li><a href=\"{x.Url}\">{EscTesto(TitoloVoce(x))}</a></li>"))}</ul><p style=\"margin:12px 0 0\"><a href=\"/news/{catId}/\">Tutte le news {EscTesto(cat)} →</a></p></div>";
            pagine[$"{catId}/{n["slug"]}"] = ConBriciole(Riempi(tplArt, new()
            {
                ["titoloSeo"] = EscTesta(Vero(n["titoloSeo"]) ? n["titoloSeo"] : titolo),
                // senza descrizione: sottotitolo, altrimenti l'inizio del testo (Google mostra circa 155 caratteri)
                ["metaDescrizione"] = Meta(Vero(n["descrizione"]) ? n["descrizione"]
                    : Vero(n["sottotitolo"]) ? Estratto(n["sottotitolo"], 155)
                    : Estratto(System.Net.WebUtility.HtmlDecode(Regex.Replace(Regex.Replace(n["corpo"] ?? "", @"<figure>[\s\S]*?</figure>|<[^>]+>", " "), @"\s+", " ")), 155))
                    // news con poco traffico: visibile sul sito ma fuori da Google (e dalla sitemap delle news)
                    + (n.D["noindex"] is JsonValue ni && ni.TryGetValue<bool>(out var noi) && noi ? "<meta name=\"robots\" content=\"noindex, follow\">\n" : ""),
                ["canonical"] = Base + CodificaUrl(n.Url),
                ["briciole"] = Briciole(("Home", "/"), ("News", "/news/"), (cat, $"/news/{catId}/"), (titolo.Length > 70 ? titolo[..70] : titolo, null)),
                ["hero"] = hero,
                ["corpo"] = linkInterni.Applica(AltImmaginiLinkate(n["corpo"] ?? "", titoliPerUrl), n.Url),
                ["altre"] = boxAltre,
            }), Base + CodificaUrl(n.Url), ("Home", "/"), ("News", "/news/"), (cat, $"/news/{catId}/"), (titolo, null));
        }

        // elenchi di categoria
        var tplEl = Modello("elenco.html");
        foreach (var c in cats)
        {
            var id = Str(c, "id")!;
            pagine[id] = ConBriciole(Riempi(tplEl, new()
            {
                ["titoloSeo"] = EscTesta(Str(c, "titoloSeo")),
                ["metaDescrizione"] = Meta(Str(c, "descrizione")) + (Vero(Str(c, "robots")) ? $"<meta name=\"robots\" content=\"{EscTesta(Str(c, "robots"))}\">\n" : ""),
                ["canonical"] = $"{Base}/news/{id}/",
                ["briciole"] = Briciole(("Home", "/"), ("News", "/news/"), (Str(c, "nome") ?? id, null)),
                ["h1"] = EscTesto(Str(c, "h1")),
                ["intro"] = EscTesto($"Guide e notizie della categoria {Str(c, "nome")}: {elenchi[id].Count} articoli della redazione Beactive."),
                ["bottoni"] = Bottoni(id),
                ["schede"] = elenchi[id].Count == 0 ? "<p class=\"nx-vuoto\">Nessuna news in questa categoria, per ora.</p>" : Griglia(elenchi[id], 24, false),
            }), $"{Base}/news/{id}/", ("Home", "/"), ("News", "/news/"), (Str(c, "nome") ?? id, null));
        }

        // Guide: articoli del blog (attivazione, servizio, assistenza) e configurazione del router, dalla tabella NewsImpostazioni
        string SezioneGuide()
        {
            var g = guide?.OfType<JsonObject>().ToList() ?? new();
            if (g.Count == 0) return "";
            var serv = g.Where(x => Str(x, "gruppo") == "servizio").ToList();
            var rout = g.Where(x => Str(x, "gruppo") == "router").ToList();
            var sb = new System.Text.StringBuilder("<section class=\"nx-guide\" id=\"guide\"><h2 class=\"nx-tit\">Le guide Beactive</h2><p class=\"nx-guide-sub\">Risposte pratiche su attivazione, servizio, assistenza e configurazione del router.</p>");
            if (serv.Count > 0)
            {
                sb.Append("<h3 class=\"nx-gh\">Attivazione, servizio e assistenza</h3><div class=\"nx-ggrid\">");
                for (var i = 0; i < serv.Count; i++)
                {
                    var x = serv[i];
                    if (i == 9) sb.Append($"</div><details class=\"nx-altre nx-galtre\"><summary>Mostra altre {serv.Count - 9} guide</summary><div class=\"nx-ggrid\">");
                    var img = ImmagineLocale(Str(x, "immagine"));
                    sb.Append($"<a class=\"nx-g\" href=\"{EscAttr(Str(x, "url"))}\">")
                      .Append(Vero(img) ? $"<span class=\"nx-gimg\"><img alt=\"\" src=\"{EscAttr(img)}\" loading=\"lazy\"/></span>" : "")
                      .Append($"<span class=\"nx-gt\"><b>{EscTesto(Str(x, "titolo"))}</b>{(Vero(Str(x, "descrizione")) ? $"<small>{EscTesto(Estratto(Str(x, "descrizione"), 110))}</small>" : "")}</span></a>");
                }
                sb.Append(serv.Count > 9 ? "</div></details>" : "</div>");
            }
            if (rout.Count > 0)
            {
                sb.Append("<h3 class=\"nx-gh\">Configurare il router</h3><div class=\"nx-rgrid\">");
                foreach (var x in rout)
                    sb.Append($"<a class=\"nx-r\" href=\"{EscAttr(Str(x, "url"))}\"><span class=\"nx-ric\" aria-hidden=\"true\"><svg viewBox=\"0 0 24 24\"><rect x=\"3\" y=\"13\" width=\"18\" height=\"7\" rx=\"2\"/><path d=\"M7 16.5h.01M11 16.5h.01M8 9.5a6 6 0 0 1 8 0M5.5 7a9.5 9.5 0 0 1 13 0M12 13v-1.5\"/></svg></span>{EscTesto(Str(x, "titolo"))}</a>");
                sb.Append("</div>");
            }
            return sb.Append("</section>").ToString();
        }

        // pagina /news/: tutte le news del database, la più recente in evidenza
        var tutteOrd = Ordina(news.Where(n => !BoolUguale(n.D, "inElenchi", false)));
        var schedeIndice = tutteOrd.Count == 0 ? "<p class=\"nx-vuoto\">Nessuna news pubblicata.</p>"
            : $"<div class=\"nx-lead\">{Scheda(tutteOrd[0], true)}<div class=\"nx-side\"><p class=\"nx-h\">Le più recenti</p><ul>"
              + string.Concat(tutteOrd.Skip(1).Take(5).Select(v => $"<li><a href=\"{v.Url}\">{EscTesto(TitoloVoce(v))}</a><span>{EscTesto(NomeCat(v["categoria"] ?? ""))}{(Vero(v["data"]) ? " · " + DataBreveSenzaGiorno(v["data"]!) : "")}</span></li>"))
              + "</ul></div></div>" + SezioneGuide() + "<h2 class=\"nx-tit\">Tutte le news</h2>" + Griglia(tutteOrd.Skip(1), 24, true);
        var voci = tutteOrd;
        pagine[""] = ConBriciole(Riempi(Modello("indice.html"), new()
        {
            ["titoloSeo"] = EscTesta(Str(indiceCfg, "titoloSeo")),
            ["metaDescrizione"] = Meta(Str(indiceCfg, "descrizione")),
            ["canonical"] = $"{Base}/news/",
            ["briciole"] = Briciole(("Home", "/"), ("News", null)),
            ["h1"] = EscTesto(Str(indiceCfg, "h1")),
            ["intro"] = "Guide pratiche e notizie su fibra, Wi-Fi, app e tecnologia, scritte dalla redazione Beactive.",
            ["bottoni"] = Bottoni(null) + (guide is { Count: > 0 } ? $"<a class=\"nx-chip nx-chip-g\" href=\"#guide\">Guide <span>{guide.Count}</span></a>" : ""),
            ["schede"] = schedeIndice,
        }), $"{Base}/news/", ("Home", "/"), ("News", null));

        riepilogo = $"News: {news.Count} pagine, {cats.Count} elenchi, indice con {voci.Count} news";
        return pagine;
    }

    // ---------------------------------------------------------------- scrittura su disco

    /// <summary>Data dell'ultima modifica per la sitemap (lastmod), per chiave di pagina ("cat/slug", "cat", "" = /news/):
    /// news = ultima modifica dal back office o, se manca, data di pubblicazione; elenchi e /news/ = la news più recente che contengono.</summary>
    static Dictionary<string, string> UltimeModifiche(IReadOnlyList<News> tutte)
    {
        var ultimaModifica = new Dictionary<string, string>(StringComparer.Ordinal);
        void Piu(string chiave, string data)
        {
            if (!ultimaModifica.TryGetValue(chiave, out var x) || string.CompareOrdinal(data, x) > 0) ultimaModifica[chiave] = data;
        }
        foreach (var n in tutte)
        {
            if (n.Stato != "pubblicata") continue;
            var dm = DateTime.TryParse(n.Modificata, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var m)
                ? m.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
            var dp = DataValida().IsMatch(n.Data ?? "") ? n.Data : null;
            var d = dm != null && (dp == null || string.CompareOrdinal(dm, dp) > 0) ? dm : dp;
            if (d == null) continue;
            Piu($"{n.Categoria}/{n.Slug}", d);
            Piu(n.Categoria, d);
            Piu("", d);
        }
        return ultimaModifica;
    }

    void Scrivi(UscitaNews u, Dictionary<string, string> pagine, JsonArray categorie, List<(string Nome, byte[] Contenuto)> immagini, Dictionary<string, string> ultimaModifica)
    {
        var radice = opzioni.Value.RadiceSito;
        var outNews = Path.Combine(u.Cartella, "news");
        Directory.CreateDirectory(outNews);

        // immagini caricate dal back office
        var dirImg = Path.Combine(u.Cartella, "img_news");
        foreach (var (nome, contenuto) in immagini)
        {
            if (nome.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) continue;
            var f = Path.Combine(dirImg, nome);
            if (File.Exists(f) && new FileInfo(f).Length == contenuto.Length) continue;
            Directory.CreateDirectory(dirImg);
            File.WriteAllBytes(f, contenuto);
        }

        var tagAssistente = TagAssistente(radice);
        var tagConsenso = TagScript(radice, "consenso.js");
        var gaming = LeggiParziale("opzione-gaming.html");
        var versioneCss = Impronta(Path.Combine(radice, "assets", "site.css"));
        var versioneJs = Impronta(Path.Combine(radice, "assets", "site.js"));
        var generate = pagine.Keys.Select(k => k.Length == 0 ? "/news/" : $"/news/{k}/").ToHashSet();
        var perSitemap = new List<string>();
        // misure delle immagini: in img_news della cartella di uscita o nel resto del sito
        var dimensioni = new DimensioniImmagini(u.Cartella, radice);

        foreach (var (rel, testo) in pagine)
        {
            var html = testo;
            if (versioneCss != null) html = VersioneCss().Replace(html, $"/assets/site.css?v={versioneCss}");
            if (versioneJs != null) html = VersioneJs().Replace(html, $"/assets/site.js?v={versioneJs}");
            html = AggiungiGaming(html, gaming);
            // immagini delle news del vecchio server, copiate in img_news del sito (workflow "Copia immagini news")
            html = Regex.Replace(html, @"https?://(www\.)?beactive\.it/img_news/", "/img_news/", RegexOptions.IgnoreCase);
            html = dimensioni.Aggiungi(html);
            // consenso cookie: Tag Manager e Analytics solo dopo il consenso (come strumenti/inserti.mjs)
            if (tagConsenso != null && !html.Contains("/assets/consenso.js")) html = Regex.Replace(html, "</head>", tagConsenso + "</head>", RegexOptions.IgnoreCase);
            if (tagAssistente != null && !html.Contains("/assets/assistente.js")) html = Regex.Replace(html, "</body>", tagAssistente + "</body>", RegexOptions.IgnoreCase);
            if (u.Anteprima)
            {
                html = RobotsMeta().Replace(html, "");
                html = html.Replace("<meta charset=\"utf-8\">", "<meta charset=\"utf-8\">\n<meta name=\"robots\" content=\"noindex, nofollow\">");
                html = LinkAnteprima(html, p => generate.Contains(p) || EsisteNelSito(radice, p));
            }
            if (!u.Anteprima && !NoIndex().IsMatch(html)) perSitemap.Add(rel);
            var f = Path.Combine(outNews, rel.Replace('/', Path.DirectorySeparatorChar), "index.html");
            Directory.CreateDirectory(Path.GetDirectoryName(f)!);
            var nuovo = Encoding.UTF8.GetBytes(html);
            if (!File.Exists(f) || !File.ReadAllBytes(f).AsSpan().SequenceEqual(nuovo)) File.WriteAllBytes(f, nuovo);
        }

        // cartelle di news tolte (o tornate in bozza)
        var attese = pagine.Keys.Where(k => k.Contains('/')).ToHashSet();
        foreach (var c in categorie.OfType<JsonObject>())
        {
            var id = Str(c, "id")!;
            var dir = Path.Combine(outNews, id);
            if (!Directory.Exists(dir)) continue;
            foreach (var s in Directory.GetDirectories(dir))
                if (!attese.Contains($"{id}/{Path.GetFileName(s)}")) Directory.Delete(s, true);
        }

        // sitemap delle news per il sito di produzione, /news/sitemap.xml (robots.txt la indica accanto a sitemap.xml):
        // solo le pagine indicizzabili, aggiornata a ogni pubblicazione dal back office
        if (!u.Anteprima)
        {
            var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");
            foreach (var rel in perSitemap.Order(StringComparer.Ordinal))
            {
                var pag = rel.Length == 0 ? "/news/" : $"/news/{rel}/";
                xml.Append("  <url><loc>").Append(System.Security.SecurityElement.Escape(SitoPubblico + CodificaUrl(pag))).Append("</loc>");
                if (ultimaModifica.TryGetValue(rel, out var lm)) xml.Append("<lastmod>").Append(lm).Append("</lastmod>");
                xml.Append("</url>\n");
            }
            xml.Append("</urlset>\n");
            var fs = Path.Combine(outNews, "sitemap.xml"); // in /news/: il back office scrive solo lì e la pubblicazione non la cancella
            var nuova = Encoding.UTF8.GetBytes(xml.ToString());
            if (!File.Exists(fs) || !File.ReadAllBytes(fs).AsSpan().SequenceEqual(nuova))
            {
                var prima = File.Exists(fs) ? File.ReadAllText(fs) : null;
                File.WriteAllBytes(fs, nuova);
                if (prima != null) AvvisaIndexNow(u.Cartella, prima, xml.ToString());
            }
        }
    }

    /// <summary>IndexNow (Bing e altri motori): invia le news nuove, cambiate (lastmod) o tolte rispetto alla sitemap precedente.
    /// La chiave è il file &lt;32 cifre esadecimali&gt;.txt nella radice del sito di produzione. Non blocca la generazione.</summary>
    void AvvisaIndexNow(string cartellaSito, string prima, string dopo)
    {
        static Dictionary<string, string> Voci(string x) => VoceSitemap().Matches(x).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value, StringComparer.Ordinal);
        var v = Voci(prima); var n = Voci(dopo);
        if (v.Count == 0) return; // prima sitemap senza confronto possibile
        var urls = n.Where(x => !v.TryGetValue(x.Key, out var lm) || (x.Value.Length > 0 && x.Value != lm)).Select(x => x.Key)
            .Concat(v.Keys.Where(k => !n.ContainsKey(k))).Select(System.Net.WebUtility.HtmlDecode).Take(10000).ToList();
        if (urls.Count == 0) return;
        var chiave = Directory.EnumerateFiles(cartellaSito, "*.txt").Select(Path.GetFileNameWithoutExtension).FirstOrDefault(f => f != null && ChiaveIndexNow().IsMatch(f));
        if (chiave == null) { log.LogInformation("IndexNow: chiave non trovata in {Cartella}", cartellaSito); return; }
        var host = new Uri(SitoPubblico).Host;
        _ = Task.Run(async () =>
        {
            try
            {
                using var c = http.CreateClient();
                c.Timeout = TimeSpan.FromSeconds(30);
                var r = await c.PostAsJsonAsync("https://api.indexnow.org/indexnow",
                    new { host, key = chiave, keyLocation = $"{SitoPubblico}/{chiave}.txt", urlList = urls });
                log.LogInformation("IndexNow: {Numero} news inviate, risposta {Stato}", urls.Count, (int)r.StatusCode);
            }
            catch (Exception e) { log.LogWarning(e, "IndexNow non raggiungibile"); }
        });
    }

    const string SitoPubblico = "https://www.beactive.it";

    /// <summary>Nome leggibile di una categoria che non è nelle impostazioni (beactivelab → BeactiveLab).</summary>
    static string NomeCategoriaPredefinito(string id) => id switch
    {
        "beactivelab" => "BeactiveLab",
        "vintech" => "Vintech",
        "social-network" => "Social network",
        _ => id.Length == 0 ? id : char.ToUpperInvariant(id[0]) + id[1..].Replace('-', ' '),
    };

    /// <summary>Link nel testo delle news fatti solo di un'immagine senza alt: l'alt diventa il titolo della news
    /// di destinazione o un nome ricavato dall'indirizzo, così il link ha un testo per Google e per gli screen reader.</summary>
    static string AltImmaginiLinkate(string corpo, Dictionary<string, string> titoli) =>
        LinkConImmagine().Replace(corpo, m =>
        {
            var interno = m.Groups["interno"].Value;
            if (Regex.Replace(Regex.Replace(interno, "<[^>]+>", ""), @"&nbsp;|\s", "").Length > 0) return m.Value; // il link ha già un testo
            var imgs = Regex.Matches(interno, "<img\\b[^>]*>", RegexOptions.IgnoreCase);
            if (imgs.Count != 1) return m.Value;
            var img = imgs[0].Value;
            var alt = AltImg().Match(img);
            if (alt.Success && alt.Groups[1].Value.Trim().Length > 0) return m.Value;
            var percorso = Regex.Replace(m.Groups["href"].Value, @"^https?://(www\.)?beactive\.it", "", RegexOptions.IgnoreCase).Split('?', '#')[0];
            if (!percorso.StartsWith('/')) return m.Value; // link esterni: non si inventa il testo
            if (!percorso.EndsWith('/')) percorso += "/";
            string chiave;
            try { chiave = Uri.UnescapeDataString(percorso).ToLowerInvariant(); } catch (UriFormatException) { chiave = percorso.ToLowerInvariant(); }
            var testo = titoli.TryGetValue(chiave, out var t) ? t : NomeDaPercorso(percorso);
            if (testo.Length == 0) return m.Value;
            var nuova = alt.Success ? AltImg().Replace(img, $"alt=\"{EscAttr(testo)}\"", 1) : "<img alt=\"" + EscAttr(testo) + "\"" + img[4..];
            return m.Value.Replace(img, nuova);
        });

    static string NomeDaPercorso(string percorso)
    {
        var parti = percorso.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parti.Length == 0) return "Beactive";
        var s = parti[^1].Replace('-', ' ').Trim();
        return s.Length == 0 ? "" : char.ToUpperInvariant(s[0]) + s[1..];
    }

    /// <summary>Come encodeURI di JavaScript (quello della sitemap statica): codifica solo spazi, accenti e simili.</summary>
    static string CodificaUrl(string percorso)
    {
        var sb = new StringBuilder();
        Span<byte> b = stackalloc byte[4];
        foreach (var r in percorso.EnumerateRunes())
        {
            if (r.IsAscii && (char.IsAsciiLetterOrDigit((char)r.Value) || "-_.!~*'();/?:@&=+$,#".Contains((char)r.Value))) { sb.Append((char)r.Value); continue; }
            var n = r.EncodeToUtf8(b);
            for (var i = 0; i < n; i++) sb.Append('%').Append(b[i].ToString("X2"));
        }
        return sb.ToString();
    }

    string? LeggiParziale(string nome)
    {
        var f = Path.Combine(env.ContentRootPath, "ModelliNews", nome);
        return File.Exists(f) ? File.ReadAllText(f).Trim() + "\n" : null;
    }

    static string? Impronta(string file, int lunghezza = 8)
    {
        if (!File.Exists(file)) return null;
        return Convert.ToHexStringLower(MD5.HashData(File.ReadAllBytes(file)))[..lunghezza];
    }

    static string? TagScript(string radice, string nome)
    {
        var f = Path.Combine(radice, "assets", nome);
        if (!File.Exists(f)) return null;
        var v = Convert.ToHexStringLower(SHA1.HashData(File.ReadAllBytes(f)))[..10];
        return $"<script src=\"/assets/{nome}?v={v}\" defer></script>\n";
    }

    static string? TagAssistente(string radice)
    {
        var f = Path.Combine(radice, "assets", "assistente.js");
        if (!File.Exists(f)) return null;
        var v = Convert.ToHexStringLower(SHA1.HashData(File.ReadAllBytes(f)))[..10];
        return $"<script src=\"/assets/assistente.js?v={v}\" defer></script>\n";
    }

    // Opzione Gaming subito sotto le offerte (come strumenti/inserti.mjs)
    static string AggiungiGaming(string html, string? gaming)
    {
        if (gaming == null || html.Contains("id=\"opzione-gaming\"")) return html;
        var off = html.IndexOf("class=\"offers\"", StringComparison.Ordinal);
        if (off < 0) return html;
        var fine = html.IndexOf("<p class=\"fine\">", off, StringComparison.Ordinal);
        if (fine < 0) return html;
        var chiude = html.IndexOf("</p>", fine, StringComparison.Ordinal);
        return chiude < 0 ? html : html[..(chiude + 4)] + "\n" + gaming + html[(chiude + 4)..];
    }

    static bool EsisteNelSito(string radice, string percorso)
    {
        var p = Uri.UnescapeDataString(percorso.Split('?', '#')[0]).TrimStart('/');
        if (p.Contains("..")) return false;
        var f = Path.Combine(radice, p.Replace('/', Path.DirectorySeparatorChar));
        return p.Length == 0 || p.EndsWith('/') ? File.Exists(Path.Combine(f, "index.html")) : File.Exists(f) || File.Exists(Path.Combine(f, "index.html"));
    }

    // Anteprima: link assoluti a pagine presenti → relativi; link e immagini a pagine non rifatte → www.beactive.it (come build-static.mjs)
    static string LinkAnteprima(string html, Func<string, bool> esiste)
    {
        html = LinkBlog().Replace(html, m => { var p = "/blog" + (m.Groups[1].Success ? m.Groups[1].Value : "/"); return esiste(p) ? $"href=\"{p}\"" : m.Value; });
        html = LinkAssoluti().Replace(html, m => { var p = m.Groups[1].Success ? m.Groups[1].Value : "/"; return esiste(p) ? $"href=\"{p}\"" : m.Value; });
        html = LinkRelativi().Replace(html, m => esiste(m.Groups[1].Value) ? m.Value : $"href=\"{Base}{m.Groups[1].Value}{m.Groups[2].Value}\"");
        html = Immagini().Replace(html, m => esiste(m.Groups[1].Value) ? m.Value : $"src=\"{Base}{m.Groups[1].Value}\"");
        return html;
    }

    [GeneratedRegex(@"\{\{(\w+)\}\}")] private static partial Regex Segnaposto();
    [GeneratedRegex(@"<a\b[^>]*\bhref=""(?<href>[^""]+)""[^>]*>(?<interno>(?:(?!</a>).)*?<img\b(?:(?!</a>).)*)</a>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex LinkConImmagine();
    [GeneratedRegex(@"\balt\s*=\s*""([^""]*)""", RegexOptions.IgnoreCase)]
    private static partial Regex AltImg();
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$")] private static partial Regex DataValida();
    [GeneratedRegex(@"<loc>([^<]+)</loc>(?:<lastmod>([^<]+)</lastmod>)?")] private static partial Regex VoceSitemap();
    [GeneratedRegex(@"^[0-9a-f]{32}$")] private static partial Regex ChiaveIndexNow();
    [GeneratedRegex(@"/assets/site\.css\?v=[0-9a-f]+")] private static partial Regex VersioneCss();
    [GeneratedRegex(@"/assets/site\.js\?v=[0-9a-f]+")] private static partial Regex VersioneJs();
    [GeneratedRegex("<meta name=\"robots\" content=\"[^\"]*\">\n?")] private static partial Regex RobotsMeta();
    [GeneratedRegex("<meta name=\"robots\" content=\"[^\"]*noindex", RegexOptions.IgnoreCase)] private static partial Regex NoIndex();
    [GeneratedRegex(@"^(?:https?:)?(?://(?:www\.)?beactive\.(?:it|vip))?/img_news/([^/]+)$", RegexOptions.IgnoreCase)] private static partial Regex ImgNews();
    [GeneratedRegex(@"https?://blog\.beactive\.it/wp-content/uploads/(\d{4})/(\d{2})/([^""'\s)<>\\]+)", RegexOptions.IgnoreCase)] private static partial Regex ImgBlog();
    [GeneratedRegex("href=\"https://blog\\.beactive\\.it(/[^\"]*)?\"")] private static partial Regex LinkBlog();
    [GeneratedRegex("href=\"https://www\\.beactive\\.it(/[^\"]*)?\"")] private static partial Regex LinkAssoluti();
    [GeneratedRegex("href=\"(/[^\"#]*)(#[^\"]*)?\"")] private static partial Regex LinkRelativi();
    [GeneratedRegex("src=\"(/[^\"]+)\"")] private static partial Regex Immagini();
}
