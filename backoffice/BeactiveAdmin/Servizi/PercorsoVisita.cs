namespace BeactiveAdmin.Servizi;

/// <summary>Una visita raccontata per tappe (back office → Visite → dettaglio): ogni pagina del sito aperta e ogni passo dello shop
/// è una tappa, con il tempo attivo e quello che è successo lì. Solo calcolo sugli eventi già salvati, nessuna lettura dal database.</summary>
public sealed class PercorsoVisita
{
    /// <summary>Righe del grafico: 0 pagine del sito, 1 pagine del sito in cui ha verificato la copertura, 2-9 passi 1-8 dello shop.</summary>
    public const int RigaSito = 0, RigaCopertura = 1;
    static readonly TimeSpan SogliaPausa = TimeSpan.FromMinutes(5);

    public sealed class Tappa
    {
        public required int Numero { get; init; }
        /// <summary>0 = pagina del sito, 1-8 = passo dello shop.</summary>
        public required int Passo { get; init; }
        public required string Nome { get; init; }
        public string? Pagina { get; init; }
        public required DateTime Inizio { get; init; }
        /// <summary>Ora dell'ultimo evento della tappa.</summary>
        public DateTime Ultimo { get; set; }
        public int Secondi { get; set; }
        public int Scroll { get; set; }
        public int Campi { get; set; }
        public bool Indietro { get; set; }
        public bool Bea { get; set; }
        public string? Copertura { get; set; }
        public List<string> Clic { get; } = [];
        public List<string> Errori { get; } = [];
        /// <summary>Tempo senza attività prima di questa tappa, se lungo almeno 5 minuti.</summary>
        public TimeSpan? Pausa { get; set; }
        /// <summary>Passo dello shop precedente a quello della tappa di shop prima: il cliente è tornato indietro.</summary>
        public bool Ritorno { get; set; }

        public bool Shop => Passo > 0;
        public int Riga => Shop ? Passo + 1 : Copertura is null ? RigaSito : RigaCopertura;
    }

    public List<Tappa> Tappe { get; } = [];
    public int Ritorni => Tappe.Count(t => t.Ritorno);
    public int Errori => Tappe.Sum(t => t.Errori.Count);
    public Tappa? PiuLunga => Tappe.Where(t => t.Secondi > 0).MaxBy(t => t.Secondi);

    public PercorsoVisita(IReadOnlyList<Visite.Evento> eventi)
    {
        for (var i = 0; i < eventi.Count; i++)
        {
            var e = eventi[i];
            if (e.Tipo == "pagina") { Aggiungi(e, 0, Titolo(e)); continue; }
            if (e.Tipo == "shop-passo" && e.Valore is > 0 and <= Visite.PassoOrdine) { Aggiungi(e, e.Valore.Value, Visite.PassoShop(e.Valore)); continue; }

            // tornando a una pagina tenuta in memoria dal browser, «indietro» arriva subito prima della pagina
            if (e.Tipo == "indietro" && i + 1 < eventi.Count && eventi[i + 1] is { Tipo: "pagina" } dopo && dopo.Pagina == e.Pagina
                && dopo.Ora - e.Ora < TimeSpan.FromSeconds(2))
            {
                Aggiungi(dopo, 0, Titolo(dopo)).Indietro = true;
                i++;
                continue;
            }

            var t = Dove(e);
            if (t is null) continue;
            if (e.Ora > t.Ultimo) t.Ultimo = e.Ora;
            switch (e.Tipo)
            {
                case "tempo":
                    t.Secondi += e.Valore ?? 0;
                    if (int.TryParse(e.Dettaglio, out var s)) t.Scroll = Math.Max(t.Scroll, s);
                    break;
                case "shop-tempo": t.Secondi += e.Valore ?? 0; break;
                case "scroll": t.Scroll = Math.Max(t.Scroll, e.Valore ?? 0); break;
                case "shop-campo": if (e.Valore != 0) t.Campi++; break;
                case "clic" or "shop": if (e.Dettaglio is { Length: > 0 }) t.Clic.Add(e.Dettaglio); break;
                case "shop-errore": t.Errori.Add(e.Dettaglio ?? ""); break;
                case "copertura": t.Copertura = e.Dettaglio ?? ""; break;
                case "bea": t.Bea = true; break;
                case "indietro": t.Indietro = true; break;
            }
        }

        var passoPrima = 0;
        DateTime? fine = null;
        foreach (var t in Tappe)
        {
            if (fine is { } f && t.Inizio - f >= SogliaPausa) t.Pausa = t.Inizio - f;
            if (fine is null || t.Ultimo > fine) fine = t.Ultimo;
            if (!t.Shop) continue;
            t.Ritorno = t.Passo < passoPrima;
            passoPrima = t.Passo;
        }
    }

    Tappa Aggiungi(Visite.Evento e, int passo, string nome)
    {
        var t = new Tappa { Numero = Tappe.Count + 1, Passo = passo, Nome = nome, Pagina = e.Pagina, Inizio = e.Ora, Ultimo = e.Ora };
        Tappe.Add(t);
        return t;
    }

    /// <summary>La tappa a cui appartiene un evento: con due schede aperte gli eventi si alternano, quindi conta la pagina, non solo l'ordine.</summary>
    Tappa? Dove(Visite.Evento e)
    {
        if (e.Tipo == "shop-tempo" && e.Dettaglio is { Length: > 0 } d && d[0] is >= '1' and <= '8')
            return Tappe.FindLast(t => t.Passo == d[0] - '0');
        if (e.Tipo.StartsWith("shop-", StringComparison.Ordinal) || e.Pagina is { Length: > 0 } p && p[0] != '/')
            return Tappe.FindLast(t => t.Shop);
        return Tappe.FindLast(t => !t.Shop && t.Pagina == e.Pagina);
    }

    static string Titolo(Visite.Evento e)
    {
        if (e.Pagina is "/" or "/index.html") return "Home";
        // i titoli finiscono con il nome del sito: «Offerta Full | Beactive»
        var t = (e.Dettaglio ?? "").Split(" | ")[0].Trim();
        return t.Length > 0 ? t : e.Pagina ?? "Pagina";
    }
}
