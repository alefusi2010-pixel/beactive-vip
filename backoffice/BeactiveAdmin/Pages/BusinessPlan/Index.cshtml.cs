using System.Globalization;
using System.Text;
using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages.BusinessPlan;

/// <summary>Business plan dei 4 servizi: variabili modificabili (nel database) e risultati ricalcolati a ogni apertura.</summary>
public class IndexModel(ArchivioBusinessPlan archivio, ArchivioOrdiniReali ordini, Registro registro, ILogger<IndexModel> log) : PageModel
{
    public static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    public static readonly string[] Schede = ["riepilogo", "margini", "piano", "reali", "variabili", "versioni"];

    [BindProperty(SupportsGet = true)] public string? Scheda { get; set; }
    public string SchedaAttiva => Schede.Contains(Scheda) ? Scheda! : "riepilogo";
    public bool Disponibile { get; private set; }
    public ArchivioBusinessPlan.Stato? Stato { get; private set; }
    public RisultatoBp? R { get; private set; }
    public List<string> Avvisi { get; private set; } = [];
    public List<ArchivioBusinessPlan.Versione> Versioni { get; private set; } = [];
    public string Link(string scheda) => Url.Page("/BusinessPlan/Index", new { scheda })!;

    // ---------- dati reali (ordini dello shop) ----------

