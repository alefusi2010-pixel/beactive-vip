using System.Security.Claims;
using System.Threading.RateLimiting;
using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

// Comandi da console, per chi gestisce il server:
//   dotnet BeactiveAdmin.dll utente <nome> [--amministratore]   crea un utente (chiede nome completo e password)
//   dotnet BeactiveAdmin.dll password <nome>                    reimposta la password di un utente
if (args.Length > 0 && args[0] is "utente" or "password")
    return Console_.Esegui(args);

var builder = WebApplication.CreateBuilder(args);

// Configurazione: appsettings.json del programma + admin.json nella cartella di configurazione del server
// (lì sta il token GitHub, fuori dal repository e dalla cartella del programma)
// La cartella si legge DOPO le variabili BEACTIVEADMIN_ dell'application pool (ogni pool ha la sua:
// config-api, config-produzione...), altrimenti vincerebbe quella di appsettings.json, che è dell'anteprima.
// percorso.json: chiave dello shop (Percorso:ChiaveShop) scritta dalla pubblicazione dal secret GitHub SHOP_STATISTICHE_CHIAVE
builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "percorso.json"), optional: true, reloadOnChange: false);
builder.Configuration.AddEnvironmentVariables("BEACTIVEADMIN_");
var cartella = builder.Configuration["Admin:CartellaConfig"] ?? @"C:\BeactiveVIP-admin\config";
builder.Configuration.AddJsonFile(Path.Combine(cartella, "admin.json"), optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables("BEACTIVEADMIN_"); // le variabili del pool restano prioritarie su admin.json
builder.Services.Configure<Opzioni>(builder.Configuration.GetSection("Admin"));
builder.Services.Configure<OpzioniAssistente>(builder.Configuration.GetSection("Assistente"));
builder.Services.Configure<OpzioniIndirizzi>(builder.Configuration.GetSection("Indirizzi"));
builder.Services.Configure<OpzioniPercorso>(builder.Configuration.GetSection("Percorso"));

var chiavi = builder.Services.AddDataProtection()
    .SetApplicationName("BeactiveAdmin")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(cartella, "chiavi")));
if (OperatingSystem.IsWindows()) chiavi.ProtectKeysWithDpapi();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Login";
        o.LogoutPath = "/Logout";
        o.AccessDeniedPath = "/";
        o.Cookie.Name = "beactive_admin";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        // Un utente disattivato o eliminato perde subito l'accesso
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var utenti = ctx.HttpContext.RequestServices.GetRequiredService<ArchivioUtenti>();
            var u = utenti.Trova(ctx.Principal?.Identity?.Name ?? "");
            if (u is not { Attivo: true } || u.Ruolo != ctx.Principal!.FindFirstValue(ClaimTypes.Role))
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync();
            }
        };
    });
// L'accesso vale solo con il login del back office (cookie): l'utente Windows che IIS ricava dalla
// password dell'anteprima (Basic Auth) non deve mai bastare.
var soloLogin = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder(CookieAuthenticationDefaults.AuthenticationScheme)
    .RequireAuthenticatedUser().Build();
