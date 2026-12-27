// Shop di prova su www.beactive.it/shop (applicazione IIS /shop del sito BeactiveVIP).
// Stesse pagine, stesse procedure SQL e stesso database (WooowEcomm) dello shop attuale; solo per le prove di silvia.
// Niente connessione al database WooowEcomm: i comandi SQL vanno all'API di api.beactive.it (Compat/SqlClient.cs).
// Unico database aperto da qui: BeactiveVIP della VPS, per la copia delle sessioni (Compat/SessioniDatabase.cs).
// Configurazione riservata (chiave dell'API, password di accesso) in C:\BeactiveVIP-shop\config\shop.json,
// mai nel repository. Vedi shop/LEGGIMI.md.
#nullable disable
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Core = Microsoft.AspNetCore.Http;

// cultura italiana come sul server dello shop attuale (prezzi con la virgola: Split(',') nel markup)
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = new System.Globalization.CultureInfo("it-IT");
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = new System.Globalization.CultureInfo("it-IT");

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables("SHOPPROVA_");
var cartella = builder.Configuration["ShopProva:CartellaConfig"] ?? @"C:\BeactiveVIP-shop\config";
builder.Configuration.AddJsonFile(Path.Combine(cartella, "shop.json"), optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables("SHOPPROVA_"); // le variabili dell'application pool restano prioritarie

var chiavi = builder.Services.AddDataProtection().SetApplicationName("BeactiveShopProva");
if (Directory.Exists(cartella))
{
    chiavi.PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(cartella, "chiavi")));
    if (OperatingSystem.IsWindows()) chiavi.ProtectKeysWithDpapi();
}

var app = builder.Build();
var cfg = app.Configuration;
System.Configuration.ConfigurationManager.Configurazione = cfg;
System.Web.ArchivioSessioni.NomeCookie = cfg["ShopProva:CookieSessione"] ?? "ShopProva_SessionId";
ECommerce.ShopProva.Configurazione = cfg;

// Trace.TraceWarning / TraceInformation del codice dello shop -> file di log nella cartella di configurazione
try
{
    string log = Path.Combine(Directory.Exists(cartella) ? cartella : AppContext.BaseDirectory, "log");
    Directory.CreateDirectory(log);
    Trace.Listeners.Add(new TextWriterTraceListener(Path.Combine(log, "shop-prova-" + DateTime.Now.ToString("yyyyMMdd") + ".log")));
    Trace.AutoFlush = true;
} catch { }

var protezione = app.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("ShopProva.StatoPagina");

// non indicizzabile, mai in cache
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
    // senza tracciamento: nessuno script, pixel o iframe esterno (Google Analytics/Tag Manager, OpenAI Ads, sostariffe...)
    if (!ECommerce.ShopProva.Tracciamento)
        ctx.Response.Headers["Content-Security-Policy"] = "default-src 'self'; script-src 'self' 'unsafe-inline' 'unsafe-eval'; "
            + "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' data: https://fonts.gstatic.com; "
            + "img-src 'self' data: https://www.beactive.it https://beactive.it; connect-src 'self'; frame-src 'none'; "
            + "form-action 'self' https://shop.beactive.it; base-uri 'self'";
    await next();
});

// Accesso solo con utente e password (ShopProva:Utente / ShopProva:Password in shop.json). Senza: shop chiuso.
// ShopProva:SenzaPassword = true apre lo shop a tutti (resta noindex: X-Robots-Tag qui sopra e Disallow: /shop/ nel robots.txt del sito).
// shop.json si rilegge da solo: la modifica vale subito, senza riavviare.
app.Use(async (ctx, next) =>
{
    if (string.Equals(cfg["ShopProva:SenzaPassword"], "true", StringComparison.OrdinalIgnoreCase))
    {
        await next();
        return;
    }
    string utente = cfg["ShopProva:Utente"], password = cfg["ShopProva:Password"];
    if (string.IsNullOrEmpty(utente) || string.IsNullOrEmpty(password) || password.Length < 10)
    {
        ctx.Response.StatusCode = 503;
        ctx.Response.ContentType = "text/plain; charset=utf-8";
        await ctx.Response.WriteAsync("Shop di prova non configurato: manca ShopProva:Utente/Password (almeno 10 caratteri) in shop.json.");
        return;
    }
    string auth = ctx.Request.Headers.Authorization.ToString();
    bool ok = false;
    if (auth.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
    {
        try
        {
            string dec = Encoding.UTF8.GetString(Convert.FromBase64String(auth.Substring(6).Trim()));
            int i = dec.IndexOf(':');
            if (i > 0)
                ok = CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(dec.Substring(0, i)), Encoding.UTF8.GetBytes(utente))
                   & CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(dec.Substring(i + 1)), Encoding.UTF8.GetBytes(password));
        } catch { }
    }
    if (!ok)
    {
        ctx.Response.StatusCode = 401;
        ctx.Response.Headers.WWWAuthenticate = "Basic realm=\"Shop di prova\", charset=\"UTF-8\"";
        return;
    }
    await next();
});

