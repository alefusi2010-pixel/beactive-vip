using System.Globalization;
using System.Text.Json.Nodes;

namespace BeactiveAdmin.Servizi;

/// <summary>Lettura delle risposte di api/Copertura e api/CoperturaFibraVera per l'assistente:
/// stesse regole di assets/copertura.js (pagina Verifica copertura), riassunte in JSON semplice.</summary>
public static class EsitoCopertura
{
    static string S(JsonNode? o, string k) => o is JsonObject j && j[k] is JsonValue v
        ? (v.TryGetValue<string>(out var s) ? s : v.ToJsonString()) : "";
    static bool Si(string v) => v.Trim().Equals("SI", StringComparison.OrdinalIgnoreCase);
    static bool Attivo(string v) => v.Trim().Equals("ATTIVO", StringComparison.OrdinalIgnoreCase);
    static int? Mbps(string v) =>
        double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d > 0 ? (int)Math.Round(d) : null;
    static string Velocita(int v) => v >= 1000 ? (v / 1000.0).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',') + " Giga" : v + " Mega";

    /// <summary>Primo STATO_BUILDING di Open Fiber in cui l'edificio è attivabile (stesso valore in assets/copertura.js).</summary>
    const int StatoOfAttivabile = 105;

    sealed record Tecnologia(string Cod, string Nome, string Rete, int V, bool Stima);

    /// <summary>Tecnologia per lo shop, come in assets/copertura.js: ftth_of (FTTH Open Fiber), ftth, fttc; vuoto se non c'è fibra.</summary>
    public static string Tec(JsonObject riassunto)
    {
        var t = (riassunto["tecnologie"] as JsonArray ?? []).OfType<JsonObject>().ToList();
        bool Ha(string nome, string? rete = null) => t.Any(x => (string?)x["tecnologia"] == nome && (rete is null || (string?)x["rete"] == rete));
        return Ha("Fibra FTTH", "Open Fiber") ? "ftth_of" : Ha("Fibra FTTH") ? "ftth" : Ha("Fibra misto rame (FTTC)") ? "fttc" : "";
    }

    public static JsonObject Riassumi(JsonNode? cop, JsonNode? fv)
    {
        var comune = S(cop, "ComuneOUT");
        if (comune.Trim().Length == 0 || S(cop, "DescResult").Contains("NOT FOUND", StringComparison.OrdinalIgnoreCase))
            return new JsonObject { ["trovato"] = false, ["nota"] = "Indirizzo non trovato dal servizio: controlla via e civico con le ricerche." };

        var t = new List<Tecnologia>();
        var vFtth = Mbps(S(cop, "VelocitaFTTH"));
        // Open Fiber solo se l'edificio è già attivabile (STATO_BUILDING >= 105, o stato non indicato): CoperturaFibraVera
        // dice OpenFiber=SI anche per edifici in lavorazione (es. 102), dove oggi arriva solo l'FTTC. Stessa regola in copertura.js.
        var stato = (S(fv, "STATO_BUILDING") is { Length: > 0 } sf ? sf : S(cop, "STATO_BUILDING")).Trim();
        var ofAttivabile = stato.Length == 0 || !int.TryParse(stato, out var st) || st >= StatoOfAttivabile;
        if ((Si(S(fv, "OpenFiber")) || Si(S(cop, "OpenFiber"))) && ofAttivabile) t.Add(new("ftth", "Fibra FTTH", "Open Fiber", 2500, false));
        if (Attivo(S(cop, "copertura_bts_nga_vula_ftth"))) t.Add(new("ftth", "Fibra FTTH", "FiberCop (TIM)", Math.Min(vFtth ?? 1000, 1000), false));
        if (Attivo(S(cop, "copertura_evsdl_bts_vula_nga")) && Mbps(S(cop, "VelocitaEVDSL")) is { } ev) t.Add(new("fttc", "Fibra misto rame (FTTC)", "FiberCop (TIM)", ev, true));
        else if (Attivo(S(cop, "copertura_bts_vula_nga")) && Mbps(S(cop, "VelocitaVDSL")) is { } vd) t.Add(new("fttc", "Fibra misto rame (FTTC)", "FiberCop (TIM)", vd, true));
        if (t.Count == 0 && S(cop, "copertura_bts_asimm_eth").Length > 0 && Mbps(S(cop, "VelocitaADSL")) is { } ad) t.Add(new("adsl", "ADSL", "rete TIM", ad, true));
        t = t.OrderByDescending(x => x.V).ToList();

        var ab = (S(cop, "AreaBianca") is { Length: > 0 } a ? a : S(fv, "AreaBianca")).Trim().ToUpperInvariant();
        var areaBianca = ab.Length > 0 && ab != "NO" && ab != "0";
        var ftthOF = t.Any(x => x.Cod == "ftth" && x.Rete == "Open Fiber");
        var ftth = t.Any(x => x.Cod == "ftth");
        var fttc = t.Any(x => x.Cod == "fttc");

        string[] offerte = ftth ? (ftthOF ? ["FiberEvolution Base", "FiberEvolution Full", "IperFiber", "IperFiber Mobile"] : ["FiberEvolution Base", "FiberEvolution Full"])
            : fttc ? ["FiberEvolution Base", "FiberEvolution Full"] : [];
        var nota = ftth ? (ftthOF ? "Arriva la fibra FTTH Open Fiber: attivabili tutte le offerte, IperFiber compresa (fino a 2,5 Giga)." : "Arriva la fibra FTTH: attivabili Base e Full fino a 1 Giga simmetrico.")
            : fttc ? $"Arriva la fibra misto rame (FTTC), velocità stimata fino a {Velocita(t.First(x => x.Cod == "fttc").V)}: attivabili Base e Full a quella velocità."
            : t.Any(x => x.Cod == "adsl") ? "Arriva solo l'ADSL: niente fibra per ora, ci sono le offerte ADSL (pagina /offerte-adsl/offerte-adsl-casa/)."
            : "A questo civico non risultano linee fisse: invitare a contattare il supporto.";

        return new JsonObject
        {
            ["trovato"] = true,
            ["indirizzo"] = $"{S(cop, "IndirizzoOUT")} {S(cop, "CivicoOUT")}, {comune}".Trim(),
            ["tecnologie"] = new JsonArray(t.Select(x => (JsonNode)new JsonObject
            {
                ["tecnologia"] = x.Nome, ["rete"] = x.Rete, ["fino_a"] = Velocita(x.V) + (x.Stima ? " (stima)" : ""),
            }).ToArray()),
            ["area_bianca"] = areaBianca && (ftth || fttc),
            ["offerte_attivabili"] = new JsonArray(offerte.Select(o => (JsonNode)JsonValue.Create(o)!).ToArray()),
            ["nota"] = nota + (areaBianca && (ftth || fttc) ? " Comune in area bianca: attivazione scontata." : "") + " Esito indicativo, confermato prima dell'attivazione.",
        };
    }
}