builder.Services.AddAuthorizationBuilder()
    .SetDefaultPolicy(soloLogin)
    .SetFallbackPolicy(soloLogin)
    .AddPolicy("Amministratore", p => p.AddAuthenticationSchemes(CookieAuthenticationDefaults.AuthenticationScheme).RequireAuthenticatedUser().RequireRole(Ruoli.Amministratore));

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "x",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    // Assistente del sito: al massimo 20 domande ogni 10 minuti per indirizzo (controllo dei costi)
    o.AddPolicy("assistente", ctx => RateLimitPartition.GetSlidingWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "x",
        _ => new SlidingWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(10), SegmentsPerWindow = 5 }));
    // Visite del sito: un lotto ogni ~10 secondi per scheda aperta e al cambio pagina (l'IP serve solo al limite, non si salva)
    o.AddPolicy("visite", ctx => RateLimitPartition.GetSlidingWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "x",
        _ => new SlidingWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromMinutes(5), SegmentsPerWindow = 5 }));
    // Autocomplete indirizzi della verifica copertura: una richiesta per tasto (con attesa di 220 ms), quindi limite largo
    o.AddPolicy("indirizzi", ctx => RateLimitPartition.GetSlidingWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "x",
        _ => new SlidingWindowRateLimiterOptions { PermitLimit = 240, Window = TimeSpan.FromMinutes(5), SegmentsPerWindow = 5 }));
});

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AllowAnonymousToPage("/Login");
    o.Conventions.AuthorizePage("/Utenti", "Amministratore");
    o.Conventions.AuthorizePage("/Registro", "Amministratore");
    o.Conventions.AuthorizePage("/Percorso", "Amministratore");
    o.Conventions.AuthorizeFolder("/Bea", "Amministratore");
    o.Conventions.AuthorizeFolder("/Visite", "Amministratore");
    o.Conventions.AuthorizeFolder("/BusinessPlan", "Amministratore");
});
// Compressione solo per le pagine Visite (vedi sotto): l'elenco delle visite pesa centinaia di KB
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
builder.Services.AddSingleton<ArchivioUtenti>();
builder.Services.AddSingleton<Registro>();
builder.Services.AddSingleton<Database>();
builder.Services.AddSingleton<ArchivioNews>();
builder.Services.AddSingleton<GeneratoreNews>();
builder.Services.AddHttpClient<GitHub>();
builder.Services.AddHostedService<AvvioNews>();
builder.Services.AddHostedService<PubblicazioneProgrammata>();
builder.Services.AddSingleton<ImportazioneNews>();
builder.Services.AddSingleton<BeaDb>();
builder.Services.AddSingleton<AddestramentoBea>();
builder.Services.AddSingleton<ConversazioniBea>();
builder.Services.AddSingleton<Visite>();
builder.Services.AddSingleton<ArchivioBusinessPlan>();
builder.Services.AddHostedService<PuliziaVisite>();
builder.Services.AddHttpClient<Assistente>();
builder.Services.AddMemoryCache(o => o.SizeLimit = 20_000);
builder.Services.AddHttpClient<Indirizzi>();
builder.Services.AddSingleton<ArchivioShop>();
builder.Services.AddSingleton<ArchivioOrdiniReali>();
builder.Services.AddSingleton<LogIis>();
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = 6 * 1024 * 1024);

var app = builder.Build();

