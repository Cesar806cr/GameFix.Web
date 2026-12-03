using Gamefix.Application.DTOs;

namespace Gamefix.Application.Services.Interfaces;

public interface IServiceReserva
{
    Task<ICollection<ReservaDTO>> ListAsync(
        int? sucursalId,
        int? clienteId = null,
        DateTime? fecha = null,
        int? estadoReservaId = null,
        int? servicioId = null);
    Task<ICollection<ReservaDTO>> ListByClienteAsync(int clienteId, DateTime? fecha = null);
    Task<ReservaDTO?> FindByIdAsync(int id, int? sucursalId);
    Task<ReservaDTO?> FindByIdForClienteAsync(int id, int clienteId);
    Task<bool> ConfirmarReservaClienteAsync(int id, int clienteId);
    Task<ReservaFormularioDTO> GetFormularioAsync(int sucursalId);
    Task<ReservaFormularioDTO> GetFormularioClienteAsync(int clienteId);
    Task<ReservaFiltrosDTO> GetFiltrosAsync();
    Task<ICollection<string>> GetHorasDisponiblesAsync(
        int sucursalId,
        DateOnly fecha,
        int servicioId,
        int? excluirReservaId = null);
    Task<ReservaReprogramarFormularioDTO?> GetFormularioReprogramacionAsync(
        int reservaId,
        int sucursalId);
    Task<(bool Exito, string Mensaje)> CreateAsync(ReservaCrearDTO dto, int sucursalId, int usuarioRegistroId);
    Task<(bool Exito, string Mensaje)> CreateClienteAsync(ReservaCrearDTO dto, int clienteId);
    Task<(bool Exito, string Mensaje)> CancelarClienteAsync(int reservaId, int clienteId);
    Task<(bool Exito, string Mensaje)> CancelarEncargadoAsync(int reservaId, int sucursalId);
    Task<(bool Exito, string Mensaje)> CambiarEstadoAsync(
        int reservaId,
        int sucursalId,
        int estadoReservaId);
    Task<(bool Exito, string Mensaje)> ReprogramarAsync(
        ReservaReprogramarDTO dto,
        int sucursalId,
        int usuarioReprogramoId);
}
