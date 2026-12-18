using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;

namespace BeactiveAdmin.Servizi;

// Business plan dei 4 servizi internet casa (back office → Business plan, solo amministratori).
// Stesso modello del file Excel "Beactive-business-plan-4-servizi.xlsx": variabili per tecnologia/fornitore e per servizio,
// margini unitari, coorti per servizio × tecnologia, piano mensile su 10 anni con flusso di cassa.
// Le variabili stanno solo nel database (dbo.BusinessPlan), mai nel repository: i valori predefiniti qui sotto sono di esempio.

/// <summary>Tutte le variabili del modello. Importi IVA esclusa, listino IVA inclusa, percentuali come frazioni (0,22 = 22%).</summary>
public sealed class VariabiliBp
{
    public const int Mesi = 120;
    public const int Anni = Mesi / 12;

    public DateOnly DataInizio { get; set; } = new(2027, 1, 1);
    public double Iva { get; set; } = 0.22;
    public int MesiAnalisi { get; set; } = 36;
    public double CommIncasso { get; set; } = 0.015;
    public double SpeseIncasso { get; set; }          // €/mese IVA inclusa addebitati al cliente
    public double RicavoCessazione { get; set; }      // € IVA inclusa a ogni cessazione
    public int MesiModem { get; set; } = 60;          // durata del canone modem
    public int RitardoCosti { get; set; }             // mesi di ritardo dei pagamenti (flusso di cassa)
    public double Cac { get; set; } = 60;
    public double CommRiv { get; set; }
    public double FissiPersonale { get; set; } = 25000;
    public double FissiIT { get; set; } = 6000;
    public double FissiMarketing { get; set; } = 4000;
    public double FissiAltri { get; set; } = 3000;
    public double CrescitaFissi { get; set; } = 0.05;
    /// <summary>Aumento annuo dei costi variabili (ricorrenti, una tantum, disattivazione), dall'anno 2.</summary>
    public double CrescitaCostiVariabili { get; set; } = 0.004;
    /// <summary>Aumento dei ricavi ricorrenti (canoni, spese di incasso, Gaming) ogni IntervalloRicavi anni.</summary>
    public double CrescitaRicavi { get; set; } = 0.02;
    public int IntervalloRicavi { get; set; } = 2;
    /// <summary>Mesi su cui si riscontano nel conto economico i costi una tantum di attivazione e commerciali (0 = tutti nel mese).</summary>
    public int MesiRisconto { get; set; } = 96;
    public double GamingPrezzo { get; set; } = 1.50;  // IVA inclusa
    public double GamingQuota { get; set; } = 0.08;
    public double GamingModem { get; set; } = 70;

    public List<ServizioBp> Servizi { get; set; } = [];
    public List<TecnologiaBp> Tecnologie { get; set; } = [];

    public double FissiMese => FissiPersonale + FissiIT + FissiMarketing + FissiAltri;

    public static VariabiliBp Esempio() => new()
    {
        Servizi =
        [
            new() { Nome = "Base", CanonePromo = 13.90, MesiPromo = 6, RegimeStandard = 21.90, RegimeAreaBianca = 20.90, AttivazioneStandard = 29.90, AttivazioneAreaBianca = 9.90, Deposito = 0,
                Contenuto = "1 Giga simmetrico, senza modem e senza voce, assistenza 4 ore, app Smart",
                Assistenza = 1.20, App = 0.10, Mbps = 3, AltriVariabili = 0.30,
                Nuovi = [60, 80, 100, 110, 120, 120, 120, 120, 120, 120], Mix = [0.35, 0.20, 0.05, 0.20, 0.20, 0] },
            new() { Nome = "Full", CanonePromo = 15.90, MesiPromo = 6, RegimeStandard = 23.90, RegimeAreaBianca = 22.90, AttivazioneStandard = 29.90, AttivazioneAreaBianca = 9.90, Deposito = 20,
                Contenuto = "1 Giga simmetrico, FRITZ!Box 4630, chiamate illimitate, assistenza 4 ore, app Smart",
                ModemIncluso = true, CanoneModem = 1.40, SpedizioneModem = 12, Voce = 1, Assistenza = 1.20, App = 0.10, Mbps = 3, AltriVariabili = 0.30,
                Nuovi = [150, 200, 240, 260, 280, 280, 280, 280, 280, 280], Mix = [0.30, 0.25, 0.05, 0.20, 0.20, 0] },
            new() { Nome = "IperFiber", CanonePromo = 17.90, MesiPromo = 6, RegimeStandard = 25.90, RegimeAreaBianca = 24.90, AttivazioneStandard = 29.90, AttivazioneAreaBianca = 29.90, Deposito = 20,
                Contenuto = "2,5 Giga/1 Giga con QoS, FRITZ!Box 4630, voce, assistenza 1 ora, Flexy, app Evoluta",
                ModemIncluso = true, CanoneModem = 1.40, SpedizioneModem = 12, Voce = 1, Assistenza = 2.50, App = 0.40, Mbps = 5, QoS = true, GiorniFlexy = 10, AltriVariabili = 0.30,
                Nuovi = [40, 70, 100, 120, 140, 140, 140, 140, 140, 140], Mix = [0, 0.20, 0.35, 0.30, 0.15, 0] },
            new() { Nome = "IperFiber Mobile", CanonePromo = 19.90, MesiPromo = 6, RegimeStandard = 29.90, RegimeAreaBianca = 28.90, AttivazioneStandard = 29.90, AttivazioneAreaBianca = 29.90, Deposito = 20,
                Contenuto = "IperFiber + SIM/eSIM 200 Giga, minuti illimitati, 100 SMS",
                ModemIncluso = true, CanoneModem = 1.40, SpedizioneModem = 12, Voce = 1, Sim = 4.50, AttivazioneSim = 5, Assistenza = 2.50, App = 0.40, Mbps = 5, QoS = true, GiorniFlexy = 10, AltriVariabili = 0.30,
                Nuovi = [20, 40, 60, 80, 100, 100, 100, 100, 100, 100], Mix = [0, 0.20, 0.35, 0.30, 0.15, 0] },
        ],
        Tecnologie =
        [
            new() { Codice = "T1", Nome = "FTTC – fibra misto rame", Fornitore = "FiberCop (TIM) – VULA", IperFiber = false, Accesso = 14, CostoMbps = 0.60, ContributoAttivazione = 50, Disattivazione = 30, Cessazioni = 0.018, Note = "Velocità dipende dalla linea: solo Base e Full" },
            new() { Codice = "T2", Nome = "FTTH 1 Giga (GPON)", Fornitore = "FiberCop", Accesso = 18, CostoMbps = 0.60, QoS = 1, ContributoAttivazione = 60, Intervento = 50, Disattivazione = 30, Cessazioni = 0.013, Note = "IperFiber fino a 1 Giga" },
            new() { Codice = "T3", Nome = "FTTH 2,5 Giga (XGS-PON)", Fornitore = "FiberCop", Accesso = 21, CostoMbps = 0.60, QoS = 1, ContributoAttivazione = 60, Intervento = 50, Disattivazione = 30, Cessazioni = 0.010, Note = "IperFiber a 2,5 Giga" },
            new() { Codice = "T4", Nome = "FTTH aree nere/grigie", Fornitore = "Open Fiber", Accesso = 19, CostoMbps = 0.55, QoS = 1, ContributoAttivazione = 50, Intervento = 40, Disattivazione = 25, Cessazioni = 0.013 },
            new() { Codice = "T5", Nome = "FTTH CD aree bianche", Fornitore = "Open Fiber (rete Infratel)", AreaBianca = true, Accesso = 17, CostoMbps = 0.55, QoS = 1, ContributoAttivazione = 50, Intervento = 40, Disattivazione = 25, Cessazioni = 0.008, Note = "Prezzi di listino da area bianca" },
            new() { Codice = "T6", Nome = "Altra tecnologia (es. FWA)", Fornitore = "Da definire", IperFiber = false, Cessazioni = 0.010, Note = "Riga libera: mix 0% finché non serve" },
        ],
    };

