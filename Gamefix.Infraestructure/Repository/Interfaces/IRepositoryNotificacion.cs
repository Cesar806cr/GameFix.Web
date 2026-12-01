using Gamefix.Infraestructure.Models;

namespace Gamefix.Infraestructure.Repository.Interfaces;

public interface IRepositoryNotificacion
{
    Task<ICollection<Notificacion>> ListByClienteAsync(int clienteId);
    Task<int> PublicarRecordatoriosPendientesAsync(
        DateTime fechaHora,
        CancellationToken cancellationToken);
}
