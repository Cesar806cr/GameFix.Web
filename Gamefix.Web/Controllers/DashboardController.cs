using System.Security.Claims;
using Gamefix.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gamefix.Web.Controllers;

[Authorize(Roles = "Administrador,Encargado")]
public class DashboardController : Controller
{
    private readonly IServiceDashboard _serviceDashboard;
    private readonly IServiceUsuario _serviceUsuario;

    public DashboardController(
        IServiceDashboard serviceDashboard,
        IServiceUsuario serviceUsuario)
    {
        _serviceDashboard = serviceDashboard;
        _serviceUsuario = serviceUsuario;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        int? sucursalId = null;
        if (User.IsInRole("Encargado"))
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
                return Challenge();

            sucursalId = await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
            if (!sucursalId.HasValue)
                return Forbid();
        }

        return View(await _serviceDashboard.ObtenerDatosAsync(sucursalId));
    }
}
