using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages;

public class LogoutModel : PageModel
{
    public IActionResult OnGet() => LocalRedirect("~/");
    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync();
        return LocalRedirect("~/Login");
    }
}
