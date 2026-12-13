#nullable disable
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Web;
using System.Web.UI.WebControls;

namespace System.Web.UI
{
    public sealed class ClientScriptManager
    {
        internal readonly List<KeyValuePair<string, string>> Blocchi = new List<KeyValuePair<string, string>>();
        internal readonly List<KeyValuePair<string, string>> Avvio = new List<KeyValuePair<string, string>>();
        internal readonly List<KeyValuePair<string, string>> Nascosti = new List<KeyValuePair<string, string>>();

        private static string Tag(string script, bool conTag)
        {
            return conTag ? "\r\n<script type=\"text/javascript\">\r\n//<![CDATA[\r\n" + script + "//]]>\r\n</script>\r\n" : script;
        }
        private static void Aggiungi(List<KeyValuePair<string, string>> l, string chiave, string valore)
        {
            if (!l.Any(x => x.Key == chiave)) l.Add(new KeyValuePair<string, string>(chiave, valore));
        }
        public void RegisterStartupScript(Type tipo, string chiave, string script, bool addScriptTags) { Aggiungi(Avvio, tipo.FullName + "|" + chiave, Tag(script, addScriptTags)); }
        public void RegisterStartupScript(Type tipo, string chiave, string script) { RegisterStartupScript(tipo, chiave, script, false); }
        public void RegisterClientScriptBlock(Type tipo, string chiave, string script, bool addScriptTags) { Aggiungi(Blocchi, tipo.FullName + "|" + chiave, Tag(script, addScriptTags)); }
        public void RegisterClientScriptBlock(Type tipo, string chiave, string script) { RegisterClientScriptBlock(tipo, chiave, script, false); }
        public void RegisterHiddenField(string nome, string valore) { Aggiungi(Nascosti, nome, valore ?? ""); }
        public bool IsStartupScriptRegistered(Type tipo, string chiave) { return Avvio.Any(x => x.Key == tipo.FullName + "|" + chiave); }
        public bool IsClientScriptBlockRegistered(Type tipo, string chiave) { return Blocchi.Any(x => x.Key == tipo.FullName + "|" + chiave); }
    }

    // Base comune di Page e MasterPage: le proprietà che il codice delle pagine usa (Session, Request...)
    public abstract class TemplateControl
    {
        // Page.Page (la pagina stessa) e Master.Page (la pagina di contenuto), come Control.Page di WebForms
        private Page pagina;
        public Page Page { get { return (this as Page) ?? pagina; } internal set { pagina = value; } }
        public HttpContext Context { get { return HttpContext.Current; } }
        public HttpRequest Request { get { return Context.Request; } }
        public HttpResponse Response { get { return Context.Response; } }
        public HttpSessionState Session { get { return Context.Session; } }
        public HttpServerUtility Server { get { return Context.Server; } }

