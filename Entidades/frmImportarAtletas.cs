// Proyecto: NatSys.UI
// Iteracion 2 - Importacion de atletas desde Excel
//
// Dos pasos: descargar la plantilla y, una vez completada, importarla.
// Abajo se listan las filas que no se pudieron cargar y por que.

using System.IO;
using NatSys.BLL;

namespace NatSys.UI
{
    public partial class frmImportarAtletas : Form
    {
        public frmImportarAtletas()
        {
            InitializeComponent();
            AjustesVentana.Activar(this, abrirMaximizada: false); // tamaño, lugar y maximizado
        }

        private void btnDescargarPlantilla_Click(object sender, EventArgs e)
        {
            using var dialogo = new SaveFileDialog
            {
                Title = "Guardar la plantilla de atletas",
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = "Plantilla_atletas.xlsx"
            };

            if (dialogo.ShowDialog() != DialogResult.OK) return;

            try
            {
                // La hoja Pruebas de la plantilla lleva los nombres tal como
                // estan en el sistema, para copiarlos sin errores de tipeo
                var nombresPruebas = GestorPruebas.GetInstancia().ObtenerTodas()
                    .Select(p => p.Nombre)
                    .ToList();

                PlanillaAtletas.GenerarPlantilla(dialogo.FileName, nombresPruebas);

                MessageBox.Show("Plantilla guardada. Completala con una fila por atleta y después importala con \"Elegir archivo e importar\".",
                    "Listo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (IOException)
            {
                MessageBox.Show("No se pudo guardar la plantilla. Si ese archivo está abierto en Excel, cerralo y volvé a intentar.",
                    "No se pudo guardar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnImportar_Click(object sender, EventArgs e)
        {
            using var dialogo = new OpenFileDialog
            {
                Title = "Elegí la planilla de atletas completada",
                Filter = "Excel (*.xlsx)|*.xlsx"
            };

            if (dialogo.ShowDialog() != DialogResult.OK) return;

            List<FilaImportacionAtleta> filas;
            try
            {
                filas = PlanillaAtletas.LeerFilas(dialogo.FileName);
            }
            catch (IOException)
            {
                // Excel bloquea el archivo mientras esta abierto
                MessageBox.Show("No se pudo leer el archivo. Si está abierto en Excel, cerralo y volvé a intentar.",
                    "No se pudo leer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            catch (ArgumentException ex)
            {
                // Falta una columna obligatoria
                MessageBox.Show(ex.Message, "Planilla incompleta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            catch (Exception)
            {
                // ClosedXML no pudo abrirlo: no es un .xlsx o esta dañado
                MessageBox.Show("El archivo no es una planilla de Excel válida.",
                    "No se pudo leer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (filas.Count == 0)
            {
                MessageBox.Show("La planilla no tiene atletas cargados.", "Aviso");
                return;
            }

            ResultadoImportacionAtletas resultado;
            Cursor = Cursors.WaitCursor; // con muchos atletas puede tardar unos segundos
            try
            {
                resultado = GestorAtleta.GetInstancia().ImportarAtletas(filas);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            MostrarResultado(resultado);
        }

        private void MostrarResultado(ResultadoImportacionAtletas resultado)
        {
            string texto = resultado.Importados == 1
                ? "Se importó 1 atleta."
                : $"Se importaron {resultado.Importados} atletas.";

            if (resultado.Errores.Any())
                texto += $" {resultado.Errores.Count} fila(s) con errores: corregilas en el Excel y volvé a importarlo" +
                         " (los que ya se cargaron no se duplican).";

            lblResultado.Text = texto;

            lstErrores.Items.Clear();
            foreach (string error in resultado.Errores)
                lstErrores.Items.Add(error);
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
