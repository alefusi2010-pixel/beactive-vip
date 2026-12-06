using BeactiveAdmin.Servizi;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeactiveAdmin.Pages;

public class RegistroModel(Registro registro) : PageModel
{
    public IReadOnlyList<string> Righe { get; private set; } = [];
    public void OnGet() => Righe = registro.Ultime(300);
}
