// Proyecto: NatSys.Web
//
// Los datos del atleta que inicio sesion. Viajan dentro de la cookie
// (como "claims", que son pares nombre-valor que el servidor firma para
// que nadie los pueda cambiar). Esto reemplaza al sesionActual del
// escritorio: en la web hay muchos atletas conectados al mismo tiempo, y
// cada pedido trae su propia cookie.

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using NatSys.Entidades;

namespace NatSys.Web
{
    public static class UsuarioWeb
    {
        public const string ClaimIdAtleta = "IdAtleta";
        public const string ClaimIdSesion = "IdSesion";

        public static int IdAtleta(this ClaimsPrincipal usuario)
        {
            return int.Parse(usuario.FindFirstValue(ClaimIdAtleta)!);
        }

        public static int IdSesion(this ClaimsPrincipal usuario)
        {
            return int.Parse(usuario.FindFirstValue(ClaimIdSesion)!);
        }

        // El nombre de pila, para el saludo de arriba
        public static string Nombre(this ClaimsPrincipal usuario)
        {
            return usuario.FindFirstValue(ClaimTypes.GivenName) ?? "";
        }

        // Despues de un login correcto: arma la cookie con los datos del
        // atleta y se la manda al navegador. La usan Login y CrearCuenta.
        public static Task IniciarSesionAsync(HttpContext http, Sesion sesion)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, sesion.Usuario.IdUsuario.ToString()),
                new Claim(ClaimTypes.Name, sesion.Usuario.NombreUsuario),
                new Claim(ClaimTypes.GivenName, sesion.Usuario.Persona.Nombre),
                new Claim(ClaimIdAtleta, sesion.Usuario.IdPersona.ToString()),
                new Claim(ClaimIdSesion, sesion.IdSesion.ToString())
            };

            var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            // IsPersistent: la cookie sobrevive aunque se cierre el navegador
            return http.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identidad),
                new AuthenticationProperties { IsPersistent = true });
        }
    }
}
