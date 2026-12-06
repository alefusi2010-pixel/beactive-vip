using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Servizi;

public sealed class Utente
{
    public string Nome { get; set; } = "";            // nome utente per il login (minuscolo)
    public string NomeCompleto { get; set; } = "";    // compare nei commit e nell'elenco news
    public string Ruolo { get; set; } = Ruoli.Redattore;
    public string Hash { get; set; } = "";
    public bool Attivo { get; set; } = true;
    public DateTime Creato { get; set; } = DateTime.UtcNow;
    public DateTime? UltimoAccesso { get; set; }
}

public static class Ruoli
{
    public const string Amministratore = "amministratore";
    public const string Redattore = "redattore";
}

/// <summary>Utenti del back office in utenti.json (cartella di configurazione del server).
/// Le password sono salvate solo come hash (PBKDF2 di ASP.NET Core Identity).</summary>
public sealed class ArchivioUtenti
{
    public const int LunghezzaMinima = 10;
    const int TentativiMassimi = 5;
    static readonly TimeSpan Blocco = TimeSpan.FromMinutes(15);

    readonly string _file;
    readonly PasswordHasher<Utente> _hasher = new();
    readonly object _lock = new();
    readonly ConcurrentDictionary<string, (int Errori, DateTime Fino)> _tentativi = new();
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public ArchivioUtenti(IOptions<Opzioni> opzioni)
    {
        _file = Path.Combine(opzioni.Value.CartellaConfig, "utenti.json");
    }

    public List<Utente> Tutti()
    {
        lock (_lock)
        {
            if (!File.Exists(_file)) return new();
            return JsonSerializer.Deserialize<List<Utente>>(File.ReadAllText(_file)) ?? new();
        }
    }

    void Salva(List<Utente> utenti)
    {
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            var tmp = _file + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(utenti, Json));
            File.Move(tmp, _file, overwrite: true);
        }
    }

    public Utente? Trova(string nome) =>
        Tutti().FirstOrDefault(u => u.Nome.Equals(Normalizza(nome), StringComparison.Ordinal));

    public static string Normalizza(string nome) => (nome ?? "").Trim().ToLowerInvariant();

    public static string? ControllaPassword(string? pw)
    {
        if (string.IsNullOrEmpty(pw) || pw.Length < LunghezzaMinima)
            return $"La password deve avere almeno {LunghezzaMinima} caratteri.";
        if (!pw.Any(char.IsLetter) || !pw.Any(c => !char.IsLetter(c)))
            return "La password deve contenere lettere e almeno un numero o simbolo.";
        return null;
    }

    /// <summary>Verifica le credenziali. Dopo 5 errori l'utente resta bloccato per 15 minuti.</summary>
    public (Utente? Utente, string? Errore) Accedi(string nome, string password)
    {
        var chiave = Normalizza(nome);
        if (_tentativi.TryGetValue(chiave, out var t) && t.Errori >= TentativiMassimi && t.Fino > DateTime.UtcNow)
            return (null, "Troppi tentativi sbagliati: riprova tra qualche minuto.");

        var u = Trova(chiave);
        var esito = u is { Attivo: true } ? _hasher.VerifyHashedPassword(u, u.Hash, password ?? "") : PasswordVerificationResult.Failed;
        if (esito == PasswordVerificationResult.Failed)
        {
            _tentativi.AddOrUpdate(chiave, _ => (1, DateTime.UtcNow.Add(Blocco)),
                (_, v) => (v.Fino < DateTime.UtcNow ? 1 : v.Errori + 1, DateTime.UtcNow.Add(Blocco)));
            return (null, "Utente o password non corretti.");
        }
        _tentativi.TryRemove(chiave, out _);
        Aggiorna(u!.Nome, x =>
        {
            x.UltimoAccesso = DateTime.UtcNow;
            if (esito == PasswordVerificationResult.SuccessRehashNeeded) x.Hash = _hasher.HashPassword(x, password!);
        });
        return (u, null);
    }

    public string? Crea(string nome, string nomeCompleto, string ruolo, string password)
    {
        nome = Normalizza(nome);
        if (!System.Text.RegularExpressions.Regex.IsMatch(nome, "^[a-z0-9._-]{3,30}$"))
            return "Nome utente: da 3 a 30 caratteri tra lettere, numeri, punto, trattino.";
        if (ControllaPassword(password) is { } e) return e;
        var utenti = Tutti();
        if (utenti.Any(u => u.Nome == nome)) return "Esiste già un utente con questo nome.";
        var nuovo = new Utente
        {
            Nome = nome,
            NomeCompleto = string.IsNullOrWhiteSpace(nomeCompleto) ? nome : nomeCompleto.Trim(),
            Ruolo = ruolo == Ruoli.Amministratore ? Ruoli.Amministratore : Ruoli.Redattore,
        };
        nuovo.Hash = _hasher.HashPassword(nuovo, password);
        utenti.Add(nuovo);
        Salva(utenti);
        return null;
    }

    public string? ImpostaPassword(string nome, string password)
    {
        if (ControllaPassword(password) is { } e) return e;
        return Aggiorna(nome, u => u.Hash = _hasher.HashPassword(u, password)) ? null : "Utente non trovato.";
    }

    public bool VerificaPassword(string nome, string password)
    {
        var u = Trova(nome);
        return u != null && _hasher.VerifyHashedPassword(u, u.Hash, password ?? "") != PasswordVerificationResult.Failed;
    }

    public bool Aggiorna(string nome, Action<Utente> modifica)
    {
        lock (_lock)
        {
            var utenti = Tutti();
            var u = utenti.FirstOrDefault(x => x.Nome == Normalizza(nome));
            if (u == null) return false;
            modifica(u);
            Salva(utenti);
            return true;
        }
    }

    public int AmministratoriAttivi() => Tutti().Count(u => u.Attivo && u.Ruolo == Ruoli.Amministratore);
}
