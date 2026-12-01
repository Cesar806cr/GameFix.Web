using Gamefix.Infraestructure.Models;

namespace Gamefix.Infraestructure.Repository.Interfaces;

public interface IRepositoryReserva
{
    Task<ICollection<Reserva>> ListBySucursalAsync(int sucursalId, int? clienteId = null, DateTime? fecha = null);
    Task<ICollection<Reserva>> ListByClienteAsync(int clienteId, DateTime? fecha = null);
    Task<Reserva?> FindByIdAsync(int id, int sucursalId);
    Task<Reserva?> FindByIdForClienteAsync(int id, int clienteId);
    Task<bool> ConfirmarReservaClienteAsync(int id, int clienteId);
    Task<ICollection<Usuario>> ListClientesAsync();
    Task<Usuario?> FindClienteAsync(int clienteId);
    Task<ICollection<Servicio>> ListServiciosAsync();
    Task<ICollection<Sucursal>> ListSucursalesActivasAsync();
    Task<Sucursal?> FindSucursalAsync(int sucursalId);
    Task<string> GenerateProformaNumeroAsync();
    Task<string> GenerateReservaCodigoAsync();
    Task<bool> HorarioDisponibleAsync(int sucursalId, DateTime inicio, DateTime fin);
    Task AddAsync(Reserva reserva, Factura proforma);
}