    /// <summary>Completa liste e vettori mancanti (dati salvati con una versione precedente o importati).</summary>
    public VariabiliBp Normalizza()
    {
        var es = Esempio();
        while (Servizi.Count < 4) Servizi.Add(es.Servizi[Servizi.Count]);
        while (Tecnologie.Count < 6) Tecnologie.Add(es.Tecnologie[Tecnologie.Count]);
        if (Servizi.Count > 4) Servizi = Servizi.Take(4).ToList();
        if (Tecnologie.Count > 6) Tecnologie = Tecnologie.Take(6).ToList();
        foreach (var s in Servizi)
        {
            s.Nuovi = Allunga(s.Nuovi, Anni);
            s.Mix = Allunga(s.Mix, 6, 0);
        }
        return this;
    }

    static double[] Allunga(double[]? v, int n, double? riempi = null)
    {
        v ??= [];
        var r = new double[n];
        for (var i = 0; i < n; i++) r[i] = i < v.Length ? v[i] : riempi ?? (v.Length > 0 ? v[^1] : 0);
        return r;
    }

    public List<string> Avvisi()
    {
        var a = new List<string>();
        foreach (var s in Servizi)
        {
            var tot = s.Mix.Sum();
            if (Math.Abs(tot - 1) > 0.0001) a.Add($"{s.Nome}: il mix di tecnologie fa {tot:P1}, deve fare 100%.");
            if (s.Nome.StartsWith("IperFiber", StringComparison.OrdinalIgnoreCase))
                for (var t = 0; t < Tecnologie.Count; t++)
                    if (!Tecnologie[t].IperFiber && s.Mix[t] > 0) a.Add($"{s.Nome}: {s.Mix[t]:P0} su {Tecnologie[t].Codice} {Tecnologie[t].Nome}, rete non abilitata a IperFiber.");
        }
        if (GamingQuota > 1) a.Add($"La quota di clienti con l'opzione Gaming è {GamingQuota:P0}: più del 100%.");
        return a;
    }
}

public sealed class ServizioBp
{
    public string Nome { get; set; } = "";
    public string Contenuto { get; set; } = "";
    // listino (IVA inclusa)
    public double CanonePromo { get; set; }
    public int MesiPromo { get; set; } = 6;
    public double RegimeStandard { get; set; }
    public double RegimeAreaBianca { get; set; }
    public double AttivazioneStandard { get; set; }
    public double AttivazioneAreaBianca { get; set; }
    public double Deposito { get; set; }
    // componenti (IVA esclusa)
    public bool ModemIncluso { get; set; }
    public double CanoneModem { get; set; }      // €/mese per MesiModem mesi
    public double SpedizioneModem { get; set; }
    public double Voce { get; set; }
    public double Sim { get; set; }
    public double AttivazioneSim { get; set; }
    public double Assistenza { get; set; }
    public double App { get; set; }
    public double Mbps { get; set; }
    public bool QoS { get; set; }
    public double GiorniFlexy { get; set; }
    public double AltriVariabili { get; set; }
    // vendite
    public double[] Nuovi { get; set; } = new double[VariabiliBp.Anni];   // nuovi clienti al mese, per anno
    public double[] Mix { get; set; } = new double[6];                     // quota per tecnologia T1..T6
}

public sealed class TecnologiaBp
{
    public string Codice { get; set; } = "";
    public string Nome { get; set; } = "";
    public string Fornitore { get; set; } = "";
    public bool AreaBianca { get; set; }
    public bool IperFiber { get; set; } = true;
    public double Accesso { get; set; }
    public double CostoMbps { get; set; }
    public double QoS { get; set; }
    public double ContributoAttivazione { get; set; }
    public double Intervento { get; set; }
    public double Disattivazione { get; set; }
    public double Cessazioni { get; set; }   // % mensile dei clienti attivi su questa rete
    public string Note { get; set; } = "";
}

