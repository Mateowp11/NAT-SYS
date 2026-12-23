// Proyecto: NatSys.UI

using System.Linq;
using NatSys.BLL;

namespace NatSys.UI
{
    public partial class frmAtletas : Form
    {
        public frmAtletas()
        {
            InitializeComponent();
            AjustesVentana.Activar(this, abrirMaximizada: true); // tamaño, lugar y maximizado
            CargarAtletas();
        }

        private void CargarAtletas()
        {
            var atletas = GestorAtleta.GetInstancia().ObtenerTodos();

            // Proyectamos solo lo que queremos mostrar en la grilla - el
            // DataGridView genera las columnas solo con AutoGenerateColumns
            var filas = atletas.Select(a => new
            {
                Id = a.IdPersona,
                Nombre = a.GetNombreCompleto(),
                a.Categoria,
                a.Estado
            }).ToList();

            dgvAtletas.DataSource = filas;

            if (dgvAtletas.Columns["Id"] != null)
                dgvAtletas.Columns["Id"].Visible = false;
        }

        private void btnNuevo_Click(object sender, EventArgs e)
        {
            var frmAlta = new frmAtletaAlta();
            if (frmAlta.ShowDialog() == DialogResult.OK)
            {
                CargarAtletas();
            }
        }

        private void btnModificar_Click(object sender, EventArgs e)
        {
            if (dgvAtletas.CurrentRow == null)
            {
                MessageBox.Show("Seleccioná un atleta de la lista.", "Aviso");
                return;
            }

            int idAtleta = (int)dgvAtletas.CurrentRow.Cells["Id"].Value;
            var atleta = GestorAtleta.GetInstancia().ObtenerPorId(idAtleta);

            var frmEditar = new frmAtletaAlta(atleta);
            if (frmEditar.ShowDialog() == DialogResult.OK)
            {
                CargarAtletas();
            }
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            if (dgvAtletas.CurrentRow == null)
            {
                MessageBox.Show("Seleccioná un atleta de la lista.", "Aviso");
                return;
            }

            int idAtleta = (int)dgvAtletas.CurrentRow.Cells["Id"].Value;
            bool estaActivo = dgvAtletas.CurrentRow.Cells["Estado"].Value?.ToString() == "activo";

            var confirmacion = MessageBox.Show(
                "¿Seguro que querés eliminar este atleta?",
                "Confirmar",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirmacion != DialogResult.Yes) return;

            try
            {
                GestorAtleta.GetInstancia().EliminarAtleta(idAtleta);
                MessageBox.Show("Atleta eliminado.", "Listo");
                CargarAtletas();
            }
            catch (InvalidOperationException ex)
            {
                // Si ya esta inactivo, no tiene sentido ofrecer desactivarlo
                if (!estaActivo)
                {
                    MessageBox.Show(ex.Message, "No se puede eliminar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // RF-02: si tiene marcas o planes, no se puede eliminar -
                // se ofrece desactivar en su lugar (baja logica)
                var desactivar = MessageBox.Show(
                    ex.Message + "\n\nSi lo que querés es que deje de aparecer, ¿lo desactivo en su lugar?",
                    "No se puede eliminar",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (desactivar == DialogResult.Yes)
                {
                    GestorAtleta.GetInstancia().DesactivarAtleta(idAtleta);
                    MessageBox.Show("Atleta desactivado.", "Listo");
                    CargarAtletas();
                }
            }
        }

        // Baja logica y reactivacion con un solo boton: si el atleta elegido
        // esta activo lo desactiva, y si esta inactivo lo vuelve a activar.
        // En los dos casos se conserva todo su historial (marcas y planes).
        private void btnActivarDesactivar_Click(object sender, EventArgs e)
        {
            if (dgvAtletas.CurrentRow == null)
            {
                MessageBox.Show("Seleccioná un atleta de la lista.", "Aviso");
                return;
            }

            int idAtleta = (int)dgvAtletas.CurrentRow.Cells["Id"].Value;
            string nombre = dgvAtletas.CurrentRow.Cells["Nombre"].Value?.ToString() ?? "";
            bool estaActivo = dgvAtletas.CurrentRow.Cells["Estado"].Value?.ToString() == "activo";

            string pregunta = estaActivo
                ? $"¿Desactivar a {nombre}?\n\nNo se le van a poder cargar marcas nuevas ni calcular pasajes, pero se conserva todo su historial."
                : $"¿Volver a activar a {nombre}?";

            var confirmacion = MessageBox.Show(pregunta, "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirmacion != DialogResult.Yes) return;

            if (estaActivo)
            {
                GestorAtleta.GetInstancia().DesactivarAtleta(idAtleta);
                MessageBox.Show("Atleta desactivado.", "Listo");
            }
            else
            {
                GestorAtleta.GetInstancia().ReactivarAtleta(idAtleta);
                MessageBox.Show("Atleta activado.", "Listo");
            }

            CargarAtletas();
        }

        // Abre los planes de pasajes guardados del atleta elegido, para verlos
        // o borrarlos (por ejemplo, para poder eliminar un atleta cargado por error)
        private void btnPlanes_Click(object sender, EventArgs e)
        {
            if (dgvAtletas.CurrentRow == null)
            {
                MessageBox.Show("Seleccioná un atleta de la lista.", "Aviso");
                return;
            }

            int idAtleta = (int)dgvAtletas.CurrentRow.Cells["Id"].Value;
            string nombre = dgvAtletas.CurrentRow.Cells["Nombre"].Value?.ToString() ?? "";

            var frm = new frmPlanesAtleta(idAtleta, nombre);
            frm.ShowDialog();
        }

        private void btnActualizar_Click(object sender, EventArgs e)
        {
            CargarAtletas();
        }

        // Iteracion 2: carga de muchos atletas de una vez desde un Excel.
        // Igual que "Adjuntar" en el trabajo diario: se elige el archivo y
        // listo. El formato de la planilla esta en el manual de usuario.
        private void btnImportar_Click(object sender, EventArgs e)
        {
            using var dialogo = new OpenFileDialog
            {
                Title = "Elegí la planilla de atletas",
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
                    "No se pudo importar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            catch (ArgumentException ex)
            {
                // Falta una columna obligatoria
                MessageBox.Show(ex.Message, "No se pudo importar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            catch (Exception)
            {
                // ClosedXML no pudo abrirlo: no es un .xlsx o esta dañado
                MessageBox.Show("El archivo no es una planilla de Excel válida.",
                    "No se pudo importar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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

            CargarAtletas();
            MostrarResultadoImportacion(resultado);
        }

        // Un solo mensaje con el resumen y, si hubo, las filas que fallaron.
        // Se muestran hasta 15, para que el cuadro no quede mas alto que la pantalla.
        private void MostrarResultadoImportacion(ResultadoImportacionAtletas resultado)
        {
            const int maximoErrores = 15;

            string texto = resultado.Importados == 1
                ? "Se importó 1 atleta."
                : $"Se importaron {resultado.Importados} atletas.";

            if (!resultado.Errores.Any())
            {
                MessageBox.Show(texto, "Importación terminada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            texto += "\n\nEstas filas no se cargaron:\n"
                   + string.Join("\n", resultado.Errores.Take(maximoErrores));

            if (resultado.Errores.Count > maximoErrores)
                texto += $"\n... y {resultado.Errores.Count - maximoErrores} fila(s) más con errores.";

            texto += "\n\nCorregilas en el Excel y volvé a importarlo: los atletas que ya se cargaron no se duplican.";

            MessageBox.Show(texto, "Importación terminada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void btnVolver_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        // Doble clic en una fila = Modificar. El encabezado tiene RowIndex -1
        // y se ignora, asi no se dispara al ordenar columnas.
        private void dgvAtletas_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
                btnModificar.PerformClick();
        }
    }
}