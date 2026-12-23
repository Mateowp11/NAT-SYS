// Proyecto: NatSys.UI
// Iteracion 2 - Importacion de atletas desde Excel
//
// Arma la plantilla de Excel y lee la planilla completada. Usa la libreria
// ClosedXML, que lee y escribe archivos .xlsx sin necesitar Excel instalado.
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
        private const string HojaAtletas = "Atletas";
        private const string HojaPruebas = "Pruebas";

        // Encabezados de la plantilla, en el orden en que aparecen
        private const string ColNombre = "Nombre";
        private const string ColApellido = "Apellido";
        private const string ColFecha = "Fecha de nacimiento";
        private const string ColCategoria = "Categoría";
        private const string ColPruebas = "Pruebas";

        // Plantilla vacia: la hoja Atletas con los encabezados y la hoja
        // Pruebas con los nombres que se pueden usar en la columna Pruebas
        public static void GenerarPlantilla(string ruta, List<string> nombresPruebas)
        {
            using var libro = new XLWorkbook();

            var hoja = libro.Worksheets.Add(HojaAtletas);
            string[] encabezados = { ColNombre, ColApellido, ColFecha, ColCategoria, ColPruebas };
            for (int i = 0; i < encabezados.Length; i++)
                hoja.Cell(1, i + 1).Value = encabezados[i];

            var filaEncabezados = hoja.Range(1, 1, 1, encabezados.Length);
            filaEncabezados.Style.Font.Bold = true;
            filaEncabezados.Style.Fill.BackgroundColor = XLColor.LightGray;

            // La columna de la fecha ya viene con formato de fecha: lo que se
            // escriba ahi (15/03/2010) Excel lo guarda como fecha y no como texto
            hoja.Column(3).Style.DateFormat.Format = "dd/mm/yyyy";

            hoja.Column(1).Width = 20;
            hoja.Column(2).Width = 20;
            hoja.Column(3).Width = 20;
            hoja.Column(4).Width = 15;
            hoja.Column(5).Width = 45;

            // Al bajar por la lista, los encabezados quedan siempre a la vista
            hoja.SheetView.FreezeRows(1);

            var hojaPruebas = libro.Worksheets.Add(HojaPruebas);
            hojaPruebas.Cell(1, 1).Value = "Pruebas que se pueden poner en la columna Pruebas (separadas por coma)";
            hojaPruebas.Cell(1, 1).Style.Font.Bold = true;
            for (int i = 0; i < nombresPruebas.Count; i++)
                hojaPruebas.Cell(i + 2, 1).Value = nombresPruebas[i];
            hojaPruebas.Column(1).Width = 70;

            libro.SaveAs(ruta);
        }

        // Lee la hoja Atletas y devuelve una fila por renglon con datos, todo
        // como texto. Las filas completamente vacias se saltean.
        public static List<FilaImportacionAtleta> LeerFilas(string ruta)
        {
            using var libro = new XLWorkbook(ruta);

            // Normalmente la hoja "Atletas" de la plantilla; si alguien le
            // cambio el nombre, se usa la primera hoja del libro
            IXLWorksheet hoja = libro.Worksheets.TryGetWorksheet(HojaAtletas, out var hojaEncontrada)
                ? hojaEncontrada
                : libro.Worksheet(1);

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
                    $"La planilla no tiene la columna \"{encabezado}\". Usá la plantilla del botón \"Descargar plantilla\".");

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