/// <summary>Margine unitario di una combinazione servizio × tecnologia (foglio Margini).</summary>
public sealed record MargineBp(int S, int T, double Mix, bool AreaBianca,
    double CanonePromoNetto, double CanoneRegimeNetto, double Gaming, double ScontoFlexy, double RicavoPromo, double RicavoRegime,
    double Accesso, double Banda, double QoS, double Servizi, double Commissioni, double CostoRegime, double MargineRegime, double MarginePerc,
    double MarginePromo, double Attivazione, double CostiUnaTantum, double MargineUnaTantum, double MargineN, double? Payback, double Disattivazione,
    string Avviso);

/// <summary>Medie ponderate sul mix di tecnologie di un servizio (Margini, righe 31-34).</summary>
public sealed record MediaBp(double Mix, double RicavoPromo, double RicavoRegime, double CostoPromo, double CostoRegime,
    double Attivazione, double UnaTantum, double Disattivazione, double MargineRegime, double MargineN, int MesiPromo);

public sealed class MeseBp
{
    public int Mese, Anno;
    public DateOnly Data;
    public double[] Nuovi = new double[4], Cessati = new double[4], Attivi = new double[4], InPromo = new double[4];
    public double AttiviTotali, RicaviCanoni, RicaviAttivazioni, RicaviCessazioni, Ricavi, CostiRicorrenti, CostiUnaTantum, CostiUnaTantumCompetenza, Risconti, CostiDisattivazione,
        MargineLordo, CostiFissi, Ebitda, EbitdaCumulato, CanoneModem, CostiRicorrentiCassa, UnaTantumCassa, DepositoIncassato, DepositoRestituito,
        FlussoCassa, FlussoCumulato, DepositoInGaranzia, FattoreRicavi = 1, FattoreCosti = 1;
    public double MargineLordoPerc => Ricavi == 0 ? 0 : MargineLordo / Ricavi;
}

public sealed class AnnoBp
{
    public int Anno;
    public double[] AttiviFine = new double[4];
    public double AttiviTotali, Nuovi, RicaviCanoni, RicaviAttivazioni, RicaviCessazioni, Ricavi, CostiRicorrenti, CostiUnaTantum, CostiUnaTantumCompetenza, Risconti, CostiDisattivazione,
        MargineLordo, CostiFissi, Ebitda, EbitdaCumulato, Arpu, CostiRicorrentiCassa, UnaTantumCassa, DepositoIncassato, DepositoRestituito,
        FlussoCassa, FlussoCumulato, DepositoInGaranzia, FattoreRicavi = 1, FattoreCosti = 1;
    public double MargineLordoPerc => Ricavi == 0 ? 0 : MargineLordo / Ricavi;
}

public sealed record RisultatoBp(VariabiliBp V, List<MargineBp> Margini, List<MediaBp> Medie, List<MeseBp> Piano, List<AnnoBp> Anni)
{
    public MargineBp Margine(int s, int t) => Margini[s * 6 + t];
}

