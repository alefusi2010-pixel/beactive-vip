using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using Microsoft.Data.SqlClient; // SHOP PROVA: comandi SQL via API (Compat/SqlClient.cs)
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Caching;

namespace ECommerce
{
    // =========================================================================================================
    // Dic 2026: indirizzi scritti male nello shop.
    // Quando api/Copertura non trova l'indirizzo (NumRisposte = 0), si cercano comune, via e civico simili con
    // gli stessi servizi dei suggerimenti (ApiCopertura.aspx: api/Comune, api/Indirizzo, api/Civico) e si decide:
    //   AUTOMATICA = una via più vicina di tutte le altre: lo shop rifà la verifica con quella, senza dire nulla al cliente
    //   PROPOSTA   = più vie possibili: il cliente vede "Forse intendevi..." (fino a 3 pulsanti)
    //   ESISTENTE  = l'indirizzo scritto esiste già così: non è un errore di scrittura, è proprio non coperto
    //   NESSUNA    = niente di simile
    // e poi, dal cliente: SCELTA = ha premuto un suggerimento, RIFIUTATA = "Non è il mio indirizzo".
    // Ogni prova va in tblShop_CorrezioniIndirizzo (originale -> corretto, esito) e da lì al back office
    // (InvioStatisticheVip.cs, scheda "Indirizzi corretti" di Percorso utenti).
    // Web.config, appSettings (facoltativo): CorrezioneIndirizzo_Attiva = false per spegnerla (default accesa).
    // =========================================================================================================
    public static class CorrezioneIndirizzo
    {
        private static readonly string Connessione = ConfigurationManager.ConnectionStrings["WooowConnectionString"].ConnectionString;

        /// <summary>Sopra questa somiglianza un comune scritto male si sostituisce da solo.</summary>
        public const int SogliaAutomatica = 85;
        /// <summary>Sotto questa somiglianza una via non si propone nemmeno.</summary>
        public const int SogliaProposta = 60;
        /// <summary>Distacco minimo dalla seconda via per dire che una è "più vicina di tutte".</summary>
        private const int Distacco = 5;
        private const int MaxProposte = 3;

        public static bool Attiva
        {
            get
            {
                string v = ConfigurationManager.AppSettings["CorrezioneIndirizzo_Attiva"];
                return string.IsNullOrWhiteSpace(v) || !v.Trim().Equals("false", StringComparison.OrdinalIgnoreCase);
            }
        }

        [Serializable]
        public class Indirizzo
        {
            public string Comune = "", Via = "", Civico = "";
            public string Testo { get { return (Via + " " + Civico).Trim() + ", " + Comune; } }
        }

        [Serializable]
        public class Risultato
        {
            public string Modo = "NESSUNA";
            public Indirizzo Originale = new Indirizzo();
            public Indirizzo Corretto;                       // AUTOMATICA
            public List<Indirizzo> Proposte = new List<Indirizzo>(); // PROPOSTA
            public int Punteggio;                            // somiglianza della via migliore (0-100)
            public int IdTraccia;                            // riga in tblShop_CorrezioniIndirizzo
        }

        // ------------------------------------------------------------------ ricerca

