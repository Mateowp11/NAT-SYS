// Proyecto: NatSys.Web
// Iteracion 2 - Crear cuenta de atleta. El atleta elige su nombre de la
// lista y una contraseña; el usuario lo arma el sistema (nombre.apellido).

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using NatSys.BLL;

namespace NatSys.Web.Pages
{
    public class CrearCuentaModel : PageModel
    {
        [BindProperty] public int IdAtleta { get; set; }
        [BindProperty] public string Clave { get; set; } = "";
        [BindProperty] public string Confirmacion { get; set; } = "";

        // Las opciones de la lista desplegable "¿Quién sos?"
        public List<SelectListItem> Atletas { get; private set; } = new();

        public string? Error { get; private set; }

        public void OnGet()
        {
            CargarAtletas();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            string nombreUsuario;
            try
            {
                nombreUsuario = GestorUsuarios.GetInstancia().CrearCuentaAtleta(IdAtleta, Clave, Confirmacion);
            }
            catch (ArgumentException ex)
            {
                // La pagina se vuelve a mostrar con el error (y la lista de nuevo)
                Error = ex.Message;
                CargarAtletas();
                return Page();
            }

            // Con la cuenta recien creada entra directo, sin volver a escribir todo
            var sesion = GestorSeguridad.GetInstancia().IniciarSesion(nombreUsuario, Clave);
            await UsuarioWeb.IniciarSesionAsync(HttpContext, sesion);

            // TempData: un mensaje que sobrevive a la redireccion y se muestra una vez
            TempData["Mensaje"] = $"¡Cuenta creada! Tu usuario es {nombreUsuario}. Anotalo: lo vas a necesitar si entrás desde otro celular.";
            return RedirectToPage("/Index");
        }

        private void CargarAtletas()
        {
            Atletas = GestorUsuarios.GetInstancia().ObtenerAtletasSinCuenta()
                .Select(a => new SelectListItem($"{a.Apellido}, {a.Nombre}", a.IdPersona.ToString()))
                .ToList();
        }
    }
}
