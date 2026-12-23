// Proyecto: NatSys.DAL
// Iteracion 2 - RF-09 / CU-08 Cargar resultados de la sesion (nucleo)
//
// Cada metodo es un mensaje del diagrama de secuencias de CU-08 hacia SISTEMA.

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using NatSys.Entidades;

namespace NatSys.DAL
{
    public class DALResultados
    {
        private readonly string _connectionString;

        public DALResultados(string connectionString)
        {
            _connectionString = connectionString;
        }

        // Mensaje 13 (getResultados): lo que el atleta ya cargo sobre esos
        // bloques, con los tiempos en orden de repeticion. Con esto la
        // pantalla precarga los tiempos al corregir (CU-08-EXT-01).
        public List<Resultado> ObtenerResultados(int idAtleta, List<int> idsBloques)
        {
            using var contexto = new NatSysDbContext(_connectionString);
            return contexto.Resultados
                .Include(r => r.Tiempos.OrderBy(t => t.NroRepeticion))
                .Where(r => r.IdAtleta == idAtleta && idsBloques.Contains(r.IdBloque))
                .AsNoTracking()
                .ToList();
        }

        // Mensaje 26 (getResultado): el unico resultado del atleta en ese
        // bloque, o null si todavia no cargo nada
        public Resultado? ObtenerResultado(int idAtleta, int idBloque)
        {
            using var contexto = new NatSysDbContext(_connectionString);
            return contexto.Resultados
                .Include(r => r.Tiempos)
                .AsNoTracking()
                .FirstOrDefault(r => r.IdAtleta == idAtleta && r.IdBloque == idBloque);
        }

        // De los bloques pedidos, solo los que son de trabajos de algun grupo
        // del atleta. Asi nadie puede cargar tiempos en el trabajo de otro
        // grupo aunque mande a mano el Id de un bloque ajeno.
        public List<Bloque> ObtenerBloquesDelAtleta(int idAtleta, List<int> idsBloques)
        {
            using var contexto = new NatSysDbContext(_connectionString);

            // Estas dos consultas no se ejecutan aca: EF las arma como
            // subconsultas de la de abajo, y va una sola consulta a la base
            var idsGrupos = contexto.GruposEntrenamiento
                .Where(g => g.Atletas.Any(a => a.IdPersona == idAtleta))
                .Select(g => g.IdGrupoEntrenamiento);

            var idsTrabajos = contexto.TrabajosDiarios
                .Where(t => idsGrupos.Contains(t.IdGrupoEntrenamiento))
                .Select(t => t.IdTrabajo);

            return contexto.Bloques
                .Where(b => idsBloques.Contains(b.IdBloque) && idsTrabajos.Contains(b.IdTrabajo))
                .AsNoTracking()
                .ToList();
        }

        // Mensaje 32 (insert): el resultado ya trae su IdBloque y sus tiempos
        public void Agregar(Resultado resultado)
        {
            using var contexto = new NatSysDbContext(_connectionString);

            // El atleta ya existe en la base: alcanza con IdAtleta. Si quedara
            // el objeto, EF intentaria insertarlo de nuevo.
            resultado.Atleta = null!;

            contexto.Resultados.Add(resultado);
            contexto.SaveChanges();
        }

        // Mensaje 29 (update): deja guardados exactamente los tiempos nuevos.
        // Se compara repeticion por repeticion: la que sigue se actualiza, la
        // que ya no esta se borra y la nueva se agrega. (Borrar todo y volver
        // a insertar podria chocar con el indice unico IdResultado +
        // NroRepeticion dentro del mismo SaveChanges.)
        public void Actualizar(Resultado resultado)
        {
            using var contexto = new NatSysDbContext(_connectionString);

            var guardado = contexto.Resultados
                .Include(r => r.Tiempos)
                .First(r => r.IdResultado == resultado.IdResultado);

            var nuevos = resultado.Tiempos.ToDictionary(t => t.NroRepeticion);

            foreach (var viejo in guardado.Tiempos.ToList())
            {
                if (nuevos.TryGetValue(viejo.NroRepeticion, out var nuevo))
                {
                    viejo.Tiempo = nuevo.Tiempo;           // la repeticion sigue: se corrige el tiempo
                    nuevos.Remove(viejo.NroRepeticion);
                }
                else
                {
                    contexto.TiemposRepeticion.Remove(viejo); // la repeticion se borro
                }
            }

            foreach (var nuevo in nuevos.Values)              // repeticiones que antes no estaban
                guardado.Tiempos.Add(new TiempoRepeticion(nuevo.NroRepeticion, nuevo.Tiempo));

            guardado.Estado = resultado.Estado;
            guardado.FechaCarga = resultado.FechaCarga;

            contexto.SaveChanges();
        }

        // Una correccion en la que el atleta borro todos los tiempos de un
        // bloque. Los tiempos se borran solos (composicion: cascada).
        public void Eliminar(int idResultado)
        {
            using var contexto = new NatSysDbContext(_connectionString);
            var resultado = contexto.Resultados.Find(idResultado);
            if (resultado == null) return;

            contexto.Resultados.Remove(resultado);
            contexto.SaveChanges();
        }
    }
}