        // AutoEventWireup: Page_Init, Page_Load, Page_PreRender dichiarati nella classe
        internal void ChiamaEvento(string nome)
        {
            var m = GetType().GetMethod(nome, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(object), typeof(EventArgs) }, null);
            if (m == null) return;
            try { m.Invoke(this, new object[] { this, EventArgs.Empty }); }
            catch (TargetInvocationException tie) when (tie.InnerException != null) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(tie.InnerException).Throw(); }
        }
        protected virtual void OnInit(EventArgs e) { ChiamaEvento("Page_Init"); }
        protected virtual void OnLoad(EventArgs e) { ChiamaEvento("Page_Load"); }
        protected virtual void OnPreRender(EventArgs e) { ChiamaEvento("Page_PreRender"); }
        internal void FaiInit() { OnInit(EventArgs.Empty); }
        internal void FaiLoad() { OnLoad(EventArgs.Empty); }
        internal void FaiPreRender() { OnPreRender(EventArgs.Empty); }

        // generato da strumenti/aspx2cs.mjs: controlli del markup
        protected virtual void __InitControls() { }
        internal void InizializzaControlli() { __InitControls(); }
    }

    public class MasterPage : TemplateControl
    {
        public MasterPage Master { get { return null; } }
        protected internal virtual void __RenderMaster(HtmlTextWriter __w) { }
        protected void __RenderPlaceholder(string id, HtmlTextWriter __w) { Page.__RenderPlaceholder(id, __w); }
        protected void __FormBegin(HtmlTextWriter __w, string id) { Page.__FormBegin(__w, id); }
        protected void __FormEnd(HtmlTextWriter __w) { Page.__FormEnd(__w); }
        protected void __Register(Control c, Control parent) { Page.__RegisterControl(c, parent, "", "ctl00$"); }
    }

    public class Page : TemplateControl
    {
        public MasterPage Master { get; private set; }
        public string Title { get; set; } = "";
        public bool IsPostBack { get; internal set; }
        public ClientScriptManager ClientScript { get; } = new ClientScriptManager();

        // generato: tipo della master (null = pagina senza master) e prefissi del ContentPlaceHolder
        protected virtual Type __MasterType { get { return null; } }
        protected internal virtual void __RenderPlaceholder(string id, HtmlTextWriter __w) { }
        protected virtual void __RenderPage(HtmlTextWriter __w) { }

        internal readonly List<Control> Controlli = new List<Control>();
        private readonly HashSet<string> renderizzati = new HashSet<string>();
        private HashSet<string> renderizzatiPrima = new HashSet<string>();
        private readonly List<Action> eventiCambio = new List<Action>();
        internal Func<string, string> Protezione, Rimozione;
        internal string NomeFile = "";

        protected void __Register(Control c, Control parent, string placeholder)
        {
            __RegisterControl(c, parent, placeholder + "_", "ctl00$" + placeholder + "$");
        }
        internal void __RegisterControl(Control c, Control parent, string prefissoClient, string prefissoUnique)
        {
            c.Page = this;
            c.Parent = parent;
            c.PrefissoClient = prefissoClient;
            c.PrefissoUnique = prefissoUnique;
            Controlli.Add(c);
        }
        internal void RegistraRenderizzato(Control c) { renderizzati.Add(c.UniqueID); }
        internal void AccodaEvento(Action a) { eventiCambio.Add(a); }

        protected virtual void Render(HtmlTextWriter writer)
        {
            if (Master != null) Master.__RenderMaster(writer);
            else __RenderPage(writer);
        }

        // ===== ciclo di vita, come WebForms: Init, (stato + dati inviati), Load, eventi, PreRender, Render =====
        internal string Esegui()
        {
            var form = Request.Form;
            IsPostBack = Request.HttpMethod == "POST" && (form["__SHOPSTATE"] != null || form["__EVENTTARGET"] != null);

            var tipoMaster = __MasterType;
            if (tipoMaster != null)
            {
                Master = (MasterPage)Activator.CreateInstance(tipoMaster);
                Master.Page = this;
                Master.InizializzaControlli();
            }
            InizializzaControlli();

            if (Master != null) Master.FaiInit();
            FaiInit();

            if (IsPostBack)
            {
                CaricaStato(form["__SHOPSTATE"]);
                foreach (var c in Controlli)
                    if (renderizzatiPrima.Contains(c.UniqueID)) c.CaricaPost(form);
            }

            FaiLoad();
            if (Master != null) Master.FaiLoad();

            if (IsPostBack)
            {
                foreach (var a in eventiCambio) a();
                string target = form["__EVENTTARGET"];
                var pulsante = Controlli.OfType<WebControls.PulsanteBase>().FirstOrDefault(p =>
                    renderizzatiPrima.Contains(p.UniqueID) && p.Enabled &&
                    (form[p.UniqueID] != null || (!string.IsNullOrEmpty(target) && target == p.UniqueID)));
                if (pulsante != null) pulsante.Scatena();
            }

            FaiPreRender();
            if (Master != null) Master.FaiPreRender();

            var sw = new StringWriter();
            Render(new HtmlTextWriter(sw));
            return sw.ToString();
        }

        // ===== modulo principale (form runat="server") =====
        internal void __FormBegin(HtmlTextWriter w, string id)
        {
            string azione = UrlPuliti.Pulisci(NomeFile) + (Request.Url.Query ?? ""); // SHOP PROVA: indirizzi puliti (Compat/UrlPuliti.cs)
            w.Write("<form method=\"post\" action=\"" + HttpUtility.HtmlAttributeEncode(azione) + "\" id=\"" + id + "\">\r\n");
            w.Write("<div class=\"aspNetHidden\">\r\n<input type=\"hidden\" name=\"__EVENTTARGET\" id=\"__EVENTTARGET\" value=\"\" />\r\n<input type=\"hidden\" name=\"__EVENTARGUMENT\" id=\"__EVENTARGUMENT\" value=\"\" />\r\n</div>\r\n");
            w.Write("\r\n<script type=\"text/javascript\">\r\n//<![CDATA[\r\nvar theForm = document.forms['" + id + "'];\r\nif (!theForm) {\r\n    theForm = document." + id + ";\r\n}\r\n"
                + "function __doPostBack(eventTarget, eventArgument) {\r\n    if (!theForm.onsubmit || (theForm.onsubmit() != false)) {\r\n        theForm.__EVENTTARGET.value = eventTarget;\r\n        theForm.__EVENTARGUMENT.value = eventArgument;\r\n        theForm.submit();\r\n    }\r\n}\r\n"
                // pulsanti con PostBackUrl verso lo shop attuale (PDA.aspx): solo i campi della pagina, senza lo stato
                + "function __shopPostTo(btn, url) {\r\n    var f = btn.form || theForm, az = f.action, nn = ['__EVENTTARGET','__EVENTARGUMENT','__SHOPSTATE'];\r\n    for (var i = 0; i < nn.length; i++) { if (f[nn[i]]) f[nn[i]].disabled = true; }\r\n    f.action = url;\r\n    window.setTimeout(function () { f.action = az; for (var i = 0; i < nn.length; i++) { if (f[nn[i]]) f[nn[i]].disabled = false; } }, 0);\r\n}\r\n//]]>\r\n</script>\r\n");
            foreach (var b in ClientScript.Blocchi) w.Write(b.Value);
        }

        internal void __FormEnd(HtmlTextWriter w)
        {
            w.Write("\r\n<div class=\"aspNetHidden\">\r\n");
            foreach (var h in ClientScript.Nascosti)
                w.Write("<input type=\"hidden\" name=\"" + HttpUtility.HtmlAttributeEncode(h.Key) + "\" id=\"" + HttpUtility.HtmlAttributeEncode(h.Key) + "\" value=\"" + HttpUtility.HtmlAttributeEncode(h.Value) + "\" />\r\n");
            w.Write("<input type=\"hidden\" name=\"__SHOPSTATE\" id=\"__SHOPSTATE\" value=\"" + SalvaStato() + "\" />\r\n</div>");
            foreach (var s in ClientScript.Avvio) w.Write(s.Value);
            w.Write("</form>");
        }

        // ===== ViewState: proprietà dei controlli + controlli mostrati, firmati e cifrati (Data Protection) =====
        private string SalvaStato()
        {
            var stato = new Dictionary<string, Dictionary<string, string>>();
            foreach (var c in Controlli)
            {
                var d = new Dictionary<string, string>();
                c.SalvaStato(d);
                stato[c.UniqueID] = d;
            }
            string json = JsonSerializer.Serialize(new StatoPagina { P = NomeFile, C = stato, R = renderizzati.ToList() });
            return Protezione != null ? Protezione(json) : Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        }

        private void CaricaStato(string valore)
        {
            if (string.IsNullOrEmpty(valore)) return;
            StatoPagina stato;
            try
            {
                string json = Rimozione != null ? Rimozione(valore) : Encoding.UTF8.GetString(Convert.FromBase64String(valore));
                stato = JsonSerializer.Deserialize<StatoPagina>(json);
            } catch (Exception ex)
            {
                // come "Validation of viewstate MAC failed": pagina vecchia (riavvio) o manomessa
                throw new HttpException("Stato della pagina non valido: " + ex.Message);
            }
            if (stato == null || stato.P != NomeFile) return;
            foreach (var c in Controlli)
            {
                Dictionary<string, string> d;
                if (stato.C != null && stato.C.TryGetValue(c.UniqueID, out d)) c.CaricaStato(d);
            }
            renderizzatiPrima = new HashSet<string>(stato.R ?? new List<string>());
        }

        private sealed class StatoPagina
        {
            public string P { get; set; }
            public Dictionary<string, Dictionary<string, string>> C { get; set; }
            public List<string> R { get; set; }
        }
    }
}