// Lo stesso programma è pubblicato anche come applicazione IIS /api (per gli indirizzi /api/indirizzo/... del sito):
// lì risponde solo agli indirizzi, niente pagine del back office.
// Istanza pubblica del sito di produzione (Admin:SoloPubblico): risponde solo ad assistente, indirizzi e avvio,
// le pagine del back office restano su www.beactive.vip/admin.
app.Use(async (ctx, next) =>
{
    if (ctx.RequestServices.GetRequiredService<IOptions<Opzioni>>().Value.SoloPubblico
        && !ctx.Request.Path.StartsWithSegments("/api/assistente", StringComparison.OrdinalIgnoreCase)
        && !ctx.Request.Path.StartsWithSegments("/api/visite", StringComparison.OrdinalIgnoreCase)
        && !ctx.Request.Path.StartsWithSegments("/api/indirizzo", StringComparison.OrdinalIgnoreCase)
        && !ctx.Request.Path.StartsWithSegments("/indirizzo", StringComparison.OrdinalIgnoreCase)
        && !ctx.Request.Path.StartsWithSegments("/avvio", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next();
});

app.Use(async (ctx, next) =>
{
    if (ctx.Request.PathBase.Equals("/api", StringComparison.OrdinalIgnoreCase)
        && !ctx.Request.Path.StartsWithSegments("/indirizzo", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next();
});

app.Use(async (ctx, next) =>
{
    var opz = ctx.RequestServices.GetRequiredService<IOptions<Opzioni>>().Value;
    if (opz.ForzaHttps && !ctx.Request.IsHttps && !ctx.Request.Host.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
        && !ctx.Request.Path.StartsWithSegments("/api/assistente") && !ctx.Request.Path.StartsWithSegments("/api/visite") && !ctx.Request.Path.StartsWithSegments("/avvio")
        && !ctx.Request.Path.StartsWithSegments("/indirizzo") && !ctx.Request.Path.StartsWithSegments("/api/indirizzo"))
    {
        ctx.Response.Redirect($"https://{ctx.Request.Host}{ctx.Request.PathBase}{ctx.Request.Path}{ctx.Request.QueryString}", permanent: false);
        return;
    }
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "same-origin";
    h["X-Robots-Tag"] = "noindex, nofollow";
    h["Cache-Control"] = "no-store";
    h["Content-Security-Policy"] = "default-src 'self'; img-src 'self' https: data:; style-src 'self' https://fonts.googleapis.com; font-src https://fonts.gstatic.com; script-src 'self'; frame-ancestors 'none'; form-action 'self'; base-uri 'self'";
    if (ctx.Request.IsHttps) h["Strict-Transport-Security"] = "max-age=31536000";
    await next();
});
app.UseExceptionHandler("/Errore");
app.UseWhen(ctx => ctx.Request.Path.StartsWithSegments("/Visite", StringComparison.OrdinalIgnoreCase), ramo => ramo.UseResponseCompression());
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
// Conta solo il login del back office: se IIS ha passato un utente Windows (password dell'anteprima), si ignora
app.Use(async (ctx, next) =>
{
    if (ctx.User.Identity is not { IsAuthenticated: true, AuthenticationType: CookieAuthenticationDefaults.AuthenticationScheme })
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity());
    await next();
});
app.UseAuthorization();
app.MapRazorPages();

// Avvio subito dopo la pubblicazione: publish-admin.ps1 chiama /admin/avvio da questo server (risponde solo in locale)
app.MapGet("/avvio", (HttpContext ctx) =>
    ctx.Connection.RemoteIpAddress is { } ip && System.Net.IPAddress.IsLoopback(ip) ? Results.Text("ok") : Results.NotFound())
    .AllowAnonymous();

// Assistente virtuale del sito (pubblico, senza login): riceve la conversazione e restituisce la risposta
app.MapPost("/api/assistente", async (HttpContext ctx, Assistente assistente, CancellationToken ct) =>
{
    // solo dal sito stesso
    var origine = ctx.Request.Headers.Origin.ToString();
    if (origine.Length > 0 && (!Uri.TryCreate(origine, UriKind.Absolute, out var o) || !o.Host.Equals(ctx.Request.Host.Host, StringComparison.OrdinalIgnoreCase)))
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    if (!assistente.Configurato) return Results.Json(new { testo = "L'assistente virtuale non è ancora attivo. Intanto trovi tutto nelle [offerte](/offerte-internet-casa/) e in [Supporto e contatti](/supporto-offerte-fibra-adsl/).", errore = true });
    RichiestaAssistente? r;
    try { r = await ctx.Request.ReadFromJsonAsync<RichiestaAssistente>(ct); }
    catch (Exception) { return Results.BadRequest(); }
    var chat = (r?.Messaggi ?? [])
        .Where(m => m is not null && !string.IsNullOrWhiteSpace(m.Testo))
        .Select(m => new MessaggioChat(m.Ruolo == "assistente" ? "assistente" : "utente", m.Testo.Trim().Length > 1000 ? m.Testo.Trim()[..1000] : m.Testo.Trim()))
        .TakeLast(12).ToList();
    while (chat.Count > 0 && chat[0].Ruolo == "assistente") chat.RemoveAt(0);
    if (chat.Count == 0 || chat[^1].Ruolo != "utente") return Results.BadRequest();
    // identificativo casuale della conversazione (dal browser, solo per la scheda aperta); senza: dal primo messaggio
    var conv = r?.Conversazione is { Length: >= 8 and <= 40 } c && c.All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '-') ? c
        : "s-" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(chat[0].Testo)))[..12];
    var esito = await assistente.RispondiAsync(chat, ct, conv);
    return Results.Json(new { testo = esito.Testo, errore = esito.Errore, indirizzo = esito.Indirizzo });
}).AllowAnonymous().RequireRateLimiting("assistente").DisableAntiforgery();

// Visite del sito (assets/consenso.js, solo con il consenso alle statistiche): eventi della sessione e conteggio anonimo
// delle scelte sul banner. Il corpo arriva da navigator.sendBeacon come testo JSON (niente preflight CORS).
app.MapPost("/api/visite", async (HttpContext ctx, Visite visite, CancellationToken ct) =>
{
    if (ctx.Request.ContentLength is > 32_768) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
    Visite.LottoIn? lotto;
    try { lotto = await System.Text.Json.JsonSerializer.DeserializeAsync<Visite.LottoIn>(ctx.Request.Body, OpzioniVisite.Json, ct); }
    catch (System.Text.Json.JsonException) { return Results.BadRequest(); }
    if (lotto is null) return Results.BadRequest();
    return await visite.Registra(lotto, ctx.Request.Headers.UserAgent.ToString(), ct) ? Results.NoContent() : Results.BadRequest();
}).AllowAnonymous().RequireRateLimiting("visite").DisableAntiforgery();
app.MapPost("/api/visite/consenso", async (HttpContext ctx, Visite visite, string? scelta, CancellationToken ct) =>
{
    await visite.Consenso(scelta, ctx.Request.Headers.UserAgent.ToString(), ct);
    return Results.NoContent();
}).AllowAnonymous().RequireRateLimiting("visite").DisableAntiforgery();

