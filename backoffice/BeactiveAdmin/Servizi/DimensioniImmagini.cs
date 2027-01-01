using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BeactiveAdmin.Servizi;

/// <summary>Scrive width e height nei tag img delle news: il browser riserva lo spazio prima di scaricare l'immagine
/// e la pagina non si sposta durante il caricamento (CLS di Core Web Vitals).
/// Stessa logica di aggiungiDimensioni in strumenti/inserti.mjs, usata per le pagine statiche.</summary>
public sealed partial class DimensioniImmagini(params string[] cartelle)
{
    /// <summary>Altezza massima dell'immagine di testata in site.css (.hero-media img): le misure scritte la rispettano già.</summary>
    const int AltezzaTestata = 420;
    readonly Dictionary<string, (int L, int A)?> _misure = new(StringComparer.Ordinal);

    public string Aggiungi(string html)
    {
        html = ImgTestata().Replace(html, m => m.Groups[1].Value + Scrivi(m.Groups[2].Value, true));
        return Img().Replace(html, m => Scrivi(m.Value, false));
    }

    string Scrivi(string tag, bool testata)
    {
        if (ConMisure().IsMatch(tag)) return tag;
        var src = Src().Match(tag);
        if (!src.Success || Misura(src.Groups[1].Value) is not { } m) return tag;
        var (l, a) = m;
        if (testata && a > AltezzaTestata)
        {
            l = Math.Max(1, (int)Math.Round((double)l * AltezzaTestata / a, MidpointRounding.AwayFromZero));
            a = AltezzaTestata;
        }
        return $"<img width=\"{l}\" height=\"{a}\"{tag[4..]}";
    }

    (int L, int A)? Misura(string src)
    {
        if (_misure.TryGetValue(src, out var gia)) return gia;
        (int, int)? r = null;
        var p = DominioSito().Replace(System.Net.WebUtility.HtmlDecode(src), "").Split('?', '#')[0];
        if (p.StartsWith('/') && !p.StartsWith("//"))
        {
            p = Uri.UnescapeDataString(p).TrimStart('/');
            if (!p.Split('/', '\\').Contains("..") && p.IndexOf(':') < 0)
                foreach (var c in cartelle)
                {
                    var f = Path.Combine(c, p.Replace('/', Path.DirectorySeparatorChar));
                    try { if (File.Exists(f)) { r = Leggi(File.ReadAllBytes(f)); break; } }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { }
                }
        }
        return _misure[src] = r;
    }