app.UseStaticFiles();
app.UseRouting(); // dopo i file statici: Scripts/jquery-3.3.1.min.js non deve finire nelle rotte delle pagine

// ===== pagine: indirizzi puliti (Compat/UrlPuliti.cs) =====
//   /shop/ = Shop_Plus, /shop/conferma = Shop_Plus_Ok, /shop/errore = Error
var pagine = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
{
    ["Shop_Plus"] = typeof(ECommerce.Shop_Plus),
    ["Shop_Plus_Ok"] = typeof(ECommerce.Shop_Plus_Ok),
    ["Error"] = typeof(ECommerce.Error),
};
foreach (var p in pagine)
{
    var tipo = p.Value;
    string nome = p.Key + ".aspx";
    string pulito = System.Web.UrlPuliti.Pagine[p.Key];
    app.MapMethods("/" + pulito, new[] { "GET", "POST", "HEAD" }, ctx =>
    {
        // www.beactive.it/shop senza la barra finale: i link relativi ("./", "conferma") vanno risolti dentro /shop/
        if (pulito.Length == 0 && ctx.Request.PathBase.HasValue && !(ctx.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpRequestFeature>()?.RawTarget ?? "/").Split('?')[0].EndsWith("/"))
        {
            ctx.Response.Redirect(ctx.Request.PathBase.Value + "/" + ctx.Request.QueryString.Value);
            return Task.CompletedTask;
        }
        return EseguiPagina(ctx, tipo, nome);
    });
    // vecchi nomi (Shop_Plus.aspx, Shop_Plus...): GET rimanda all'indirizzo pulito, un POST arrivato lì viene servito
    foreach (var vecchio in new[] { "/" + nome, "/" + p.Key })
    {
        app.MapMethods(vecchio, new[] { "GET", "HEAD" }, ctx =>
        {
            ctx.Response.StatusCode = 301;
            ctx.Response.Headers.Location = (ctx.Request.PathBase.HasValue ? ctx.Request.PathBase.Value : "") + "/" + pulito + ctx.Request.QueryString.Value;
            return Task.CompletedTask;
        });
        app.MapPost(vecchio, ctx => EseguiPagina(ctx, tipo, nome));
    }
}

// ===== chiamate AJAX [WebMethod] (Shop_Plus.aspx/API_..., ApiCopertura.aspx/API_..., Shop.aspx/API_...) =====
var servizi = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
{
    ["Shop_Plus"] = typeof(ECommerce.Shop_Plus),
    ["ApiCopertura"] = typeof(ECommerce.ApiCopertura),
    ["Shop"] = typeof(ECommerce.Shop),
};
app.MapPost("/{pagina}.aspx/{metodo}", (Core.HttpContext ctx, string pagina, string metodo) => EseguiMetodo(ctx, pagina, metodo));

app.Run();

async Task<NameValueCollection> LeggiForm(Core.HttpContext core)
{
    var form = new NameValueCollection();
    if (core.Request.HasFormContentType)
    {
        var f = await core.Request.ReadFormAsync();
        foreach (var kv in f)
            foreach (var v in kv.Value) form.Add(kv.Key, v);
    }
    return form;
}

