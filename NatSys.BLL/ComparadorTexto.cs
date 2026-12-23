// Proyecto: NatSys.BLL
//
// Para comparar textos escritos por personas sin que importen las
// mayusculas, los acentos ni los espacios de mas:
//     "  Martín  Pérez " y "martin perez" quedan iguales.
// Lo usa la importacion de atletas para reconocer a los que ya estan
// cargados, los nombres de las pruebas y los encabezados del Excel.

using System.Globalization;
using System.Text;

namespace NatSys.BLL
{
    public static class ComparadorTexto
    {
        public static string Normalizar(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return "";

            // FormD separa cada letra de su acento ("í" pasa a "i" + "´"),
            // y despues se descartan los acentos sueltos
            string separado = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);

            var resultado = new StringBuilder();
            bool espacioAnterior = false;
            foreach (char c in separado)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                    continue;

                // varios espacios seguidos cuentan como uno
                if (char.IsWhiteSpace(c))
                {
                    if (!espacioAnterior) resultado.Append(' ');
                    espacioAnterior = true;
                    continue;
                }

                resultado.Append(c);
                espacioAnterior = false;
            }

            return resultado.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
