// Proyecto: NatSys.BLL

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NatSys.DAL;
using NatSys.Entidades;

namespace NatSys.BLL
{
    public class GestorAtleta
    {
        private static GestorAtleta? _instancia;
        private readonly DALAtletas _atletaDAL;
        private readonly DALPruebas _pruebaDAL; // para la importacion desde Excel

        private GestorAtleta(string connectionString)
        {
            _atletaDAL = new DALAtletas(connectionString);
            _pruebaDAL = new DALPruebas(connectionString);
        }

        public static void Inicializar(string connectionString)
        {
            if (_instancia == null)
                _instancia = new GestorAtleta(connectionString);
        }

        public static GestorAtleta GetInstancia()
        {
            if (_instancia == null)
                throw new InvalidOperationException("GestorAtleta no fue inicializado.");
            return _instancia;
        }

        public List<Atleta> ObtenerTodos() => _atletaDAL.ObtenerTodos();

        public List<Atleta> GetAtletasActivos() => _atletaDAL.ObtenerActivos();

        public Atleta ObtenerPorId(int idAtleta) => _atletaDAL.ObtenerPorId(idAtleta);

        // CU-01 paso 4 (getPruebasAtleta en el diagrama de secuencias):
        // solo las pruebas asignadas a ese atleta, con su Estilo cargado
        public List<Prueba> ObtenerPruebasDeAtleta(int idAtleta) => _atletaDAL.ObtenerPruebasDeAtleta(idAtleta);

        // RF-02: nombre, apellido y fecha de nacimiento son obligatorios
        public void AgregarAtleta(
            string nombre,
            string apellido,
            DateTime fechaNacimiento,
            string categoria,
            List<int> idsPruebasIniciales)
        {
            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(apellido))
                throw new ArgumentException("El nombre y el apellido son obligatorios.");

            var atleta = new Atleta
            {
                Nombre = nombre,
                Apellido = apellido,
                FechaNacimiento = fechaNacimiento,
                Categoria = categoria,
                Estado = "activo"
            };

            _atletaDAL.Agregar(atleta, idsPruebasIniciales);
        }

        public void ModificarAtleta(
            int idAtleta,
            string nombre,
            string apellido,
            DateTime fechaNacimiento,
            string categoria)
        {
            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(apellido))
                throw new ArgumentException("El nombre y el apellido son obligatorios.");

