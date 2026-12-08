using Gamefix.Application.DTOs;

namespace Gamefix.Application.Services.Interfaces;

public interface IServiceReporte
{
    Task<ReporteVentasDTO> VentasPorClienteAsync(int? clienteId = null);
    Task<IReadOnlyList<EstadoReporteReservaDTO>> EstadosReservaAsync();
    Task<IReadOnlyList<FilaReporteReservaDTO>> ReservasPorRangoAsync(
        DateOnly desde, DateOnly hasta, int? estadoReservaId, int? sucursalId);
    byte[] GenerarPdfReservas(ReporteReservasDTO reporte, Func<string, string> traducir);
}
