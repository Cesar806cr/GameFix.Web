using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Models;

namespace Gamefix.Infraestructure.Repository.Interfaces;

public interface IRepositoryReserva
{
    Task<ICollection<Reserva>> ListAsync(
        int? sucursalId,
        int? clienteId = null,
        DateTime? fecha = null,
        int? estadoReservaId = null,
        int? servicioId = null);
    Task<ICollection<Reserva>> ListPorRangoAsync(
        DateTime desde, DateTime? hastaExclusiva, int? sucursalId, int? estadoReservaId);
    Task<IReadOnlyList<ReservaPorEstadoResultado>> ObtenerReservasPorEstadoAsync(
        DateTime desde,
        DateTime hasta,
        int? sucursalId);
    Task<ICollection<Reserva>> ListByClienteAsync(int clienteId, DateTime? fecha = null);
    Task<Reserva?> FindByIdAsync(int id, int? sucursalId);
    Task<Reserva?> FindByIdForClienteAsync(int id, int clienteId);
    Task<bool> ConfirmarReservaClienteAsync(int id, int clienteId);
    Task<ICollection<Usuario>> ListClientesAsync();
    Task<Usuario?> FindClienteAsync(int clienteId);
    Task<ICollection<Servicio>> ListServiciosAsync();
    Task<ICollection<EstadoReserva>> ListEstadosAsync();
    Task<ICollection<Sucursal>> ListSucursalesActivasAsync();
    Task<Sucursal?> FindSucursalAsync(int sucursalId);
    Task<string> GenerateProformaNumeroAsync();
    Task<string> GenerateReservaCodigoAsync();
    Task<IReadOnlyCollection<int>> ListHorasInicioRepetidasAsync(int sucursalId, DateOnly fecha);
    Task<bool> HorarioDisponibleAsync(
        int sucursalId,
        DateTime inicio,
        DateTime fin,
        int? excluirReservaId = null);
    Task AddAsync(Reserva reserva, Factura proforma);
    Task<bool> CambiarEstadoAsync(
        int reservaId,
        int? sucursalId,
        int? clienteId,
        int estadoReservaId);
    Task<bool> ReprogramarAsync(
        int reservaId,
        int sucursalId,
        int usuarioReprogramoId,
        Servicio servicio,
        DateTime inicio,
        DateTime fin,
        string motivo,
        int estadoReservaId,
        DateTime fechaCambio);
}