    [BindProperty(SupportsGet = true)] public DateOnly? Da { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? A { get; set; }
    [BindProperty(SupportsGet = true)] public bool SoloFirmati { get; set; }
    public bool OrdiniDisponibili { get; private set; }
    public ArchivioOrdiniReali.Risultato? Reali { get; private set; }

    /// <summary>Una riga di distribuzione: ordini reali e quota, con la quota prevista dal piano (anno 1) se c'è.</summary>
    public sealed record Quota(string Voce, int Ordini, double Perc, int Firmati, double? Piano);

    public List<Quota> Distribuzione(Func<ArchivioOrdiniReali.Gruppo, string> chiave, IEnumerable<string> ordine, Dictionary<string, double>? piano = null)
    {
        var g = (Reali?.Gruppi ?? []).Where(x => !SoloFirmati || x.Firmato).ToList();
        var tot = g.Sum(x => x.Ordini);
        var voci = ordine.Where(v => piano?.ContainsKey(v) == true || g.Any(x => chiave(x) == v))
            .Concat(g.Select(chiave).Where(v => !ordine.Contains(v)).Distinct().OrderBy(v => v == ArchivioOrdiniReali.NonIndicato).ThenBy(v => v));
        return voci.Select(v =>
        {
            var n = g.Where(x => chiave(x) == v).Sum(x => x.Ordini);
            var f = g.Where(x => chiave(x) == v && x.Firmato).Sum(x => x.Ordini);
            return new Quota(v, n, tot == 0 ? 0 : (double)n / tot, f, piano is not null && piano.TryGetValue(v, out var pv) ? pv : null);
        }).ToList();
    }

    /// <summary>Gruppo della tecnologia del piano con le stesse voci dello shop: FTTC, FTTH, FTTH CD (area bianca).</summary>
    public static string GruppoTecnologia(TecnologiaBp t) =>
        t.AreaBianca ? "FTTH CD" : t.Nome.Contains("FTTC", StringComparison.OrdinalIgnoreCase) ? "FTTC"
        : t.Nome.Contains("FTTH", StringComparison.OrdinalIgnoreCase) ? "FTTH" : $"{t.Codice} {t.Nome}".Trim();

    /// <summary>Quote dei nuovi clienti del primo anno del piano, per servizio.</summary>
    public static Dictionary<string, double> PianoServizi(VariabiliBp v)
    {
        var tot = v.Servizi.Sum(s => s.Nuovi[0]);
        return v.Servizi.Select((s, i) => (Nome: i < 4 ? ArchivioOrdiniReali.Servizi[i] : s.Nome, s.Nuovi[0]))
            .GroupBy(x => x.Nome).ToDictionary(x => x.Key, x => tot == 0 ? 0 : x.Sum(y => y.Item2) / tot);
    }

    /// <summary>Quote dei nuovi clienti del primo anno del piano, per tecnologia (mix per servizio pesato sui nuovi).</summary>
    public static Dictionary<string, double> PianoTecnologie(VariabiliBp v)
    {
        var d = new Dictionary<string, double>();
        double tot = 0;
        foreach (var s in v.Servizi)
            for (var t = 0; t < v.Tecnologie.Count && t < s.Mix.Length; t++)
            {
                var n = s.Nuovi[0] * s.Mix[t];
                if (n <= 0) continue;
                var k = GruppoTecnologia(v.Tecnologie[t]);
                d[k] = d.GetValueOrDefault(k) + n; tot += n;
            }
        return d.ToDictionary(x => x.Key, x => tot == 0 ? 0 : x.Value / tot);
    }

    // ---------- campi del modulo ----------

    public enum Tipo { Euro, Perc, Intero, Numero, Data, SiNo, Testo }
    public sealed record Campo<T>(string Chiave, string Etichetta, Tipo Tipo, Func<T, object> Leggi, Action<T, object> Scrivi, string Nota = "");

    public static readonly List<Campo<VariabiliBp>> CampiIpotesi =
    [
        new("DataInizio", "Data di inizio del piano", Tipo.Data, v => v.DataInizio, (v, x) => v.DataInizio = (DateOnly)x),
        new("Iva", "Aliquota IVA", Tipo.Perc, v => v.Iva, (v, x) => v.Iva = (double)x, "Per scorporare il listino IVA inclusa"),
        new("MesiAnalisi", "Mesi su cui calcolare il margine per cliente", Tipo.Intero, v => v.MesiAnalisi, (v, x) => v.MesiAnalisi = (int)(double)x),
        new("CommIncasso", "Commissioni di incasso (% sui ricavi)", Tipo.Perc, v => v.CommIncasso, (v, x) => v.CommIncasso = (double)x, "SDD, PayPal: media ponderata"),
        new("SpeseIncasso", "Spese di incasso addebitate al cliente (€/mese, IVA inclusa)", Tipo.Euro, v => v.SpeseIncasso, (v, x) => v.SpeseIncasso = (double)x, "Ricavo aggiunto per ogni cliente attivo"),
        new("RicavoCessazione", "Importo a carico del cliente alla cessazione (€, IVA inclusa)", Tipo.Euro, v => v.RicavoCessazione, (v, x) => v.RicavoCessazione = (double)x, "Ricavo una tantum per ogni cessazione"),
        new("MesiModem", "Durata del canone modem (mesi)", Tipo.Intero, v => v.MesiModem, (v, x) => v.MesiModem = (int)(double)x, "Oltre questa durata il cliente non genera più il costo del modem"),
        new("RitardoCosti", "Ritardo di pagamento dei costi (mesi)", Tipo.Intero, v => v.RitardoCosti, (v, x) => v.RitardoCosti = (int)(double)x, "Flusso di cassa: costi ricorrenti e una tantum escono N mesi dopo; il canone modem no"),
        new("Cac", "Costo marketing per nuovo cliente (€)", Tipo.Euro, v => v.Cac, (v, x) => v.Cac = (double)x, "Google Ads, social, comparatori"),
        new("CommRiv", "Commissione rivenditore/agente per attivazione (€)", Tipo.Euro, v => v.CommRiv, (v, x) => v.CommRiv = (double)x, "Media ponderata sui canali CodRiv"),
        new("FissiPersonale", "Costi fissi mensili anno 1 – personale (€)", Tipo.Euro, v => v.FissiPersonale, (v, x) => v.FissiPersonale = (double)x),
        new("FissiIT", "Costi fissi mensili anno 1 – sede, IT, piattaforme, licenze (€)", Tipo.Euro, v => v.FissiIT, (v, x) => v.FissiIT = (double)x),
        new("FissiMarketing", "Costi fissi mensili anno 1 – marketing di marca (€)", Tipo.Euro, v => v.FissiMarketing, (v, x) => v.FissiMarketing = (double)x),
        new("FissiAltri", "Costi fissi mensili anno 1 – altri costi generali (€)", Tipo.Euro, v => v.FissiAltri, (v, x) => v.FissiAltri = (double)x),
        new("CrescitaFissi", "Crescita annua dei costi fissi", Tipo.Perc, v => v.CrescitaFissi, (v, x) => v.CrescitaFissi = (double)x, "Applicata dall'anno 2"),
        new("CrescitaCostiVariabili", "Crescita annua dei costi variabili", Tipo.Perc, v => v.CrescitaCostiVariabili, (v, x) => v.CrescitaCostiVariabili = (double)x, "Costi industriali ricorrenti, una tantum e di disattivazione, dall'anno 2"),
        new("CrescitaRicavi", "Crescita dei ricavi ricorrenti a ogni aumento", Tipo.Perc, v => v.CrescitaRicavi, (v, x) => v.CrescitaRicavi = (double)x, "Canoni, spese di incasso e Gaming dei clienti attivi"),
        new("MesiRisconto", "Mesi di risconto dei costi di attivazione e commerciali", Tipo.Intero, v => v.MesiRisconto, (v, x) => v.MesiRisconto = (int)(double)x, "96 = 8 anni. Solo conto economico (margine, EBITDA): la cassa resta al pagamento. 0 = tutto nel mese"),
        new("IntervalloRicavi", "Intervallo degli aumenti dei ricavi (anni)", Tipo.Intero, v => v.IntervalloRicavi, (v, x) => v.IntervalloRicavi = (int)(double)x, "2 = aumento all'inizio degli anni 3, 5, 7, 9; 0 = nessun aumento"),
        new("GamingPrezzo", "Opzione Gaming – prezzo (€/mese, IVA inclusa)", Tipo.Euro, v => v.GamingPrezzo, (v, x) => v.GamingPrezzo = (double)x),
        new("GamingQuota", "Opzione Gaming – quota di clienti che la prende", Tipo.Perc, v => v.GamingQuota, (v, x) => v.GamingQuota = (double)x),
        new("GamingModem", "Opzione Gaming – costo in più del FRITZ!Box 4690 (€ una tantum)", Tipo.Euro, v => v.GamingModem, (v, x) => v.GamingModem = (double)x),
    ];

    public static readonly List<Campo<ServizioBp>> CampiListino =
    [
        new("Nome", "Nome del servizio", Tipo.Testo, s => s.Nome, (s, x) => s.Nome = (string)x),
        new("CanonePromo", "Canone promo (€/mese)", Tipo.Euro, s => s.CanonePromo, (s, x) => s.CanonePromo = (double)x),
        new("MesiPromo", "Mesi di promo", Tipo.Intero, s => s.MesiPromo, (s, x) => s.MesiPromo = (int)(double)x),
        new("RegimeStandard", "Canone a regime standard (€/mese)", Tipo.Euro, s => s.RegimeStandard, (s, x) => s.RegimeStandard = (double)x),
        new("RegimeAreaBianca", "Canone a regime area bianca (€/mese)", Tipo.Euro, s => s.RegimeAreaBianca, (s, x) => s.RegimeAreaBianca = (double)x),
        new("AttivazioneStandard", "Attivazione standard (€)", Tipo.Euro, s => s.AttivazioneStandard, (s, x) => s.AttivazioneStandard = (double)x),
        new("AttivazioneAreaBianca", "Attivazione area bianca (€)", Tipo.Euro, s => s.AttivazioneAreaBianca, (s, x) => s.AttivazioneAreaBianca = (double)x),
        new("Deposito", "Deposito cauzionale modem (€)", Tipo.Euro, s => s.Deposito, (s, x) => s.Deposito = (double)x),
    ];

    public static readonly List<Campo<ServizioBp>> CampiComponenti =
    [
        new("ModemIncluso", "Modem incluso", Tipo.SiNo, s => s.ModemIncluso, (s, x) => s.ModemIncluso = (bool)x),
        new("CanoneModem", "Canone modem (€/mese per cliente)", Tipo.Euro, s => s.CanoneModem, (s, x) => s.CanoneModem = (double)x),
        new("SpedizioneModem", "Spedizione e preconfigurazione modem (€)", Tipo.Euro, s => s.SpedizioneModem, (s, x) => s.SpedizioneModem = (double)x),
        new("Voce", "Linea voce VoIP (€/mese)", Tipo.Euro, s => s.Voce, (s, x) => s.Voce = (double)x),
        new("Sim", "SIM / eSIM (€/mese)", Tipo.Euro, s => s.Sim, (s, x) => s.Sim = (double)x),
        new("AttivazioneSim", "Attivazione SIM / eSIM (€ una tantum)", Tipo.Euro, s => s.AttivazioneSim, (s, x) => s.AttivazioneSim = (double)x),
        new("Assistenza", "Assistenza (€/mese per cliente)", Tipo.Euro, s => s.Assistenza, (s, x) => s.Assistenza = (double)x),
        new("App", "App dedicata (€/mese per cliente)", Tipo.Euro, s => s.App, (s, x) => s.App = (double)x),
        new("Mbps", "Banda media in ora di punta (Mbps per cliente)", Tipo.Numero, s => s.Mbps, (s, x) => s.Mbps = (double)x),
        new("QoS", "Usa QoS prioritario", Tipo.SiNo, s => s.QoS, (s, x) => s.QoS = (bool)x),
        new("GiorniFlexy", "Giorni Flexy usati per cliente all'anno", Tipo.Numero, s => s.GiorniFlexy, (s, x) => s.GiorniFlexy = (double)x),
        new("AltriVariabili", "Altri costi variabili (€/mese)", Tipo.Euro, s => s.AltriVariabili, (s, x) => s.AltriVariabili = (double)x),
    ];

    public static readonly List<Campo<TecnologiaBp>> CampiTecnologie =
    [
        new("Nome", "Tecnologia", Tipo.Testo, t => t.Nome, (t, x) => t.Nome = (string)x),
        new("Fornitore", "Fornitore / rete", Tipo.Testo, t => t.Fornitore, (t, x) => t.Fornitore = (string)x),
        new("AreaBianca", "Prezzi da area bianca", Tipo.SiNo, t => t.AreaBianca, (t, x) => t.AreaBianca = (bool)x),
        new("IperFiber", "IperFiber attivabile", Tipo.SiNo, t => t.IperFiber, (t, x) => t.IperFiber = (bool)x),
        new("Accesso", "Canone di accesso (€/mese)", Tipo.Euro, t => t.Accesso, (t, x) => t.Accesso = (double)x),
        new("CostoMbps", "Costo banda (€ per Mbps/mese)", Tipo.Euro, t => t.CostoMbps, (t, x) => t.CostoMbps = (double)x),
        new("QoS", "QoS prioritario (€/mese, profili IperFiber)", Tipo.Euro, t => t.QoS, (t, x) => t.QoS = (double)x),
        new("ContributoAttivazione", "Contributo di attivazione (€)", Tipo.Euro, t => t.ContributoAttivazione, (t, x) => t.ContributoAttivazione = (double)x),
        new("Intervento", "Intervento tecnico / installazione (€)", Tipo.Euro, t => t.Intervento, (t, x) => t.Intervento = (double)x),
        new("Disattivazione", "Costo di disattivazione (€)", Tipo.Euro, t => t.Disattivazione, (t, x) => t.Disattivazione = (double)x),
        new("Cessazioni", "Cessazioni mensili (% clienti attivi)", Tipo.Perc, t => t.Cessazioni, (t, x) => t.Cessazioni = (double)x),
        new("Note", "Note", Tipo.Testo, t => t.Note, (t, x) => t.Note = (string)x),
    ];

    /// <summary>Valore da mettere nel campo del modulo (percentuali × 100, decimali con la virgola, senza separatore delle migliaia).</summary>
    public static string Valore(Tipo tipo, object x) => tipo switch
    {
        Tipo.Perc => ((double)x * 100).ToString("0.####", It),
        Tipo.Euro or Tipo.Numero => ((double)x).ToString("0.####", It),
        Tipo.Intero => Convert.ToDouble(x, CultureInfo.InvariantCulture).ToString("0", It),
        Tipo.Data => ((DateOnly)x).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        Tipo.SiNo => (bool)x ? "true" : "false",
        _ => x?.ToString() ?? "",
    };

    static bool Numero(string? testo, out double x)
    {
        var s = (testo ?? "").Replace("€", "").Replace("%", "").Replace(" ", "").Replace("\u00a0", "").Trim();
        if (s.Length == 0) { x = 0; return true; }
        if (s.Contains(',')) s = s.Replace(".", "").Replace(',', '.');
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out x) && double.IsFinite(x);
    }

