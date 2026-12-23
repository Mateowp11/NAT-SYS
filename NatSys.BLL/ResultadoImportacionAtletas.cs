// Proyecto: NatSys.BLL
//
// Lo que devuelve GestorAtleta.ImportarAtletas(): cuantos atletas se
// cargaron y, de las filas que no se pudieron cargar, el motivo.

namespace NatSys.BLL
{
    public class ResultadoImportacionAtletas
    {
        public int Importados { get; set; }

        // Una linea por fila con errores: "Fila 7: falta el apellido"
        public List<string> Errores { get; } = new List<string>();
    }
}
