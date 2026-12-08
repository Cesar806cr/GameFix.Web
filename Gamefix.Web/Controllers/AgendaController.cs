using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Web.Util;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using System.Security.Claims;

namespace Gamefix.Web.Controllers;

[Authorize(Roles = "Administrador,Encargado")]
public class AgendaController : Controller
{
    private readonly IServiceAgenda _service;
    private readonly IServiceUsuario _serviceUsuario;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public AgendaController(
        IServiceAgenda service,
        IServiceUsuario serviceUsuario,
        IStringLocalizer<SharedResource> localizer)
    {
        _service = service;
        _serviceUsuario = serviceUsuario;
        _localizer = localizer;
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
    public async Task<IActionResult> Calendario(int? sucursalId)
    {
        var sucursales = await _service.ListSucursalesAsync();
        if (User.IsInRole("Encargado"))
        {
            var sucursalAsignada = await ObtenerSucursalEncargadoAsync();
            if (!sucursalAsignada.HasValue ||
                !sucursales.Any(sucursal => sucursal.SucursalId == sucursalAsignada.Value))
                return Forbid();

            sucursalId = sucursalAsignada;
        }
        else if (sucursalId.HasValue &&
                 !sucursales.Any(sucursal => sucursal.SucursalId == sucursalId.Value))
        {
            return NotFound();
        }

        return View(new AgendaCalendarioPaginaDTO
        {
            SucursalId = sucursalId,
            Sucursales = sucursales
        });
    }

    [HttpGet]
    public async Task<IActionResult> Eventos(
        DateOnly? start,
        DateOnly? end,
        int? sucursalId)
    {
        if (!start.HasValue || !end.HasValue || end.Value <= start.Value)
            return BadRequest();

        var sucursales = await _service.ListSucursalesAsync();
        if (User.IsInRole("Encargado"))
        {
            var sucursalAsignada = await ObtenerSucursalEncargadoAsync();
            if (!sucursalAsignada.HasValue ||
                !sucursales.Any(sucursal => sucursal.SucursalId == sucursalAsignada.Value))
                return Forbid();

            sucursalId = sucursalAsignada;
        }
        else if (sucursalId.HasValue &&
                 !sucursales.Any(sucursal => sucursal.SucursalId == sucursalId.Value))
        {
            return NotFound();
        }

        var eventos = await _service.GetCalendarioAsync(
            start.Value,
            end.Value,
            sucursalId);

        return Json(eventos.Select(evento => new
        {
            id = evento.Id,
            title = TituloEvento(evento),
            start = evento.Inicio,
            end = evento.Fin,
            allDay = evento.TodoElDia,
            daysOfWeek = evento.DiasSemana,
            startTime = evento.HoraInicio,
            endTime = evento.HoraFin,
            display = evento.Presentacion,
            backgroundColor = evento.Color,
            borderColor = evento.Color,
            textColor = evento.Tipo == "horario" ? "#14532D" : null,
            url = evento.ReservaId.HasValue
                ? Url.Action("Details", "Reserva", new { id = evento.ReservaId.Value })
                : evento.BloqueoHorarioId.HasValue
                    ? Url.Action("DetailsBloqueo", "Agenda", new { id = evento.BloqueoHorarioId.Value })
                    : null,
            extendedProps = new
            {
                tipo = evento.Tipo,
                sucursal = evento.SucursalNombre,
                cliente = evento.ClienteNombre,
                servicio = evento.ServicioNombre,
                estado = evento.EstadoNombre is null
                    ? null
                    : _localizer[evento.EstadoNombre].Value,
                motivo = evento.Motivo
            }
        }));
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
    public async Task<IActionResult> CreateRepeticion(int sucursalId)
    {
        var sucursales = await SucursalesDisponiblesAsync();
        if (sucursales is null || sucursales.Count == 0)
            return Forbid();

        if (!sucursales.Any(sucursal => sucursal.SucursalId == sucursalId))
            sucursalId = sucursales.First().SucursalId;

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        ViewBag.Sucursales = sucursales;
        return View(new RepeticionHorarioDTO
        {
            SucursalId = sucursalId,
            FechaInicio = hoy,
            FechaFin = hoy.AddDays(6)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRepeticion(RepeticionHorarioDTO dto)
    {
        var sucursales = await SucursalesDisponiblesAsync();
        if (sucursales is null || sucursales.Count == 0)
            return Forbid();
        if (User.IsInRole("Encargado"))
        {
            dto.SucursalId = sucursales.First().SucursalId;
            ModelState.Remove(nameof(dto.SucursalId));
        }

        if (!sucursales.Any(sucursal => sucursal.SucursalId == dto.SucursalId))
            ModelState.AddModelError(nameof(dto.SucursalId), _localizer["Calendar_RepetitionBranchInvalid"]);

        ViewBag.Sucursales = sucursales;
        if (!ModelState.IsValid)
            return View(dto);

        var resultado = await _service.AddRepeticionAsync(dto);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, _localizer[resultado.Mensaje]);
            return View(dto);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            _localizer["Calendar_CreateRepetition"].Value,
            _localizer[resultado.Mensaje].Value, SweetAlertMessageType.success);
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

    private string TituloEvento(AgendaCalendarioEventoDTO evento) =>
        evento.Tipo switch
        {
            "reserva" => $"{evento.CodigoReserva} · {_localizer[evento.EstadoNombre ?? string.Empty].Value}",
            "horario" => _localizer["Calendar_ScheduleEventTitle", evento.SucursalNombre].Value,
            "bloqueo" => _localizer["Calendar_BlockEventTitle", evento.Motivo ?? string.Empty].Value,
            _ => evento.Titulo
        };
}
