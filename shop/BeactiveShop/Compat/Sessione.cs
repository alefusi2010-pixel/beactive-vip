#nullable disable
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Collections;
using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace System.Web
{
    // Session di ASP.NET (mode="InProc"): oggetti tenuti in memoria (DataRow, DataTable, oggetti dell'ordine)
    // con chiavi senza distinzione maiuscole/minuscole, come in WebForms.
    public sealed class HttpSessionState : IEnumerable
    {
        private readonly ConcurrentDictionary<string, object> dati = new ConcurrentDictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        internal readonly SemaphoreSlim Blocco = new SemaphoreSlim(1, 1);
        internal DateTime UltimoAccesso = DateTime.UtcNow;
        internal bool Abbandonata;
        // copia nel database (Compat/SessioniDatabase.cs): impronta dell'ultimo salvataggio e ora dell'ultimo aggiornamento
        internal string FirmaSalvata;
        internal DateTime ToccataNelDatabase;
        internal IEnumerable<KeyValuePair<string, object>> Voci { get { return dati.ToArray(); } }

        public string SessionID { get; }
        public bool IsNewSession { get; internal set; }
        public int Timeout { get; set; }

        internal HttpSessionState(string id, int timeoutMinuti)
        {
            SessionID = id;
            Timeout = timeoutMinuti;
        }

        public object this[string chiave]
        {
            get { object v; return dati.TryGetValue(chiave, out v) ? v : null; }
            set { if (value == null) { object x; dati.TryRemove(chiave, out x); dati[chiave] = null; } else dati[chiave] = value; }
        }

        public void Add(string chiave, object valore) { dati[chiave] = valore; }
        public void Remove(string chiave) { object x; dati.TryRemove(chiave, out x); }
        public void Clear() { dati.Clear(); }
        public void RemoveAll() { dati.Clear(); }
        public void Abandon() { Abbandonata = true; }
        public int Count { get { return dati.Count; } }
        public ICollection Keys { get { return dati.Keys.ToList(); } }
        public HttpSessionState Contents { get { return this; } }
        public IEnumerator GetEnumerator() { return dati.Keys.ToList().GetEnumerator(); }
    }

    public static class ArchivioSessioni
    {
        private static readonly ConcurrentDictionary<string, HttpSessionState> sessioni = new ConcurrentDictionary<string, HttpSessionState>();
        public static string NomeCookie = "ShopProva_SessionId";
        public static int TimeoutMinuti = 180; // come <sessionState timeout="180"> del Web.config dello shop

        private static readonly Timer pulizia = new Timer(_ => Pulisci(), null, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));

        private static void Pulisci()
        {
            var limite = DateTime.UtcNow;
            foreach (var kv in sessioni)
                if (kv.Value.Abbandonata || (limite - kv.Value.UltimoAccesso).TotalMinutes > kv.Value.Timeout)
                    sessioni.TryRemove(kv.Key, out _);
            SessioniDatabase.Pulisci(TimeoutMinuti);
        }

        // Da chiamare alla fine di ogni richiesta, prima di liberare il blocco della sessione: copia nel database.
        public static void Salva(HttpSessionState s) { SessioniDatabase.Salva(s); }

        // ID come quelli di ASP.NET: 24 caratteri a-z0-5
        private static string NuovoId()
        {
            const string alfabeto = "abcdefghijklmnopqrstuvwxyz012345";
            var b = RandomNumberGenerator.GetBytes(24);
            var c = new char[24];
            for (int i = 0; i < 24; i++) c[i] = alfabeto[b[i] & 31];
            return new string(c);
        }

        public static HttpSessionState Ottieni(Microsoft.AspNetCore.Http.HttpContext core)
        {
            string id = core.Request.Cookies[NomeCookie];
            HttpSessionState s;
            if (!string.IsNullOrEmpty(id) && sessioni.TryGetValue(id, out s) && !s.Abbandonata
                && (DateTime.UtcNow - s.UltimoAccesso).TotalMinutes <= s.Timeout)
            {
                s.IsNewSession = false;
                s.UltimoAccesso = DateTime.UtcNow;
                return s;
            }
            // come InProc: un cookie con ID scaduto viene riusato (stesso ID, sessione vuota)
            bool idValido = !string.IsNullOrEmpty(id) && id.Length == 24 && id.All(char.IsLetterOrDigit);
            // non in memoria (programma riavviato, pubblicazione): si cerca la copia salvata nel database
            var salvata = idValido ? SessioniDatabase.Carica(id, TimeoutMinuti) : null;
            if (salvata != null)
            {
                s = new HttpSessionState(id, TimeoutMinuti) { IsNewSession = false };
                foreach (var kv in salvata) s.Add(kv.Key, kv.Value);
                s.FirmaSalvata = "";  // diversa da qualunque impronta: al primo salvataggio si riscrive (con la nuova ora)
                s.ToccataNelDatabase = DateTime.UtcNow;
                // due richieste insieme subito dopo il riavvio: vale la prima sessione ricaricata
                return sessioni.AddOrUpdate(id, s, (k, prima) => !prima.Abbandonata && (DateTime.UtcNow - prima.UltimoAccesso).TotalMinutes <= prima.Timeout ? prima : s);
            }
            if (!idValido) id = NuovoId();
            s = new HttpSessionState(id, TimeoutMinuti) { IsNewSession = true };
            sessioni[id] = s;
            core.Response.Cookies.Append(NomeCookie, id, new Microsoft.AspNetCore.Http.CookieOptions
            {
                Path = "/",
                HttpOnly = true,
                SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax,
                Secure = core.Request.IsHttps,
            });
            return s;
        }
    }
}
