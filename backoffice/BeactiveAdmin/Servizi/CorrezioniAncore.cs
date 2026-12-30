namespace BeactiveAdmin.Servizi;

/// <summary>Sostituzioni puntuali nel testo di una news, usate per correggere le ancore dei link.</summary>
public static class CorrezioniAncore
{
    /// <summary>Applica le modifiche in ordine. Si salta quella il cui frammento "da" non compare esattamente una volta.</summary>
    public static (string Corpo, int Fatte, int Saltate) Applica(string corpo, IEnumerable<(string Da, string A)> modifiche)
    {
        int fatte = 0, saltate = 0;
        foreach (var (da, a) in modifiche)
        {
            var i = da.Length == 0 ? -1 : corpo.IndexOf(da, StringComparison.Ordinal);
            if (i < 0 || corpo.IndexOf(da, i + 1, StringComparison.Ordinal) >= 0) { saltate++; continue; }
            corpo = string.Concat(corpo.AsSpan(0, i), a, corpo.AsSpan(i + da.Length));
            fatte++;
        }
        return (corpo, fatte, saltate);
    }
}
