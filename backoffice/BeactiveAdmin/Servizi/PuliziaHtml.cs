using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace BeactiveAdmin.Servizi;

/// <summary>Pulisce il testo delle news: restano solo i tag e gli attributi di una lista consentita
/// (paragrafi, titoli, grassetto, elenchi, link, immagini, video, podcast, tabelle). Niente script, stili, iframe o eventi.</summary>
public static partial class PuliziaHtml
{
    static readonly HashSet<string> Vuoti = new() { "br", "hr", "img" };
    static readonly Dictionary<string, string[]> Consentiti = new()
    {
        ["p"] = ["class"], ["br"] = [], ["hr"] = [],
        ["h2"] = [], ["h3"] = [], ["h4"] = [],
        ["strong"] = [], ["b"] = [], ["em"] = [], ["i"] = [], ["u"] = [], ["s"] = [], ["sup"] = [], ["sub"] = [],
        ["a"] = ["href", "title", "target", "rel", "class"],
        ["ul"] = [], ["ol"] = [], ["li"] = [],
        ["blockquote"] = [], ["code"] = [], ["pre"] = [],
        ["img"] = ["src", "alt", "width", "height", "loading", "title"],
        ["video"] = ["src", "controls", "preload", "playsinline", "width", "height", "poster"],
        ["audio"] = ["src", "controls", "preload"],
        ["figure"] = [], ["figcaption"] = [],
        ["table"] = [], ["thead"] = [], ["tbody"] = [], ["tr"] = [], ["th"] = ["colspan", "rowspan"], ["td"] = ["colspan", "rowspan"],
    };

    public static string Pulisci(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return "";
        var s = Commenti().Replace(html, "");
        s = BlocchiPericolosi().Replace(s, "");
        var sb = new StringBuilder();
        var pos = 0;
        foreach (Match m in Tag().Matches(s))
        {
            sb.Append(Testo(s[pos..m.Index]));
            pos = m.Index + m.Length;
            var chiusura = m.Groups[1].Value == "/";
            var nome = m.Groups[2].Value.ToLowerInvariant();
            if (nome == "b") nome = "strong";
            if (nome == "i") nome = "em";
            if (!Consentiti.TryGetValue(nome, out var attrConsentiti)) continue;
            if (chiusura)
            {
                if (!Vuoti.Contains(nome)) sb.Append("</").Append(nome).Append('>');
                continue;
            }
            sb.Append('<').Append(nome);
            var attr = new Dictionary<string, string>();
            foreach (Match a in Attributo().Matches(m.Groups[3].Value))
            {
                var an = a.Groups[1].Value.ToLowerInvariant();
                if (!attrConsentiti.Contains(an)) continue;
                var v = WebUtility.HtmlDecode(a.Groups[3].Success ? a.Groups[3].Value : a.Groups[4].Success ? a.Groups[4].Value : a.Groups[5].Value);
                if ((an == "href" || an == "src" || an == "poster") && !UrlSicuro(v, an != "href")) continue;
                if (an is "width" or "height" or "colspan" or "rowspan" && !int.TryParse(v, out _)) continue;
                if (an == "target" && v != "_blank") continue;
                // pulsanti nel testo: solo le classi dei pulsanti del sito
                if (an == "class" && nome == "a" && v is not ("btn" or "btn btn-ghost")) continue;
                attr[an] = v;
            }
            if (nome == "a" && attr.TryGetValue("target", out _)) attr["rel"] = "noopener";
            if (nome == "img" && !attr.ContainsKey("src")) { sb.Length -= 4; continue; }
            foreach (var (k, v) in attr) sb.Append(' ').Append(k).Append("=\"").Append(v.Replace("&", "&amp;").Replace("\"", "&quot;").Replace("<", "&lt;")).Append('"');
            sb.Append(Vuoti.Contains(nome) ? "/>" : ">");
        }
        sb.Append(Testo(s[pos..]));
        return sb.ToString().Trim();
    }

    // Testo fuori dai tag: i caratteri < e > rimasti diventano entità
    static string Testo(string t) => t.Replace("<", "&lt;").Replace(">", "&gt;");

    public static bool UrlSicuro(string url, bool immagine = false)
    {
        url = (url ?? "").Trim();
        if (url.Length == 0) return false;
        if (url.StartsWith('/') || url.StartsWith('#')) return !url.StartsWith("//");
        if (Uri.TryCreate(url, UriKind.Absolute, out var u))
            return u.Scheme is "https" or "http" || (!immagine && u.Scheme is "mailto" or "tel");
        return !url.Contains(':'); // percorso relativo
    }

    [GeneratedRegex(@"<!--[\s\S]*?-->")] private static partial Regex Commenti();
    [GeneratedRegex(@"<(script|style|iframe|object|embed|template|svg|math|form|noscript|textarea|select)\b[\s\S]*?</\1\s*>", RegexOptions.IgnoreCase)] private static partial Regex BlocchiPericolosi();
    [GeneratedRegex(@"<(/?)([a-zA-Z][a-zA-Z0-9]*)((?:\s+[^\s""'>/=]+(?:\s*=\s*(?:""[^""]*""|'[^']*'|[^\s""'>]+))?)*)\s*/?>")] private static partial Regex Tag();
    [GeneratedRegex(@"([^\s""'>/=]+)(\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s""'>]+)))?")] private static partial Regex Attributo();
}