/// <summary>Calcolo del business plan: stesse formule del file Excel (fogli Margini, Coorti, Piano, Riepilogo).</summary>
public static class CalcoloBp
{
    public static RisultatoBp Calcola(VariabiliBp v)
    {
        v.Normalizza();
        var iva = 1 + v.Iva;
        var margini = new List<MargineBp>();
        for (var s = 0; s < 4; s++)
        {
            var sv = v.Servizi[s];
            for (var t = 0; t < 6; t++)
            {
                var tc = v.Tecnologie[t];
                var ab = tc.AreaBianca;
                var f = sv.CanonePromo / iva;
                var g = (ab ? sv.RegimeAreaBianca : sv.RegimeStandard) / iva;
                var h = v.GamingPrezzo / iva * v.GamingQuota;
                var i = g * sv.GiorniFlexy / 365;
                var spese = v.SpeseIncasso / iva;
                var j = f * (1 - sv.GiorniFlexy / 365) + h + spese;
                var k = g - i + h + spese;
                var l = tc.Accesso;
                var m = sv.Mbps * tc.CostoMbps;
                var n = (sv.QoS ? 1 : 0) * tc.QoS;
                var modem = sv.ModemIncluso ? sv.CanoneModem : 0;
                var o = sv.Voce + sv.Sim + sv.Assistenza + sv.App + sv.AltriVariabili + modem;
                var p = k * v.CommIncasso;
                var q = l + m + n + o + p;
                var r = k - q;
                var tt = j - (q - p) - j * v.CommIncasso;
                var u = (ab ? sv.AttivazioneAreaBianca : sv.AttivazioneStandard) / iva;
                var vv = tc.ContributoAttivazione + tc.Intervento + (sv.ModemIncluso ? sv.SpedizioneModem : 0) + sv.AttivazioneSim + v.Cac + v.CommRiv + v.GamingModem * v.GamingQuota;
                var w = u - vv;
                var pm = sv.MesiPromo;
                var x = w + tt * Math.Min(pm, v.MesiAnalisi) + r * Math.Max(v.MesiAnalisi - pm, 0) - modem * Math.Max(v.MesiAnalisi - v.MesiModem, 0);
                double? y = w >= 0 ? 0 : tt > 0 && tt * pm >= -w ? -w / tt : r <= 0 ? null : pm + (-w - tt * pm) / r;
                var mix = sv.Mix[t];
                var avviso = sv.Nome.StartsWith("IperFiber", StringComparison.OrdinalIgnoreCase) && mix > 0 && !tc.IperFiber ? "Rete non abilitata a IperFiber" : "";
                margini.Add(new MargineBp(s, t, mix, ab, f, g, h, i, j, k, l, m, n, o, p, q, r, k == 0 ? 0 : r / k, tt, u, vv, w, x, y, tc.Disattivazione, avviso));
            }
        }

        var medie = new List<MediaBp>();
        for (var s = 0; s < 4; s++)
        {
            var righe = margini.Where(x => x.S == s).ToList();
            var tot = righe.Sum(x => x.Mix);
            double Media(Func<MargineBp, double> c) => tot == 0 ? 0 : righe.Sum(x => x.Mix * c(x)) / tot;
            var ricPromo = Media(x => x.RicavoPromo);
            var ricRegime = Media(x => x.RicavoRegime);
            var costoRegime = Media(x => x.CostoRegime);
            medie.Add(new MediaBp(tot, ricPromo, ricRegime, ricPromo - Media(x => x.MarginePromo), costoRegime,
                Media(x => x.Attivazione), Media(x => x.CostiUnaTantum), Media(x => x.Disattivazione), ricRegime - costoRegime,
                Media(x => x.MargineN), v.Servizi[s].MesiPromo));
        }

        // Coorti: clienti attivi per servizio × tecnologia a fine mese
        var N = VariabiliBp.Mesi;
        var coorti = new double[N + 1, 4, 6];
        var nuovi = new double[N + 1, 4];
        for (var mese = 1; mese <= N; mese++)
            for (var s = 0; s < 4; s++)
            {
                nuovi[mese, s] = v.Servizi[s].Nuovi[(mese - 1) / 12];
                for (var t = 0; t < 6; t++)
                    coorti[mese, s, t] = (mese == 1 ? 0 : coorti[mese - 1, s, t] * (1 - v.Tecnologie[t].Cessazioni)) + nuovi[mese, s] * v.Servizi[s].Mix[t];
            }

        // Clienti con più di MesiModem mesi di anzianità (non generano più il canone modem)
        double Anziani(int mese, int s)
        {
            if (mese <= v.MesiModem || v.MesiModem < 0) return 0;
            var tot = 0.0;
            for (var t = 0; t < 6; t++) tot += coorti[mese - v.MesiModem, s, t] * Math.Pow(1 - v.Tecnologie[t].Cessazioni, v.MesiModem);
            return tot;
        }

        var piano = new List<MeseBp>();
        var iv = 1 + v.Iva;
        for (var mese = 1; mese <= N; mese++)
        {
            var r = new MeseBp { Mese = mese, Anno = (mese - 1) / 12 + 1, Data = v.DataInizio.AddMonths(mese - 1) };
            for (var s = 0; s < 4; s++)
            {
                r.Nuovi[s] = nuovi[mese, s];
                if (mese > 1) for (var t = 0; t < 6; t++) r.Cessati[s] += coorti[mese - 1, s, t] * v.Tecnologie[t].Cessazioni;
                for (var t = 0; t < 6; t++) r.Attivi[s] += coorti[mese, s, t];
                var pm = medie[s].MesiPromo;
                if (pm > 0)
                {
                    var k = Math.Min(pm, mese);
                    var somma = 0.0;
                    for (var x = mese - k + 1; x <= mese; x++) somma += nuovi[x, s];
                    r.InPromo[s] = Math.Min(r.Attivi[s], somma);
                }
            }
            double canoneModem = 0, modemAnziani = 0;
            for (var s = 0; s < 4; s++)
            {
                var md = medie[s];
                var sv = v.Servizi[s];
                r.AttiviTotali += r.Attivi[s];
                r.RicaviCanoni += r.InPromo[s] * md.RicavoPromo + (r.Attivi[s] - r.InPromo[s]) * md.RicavoRegime;
                r.RicaviAttivazioni += r.Nuovi[s] * md.Attivazione;
                r.CostiRicorrenti += r.InPromo[s] * md.CostoPromo + (r.Attivi[s] - r.InPromo[s]) * md.CostoRegime;
                r.CostiUnaTantum += r.Nuovi[s] * md.UnaTantum;
                r.CostiDisattivazione += r.Cessati[s] * md.Disattivazione;
                r.DepositoIncassato += r.Nuovi[s] * sv.Deposito;
                r.DepositoRestituito += r.Cessati[s] * sv.Deposito;
                var modem = sv.ModemIncluso ? sv.CanoneModem : 0;
                var anziani = Anziani(mese, s);
                modemAnziani += modem * anziani;
                canoneModem += modem * (r.Attivi[s] - anziani);
            }
            // Aumenti nel tempo: ricavi ricorrenti a gradini ogni IntervalloRicavi anni, costi variabili ogni anno (dall'anno 2)
            r.FattoreRicavi = FattoreRicavi(v, r.Anno);
            r.FattoreCosti = Math.Pow(1 + v.CrescitaCostiVariabili, r.Anno - 1);
            r.RicaviCanoni *= r.FattoreRicavi;
            r.RicaviCessazioni = r.Cessati.Sum() * v.RicavoCessazione / iv;
            r.Ricavi = r.RicaviCanoni + r.RicaviAttivazioni + r.RicaviCessazioni;
            r.CostiRicorrenti = (r.CostiRicorrenti - modemAnziani) * r.FattoreCosti;
            r.CostiUnaTantum *= r.FattoreCosti;
            r.CostiDisattivazione *= r.FattoreCosti;
            r.CanoneModem = canoneModem * r.FattoreCosti;
            // Costi una tantum (attivazione e commerciali): sostenuti nel mese, nel conto economico ripartiti in quote uguali su MesiRisconto mesi
            if (v.MesiRisconto > 1)
            {
                var quota = r.CostiUnaTantum / v.MesiRisconto;
                for (var k = Math.Max(1, mese - v.MesiRisconto + 1); k < mese; k++) quota += piano[k - 1].CostiUnaTantum / v.MesiRisconto;
                r.CostiUnaTantumCompetenza = quota;
            }
            else r.CostiUnaTantumCompetenza = r.CostiUnaTantum;
            r.Risconti = (piano.Count > 0 ? piano[^1].Risconti : 0) + r.CostiUnaTantum - r.CostiUnaTantumCompetenza;
            r.MargineLordo = r.Ricavi - r.CostiRicorrenti - r.CostiUnaTantumCompetenza - r.CostiDisattivazione;
            r.CostiFissi = v.FissiMese * Math.Pow(1 + v.CrescitaFissi, r.Anno - 1);
            r.Ebitda = r.MargineLordo - r.CostiFissi;
            r.EbitdaCumulato = (piano.Count > 0 ? piano[^1].EbitdaCumulato : 0) + r.Ebitda;
            var rit = Math.Max(0, v.RitardoCosti);
            MeseBp? prima = mese > rit ? (rit == 0 ? r : piano[mese - rit - 1]) : null;
            r.CostiRicorrentiCassa = (prima is null ? 0 : prima.CostiRicorrenti - prima.CanoneModem) + r.CanoneModem;
            r.UnaTantumCassa = prima?.CostiUnaTantum ?? 0;
            r.FlussoCassa = r.Ricavi - r.CostiRicorrentiCassa - r.UnaTantumCassa - r.CostiDisattivazione - r.CostiFissi + r.DepositoIncassato - r.DepositoRestituito;
            r.FlussoCumulato = (piano.Count > 0 ? piano[^1].FlussoCumulato : 0) + r.FlussoCassa;
            r.DepositoInGaranzia = (piano.Count > 0 ? piano[^1].DepositoInGaranzia : 0) + r.DepositoIncassato - r.DepositoRestituito;
            piano.Add(r);
        }

        var anni = new List<AnnoBp>();
        for (var a = 1; a <= VariabiliBp.Anni; a++)
        {
            var m = piano.Where(x => x.Anno == a).ToList();
            var fine = m[^1];
            var y = new AnnoBp
            {
                Anno = a,
                AttiviTotali = fine.AttiviTotali,
                Nuovi = m.Sum(x => x.Nuovi.Sum()),
                RicaviCanoni = m.Sum(x => x.RicaviCanoni),
                RicaviAttivazioni = m.Sum(x => x.RicaviAttivazioni),
                RicaviCessazioni = m.Sum(x => x.RicaviCessazioni),
                Ricavi = m.Sum(x => x.Ricavi),
                CostiRicorrenti = m.Sum(x => x.CostiRicorrenti),
                CostiUnaTantum = m.Sum(x => x.CostiUnaTantum),
                CostiUnaTantumCompetenza = m.Sum(x => x.CostiUnaTantumCompetenza),
                Risconti = fine.Risconti,
                CostiDisattivazione = m.Sum(x => x.CostiDisattivazione),
                MargineLordo = m.Sum(x => x.MargineLordo),
                CostiFissi = m.Sum(x => x.CostiFissi),
                Ebitda = m.Sum(x => x.Ebitda),
                EbitdaCumulato = fine.EbitdaCumulato,
                CostiRicorrentiCassa = m.Sum(x => x.CostiRicorrentiCassa),
                UnaTantumCassa = m.Sum(x => x.UnaTantumCassa),
                DepositoIncassato = m.Sum(x => x.DepositoIncassato),
                DepositoRestituito = m.Sum(x => x.DepositoRestituito),
                FlussoCassa = m.Sum(x => x.FlussoCassa),
                FlussoCumulato = fine.FlussoCumulato,
                DepositoInGaranzia = fine.DepositoInGaranzia,
                FattoreRicavi = fine.FattoreRicavi,
                FattoreCosti = fine.FattoreCosti,
            };
            for (var s = 0; s < 4; s++) y.AttiviFine[s] = fine.Attivi[s];
            var medi = m.Average(x => x.AttiviTotali);
            y.Arpu = medi == 0 ? 0 : y.RicaviCanoni / (medi * 12);
            anni.Add(y);
        }
        return new RisultatoBp(v, margini, medie, piano, anni);
    }

