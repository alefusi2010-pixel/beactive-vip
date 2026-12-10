using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace BeactiveAdmin.Servizi;

// ============================================================================================================
// Addestramento di Bea: stile, istruzioni per tipo di richiesta, esempi di risposta e conoscenza, modificabili
// dal back office (pagina Bea). Si salvano in <cartella di configurazione>\bea\addestramento.json e valgono
// per l'assistente servito da questa istanza (www.beactive.it/admin/api/assistente) appena salvati.
// Le regole tecniche (strumenti della copertura, segnaposto [[indirizzo]] e [[shop]], dati personali) restano
// fisse nel codice (Assistente.Sistema) perché da loro dipende il funzionamento del sito.
// ============================================================================================================

public sealed class EsempioBea
{
    public string Domanda { get; set; } = "";
    public string Risposta { get; set; } = "";
}

public sealed class CategoriaBea
{
    public string Id { get; set; } = "";
    public string Nome { get; set; } = "";
    /// <summary>Parole che riconoscono il tipo di richiesta (minuscole, senza accenti; anche l'inizio di una parola).</summary>
    public List<string> Parole { get; set; } = new();
    /// <summary>Istruzioni per Bea quando la richiesta è di questo tipo.</summary>
    public string Istruzioni { get; set; } = "";
    public List<EsempioBea> Esempi { get; set; } = new();
}

public sealed class DatiAddestramento
{
    public string Stile { get; set; } = "";
    public List<CategoriaBea> Categorie { get; set; } = new();
    /// <summary>Conoscenza modificata dal back office; vuota = quella pubblicata con il programma (Assistente/conoscenza.md).</summary>
    public string? Conoscenza { get; set; }
    public string? Aggiornato { get; set; }
    public string? Autore { get; set; }
}

