using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Infraestructure.Repository.Interfaces;

namespace Gamefix.Application.Services.Implementations;

public class ServiceNotificacion : IServiceNotificacion
{
    private readonly IRepositoryNotificacion _repository;

    public ServiceNotificacion(IRepositoryNotificacion repository)
    {
        _repository = repository;
    }

    // Preparar los recordatorios internos para mostrarlos en el portal del cliente.
    public async Task<ICollection<NotificacionDTO>> ListByClienteAsync(int clienteId)
    {
        var notificaciones = await _repository.ListByClienteAsync(clienteId);

        return notificaciones
            .Select(notificacion => new NotificacionDTO
            {
                NotificacionId = notificacion.NotificacionId,
                ReservaId = notificacion.ReservaId,
                Mensaje = notificacion.Mensaje,
                FechaEnviada = notificacion.FechaEnviada ?? notificacion.FechaProgramada,
                CodigoReserva = notificacion.Reserva.CodigoReserva,
                FechaHoraInicio = notificacion.Reserva.FechaHoraInicio,
                SucursalNombre = notificacion.Reserva.Sucursal.Nombre,
                ServicioNombre = notificacion.Reserva.Servicio.Nombre
            })
            .ToList();
    }

    // Delegar al repositorio el procesamiento diario de los recordatorios vencidos.
    public Task<int> ProcesarRecordatoriosPendientesAsync(
        DateTime fechaHora,
        CancellationToken cancellationToken) =>
        _repository.PublicarRecordatoriosPendientesAsync(
            fechaHora,
            cancellationToken);
}
