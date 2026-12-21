// Proyecto: NatSys.UI
// Proyecto: NatSys.UI

using NatSys.BLL;
using NatSys.Entidades;

namespace NatSys.UI
{
    public partial class frmMenuPrincipal : Form
    {
        private readonly Sesion _sesion;

        public frmMenuPrincipal(Sesion sesion)
        {
            InitializeComponent();
            AjustesVentana.Activar(this, abrirMaximizada: false); // tamaño, lugar y maximizado
            _sesion = sesion;
            lblBienvenida.Text = $"Bienvenido/a, {_sesion.Usuario?.Persona?.GetNombreCompleto()}";

            AplicarPermisosPorRol();
        }

        // Restriccion por tipo de Persona (Atleta no gestiona nada) MAS
        // el permiso especifico para Usuarios/Grupos - eso ya no depende
        // de ser Entrenador, sino de pertenecer al grupo Administradores.
        private void AplicarPermisosPorRol()
        {
            bool esEntrenador = _sesion.Usuario?.Persona is Entrenador;
            var seguridad = GestorSeguridad.GetInstancia();

            btnGestorTorneos.Enabled = esEntrenador;
            btnGestorAtletas.Enabled = esEntrenador;
            btnGestorMarcas.Enabled = esEntrenador;
            btnCalcularPasajes.Enabled = esEntrenador;

            // Las opciones de administracion (permisos 6 y 7, que solo tiene el
            // grupo Administradores) directamente no se muestran a quien no
            // las puede usar: no tiene sentido verlas deshabilitadas.
            bool puedeGestionarUsuarios = esEntrenador
                && seguridad.VerificarPermiso(_sesion.Usuario, "GESTIONAR_USUARIOS");
            bool puedeGestionarGrupos = esEntrenador
                && seguridad.VerificarPermiso(_sesion.Usuario, "GESTIONAR_GRUPOS");

            btnGestorUsuarios.Visible = puedeGestionarUsuarios;
            btnGestorGrupos.Visible = puedeGestionarGrupos;

            // btnReportes y btnCambiarClave quedan habilitados para todos los
            // que inician sesion (administrador y entrenadores). Los atletas no
            // usan la aplicacion de escritorio: en la iteracion 2 cargan sus
            // tiempos desde la web.

            // Iteracion 2: el modulo de entrenamiento se abre si el usuario
            // tiene alguno de sus dos permisos (cada boton de adentro se
            // habilita con el suyo, en frmMenuEntrenamiento)
            btnEntrenamiento.Enabled = esEntrenador
                && (seguridad.VerificarPermiso(_sesion.Usuario, "GESTIONAR_GRUPOS_ENTRENAMIENTO")
                    || seguridad.VerificarPermiso(_sesion.Usuario, "CARGAR_TRABAJOS"));

            // La fila de abajo se vuelve a centrar con los botones que quedaron.
            // Se arma la lista con los mismos bool de arriba y no preguntando
            // boton.Visible: mientras la ventana no se muestra, Visible da
            // false para todos sus controles, aunque esten marcados visibles.
            var filaInferior = new List<Button>();
            if (puedeGestionarUsuarios) filaInferior.Add(btnGestorUsuarios);
            if (puedeGestionarGrupos) filaInferior.Add(btnGestorGrupos);
            filaInferior.Add(btnCambiarClave);
            filaInferior.Add(btnSalir);

            CentrarFila(filaInferior);
        }

        // Pone los botones uno al lado del otro, centrados en el ancho de la
        // ventana, con la misma separacion que tienen en el diseño. Como los
        // botones tienen Anchor = None, al agrandar o maximizar la ventana se
        // mueven juntos y la fila sigue centrada.
        private void CentrarFila(List<Button> botones)
        {
            // La separacion se mide del diseño (antes de mover nada), asi
            // sigue siendo correcta aunque la letra agrande la ventana
            int separacion = btnGestorGrupos.Left - btnGestorUsuarios.Right;

            int anchoFila = botones.Sum(b => b.Width) + separacion * (botones.Count - 1);
            int x = (ClientSize.Width - anchoFila) / 2;

            foreach (var boton in botones)
            {
                boton.Left = x;
                x += boton.Width + separacion;
            }
        }

        // Iteracion 2: grupos de entrenamiento (CU-06) y trabajos diarios (CU-07)
        private void btnEntrenamiento_Click(object sender, EventArgs e)
        {
            var frm = new frmMenuEntrenamiento(_sesion);
            frm.ShowDialog();
        }

        // Abre la gestion de atletas
        private void btnGestorAtletas_Click(object sender, EventArgs e)
        {
            var frm = new frmAtletas();
            frm.ShowDialog();
        }

        private void btnGestorTorneos_Click(object sender, EventArgs e)
        {
            var frm = new frmTorneos();
            frm.ShowDialog();
        }

        private void btnGestorMarcas_Click(object sender, EventArgs e)
        {
            var frm = new frmMarcas();
            frm.ShowDialog();
        }

        // CU-01: el plan se guarda a nombre del entrenador que inicio sesion,
        // por eso se lo pasamos a la pantalla.
        private void btnCalcularPasajes_Click(object sender, EventArgs e)
        {
            var entrenador = _sesion.Usuario?.Persona as Entrenador;
            if (entrenador == null) return; // el boton ya esta deshabilitado para quien no es entrenador

            var frm = new frmCalcularPasajes(entrenador);
            frm.ShowDialog();
        }

        // RF-06: menu con los dos reportes
        private void btnReportes_Click(object sender, EventArgs e)
        {
            var frm = new frmReportes();
            frm.ShowDialog();
        }

        private void btnGestorUsuarios_Click(object sender, EventArgs e)
        {
            var frm = new frmUsuarios();
            frm.ShowDialog();
        }

        private void btnGestorGrupos_Click(object sender, EventArgs e)
        {
            var frm = new frmGrupos();
            frm.ShowDialog();
        }

        // RF-05.5: cualquier usuario puede cambiar su propia contraseña
        private void btnCambiarClave_Click(object sender, EventArgs e)
        {
            if (_sesion.Usuario == null) return;

            using var frm = new frmCambiarClave(_sesion.Usuario);
            frm.ShowDialog(this);
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            GestorSeguridad.GetInstancia().CerrarSesion(_sesion);
            Application.Exit();
        }
    }
}