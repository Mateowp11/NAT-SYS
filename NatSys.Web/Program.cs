// Proyecto: NatSys.Web
// Iteracion 2 - la aplicacion web de los atletas (CU-08)
//
// Es el equivalente al Program.cs del escritorio: arranca la aplicacion,
// inicializa los gestores con la cadena de conexion y dice como se
// atiende cada pedido que llega del navegador.

using Microsoft.AspNetCore.Authentication.Cookies;
using NatSys.BLL;

var builder = WebApplication.CreateBuilder(args);

// La cadena de conexion sale de appsettings.json (desarrollo: LocalDB).
// En Azure se carga en la configuracion del sitio, y esa gana sobre la
// del archivo: asi la contraseña de la base nunca queda en el codigo.
string cadenaConexion = builder.Configuration.GetConnectionString("NatSys")
    ?? throw new InvalidOperationException("Falta la cadena de conexión \"NatSys\" en appsettings.json.");

// Los mismos gestores (Singleton) que usa el escritorio. Solo los que
// necesita la web.
GestorSeguridad.Inicializar(cadenaConexion);
GestorUsuarios.Inicializar(cadenaConexion);
MotorPasajes.Inicializar(cadenaConexion);
GestorTrabajoDiario.Inicializar(cadenaConexion);
GestorResultado.Inicializar(cadenaConexion);

// Razor Pages: cada pagina es un .cshtml (lo que se ve) mas su .cshtml.cs
// (el codigo), como un formulario de WinForms con su Designer.
// Todas las paginas piden haber iniciado sesion, menos estas tres.
builder.Services.AddRazorPages(opciones =>
{
    opciones.Conventions.AuthorizeFolder("/");
    opciones.Conventions.AllowAnonymousToPage("/Login");
    opciones.Conventions.AllowAnonymousToPage("/CrearCuenta");
    opciones.Conventions.AllowAnonymousToPage("/Error");
});

// La sesion se guarda en una cookie del navegador del atleta. Dura 30
// dias y se renueva cada vez que entra: asi no tiene que poner la
// contraseña cada vez que abre el link.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.LoginPath = "/Login";
        opciones.Cookie.Name = "NatSys";
        opciones.ExpireTimeSpan = TimeSpan.FromDays(30);
        opciones.SlidingExpiration = true;
    });

var app = builder.Build();

// En produccion, un error inesperado muestra la pagina Error en vez del
// detalle tecnico (que solo sirve para el programador)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();   // siempre por https (conexion cifrada)
app.UseStaticFiles();        // sirve lo que esta en wwwroot (el .css)
app.UseRouting();
app.UseAuthentication();     // lee la cookie: ¿quien es?
app.UseAuthorization();      // ¿puede entrar a esta pagina?
app.MapRazorPages();

app.Run();
