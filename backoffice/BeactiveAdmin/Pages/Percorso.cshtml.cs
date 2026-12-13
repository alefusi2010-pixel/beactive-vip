using System.Globalization;
using System.Text;
using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Pages;

/// <summary>Percorso utenti sito -> shop: andamento giornaliero, funnel dello shop, pagine perse.
/// Periodo scelto confrontato con il periodo precedente della stessa lunghezza.</summary>
public class PercorsoModel(ArchivioShop shop, LogIis logIis, IOptionsMonitor<OpzioniPercorso> opzioni, ILogger<PercorsoModel> log) : PageModel
{
    /// <summary>Parti della pagina non caricate (la pagina si mostra lo stesso, con il motivo).</summary>
    public List<string> Problemi { get; } = new();

    T Prova<T>(string cosa, Func<T> f, T vuoto)
    {
        try { return f(); }
        catch (Exception e)
        {
            log.LogError(e, "Percorso utenti: {Cosa} non caricato", cosa);
            Problemi.Add($"{cosa}: {e.GetType().Name}: {e.Message}");
            return vuoto;
        }
    }

    public static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");

    public string Scheda { get; private set; } = "andamento";
    public DateOnly Da { get; private set; }
    /// <summary>Ultimo giorno incluso.</summary>
    public DateOnly A { get; private set; }
    public DateOnly DaPrima { get; private set; }
    public DateOnly APrima { get; private set; }
    public int Giorni => A.DayNumber - Da.DayNumber + 1;
    public DateOnly? Passaggio { get; private set; }

    public List<SitoLog> Siti { get; private set; } = new();
    public string Sito { get; private set; } = "";

    public bool ShopDisponibile { get; private set; }
    public (int Righe, DateTime? UltimaRicevuta, DateTime? UltimoIngresso) StatoShop { get; private set; }

    public List<GiornoLog> LogGiorni { get; private set; } = new();
    public List<GiornoLog> LogGiorniPrima { get; private set; } = new();
    public List<ConteggioShop> ShopGiorni { get; private set; } = new();
    public ConteggioShop ShopTot { get; private set; } = new();
    public ConteggioShop ShopTotPrima { get; private set; } = new();
    public List<ConteggioShop> PerCodRiv { get; private set; } = new();
    public List<ConteggioShop> PerCodRivPrima { get; private set; } = new();
    public List<ConteggioShop> PerDispositivo { get; private set; } = new();
    public List<ConteggioShop> PerDispositivoPrima { get; private set; } = new();
    public List<(string Tipo, string Valore, int Volte)> Errori { get; private set; } = new();
    public List<IndirizzoSenzaEsito> SenzaEsito { get; private set; } = new();
    public bool ConIndirizzo { get; private set; }
    /// <summary>Filtro della scheda "Copertura senza esito": "" tutti, ko, anomalia.</summary>
    public string Tipo { get; private set; } = "";
    public List<CorrezioneShop> Correzioni { get; private set; } = new();
    public List<(string Modo, int Volte, int Ok)> CorrezioniPerModo { get; private set; } = new();
    public bool ConCorrezioni { get; private set; }
    /// <summary>Filtro della scheda "Indirizzi corretti": "" tutti oppure il modo (AUTOMATICA, PROPOSTA...).</summary>
    public string Modo { get; private set; } = "";

    /// <summary>Spiegazione breve di ogni modo, per la scheda "Indirizzi corretti".</summary>
    public static readonly (string Modo, string Nome, string Spiega)[] ModiCorrezione =
    {
        ("AUTOMATICA", "Corretto dallo shop", "una via più vicina di tutte: lo shop ha verificato quella, senza dirlo al cliente"),
        ("PROPOSTA", "Proposto", "più vie possibili: il cliente ha visto \"Forse intendevi…\""),
        ("SCELTA", "Scelto dal cliente", "il cliente ha premuto uno dei suggerimenti"),
        ("RIFIUTATA", "Rifiutato", "il cliente ha detto \"Non è il mio indirizzo\" dopo la correzione"),
        ("ESISTENTE", "Indirizzo giusto", "l'indirizzo esiste così nello stradario: non coperto davvero"),
        ("NESSUNA", "Nessuna via simile", "niente di abbastanza simile nello stradario"),
    };

    public static string NomeModo(string? modo) => ModiCorrezione.FirstOrDefault(m => m.Modo == modo).Nome ?? modo ?? "";

