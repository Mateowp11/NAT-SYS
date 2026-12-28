// Proyecto: NatSys.Web
// CU-SEG-01 Iniciar sesion, del lado del atleta

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NatSys.BLL;
using NatSys.Entidades;

namespace NatSys.Web.Pages
{
    public class LoginModel : PageModel
    {
        // [BindProperty]: cuando el atleta aprieta Entrar, lo que escribio en
        // cada campo llega solo a estas propiedades (por el nombre del campo)
        [BindProperty] public string NombreUsuario { get; set; } = "";
        [BindProperty] public string Clave { get; set; } = "";

        public string? Error { get; private set; }

        // GET: se abrio la pagina (por ejemplo, desde el link)
        public IActionResult OnGet()
        {
            // Si ya tiene la cookie de una vez anterior, no hace falta entrar de nuevo
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToPage("/Index");

            return Page();
        }

        // POST: se envio el formulario (boton Entrar)
        public async Task<IActionResult> OnPostAsync()
        {
            var seguridad = GestorSeguridad.GetInstancia();

            Sesion sesion;
            try
            {
                // El mismo login del escritorio: intentos fallidos, bloqueo, etc.
                sesion = seguridad.IniciarSesion(NombreUsuario.Trim(), Clave);
            }
            catch (Exception ex) when (ex is CredencialesInvalidasException || ex is CuentaBloqueadaException)
            {
                Error = ex.Message;
                return Page();
            }

            // La web es solo para atletas con el permiso de cargar resultados
            var usuario = sesion.Usuario;
            bool esAtleta = usuario.Persona is Atleta
                && seguridad.VerificarPermiso(usuario, "CARGAR_RESULTADOS");

            if (!esAtleta)
            {
                seguridad.CerrarSesion(sesion);
                Error = "Esta página es para que los atletas carguen sus tiempos. Los entrenadores usan el programa de escritorio.";
                return Page();
            }

            await UsuarioWeb.IniciarSesionAsync(HttpContext, sesion);
            return RedirectToPage("/Index");
        }
    }
}
