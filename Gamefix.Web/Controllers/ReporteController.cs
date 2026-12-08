using Gamefix.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Gamefix.Web.Controllers;

[Authorize(Roles = "Administrador")]
public class ReporteController : Controller
{
    private readonly IServiceReporte _serviceReporte;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public ReporteController(
        IServiceReporte serviceReporte, IStringLocalizer<SharedResource> localizer)
    {
        _serviceReporte = serviceReporte;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> GraficoVentas() =>
        View(await _serviceReporte.VentasPorClienteAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VentasXCliente(int? clienteId)
    {
        var reporte = await _serviceReporte.VentasPorClienteAsync(
            ModelState.IsValid ? clienteId : null);

        if (!ModelState.IsValid || clienteId is null)
        {
            ModelState.Clear();
            ModelState.AddModelError(nameof(clienteId), _localizer["Report_SelectCustomer"]);
        }
        else if (reporte.ClienteNombre is null)
        {
            ModelState.AddModelError(nameof(clienteId), _localizer["Report_InvalidCustomer"]);
        }

        return View(nameof(GraficoVentas), reporte);
    }
}
