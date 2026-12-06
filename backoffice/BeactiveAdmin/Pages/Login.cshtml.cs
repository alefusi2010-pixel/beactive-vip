using System.Security.Claims;
using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace BeactiveAdmin.Pages;

[EnableRateLimiting("login")]
public class LoginModel(ArchivioUtenti utenti, Registro registro) : PageModel
{
    [BindProperty] public string Utente { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public string? Errore { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        var (u, errore) = utenti.Accedi(Utente, Password);
        if (u == null)
        {
            Errore = errore;
            registro.Scrivi(ArchivioUtenti.Normalizza(Utente), "accesso non riuscito");
            return Page();
        }
        var identita = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, u.Nome),
            new Claim(ClaimTypes.GivenName, u.NomeCompleto),
            new Claim(ClaimTypes.Role, u.Ruolo),
        }, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identita));
        registro.Scrivi(u.Nome, "accesso");
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "~/");
    }
}
