using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Web.Util;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Gamefix.Web.Controllers;

[Authorize(Roles = "Administrador,Encargado")]
public class AgendaController : Controller
{
    private readonly IServiceAgenda _service;
    private readonly IServiceUsuario _serviceUsuario;

    public AgendaController(IServiceAgenda service, IServiceUsuario serviceUsuario)
    {
        _service = service;
        _serviceUsuario = serviceUsuario;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? sucursalId)
    {
        if (TempData.ContainsKey("Mensaje"))
        {
            ViewBag.NotificationMessage = TempData["Mensaje"];
        }

        var sucursales = await _service.ListSucursalesAsync();
        if (User.IsInRole("Encargado"))
        {
            var sucursalAsignada = await ObtenerSucursalEncargadoAsync();
            if (!sucursalAsignada.HasValue)
                return Forbid();

            sucursales = sucursales
                .Where(sucursal => sucursal.SucursalId == sucursalAsignada.Value)
                .ToList();
            if (sucursales.Count == 0)
                return Forbid();
            sucursalId = sucursalAsignada;
        }

        var selected = sucursalId ?? sucursales.FirstOrDefault()?.SucursalId ?? 0;
        var agenda = selected == 0 ? new AgendaSucursalDTO() :
            await _service.GetAgendaAsync(selected) ?? new AgendaSucursalDTO();
        ViewBag.Sucursales = sucursales;
        return View(agenda);
    }

    [HttpGet]
    public async Task<IActionResult> DetailsHorario(int id)
    {
        var horario = await _service.FindHorarioAsync(id);
        if (horario is not null && !await PuedeAccederASucursalAsync(horario.SucursalId))
            return Forbid();
        return horario is null ? NotFound() : View(horario);
    }

    [HttpGet]
    public async Task<IActionResult> DetailsBloqueo(int id)
    {
        var bloqueo = await _service.FindBloqueoAsync(id);
        if (bloqueo is not null && !await PuedeAccederASucursalAsync(bloqueo.SucursalId))
            return Forbid();
        return bloqueo is null ? NotFound() : View(bloqueo);
    }

    [HttpGet]
    public async Task<IActionResult> CreateHorario(int sucursalId)
    {
        var sucursales = await SucursalesDisponiblesAsync();
        if (sucursales is null || sucursales.Count == 0)
            return Forbid();
        if (User.IsInRole("Encargado"))
            sucursalId = sucursales.First().SucursalId;

        ViewBag.Sucursales = sucursales;
        return View(new HorarioSucursalDTO { SucursalId = sucursalId, DiaSemana = 1 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateHorario(HorarioSucursalDTO dto)
    {
        var sucursales = await SucursalesDisponiblesAsync();
        if (sucursales is null || sucursales.Count == 0)
            return Forbid();
        if (User.IsInRole("Encargado"))
            dto.SucursalId = sucursales.First().SucursalId;

        if (!ModelState.IsValid) 
        {
            ViewBag.Sucursales = sucursales;
            return View(dto);
        }

        var result = await _service.AddHorarioAsync(dto);
        if (!result.Exito)
        {
            ModelState.AddModelError(string.Empty, result.Mensaje); 
            ViewBag.Sucursales = sucursales;
            return View(dto);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Horario",
            result.Mensaje,
            SweetAlertMessageType.success);
        return RedirectToAction(nameof(Index), new { sucursalId = dto.SucursalId });
    }

    [HttpGet]
    public async Task<IActionResult> CreateBloqueo(int sucursalId)
    {
        var sucursales = await SucursalesDisponiblesAsync();
        if (sucursales is null || sucursales.Count == 0)
            return Forbid();
        if (User.IsInRole("Encargado"))
            sucursalId = sucursales.First().SucursalId;

        ViewBag.Sucursales = sucursales;
        return View(new BloqueoHorarioDTO
        {
            SucursalId = sucursalId,
            FechaInicio = DateOnly.FromDateTime(DateTime.Today),
            FechaFin = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBloqueo(BloqueoHorarioDTO dto)
    {
        var sucursales = await SucursalesDisponiblesAsync();
        if (sucursales is null || sucursales.Count == 0)
            return Forbid();
        if (User.IsInRole("Encargado"))
            dto.SucursalId = sucursales.First().SucursalId;

        if (!ModelState.IsValid)
        {
            ViewBag.Sucursales = sucursales;
            return View(dto);
        }

        var result = await _service.AddBloqueoAsync(dto);
        if (!result.Exito)
        {
            ModelState.AddModelError(string.Empty, result.Mensaje);
            ViewBag.Sucursales = sucursales;
            return View(dto);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Bloqueo",
            result.Mensaje,
            SweetAlertMessageType.success);
        return RedirectToAction(nameof(Index), new { sucursalId = dto.SucursalId });
    }

    private async Task<ICollection<Gamefix.Application.DTOs.SucursalDTO>?> SucursalesDisponiblesAsync()
    {
        var sucursales = await _service.ListSucursalesAsync();
        if (User.IsInRole("Administrador"))
            return sucursales;

        var sucursalId = await ObtenerSucursalEncargadoAsync();
        return sucursalId.HasValue
            ? sucursales.Where(sucursal => sucursal.SucursalId == sucursalId.Value).ToList()
            : null;
    }

    private async Task<bool> PuedeAccederASucursalAsync(int sucursalId)
    {
        if (User.IsInRole("Administrador"))
            return true;

        var sucursalAsignada = await ObtenerSucursalEncargadoAsync();
        return sucursalAsignada == sucursalId;
    }

    private async Task<int?> ObtenerSucursalEncargadoAsync()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            return null;

        return await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
    }
}
