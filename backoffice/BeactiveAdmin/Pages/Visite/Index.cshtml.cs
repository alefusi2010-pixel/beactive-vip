using System.Globalization;
using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages.Visite;

/// <summary>Visite → il comportamento dei visitatori del sito, giorno per giorno.</summary>
public class IndexModel(Servizi.Visite visite) : PageModel
{
    public static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    [BindProperty(SupportsGet = true)] public string? Giorno { get; set; }
    [BindProperty(SupportsGet = true)] public string? Filtro { get; set; }
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    // tabella "Pagine viste": ricerca, righe per pagina, numero di pagina
    [BindProperty(SupportsGet = true)] public string? Pq { get; set; }
    [BindProperty(SupportsGet = true)] public int? Pn { get; set; }
    [BindProperty(SupportsGet = true)] public int? Pp { get; set; }
    // grafico fonte / mezzo: giorno scelto (vuoto), 7 o 30 giorni fino al giorno scelto
    [BindProperty(SupportsGet = true)] public int? Op { get; set; }
    public int GiorniOrigini => Op is 7 or 30 ? Op.Value : 1;
    public List<Servizi.Visite.Origine> Origini { get; private set; } = [];
    public static readonly int[] RighePossibili = [10, 50, 100, 200, 500];
    public int Righe => Pn is { } n && RighePossibili.Contains(n) ? n : 50;
    public int PagineTotali { get; private set; }
    public int PagineTrovate { get; private set; }
    public int PaginaCorrente { get; private set; } = 1;
    public int PaginaUltima => Math.Max(1, (PagineTrovate + Righe - 1) / Righe);

