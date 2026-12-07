namespace BeactiveAdmin.Servizi;

/// <summary>Impostazioni del back office. I segreti (token GitHub) non stanno qui ma nel file
/// <c>admin.json</c> della cartella di configurazione sul server, fuori dal repository.</summary>
public sealed class Opzioni
{
    /// <summary>Cartella con admin.json (token), utenti.json e il registro delle azioni.</summary>
    public string CartellaConfig { get; set; } = @"C:\BeactiveVIP-admin\config";
    public string Repo { get; set; } = "alefusi2010-pixel/beactive-vip";
    public string Ramo { get; set; } = "main";
    /// <summary>Token GitHub (fine-grained, solo questo repository: Contents lettura/scrittura, Actions lettura).</summary>
    public string? TokenGitHub { get; set; }
    public string ApiGitHub { get; set; } = "https://api.github.com";
    public string UrlSito { get; set; } = "https://www.beactive.vip";
    public bool ForzaHttps { get; set; } = true;
    /// <summary>Email usata come autore dei commit (il nome è quello del redattore).</summary>
    public string EmailCommit { get; set; } = "backoffice@beactive.it";

    /// <summary>Radice del sito pubblicato (foglio di stile, assistente e verifica dei link per le pagine news).</summary>
    public string RadiceSito { get; set; } = @"C:\inetpub\BeactiveVIP";
    /// <summary>Dove scrivere le pagine news; se non indicato: il sito (anteprima) e la cartella del pacchetto (produzione).</summary>
    public UscitaNews[]? UsciteNews { get; set; }

    /// <summary>Sito di produzione www.beactive.it sullo stesso server (creato da deploy/setup-produzione.ps1):
    /// se la cartella esiste, le pagine news si scrivono anche lì.</summary>
    public string SitoProduzione { get; set; } = @"C:\inetpub\BeactiveIT";

    /// <summary>Istanza del sito di produzione (/admin di www.beactive.it): solo assistente e indirizzi,
    /// niente pagine del back office né generazione delle news (le fa l'istanza di www.beactive.vip).</summary>
    public bool SoloPubblico { get; set; }

    public IEnumerable<UscitaNews> Uscite()
    {
        if (UsciteNews is { Length: > 0 } u) return u;
        var l = new List<UscitaNews>
        {
            new() { Cartella = RadiceSito, Anteprima = true },
            new() { Cartella = @"C:\BeactiveVIP-deploy\pacchetto\news-produzione", Anteprima = false },
        };
        if (!string.IsNullOrWhiteSpace(SitoProduzione) && Directory.Exists(SitoProduzione))
            l.Add(new() { Cartella = SitoProduzione, Anteprima = false });
        return l;
    }
}