public sealed class AddestramentoBea(IOptions<Opzioni> opzioni)
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    readonly object _lock = new();
    DatiAddestramento? _dati;
    DateTime _letto;

    string Cartella => Path.Combine(opzioni.Value.CartellaConfig, "bea");
    string File_ => Path.Combine(Cartella, "addestramento.json");

    public static string ConoscenzaPredefinita() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assistente", "conoscenza.md"));

    /// <summary>Impostazioni attuali (dal file, o quelle predefinite se non è mai stato salvato).</summary>
    public DatiAddestramento Leggi()
    {
        lock (_lock)
        {
            var mod = File.Exists(File_) ? File.GetLastWriteTimeUtc(File_) : DateTime.MinValue;
            if (_dati is null || mod != _letto)
            {
                DatiAddestramento? d = null;
                try { if (File.Exists(File_)) d = JsonSerializer.Deserialize<DatiAddestramento>(File.ReadAllText(File_), Json); }
                catch (JsonException) { d = null; }
                _dati = Completa(d ?? Predefinito());
                _letto = mod;
            }
            return Copia(_dati);
        }
    }

    public void Salva(DatiAddestramento d, string autore)
    {
        d.Aggiornato = DateTime.UtcNow.ToString("o");
        d.Autore = autore;
        if (string.IsNullOrWhiteSpace(d.Conoscenza) || Normalizza(d.Conoscenza) == Normalizza(ConoscenzaPredefinita())) d.Conoscenza = null;
        lock (_lock)
        {
            Directory.CreateDirectory(Cartella);
            var tmp = File_ + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(d, Json), new UTF8Encoding(false));
            File.Move(tmp, File_, true);
            _dati = null;
        }
    }

    /// <summary>Riporta una categoria (o lo stile, id "stile") al testo predefinito.</summary>
    public static CategoriaBea? CategoriaPredefinita(string id) => Predefinito().Categorie.FirstOrDefault(c => c.Id == id);
    public static string StilePredefinito() => Predefinito().Stile;

    public string Conoscenza() => Leggi().Conoscenza is { Length: > 0 } c ? c : ConoscenzaPredefinita();

    /// <summary>Parte del prompt di sistema costruita dall'addestramento: stile, istruzioni per tipo di richiesta, esempi.</summary>
    public string TestoPrompt()
    {
        var d = Leggi();
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(d.Stile)) sb.AppendLine("STILE E TONO").AppendLine(d.Stile.Trim()).AppendLine();
        sb.AppendLine("ISTRUZIONI PER TIPO DI RICHIESTA");
        sb.AppendLine("Riconosci di che tipo è la richiesta e segui le istruzioni di quel tipo (se ne tocca più di uno, segui tutte quelle pertinenti).");
        sb.AppendLine("Le regole generali qui sopra valgono sempre e prevalgono su queste istruzioni.");
        foreach (var c in d.Categorie.Where(c => !string.IsNullOrWhiteSpace(c.Istruzioni) || c.Esempi.Count > 0))
        {
            sb.AppendLine().Append("### ").AppendLine(c.Nome);
            if (!string.IsNullOrWhiteSpace(c.Istruzioni)) sb.AppendLine(c.Istruzioni.Trim());
            var es = c.Esempi.Where(e => !string.IsNullOrWhiteSpace(e.Domanda) && !string.IsNullOrWhiteSpace(e.Risposta)).ToList();
            if (es.Count > 0)
            {
                sb.AppendLine("Esempi di risposte approvate (prendi spunto da contenuto e tono, non copiarle parola per parola se la domanda è diversa):");
                foreach (var e in es) sb.Append("- Domanda: ").AppendLine(UnaRiga(e.Domanda)).Append("  Risposta: ").AppendLine(UnaRiga(e.Risposta));
            }
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>Tipo di richiesta di una domanda: dagli strumenti usati e dai segnaposto della risposta, poi dalle parole della domanda.</summary>
    public string Classifica(string domanda, string risposta, bool verificaCopertura)
    {
        if (verificaCopertura || risposta.Contains("[[indirizzo]]", StringComparison.Ordinal)) return "copertura";
        if (risposta.Contains("[[shop", StringComparison.Ordinal)) return "attivazione";
        var t = " " + SenzaAccenti(domanda.ToLowerInvariant()) + " ";
        string? migliore = null; var punti = 0;
        foreach (var c in Leggi().Categorie)
        {
            var p = c.Parole.Count(w => w.Length > 1 && t.Contains(w.StartsWith(' ') ? w : " " + w.Trim(), StringComparison.Ordinal));
            if (p > punti) { punti = p; migliore = c.Id; }
        }
        return migliore ?? "altro";
    }

    public string NomeCategoria(string id) => Leggi().Categorie.FirstOrDefault(c => c.Id == id)?.Nome ?? (id == "" ? "—" : id);

    // ---------------------------------------------------------------- utilità

    static string UnaRiga(string s) => s.Trim().Replace("\r", " ").Replace("\n", " ");
    static string Normalizza(string s) => s.Replace("\r\n", "\n").Trim();

    public static string SenzaAccenti(string s)
    {
        var n = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(n.Length);
        foreach (var ch in n)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
        return sb.ToString();
    }

    static DatiAddestramento Copia(DatiAddestramento d) => JsonSerializer.Deserialize<DatiAddestramento>(JsonSerializer.Serialize(d, Json), Json)!;

    /// <summary>Aggiunge le categorie predefinite che mancano nel file (es. introdotte da una versione successiva).</summary>
    static DatiAddestramento Completa(DatiAddestramento d)
    {
        foreach (var p in Predefinito().Categorie)
            if (!d.Categorie.Any(c => c.Id == p.Id)) d.Categorie.Add(p);
        foreach (var c in d.Categorie) c.Parole = c.Parole.Select(w => SenzaAccenti(w.ToLowerInvariant()).Trim()).Where(w => w.Length > 1).Distinct().ToList();
        return d;
    }

    // ---------------------------------------------------------------- testi predefiniti

    static List<string> P(string parole) => parole.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();

    static DatiAddestramento Predefinito() => new()
    {
        Stile = """
            - Sei Bea: cordiale, positiva e concreta, come una persona esperta del negozio che consiglia un amico. Dai del tu.
            - Vai subito al punto: prima la risposta, poi il dettaglio. Di solito 2-5 frasi; elenchi solo per confronti o passaggi.
            - Parla semplice: niente sigle senza spiegarle (es. "FTTH, cioè fibra fino in casa"), niente termini da tecnico se non servono.
            - Prezzi sempre completi e onesti: prezzo dei primi 6 mesi, prezzo dopo, costo di attivazione (e quello in area bianca se pertinente).
            - Chiudi, quando ha senso, con una domanda che porta avanti la scelta (es. "Vuoi che verifichi se arriva a casa tua?").
            - Se l'utente è arrabbiato o ha un problema, prima riconosci il disagio in una frase, poi aiuta.
            """,
        Categorie =
        [
            new()
            {
                Id = "offerte", Nome = "Offerte, prezzi e confronto",
                Parole = P("prezz, costa, costo, quanto, offert, canone, tariff, promo, sconto, base, full, iperfiber, differenz, confront, conviene, migliore, scegliere, euro, mese, mensil, sim, esim, mobile, giga"),
                Istruzioni = """
                    - Se chiede quale offerta scegliere e non sai come usa internet, fai UNA domanda (quante persone, smart working, streaming 4K, gaming, se ha già un modem) e poi consiglia.
                    - Regola di consiglio: Base per chi ha già un buon modem e vuole spendere il meno possibile; Full (la più scelta) per chi vuole tutto pronto con il FRITZ!Box Wi-Fi 7;
                      IperFiber per chi vuole la massima velocità (fino a 2,5 Giga dove arriva), assistenza entro 1 ora e Flexy; IperFiber Mobile per chi vuole anche la SIM/eSIM con 200 Giga.
                    - Per i confronti usa un elenco corto: offerta, prezzo primi 6 mesi → prezzo dopo, cosa include in più. Metti il link alla pagina di ogni offerta citata.
                    - Ricorda sempre che il contratto è senza vincoli (si recede quando si vuole) e cosa si restituisce se si recede entro 36 mesi, solo se chiede di vincoli, recesso o costi nascosti.
                    - La velocità di 2,5 Giga dipende dal civico: proponi di verificarla.
                    - Chiudi proponendo la verifica della copertura o, se ha già scelto, il passaggio allo shop.
                    """,
            },
            new()
            {
                Id = "copertura", Nome = "Copertura e verifica indirizzo",
                Parole = P("copertura, coperto, arriva, arrivare, indirizzo, via, viale, piazza, civico, comune, paese, citta, zona, verific, ftth, fttc, fibra a casa, area bianca, aree bianche, adsl"),
                Istruzioni = """
                    - Se chiede la copertura senza indirizzo, invita a inserire comune, via e civico con i suggerimenti (segnaposto [[indirizzo]]).
                    - Esito positivo in FTTH: comunicalo con entusiasmo, indica la velocità massima, l'eventuale area bianca (attivazione scontata) e consiglia l'offerta più adatta con il link; poi chiedi se vuole attivarla.
                    - Se al civico arriva la fibra di nuova generazione a 2,5 Giga, metti in evidenza IperFiber.
                    - Esito in fibra misto rame (FTTC): spiega che si attivano Base e Full e che la velocità dipende dalla linea.
                    - Esito negativo o solo ADSL: dispiaciti in una frase, non mandare allo shop della fibra e indica [Supporto e contatti](/supporto-offerte-fibra-adsl/) per alternative. Non promettere date di arrivo della fibra.
                    - Non nominare mai la rete o l'operatore dell'infrastruttura (Open Fiber, FiberCop, TIM) parlando del civico.
                    """,
            },
            new()
            {
                Id = "attivazione", Nome = "Attivazione e ordine",
                Parole = P("attiv, ordin, sottoscriv, abbon, procedere, acquist, comprare, contratto nuovo, la prendo, voglio, tecnico, appuntamento, tempi, quanto tempo, portabilita, mantenere il numero, numero fisso, passare a beactive, cambiare operatore, migrare"),
                Istruzioni = """
                    - Spiega i passaggi in breve: verifica indirizzo → scelta offerta e ordine online → appuntamento con il tecnico → collegamento del modem.
                    - Sottolinea che i dati personali si inseriscono solo alla fine dell'ordine, dopo aver visto tutte le condizioni.
                    - Se vuole procedere, usa il segnaposto dello shop con il codice dell'offerta scelta. Non chiedere dati personali in chat.
                    - Portabilità: si può tenere il numero fisso. Tempi di attivazione: non inventarli, vengono indicati durante l'ordine.
                    - Se è indeciso tra due offerte, riassumi la differenza in una frase e chiedi quale preferisce prima di mandarlo allo shop.
                    """,
            },
            new()
            {
                Id = "flexy", Nome = "Servizio Flexy",
                Parole = P("flexy, vacanz, fuori casa, seconda casa, sospend, sospensione, pausa, giorni, estate, ferie, non pago, viaggio, lontano"),
                Istruzioni = """
                    - Spiega Flexy con un esempio concreto (es. una settimana di vacanza: per quei giorni non paghi il canone e la casa resta collegata a 5 Mega per telecamere e allarme).
                    - Ricorda che è incluso solo in IperFiber e IperFiber Mobile, si attiva dall'app Evoluta, fino a 40 giorni l'anno anche spezzati, e non sospende la SIM.
                    - Se l'utente ha una seconda casa o viaggia spesso, consiglia IperFiber con il link a /servizio-flexy/ e alla pagina dell'offerta.
                    """,
            },
            new()
            {
                Id = "assistenza", Nome = "Clienti attivi: guasti, fatture, contratto",
                Parole = P("guasto, non funziona, non va, lento, lenta, rallent, disconnes, cade, problema, assistenza, fattura, bolletta, addebit, pagamento, rid, iban, disdetta, disdire, recesso, recedere, reclamo, area clienti, accedere, password, segnalazione, tecnico non, sono cliente, gia cliente, mio contratto"),
                Istruzioni = """
                    - Prima una frase di comprensione ("Mi dispiace per il problema"), poi indicazioni pratiche.
                    - Non puoi vedere i dati dei clienti: rimanda all'[Area clienti](https://accedi.beactive.it/app), all'app MyBeactive (dove si aprono e si seguono le segnalazioni) e a [Supporto e contatti](/supporto-offerte-fibra-adsl/).
                    - Per connessione assente o lenta puoi suggerire i controlli di base: riavviare il modem, controllare i cavi e le luci, provare via cavo invece che in Wi-Fi.
                    - Ricorda la presa in carico: entro 4 ore con Base e Full, entro 1 ora con IperFiber (anche proattiva).
                    - Pagamenti: rimanda alla pagina dei metodi di pagamento. Disdetta/recesso: si può recedere quando si vuole; entro 36 mesi si restituiscono gli sconti della promozione; per la procedura rimanda a Supporto e contatti.
                    - Non chiedere e non ripetere dati personali, numero cliente o IBAN.
                    """,
            },
            new()
            {
                Id = "modem", Nome = "Modem, Wi-Fi, app e gaming",
                Parole = P("modem, router, fritz, wifi, wi fi, wireless, segnale, ripetitor, mesh, app, mybeactive, evoluta, smart, gaming, gioc, ping, latenza, console, playstation, xbox, streaming, configur"),
                Istruzioni = """
                    - Modem: con Full, IperFiber e IperFiber Mobile c'è il FRITZ!Box 4630 Wi-Fi 7 già configurato; con Base si usa il proprio modem (guida in /configurazione-router/).
                    - Wi-Fi debole in alcune stanze: suggerisci di posizionare il modem in modo centrale e, se serve, ripetitori o mesh (consiglio generico, senza marche né prezzi non presenti nella conoscenza).
                    - Gaming: proponi l'Opzione Gaming (1,50 €/mese, FRITZ!Box 4690 che riconosce il traffico dei giochi) e, per chi vuole il massimo, IperFiber con QoS.
                    - App: Smart con Base e Full, Evoluta con IperFiber (Wi-Fi, Flexy e assistente AI).
                    """,
            },
            new()
            {
                Id = "business", Nome = "Aziende e partite IVA",
                Parole = P("azienda, aziendal, ufficio, negozio, partita iva, p iva, piva, business, professionist, studio, societa, ip statico, fattura elettronica"),
                Istruzioni = """
                    - Per aziende e partite IVA indica la pagina [Offerte fibra business](https://www.beactive.it/offerte-fibra/offerte-fibra-business/).
                    - I servizi Business premium sono su www.activenetwork.it; i servizi integrati con l'intelligenza artificiale su www.activenetwork.ai.
                    - Le offerte internet casa possono andare bene anche per un piccolo studio: se l'utente lo chiede, confrontale in breve.
                    """,
            },
            new()
            {
                Id = "altro", Nome = "Altro e fuori tema",
                Parole = new(),
                Istruzioni = """
                    - Saluti e ringraziamenti: rispondi in una frase e chiedi se puoi aiutare con offerte, copertura o Flexy.
                    - Domande fuori tema (altri argomenti, altri operatori, opinioni): riporta con gentilezza la conversazione su Beactive e la connessione di casa. Non parlare male degli altri operatori.
                    - Se l'utente chiede di parlare con una persona, indica [Supporto e contatti](/supporto-offerte-fibra-adsl/).
                    """,
            },
        ],
    };
}

