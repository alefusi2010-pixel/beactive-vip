using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace BeactiveAdmin.Servizi;

/// <summary>Link interni automatici: nel testo delle news, la prima ricorrenza di una keyword diventa un link
/// alla pagina che vogliamo spingere per quella keyword (regole in ModelliNews/link-interni.json, scelte con Search Console).
/// Stessa logica di strumenti/link-interni.mjs, che fa lo stesso nelle guide del blog alla pubblicazione del sito.
/// Regole: al massimo N link per pagina, uno per destinazione, mai dentro link, titoli, didascalie o codice,
/// mai verso la pagina stessa né verso una destinazione già linkata nel testo.</summary>
public sealed partial class LinkInterni
{
    public sealed record Regola(string Url, IReadOnlyList<Regex> Ancore);

    public IReadOnlyList<Regola> Regole { get; }
    public int MassimoPerPagina { get; }

    public static readonly LinkInterni Nessuno = new([], 0);

    LinkInterni(IReadOnlyList<Regola> regole, int massimo) { Regole = regole; MassimoPerPagina = massimo; }

    /// <summary>Legge le regole dal file JSON; se manca o non è valido, nessun link automatico.</summary>
    public static LinkInterni DaFile(string percorso, ILogger? log = null)
    {
        try
        {
            if (!File.Exists(percorso)) return Nessuno;
            return DaJson(JsonNode.Parse(File.ReadAllText(percorso))!.AsObject());
        }
        catch (Exception e) when (e is IOException or System.Text.Json.JsonException or InvalidOperationException)
        {
            log?.LogWarning(e, "Regole dei link interni non lette da {File}", percorso);
            return Nessuno;
        }
    }

    public static LinkInterni DaJson(JsonObject o)
    {
        var max = o["massimoPerPagina"] is JsonValue v && v.TryGetValue<int>(out var m) ? m : 3;
        var regole = new List<Regola>();
        foreach (var r in o["regole"]?.AsArray() ?? [])
        {
            var url = r?["url"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(url) || !url.StartsWith('/')) continue;
            var ancore = (r!["ancore"]?.AsArray() ?? []).Select(a => a?.GetValue<string>()?.Trim()).Where(a => !string.IsNullOrEmpty(a))
                .Select(a => new Regex(@"(?<![\p{L}\p{N}-])" + Regex.Escape(a!).Replace(@"\ ", @"\s+") + @"(?![\p{L}\p{N}-])",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).ToList();
            if (ancore.Count > 0) regole.Add(new Regola(url, ancore));
        }
        return new LinkInterni(regole, max);
    }

    /// <summary>Aggiunge i link al frammento HTML del testo di una pagina che ha indirizzo <paramref name="urlPagina"/>.</summary>
    public string Applica(string html, string urlPagina)
    {
        if (Regole.Count == 0 || MassimoPerPagina <= 0 || string.IsNullOrEmpty(html)) return html;
        var giaLinkate = new HashSet<string>(Href().Matches(html).Select(m => Normalizza(m.Groups[1].Value)), StringComparer.OrdinalIgnoreCase)
        {
            Normalizza(urlPagina)
        };
        var aggiunti = 0;
        foreach (var r in Regole)
        {
            if (aggiunti >= MassimoPerPagina) break;
            if (giaLinkate.Contains(Normalizza(r.Url))) continue;
            var nuovo = Inserisci(html, r);
            if (nuovo is null) continue;
            html = nuovo;
            giaLinkate.Add(Normalizza(r.Url));
            aggiunti++;
        }
        return html;
    }

    static readonly HashSet<string> Vietati = new(StringComparer.OrdinalIgnoreCase)
        { "a", "h1", "h2", "h3", "h4", "h5", "h6", "figcaption", "button", "code", "pre", "script", "style", "label", "select", "textarea", "title" };

    /// <summary>Mette il link sulla prima ricorrenza della prima ancora (in ordine di regola) nel testo fuori dagli elementi vietati.</summary>
    static string? Inserisci(string html, Regola r)
    {
        // pezzi di testo utilizzabili: (inizio, lunghezza) nell'HTML
        var testi = new List<(int Da, int Lung)>();
        var dentro = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var vietato = 0;
        foreach (Match m in Pezzo().Matches(html))
        {
            if (m.Value[0] != '<')
            {
                if (vietato == 0) testi.Add((m.Index, m.Length));
                continue;
            }
            var t = Tag().Match(m.Value);
            if (!t.Success) continue;
            var nome = t.Groups[2].Value;
            if (!Vietati.Contains(nome) || m.Value.EndsWith("/>")) continue;
            if (t.Groups[1].Value == "/")
            {
                if (dentro.TryGetValue(nome, out var n) && n > 0) { dentro[nome] = n - 1; vietato--; }
            }
            else { dentro[nome] = dentro.GetValueOrDefault(nome) + 1; vietato++; }
        }
        foreach (var ancora in r.Ancore)
            foreach (var (da, lung) in testi)
            {
                var m = ancora.Match(html, da, lung);
                if (!m.Success) continue;
                return html[..m.Index] + $"<a href=\"{r.Url}\">{m.Value}</a>" + html[(m.Index + m.Length)..];
            }
        return null;
    }

    static string Normalizza(string href)
    {
        var h = System.Net.WebUtility.HtmlDecode(href).Trim();
        foreach (var b in new[] { "https://www.beactive.it", "http://www.beactive.it", "https://beactive.it", "https://www.beactive.vip" })
            if (h.StartsWith(b, StringComparison.OrdinalIgnoreCase)) { h = h[b.Length..]; break; }
        var i = h.IndexOfAny(['#', '?']);
        if (i >= 0) h = h[..i];
        if (h.Length == 0) h = "/";
        return h;
    }

    [GeneratedRegex(@"<[^>]*>|[^<]+")] private static partial Regex Pezzo();
    [GeneratedRegex(@"^<\s*(/?)\s*([a-zA-Z][a-zA-Z0-9]*)")] private static partial Regex Tag();
    [GeneratedRegex(@"<a\b[^>]*\bhref\s*=\s*""([^""]*)""", RegexOptions.IgnoreCase)] private static partial Regex Href();
}