    object? Converti(Tipo tipo, string nome, string etichetta, List<string> errori)
    {
        var testo = Request.Form[nome].LastOrDefault();
        switch (tipo)
        {
            case Tipo.SiNo: return testo == "true";
            case Tipo.Testo: return (testo ?? "").Trim() is var t && t.Length > 200 ? t[..200] : t;
            case Tipo.Data:
                if (DateOnly.TryParseExact(testo, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return d;
                errori.Add($"{etichetta}: data non valida."); return null;
            default:
                if (!Numero(testo, out var x)) { errori.Add($"{etichetta}: «{testo}» non è un numero."); return null; }
                if (tipo == Tipo.Intero && (x < 0 || x > 1000 || x != Math.Floor(x))) { errori.Add($"{etichetta}: serve un numero intero tra 0 e 1000."); return null; }
                return tipo == Tipo.Perc ? x / 100 : x;
        }
    }

    // ---------- pagine ----------

    public async Task OnGetAsync(CancellationToken ct)
    {
        Disponibile = archivio.Disponibile;
        if (!Disponibile) return;
        Stato = await archivio.Leggi(ct);
        R = CalcoloBp.Calcola(Stato.Variabili);
        Avvisi = Stato.Variabili.Avvisi();
        if (SchedaAttiva == "versioni") Versioni = await archivio.Versioni(ct);
        if (SchedaAttiva == "reali")
        {
            OrdiniDisponibili = ordini.Disponibile;
            if (OrdiniDisponibili) Reali = await ordini.Leggi(Da, A?.AddDays(1), ct);
        }
    }

    /// <summary>Piano mensile in CSV (separatore ; e virgola decimale, si apre direttamente in Excel).</summary>
    public async Task<IActionResult> OnGetCsvAsync(CancellationToken ct)
    {
        if (!archivio.Disponibile) return NotFound();
        var r = CalcoloBp.Calcola((await archivio.Leggi(ct)).Variabili);
        var sb = new StringBuilder();
        var nomi = r.V.Servizi.Select(s => s.Nome).ToList();
        var testa = new List<string> { "Mese", "Data", "Anno" };
        foreach (var n in nomi) testa.AddRange([$"{n} nuovi", $"{n} cessati", $"{n} attivi", $"{n} in promo"]);
        testa.AddRange(["Clienti attivi", "Ricavi canoni", "Ricavi attivazioni", "Ricavi cessazioni", "Ricavi totali", "Costi industriali ricorrenti",
            "Costi una tantum sostenuti", "Costi una tantum di competenza", "Risconti attivi", "Costi di disattivazione", "Margine lordo", "Costi fissi", "EBITDA", "EBITDA cumulato", "Canone modem",
            "Costi ricorrenti cassa", "Costi una tantum cassa", "Deposito incassato", "Deposito restituito", "Flusso di cassa", "Flusso di cassa cumulato", "Deposito in garanzia"]);
        sb.AppendLine(string.Join(';', testa));
        static string N(double x) => x.ToString("0.##", It);
        foreach (var m in r.Piano)
        {
            var c = new List<string> { m.Mese.ToString(It), m.Data.ToString("MM/yyyy", It), m.Anno.ToString(It) };
            for (var s = 0; s < 4; s++) c.AddRange([N(m.Nuovi[s]), N(m.Cessati[s]), N(m.Attivi[s]), N(m.InPromo[s])]);
            c.AddRange(new[] { m.AttiviTotali, m.RicaviCanoni, m.RicaviAttivazioni, m.RicaviCessazioni, m.Ricavi, m.CostiRicorrenti, m.CostiUnaTantum, m.CostiUnaTantumCompetenza, m.Risconti,
                m.CostiDisattivazione, m.MargineLordo, m.CostiFissi, m.Ebitda, m.EbitdaCumulato, m.CanoneModem, m.CostiRicorrentiCassa, m.UnaTantumCassa,
                m.DepositoIncassato, m.DepositoRestituito, m.FlussoCassa, m.FlussoCumulato, m.DepositoInGaranzia }.Select(N));
            sb.AppendLine(string.Join(';', c));
        }
        registro.Scrivi(User.Identity!.Name!, "Business plan: scaricato il piano mensile");
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(), "text/csv; charset=utf-8",
            $"business-plan-piano-{DateTime.Now:yyyy-MM-dd}.csv");
    }

