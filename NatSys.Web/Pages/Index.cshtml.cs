// Proyecto: NatSys.Web
// CU-08 pasos 1 a 3: los trabajos de hoy de los grupos del atleta

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NatSys.BLL;
using NatSys.Entidades;

namespace NatSys.Web.Pages
{
    public class IndexModel : PageModel
    {
        public List<TrabajoDiario> Trabajos { get; private set; } = new();

        public IActionResult OnGet()
        {
            // Mensajes 2 a 7 del diagrama de secuencias
            Trabajos = GestorTrabajoDiario.GetInstancia()
                .GetTrabajosDelDia(User.IdAtleta(), FechaArgentina.Hoy());

            // Si hay uno solo, no tiene sentido preguntar: se va directo a cargarlo
            if (Trabajos.Count == 1)
                return RedirectToPage("/Cargar", new { idTrabajo = Trabajos[0].IdTrabajo });

            return Page();
        }
    }
}