    /// <summary>Moltiplicatore dei ricavi ricorrenti nell'anno: (1 + crescita) elevato al numero di aumenti già scattati.</summary>
    public static double FattoreRicavi(VariabiliBp v, int anno) =>
        v.IntervalloRicavi > 0 ? Math.Pow(1 + v.CrescitaRicavi, (anno - 1) / v.IntervalloRicavi) : 1;
}

/// <summary>Variabili del business plan nel database BeactiveVIP (dbo.BusinessPlan e dbo.BusinessPlanVersioni).</summary>
public sealed class ArchivioBusinessPlan(Database database, ILogger<ArchivioBusinessPlan> log)
{
    public const string Principale = "principale";
    public static readonly JsonSerializerOptions Json = new() { WriteIndented = false };
    bool? _ok;
    DateTime _controllo;

    public sealed record Versione(int Id, DateTime Quando, string? Autore, string? Nota);
    public sealed record Stato(VariabiliBp Variabili, DateTime? Modificata, string? ModificataDa, bool Esempio);

    public bool Disponibile
    {
        get
        {
            if (_ok == true) return true;
            if (_ok == false && DateTime.UtcNow < _controllo) return false;
            _controllo = DateTime.UtcNow.AddMinutes(1);
            if (!database.Configurato) return (_ok = false).Value;
            try
            {
                using var cn = new SqlConnection(database.Stringa);
                cn.Open();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = "SELECT CASE WHEN OBJECT_ID(N'dbo.BusinessPlan', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.BusinessPlanVersioni', N'U') IS NOT NULL THEN 1 ELSE 0 END";
                _ok = (int)cmd.ExecuteScalar()! == 1;
                if (_ok == false) log.LogWarning("Tabelle del business plan assenti: lanciare database/beactive-vip.sql");
            }
            catch (SqlException e) { log.LogWarning(e, "Database non raggiungibile per il business plan"); _ok = false; }
            return _ok.Value;
        }
    }

