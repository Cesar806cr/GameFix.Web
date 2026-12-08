using Gamefix.Application.DTOs;

namespace Gamefix.Application.Services.Interfaces;

public interface IServiceReporte
{
    Task<ReporteVentasDTO> VentasPorClienteAsync(int? clienteId = null);
}
