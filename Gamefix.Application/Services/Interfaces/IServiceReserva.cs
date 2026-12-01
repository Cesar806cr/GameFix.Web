using Gamefix.Application.DTOs;

namespace Gamefix.Application.Services.Interfaces;

public interface IServiceReserva
{
    Task<ICollection<ReservaDTO>> ListBySucursalAsync(int sucursalId, int? clienteId = null, DateTime? fecha = null);
    Task<ICollection<ReservaDTO>> ListByClienteAsync(int clienteId, DateTime? fecha = null);
    Task<ReservaDTO?> FindByIdAsync(int id, int sucursalId);
    Task<ReservaDTO?> FindByIdForClienteAsync(int id, int clienteId);
    Task<bool> ConfirmarReservaClienteAsync(int id, int clienteId);
    Task<ReservaFormularioDTO> GetFormularioAsync(int sucursalId);
    Task<ReservaFormularioDTO> GetFormularioClienteAsync(int clienteId);
    Task<ICollection<string>> GetHorasDisponiblesAsync(int sucursalId, DateOnly fecha, int servicioId);
    Task<(bool Exito, string Mensaje)> CreateAsync(ReservaCrearDTO dto, int sucursalId, int usuarioRegistroId);
    Task<(bool Exito, string Mensaje)> CreateClienteAsync(ReservaCrearDTO dto, int clienteId);
}
