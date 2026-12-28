#nullable disable
extern alias SqlVero;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SqlVero::Microsoft.Data.SqlClient;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace System.Web
{
    // Copia delle sessioni dello shop nel database BeactiveVIP della VPS (tabella dbo.ShopSessioni, database/beactive-vip.sql).
    // 27/12/2026: le sessioni vivevano solo nella memoria del programma, quindi ogni pubblicazione o riavvio del pool
    // le cancellava e il cliente a metà ordine vedeva "La sessione è scaduta". Ora la memoria resta la copia di lavoro
    // (veloce, come prima) e il database quella di riserva: dopo ogni richiesta la sessione cambiata viene salvata,
    // e se il programma riparte la sessione si ricarica dal database alla prima richiesta con lo stesso cookie.
    // Senza database (prova in locale, tabella assente, SQL Server fermo) lo shop funziona come prima, solo in memoria.
    //
    // Impostazione: ShopProva:SessioniDatabase in shop.json = stringa di connessione; "no" = spento.
    // Vuota: su Windows il SQL Server Express locale (.\SQLEXPRESS, database BeactiveVIP, utente dell'application pool).
    internal static class SessioniDatabase
    {
        private const string Predefinita = @"Server=.\SQLEXPRESS;Database=BeactiveVIP;Integrated Security=True;TrustServerCertificate=True;Application Name=BeactiveShop;Connect Timeout=3";

        // dopo un errore di connessione si riprova fra 2 minuti: intanto le richieste non aspettano il database
        private static DateTime pausaFino = DateTime.MinValue;
        private static bool avvisoDato;

        // una sessione non cambiata si "tocca" (UltimoAccesso) al massimo ogni 5 minuti
        private static readonly TimeSpan IntervalloTocco = TimeSpan.FromMinutes(5);

        private static string Stringa
        {
            get
            {
                string v = System.Configuration.ConfigurationManager.Configurazione?["ShopProva:SessioniDatabase"];
                if (string.Equals(v, "no", StringComparison.OrdinalIgnoreCase)) return null;
                if (!string.IsNullOrWhiteSpace(v)) return v;
                return OperatingSystem.IsWindows() ? Predefinita : null;
            }
        }

        private static bool Attivo { get { return Stringa != null && DateTime.UtcNow >= pausaFino; } }

        private static void Errore(string cosa, Exception ex)
        {
            // tabella assente o database irraggiungibile: niente valanga di errori nel log, uno ogni pausa
            pausaFino = DateTime.UtcNow.AddMinutes(2);
            Trace.TraceWarning("Sessioni nel database: " + cosa + " non riuscito, per 2 minuti solo in memoria. " + ex.Message);
        }

        // ------------------------------------------------------------------ lettura, scrittura, pulizia

        // La sessione salvata con questo ID, se c'è e non è scaduta (null altrimenti).
        public static Dictionary<string, object> Carica(string id, int timeoutMinuti)
        {
            if (!Attivo) return null;
            string json;
            try
            {
                using (var cn = new SqlConnection(Stringa))
                using (var cmd = cn.CreateCommand())
                {
                    cn.Open();
                    cmd.CommandText = "SELECT Dati FROM dbo.ShopSessioni WHERE Id = @Id AND UltimoAccesso >= DATEADD(minute, -@Minuti, SYSUTCDATETIME())";
                    cmd.Parameters.Add("@Id", SqlDbType.VarChar, 24).Value = id;
                    cmd.Parameters.Add("@Minuti", SqlDbType.Int).Value = timeoutMinuti;
                    json = cmd.ExecuteScalar() as string;
                }
            } catch (Exception ex)
            {
                Errore("caricamento", ex);
                return null;
            }
            if (json == null) return null;
            try
            {
                var dati = Deserializza(json);
                Trace.TraceInformation("Sessioni nel database: sessione ripresa dopo un riavvio (" + dati.Count + " valori).");
                return dati;
            } catch (Exception ex)
            {
                Trace.TraceWarning("Sessioni nel database: sessione salvata illeggibile, si riparte da una vuota. " + ex.Message);
                return null;
            }
        }

        // Dopo ogni richiesta: salva la sessione se è cambiata, altrimenti aggiorna solo l'ora dell'ultimo accesso.
        public static void Salva(HttpSessionState s)
        {
            if (s == null || !Attivo) return;
            try
            {
                if (s.Abbandonata || s.Count == 0)
                {
                    if (s.FirmaSalvata == null) return; // mai salvata: niente da togliere
                    Esegui("DELETE FROM dbo.ShopSessioni WHERE Id = @Id", s.SessionID, null);
                    s.FirmaSalvata = null;
                    return;
                }
                string json = Serializza(s);
                string firma = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
                if (firma == s.FirmaSalvata)
                {
                    if (DateTime.UtcNow - s.ToccataNelDatabase < IntervalloTocco) return;
                    Esegui("UPDATE dbo.ShopSessioni SET UltimoAccesso = SYSUTCDATETIME() WHERE Id = @Id", s.SessionID, null);
                } else
                {
                    Esegui(@"MERGE dbo.ShopSessioni WITH (HOLDLOCK) AS t
USING (SELECT @Id AS Id) AS n ON t.Id = n.Id
WHEN MATCHED THEN UPDATE SET Dati = @Dati, UltimoAccesso = SYSUTCDATETIME()
WHEN NOT MATCHED THEN INSERT (Id, Dati) VALUES (@Id, @Dati);", s.SessionID, json);
                    s.FirmaSalvata = firma;
                }
                s.ToccataNelDatabase = DateTime.UtcNow;
            } catch (Exception ex)
            {
                Errore("salvataggio", ex);
            }
        }

        // Ogni 5 minuti, insieme alla pulizia della memoria: via le sessioni scadute.
        public static void Pulisci(int timeoutMinuti)
        {
            if (!Attivo) return;
            try
            {
                using (var cn = new SqlConnection(Stringa))
                using (var cmd = cn.CreateCommand())
                {
                    cn.Open();
                    cmd.CommandText = "DELETE FROM dbo.ShopSessioni WHERE UltimoAccesso < DATEADD(minute, -@Minuti, SYSUTCDATETIME())";
                    cmd.Parameters.Add("@Minuti", SqlDbType.Int).Value = timeoutMinuti;
                    cmd.ExecuteNonQuery();
                }
            } catch (Exception ex)
            {
                Errore("pulizia", ex);
            }
        }

        private static void Esegui(string sql, string id, string dati)
        {
            using (var cn = new SqlConnection(Stringa))
            using (var cmd = cn.CreateCommand())
            {
                cn.Open();
                cmd.CommandText = sql;
                cmd.Parameters.Add("@Id", SqlDbType.VarChar, 24).Value = id;
                if (dati != null) cmd.Parameters.Add("@Dati", SqlDbType.NVarChar, -1).Value = dati;
                cmd.ExecuteNonQuery();
            }
        }

        // ------------------------------------------------------------------ conversione in testo
        // Ogni valore diventa { "t": tipo, "v": valore }. DataTable e DataRow (risultati delle procedure SQL) come XML
        // con lo schema, così le colonne tornano con i loro tipi; gli oggetti dello shop (ordine, copertura, scontrino...)
        // in JSON. Si accettano solo tipi semplici e classi dello shop: un tipo diverso non si salva (e lo dice il log).

        private static readonly JsonSerializerSettings Impostazioni = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal,
            DateParseHandling = DateParseHandling.None,
            ObjectCreationHandling = ObjectCreationHandling.Replace, // le liste con valori iniziali non si raddoppiano
            ContractResolver = new SoloDatiVeri(),
        };

        // Solo campi pubblici e proprietà automatiche ({ get; set; }), cioè i dati veri dell'oggetto. Le proprietà calcolate
        // si saltano: si ricalcolano da sole, e alcune non si possono toccare (ObjScontrino.Totale: il get va in errore senza
        // servizi aggiuntivi e il set richiama se stesso all'infinito, cosa che farebbe cadere il programma).
        private sealed class SoloDatiVeri : Newtonsoft.Json.Serialization.DefaultContractResolver
        {
            protected override IList<Newtonsoft.Json.Serialization.JsonProperty> CreateProperties(Type type, MemberSerialization memberSerialization)
            {
                return base.CreateProperties(type, memberSerialization).Where(p =>
                {
                    if (p.DeclaringType == null || p.UnderlyingName == null) return true;
                    var membro = p.DeclaringType.GetMember(p.UnderlyingName, Reflection.BindingFlags.Instance | Reflection.BindingFlags.Public | Reflection.BindingFlags.NonPublic).FirstOrDefault();
                    if (!(membro is Reflection.PropertyInfo pi)) return true; // campo
                    if (!Ammesso(p.DeclaringType)) return true;               // tipi di sistema (List, Dictionary...): come sono
                    return pi.DeclaringType.GetField("<" + pi.Name + ">k__BackingField", Reflection.BindingFlags.Instance | Reflection.BindingFlags.NonPublic) != null;
                }).ToList();
            }
        }

        internal static string Serializza(HttpSessionState s)
        {
            var o = new JObject();
            foreach (var kv in s.Voci.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            {
                JObject voce;
                try
                {
                    voce = Voce(kv.Value);
                } catch (Exception ex)
                {
                    voce = null;
                    Trace.TraceWarning("Sessioni nel database: il valore '" + kv.Key + "' non si salva. " + ex.Message);
                }
                if (voce != null) o[kv.Key] = voce;
            }
            return o.ToString(Formatting.None);
        }

        private static JObject Voce(object v)
        {
            if (v == null) return new JObject { ["t"] = "null" };
            if (v is DataTable dt) return new JObject { ["t"] = "DataTable", ["v"] = TabellaInXml(dt) };
            if (v is DataRow dr)
            {
                DataTable t = dr.Table;
                int i = dr.RowState == DataRowState.Detached ? -1 : t.Rows.IndexOf(dr);
                if (i < 0)
                {
                    // riga staccata dalla tabella: si salva una tabella con quella sola riga
                    var sola = t.Clone();
                    sola.Rows.Add(dr.ItemArray);
                    t = sola;
                    i = 0;
                }
                return new JObject { ["t"] = "DataRow", ["v"] = TabellaInXml(t), ["i"] = i };
            }
            Type tipo = v.GetType();
            if (!Ammesso(tipo)) throw new NotSupportedException("tipo " + tipo.FullName + " non previsto");
            return new JObject { ["t"] = NomeTipo(tipo), ["v"] = JToken.FromObject(v, JsonSerializer.Create(Impostazioni)) };
        }

        internal static Dictionary<string, object> Deserializza(string json)
        {
            var dati = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            var o = JObject.Parse(json, new JsonLoadSettings());
            foreach (var p in o.Properties())
            {
                try
                {
                    dati[p.Name] = Valore((JObject)p.Value);
                } catch (Exception ex)
                {
                    Trace.TraceWarning("Sessioni nel database: il valore '" + p.Name + "' non si rilegge. " + ex.Message);
                }
            }
            return dati;
        }

        private static object Valore(JObject voce)
        {
            string t = (string)voce["t"];
            if (t == "null") return null;
            if (t == "DataTable") return TabellaDaXml((string)voce["v"]);
            if (t == "DataRow") return TabellaDaXml((string)voce["v"]).Rows[(int)voce["i"]];
            Type tipo = TipoDaNome(t);
            if (tipo == null || !Ammesso(tipo)) throw new NotSupportedException("tipo " + t + " non previsto");
            // stesse impostazioni del salvataggio (decimali come decimal, date come testo)
            using (var r = voce["v"].CreateReader())
            {
                r.FloatParseHandling = FloatParseHandling.Decimal;
                r.DateParseHandling = DateParseHandling.None;
                return JsonSerializer.Create(Impostazioni).Deserialize(r, tipo);
            }
        }

        private static string TabellaInXml(DataTable dt)
        {
            var copia = dt.Copy(); // WriteXml vuole un nome di tabella: si mette sulla copia, non sull'originale
            if (string.IsNullOrEmpty(copia.TableName)) copia.TableName = "Tabella";
            using (var sw = new StringWriter())
            {
                copia.WriteXml(sw, XmlWriteMode.WriteSchema);
                return sw.ToString();
            }
        }

        private static DataTable TabellaDaXml(string xml)
        {
            var dt = new DataTable();
            using (var sr = new StringReader(xml)) dt.ReadXml(sr);
            dt.AcceptChanges();
            return dt;
        }

        // Tipi semplici, i loro array e liste, e le classi dello shop (namespace ECommerce, stesso programma).
        private static bool Ammesso(Type t)
        {
            if (t.IsArray) return Ammesso(t.GetElementType());
            if (t.IsGenericType)
            {
                var g = t.GetGenericTypeDefinition();
                if (g == typeof(Nullable<>) || g == typeof(List<>) || g == typeof(Dictionary<,>))
                    return t.GetGenericArguments().All(Ammesso);
                return false;
            }
            if (t.IsPrimitive || t.IsEnum && t.Assembly == typeof(SessioniDatabase).Assembly) return true;
            if (t == typeof(string) || t == typeof(decimal) || t == typeof(DateTime) || t == typeof(DateTimeOffset)
                || t == typeof(TimeSpan) || t == typeof(Guid)) return true;
            return t.Assembly == typeof(SessioniDatabase).Assembly && (t.Namespace ?? "").StartsWith("ECommerce", StringComparison.Ordinal);
        }

        private static string NomeTipo(Type t)
        {
            // i tipi del programma senza versione (cambia a ogni pubblicazione), quelli di sistema per nome completo
            if (t.Assembly == typeof(SessioniDatabase).Assembly || Type.GetType(t.FullName) == t) return t.FullName;
            return t.AssemblyQualifiedName;
        }

        private static Type TipoDaNome(string nome)
        {
            return typeof(SessioniDatabase).Assembly.GetType(nome) ?? Type.GetType(nome, false);
        }
    }
}