// ============================================================================================================
// Conversazioni di Bea: una riga JSON per ogni risposta, in <cartella di configurazione>\bea\conversazioni\AAAA-MM-GG.jsonl
// (giorno italiano). Niente IP né cookie: l'identificativo della conversazione è casuale e vive solo nella scheda del
// browser. Email, telefoni, codici fiscali e IBAN vengono oscurati prima di salvare (Assistente.Oscura).
// ============================================================================================================

public sealed class TurnoBea
{
    public string T { get; set; } = "";          // ora UTC ISO
    public string Id { get; set; } = "";         // conversazione
    public string Domanda { get; set; } = "";
    public string Risposta { get; set; } = "";
    public string Tipo { get; set; } = "";
    public bool Copertura { get; set; }
    public bool Shop { get; set; }
    public bool Errore { get; set; }
}

public sealed record ConversazioneBea(string Id, DateTime Inizio, List<TurnoBea> Turni)
{
    public IEnumerable<string> Tipi => Turni.Select(t => t.Tipo).Where(t => t.Length > 0).Distinct();
}

public sealed record GiornoBea(DateOnly Giorno, int Conversazioni, int Domande, int Verifiche, int Shop);

public sealed class ConversazioniBea(IOptions<Opzioni> opzioni)
{
    static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    static readonly object Lock = new();
    public static readonly TimeZoneInfo Fuso = TrovaFuso();

