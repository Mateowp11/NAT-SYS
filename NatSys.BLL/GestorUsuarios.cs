// Proyecto: NatSys.BLL / Seguridad
//
// Nota de diseño: AgregarUsuario recibe el Id de una Persona que YA existe
// (un Atleta o un Entrenador). Dar de alta al nadador/entrenador es
// responsabilidad de GestorAtleta (RF-02) - un paso previo y separado.
// Esto sigue el flujo real del club: primero se registra al nadador, y
// despues, si necesita acceso al sistema, se le crea su usuario y clave.

using System;
using System.Collections.Generic;
using System.Linq;
using NatSys.DAL;
using NatSys.Entidades;

namespace NatSys.BLL
{
    public class GestorUsuarios
    {
        private static GestorUsuarios? _instancia;
        private readonly DALUsuarios _usuarioDAL;

        private GestorUsuarios(string connectionString)
        {
            _usuarioDAL = new DALUsuarios(connectionString);
        }

        public static void Inicializar(string connectionString)
        {
            if (_instancia == null)
                _instancia = new GestorUsuarios(connectionString);
        }

        public static GestorUsuarios GetInstancia()
        {
            if (_instancia == null)
                throw new InvalidOperationException("GestorUsuarios no fue inicializado.");
            return _instancia;
        }

        public List<Usuario> ObtenerTodos() => _usuarioDAL.ObtenerTodos();

        public void AgregarUsuario(
            int idPersona,
            string nombreUsuario,
            string claveInicial,
            string preguntaSeguridad,
            string respuestaSeguridad,
            List<int> idsGruposIniciales)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ArgumentException("El nombre de usuario es obligatorio.");

            if (_usuarioDAL.ObtenerPorNombreUsuario(nombreUsuario) != null)
                throw new ArgumentException("Ya existe un usuario con ese nombre.");

            if (!PasswordHasher.CumpleRequisitos(claveInicial, out string mensajeError))
                throw new ArgumentException(mensajeError);

            var usuario = new Usuario
            {
                IdPersona = idPersona,
                NombreUsuario = nombreUsuario,
                Clave = PasswordHasher.HashPassword(claveInicial),
                Estado = "activo",
                IntentosFallidos = 0,
                PreguntaSeguridad = preguntaSeguridad,
                RespuestaSeguridadHash = PasswordHasher.HashPassword(
                    respuestaSeguridad.Trim().ToLowerInvariant())
            };

            _usuarioDAL.CrearUsuario(usuario, idsGruposIniciales);
        }

        // Crea un Entrenador nuevo junto con su Usuario, para cuando no
        // hay un Atleta existente al que asignarle el acceso.
        public void AgregarUsuarioEntrenador(
            string nombre,
            string apellido,
            string especialidad,
            string nombreUsuario,
            string claveInicial,
            string preguntaSeguridad,
            string respuestaSeguridad)
        {
            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(apellido))
                throw new ArgumentException("El nombre y el apellido son obligatorios.");

            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ArgumentException("El nombre de usuario es obligatorio.");

            if (_usuarioDAL.ObtenerPorNombreUsuario(nombreUsuario) != null)
                throw new ArgumentException("Ya existe un usuario con ese nombre.");

            if (!PasswordHasher.CumpleRequisitos(claveInicial, out string mensajeError))
                throw new ArgumentException(mensajeError);

            var entrenador = new Entrenador
            {
                Nombre = nombre,
                Apellido = apellido,
                Especialidad = especialidad,
                Estado = "activo"
            };

            var usuario = new Usuario
            {
                NombreUsuario = nombreUsuario,
                Clave = PasswordHasher.HashPassword(claveInicial),
                Estado = "activo",
                IntentosFallidos = 0,
                PreguntaSeguridad = preguntaSeguridad,
                RespuestaSeguridadHash = PasswordHasher.HashPassword(
                    respuestaSeguridad.Trim().ToLowerInvariant())
            };

