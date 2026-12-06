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
}
