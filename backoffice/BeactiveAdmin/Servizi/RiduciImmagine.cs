using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.Versioning;
using System.Runtime.InteropServices;

namespace BeactiveAdmin.Servizi;

/// <summary>Alleggerisce le immagini caricate dal back office con le stesse regole dello strumento usato su img_news
/// (strumenti/immagini/ottimizza.py): larghezza massima 1400 px, JPEG qualità 78. Le PNG si ridimensionano soltanto;
/// le WebP restano come sono. Si usa il risultato solo se pesa almeno il 10% in meno. Funziona sul server Windows;
/// altrove l'immagine resta com'è.</summary>
public static class RiduciImmagine
{
    public const int LarghezzaMassima = 1400;
    const long Qualita = 78;

    public static (byte[] Dati, string Est) Riduci(byte[] dati, string est)
    {
        if (!OperatingSystem.IsWindows() || est is not (".jpg" or ".png")) return (dati, est);
        try { return RiduciWindows(dati, est); }
        catch (Exception e) when (e is ArgumentException or ExternalException or OutOfMemoryException) { return (dati, est); }
    }

    [SupportedOSPlatform("windows")]
    static (byte[], string) RiduciWindows(byte[] dati, string est)
    {
        using var ms = new MemoryStream(dati);
        using var orig = Image.FromStream(ms, useEmbeddedColorManagement: true, validateImageData: true);
        Orienta(orig);
        var larghezza = Math.Min(orig.Width, LarghezzaMassima);
        var altezza = (int)Math.Round(orig.Height * (double)larghezza / orig.Width);
        using var img = new Bitmap(larghezza, altezza, est == ".png" ? PixelFormat.Format32bppArgb : PixelFormat.Format24bppRgb);
        img.SetResolution(72, 72);
        using (var g = Graphics.FromImage(img))
        {
            if (est == ".jpg") g.Clear(Color.White);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            using var attr = new ImageAttributes();
            attr.SetWrapMode(WrapMode.TileFlipXY);   // niente bordi chiari ai margini
            g.DrawImage(orig, new Rectangle(0, 0, larghezza, altezza), 0, 0, orig.Width, orig.Height, GraphicsUnit.Pixel, attr);
        }
        using var out_ = new MemoryStream();
        if (est == ".jpg")
        {
            var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            using var par = new EncoderParameters(1);
            par.Param[0] = new EncoderParameter(Encoder.Quality, Qualita);
            img.Save(out_, codec, par);
        }
        else img.Save(out_, ImageFormat.Png);
        var nuovo = out_.ToArray();
        return nuovo.Length <= dati.Length * 0.9 ? (nuovo, est) : (dati, est);
    }

    /// <summary>Applica l'orientamento EXIF (foto da telefono), visto che i metadati non vengono salvati.</summary>
    [SupportedOSPlatform("windows")]
    static void Orienta(Image img)
    {
        const int Tag = 0x0112;
        if (!img.PropertyIdList.Contains(Tag)) return;
        var v = img.GetPropertyItem(Tag)?.Value;
        if (v is not { Length: > 0 }) return;
        var tipo = (RotateFlipType?)(v[0] switch
        {
            2 => RotateFlipType.RotateNoneFlipX, 3 => RotateFlipType.Rotate180FlipNone, 4 => RotateFlipType.Rotate180FlipX,
            5 => RotateFlipType.Rotate90FlipX, 6 => RotateFlipType.Rotate90FlipNone, 7 => RotateFlipType.Rotate270FlipX,
            8 => RotateFlipType.Rotate270FlipNone, _ => null,
        });
        if (tipo is { } t) { img.RotateFlip(t); img.RemovePropertyItem(Tag); }
    }
}