    public async Task<Stato> Leggi(CancellationToken ct = default)
    {
        await using var cn = await database.Apri(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT Dati, Modificata, ModificataDa FROM dbo.BusinessPlan WHERE Nome = @n";
        cmd.Parameters.AddWithValue("@n", Principale);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return new Stato(VariabiliBp.Esempio(), null, null, true);
        var v = JsonSerializer.Deserialize<VariabiliBp>(r.GetString(0), Json) ?? VariabiliBp.Esempio();
        return new Stato(v.Normalizza(), DateTime.SpecifyKind(r.GetDateTime(1), DateTimeKind.Utc), r.IsDBNull(2) ? null : r.GetString(2), false);
    }

    /// <summary>Salva le variabili e ne tiene una copia nelle versioni (le ultime 50).</summary>
    public async Task Salva(VariabiliBp v, string autore, string nota, CancellationToken ct = default)
    {
        var dati = JsonSerializer.Serialize(v.Normalizza(), Json);
        await using var cn = await database.Apri(ct);
        await using var tr = (SqlTransaction)await cn.BeginTransactionAsync(ct);
        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tr;
            cmd.CommandText = """
                MERGE dbo.BusinessPlan WITH (HOLDLOCK) AS d
                USING (SELECT @n AS Nome) AS s ON d.Nome = s.Nome
                WHEN MATCHED THEN UPDATE SET Dati = @d, Modificata = SYSUTCDATETIME(), ModificataDa = @a
                WHEN NOT MATCHED THEN INSERT (Nome, Dati, ModificataDa) VALUES (@n, @d, @a);
                INSERT dbo.BusinessPlanVersioni (Nome, Autore, Nota, Dati) VALUES (@n, @a, @nota, @d);
                DELETE FROM dbo.BusinessPlanVersioni WHERE Nome = @n AND Id NOT IN (SELECT TOP (50) Id FROM dbo.BusinessPlanVersioni WHERE Nome = @n ORDER BY Id DESC);
                """;
            cmd.Parameters.AddWithValue("@n", Principale);
            cmd.Parameters.AddWithValue("@d", dati);
            cmd.Parameters.AddWithValue("@a", autore);
            cmd.Parameters.AddWithValue("@nota", nota.Length > 200 ? nota[..200] : nota);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tr.CommitAsync(ct);
    }

    public async Task<List<Versione>> Versioni(CancellationToken ct = default)
    {
        var l = new List<Versione>();
        await using var cn = await database.Apri(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT TOP (50) Id, Quando, Autore, Nota FROM dbo.BusinessPlanVersioni WHERE Nome = @n ORDER BY Id DESC";
        cmd.Parameters.AddWithValue("@n", Principale);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            l.Add(new Versione(r.GetInt32(0), DateTime.SpecifyKind(r.GetDateTime(1), DateTimeKind.Utc), r.IsDBNull(2) ? null : r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3)));
        return l;
    }

    public async Task<VariabiliBp?> LeggiVersione(int id, CancellationToken ct = default)
    {
        await using var cn = await database.Apri(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT Dati FROM dbo.BusinessPlanVersioni WHERE Id = @id AND Nome = @n";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@n", Principale);
        var dati = await cmd.ExecuteScalarAsync(ct) as string;
        return dati is null ? null : JsonSerializer.Deserialize<VariabiliBp>(dati, Json)?.Normalizza();
    }
}

/// <summary>Legge le variabili dal file Excel del business plan (fogli Ipotesi, Listino, Tecnologie, Componenti, Vendite),
/// riconoscendo le righe dall'etichetta in colonna A. Legge solo i valori, senza librerie esterne.</summary>
public static class ImportaExcelBp
{
    public sealed class Errore(string m) : Exception(m);