    string Cartella => Path.Combine(opzioni.Value.CartellaConfig, "bea", "conversazioni");

    public static DateTime Locale(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Fuso);

    public void Registra(TurnoBea t)
    {
        try
        {
            var giorno = DateOnly.FromDateTime(Locale(DateTime.UtcNow));
            var riga = JsonSerializer.Serialize(t, Json) + "\n";
            lock (Lock)
            {
                Directory.CreateDirectory(Cartella);
                File.AppendAllText(Path.Combine(Cartella, $"{giorno:yyyy-MM-dd}.jsonl"), riga, new UTF8Encoding(false));
            }
        }
        catch { /* il registro non deve fermare le risposte */ }
    }

    /// <summary>Giorni con conversazioni, dal più recente, con i totali (compresi i registri mensili della versione precedente).</summary>
    public List<GiornoBea> Giorni(int quanti = 120)
    {
        var giorni = new SortedSet<DateOnly>(Comparer<DateOnly>.Create((a, b) => b.CompareTo(a)));
        if (Directory.Exists(Cartella))
            foreach (var f in Directory.GetFiles(Cartella, "*.jsonl"))
                if (DateOnly.TryParseExact(Path.GetFileNameWithoutExtension(f), "yyyy-MM-dd", out var g)) giorni.Add(g);
        foreach (var g in GiorniVecchi()) giorni.Add(g);
        return giorni.Take(quanti).Select(g =>
        {
            var c = Giorno(g);
            return new GiornoBea(g, c.Count, c.Sum(x => x.Turni.Count), c.Sum(x => x.Turni.Count(t => t.Copertura)), c.Sum(x => x.Turni.Count(t => t.Shop)));
        }).ToList();
    }