    public async Task<IActionResult> OnPostSalvaAsync(CancellationToken ct)
    {
        if (!archivio.Disponibile) return RedirectToPage(new { scheda = "variabili" });
        var v = (await archivio.Leggi(ct)).Variabili;
        var errori = new List<string>();
        foreach (var c in CampiIpotesi)
            if (Converti(c.Tipo, "i." + c.Chiave, c.Etichetta, errori) is { } x) c.Scrivi(v, x);
        for (var s = 0; s < 4; s++)
        {
            var sv = v.Servizi[s];
            foreach (var c in CampiListino.Concat(CampiComponenti))
                if (Converti(c.Tipo, $"s{s}.{c.Chiave}", $"{sv.Nome} – {c.Etichetta}", errori) is { } x) c.Scrivi(sv, x);
            for (var a = 0; a < VariabiliBp.Anni; a++)
                if (Converti(Tipo.Numero, $"s{s}.n{a}", $"{sv.Nome} – nuovi/mese anno {a + 1}", errori) is double n) sv.Nuovi[a] = n;
            for (var t = 0; t < 6; t++)
                if (Converti(Tipo.Perc, $"s{s}.m{t}", $"{sv.Nome} – mix {v.Tecnologie[t].Codice}", errori) is double m) sv.Mix[t] = m;
        }
        for (var t = 0; t < 6; t++)
            foreach (var c in CampiTecnologie)
                if (Converti(c.Tipo, $"t{t}.{c.Chiave}", $"{v.Tecnologie[t].Codice} – {c.Etichetta}", errori) is { } x) c.Scrivi(v.Tecnologie[t], x);
        if (errori.Count > 0)
        {
            TempData["Errore"] = "Variabili non salvate. " + string.Join(" ", errori.Take(8)) + (errori.Count > 8 ? $" (e altri {errori.Count - 8})" : "");
            return RedirectToPage(new { scheda = "variabili" });
        }
        await archivio.Salva(v, User.Identity!.Name!, "Modifica dal back office", ct);
        registro.Scrivi(User.Identity!.Name!, "Business plan: variabili salvate");
        TempData["Messaggio"] = "Variabili salvate: risultati ricalcolati.";
        return RedirectToPage(new { scheda = "riepilogo" });
    }

