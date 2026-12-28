// Proyecto: NatSys.Web
//
// "Hoy" segun la hora de Argentina. Hace falta porque los servidores de
// Azure trabajan en hora UTC (3 horas adelante): a las 22:00 de Buenos
// Aires, para el servidor ya es el dia siguiente, y el atleta no
// encontraria el trabajo del dia.

namespace NatSys.Web
{
    public static class FechaArgentina
    {
        private static readonly TimeZoneInfo ZonaArgentina = BuscarZona();

        public static DateTime Hoy()
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ZonaArgentina).Date;
        }

        // El nombre de la zona horaria es distinto en Windows y en Linux
        private static TimeZoneInfo BuscarZona()
        {
            foreach (string id in new[] { "America/Argentina/Buenos_Aires", "Argentina Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (TimeZoneNotFoundException) { }
            }

            // Argentina no tiene horario de verano: UTC-3 todo el año
            return TimeZoneInfo.CreateCustomTimeZone("Argentina", TimeSpan.FromHours(-3), "Argentina", "Argentina");
        }
    }
}
