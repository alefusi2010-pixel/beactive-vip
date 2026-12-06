using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Servizi;

/// <summary>Registro delle azioni (accessi, salvataggi, utenti) in registro.log nella cartella di configurazione.
/// Non contiene password né indirizzi IP.</summary>
public sealed class Registro(IOptions<Opzioni> opzioni)
{
    readonly string _file = Path.Combine(opzioni.Value.CartellaConfig, "registro.log");
    readonly object _lock = new();

    public void Scrivi(string utente, string azione)
    {
        var riga = $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z\t{utente}\t{azione.Replace('\n', ' ').Replace('\r', ' ')}{Environment.NewLine}";
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
                File.AppendAllText(_file, riga);
            }
        }
        catch { /* il registro non deve bloccare il lavoro */ }
    }

    public IReadOnlyList<string> Ultime(int quante)
    {
        lock (_lock)
        {
            if (!File.Exists(_file)) return [];
            return File.ReadLines(_file).TakeLast(quante).Reverse().ToList();
        }
    }
}
