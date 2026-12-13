// Strato di compatibilità: le classi di System.Web usate dal codice dello shop (ASP.NET WebForms, .NET Framework)
// rifatte sopra ASP.NET Core, così Shop_Plus.aspx.cs, inc_utility.cs ecc. restano quasi identici all'originale.
// Solo quello che lo shop usa davvero: non è un'implementazione completa di System.Web.
#nullable disable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections;
using System.Collections.Specialized;
using System.Text;
using Core = Microsoft.AspNetCore.Http;

namespace System.Web
{
    public sealed class HttpContext
    {
        private static readonly AsyncLocal<HttpContext> corrente = new AsyncLocal<HttpContext>();
        public static HttpContext Current { get { return corrente.Value; } set { corrente.Value = value; } }

        public Core.HttpContext Core { get; }
        public HttpRequest Request { get; }
        public HttpResponse Response { get; }
        public HttpSessionState Session { get; internal set; }
        public HttpServerUtility Server { get; }
        public HttpApplication ApplicationInstance { get; }
        public IDictionary Items { get; } = new Hashtable();
        public Exception Error { get; internal set; }

        public HttpContext(Core.HttpContext core, NameValueCollection form, HttpSessionState session)
        {
            Core = core;
            Request = new HttpRequest(core, form);
            Response = new HttpResponse(core);
            Session = session;
            Server = new HttpServerUtility(this);
            ApplicationInstance = new HttpApplication();
        }
    }

    public class HttpApplication
    {
        public bool RichiestaCompletata { get; private set; }
        public void CompleteRequest() { RichiestaCompletata = true; }
    }

    public sealed class HttpServerUtility
    {
        private readonly HttpContext ctx;
        internal HttpServerUtility(HttpContext ctx) { this.ctx = ctx; }
        public Exception GetLastError() { return ctx.Error; }
        public void ClearError() { ctx.Error = null; }
        public string UrlEncode(string s) { return HttpUtility.UrlEncode(s); }
        public string UrlDecode(string s) { return HttpUtility.UrlDecode(s); }
        public string HtmlEncode(string s) { return HttpUtility.HtmlEncode(s); }
        public string HtmlDecode(string s) { return HttpUtility.HtmlDecode(s); }
        public string MapPath(string percorso)
        {
            string p = (percorso ?? "").Replace("~/", "").TrimStart('/');
            return Path.Combine(AppContext.BaseDirectory, "wwwroot", p.Replace('/', Path.DirectorySeparatorChar));
        }
    }

    public enum HttpCacheability { NoCache = 1, Private, Server, ServerAndNoCache = 3, Public, ServerAndPrivate }
    public enum SameSiteMode { None = 0, Lax = 1, Strict = 2, Unspecified = -1 }

    public sealed class HttpBrowserCapabilities
    {
        private readonly string ua;
        internal HttpBrowserCapabilities(string ua) { this.ua = ua ?? ""; }
        // ASP.NET usava i file .browser; qui la stessa idea con le parole chiave più comuni
        public bool IsMobileDevice
        {
            get
            {
                return System.Text.RegularExpressions.Regex.IsMatch(ua,
                    "Mobi|Android|iPhone|iPod|iPad|Windows Phone|BlackBerry|Opera Mini|IEMobile|webOS",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }
        }
        public string Browser { get { return ua.Contains("Edg/") ? "Edge" : ua.Contains("Chrome") ? "Chrome" : ua.Contains("Firefox") ? "Firefox" : ua.Contains("Safari") ? "Safari" : "Unknown"; } }
        public string Platform { get { return ua.Contains("Windows") ? "WinNT" : ua.Contains("Android") ? "Android" : ua.Contains("iPhone") || ua.Contains("iPad") ? "iOS" : ua.Contains("Mac OS") ? "MacOSX" : "Unknown"; } }
        public string Type { get { return Browser; } }
        public string Version { get { return "0.0"; } }
    }

