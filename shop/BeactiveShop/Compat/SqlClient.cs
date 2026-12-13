// SHOP PROVA: lo shop di prova non si collega al database. Queste classi hanno lo stesso nome e lo stesso uso di
// Microsoft.Data.SqlClient (SqlConnection, SqlCommand, SqlParameter, SqlDataReader...), così inc_utility.cs resta
// identico allo shop attuale, ma ogni comando viene mandato all'API di api.beactive.it:
//   POST {ShopProva:ApiUrl}/api/ShopProva/Esegui   intestazione X-ShopProva-Chiave: {ShopProva:ApiChiave}
// L'API (ShopProvaController.cs nel progetto api.beactive) esegue solo i comandi dello shop, testo identico.
#nullable disable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Microsoft.Data.SqlClient
{
    public sealed class SqlException : DbException
    {
        public int Number { get; }
        internal SqlException(string messaggio, int numero) : base(messaggio) { Number = numero; }
    }

    public sealed class SqlConnection : IDisposable
    {
        public SqlConnection() { }
        public SqlConnection(string connectionString) { ConnectionString = connectionString; }
        public string ConnectionString { get; set; }   // non usata: i dati passano dall'API
        public ConnectionState State { get; private set; } = ConnectionState.Closed;
        public void Open() { State = ConnectionState.Open; }
        public void Close() { State = ConnectionState.Closed; }
        public void Dispose() { Close(); }
        public SqlCommand CreateCommand() { return new SqlCommand { Connection = this }; }
    }

    public sealed class SqlParameter
    {
        public SqlParameter() { }
        public SqlParameter(string nome, SqlDbType tipo) { ParameterName = nome; SqlDbType = tipo; }
        public SqlParameter(string nome, SqlDbType tipo, int dimensione) : this(nome, tipo) { Size = dimensione; }
        public SqlParameter(string nome, object valore) { ParameterName = nome; Value = valore; SqlDbType = TipoDaValore(valore); }
        public string ParameterName { get; set; }
        public SqlDbType SqlDbType { get; set; } = SqlDbType.NVarChar;
        public int Size { get; set; }
        public ParameterDirection Direction { get; set; } = ParameterDirection.Input;
        public object Value { get; set; }

        private static SqlDbType TipoDaValore(object v)
        {
            switch (v)
            {
                case int _: return SqlDbType.Int;
                case long _: return SqlDbType.BigInt;
                case decimal _: return SqlDbType.Decimal;
                case DateTime _: return SqlDbType.DateTime;
                case Guid _: return SqlDbType.UniqueIdentifier;
                case bool _: return SqlDbType.Bit;
                default: return SqlDbType.VarChar;
            }
        }
    }

    public sealed class SqlParameterCollection : IEnumerable<SqlParameter>
    {
        private readonly List<SqlParameter> elenco = new List<SqlParameter>();
        public SqlParameter Add(SqlParameter p) { elenco.Add(p); return p; }
        public SqlParameter Add(string nome, SqlDbType tipo) { return Add(new SqlParameter(nome, tipo)); }
        public SqlParameter Add(string nome, SqlDbType tipo, int dimensione) { return Add(new SqlParameter(nome, tipo, dimensione)); }
        public SqlParameter AddWithValue(string nome, object valore) { return Add(new SqlParameter(nome, valore)); }
        public void Clear() { elenco.Clear(); }
        public int Count { get { return elenco.Count; } }
        public SqlParameter this[int i] { get { return elenco[i]; } }
        public SqlParameter this[string nome]
        {
            get
            {
                var p = elenco.FirstOrDefault(x => string.Equals(x.ParameterName, nome, StringComparison.OrdinalIgnoreCase));
                if (p == null) throw new IndexOutOfRangeException("Parametro " + nome + " non presente.");
                return p;
            }
        }
        public IEnumerator<SqlParameter> GetEnumerator() { return elenco.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return elenco.GetEnumerator(); }
    }

    public sealed class SqlCommand : IDisposable
    {
        public SqlCommand() { }
        public SqlCommand(string testo) { CommandText = testo; }
        public SqlCommand(string testo, SqlConnection con) { CommandText = testo; Connection = con; }
        public string CommandText { get; set; }
        public SqlConnection Connection { get; set; }
        public int CommandTimeout { get; set; } = 30;
        public CommandType CommandType { get; set; } = CommandType.Text;
        public SqlParameterCollection Parameters { get; } = new SqlParameterCollection();
        public void Dispose() { }

        public int ExecuteNonQuery() { return ApiShop.Esegui(this, "NonQuery").Value<int?>("Righe") ?? -1; }
        public object ExecuteScalar() { return ApiShop.Valore(ApiShop.Esegui(this, "Scalar")["Scalare"], null); }
        public SqlDataReader ExecuteReader() { return new SqlDataReader(ApiShop.Tabelle(ApiShop.Esegui(this, "Reader"))); }
    }

    public sealed class SqlDataAdapter : IDisposable
    {
        private readonly SqlCommand cmd;
        public SqlDataAdapter(SqlCommand cmd) { this.cmd = cmd; }
        public int Fill(DataTable dt) { using (var dr = cmd.ExecuteReader()) { dt.Load(dr); return dt.Rows.Count; } }
        public int Fill(DataSet ds)
        {
            int n = 0;
            foreach (var t in ApiShop.Tabelle(ApiShop.Esegui(cmd, "Reader"))) { ds.Tables.Add(t); n += t.Rows.Count; }
            return n;
        }
        public void Dispose() { }
    }

    // DataReader sopra le tabelle restituite dall'API (dt.Load(dr), while (dr.Read()) dr["colonna"])
    public sealed class SqlDataReader : DbDataReader
    {
        private readonly DataTableReader r;
        internal SqlDataReader(DataTable[] tabelle) { r = new DataTableReader(tabelle); }
        public override object this[int i] { get { return r[i]; } }
        public override object this[string nome] { get { return r[nome]; } }
        public override int Depth { get { return r.Depth; } }
        public override int FieldCount { get { return r.FieldCount; } }
        public override bool HasRows { get { return r.HasRows; } }
        public override bool IsClosed { get { return r.IsClosed; } }
        public override int RecordsAffected { get { return r.RecordsAffected; } }
        public override bool GetBoolean(int i) { return r.GetBoolean(i); }
        public override byte GetByte(int i) { return r.GetByte(i); }
        public override long GetBytes(int i, long o, byte[] b, int bo, int l) { return r.GetBytes(i, o, b, bo, l); }
        public override char GetChar(int i) { return r.GetChar(i); }
        public override long GetChars(int i, long o, char[] b, int bo, int l) { return r.GetChars(i, o, b, bo, l); }
        public override string GetDataTypeName(int i) { return r.GetDataTypeName(i); }
        public override DateTime GetDateTime(int i) { return r.GetDateTime(i); }
        public override decimal GetDecimal(int i) { return r.GetDecimal(i); }
        public override double GetDouble(int i) { return r.GetDouble(i); }
        public override IEnumerator GetEnumerator() { return r.GetEnumerator(); }
        public override Type GetFieldType(int i) { return r.GetFieldType(i); }
        public override float GetFloat(int i) { return r.GetFloat(i); }
        public override Guid GetGuid(int i) { return r.GetGuid(i); }
        public override short GetInt16(int i) { return r.GetInt16(i); }
        public override int GetInt32(int i) { return r.GetInt32(i); }
        public override long GetInt64(int i) { return r.GetInt64(i); }
        public override string GetName(int i) { return r.GetName(i); }
        public override int GetOrdinal(string nome) { return r.GetOrdinal(nome); }
        public override DataTable GetSchemaTable() { return r.GetSchemaTable(); }
        public override string GetString(int i) { return r.GetString(i); }
        public override object GetValue(int i) { return r.GetValue(i); }
        public override int GetValues(object[] v) { return r.GetValues(v); }
        public override bool IsDBNull(int i) { return r.IsDBNull(i); }
        public override bool NextResult() { return r.NextResult(); }
        public override bool Read() { return r.Read(); }
        public override void Close() { r.Close(); }
    }

    internal static class ApiShop
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(100) };

        internal static JObject Esegui(SqlCommand cmd, string modo)
        {
            var cfg = System.Configuration.ConfigurationManager.Configurazione;
            string url = cfg?["ShopProva:ApiUrl"], chiave = cfg?["ShopProva:ApiChiave"];
            if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(chiave))
                throw new SqlException("Shop di prova: mancano ShopProva:ApiUrl / ShopProva:ApiChiave in shop.json.", 0);

            var richiesta = new JObject
            {
                ["Comando"] = cmd.CommandText,
                ["Modo"] = modo,
                ["Parametri"] = new JArray(cmd.Parameters.Select(p => new JObject
                {
                    ["Nome"] = p.ParameterName,
                    ["Tipo"] = p.SqlDbType.ToString(),
                    ["Dimensione"] = p.Size,
                    ["Direzione"] = p.Direction == ParameterDirection.Output ? "Output"
                                  : p.Direction == ParameterDirection.InputOutput ? "InputOutput" : "Input",
                    ["Valore"] = Testo(p.Value)
                }))
            };

            var msg = new HttpRequestMessage(HttpMethod.Post, url.TrimEnd('/') + "/api/ShopProva/Esegui")
            {
                Content = new StringContent(richiesta.ToString(Formatting.None), Encoding.UTF8, "application/json")
            };
            msg.Headers.Add("X-ShopProva-Chiave", chiave);

            string corpo;
            int stato;
            try
            {
                using (var risp = Http.Send(msg))
                {
                    stato = (int)risp.StatusCode;
                    using (var s = new System.IO.StreamReader(risp.Content.ReadAsStream())) corpo = s.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                throw new SqlException("API shop non raggiungibile: " + ex.Message, 0);
            }

            JObject j;
            try
            {
                using (var jr = new JsonTextReader(new System.IO.StringReader(corpo)) { DateParseHandling = DateParseHandling.None, FloatParseHandling = FloatParseHandling.Decimal })
                    j = JObject.Load(jr);
            }
            catch
            {
                throw new SqlException("Risposta non valida dall'API shop (HTTP " + stato + "): " + (corpo.Length > 300 ? corpo.Substring(0, 300) : corpo), 0);
            }
            if ((string)j["Esito"] != "OK")
                throw new SqlException("API shop: " + (string)j["Errore"], j.Value<int?>("Numero") ?? 0);

            // parametri di uscita, convertiti nel tipo del parametro (es. (int)iRetVal.Value)
            if (j["Uscita"] is JObject uscita)
                foreach (var p in cmd.Parameters.Where(p => p.Direction != ParameterDirection.Input))
                {
                    var t = uscita.Properties().FirstOrDefault(x => string.Equals(x.Name, p.ParameterName, StringComparison.OrdinalIgnoreCase));
                    if (t != null) p.Value = Valore(t.Value, TipoClr(p.SqlDbType));
                }
            return j;
        }

        // valore di un parametro in ingresso: testo invariante (l'API lo converte nel tipo SQL)
        private static string Testo(object v)
        {
            if (v == null || v is DBNull) return null;
            if (v is DateTime d) return d.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture);
            if (v is bool b) return b ? "True" : "False";
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        private static Type TipoClr(SqlDbType t)
        {
            switch (t)
            {
                case SqlDbType.Int: return typeof(int);
                case SqlDbType.BigInt: return typeof(long);
                case SqlDbType.SmallInt: return typeof(short);
                case SqlDbType.TinyInt: return typeof(byte);
                case SqlDbType.Money: case SqlDbType.SmallMoney: case SqlDbType.Decimal: return typeof(decimal);
                case SqlDbType.Float: return typeof(double);
                case SqlDbType.DateTime: case SqlDbType.SmallDateTime: case SqlDbType.Date: case SqlDbType.DateTime2: return typeof(DateTime);
                case SqlDbType.UniqueIdentifier: return typeof(Guid);
                case SqlDbType.Bit: return typeof(bool);
                default: return typeof(string);
            }
        }

        internal static object Valore(JToken t, Type tipo)
        {
            if (t == null || t.Type == JTokenType.Null || t.Type == JTokenType.Undefined) return DBNull.Value;
            if (tipo == null)
            {
                switch (t.Type)
                {
                    case JTokenType.Integer: long l = t.Value<long>(); return l >= int.MinValue && l <= int.MaxValue ? (object)(int)l : l;
                    case JTokenType.Float: return t.Value<decimal>();
                    case JTokenType.Boolean: return t.Value<bool>();
                    default: return t.ToString();
                }
            }
            string s = t.Type == JTokenType.String ? (string)t : t.ToString(Formatting.None);
            if (tipo == typeof(string)) return s;
            if (tipo == typeof(Guid)) return Guid.Parse(s);
            if (tipo == typeof(DateTime)) return DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            if (tipo == typeof(DateTimeOffset)) return DateTimeOffset.Parse(s, CultureInfo.InvariantCulture);
            if (tipo == typeof(TimeSpan)) return TimeSpan.Parse(s, CultureInfo.InvariantCulture);
            if (tipo == typeof(byte[])) return Convert.FromBase64String(s);
            if (tipo == typeof(bool)) return s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
            return Convert.ChangeType(s, tipo, CultureInfo.InvariantCulture);
        }

        // tabelle del risultato con le colonne nel loro tipo (Int32, Decimal, String...)
        internal static DataTable[] Tabelle(JObject j)
        {
            var elenco = new List<DataTable>();
            foreach (var jt in (j["Tabelle"] as JArray) ?? new JArray())
            {
                var dt = new DataTable();
                var tipi = new List<Type>();
                foreach (var c in (jt["Colonne"] as JArray) ?? new JArray())
                {
                    var tipo = Type.GetType((string)c["Tipo"] ?? "System.String") ?? typeof(string);
                    string nome = (string)c["Nome"];
                    if (dt.Columns.Contains(nome)) nome = nome + (dt.Columns.Count + 1);
                    dt.Columns.Add(nome, tipo);
                    tipi.Add(tipo);
                }
                foreach (var riga in (jt["Righe"] as JArray) ?? new JArray())
                {
                    var valori = new object[tipi.Count];
                    var a = (JArray)riga;
                    for (int i = 0; i < tipi.Count; i++) valori[i] = Valore(i < a.Count ? a[i] : null, tipi[i]);
                    dt.Rows.Add(valori);
                }
                elenco.Add(dt);
            }
            if (elenco.Count == 0) elenco.Add(new DataTable());   // nessun risultato: Read() restituisce false
            return elenco.ToArray();
        }
    }
}