async Task EseguiPagina(Core.HttpContext core, Type tipo, string nomeFile)
{
    var form = await LeggiForm(core);
    var sessione = System.Web.ArchivioSessioni.Ottieni(core);
    await sessione.Blocco.WaitAsync(); // come ASP.NET: una richiesta alla volta per sessione
    try
    {
        var ctx = new System.Web.HttpContext(core, form, sessione);
        System.Web.HttpContext.Current = ctx;
        var pagina = (System.Web.UI.Page)Activator.CreateInstance(tipo);
        pagina.NomeFile = nomeFile;
        pagina.Protezione = s => protezione.Protect(s);
        pagina.Rimozione = s => protezione.Unprotect(s);
        string html = null;
        try
        {
            html = pagina.Esegui();
        } catch (Exception ex) when (Interna(ex) is System.Web.FineRispostaException)
        {
        } catch (Exception ex)
        {
            ex = Interna(ex);
            Trace.TraceError("Errore in " + nomeFile + ": " + ex);
            // come <customErrors mode="RemoteOnly" defaultRedirect="~/Error.aspx" />
            if (ctx.Request.IsLocal && cfg["ShopProva:ErroriDettagliati"] == "true")
            {
                core.Response.StatusCode = 500;
                core.Response.ContentType = "text/plain; charset=utf-8";
                await core.Response.WriteAsync(ex.ToString());
                return;
            }
            if (tipo == typeof(ECommerce.Error)) { core.Response.StatusCode = 500; await core.Response.WriteAsync("Errore"); return; }
            ctx.Response.RedirectLocation = "errore?aspxerrorpath=" + Uri.EscapeDataString(ctx.Request.Path);
        }
        ctx.Response.ScriviCookie();
        if (ctx.Response.RedirectLocation != null)
        {
            core.Response.StatusCode = 302;
            ctx.Response.RedirectLocation = System.Web.UrlPuliti.Pulisci(ctx.Response.RedirectLocation);
            core.Response.Headers.Location = ctx.Response.RedirectLocation;
            core.Response.ContentType = "text/html; charset=utf-8";
            await core.Response.WriteAsync("<html><head><title>Object moved</title></head><body>\r\n<h2>Object moved to <a href=\"" + System.Web.HttpUtility.HtmlAttributeEncode(ctx.Response.RedirectLocation) + "\">here</a>.</h2>\r\n</body></html>\r\n");
            return;
        }
        if (ctx.Response.SuppressContent || core.Request.Method == "HEAD") return;
        if (string.IsNullOrEmpty(core.Response.ContentType)) core.Response.ContentType = "text/html; charset=utf-8";
        if (string.IsNullOrEmpty(core.Response.Headers.CacheControl)) core.Response.Headers.CacheControl = "private";
        await core.Response.WriteAsync(System.Web.UrlPuliti.PulisciHtml(ctx.Response.Corpo.ToString() + (html ?? "")));
    } finally
    {
        System.Web.HttpContext.Current = null;
        System.Web.ArchivioSessioni.Salva(sessione); // copia nel database, sopravvive a riavvii e pubblicazioni
        sessione.Blocco.Release();
    }
}

async Task EseguiMetodo(Core.HttpContext core, string pagina, string metodo)
{
    Type tipo;
    MethodInfo m = null;
    if (servizi.TryGetValue(pagina, out tipo))
        m = tipo.GetMethod(metodo, BindingFlags.Public | BindingFlags.Static | BindingFlags.IgnoreCase);
    if (m == null || m.GetCustomAttribute<System.Web.Services.WebMethodAttribute>() == null)
    {
        core.Response.StatusCode = 404;
        return;
    }
    string corpo;
    using (var r = new StreamReader(core.Request.Body, Encoding.UTF8)) corpo = await r.ReadToEndAsync();
    // ApiCopertura.aspx ha EnableSessionState="False": niente sessione e niente attesa sul blocco
    bool conSessione = !string.Equals(pagina, "ApiCopertura", StringComparison.OrdinalIgnoreCase);
    var sessione = conSessione ? System.Web.ArchivioSessioni.Ottieni(core) : null;
    if (sessione != null) await sessione.Blocco.WaitAsync();
    try
    {
        var ctx = new System.Web.HttpContext(core, new NameValueCollection(), sessione);
        System.Web.HttpContext.Current = ctx;
        var dati = string.IsNullOrWhiteSpace(corpo) ? new JObject() : JObject.Parse(corpo);
        var argomenti = m.GetParameters().Select(p =>
        {
            var t = dati.Properties().FirstOrDefault(x => string.Equals(x.Name, p.Name, StringComparison.OrdinalIgnoreCase))?.Value;
            return t == null || t.Type == JTokenType.Null ? (p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null) : t.ToObject(p.ParameterType);
        }).ToArray();
        object risultato;
        try
        {
            risultato = m.Invoke(null, argomenti);
        } catch (TargetInvocationException tie)
        {
            throw tie.InnerException ?? tie;
        }
        ctx.Response.ScriviCookie();
        core.Response.ContentType = "application/json; charset=utf-8";
        core.Response.Headers.CacheControl = "private, max-age=0";
        await core.Response.WriteAsync(JsonConvert.SerializeObject(new { d = risultato }));
    } catch (Exception ex)
    {
        Trace.TraceError("Errore in " + pagina + ".aspx/" + metodo + ": " + ex);
        if (!core.Response.HasStarted)
        {
            core.Response.StatusCode = 500;
            core.Response.ContentType = "application/json; charset=utf-8";
            core.Response.Headers["jsonerror"] = "true";
            await core.Response.WriteAsync(JsonConvert.SerializeObject(new { Message = "Si è verificato un errore durante l'elaborazione della richiesta.", StackTrace = "", ExceptionType = "" }));
        }
    } finally
    {
        System.Web.HttpContext.Current = null;
        if (sessione != null)
        {
            System.Web.ArchivioSessioni.Salva(sessione);
            sessione.Blocco.Release();
        }
    }
}

static Exception Interna(Exception ex)
{
    while (ex is TargetInvocationException && ex.InnerException != null) ex = ex.InnerException;
    return ex;
}