    public sealed class HttpRequest
    {
        private readonly Core.HttpContext core;
        public NameValueCollection QueryString { get; }
        public NameValueCollection Form { get; }
        public NameValueCollection Headers { get; }
        public NameValueCollection ServerVariables { get; }
        public HttpCookieCollection Cookies { get; }
        public HttpBrowserCapabilities Browser { get; }

        internal HttpRequest(Core.HttpContext core, NameValueCollection form)
        {
            this.core = core;
            QueryString = new NameValueCollection();
            foreach (var q in core.Request.Query)
                foreach (var v in q.Value) QueryString.Add(q.Key, v);
            Form = form ?? new NameValueCollection();
            Headers = new NameValueCollection();
            foreach (var h in core.Request.Headers)
                Headers.Add(h.Key, h.Value.ToString());
            Cookies = new HttpCookieCollection();
            foreach (var c in core.Request.Cookies)
                if (Cookies[c.Key] == null) Cookies.Add(HttpCookie.DaValore(c.Key, c.Value));
            Browser = new HttpBrowserCapabilities(UserAgent);

            ServerVariables = new NameValueCollection();
            ServerVariables["REMOTE_ADDR"] = core.Connection.RemoteIpAddress != null ? core.Connection.RemoteIpAddress.ToString() : "";
            ServerVariables["REMOTE_HOST"] = ServerVariables["REMOTE_ADDR"];
            ServerVariables["REQUEST_METHOD"] = core.Request.Method;
            ServerVariables["SERVER_NAME"] = core.Request.Host.Host;
            ServerVariables["HTTPS"] = core.Request.IsHttps ? "on" : "off";
            ServerVariables["URL"] = core.Request.PathBase + core.Request.Path;
            ServerVariables["PATH_INFO"] = core.Request.PathBase + core.Request.Path;
            ServerVariables["QUERY_STRING"] = core.Request.QueryString.HasValue ? core.Request.QueryString.Value.TrimStart('?') : "";
            foreach (var h in core.Request.Headers)
                ServerVariables["HTTP_" + h.Key.ToUpperInvariant().Replace('-', '_')] = h.Value.ToString();
        }

        // come ASP.NET: QueryString, poi Form, Cookies, ServerVariables
        public string this[string chiave]
        {
            get
            {
                string v = QueryString[chiave];
                if (v != null) return v;
                v = Form[chiave];
                if (v != null) return v;
                var c = Cookies[chiave];
                if (c != null) return c.Value;
                return ServerVariables[chiave];
            }
        }

        public NameValueCollection Params
        {
            get
            {
                var p = new NameValueCollection(QueryString);
                p.Add(Form);
                return p;
            }
        }

        public string HttpMethod { get { return core.Request.Method; } }
        public string RequestType { get { return core.Request.Method; } }
        public bool IsSecureConnection { get { return core.Request.IsHttps; } }
        public string UserAgent { get { return core.Request.Headers.UserAgent.ToString(); } }
        public string UserHostAddress { get { return ServerVariables["REMOTE_ADDR"]; } }
        public string ContentType { get { return core.Request.ContentType; } }
        public string ApplicationPath { get { return core.Request.PathBase.HasValue ? core.Request.PathBase.Value : "/"; } }
        public string Path { get { return core.Request.PathBase + core.Request.Path; } }
        public string FilePath { get { return Path; } }
        public string CurrentExecutionFilePath { get { return Path; } }
        public string RawUrl { get { return core.Request.PathBase + core.Request.Path + core.Request.QueryString; } }
        public Uri Url
        {
            get
            {
                var r = core.Request;
                return new Uri(r.Scheme + "://" + r.Host + r.PathBase + r.Path + r.QueryString);
            }
        }
        public Uri UrlReferrer
        {
            get
            {
                string rif = core.Request.Headers.Referer.ToString();
                Uri u;
                return !string.IsNullOrEmpty(rif) && Uri.TryCreate(rif, UriKind.Absolute, out u) ? u : null;
            }
        }
        public bool IsLocal
        {
            get
            {
                var ip = core.Connection.RemoteIpAddress;
                if (ip == null) return true;
                if (System.Net.IPAddress.IsLoopback(ip)) return true;
                return core.Connection.LocalIpAddress != null && ip.Equals(core.Connection.LocalIpAddress);
            }
        }
        public bool IsAuthenticated { get { return core.User != null && core.User.Identity != null && core.User.Identity.IsAuthenticated; } }
    }