    public async Task<IActionResult> OnPostImportaAsync(IFormFile? file, CancellationToken ct)
    {
        if (!archivio.Disponibile) return RedirectToPage(new { scheda = "variabili" });
        if (file is null || file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Errore"] = "Scegli il file Excel del business plan (.xlsx).";
            return RedirectToPage(new { scheda = "variabili" });
        }
        try
        {
            await using var s = file.OpenReadStream();
            using var copia = new MemoryStream();
            await s.CopyToAsync(copia, ct);
            copia.Position = 0;
            var v = ImportaExcelBp.Leggi(copia, out var note);
            // il file Excel non ha gli aumenti nel tempo: se mancano, restano quelli già impostati nel back office
            var attuali = (await archivio.Leggi(ct)).Variabili;
            if (!note.Any(n => n.StartsWith("Crescite lette", StringComparison.Ordinal)))
            {
                v.CrescitaCostiVariabili = attuali.CrescitaCostiVariabili;
                v.CrescitaRicavi = attuali.CrescitaRicavi;
                v.IntervalloRicavi = attuali.IntervalloRicavi;
                v.MesiRisconto = attuali.MesiRisconto;
            }
            var nome = Path.GetFileName(file.FileName);
            await archivio.Salva(v, User.Identity!.Name!, "Importato da " + nome, ct);
            registro.Scrivi(User.Identity!.Name!, "Business plan: importato " + nome);
            TempData["Messaggio"] = $"Importato «{nome}». " + string.Join(" ", note);
            return RedirectToPage(new { scheda = "riepilogo" });
        }
        catch (ImportaExcelBp.Errore e)
        {
            TempData["Errore"] = "Importazione non riuscita: " + e.Message;
        }
        catch (Exception e) when (e is System.Xml.XmlException or KeyNotFoundException or NullReferenceException or InvalidOperationException)
        {
            log.LogWarning(e, "Importazione del business plan non riuscita");
            TempData["Errore"] = "Importazione non riuscita: il file non ha la struttura del business plan.";
        }
        return RedirectToPage(new { scheda = "variabili" });
    }

