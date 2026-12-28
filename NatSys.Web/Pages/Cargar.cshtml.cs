// Proyecto: NatSys.Web
// CU-08 pasos 4 a 10, y CU-08-EXT-01 (corregir)

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NatSys.BLL;
using NatSys.Entidades;

namespace NatSys.Web.Pages
{
    public class CargarModel : PageModel
    {
        public TrabajoDiario Trabajo { get; private set; } = null!;

        // Lo que va en cada casillero: por bloque, un texto por repeticion
        public Dictionary<int, List<string>> Tiempos { get; private set; } = new();

        // Los casilleros con un tiempo mal escrito, para pintarlos (CA-02)
        public HashSet<string> CamposConError { get; } = new();

        public bool YaHabiaCargado { get; private set; }
        public bool HayOtrosTrabajos { get; private set; }
        public string? Error { get; private set; }

        // El nombre de cada casillero del formulario: "tiempo-12-0" es el
        // bloque 12, repeticion 1 (los indices empiezan en 0)
        public static string NombreCampo(int idBloque, int indice) => $"tiempo-{idBloque}-{indice}";

        // GET: se abre la pagina. Si ya habia cargado, se precargan sus tiempos.
        public IActionResult OnGet(int idTrabajo)
        {
            if (!BuscarTrabajo(idTrabajo))
                return RedirectToPage("/Index");

            // Mensaje 12 del diagrama. PE-01: ¿ya cargo este trabajo?
            var previos = GestorResultado.GetInstancia().GetResultadosPrevios(User.IdAtleta(), Trabajo.Bloques);
            YaHabiaCargado = previos.Any();

            // Mensaje 17 (precargarTiempos): cada tiempo va a su casillero
            foreach (var bloque in Trabajo.Bloques)
            {
                var casilleros = Enumerable.Repeat("", bloque.Repeticiones).ToList();
                var resultado = previos.FirstOrDefault(r => r.IdBloque == bloque.IdBloque);

                if (resultado != null)
                {
                    foreach (var tiempo in resultado.Tiempos)
                    {
                        if (tiempo.NroRepeticion >= 1 && tiempo.NroRepeticion <= bloque.Repeticiones)
                            casilleros[tiempo.NroRepeticion - 1] = tiempo.Formatear();
                    }
                }

                Tiempos[bloque.IdBloque] = casilleros;
            }

            return Page();
        }

        // POST: el atleta apreto Enviar (pasos 7 a 10)
        public IActionResult OnPost(int idTrabajo)
        {
            if (!BuscarTrabajo(idTrabajo))
                return RedirectToPage("/Index");

            // Se leen los casilleros del formulario y se arma el diccionario
            // que espera GestorResultado: por bloque, un texto por repeticion
            var motor = MotorPasajes.GetInstancia();
            foreach (var bloque in Trabajo.Bloques)
            {
                var casilleros = new List<string>();
                for (int i = 0; i < bloque.Repeticiones; i++)
                {
                    string nombre = NombreCampo(bloque.IdBloque, i);
                    string texto = NormalizarTiempo(Request.Form[nombre].ToString());
                    casilleros.Add(texto);

                    // Solo para pintar el casillero: la regla la vuelve a
                    // controlar el gestor, que es quien decide
                    if (texto != "" && (!motor.ValidarFormatoTiempo(texto) || motor.ConvertirASegundos(texto) <= 0))
                        CamposConError.Add(nombre);
                }
                Tiempos[bloque.IdBloque] = casilleros;
            }

            try
            {
                // Mensaje 20 (guardarResultados)
                GestorResultado.GetInstancia().GuardarResultados(User.IdAtleta(), Tiempos);
            }
            catch (ArgumentException ex)
            {
                // CA-02 / CA-03: se vuelve a mostrar con lo que escribio y el error.
                // Si hay casilleros en rojo, se explica con el formato del celular
                // (1.05.30) en vez del de la PC (01:05.30) que trae el gestor.
                Error = CamposConError.Any()
                    ? "Revisá los tiempos marcados en rojo. Escribilos como 32.50 o 1.05.30."
                    : ex.Message;
                YaHabiaCargado = GestorResultado.GetInstancia()
                    .GetResultadosPrevios(User.IdAtleta(), Trabajo.Bloques).Any();
                return Page();
            }

            // Mensaje 34 (showConfirmacion). Se redirige en vez de mostrar la
            // pagina: asi, si el atleta actualiza la pantalla, no se reenvia
            TempData["Mensaje"] = "¡Listo! Tus tiempos quedaron guardados. Si te equivocaste, podés corregirlos acá mismo.";
            return RedirectToPage(new { idTrabajo });
        }

        // El trabajo tiene que ser de hoy y de un grupo del atleta. Si alguien
        // cambia el numero en la direccion, no encuentra el de otro grupo.
        private bool BuscarTrabajo(int idTrabajo)
        {
            var trabajos = GestorTrabajoDiario.GetInstancia()
                .GetTrabajosDelDia(User.IdAtleta(), FechaArgentina.Hoy());

            HayOtrosTrabajos = trabajos.Count > 1;

            var trabajo = trabajos.FirstOrDefault(t => t.IdTrabajo == idTrabajo);
            if (trabajo == null)
                return false;

            Trabajo = trabajo;
            return true;
        }

        // En el teclado numerico de muchos celulares no estan los dos puntos.
        // Por eso se acepta "1.05.30" (y con coma: "1,05,30" o "32,50") y se
        // pasa al formato del sistema: "1:05.30" o "32.50".
        public static string NormalizarTiempo(string texto)
        {
            string tiempo = texto.Trim().Replace(',', '.');

            if (tiempo.Count(c => c == '.') == 2)
            {
                int primerPunto = tiempo.IndexOf('.');
                tiempo = tiempo.Substring(0, primerPunto) + ":" + tiempo.Substring(primerPunto + 1);
            }

            return tiempo;
        }
    }
}