        public static Risultato Cerca(string comune, string via, string civico)
        {
            var ris = new Risultato();
            _scadenza = DateTime.UtcNow.AddSeconds(SecondiMassimi);
            ris.Originale = new Indirizzo { Comune = Pulito(comune), Via = Pulito(via), Civico = Pulito(civico) };
            try
            {
                // 1. comune
                string comuneOk = TrovaComune(ris.Originale.Comune);
                if (comuneOk == null) return ris; // comune non riconosciuto: niente da proporre

                // 2. via
                string nomeIn = SenzaDug(Normalizza(ris.Originale.Via));
                string dugIn = Dug(Normalizza(ris.Originale.Via));
                var vie = CercaVie(comuneOk, ris.Originale.Via);
                // tipo diverso (VIA scritta, PIAZZA trovata): 5 punti in meno
                var punteggi = vie
                    .Select(v => new { Via = v, DugOk = DugCompatibile(dugIn, Dug(Normalizza(v))), Nome = Punteggio(nomeIn, SenzaDug(Normalizza(v))) })
                    .Select(x => new { x.Via, x.DugOk, P = x.DugOk ? x.Nome : x.Nome - 5 })
                    .Where(x => x.P >= SogliaProposta)
                    .OrderByDescending(x => x.P)
                    .ToList();

                // la via scritta esiste già così (a meno di maiuscole e spazi)
                var uguale = vie.FirstOrDefault(v => Chiave(Normalizza(v)) == Chiave(Normalizza(ris.Originale.Via)));
                if (uguale != null)
                {
                    string civ = TrovaCivico(comuneOk, uguale, ris.Originale.Civico);
                    bool cambia = !Uguali(comuneOk, ris.Originale.Comune) || !Uguali(uguale, ris.Originale.Via) || !Uguali(civ, ris.Originale.Civico);
                    ris.Punteggio = 100;
                    if (cambia)
                    {
                        ris.Modo = "AUTOMATICA";
                        ris.Corretto = new Indirizzo { Comune = comuneOk, Via = uguale, Civico = civ };
                    }
                    else ris.Modo = "ESISTENTE";
                    return ris;
                }

                if (punteggi.Count == 0) return ris;
                ris.Punteggio = punteggi[0].P;

                bool unica = punteggi.Count == 1 || punteggi[0].P - punteggi[1].P >= Distacco;
                // silvia 13/12: si sostituisce se una via è più vicina di tutte le altre (e dello stesso tipo, VIA/PIAZZA...)
                if (punteggi[0].DugOk && unica)
                {
                    string viaOk = punteggi[0].Via;
                    ris.Modo = "AUTOMATICA";
                    ris.Corretto = new Indirizzo { Comune = comuneOk, Via = viaOk, Civico = TrovaCivico(comuneOk, viaOk, ris.Originale.Civico) };
                    return ris;
                }

                ris.Modo = "PROPOSTA";
                foreach (var p in punteggi.Take(MaxProposte))
                    ris.Proposte.Add(new Indirizzo { Comune = comuneOk, Via = p.Via, Civico = TrovaCivico(comuneOk, p.Via, ris.Originale.Civico) });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("CorrezioneIndirizzo: " + ex.Message);
                ris.Modo = "NESSUNA";
                ris.Corretto = null;
                ris.Proposte.Clear();
            }
            return ris;
        }

        /// <summary>Nome del comune come lo vuole il servizio; null se non c'è niente di abbastanza simile.</summary>
        private static string TrovaComune(string comune)
        {
            string k = Chiave(Normalizza(comune));
            if (k.Length < 2) return null;
            var lista = Servizio("C|" + comune, () => ApiCopertura.API_GetComune(comune));
            var esatto = lista.FirstOrDefault(c => Chiave(Normalizza(c)) == k);
            if (esatto != null) return esatto;

            // comune scritto male: si cerca con la parola più lunga e con le prime lettere, poi si prende il più simile
            string norm = Normalizza(comune);
            var ricerche = new List<string>();
            string lunga = norm.Split(' ').OrderByDescending(p => p.Length).First();
            if (lunga.Length >= 4 && lunga != norm) ricerche.Add(lunga);
            if (norm.Length >= 3) ricerche.Add(norm.Length > 3 ? norm.Substring(0, 3) : norm);
            foreach (var r in ricerche.Distinct())
            {
                string q = r;
                lista = lista.Union(Servizio("C|" + q, () => ApiCopertura.API_GetComune(q))).ToList();
            }

            var migliori = lista.Select(c => new { C = c, P = Somiglianza(k, Chiave(Normalizza(c))) })
                                .OrderByDescending(x => x.P).ToList();
            if (migliori.Count == 0 || migliori[0].P < SogliaAutomatica) return null;
            if (migliori.Count > 1 && migliori[0].P - migliori[1].P < Distacco) return null;
            return migliori[0].C;
        }