    public static VariabiliBp Leggi(Stream file, out List<string> note)
    {
        note = [];
        Dictionary<string, Dictionary<string, string>> fogli;
        try { fogli = LeggiFogli(file); }
        catch (InvalidDataException) { throw new Errore("Il file non è un Excel .xlsx valido."); }
        Dictionary<string, string> F(string n) => fogli.TryGetValue(n, out var f) ? f : throw new Errore($"Nel file manca il foglio «{n}».");

        var v = VariabiliBp.Esempio();
        var lette = 0;
        var mancanti = new List<string>();

        // --- Ipotesi: etichetta in A, valore in B
        var ip = F("Ipotesi");
        double? Ip(string etichetta)
        {
            var riga = TrovaRiga(ip, etichetta);
            if (riga is null) { mancanti.Add($"Ipotesi: {etichetta}"); return null; }
            lette++;
            return Num(ip, "B" + riga);
        }
        if (Ip("Data di inizio") is { } d) v.DataInizio = DateOnly.FromDateTime(DateTime.FromOADate(d));
        if (Ip("Aliquota IVA") is { } x1) v.Iva = x1;
        if (Ip("Mesi su cui calcolare il margine") is { } x2) v.MesiAnalisi = (int)Math.Round(x2);
        if (Ip("Commissioni di incasso") is { } x3) v.CommIncasso = x3;
        if (TrovaRiga(ip, "Spese di incasso") is not null) v.SpeseIncasso = Ip("Spese di incasso") ?? 0; else v.SpeseIncasso = 0;
        if (TrovaRiga(ip, "alla cessazione") is not null) v.RicavoCessazione = Ip("alla cessazione") ?? 0; else v.RicavoCessazione = 0;
        if (TrovaRiga(ip, "Durata del canone modem") is not null) v.MesiModem = (int)Math.Round(Ip("Durata del canone modem") ?? 60);
        if (TrovaRiga(ip, "Ritardo di pagamento") is not null) v.RitardoCosti = (int)Math.Round(Ip("Ritardo di pagamento") ?? 0); else v.RitardoCosti = 0;
        if (Ip("Costo marketing per nuovo cliente") is { } x4) v.Cac = x4;
        if (Ip("Commissione rivenditore") is { } x5) v.CommRiv = x5;
        if (Ip("personale") is { } x6) v.FissiPersonale = x6;
        if (Ip("sede, IT") is { } x7) v.FissiIT = x7;
        if (Ip("marketing di marca") is { } x8) v.FissiMarketing = x8;
        if (Ip("altri costi generali") is { } x9) v.FissiAltri = x9;
        if (Ip("Crescita annua dei costi fissi") is { } x10) v.CrescitaFissi = x10;
        // facoltative: se il file non le ha restano i valori predefiniti
        if (TrovaRiga(ip, "Crescita annua dei costi variabili") is not null || TrovaRiga(ip, "Crescita dei ricavi ricorrenti") is not null) note.Add("Crescite lette dal file.");
        if (TrovaRiga(ip, "Crescita annua dei costi variabili") is not null) v.CrescitaCostiVariabili = Ip("Crescita annua dei costi variabili") ?? v.CrescitaCostiVariabili;
        if (TrovaRiga(ip, "Crescita dei ricavi ricorrenti") is not null) v.CrescitaRicavi = Ip("Crescita dei ricavi ricorrenti") ?? v.CrescitaRicavi;
        if (TrovaRiga(ip, "Mesi di risconto") is not null) v.MesiRisconto = (int)Math.Round(Ip("Mesi di risconto") ?? v.MesiRisconto);
        if (TrovaRiga(ip, "Intervallo degli aumenti dei ricavi") is not null) v.IntervalloRicavi = (int)Math.Round(Ip("Intervallo degli aumenti dei ricavi") ?? v.IntervalloRicavi);

        // --- Listino: una riga per servizio (righe 4-7)
        var li = F("Listino");
        for (var s = 0; s < 4; s++)
        {
            var r = 4 + s;
            var sv = v.Servizi[s];
            sv.Nome = Testo(li, "A" + r) is { Length: > 0 } nome ? nome : sv.Nome;
            sv.CanonePromo = Num(li, "B" + r);
            sv.MesiPromo = (int)Math.Round(Num(li, "C" + r));
            sv.RegimeStandard = Num(li, "D" + r);
            sv.RegimeAreaBianca = Num(li, "E" + r);
            sv.AttivazioneStandard = Num(li, "F" + r);
            sv.AttivazioneAreaBianca = Num(li, "G" + r);
            sv.Deposito = Num(li, "H" + r);
            sv.Contenuto = Testo(li, "I" + r);
            lette += 7;
        }

        // --- Tecnologie: righe 4-9
        var te = F("Tecnologie");
        for (var t = 0; t < 6; t++)
        {
            var r = 4 + t;
            var tc = v.Tecnologie[t];
            tc.Codice = Testo(te, "A" + r) is { Length: > 0 } c ? c : tc.Codice;
            tc.Nome = Testo(te, "B" + r);
            tc.Fornitore = Testo(te, "C" + r);
            tc.AreaBianca = Testo(te, "D" + r).Equals("Area bianca", StringComparison.OrdinalIgnoreCase);
            tc.IperFiber = !Testo(te, "E" + r).Equals("No", StringComparison.OrdinalIgnoreCase);
            tc.Accesso = Num(te, "F" + r);
            tc.CostoMbps = Num(te, "G" + r);
            tc.QoS = Num(te, "H" + r);
            tc.ContributoAttivazione = Num(te, "I" + r);
            tc.Intervento = Num(te, "J" + r);
            tc.Disattivazione = Num(te, "K" + r);
            tc.Note = Testo(te, "L" + r);
            lette += 8;
        }

        // --- Componenti: etichetta in A, servizi in B..E
        var co = F("Componenti");
        void Comp(string etichetta, Action<ServizioBp, double> metti)
        {
            var riga = TrovaRiga(co, etichetta);
            if (riga is null) { mancanti.Add($"Componenti: {etichetta}"); return; }
            for (var s = 0; s < 4; s++) metti(v.Servizi[s], Num(co, $"{(char)('B' + s)}{riga}"));
            lette += 4;
        }
        Comp("Modem incluso", (s, x) => s.ModemIncluso = x >= 0.5);
        if (TrovaRiga(co, "Canone modem") is not null) Comp("Canone modem", (s, x) => s.CanoneModem = x);
        else
        {
            // versione con il modem acquistato: costo d'acquisto ripartito sui mesi del canone modem
            Comp("Costo d'acquisto modem", (s, x) => s.CanoneModem = v.MesiModem > 0 ? x / v.MesiModem : 0);
            note.Add("Il file ha il costo d'acquisto del modem: è stato convertito in canone mensile sui mesi della durata del canone modem.");
        }
        Comp("Spedizione e preconfigurazione", (s, x) => s.SpedizioneModem = x);
        Comp("Linea voce", (s, x) => s.Voce = x);
        Comp("SIM / eSIM (€/mese)", (s, x) => s.Sim = x);
        Comp("Attivazione SIM", (s, x) => s.AttivazioneSim = x);
        Comp("Assistenza", (s, x) => s.Assistenza = x);
        Comp("App dedicata", (s, x) => s.App = x);
        Comp("Banda media", (s, x) => s.Mbps = x);
        Comp("Usa QoS", (s, x) => s.QoS = x >= 0.5);
        Comp("Giorni Flexy", (s, x) => s.GiorniFlexy = x);
        Comp("Altri costi variabili", (s, x) => s.AltriVariabili = x);
        double? Gam(string etichetta)
        {
            var riga = TrovaRiga(co, etichetta);
            if (riga is null) { mancanti.Add($"Componenti: {etichetta}"); return null; }
            lette++;
            return Num(co, "B" + riga);
        }
        if (Gam("Prezzo opzione Gaming") is { } g1) v.GamingPrezzo = g1;
        if (Gam("Quota di clienti") is { } g2) v.GamingQuota = g2;
        if (Gam("FRITZ!Box 4690") is { } g3) v.GamingModem = g3;

        // --- Vendite: nuovi/mese per anno (righe 4-7, colonne B..), mix (righe 12-15, B..G), cessazioni per tecnologia (riga "Cessazioni mensili")
        var ve = F("Vendite");
        var anniFile = 0;
        for (var a = 0; a < VariabiliBp.Anni; a++)
            if (Testo(ve, $"{(char)('B' + a)}3").StartsWith("Nuovi", StringComparison.OrdinalIgnoreCase)) anniFile = a + 1;
        if (anniFile == 0) throw new Errore("Nel foglio Vendite non trovo le colonne «Nuovi/mese anno …».");
        for (var s = 0; s < 4; s++)
        {
            var n = new double[VariabiliBp.Anni];
            for (var a = 0; a < VariabiliBp.Anni; a++) n[a] = a < anniFile ? Num(ve, $"{(char)('B' + a)}{4 + s}") : n[anniFile - 1];
            v.Servizi[s].Nuovi = n;
            for (var t = 0; t < 6; t++) v.Servizi[s].Mix[t] = Num(ve, $"{(char)('B' + t)}{12 + s}");
            lette += anniFile + 6;
        }
        if (anniFile < VariabiliBp.Anni) note.Add($"Il file ha {anniFile} anni di vendite: per gli anni successivi ho ripetuto i nuovi clienti dell'anno {anniFile}.");
        var rigaCess = TrovaRiga(ve, "Cessazioni mensili (% clienti)");
        if (rigaCess is not null)
        {
            for (var t = 0; t < 6; t++) v.Tecnologie[t].Cessazioni = Num(ve, $"{(char)('B' + t)}{rigaCess}");
            lette += 6;
        }
        else if (Testo(ve, "G3").StartsWith("Cessazioni", StringComparison.OrdinalIgnoreCase))
        {
            // versione con le cessazioni per servizio: media semplice dei 4 servizi, applicata a tutte le tecnologie
            var media = Enumerable.Range(0, 4).Average(s => Num(ve, "G" + (4 + s)));
            foreach (var tc in v.Tecnologie) tc.Cessazioni = media;
            note.Add("Il file ha le cessazioni per servizio: ho usato la media per tutte le tecnologie.");
        }
        else mancanti.Add("Vendite: cessazioni mensili");

        if (mancanti.Count > 0) note.Add("Non trovate nel file (lasciati i valori di esempio): " + string.Join("; ", mancanti) + ".");
        note.Insert(0, $"Lette {lette} variabili.");
        return v.Normalizza();
    }