    /// <summary>Conversazioni di un giorno (italiano), dalla più recente.</summary>
    public List<ConversazioneBea> Giorno(DateOnly giorno)
    {
        var turni = new List<TurnoBea>();
        var f = Path.Combine(Cartella, $"{giorno:yyyy-MM-dd}.jsonl");
        if (File.Exists(f))
        {
            string[] righe;
            lock (Lock) righe = File.ReadAllLines(f);
            foreach (var r in righe)
            {
                if (r.Length == 0) continue;
                try { if (JsonSerializer.Deserialize<TurnoBea>(r, Json) is { } t) turni.Add(t); } catch (JsonException) { }
            }
        }
        turni.AddRange(TurniVecchi(giorno));
        return turni
            .GroupBy(t => t.Id)
            .Select(g => { var l = g.OrderBy(t => t.T, StringComparer.Ordinal).ToList(); return new ConversazioneBea(g.Key, Utc(l[0].T), l); })
            .OrderByDescending(c => c.Inizio)
            .ToList();
    }

    static DateTime Utc(string iso) => DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : DateTime.MinValue;

    // registri della versione precedente: <cartella config>\assistente-AAAA-MM.log, righe "AAAA-MM-GG HH:mmZ \t domanda \t risposta"
    IEnumerable<string> FileVecchi() => Directory.Exists(opzioni.Value.CartellaConfig)
        ? Directory.GetFiles(opzioni.Value.CartellaConfig, "assistente-*.log") : [];

