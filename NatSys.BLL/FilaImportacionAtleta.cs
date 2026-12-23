// Proyecto: NatSys.BLL
//
// Una fila de la planilla de Excel para importar atletas, tal como vino del
// archivo: todo como texto. La pantalla solo lee el Excel; convertir la
// fecha, buscar las pruebas y validar es trabajo de GestorAtleta.

namespace NatSys.BLL
{
    public class FilaImportacionAtleta
    {
        // Numero de fila en el Excel, para poder decir "Fila 7: falta el apellido"
        public int NumeroFila { get; set; }

        public string Nombre { get; set; } = "";
        public string Apellido { get; set; } = "";

        // "aaaa-mm-dd" si en Excel era una fecha; si no, lo que se escribio
        public string FechaNacimiento { get; set; } = "";

        public string Categoria { get; set; } = "";

        // Nombres de pruebas separados por coma (opcional)
        public string Pruebas { get; set; } = "";
    }
}
