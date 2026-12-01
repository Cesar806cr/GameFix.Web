using Cronos;
using Gamefix.Application.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Gamefix.Web.BackgroundServices;

public sealed class ProcesarRecordatoriosCronService : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<ProcesarRecordatoriosCronService> _logger;
    private readonly CronExpression _cronExpression;
    private readonly TimeZoneInfo _zonaHoraria;

    public ProcesarRecordatoriosCronService(
        IServiceScopeFactory serviceScopeFactory,
        IConfiguration configuration,
        ILogger<ProcesarRecordatoriosCronService> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;

        // Leer la programación de appsettings.json; usar 08:00 diario como respaldo.
        var expresionCron =
            configuration["TareasProgramadas:RecordatoriosReserva:Cron"]
            ?? "0 8 * * *";

        _cronExpression = CronExpression.Parse(expresionCron);
        _zonaHoraria = ObtenerZonaHorariaCostaRica();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "La tarea diaria de recordatorios de reservas inició.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var ahoraUtc = DateTimeOffset.UtcNow;

            // Paso 1: Cronos calcula la próxima ejecución usando la zona de Costa Rica.
            var siguienteEjecucion =
                _cronExpression.GetNextOccurrence(ahoraUtc, _zonaHoraria);

            if (siguienteEjecucion is null)
            {
                _logger.LogWarning(
                    "No fue posible calcular la próxima ejecución de recordatorios.");
                return;
            }

            var tiempoEspera = siguienteEjecucion.Value - ahoraUtc;
            try
            {
                if (tiempoEspera > TimeSpan.Zero)
                    await Task.Delay(tiempoEspera, stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                // Paso 2: se crea un scope para resolver servicios que usan DbContext.
                await using var scope =
                    _serviceScopeFactory.CreateAsyncScope();

                var servicioNotificacion =
                    scope.ServiceProvider
                        .GetRequiredService<IServiceNotificacion>();

                // Paso 3: se procesan y publican en la aplicación los avisos vencidos.
                var ahoraCostaRica = TimeZoneInfo.ConvertTime(
                    DateTimeOffset.UtcNow,
                    _zonaHoraria);

                var cantidadPublicada =
                    await servicioNotificacion.ProcesarRecordatoriosPendientesAsync(
                        ahoraCostaRica.DateTime,
                        stoppingToken);

                _logger.LogInformation(
                    "La tarea publicó {Cantidad} recordatorios internos.",
                    cantidadPublicada);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Ocurrió un error al procesar recordatorios de reservas.");
            }
        }

        _logger.LogInformation(
            "La tarea diaria de recordatorios de reservas finalizó.");
    }

    private static TimeZoneInfo ObtenerZonaHorariaCostaRica()
    {
        // Los identificadores de zona horaria varían entre Linux y Windows.
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                "Central America Standard Time");
        }
    }
}