    public async Task<IActionResult> OnPostRipristinaAsync(int id, CancellationToken ct)
    {
        if (!archivio.Disponibile) return RedirectToPage(new { scheda = "versioni" });
        var v = await archivio.LeggiVersione(id, ct);
        if (v is null) { TempData["Errore"] = "Versione non trovata."; return RedirectToPage(new { scheda = "versioni" }); }
        await archivio.Salva(v, User.Identity!.Name!, $"Ripristinata la versione {id}", ct);
        registro.Scrivi(User.Identity!.Name!, $"Business plan: ripristinata la versione {id}");
        TempData["Messaggio"] = "Versione ripristinata.";
        return RedirectToPage(new { scheda = "riepilogo" });
    }

    // ---------- formati ----------

    public static string Euro(double x, int dec = 0) => Math.Abs(x) < 0.005 ? "–" : x.ToString(dec == 0 ? "#,##0 €" : "#,##0.00 €", It);
    public static string Num(double x, int dec = 0) => Math.Abs(x) < 0.05 ? "–" : x.ToString(dec == 0 ? "#,##0" : "#,##0.0", It);
    public static string Perc(double x) => Math.Abs(x) < 0.0005 ? "–" : x.ToString("0.0%", It);
    public static string Neg(double x) => x < 0 ? "neg" : "";
}
