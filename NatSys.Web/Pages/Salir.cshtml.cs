// Proyecto: NatSys.Web
// Cerrar sesion: se registra el fin en la tabla Sesiones (igual que en el
// escritorio) y se borra la cookie del navegador

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NatSys.BLL;
using NatSys.Entidades;

namespace NatSys.Web.Pages
{
    public class SalirModel : PageModel
    {
        // Solo por POST (el boton Salir): asi un link cualquiera no puede
        // cerrarle la sesion a nadie
        public async Task<IActionResult> OnPostAsync()
        {
            GestorSeguridad.GetInstancia().CerrarSesion(new Sesion { IdSesion = User.IdSesion() });
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToPage("/Login");
        }

        public IActionResult OnGet() => RedirectToPage("/Index");
    }
}