    public void OnGet(string? scheda, string? da, string? a, string? sito, string? tipo, string? modo)
    {
        Scheda = scheda is "funnel" or "pagine" or "senzaesito" or "corretti" ? scheda : "andamento";
        var oggi = DateOnly.FromDateTime(DateTime.Now);
        A = DateOnly.TryParse(a, CultureInfo.InvariantCulture, out var aa) ? aa : oggi;
        Da = DateOnly.TryParse(da, CultureInfo.InvariantCulture, out var dd) ? dd : A.AddDays(-13);
        if (Da > A) (Da, A) = (A, Da);
        if (A.DayNumber - Da.DayNumber > 366) Da = A.AddDays(-366);
        APrima = Da.AddDays(-1);
        DaPrima = APrima.AddDays(-(Giorni - 1));
        Passaggio = DateOnly.TryParse(opzioni.CurrentValue.DataPassaggio, CultureInfo.InvariantCulture, out var p) ? p : null;

        Siti = Prova("Siti di IIS", () => logIis.Siti(), new List<SitoLog>());
        Sito = sito ?? "";
        var scelti = Sito == "" ? Siti : Siti.Where(s => s.Nome == Sito).ToList();

        ShopDisponibile = Prova("Tabella dello shop", () => shop.Disponibile, false);
        if (ShopDisponibile) StatoShop = Prova("Stato dello shop", () => shop.Stato(), default((int, DateTime?, DateTime?)));

        var fine = A.AddDays(1);
        var finePrima = APrima.AddDays(1);
        if (Scheda == "andamento")
        {
            LogGiorni = Prova("Log di IIS", () => logIis.Giorni(Da, fine, scelti), new List<GiornoLog>());
            LogGiorniPrima = Prova("Log di IIS (periodo precedente)", () => logIis.Giorni(DaPrima, finePrima, scelti), new List<GiornoLog>());
            ShopGiorni = Prova("Shop per giorno", () => shop.Conta(Da, fine, "giorno"), new List<ConteggioShop>());
        }
        if (Scheda == "pagine")
        {
            LogGiorni = Prova("Log di IIS", () => logIis.Giorni(Da, fine, scelti), new List<GiornoLog>());
        }
        if (Scheda is "andamento" or "funnel")
        {
            ShopTot = Prova("Totali dello shop", () => shop.Conta(Da, fine, "tutto"), new List<ConteggioShop>()).FirstOrDefault() ?? new();
            ShopTotPrima = Prova("Totali dello shop (periodo precedente)", () => shop.Conta(DaPrima, finePrima, "tutto"), new List<ConteggioShop>()).FirstOrDefault() ?? new();
        }
        if (Scheda == "funnel")
        {
            var vuota = new List<ConteggioShop>();
            PerCodRiv = Prova("Shop per codice", () => shop.Conta(Da, fine, "codriv"), vuota);
            PerCodRivPrima = Prova("Shop per codice (periodo precedente)", () => shop.Conta(DaPrima, finePrima, "codriv"), vuota);
            PerDispositivo = Prova("Shop per dispositivo", () => shop.Conta(Da, fine, "dispositivo"), vuota);
            PerDispositivoPrima = Prova("Shop per dispositivo (periodo precedente)", () => shop.Conta(DaPrima, finePrima, "dispositivo"), vuota);
            Errori = Prova("Errori dello shop", () => shop.Errori(Da, fine), new List<(string, string, int)>());
        }
        if (Scheda == "senzaesito" && ShopDisponibile)
        {
            Tipo = tipo is "ko" or "anomalia" ? tipo : "";
            ConIndirizzo = Prova("Colonne indirizzo", () => shop.ConIndirizzo, false);
            SenzaEsito = Prova("Indirizzi senza esito", () => shop.SenzaEsito(Da, fine, Tipo), new List<IndirizzoSenzaEsito>());
        }
        if (Scheda == "corretti" && ShopDisponibile)
        {
            Modo = ModiCorrezione.Any(m => m.Modo == modo) ? modo! : "";
            ConCorrezioni = Prova("Tabella delle correzioni", () => shop.ConCorrezioni, false);
            if (ConCorrezioni)
            {
                CorrezioniPerModo = Prova("Correzioni per modo", () => shop.CorrezioniPerModo(Da, fine), new List<(string, int, int)>());
                Correzioni = Prova("Indirizzi corretti", () => shop.Correzioni(Da, fine, Modo), new List<CorrezioneShop>());
            }
        }
    }

    // ------------------------------------------------------------ aiuti per la vista