    static int? TrovaRiga(Dictionary<string, string> f, string etichetta)
    {
        foreach (var (cella, valore) in f)
            if (cella.Length > 1 && cella[0] == 'A' && char.IsDigit(cella[1]) && valore.Contains(etichetta, StringComparison.OrdinalIgnoreCase))
                return int.Parse(cella[1..], CultureInfo.InvariantCulture);
        return null;
    }

    static string Testo(Dictionary<string, string> f, string cella) => f.TryGetValue(cella, out var s) ? s.Trim() : "";

    static double Num(Dictionary<string, string> f, string cella)
    {
        if (!f.TryGetValue(cella, out var s) || string.IsNullOrWhiteSpace(s)) return 0;
        if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var x)) return x;
        throw new Errore($"La cella {cella} contiene «{s}», non un numero.");
    }

    /// <summary>Valori (o risultati in cache delle formule) di ogni cella, foglio per foglio.</summary>
    static Dictionary<string, Dictionary<string, string>> LeggiFogli(Stream file)
    {
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        XNamespace pkg = "http://schemas.openxmlformats.org/package/2006/relationships";
        XDocument Carica(string nome)
        {
            var e = zip.GetEntry(nome) ?? throw new InvalidDataException(nome);
            if (e.Length > 50_000_000) throw new InvalidDataException(nome);
            using var s = e.Open();
            return XDocument.Load(s);
        }
        var condivise = new List<string>();
        if (zip.GetEntry("xl/sharedStrings.xml") is not null)
            foreach (var si in Carica("xl/sharedStrings.xml").Root!.Elements(ns + "si"))
                condivise.Add(string.Concat(si.Descendants(ns + "t").Select(t => t.Value)));
        var rels = Carica("xl/_rels/workbook.xml.rels").Root!.Elements(pkg + "Relationship")
            .ToDictionary(r => (string)r.Attribute("Id")!, r => (string)r.Attribute("Target")!);
        var risultato = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var sh in Carica("xl/workbook.xml").Root!.Element(ns + "sheets")!.Elements(ns + "sheet"))
        {
            var nome = (string)sh.Attribute("name")!;
            if (nome is not ("Ipotesi" or "Listino" or "Tecnologie" or "Componenti" or "Vendite")) continue;
            var target = rels[(string)sh.Attribute(rel + "id")!].TrimStart('/');
            if (!target.StartsWith("xl/", StringComparison.Ordinal)) target = "xl/" + target;
            var celle = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in Carica(target).Descendants(ns + "c"))
            {
                var rif = (string?)c.Attribute("r");
                if (rif is null) continue;
                var tipo = (string?)c.Attribute("t");
                string? val = tipo switch
                {
                    "s" => int.TryParse(c.Element(ns + "v")?.Value, out var i) && i < condivise.Count ? condivise[i] : null,
                    "inlineStr" => string.Concat(c.Descendants(ns + "t").Select(t => t.Value)),
                    _ => c.Element(ns + "v")?.Value,
                };
                if (val is not null) celle[rif] = val;
            }
            risultato[nome] = celle;
        }
        return risultato;
    }
}
