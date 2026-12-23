// Proyecto: NatSys.BLL
// Iteracion 2 - RF-09 / CU-08 Cargar resultados de la sesion (nucleo)
//
// Sigue el diagrama de secuencias de CU-08 desde el mensaje 12. Los
// trabajos del dia (mensajes 2 a 7) los busca GestorTrabajoDiario.
//
// Singleton, igual que el resto de los gestores.

using System;
using System.Collections.Generic;
using System.Linq;
using NatSys.DAL;
using NatSys.Entidades;

namespace NatSys.BLL
{
    public class GestorResultado
    {
        private static GestorResultado? _instancia;
        private readonly DALResultados _resultadoDAL;
        private readonly DALAtletas _atletaDAL;

        private GestorResultado(string connectionString)
        {
            _resultadoDAL = new DALResultados(connectionString);
            _atletaDAL = new DALAtletas(connectionString);
        }

        public static void Inicializar(string connectionString)
        {
            if (_instancia == null)
                _instancia = new GestorResultado(connectionString);
        }

        public static GestorResultado GetInstancia()
        {
            if (_instancia == null)
                throw new InvalidOperationException("GestorResultado no fue inicializado.");
            return _instancia;
        }

        // Mensaje 12. CU-08 paso 4 (PE-01): si devuelve algo, el atleta ya
        // cargo ese trabajo y la pantalla precarga sus tiempos (CU-08-EXT-01)
        public List<Resultado> GetResultadosPrevios(int idAtleta, List<Bloque> bloques)
        {
            var idsBloques = bloques.Select(b => b.IdBloque).ToList();
            if (!idsBloques.Any())
                return new List<Resultado>();

            return _resultadoDAL.ObtenerResultados(idAtleta, idsBloques);
        }

        // Mensaje 20. CU-08 pasos 8 y 9.
        //
        // tiemposPorBloque: para cada IdBloque, los tiempos en orden de
        // repeticion, tal como los escribio el atleta. Un texto vacio es una
        // repeticion sin cargar: { "32.50", "", "33.10" } = repeticiones 1 y 3.
        public bool GuardarResultados(int idAtleta, Dictionary<int, List<string>> tiemposPorBloque)
        {
            // Primero se valida TODO y recien despues se guarda: si algo esta
            // mal, no queda nada guardado a medias
            var todos = tiemposPorBloque.Values.SelectMany(t => t).ToList();

            // CA-03
            if (!ValidarAlMenosUnTiempo(todos))
                throw new ArgumentException("Cargá al menos un tiempo para enviar.");

            // CA-02
            if (!ValidarFormato(todos))
                throw new ArgumentException(MotorPasajes.MensajeFormatoTiempo);

            // Cada bloque tiene que ser de un trabajo de los grupos del atleta,
            // y no puede traer mas tiempos que repeticiones
            var bloques = _resultadoDAL.ObtenerBloquesDelAtleta(idAtleta, tiemposPorBloque.Keys.ToList())
                .ToDictionary(b => b.IdBloque);

            foreach (var (idBloque, textos) in tiemposPorBloque)
            {
                if (!bloques.TryGetValue(idBloque, out Bloque? bloque))
                    throw new ArgumentException("Uno de los bloques no pertenece a un trabajo de tus grupos.");

                if (textos.Count > bloque.Repeticiones)
                    throw new ArgumentException($"El bloque \"{bloque.Descripcion}\" tiene {bloque.Repeticiones} repeticiones.");
            }

            var atleta = _atletaDAL.ObtenerPorId(idAtleta)
                ?? throw new ArgumentException("El atleta no existe.");
            var motor = MotorPasajes.GetInstancia();

            // loop [por cada bloque con tiempos cargados]
            foreach (var (idBloque, textos) in tiemposPorBloque)
            {
                // loop [por cada tiempo]: new(nroRepeticion, tiempo). El numero
                // de repeticion es la posicion en la lista, asi una carga
                // parcial puede tener huecos (repeticiones 1 y 3)
                var tiempos = new List<TiempoRepeticion>();
                for (int i = 0; i < textos.Count; i++)
                {
                    if (string.IsNullOrWhiteSpace(textos[i]))
                        continue;

                    tiempos.Add(new TiempoRepeticion(i + 1, motor.ConvertirASegundos(textos[i].Trim())));
                }

                var resultadoExistente = _resultadoDAL.ObtenerResultado(idAtleta, idBloque);

                if (!tiempos.Any())
                {
                    // Al corregir, el atleta borro todos los tiempos de este
                    // bloque: el resultado deja de existir
                    if (resultadoExistente != null)
                        _resultadoDAL.Eliminar(resultadoExistente.IdResultado);
                    continue;
                }

                string estado = CalcularEstado(tiempos, bloques[idBloque].Repeticiones);

                if (resultadoExistente != null)
                {
                    // alt [resultadoExistente != null]: CU-08-EXT-01, se corrige
                    resultadoExistente.SetTiempos(tiempos, estado);
                    _resultadoDAL.Actualizar(resultadoExistente);
                }
                else
                {
                    // [else]: primera carga de este bloque
                    var resultado = new Resultado(atleta, estado) { IdBloque = idBloque };
                    resultado.SetTiempos(tiempos, estado);
                    _resultadoDAL.Agregar(resultado);
                }
            }

            return true;
        }

        // Mensaje 21. Los vacios no cuentan (son repeticiones sin cargar).
        // 00.00 no es un tiempo valido, igual que en las marcas.
        private bool ValidarFormato(List<string> tiempos)
        {
            var motor = MotorPasajes.GetInstancia();
            return tiempos
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .All(t => motor.ValidarFormatoTiempo(t.Trim()) && motor.ConvertirASegundos(t.Trim()) > 0);
        }

        // Mensaje 22
        private bool ValidarAlMenosUnTiempo(List<string> tiempos)
        {
            return tiempos.Any(t => !string.IsNullOrWhiteSpace(t));
        }

        // Mensaje 25: Completo si cargo todas las repeticiones del bloque
        private string CalcularEstado(List<TiempoRepeticion> tiempos, int repeticiones)
        {
            return tiempos.Count >= repeticiones ? Resultado.EstadoCompleto : Resultado.EstadoParcial;
        }
    }
}