    public string Link(string scheda) =>
        $"?scheda={scheda}&da={Da:yyyy-MM-dd}&a={A:yyyy-MM-dd}" + (Sito != "" ? "&sito=" + Uri.EscapeDataString(Sito) : "");

    public static string N(int n) => n.ToString("N0", It);

    public static string Pct(int parte, int tot) => tot == 0 ? "–" : (100.0 * parte / tot).ToString("0.0", It) + "%";

    /// <summary>Variazione rispetto al periodo precedente, con segno.</summary>
    public static HtmlString Var(int ora, int prima)
    {
        if (prima == 0) return new HtmlString(ora == 0 ? "<span class=\"var\">–</span>" : "<span class=\"var su\">nuovo</span>");
        var v = 100.0 * (ora - prima) / prima;
        var cls = v >= 0.5 ? "su" : v <= -0.5 ? "giu" : "";
        return new HtmlString($"<span class=\"var {cls}\">{(v > 0 ? "+" : "")}{v.ToString("0", It)}%</span>");
    }

    public static int Somma(IEnumerable<GiornoLog> g, Func<GiornoLog, int> f) => g.Sum(f);

    /// <summary>Grafico a barre per giorno (SVG, senza script né stili in linea), con la linea del passaggio al nuovo sito.</summary>
    public HtmlString Barre(string titolo, IEnumerable<(DateOnly Giorno, int Valore)> serie, string colore = "#145a43")
    {
        var dati = new Dictionary<DateOnly, int>();
        foreach (var (g, v) in serie) dati[g] = v;
        var giorni = Enumerable.Range(0, Giorni).Select(i => Da.AddDays(i)).ToList();
        int max = Math.Max(1, giorni.Select(g => dati.GetValueOrDefault(g)).DefaultIfEmpty(0).Max());
        const int W = 960, H = 170, sx = 44, sy = 16, hb = 120;
        double passo = (W - sx - 8) / (double)giorni.Count, lb = Math.Max(2, passo * 0.7);
        var sb = new StringBuilder();
        sb.Append($"<figure class=\"grafico\"><figcaption>{System.Net.WebUtility.HtmlEncode(titolo)}</figcaption>");
        sb.Append($"<svg viewBox=\"0 0 {W} {H}\" role=\"img\" aria-label=\"{System.Net.WebUtility.HtmlEncode(titolo)}\">");
        foreach (var f in max >= 4 ? new[] { 0.0, 0.5, 1.0 } : new[] { 0.0, 1.0 })
        {
            var y = sy + hb - hb * f;
            sb.Append($"<line x1=\"{sx}\" x2=\"{W - 8}\" y1=\"{y:0.#}\" y2=\"{y:0.#}\" stroke=\"#dbe5e0\" stroke-width=\"1\"/>");
            sb.Append($"<text x=\"{sx - 6}\" y=\"{y + 4:0.#}\" text-anchor=\"end\" font-size=\"11\" fill=\"#5b6b64\">{N((int)Math.Round(max * f))}</text>");
        }
        for (var i = 0; i < giorni.Count; i++)
        {
            var g = giorni[i];
            var v = dati.GetValueOrDefault(g);
            var h = hb * v / (double)max;
            var x = sx + i * passo + (passo - lb) / 2;
            sb.Append($"<rect x=\"{x:0.#}\" y=\"{sy + hb - h:0.#}\" width=\"{lb:0.#}\" height=\"{h:0.#}\" rx=\"2\" fill=\"{colore}\"><title>{g.ToString("ddd d MMM", It)}: {N(v)}</title></rect>");
            var etichetta = giorni.Count <= 16 || i % (int)Math.Ceiling(giorni.Count / 14.0) == 0;
            if (etichetta) sb.Append($"<text x=\"{sx + i * passo + passo / 2:0.#}\" y=\"{sy + hb + 16}\" text-anchor=\"middle\" font-size=\"11\" fill=\"#5b6b64\">{g.ToString("d/M", It)}</text>");
            if (Passaggio == g)
            {
                var xp = sx + i * passo;
                sb.Append($"<line x1=\"{xp:0.#}\" x2=\"{xp:0.#}\" y1=\"{sy - 6}\" y2=\"{sy + hb}\" stroke=\"#ff5e13\" stroke-width=\"2\" stroke-dasharray=\"4 3\"/>");
                sb.Append($"<text x=\"{xp + 4:0.#}\" y=\"{sy + 4}\" font-size=\"11\" font-weight=\"600\" fill=\"#c2410c\">nuovo sito</text>");
            }
        }
        sb.Append("</svg></figure>");
        return new HtmlString(sb.ToString());
    }
}