            _usuarioDAL.CrearEntrenadorConUsuario(entrenador, usuario);
        }

        public List<Atleta> ObtenerAtletasSinUsuario() => _usuarioDAL.ObtenerAtletasSinUsuario();

        public void ModificarUsuario(int idUsuario, string nombreUsuario, string estado)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                throw new ArgumentException("El nombre de usuario es obligatorio.");

            _usuarioDAL.ModificarUsuario(idUsuario, nombreUsuario, estado);
        }

        public void EliminarUsuario(int idUsuario)
        {
            _usuarioDAL.EliminarUsuario(idUsuario);
        }

        // Reseteo por el Administrador: a diferencia de CambiarContraseña
        // (autoservicio, en GestorSeguridad), este NO pide la clave actual
        // -el administrador tiene la potestad de forzar una nueva- y de
        // paso desbloquea la cuenta si estaba bloqueada.
        public void ResetearClave(int idUsuario, string claveNueva)
        {
            if (!PasswordHasher.CumpleRequisitos(claveNueva, out string mensajeError))
                throw new ArgumentException(mensajeError);

            _usuarioDAL.ActualizarClave(idUsuario, PasswordHasher.HashPassword(claveNueva));
            _usuarioDAL.ReactivarCuenta(idUsuario);
        }

        public void AsignarGrupo(int idUsuario, int idGrupo) => _usuarioDAL.AsignarGrupo(idUsuario, idGrupo);

        public void QuitarGrupo(int idUsuario, int idGrupo) => _usuarioDAL.QuitarGrupo(idUsuario, idGrupo);

        // ------------------------------------------------------------------
        // Iteracion 2 - Cuenta del atleta (la crea el propio atleta en la web)
        // ------------------------------------------------------------------

        // Grupo de seguridad "Atletas": lo carga la migracion con Id fijo
        // (HasData), asi que el 3 no cambia de una base a otra
        private const int IdGrupoAtletas = 3;

        // Los atletas activos que todavia no crearon su cuenta, ordenados por
        // apellido: es la lista de la pagina "Crear mi cuenta"
        public List<Atleta> ObtenerAtletasSinCuenta()
        {
            return _usuarioDAL.ObtenerAtletasSinUsuario()
                .Where(a => a.EstaActivo())
                .OrderBy(a => a.Apellido)
                .ThenBy(a => a.Nombre)
                .ToList();
        }

        // El atleta elige su nombre de la lista y una contraseña. El nombre de
        // usuario lo arma el sistema y se devuelve, para mostrarselo.
        // No hay pregunta de seguridad: si se olvida la contraseña, el
        // administrador se la resetea desde Gestion de usuarios.
        public string CrearCuentaAtleta(int idAtleta, string clave, string confirmacion)
        {
            var atleta = ObtenerAtletasSinCuenta().FirstOrDefault(a => a.IdPersona == idAtleta)
                ?? throw new ArgumentException(
                    "Elegí tu nombre de la lista. Si no aparecés, avisale a tu entrenador.");

            if (clave != confirmacion)
                throw new ArgumentException("Las dos contraseñas no coinciden.");

            // Las mismas reglas que en todo el sistema: 8 caracteres, letras y numeros
            if (!PasswordHasher.CumpleRequisitos(clave, out string mensajeError))
                throw new ArgumentException(mensajeError);

            string nombreUsuario = GenerarNombreUsuario(atleta.Nombre, atleta.Apellido);

            var usuario = new Usuario
            {
                IdPersona = atleta.IdPersona,
                NombreUsuario = nombreUsuario,
                Clave = PasswordHasher.HashPassword(clave),
                Estado = "activo",
                IntentosFallidos = 0,
                PreguntaSeguridad = "",
                RespuestaSeguridadHash = "",
                ClaveProvisoria = false
            };

            _usuarioDAL.CrearUsuario(usuario, new List<int> { IdGrupoAtletas });
            return nombreUsuario;
        }

        // nombre.apellido con el nombre y el apellido completos, sin acentos
        // ni espacios: "María José" + "García López" -> "mariajose.garcialopez".
        // Si ya existe, se le agrega un numero: mariajose.garcialopez2, 3...
        private string GenerarNombreUsuario(string nombre, string apellido)
        {
            string usuarioBase = $"{SoloLetrasYNumeros(nombre)}.{SoloLetrasYNumeros(apellido)}";

            string candidato = usuarioBase;
            int numero = 2;
            while (_usuarioDAL.ObtenerPorNombreUsuario(candidato) != null)
            {
                candidato = usuarioBase + numero;
                numero++;
            }

            return candidato;
        }

        private static string SoloLetrasYNumeros(string texto)
        {
            // ComparadorTexto ya saca acentos y pasa a minusculas ("ñ" queda "n")
            return new string(ComparadorTexto.Normalizar(texto).Where(char.IsLetterOrDigit).ToArray());
        }
    }
}