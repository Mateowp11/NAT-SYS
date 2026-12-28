// Proyecto: NatSys.Web
// La pagina que se ve si hay un error inesperado (solo en produccion: en
// desarrollo se ve el detalle tecnico, que es lo que sirve para arreglarlo)

using Microsoft.AspNetCore.Mvc.RazorPages;

namespace NatSys.Web.Pages
{
    public class ErrorModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
