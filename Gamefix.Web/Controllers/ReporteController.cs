using System.Security.Claims;
using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Gamefix.Web.Controllers;

[Authorize(Roles = "Administrador,Encargado")]
public class ReporteController : Controller
{
    private readonly IServiceReporte _serviceReporte;
    private readonly IServiceUsuario _serviceUsuario;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public ReporteController(
        IServiceReporte serviceReporte, IServiceUsuario serviceUsuario,
        IStringLocalizer<SharedResource> localizer)
    {
        _serviceReporte = serviceReporte;
        _serviceUsuario = serviceUsuario;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> GraficoVentas()
    {
        var (permitido, sucursalId) = await ObtenerAlcanceAsync();
        if (!permitido)
            return Forbid();

        return View(await _serviceReporte.VentasPorClienteAsync(sucursalId: sucursalId));
    }

    [HttpGet]
    public async Task<IActionResult> VentasXCliente(int? clienteId)
    {
        var (permitido, sucursalId) = await ObtenerAlcanceAsync();
        if (!permitido)
            return Forbid();

        var reporte = await _serviceReporte.VentasPorClienteAsync(
            ModelState.IsValid ? clienteId : null, sucursalId);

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

    [HttpGet]
    public async Task<IActionResult> Reservas(
        DateOnly? desde, DateOnly? hasta, int? estadoReservaId, bool consultar = false)
    {
        var (permitido, sucursalId) = await ObtenerAlcanceAsync();
        if (!permitido)
            return Forbid();

        consultar |= desde.HasValue || hasta.HasValue || estadoReservaId.HasValue || !ModelState.IsValid;
        if (!consultar)
        {
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            desde = new DateOnly(hoy.Year, hoy.Month, 1);
            hasta = hoy;
        }

        return View(await CargarReservasAsync(desde, hasta, estadoReservaId, sucursalId, consultar));
    }

    [HttpGet]
    public async Task<IActionResult> DescargarReservasPdf(
        DateOnly? desde, DateOnly? hasta, int? estadoReservaId)
    {
        var (permitido, sucursalId) = await ObtenerAlcanceAsync();
        if (!permitido)
            return Forbid();

        var reporte = await CargarReservasAsync(desde, hasta, estadoReservaId, sucursalId, consultar: true);
        if (!reporte.Consultado)
            return View(nameof(Reservas), reporte);

        var contenido = _serviceReporte.GenerarPdfReservas(reporte, clave => _localizer[clave].Value);
        return File(contenido, "application/pdf", $"Reservas-{desde:yyyyMMdd}-{hasta:yyyyMMdd}.pdf");
    }

    private async Task<(bool Permitido, int? SucursalId)> ObtenerAlcanceAsync()
    {
        if (User.IsInRole("Administrador"))
            return (true, null);

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            return (false, null);

        var sucursalId = await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
        return (sucursalId.HasValue, sucursalId);
    }

    private async Task<ReporteReservasDTO> CargarReservasAsync(
        DateOnly? desde, DateOnly? hasta, int? estadoReservaId, int? sucursalId, bool consultar)
    {
        var reporte = new ReporteReservasDTO
        {
            Desde = desde,
            Hasta = hasta,
            EstadoReservaId = estadoReservaId,
            SucursalId = sucursalId,
            Estados = await _serviceReporte.EstadosReservaAsync()
        };

        if (!consultar)
            return reporte;

        if (!desde.HasValue && (ModelState[nameof(desde)]?.Errors.Count ?? 0) == 0)
            ModelState.AddModelError(nameof(desde), _localizer["Report_StartDateRequired"]);
        if (!hasta.HasValue && (ModelState[nameof(hasta)]?.Errors.Count ?? 0) == 0)
            ModelState.AddModelError(nameof(hasta), _localizer["Report_EndDateRequired"]);
        if (desde > hasta)
            ModelState.AddModelError(nameof(hasta), _localizer["Report_InvalidDateRange"]);
        if (estadoReservaId.HasValue && !reporte.Estados.Any(estado => estado.Id == estadoReservaId.Value))
            ModelState.AddModelError(nameof(estadoReservaId), _localizer["Report_InvalidReservationStatus"]);

        if (ModelState.IsValid && desde.HasValue && hasta.HasValue)
        {
            reporte.Reservas = await _serviceReporte.ReservasPorRangoAsync(
                desde.Value, hasta.Value, estadoReservaId, sucursalId);
            reporte.Consultado = true;
        }

        return reporte;
    }
}