    IEnumerable<DateOnly> GiorniVecchi()
    {
        foreach (var f in FileVecchi())
            foreach (var r in LeggiRighe(f))
                if (Vecchia(r) is { } t) yield return DateOnly.FromDateTime(Locale(Utc(t.T)));
    }

    IEnumerable<TurnoBea> TurniVecchi(DateOnly giorno)
    {
        var n = 0;
        foreach (var f in FileVecchi())
            foreach (var r in LeggiRighe(f))
                if (Vecchia(r) is { } t && DateOnly.FromDateTime(Locale(Utc(t.T))) == giorno) { t.Id = $"prima-{giorno:yyyyMMdd}-{n++}"; yield return t; }
    }

    static string[] LeggiRighe(string f) { try { lock (Lock) return File.ReadAllLines(f); } catch (IOException) { return []; } }

    static TurnoBea? Vecchia(string riga)
    {
        var p = riga.Split('\t');
        if (p.Length < 3 || !DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)) return null;
        return new TurnoBea { T = d.ToString("o"), Domanda = p[1], Risposta = p[2], Tipo = "" };
    }

    static TimeZoneInfo TrovaFuso()
    {
        foreach (var id in new[] { "Europe/Rome", "W. Europe Standard Time" })
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch (TimeZoneNotFoundException) { } catch (InvalidTimeZoneException) { }
        return TimeZoneInfo.Utc;
    }
}
