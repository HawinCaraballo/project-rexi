using System.Diagnostics;
using OpenTelemetry;

namespace Rexi.API.Infrastructure;

/// <summary>
/// Descarta las consultas a PostgreSQL que no cuelgan de una petición: el sondeo de Hangfire, los trabajadores
/// en segundo plano y las migraciones generan miles al día sin valor para diagnosticar y encarecen la ingesta.
/// Las consultas hechas dentro de una petición HTTP sí se envían, como dependencias de esa petición.
/// </summary>
public sealed class TelemetryNoiseFilter : BaseProcessor<Activity>
{
    public override void OnStart(Activity activity)
    {
        if (activity.Source.Name == "Npgsql" && activity.Parent is null && activity.ParentSpanId == default)
        {
            activity.IsAllDataRequested = false;
            activity.ActivityTraceFlags &= ~ActivityTraceFlags.Recorded;
        }
    }
}