// Autocomplete indirizzi della verifica copertura (pubblico, senza login). Il sito chiama /api/indirizzo/...
// (applicazione IIS /api); sotto /admin restano raggiungibili anche come /admin/api/indirizzo/...
//   comuni?q=…                  → copertura.beactive.it/api/Comune?type=json&comune=…
//   vie?comune=…&q=…            → api/Indirizzo?type=json&comune=…&indirizzo=…
//   civici?comune=…&via=…&q=…   → api/Civico?type=json&comune=…&indirizzo=…&civico=…
//   copertura?comune=…&via=…&civico=… → api/Copertura (esito della verifica)
// Statistiche dello shop (shop.beactive.it): lo shop invia ogni 10 minuti le righe nuove o cambiate di
// tblClienti_AccessiIP_Navigazione. Niente login: vale la chiave Percorso:ChiaveShop (header X-Chiave-Shop).
// Risponde con l'ID più alto salvato, da cui lo shop riparte al giro successivo.
app.MapPost("/api/shop/statistiche", async (HttpContext ctx, ArchivioShop archivio, IOptionsMonitor<OpzioniPercorso> opz, CancellationToken ct) =>
{
    var chiave = opz.CurrentValue.ChiaveShop;
    var data = System.Text.Encoding.UTF8.GetBytes(ctx.Request.Headers["X-Chiave-Shop"].ToString());
    if (string.IsNullOrEmpty(chiave) || !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(data, System.Text.Encoding.UTF8.GetBytes(chiave)))
        return Results.StatusCode(StatusCodes.Status401Unauthorized);
    if (!archivio.Disponibile) return Results.Json(new { errore = "Tabella ShopNavigazione assente (lanciare database/beactive-vip.sql)" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    InvioShop? invio;
    try { invio = await ctx.Request.ReadFromJsonAsync<InvioShop>(ct); }
    catch (Exception) { return Results.BadRequest(new { errore = "JSON non valido" }); }
    var righe = (invio?.Righe ?? []).Where(r => r is { Id: > 0 }).ToList();
    if (righe.Count > 2000) return Results.BadRequest(new { errore = "Al massimo 2000 righe per invio" });
    var ultimo = righe.Count == 0 ? 0 : await archivio.SalvaAsync(righe, ct);
    return Results.Json(new { ricevute = righe.Count, ultimoId = ultimo });
}).AllowAnonymous().DisableAntiforgery();

// Ordini FiberEvolution BeActive arrivati con le statistiche dello shop, per il controllo automatico ogni 2 ore
// (workflow GitHub "Controllo ordini"). Niente login: vale la stessa chiave dello shop, Percorso:ChiaveShop
// (secret GitHub SHOP_STATISTICHE_CHIAVE), nell'header X-Chiave-Shop. ?giorni=1..14 (predefinito 3).
app.MapGet("/api/shop/ordini", async (HttpContext ctx, ArchivioShop archivio, IOptionsMonitor<OpzioniPercorso> opz, int? giorni, CancellationToken ct) =>
{
    var chiave = opz.CurrentValue.ChiaveShop;
    var data = System.Text.Encoding.UTF8.GetBytes(ctx.Request.Headers["X-Chiave-Shop"].ToString());
    if (string.IsNullOrEmpty(chiave) || !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(data, System.Text.Encoding.UTF8.GetBytes(chiave)))
        return Results.StatusCode(StatusCodes.Status401Unauthorized);
    if (!archivio.Disponibile) return Results.Json(new { errore = "Tabella ShopNavigazione assente" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    var ordini = await archivio.OrdiniRecentiAsync(Math.Clamp(giorni ?? 3, 1, 14), ct);
    ctx.Response.Headers.CacheControl = "no-store";
    return Results.Json(new { adesso = DateTime.UtcNow, ordini });
}).AllowAnonymous();

foreach (var prefisso in new[] { "/indirizzo", "/api/indirizzo" })
{
    var g = app.MapGroup(prefisso).AllowAnonymous().RequireRateLimiting("indirizzi");
    g.MapGet("/comuni", (HttpContext ctx, Indirizzi ind, string? q, CancellationToken ct) =>
        RispostaIndirizzi(ctx, Indirizzi.Pulisci(q, 2) is { } c ? ind.Comuni(c, ct) : null));
    g.MapGet("/vie", (HttpContext ctx, Indirizzi ind, string? comune, string? q, CancellationToken ct) =>
        RispostaIndirizzi(ctx, Indirizzi.Pulisci(comune, 2) is { } c && Indirizzi.Pulisci(q, 2) is { } v ? ind.Vie(c, v, ct) : null));
    g.MapGet("/civici", (HttpContext ctx, Indirizzi ind, string? comune, string? via, string? q, CancellationToken ct) =>
        RispostaIndirizzi(ctx, Indirizzi.Pulisci(comune, 2) is { } c && Indirizzi.Pulisci(via, 2) is { } v && Indirizzi.Pulisci(q, 1) is { } n ? ind.Civici(c, v, n, ct) : null));
    // esito della verifica (pulsante "Verifica copertura"): api/Copertura
    g.MapGet("/copertura", (HttpContext ctx, Indirizzi ind, string? comune, string? via, string? civico, CancellationToken ct) =>
        RispostaIndirizzi(ctx, Indirizzi.Pulisci(comune, 2) is { } c && Indirizzi.Pulisci(via, 2) is { } v && Indirizzi.Pulisci(civico, 1) is { } n ? ind.Copertura(c, v, n, ct) : null));
}

app.Run();
return 0;

static async Task<IResult> RispostaIndirizzi<T>(HttpContext ctx, Task<T?>? ricerca) where T : class
{
    // solo dal sito stesso (le richieste GET dalla stessa origine di solito non mandano Origin)
    var origine = ctx.Request.Headers.Origin.ToString();
    if (origine.Length > 0 && (!Uri.TryCreate(origine, UriKind.Absolute, out var o) || !o.Host.Equals(ctx.Request.Host.Host, StringComparison.OrdinalIgnoreCase)))
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    if (ricerca is null) return Results.BadRequest(new { errore = "Parametri mancanti o non validi" });
    var elenco = await ricerca;
    if (elenco is null) return Results.Json(new { errore = "Servizio di copertura non disponibile" }, statusCode: StatusCodes.Status502BadGateway);
    ctx.Response.Headers.CacheControl = "private, max-age=600";
    return Results.Json(elenco);
}

record RichiestaAssistente(List<MessaggioRichiesta>? Messaggi, string? Conversazione = null);
record MessaggioRichiesta(string Ruolo, string Testo);

static class Console_
{
    public static int Esegui(string[] args)
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables("BEACTIVEADMIN_")
            .Build();
        var opz = new Opzioni();
        config.GetSection("Admin").Bind(opz);
        var utenti = new ArchivioUtenti(Options.Create(opz));
        if (args.Length < 2) { Console.Error.WriteLine("Indica il nome utente."); return 1; }
        var nome = args[1];

        if (args[0] == "utente")
        {
            Console.Write("Nome e cognome (compare nelle modifiche): ");
            var completo = Console.ReadLine() ?? "";
            var pw = ChiediPassword();
            if (pw == null) return 1;
            var ruolo = args.Contains("--amministratore") ? Ruoli.Amministratore : Ruoli.Redattore;
            var err = utenti.Crea(nome, completo, ruolo, pw);
            Console.WriteLine(err ?? $"Utente '{ArchivioUtenti.Normalizza(nome)}' creato ({ruolo}).");
            return err == null ? 0 : 1;
        }
        var p = ChiediPassword();
        if (p == null) return 1;
        var e = utenti.ImpostaPassword(nome, p);
        Console.WriteLine(e ?? "Password aggiornata.");
        return e == null ? 0 : 1;
    }

    static string? ChiediPassword()
    {
        var p1 = Leggi($"Password (almeno {ArchivioUtenti.LunghezzaMinima} caratteri): ");
        var p2 = Leggi("Ripeti la password: ");
        if (p1 != p2) { Console.Error.WriteLine("Le password non coincidono."); return null; }
        if (ArchivioUtenti.ControllaPassword(p1) is { } e) { Console.Error.WriteLine(e); return null; }
        return p1;
    }

    static string Leggi(string domanda)
    {
        Console.Write(domanda);
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var sb = new System.Text.StringBuilder();
        while (true)
        {
            var k = Console.ReadKey(intercept: true);
            if (k.Key == ConsoleKey.Enter) break;
            if (k.Key == ConsoleKey.Backspace) { if (sb.Length > 0) sb.Length--; continue; }
            sb.Append(k.KeyChar);
        }
        Console.WriteLine();
        return sb.ToString();
    }
}

static class OpzioniVisite
{
    public static readonly System.Text.Json.JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, MaxDepth = 8 };
}
