// Proyecto: NatSys.UI
// Iteracion 2 - Importacion de atletas desde Excel
//
// Lee la planilla de atletas con la libreria ClosedXML, que abre archivos
// .xlsx sin necesitar Excel instalado. El formato que tiene que tener la
// planilla (que columnas y como se escribe cada dato) esta explicado en el
// manual de usuario.
//
// Esta en la UI, como ExportadorPDF y AchicadorImagenes: el formato del
// archivo es un detalle tecnico. Las reglas (que datos son obligatorios,
// que fecha es valida, quien ya esta cargado) estan en GestorAtleta.

using ClosedXML.Excel;
using NatSys.BLL;

namespace NatSys.UI
{
    public static class PlanillaAtletas
    {
        // Encabezados que se buscan en la primera fila
        private const string ColNombre = "Nombre";
        private const string ColApellido = "Apellido";
        private const string ColFecha = "Fecha de nacimiento";
        private const string ColCategoria = "Categoría";
        private const string ColPruebas = "Pruebas";

        // Lee la primera hoja del libro y devuelve una fila por renglon con
        // datos, todo como texto. Las filas completamente vacias se saltean.
        public static List<FilaImportacionAtleta> LeerFilas(string ruta)
        {
            using var libro = new XLWorkbook(ruta);
            IXLWorksheet hoja = libro.Worksheet(1);

            // Cada columna se busca por su encabezado de la fila 1, asi no
            // importa si alguien las cambio de orden o les saco el acento
            var columnas = new Dictionary<string, int>();
            foreach (var celda in hoja.Row(1).CellsUsed())
                columnas[ComparadorTexto.Normalizar(celda.GetString())] = celda.Address.ColumnNumber;

            int colNombre = BuscarColumna(columnas, ColNombre, obligatoria: true);
            int colApellido = BuscarColumna(columnas, ColApellido, obligatoria: true);
            int colFecha = BuscarColumna(columnas, ColFecha, obligatoria: true);
            int colCategoria = BuscarColumna(columnas, ColCategoria, obligatoria: false);
            int colPruebas = BuscarColumna(columnas, ColPruebas, obligatoria: false);

            var filas = new List<FilaImportacionAtleta>();
            int ultimaFila = hoja.LastRowUsed()?.RowNumber() ?? 1;

            for (int numero = 2; numero <= ultimaFila; numero++)
            {
                var fila = hoja.Row(numero);
                if (fila.IsEmpty())
                    continue; // renglon en blanco entre dos atletas

                filas.Add(new FilaImportacionAtleta
                {
                    NumeroFila = numero,
                    Nombre = Texto(fila, colNombre),
                    Apellido = Texto(fila, colApellido),
                    FechaNacimiento = Fecha(fila.Cell(colFecha)),
                    Categoria = Texto(fila, colCategoria),
                    Pruebas = Texto(fila, colPruebas)
                });
            }

            return filas;
        }

        // Numero de columna de ese encabezado; 0 si es opcional y no esta
        private static int BuscarColumna(Dictionary<string, int> columnas, string encabezado, bool obligatoria)
        {
            if (columnas.TryGetValue(ComparadorTexto.Normalizar(encabezado), out int numero))
                return numero;

            if (obligatoria)
                throw new ArgumentException(
                    $"La planilla no tiene la columna \"{encabezado}\".\n\n" +
                    "La primera fila tiene que tener los encabezados Nombre, Apellido, Fecha de nacimiento, Categoría y Pruebas.");

            return 0;
        }

        private static string Texto(IXLRow fila, int columna)
        {
            return columna == 0 ? "" : fila.Cell(columna).GetString().Trim();
        }

        // Si Excel guardo la celda como fecha, se pasa como "aaaa-mm-dd" (un
        // formato que no depende de la configuracion regional de la PC). Si
        // es texto, va tal cual y el gestor intenta entenderlo.
        private static string Fecha(IXLCell celda)
        {
            if (celda.DataType == XLDataType.DateTime)
                return celda.GetDateTime().ToString("yyyy-MM-dd");

            return celda.GetString().Trim();
        }
    }
}