        /// <summary>Vie del comune che possono corrispondere a quella scritta (al massimo 5 chiamate, in cache).</summary>
        private static List<string> CercaVie(string comune, string via)
        {
            var ricerche = new List<string>();
            string norm = Normalizza(via);
            string nome = SenzaDug(norm);
            // come i suggerimenti dello shop: il testo scritto, senza VIA, PIAZZA...
            var scritto = Pulito(via).Split(' ').ToList();
            if (scritto.Count > 1 && Dugs.Contains(Normalizza(scritto[0]))) scritto.RemoveAt(0);
            string nomeScritto = string.Join(" ", scritto).Replace("’", "'");
            if (nomeScritto.Length >= 2) ricerche.Add(nomeScritto);
            if (nome.Length >= 2) ricerche.Add(nome);
            // con i numeri nell'altra forma: 20 SETTEMBRE -> XX SETTEMBRE, IV NOVEMBRE -> 4 NOVEMBRE
            string altra = NumeriAltraForma(nome);
            if (altra != nome && altra.Length >= 2) ricerche.Add(altra);
            // la parola più lunga, e il suo inizio (errori di battitura in fondo alla parola)
            string lunga = nome.Split(' ').Where(p => p.Length >= 3 && !p.All(char.IsDigit)).OrderByDescending(p => p.Length).FirstOrDefault();
            if (lunga != null)
            {
                ricerche.Add(lunga);
                if (lunga.Length >= 6) ricerche.Add(lunga.Substring(0, 3));
            }

            var vie = new List<string>();
            foreach (var r in ricerche.Distinct().Take(5))
            {
                string q = r;
                foreach (var v in Servizio("I|" + comune + "|" + q, () => ApiCopertura.API_GetIndirizzo(comune, q)))
                    if (!vie.Contains(v)) vie.Add(v);
            }
            return vie;
        }

        /// <summary>Civico come lo scrive il servizio (12A -> 12/A); se non c'è resta quello scritto.</summary>
        private static string TrovaCivico(string comune, string via, string civico)
        {
            string k = Regex.Replace((civico ?? "").ToUpperInvariant(), @"[^0-9A-Z]", "");
            string numero = Regex.Match(civico ?? "", @"\d+").Value;
            if (numero == "") return civico;
            var lista = Servizio("N|" + comune + "|" + via + "|" + numero, () => ApiCopertura.API_GetCivico(comune, via, numero));
            var esatto = lista.FirstOrDefault(c => Regex.Replace(c.ToUpperInvariant(), @"[^0-9A-Z]", "") == k);
            return esatto ?? civico;
        }

        /// <summary>Tempo massimo per tutta la ricerca: il cliente sta già aspettando la verifica.</summary>
        private const int SecondiMassimi = 6;
        [ThreadStatic] private static DateTime _scadenza;

        private static List<string> Servizio(string chiaveCache, Func<List<string>> chiama)
        {
            string ck = "CorrInd|" + chiaveCache.ToUpperInvariant();
            var salvato = HttpRuntime.Cache[ck] as List<string>;
            if (salvato != null) return salvato;
            if (DateTime.UtcNow > _scadenza) return new List<string>(); // tempo finito: si usa quello che si ha
            var l = chiama() ?? new List<string>();
            if (l.Count > 0) HttpRuntime.Cache.Insert(ck, l, null, DateTime.UtcNow.AddHours(6), Cache.NoSlidingExpiration);
            return l;
        }

        // ------------------------------------------------------------------ confronto dei testi

        private static readonly Dictionary<string, string> Abbreviazioni = new Dictionary<string, string>
        {
            { "V", "VIA" }, { "VLE", "VIALE" }, { "VL", "VIALE" }, { "PZA", "PIAZZA" }, { "PZZA", "PIAZZA" },
            { "PLE", "PIAZZALE" }, { "PZLE", "PIAZZALE" }, { "CSO", "CORSO" }, { "LGO", "LARGO" },
            { "STR", "STRADA" }, { "LOC", "LOCALITA" }, { "FRAZ", "FRAZIONE" }, { "FR", "FRAZIONE" }, { "VLO", "VICOLO" },
            { "VIC", "VICOLO" }, { "TRAV", "TRAVERSA" }, { "CTR", "CONTRADA" }, { "CDA", "CONTRADA" }
        };

        // come la lista Part di ShopPlusJs.js
        private static readonly HashSet<string> Dugs = new HashSet<string>
        {
            "VIA", "ARCO", "PIAZZA", "CORSO", "VIALE", "ARGINE", "BORGO", "CAMPO", "CANALE", "CANTONE", "CONTRADA", "COSTA", "DISCESA",
            "FRAZIONE", "GALLERIA", "LARGO", "LIDO", "LOCALITA", "LUNGO", "LUNGOLAGO", "MURA", "PASSO", "PIAZZETTA", "PIAZZALE", "PORTO",
            "PONTE", "RIONE", "RIPA", "RIVA", "ROTONDA", "SALITA", "STRADA", "TRAVERSA", "VIALETTO", "VICOLO", "VICO", "STRADELLA", "CALLE"
        };

