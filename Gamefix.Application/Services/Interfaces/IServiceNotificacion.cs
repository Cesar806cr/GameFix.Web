using Gamefix.Application.DTOs;

namespace Gamefix.Application.Services.Interfaces;

public interface IServiceNotificacion
{
    Task<ICollection<NotificacionDTO>> ListByClienteAsync(int clienteId);
    Task<int> ProcesarRecordatoriosPendientesAsync(
        DateTime fechaHora,
        CancellationToken cancellationToken);
}