namespace System.Web
{
    public class HttpException : Exception
    {
        public HttpException(string messaggio) : base(messaggio) { }
        public HttpException(int codice, string messaggio) : base(messaggio) { }
    }
}

namespace System.Web.Services
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class WebMethodAttribute : Attribute
    {
        public bool EnableSession { get; set; }
    }
}

namespace System.Web.Script.Services
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ScriptMethodAttribute : Attribute
    {
        public bool UseHttpGet { get; set; }
    }
}

namespace System.Web.Script.Serialization
{
    // JavaScriptSerializer di .NET Framework, fatto con Newtonsoft.Json
    public class JavaScriptSerializer
    {
        public int MaxJsonLength { get; set; } = int.MaxValue;
        public int RecursionLimit { get; set; } = 100;
        public string Serialize(object o) { return Newtonsoft.Json.JsonConvert.SerializeObject(o); }
        public T Deserialize<T>(string s) { return Newtonsoft.Json.JsonConvert.DeserializeObject<T>(s); }
        public object Deserialize(string s, Type t) { return Newtonsoft.Json.JsonConvert.DeserializeObject(s, t); }
        public object DeserializeObject(string s)
        {
            return ConvertiToken(Newtonsoft.Json.Linq.JToken.Parse(s));
        }
        private static object ConvertiToken(Newtonsoft.Json.Linq.JToken t)
        {
            switch (t.Type)
            {
                case Newtonsoft.Json.Linq.JTokenType.Object:
                    var d = new Dictionary<string, object>();
                    foreach (var p in ((Newtonsoft.Json.Linq.JObject)t).Properties()) d[p.Name] = ConvertiToken(p.Value);
                    return d;
                case Newtonsoft.Json.Linq.JTokenType.Array:
                    return t.Select(ConvertiToken).ToArray();
                default:
                    return ((Newtonsoft.Json.Linq.JValue)t).Value;
            }
        }
    }
}