        /// <summary>Spazi in ordine e maiuscolo (come lo shop manda i dati al servizio).</summary>
        private static string Pulito(string s)
        {
            return Regex.Replace(s ?? "", @"\s+", " ").Trim().ToUpperInvariant();
        }

        private static bool Uguali(string a, string b)
        {
            return string.Equals(Pulito(a), Pulito(b), StringComparison.Ordinal);
        }

        /// <summary>Maiuscolo, senza accenti e punteggiatura, abbreviazioni sciolte (V.LE -> VIALE), numeri in cifre (XX -> 20, 1° -> 1).</summary>
        public static string Normalizza(string s)
        {
            s = (s ?? "").ToUpperInvariant().Replace("’", "'").Replace("`", "'");
            // accenti
            var d = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in d)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            s = sb.ToString().Normalize(NormalizationForm.FormC);
            s = s.Replace("°", " ").Replace("ª", " ").Replace("º", " ");
            // V.LE, P.ZA, C.SO, L.GO -> VLE, PZA, CSO, LGO
            s = Regex.Replace(s, @"\b(V|P|C|L|P\s?Z)\s*\.\s*(LE|ZA|ZZA|SO|GO|DA)\b", "$1$2");
            s = Regex.Replace(s, @"[^A-Z0-9]+", " ").Trim();
            var parti = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            if (parti.Count == 0) return "";
            string ab;
            if (Abbreviazioni.TryGetValue(parti[0], out ab) && parti.Count > 1) parti[0] = ab;
            for (int i = 0; i < parti.Count; i++)
            {
                string p = parti[i];
                // ordinali: 1MO, 2NDO... e PRIMO
                var m = Regex.Match(p, @"^(\d+)(MO|NDO|ZO|TO|SIMO|ESIMO)$");
                if (m.Success) { parti[i] = m.Groups[1].Value; continue; }
                if (p == "PRIMO") { parti[i] = "1"; continue; }
                // numeri romani (non la prima parola, che può essere V = VIA)
                if (i > 0 || parti.Count == 1)
                {
                    int n = Romano(p);
                    if (n > 0 && n <= 40) parti[i] = n.ToString(CultureInfo.InvariantCulture);
                }
                // zeri davanti
                if (p.All(char.IsDigit) && p.Length > 1) parti[i] = p.TrimStart('0').Length == 0 ? "0" : p.TrimStart('0');
            }
            return string.Join(" ", parti);
        }

        /// <summary>Senza spazi: DELL'ARTE, DELL ARTE e DELLARTE diventano uguali.</summary>
        private static string Chiave(string normalizzato)
        {
            return (normalizzato ?? "").Replace(" ", "");
        }

        private static string Dug(string normalizzato)
        {
            var p = normalizzato.Split(' ');
            return p.Length > 1 && Dugs.Contains(p[0]) ? p[0] : "";
        }

        private static string SenzaDug(string normalizzato)
        {
            var p = normalizzato.Split(' ');
            return p.Length > 1 && Dugs.Contains(p[0]) ? string.Join(" ", p.Skip(1)) : normalizzato;
        }

        /// <summary>VIA ROMA e PIAZZA ROMA sono strade diverse: si correggono da soli solo se il tipo è lo stesso o non è stato scritto.</summary>
        private static bool DugCompatibile(string scritto, string trovato)
        {
            return scritto == "" || trovato == "" || scritto == trovato;
        }

        /// <summary>Somiglianza 0-100 tra i nomi (senza VIA, PIAZZA...).</summary>
        private static int Punteggio(string a, string b)
        {
            int p = Somiglianza(Chiave(a), Chiave(b));
            // parole scambiate o mancanti (GARIBALDI GIUSEPPE / GIUSEPPE GARIBALDI, MATTEOTTI / GIACOMO MATTEOTTI)
            var pa = a.Split(' ').Where(x => x.Length > 0).ToList();
            var pb = b.Split(' ').Where(x => x.Length > 0).ToList();
            if (pa.Count > 0 && pb.Count > 0)
            {
                int trovate = pa.Count(x => pb.Any(y => y == x || (x.Length >= 5 && Somiglianza(x, y) >= 80)));
                if (trovate == pa.Count)
                {
                    // tutte le parole scritte ci sono: 90 se è la stessa via con un nome in più, meno se le parole in più sono tante
                    int parole = Math.Max(90 - 5 * (pb.Count - pa.Count), 70);
                    if (pa.Count == pb.Count) parole = 95;
                    p = Math.Max(p, parole);
                }
            }
            return p;
        }

