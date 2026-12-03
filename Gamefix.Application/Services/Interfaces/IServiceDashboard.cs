using Gamefix.Application.DTOs;

namespace Gamefix.Application.Services.Interfaces;

public interface IServiceDashboard
{
    Task<DashboardDTO> ObtenerDatosAsync(int? sucursalId);
}