namespace System.Web.Configuration
{
    public sealed class SessionStateSection
    {
        public string CookieName { get; set; }
        public TimeSpan Timeout { get; set; }
    }

    public static class WebConfigurationManager
    {
        public static object GetSection(string nome)
        {
            if (nome == "system.web/sessionState")
                return new SessionStateSection { CookieName = ArchivioSessioni.NomeCookie, Timeout = TimeSpan.FromMinutes(ArchivioSessioni.TimeoutMinuti) };
            return null;
        }
        public static NameValueCollection AppSettings { get { return System.Configuration.ConfigurationManager.AppSettings; } }
    }
}

namespace System.Configuration
{
    public sealed class ConnectionStringSettings
    {
        public string Name { get; set; }
        public string ConnectionString { get; set; }
        public string ProviderName { get; set; }
    }

    public sealed class ConnectionStringSettingsCollection
    {
        private readonly Func<string, string> leggi;
        internal ConnectionStringSettingsCollection(Func<string, string> leggi) { this.leggi = leggi; }
        // una stringa mancante non deve far fallire l'avvio (i campi statici la leggono subito): resta vuota
        public ConnectionStringSettings this[string nome] { get { return new ConnectionStringSettings { Name = nome, ConnectionString = leggi(nome) ?? "" }; } }
    }

    // Web.config -> configurazione di ASP.NET Core: sezioni "AppSettings" e "ConnectionStrings"
    public static class ConfigurationManager
    {
        public static Microsoft.Extensions.Configuration.IConfiguration Configurazione;
        public static NameValueCollection AppSettings
        {
            get
            {
                var n = new NameValueCollection();
                if (Configurazione != null)
                    foreach (var s in Configurazione.GetSection("AppSettings").GetChildren())
                        n[s.Key] = s.Value;
                return n;
            }
        }
        public static ConnectionStringSettingsCollection ConnectionStrings
        {
            get { return new ConnectionStringSettingsCollection(nome => Configurazione == null ? null : Configurazione["ConnectionStrings:" + nome]); }
        }
    }
}