    /// <summary>Larghezza e altezza dall'intestazione di PNG, GIF, WebP, JPEG o SVG; null se il formato non è riconosciuto.</summary>
    public static (int L, int A)? Leggi(ReadOnlySpan<byte> b)
    {
        static (int, int)? Ok(double l, double a) => l > 0 && a > 0 && l < 100000 && a < 100000
            ? ((int)Math.Round(l, MidpointRounding.AwayFromZero), (int)Math.Round(a, MidpointRounding.AwayFromZero)) : null;
        static int Le16(ReadOnlySpan<byte> x) => BinaryPrimitives.ReadUInt16LittleEndian(x);
        static int Be16(ReadOnlySpan<byte> x) => BinaryPrimitives.ReadUInt16BigEndian(x);

        if (b.Length > 24 && b.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47]))
            return Ok(BinaryPrimitives.ReadUInt32BigEndian(b[16..]), BinaryPrimitives.ReadUInt32BigEndian(b[20..]));
        if (b.Length > 10 && b.StartsWith("GIF"u8)) return Ok(Le16(b[6..]), Le16(b[8..]));
        if (b.Length > 30 && b.StartsWith("RIFF"u8) && b[8..].StartsWith("WEBP"u8))
        {
            var tipo = b.Slice(12, 4);
            if (tipo.SequenceEqual("VP8X"u8)) return Ok((b[24] | b[25] << 8 | b[26] << 16) + 1, (b[27] | b[28] << 8 | b[29] << 16) + 1);
            if (tipo.SequenceEqual("VP8L"u8))
            {
                var n = BinaryPrimitives.ReadUInt32LittleEndian(b[21..]);
                return Ok((n & 0x3fff) + 1, ((n >> 14) & 0x3fff) + 1);
            }
            return tipo.SequenceEqual("VP8 "u8) ? Ok(Le16(b[26..]) & 0x3fff, Le16(b[28..]) & 0x3fff) : null;
        }
        if (b.Length > 4 && b[0] == 0xFF && b[1] == 0xD8)
        {
            var girata = false;
            for (var i = 2; i + 9 < b.Length;)
            {
                if (b[i] != 0xFF) return null;
                var m = b[i + 1];
                if (m == 0xFF) { i++; continue; }
                if (m is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
                {
                    int a = Be16(b[(i + 5)..]), l = Be16(b[(i + 7)..]);
                    return girata ? Ok(a, l) : Ok(l, a);
                }
                var lung = Be16(b[(i + 2)..]);
                if (m == 0xE1 && lung >= 2 && i + 2 + lung <= b.Length) girata |= Orientamento(b.Slice(i + 4, lung - 2)) >= 5;
                i += 2 + lung;
            }
            return null;
        }
        var svg = Svg().Match(Encoding.UTF8.GetString(b[..Math.Min(b.Length, 4096)]));
        if (!svg.Success) return null;
        double N(string attr) => Regex.Match(svg.Value, $@"\s{attr}=[""']([\d.]+)(?:px)?[""']") is { Success: true } x
            && double.TryParse(x.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
        if (N("width") > 0 && N("height") > 0) return Ok(N("width"), N("height"));
        var vb = ViewBox().Match(svg.Value);
        return vb.Success && double.TryParse(vb.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var vl)
            && double.TryParse(vb.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var va) ? Ok(vl, va) : null;
    }

    /// <summary>Orientamento EXIF: dal valore 5 in su la foto si mostra girata, con larghezza e altezza scambiate.</summary>
    static int Orientamento(ReadOnlySpan<byte> e)
    {
        if (e.Length < 14 || !e.StartsWith("Exif"u8)) return 1;
        var t = e[6..];
        var le = t.StartsWith("II"u8);
        int U16(ReadOnlySpan<byte> x, long p) => p < 0 || p + 2 > x.Length ? 0
            : le ? BinaryPrimitives.ReadUInt16LittleEndian(x[(int)p..]) : BinaryPrimitives.ReadUInt16BigEndian(x[(int)p..]);
        long ifd = le ? BinaryPrimitives.ReadUInt32LittleEndian(t[4..]) : BinaryPrimitives.ReadUInt32BigEndian(t[4..]);
        for (int i = 0, n = U16(t, ifd); i < n; i++)
            if (U16(t, ifd + 2 + i * 12) == 0x112) return U16(t, ifd + 10 + i * 12);
        return 1;
    }

    [GeneratedRegex(@"<img\b[^>]*>", RegexOptions.IgnoreCase)] private static partial Regex Img();
    [GeneratedRegex(@"(<div class=""hero-media"">\s*)(<img\b[^>]*>)", RegexOptions.IgnoreCase)] private static partial Regex ImgTestata();
    [GeneratedRegex(@"\s(?:width|height)=", RegexOptions.IgnoreCase)] private static partial Regex ConMisure();
    [GeneratedRegex(@"\ssrc=""([^""]*)""", RegexOptions.IgnoreCase)] private static partial Regex Src();
    [GeneratedRegex(@"^https://www\.beactive\.it(?=/)", RegexOptions.IgnoreCase)] private static partial Regex DominioSito();
    [GeneratedRegex(@"<svg\b[^>]*>", RegexOptions.IgnoreCase)] private static partial Regex Svg();
    [GeneratedRegex(@"viewBox=[""']\s*[-\d.]+[\s,]+[-\d.]+[\s,]+([\d.]+)[\s,]+([\d.]+)", RegexOptions.IgnoreCase)] private static partial Regex ViewBox();
}