    public sealed class HttpCachePolicy
    {
        private readonly Core.HttpResponse r;
        internal HttpCachePolicy(Core.HttpResponse r) { this.r = r; }
        public void SetCacheability(HttpCacheability c)
        {
            r.Headers.CacheControl = c == HttpCacheability.NoCache || c == HttpCacheability.ServerAndNoCache ? "no-cache" : c == HttpCacheability.Public ? "public" : "private";
            if (c == HttpCacheability.NoCache) { r.Headers.Pragma = "no-cache"; r.Headers.Expires = "-1"; }
        }
        public void SetNoStore() { r.Headers.CacheControl = "no-cache, no-store"; }
        public void SetExpires(DateTime d) { r.Headers.Expires = d.ToUniversalTime().ToString("R"); }
    }

    // Response.Redirect(url) e Response.End(): in WebForms interrompono la pagina (ThreadAbortException)
    public sealed class FineRispostaException : Exception
    {
        public FineRispostaException() : base("Thread was being aborted.") { }
    }

    public sealed class HttpResponse
    {
        private readonly Core.HttpContext core;
        internal readonly StringBuilder Corpo = new StringBuilder();
        public HttpCookieCollection Cookies { get; } = new HttpCookieCollection();
        public HttpCachePolicy Cache { get; }
        public bool TrySkipIisCustomErrors { get; set; }
        public bool SuppressContent { get; set; }
        public string RedirectLocation { get; set; }
        public bool IsRequestBeingRedirected { get { return RedirectLocation != null; } }
        public string ContentType { get { return core.Response.ContentType; } set { core.Response.ContentType = value; } }
        public Encoding ContentEncoding { get; set; } = Encoding.UTF8;
        public string Charset { get; set; } = "utf-8";
        public bool BufferOutput { get; set; } = true;

        internal HttpResponse(Core.HttpContext core)
        {
            this.core = core;
            Cache = new HttpCachePolicy(core.Response);
        }

        public int StatusCode { get { return core.Response.StatusCode; } set { core.Response.StatusCode = value; } }
        public string StatusDescription { get; set; }

        public void AddHeader(string nome, string valore) { AppendHeader(nome, valore); }
        public void AppendHeader(string nome, string valore) { Microsoft.AspNetCore.Http.HeaderDictionaryExtensions.Append(core.Response.Headers, nome, valore); }
        public void Write(string s) { Corpo.Append(s); }
        public void Write(object o) { if (o != null) Corpo.Append(o.ToString()); }
        public void Clear() { Corpo.Clear(); }
        public void ClearContent() { Corpo.Clear(); }
        public void End() { throw new FineRispostaException(); }
        public void Flush() { }

        public void Redirect(string url) { Redirect(url, true); }
        public void Redirect(string url, bool endResponse)
        {
            url = UrlPuliti.Pulisci(url); // SHOP PROVA: Shop_Plus_Ok.aspx -> conferma ecc.
            if (url != null && url.StartsWith("~/")) url = (core.Request.PathBase.HasValue ? core.Request.PathBase.Value : "") + url.Substring(1);
            RedirectLocation = url;
            StatusCode = 302;
            if (endResponse) throw new FineRispostaException();
        }