    public bool Disponibile { get; private set; }
    public List<Servizi.Visite.GiornoVisite> Giorni { get; private set; } = [];
    public DateOnly Scelto { get; private set; }
    public Servizi.Visite.Consensi Consensi { get; private set; } = new(0, 0, 0, 0);
    public List<Servizi.Visite.Sessione> Tutte { get; private set; } = [];
    public List<Servizi.Visite.Sessione> Elenco { get; private set; } = [];
    public List<(string Pagina, int Viste, int SecondiMedi, int ScrollMedio)> Pagine { get; private set; } = [];
    public List<(int Passo, int Visite, int SecondiMedi)> Shop { get; private set; } = [];
    public List<(string Errore, int Volte, int Visite)> ErroriShop { get; private set; } = [];
    public List<Servizi.Visite.FermaRiepilogo> FermeRiepilogo { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Disponibile = visite.Disponibile;
        if (!Disponibile) return;
        var oggi = DateOnly.FromDateTime(Servizi.Visite.Locale(DateTime.UtcNow));
        Scelto = DateOnly.TryParseExact(Giorno, "yyyy-MM-dd", out var g) ? g : oggi;
        // Letture indipendenti (ognuna con la sua connessione) fatte insieme: si aspetta la più lunga, non la somma
        var giorni = Task.Run(() => visite.Giorni());
        var consensi = Task.Run(() => visite.ConsensiGiorno(Scelto));
        var origini = Task.Run(() => visite.Origini(Scelto.AddDays(1 - GiorniOrigini), Scelto));
        var tutte = Task.Run(() => visite.SessioniGiorno(Scelto));
        var pagineGiorno = Task.Run(() => visite.PagineGiorno(Scelto));
        var shop = Task.Run(() => visite.ShopGiorno(Scelto));
        var erroriShop = Task.Run(() => visite.ErroriShopGiorno(Scelto));
        await Task.WhenAll(giorni, consensi, origini, tutte, pagineGiorno, shop, erroriShop);
        Giorni = await giorni;
        Consensi = await consensi;
        Origini = await origini;
        Tutte = await tutte;
        Shop = await shop;
        ErroriShop = await erroriShop;
        var pagine = await pagineGiorno;
        PagineTotali = pagine.Count;
        if (!string.IsNullOrWhiteSpace(Pq))
            pagine = pagine.Where(p => p.Pagina.Contains(Pq.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        PagineTrovate = pagine.Count;
        PaginaCorrente = Math.Clamp(Pp ?? 1, 1, PaginaUltima);
        Pagine = pagine.Skip((PaginaCorrente - 1) * Righe).Take(Righe).ToList();
        Fasce = CalcolaFasce(Tutte);
        FermeRiepilogo = visite.FermeAlRiepilogo(Tutte.Where(x => x.ShopPasso == 7));
        IEnumerable<Servizi.Visite.Sessione> e = Tutte;
        e = Filtro switch
        {
            "copertura" => e.Where(s => s.Verifiche > 0),
            "shop" => e.Where(s => s.Shop > 0 || s.NelloShop),
            "nelloshop" => e.Where(s => s.NelloShop),
            "ordine" => e.Where(s => s.Ordine),
            "persi" => e.Where(s => s.NelloShop && !s.Ordine),
            "bea" => e.Where(s => s.Bea > 0),
            "ads" => e.Where(s => s.Gclid || (s.Mezzo ?? "").Contains("cpc", StringComparison.OrdinalIgnoreCase)),
            "ritorno" => e.Where(s => s.VisitePrecedenti > 0),
            "rimbalzo" => e.Where(s => s.Pagine <= 1 && s.SecondiAttivi < 10),
            _ => e,
        };
        if (!string.IsNullOrWhiteSpace(Q))
            e = e.Where(s => $"{s.Origine} {s.Ingresso} {s.CodRiv} {s.Campagna} {s.Dispositivo} {s.Browser}".Contains(Q.Trim(), StringComparison.OrdinalIgnoreCase));
        Elenco = e.ToList();
    }

    /// <summary>Visite per fascia di 15 minuti (ora italiana di arrivo) e quante di quelle hanno fatto gli eventi rilevanti.</summary>
    public sealed record Fascia(int Indice, int Visite, int Copertura, int Shop, int Bea, int Consenso)
    {
        public string Ora => $"{Indice / 4:00}:{Indice % 4 * 15:00}";
        public static double Perc(int n, int tot) => tot == 0 ? 0 : 100.0 * n / tot;
    }
    public List<Fascia> Fasce { get; private set; } = [];

    static List<Fascia> CalcolaFasce(List<Servizi.Visite.Sessione> sessioni)
    {
        var g = sessioni.GroupBy(s => { var l = Servizi.Visite.Locale(s.Inizio); return l.Hour * 4 + l.Minute / 15; })
            .ToDictionary(x => x.Key, x => x.ToList());
        return Enumerable.Range(0, 96).Select(i => g.TryGetValue(i, out var l)
            ? new Fascia(i, l.Count, l.Count(s => s.Verifiche > 0), l.Count(s => s.Shop > 0), l.Count(s => s.Bea > 0), l.Count(s => s.Riconoscibile))
            : new Fascia(i, 0, 0, 0, 0, 0)).ToList();
    }

    /// <summary>Indirizzo cliccabile di una pagina registrata (percorso di www.beactive.it o host + percorso, es. shop).</summary>
    public static string Link(string pagina) => pagina.StartsWith('/') ? "https://www.beactive.it" + pagina : "https://" + pagina;

    /// <summary>Parametri della pagina corrente, per i link della tabella "Pagine viste".</summary>
    public Dictionary<string, string> Parametri(int pagina) => new()
    {
        ["giorno"] = Scelto.ToString("yyyy-MM-dd"), ["filtro"] = Filtro ?? "", ["q"] = Q ?? "", ["pq"] = Pq ?? "", ["pn"] = Righe.ToString(), ["pp"] = pagina.ToString(), ["op"] = Op?.ToString() ?? "",
    };

    /// <summary>Colori dei gruppi di mezzo nel grafico fonte / mezzo.</summary>
    public static readonly (string Gruppo, string Colore)[] ColoriGruppi = [("a pagamento", "#ff5e13"), ("ricerca organica", "#145a43"),
        ("diretto", "#8a9a92"), ("altri siti", "#2f6fdc"), ("social", "#9a4dcc"), ("email", "#d4a017"), ("altro", "#5d6f66")];
    public static string Colore(string gruppo) => ColoriGruppi.FirstOrDefault(c => c.Gruppo == gruppo).Colore ?? "#5d6f66";

    public static string Durata(int secondi) => secondi < 60 ? $"{secondi} s" : secondi < 3600 ? $"{secondi / 60} min {secondi % 60:00} s" : $"{secondi / 3600} h {secondi % 3600 / 60} min";
    public static string Perc(int n, int tot) => tot == 0 ? "–" : (100.0 * n / tot).ToString("0", It) + "%";
    public static string Ora(DateTime utc) => Servizi.Visite.Locale(utc).ToString("HH:mm", It);
    public static string GiornoLungo(DateOnly g) { var s = g.ToString("dddd d MMMM yyyy", It); return char.ToUpper(s[0]) + s[1..]; }
    public static string Esito(string? e) => e switch
    {
        "ftth_of" => "FTTH 2,5 Giga", "ftth" => "FTTH", "fttc" => "FTTC", "adsl" => "solo ADSL", "nessuna" => "non coperto", null or "" => "", _ => e,
    };
}