        private static int Somiglianza(string a, string b)
        {
            if (a == b) return 100;
            int max = Math.Max(a.Length, b.Length);
            if (max == 0) return 0;
            return (int)Math.Round(100.0 * (max - Levenshtein(a, b)) / max);
        }

        /// <summary>Lettere da cambiare, aggiungere, togliere o scambiare di posto (GARIBADLI -> GARIBALDI = 1).</summary>
        private static int Levenshtein(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                {
                    int costo = a[i - 1] == b[j - 1] ? 0 : 1;
                    int v = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + costo);
                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) v = Math.Min(v, d[i - 2, j - 2] + 1);
                    d[i, j] = v;
                }
            return d[a.Length, b.Length];
        }

        private static int Romano(string s)
        {
            if (!Regex.IsMatch(s, "^M{0,1}(CM|CD|D?C{0,3})(XC|XL|L?X{0,3})(IX|IV|V?I{0,3})$") || s.Length == 0) return 0;
            var v = new Dictionary<char, int> { { 'I', 1 }, { 'V', 5 }, { 'X', 10 }, { 'L', 50 }, { 'C', 100 }, { 'D', 500 }, { 'M', 1000 } };
            int tot = 0;
            for (int i = 0; i < s.Length; i++)
            {
                int c = v[s[i]];
                if (i + 1 < s.Length && v[s[i + 1]] > c) tot -= c; else tot += c;
            }
            return tot;
        }

        private static string RomanoDa(int n)
        {
            var valori = new[] { 40, 10, 9, 5, 4, 1 };
            var simboli = new[] { "XL", "X", "IX", "V", "IV", "I" };
            var sb = new StringBuilder();
            for (int i = 0; i < valori.Length; i++)
                while (n >= valori[i]) { sb.Append(simboli[i]); n -= valori[i]; }
            return sb.ToString();
        }

        /// <summary>Per la ricerca: i numeri da 1 a 40 in romano (gli stradari scrivono XX SETTEMBRE, IV NOVEMBRE).</summary>
        private static string NumeriAltraForma(string normalizzato)
        {
            return string.Join(" ", normalizzato.Split(' ').Select(p =>
            {
                int n;
                return int.TryParse(p, out n) && n >= 1 && n <= 40 ? RomanoDa(n) : p;
            }));
        }

        // ------------------------------------------------------------------ traccia (tblShop_CorrezioniIndirizzo)

        /// <summary>Scrive la prova e restituisce l'ID della riga (0 se la scrittura non riesce: lo shop va avanti lo stesso).</summary>
        public static int Registra(int? idStatistica, string codRiv, string modo, Indirizzo originale, Indirizzo corretto, int punteggio, IEnumerable<Indirizzo> proposte, string esito)
        {
            // SHOP PROVA: niente traccia in tblShop_CorrezioniIndirizzo (fa parte delle statistiche, ShopProva:Statistiche)
            if (!ShopProva.Statistiche) { System.Diagnostics.Trace.TraceInformation("Shop di prova: correzione indirizzo " + modo + " non registrata"); return 0; }
            try
            {
                using (var con = new SqlConnection(Connessione))
                using (var cmd = new SqlCommand(@"INSERT INTO tblShop_CorrezioniIndirizzo
                    (IdStatistica, CodRiv, Modo, ComuneOriginale, IndirizzoOriginale, CivicoOriginale, ComuneCorretto, IndirizzoCorretto, CivicoCorretto, Punteggio, Proposte, EsitoCopertura)
                    VALUES (@IdStat, @CodRiv, @Modo, @CO, @IO, @NO, @CC, @IC, @NC, @Punteggio, @Proposte, @Esito);
                    SELECT CAST(SCOPE_IDENTITY() AS int);", con))
                {
                    cmd.Parameters.Add("@IdStat", SqlDbType.Int).Value = (object)idStatistica ?? DBNull.Value;
                    cmd.Parameters.Add("@CodRiv", SqlDbType.VarChar, 50).Value = Taglia(codRiv, 50);
                    cmd.Parameters.Add("@Modo", SqlDbType.VarChar, 20).Value = modo;
                    cmd.Parameters.Add("@CO", SqlDbType.NVarChar, 120).Value = Taglia(originale != null ? originale.Comune : null, 120);
                    cmd.Parameters.Add("@IO", SqlDbType.NVarChar, 150).Value = Taglia(originale != null ? originale.Via : null, 150);
                    cmd.Parameters.Add("@NO", SqlDbType.NVarChar, 30).Value = Taglia(originale != null ? originale.Civico : null, 30);
                    cmd.Parameters.Add("@CC", SqlDbType.NVarChar, 120).Value = Taglia(corretto != null ? corretto.Comune : null, 120);
                    cmd.Parameters.Add("@IC", SqlDbType.NVarChar, 150).Value = Taglia(corretto != null ? corretto.Via : null, 150);
                    cmd.Parameters.Add("@NC", SqlDbType.NVarChar, 30).Value = Taglia(corretto != null ? corretto.Civico : null, 30);
                    cmd.Parameters.Add("@Punteggio", SqlDbType.Int).Value = punteggio;
                    string elenco = proposte == null ? null : string.Join(" | ", proposte.Select(p => (p.Via + " " + p.Civico).Trim()));
                    cmd.Parameters.Add("@Proposte", SqlDbType.NVarChar, 500).Value = Taglia(elenco, 500);
                    cmd.Parameters.Add("@Esito", SqlDbType.VarChar, 10).Value = (object)esito ?? DBNull.Value;
                    con.Open();
                    object id = cmd.ExecuteScalar();
                    return id == null || id == DBNull.Value ? 0 : Convert.ToInt32(id);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("CorrezioneIndirizzo.Registra: " + ex.Message);
                return 0;
            }
        }

        public static void AggiornaEsito(int id, string esito)
        {
            if (id <= 0 || !ShopProva.Statistiche) return; // SHOP PROVA: statistiche spente
            try
            {
                using (var con = new SqlConnection(Connessione))
                using (var cmd = new SqlCommand("UPDATE tblShop_CorrezioniIndirizzo SET EsitoCopertura = @Esito WHERE ID = @ID", con))
                {
                    cmd.Parameters.Add("@Esito", SqlDbType.VarChar, 10).Value = (object)esito ?? DBNull.Value;
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("CorrezioneIndirizzo.AggiornaEsito: " + ex.Message);
            }
        }

        private static object Taglia(string s, int max)
        {
            if (string.IsNullOrWhiteSpace(s)) return DBNull.Value;
            s = s.Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }

        // ------------------------------------------------------------------ testi per la pagina

        /// <summary>Pulsanti "Forse intendevi..." (dentro il form della pagina, usano i campi inputComune/inputIndirizzo/inputCivico).</summary>
        public static string HtmlProposte(Risultato r)
        {
            if (r == null || r.Proposte.Count == 0) return "";
            var sb = new StringBuilder();
            sb.Append("<div class=\"be-forse-intendevi\" style=\"margin-top:10px\"><b>Forse intendevi:</b><br />");
            foreach (var p in r.Proposte)
            {
                sb.Append("<button type=\"button\" class=\"btn btn-light btn-sm\" style=\"margin:6px 6px 0 0;white-space:normal;text-align:left\" onclick=\"beUsaIndirizzoProposto(this)\"")
                  .Append(" data-comune=\"").Append(HttpUtility.HtmlAttributeEncode(p.Comune)).Append('"')
                  .Append(" data-indirizzo=\"").Append(HttpUtility.HtmlAttributeEncode(p.Via)).Append('"')
                  .Append(" data-civico=\"").Append(HttpUtility.HtmlAttributeEncode(p.Civico)).Append("\">")
                  .Append(HttpUtility.HtmlEncode(p.Testo)).Append("</button>");
            }
            sb.Append("<input type=\"hidden\" name=\"beCorrezioneProposta\" id=\"beCorrezioneProposta\" value=\"\" /></div>");
            return sb.ToString();
        }
    }
}