        // cookie scritti alla fine della richiesta (l'ultimo Set con lo stesso nome vince, come in ASP.NET)
        internal void ScriviCookie()
        {
            foreach (HttpCookie c in Cookies.Tutti())
            {
                var o = new Core.CookieOptions
                {
                    Path = string.IsNullOrEmpty(c.Path) ? "/" : c.Path,
                    HttpOnly = c.HttpOnly,
                    Secure = c.Secure,
                    Domain = string.IsNullOrEmpty(c.Domain) ? null : c.Domain,
                    SameSite = c.SameSite == SameSiteMode.Lax ? Core.SameSiteMode.Lax
                             : c.SameSite == SameSiteMode.Strict ? Core.SameSiteMode.Strict
                             : c.SameSite == SameSiteMode.None ? Core.SameSiteMode.None : Core.SameSiteMode.Unspecified,
                };
                if (c.Expires != DateTime.MinValue) o.Expires = new DateTimeOffset(c.Expires);
                core.Response.Cookies.Append(c.Name, c.Value ?? "", o);
            }
        }
    }

    public sealed class HttpCookie
    {
        public string Name { get; set; }
        public string Path { get; set; } = "/";
        public string Domain { get; set; }
        public bool HttpOnly { get; set; }
        public bool Secure { get; set; }
        public SameSiteMode SameSite { get; set; } = SameSiteMode.Lax;
        public DateTime Expires { get; set; }
        public NameValueCollection Values { get; } = new NameValueCollection();
        private string valore;

        public HttpCookie(string nome) { Name = nome; }
        public HttpCookie(string nome, string valore) { Name = nome; Value = valore; }

        // valore semplice oppure sottochiavi a=1&b=2 (come HttpCookie di ASP.NET)
        public string Value
        {
            get
            {
                if (Values.Count == 0) return valore;
                var sb = new StringBuilder();
                foreach (string k in Values.AllKeys)
                {
                    if (sb.Length > 0) sb.Append('&');
                    if (k != null) sb.Append(HttpUtility.UrlEncode(k)).Append('=');
                    sb.Append(HttpUtility.UrlEncode(Values[k]));
                }
                return sb.ToString();
            }
            set
            {
                valore = value;
                Values.Clear();
            }
        }
        public bool HasKeys { get { return Values.Count > 0; } }
        public string this[string chiave] { get { return Values[chiave]; } set { Values[chiave] = value; } }

        internal static HttpCookie DaValore(string nome, string grezzo)
        {
            var c = new HttpCookie(nome);
            c.valore = grezzo;
            if (grezzo != null && grezzo.Contains('='))
            {
                foreach (string parte in grezzo.Split('&'))
                {
                    int i = parte.IndexOf('=');
                    if (i > 0) c.Values.Add(HttpUtility.UrlDecode(parte.Substring(0, i)), HttpUtility.UrlDecode(parte.Substring(i + 1)));
                }
            }
            return c;
        }
    }

    public sealed class HttpCookieCollection
    {
        private readonly List<HttpCookie> lista = new List<HttpCookie>();
        public HttpCookie this[string nome] { get { return lista.LastOrDefault(c => string.Equals(c.Name, nome, StringComparison.OrdinalIgnoreCase)); } }
        public HttpCookie Get(string nome) { return this[nome]; }
        public void Add(HttpCookie c) { lista.Add(c); }
        public void Set(HttpCookie c) { lista.RemoveAll(x => string.Equals(x.Name, c.Name, StringComparison.OrdinalIgnoreCase)); lista.Add(c); }
        public void Remove(string nome) { lista.RemoveAll(x => string.Equals(x.Name, nome, StringComparison.OrdinalIgnoreCase)); }
        public int Count { get { return lista.Count; } }
        public string[] AllKeys { get { return lista.Select(c => c.Name).ToArray(); } }
        internal IEnumerable<HttpCookie> Tutti()
        {
            return lista.GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase).Select(g => g.Last());
        }
    }
}