            _atletaDAL.Modificar(idAtleta, nombre, apellido, fechaNacimiento, categoria);
        }

        // Regla de negocio (CU-02, CA-02): si el atleta tiene historial (marcas
        // o planes de pasajes guardados), no se puede eliminar fisicamente.
        // La Vista atrapa esta excepcion y ofrece DesactivarAtleta como
        // alternativa (baja logica, que conserva todo el historial).
        public void EliminarAtleta(int idAtleta)
        {
            // Un mensaje distinto para cada caso, asi el entrenador sabe que
            // tiene que borrar primero (o si le conviene desactivarlo)
            if (_atletaDAL.TieneMarcasAsociadas(idAtleta))
                throw new InvalidOperationException(
                    "No se puede eliminar: el atleta tiene marcas registradas.\n" +
                    "Si lo cargaste por error, borrá primero sus marcas desde Gestión de Marcas.");

            if (_atletaDAL.TienePlanesAsociados(idAtleta))
                throw new InvalidOperationException(
                    "No se puede eliminar: el atleta tiene planes de pasajes guardados.\n" +
                    "Si lo cargaste por error, borrá primero sus planes con el botón \"Planes\".");

            _atletaDAL.EliminarFisico(idAtleta);
        }

        // Baja logica: conserva el historial de marcas del atleta
        public void DesactivarAtleta(int idAtleta) => _atletaDAL.MarcarInactivo(idAtleta);

        // Lo contrario de la baja logica: se le vuelven a poder cargar marcas
        // y calcular pasajes, con todo su historial intacto
        public void ReactivarAtleta(int idAtleta) => _atletaDAL.MarcarActivo(idAtleta);

        public void AsignarPrueba(int idAtleta, int idPrueba) => _atletaDAL.AsignarPrueba(idAtleta, idPrueba);

        public void QuitarPrueba(int idAtleta, int idPrueba) => _atletaDAL.QuitarPrueba(idAtleta, idPrueba);

        // ------------------------------------------------------------------
        // Iteracion 2 - Importacion de atletas desde Excel
        // ------------------------------------------------------------------

        // Formatos de fecha que se aceptan si en el Excel la fecha quedo
        // escrita como texto. "d/M/yyyy" acepta 5/3/2010 y tambien 05/03/2010.
        private static readonly string[] FormatosFecha = { "yyyy-MM-dd", "d/M/yyyy", "d-M-yyyy" };

        // Carga las filas validas y, de las que tienen errores, devuelve el
        // motivo para que se corrijan en la planilla. Un atleta que ya esta
        // cargado (mismo nombre, apellido y fecha de nacimiento) se saltea
        // sin avisar: asi se puede volver a importar la misma planilla despues
        // de corregir los errores, sin duplicar a nadie.
        public ResultadoImportacionAtletas ImportarAtletas(List<FilaImportacionAtleta> filas)
        {
            var resultado = new ResultadoImportacionAtletas();

            // Los que ya estan en la base. Se le van sumando los que se cargan
            // ahora, por si la misma persona aparece dos veces en el Excel.
            var yaCargados = new HashSet<string>(
                _atletaDAL.ObtenerTodos().Select(a => ClaveAtleta(a.Nombre, a.Apellido, a.FechaNacimiento)));

            // Las pruebas por nombre (sin acentos ni mayusculas), para pasar
            // la columna Pruebas a Id
            var pruebasPorNombre = new Dictionary<string, int>();
            foreach (var prueba in _pruebaDAL.ObtenerTodas())
                pruebasPorNombre.TryAdd(ComparadorTexto.Normalizar(prueba.Nombre), prueba.IdPrueba);

            foreach (var fila in filas)
            {
                var problemas = new List<string>();

                if (string.IsNullOrWhiteSpace(fila.Nombre)) problemas.Add("falta el nombre");
                if (string.IsNullOrWhiteSpace(fila.Apellido)) problemas.Add("falta el apellido");
                DateTime? fecha = LeerFechaNacimiento(fila.FechaNacimiento, problemas);
                List<int> idsPruebas = LeerPruebas(fila.Pruebas, pruebasPorNombre, problemas);

                if (problemas.Any())
                {
                    // Todos los problemas de la fila juntos, asi se corrigen de una vez
                    resultado.Errores.Add($"Fila {fila.NumeroFila}: {string.Join("; ", problemas)}.");
                    continue;
                }

                string clave = ClaveAtleta(fila.Nombre, fila.Apellido, fecha!.Value);
                if (yaCargados.Contains(clave))
                    continue; // ya esta cargado: queda como esta

                try
                {
                    // El mismo alta que la pantalla "Nuevo atleta": las reglas
                    // del alta viven en un solo lugar
                    AgregarAtleta(fila.Nombre.Trim(), fila.Apellido.Trim(), fecha.Value,
                                  fila.Categoria.Trim(), idsPruebas);

                    yaCargados.Add(clave);
                    resultado.Importados++;
                }
                catch (ArgumentException ex)
                {
                    resultado.Errores.Add($"Fila {fila.NumeroFila}: {ex.Message}");
                }
            }

            return resultado;
        }

        // Nombre, apellido y fecha, sin mayusculas ni acentos:
        // "Martín Pérez 2010-03-15" y "martin perez 2010-03-15" son la misma persona
        private static string ClaveAtleta(string nombre, string apellido, DateTime fechaNacimiento)
        {
            return $"{ComparadorTexto.Normalizar(nombre)}|{ComparadorTexto.Normalizar(apellido)}|{fechaNacimiento:yyyy-MM-dd}";
        }

        // Devuelve la fecha, o null y anota el problema
        private static DateTime? LeerFechaNacimiento(string texto, List<string> problemas)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                problemas.Add("falta la fecha de nacimiento");
                return null;
            }

            if (!DateTime.TryParseExact(texto.Trim(), FormatosFecha, CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out DateTime fecha))
            {
                problemas.Add($"la fecha de nacimiento \"{texto.Trim()}\" no es válida (escribila como dd/mm/aaaa)");
                return null;
            }

            if (fecha.Date > DateTime.Today)
            {
                problemas.Add("la fecha de nacimiento es posterior a hoy");
                return null;
            }

            return fecha.Date;
        }

        // "50 Libre, 100 Libre" -> los Id de esas pruebas. La columna es opcional.
        private static List<int> LeerPruebas(string texto, Dictionary<string, int> pruebasPorNombre, List<string> problemas)
        {
            var ids = new List<int>();
            if (string.IsNullOrWhiteSpace(texto))
                return ids;

            foreach (string nombre in texto.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (pruebasPorNombre.TryGetValue(ComparadorTexto.Normalizar(nombre), out int idPrueba))
                {
                    if (!ids.Contains(idPrueba)) ids.Add(idPrueba);
                }
                else
                {
                    problemas.Add($"no existe la prueba \"{nombre}\" (tiene que escribirse igual que en el sistema, por ejemplo \"100 Crol\")");
                }
            }

            return ids;
        }
    }
}