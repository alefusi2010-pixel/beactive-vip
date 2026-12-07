using System.Globalization;
using System.Text.Json.Nodes;

namespace BeactiveAdmin.Servizi;

/// <summary>Lettura della risposta di api/Copertura per l'assistente (la "fibra vera", CoperturaFibraVera, per Beactive non si usa):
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

    sealed record Tecnologia(string Cod, string Nome, string Rete, int V, bool Stima);

    /// <summary>Tecnologia per lo shop, come in assets/copertura.js: ftth_of (FTTH su cui si attiva IperFiber: Open Fiber o FiberCop XGS-PON), ftth, fttc; vuoto se non c'è fibra.</summary>
    public static string Tec(JsonObject riassunto) => (string?)riassunto["tec"] ?? "";

    public static JsonObject Riassumi(JsonNode? cop)
    {
        var comune = S(cop, "ComuneOUT");
        if (comune.Trim().Length == 0 || S(cop, "DescResult").Contains("NOT FOUND", StringComparison.OrdinalIgnoreCase))
            return new JsonObject { ["trovato"] = false, ["nota"] = "Indirizzo non trovato dal servizio: controlla via e civico con le ricerche." };

        var t = new List<Tecnologia>();
        var vFtth = Mbps(S(cop, "VelocitaFTTH"));
        // FTTH: stessa regola di assets/copertura.js e della vecchia pagina ASP, solo sulla risposta di api/Copertura
        // (CoperturaFibraVera può dire OpenFiber=SI dove arriva solo l'FTTC).
        var bianca = Si(S(cop, "AreaBianca"));
        var sb = S(cop, "STATO_BUILDING").Trim();
        var ss = S(cop, "STATO_SCALA_PALAZZINA").Trim();
        var ofOk = Si(S(cop, "OpenFiber")) && (bianca
            ? sb is "102" or "602" || ss is "102" or "602"
            : ss is "110" or "104" or "102" or "602" or "105" or "106");
        if (ofOk) t.Add(new("ftth", "Fibra FTTH", "Open Fiber", 2500, false));
        // FTTH FiberCop: dove la rete è XGS-PON si attiva anche IperFiber (2,5 Giga), altrimenti fino a 1 Giga
        var xgs = Si(S(cop, "CoperturaTIM_XGSPON"));
        if (S(cop, "copertura_bts_nga_vula_ftth").Contains("ATTIV", StringComparison.OrdinalIgnoreCase)) t.Add(new("ftth", "Fibra FTTH", "FiberCop (TIM)", xgs ? 2500 : Math.Min(vFtth ?? 1000, 1000), false));
        if (Attivo(S(cop, "FastwebGPON")) || Attivo(S(cop, "FastwebGPONseamless"))) t.Add(new("ftth", "Fibra FTTH", "Fastweb", 1000, false));
        if (Attivo(S(cop, "copertura_evsdl_bts_vula_nga")) && Mbps(S(cop, "VelocitaEVDSL")) is { } ev) t.Add(new("fttc", "Fibra misto rame (FTTC)", "FiberCop (TIM)", ev, true));
        else if (Attivo(S(cop, "copertura_bts_vula_nga")) && Mbps(S(cop, "VelocitaVDSL")) is { } vd) t.Add(new("fttc", "Fibra misto rame (FTTC)", "FiberCop (TIM)", vd, true));
        if (t.Count == 0 && S(cop, "copertura_bts_asimm_eth").Length > 0 && Mbps(S(cop, "VelocitaADSL")) is { } ad) t.Add(new("adsl", "ADSL", "rete TIM", ad, true));
        t = t.OrderByDescending(x => x.V).ToList();

        var ab = S(cop, "AreaBianca").Trim().ToUpperInvariant();
        var areaBianca = ab.Length > 0 && ab != "NO" && ab != "0";
        // IperFiber: FTTH Open Fiber oppure FiberCop XGS-PON (2,5 Giga)
        var ftthOF = t.Any(x => x.Cod == "ftth" && x.V >= 2500);
        var ftth = t.Any(x => x.Cod == "ftth");
        var fttc = t.Any(x => x.Cod == "fttc");

        string[] offerte = ftth ? (ftthOF ? ["FiberEvolution Base", "FiberEvolution Full", "IperFiber", "IperFiber Mobile"] : ["FiberEvolution Base", "FiberEvolution Full"])
            : fttc ? ["FiberEvolution Base", "FiberEvolution Full"] : [];
        var nota = ftth ? (ftthOF ? "Arriva la fibra FTTH: attivabili tutte le offerte, IperFiber compresa (fino a 2,5 Giga)." : "Arriva la fibra FTTH: attivabili Base e Full fino a 1 Giga simmetrico.")
            : fttc ? $"Arriva la fibra misto rame (FTTC), velocità stimata fino a {Velocita(t.First(x => x.Cod == "fttc").V)}: attivabili Base e Full a quella velocità."
            : t.Any(x => x.Cod == "adsl") ? "Arriva solo l'ADSL: niente fibra per ora, ci sono le offerte ADSL (pagina /offerte-adsl/offerte-adsl-casa/)."
            : "A questo civico non risultano linee fisse: invitare a contattare il supporto.";

        return new JsonObject
        {
            ["trovato"] = true,
            ["tec"] = ftth ? (ftthOF ? "ftth_of" : "ftth") : fttc ? "fttc" : "",
            ["indirizzo"] = $"{S(cop, "IndirizzoOUT")} {S(cop, "CivicoOUT")}, {comune}".Trim(),
            // solo la tecnologia migliore, senza la rete dell'operatore (non va mostrata ai clienti)
            ["tecnologia_migliore"] = t.Count == 0 ? null : new JsonObject
            {
                ["tecnologia"] = t[0].Nome, ["fino_a"] = Velocita(t[0].V) + (t[0].Stima ? " (stima)" : ""),
            },
            ["area_bianca"] = areaBianca && (ftth || fttc),
            ["offerte_attivabili"] = new JsonArray(offerte.Select(o => (JsonNode)JsonValue.Create(o)!).ToArray()),
            ["nota"] = nota + " Non nominare la rete o l'operatore dell'infrastruttura." + (areaBianca && (ftth || fttc) ? " Comune in area bianca: attivazione scontata." : "") + " Esito indicativo, confermato prima dell'attivazione.",
        };
    }
}
