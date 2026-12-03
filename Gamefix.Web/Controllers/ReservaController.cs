using System.Security.Claims;
using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Web.Util;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using X.PagedList.Extensions;

namespace Gamefix.Web.Controllers;

[Authorize]
public class ReservaController : Controller
{
    private readonly IServiceReserva _serviceReserva;
    private readonly IServiceNotificacion _serviceNotificacion;
    private readonly IServiceUsuario _serviceUsuario;

    public ReservaController(
        IServiceReserva serviceReserva,
        IServiceNotificacion serviceNotificacion,
        IServiceUsuario serviceUsuario)
    {
        _serviceReserva = serviceReserva;
        _serviceNotificacion = serviceNotificacion;
        _serviceUsuario = serviceUsuario;
    }

    [Authorize(Roles = "Administrador,Encargado")]
    public async Task<IActionResult> Index(
        int? page,
        int? clienteId,
        DateTime? fecha,
        int? estadoReservaId,
        int? servicioId)
    {
        int? sucursalId = null;
        if (User.IsInRole("Encargado"))
        {
            if (!TryGetUsuarioId(out var usuarioId))
                return Challenge();
            sucursalId = await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
            if (!sucursalId.HasValue)
                return Forbid();
        }

        if (TempData.ContainsKey("Mensaje"))
            ViewBag.NotificationMessage = TempData["Mensaje"];

        var reservas = await _serviceReserva.ListAsync(
            sucursalId,
            clienteId,
            fecha,
            estadoReservaId,
            servicioId);
        var filtros = await _serviceReserva.GetFiltrosAsync();
        ViewBag.Clientes = filtros.Clientes;
        ViewBag.Servicios = filtros.Servicios;
        ViewBag.Estados = filtros.Estados;
        ViewBag.ClienteId = clienteId;
        ViewBag.EstadoReservaId = estadoReservaId;
        ViewBag.ServicioId = servicioId;
        ViewBag.Fecha = fecha?.ToString("yyyy-MM-dd");
        return View(reservas.ToPagedList(page ?? 1, 5));
    }

    [Authorize(Roles = "Administrador,Encargado")]
    public async Task<IActionResult> Details(int id)
    {
        int? sucursalId = null;
        if (User.IsInRole("Encargado"))
        {
            sucursalId = await ObtenerSucursalIdAsync();
            if (!sucursalId.HasValue)
                return Forbid();
        }

        var reserva = await _serviceReserva.FindByIdAsync(id, sucursalId);
        if (reserva is null)
            return NotFound();

        ViewBag.Estados = (await _serviceReserva.GetFiltrosAsync()).Estados;
        return View(reserva);
    }

    [Authorize(Roles = "Encargado")]
    [HttpGet]
    public async Task<IActionResult> Reprogramar(int id)
    {
        var sucursalId = await ObtenerSucursalIdAsync();
        if (!sucursalId.HasValue)
            return Forbid();

        var formulario = await _serviceReserva.GetFormularioReprogramacionAsync(
            id,
            sucursalId.Value);
        return formulario is null ? NotFound() : View(formulario);
    }

    [Authorize(Roles = "Encargado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reprogramar(
        ReservaReprogramarFormularioDTO formulario)
    {
        if (!TryGetUsuarioId(out var usuarioId))
            return Challenge();
        var sucursalId = await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
        if (!sucursalId.HasValue)
            return Forbid();
        if (formulario.ReservaId != formulario.Reserva.ReservaId)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            var datos = await _serviceReserva.GetFormularioReprogramacionAsync(
                formulario.ReservaId,
                sucursalId.Value);
            if (datos is null)
                return NotFound();
            datos.Reserva = formulario.Reserva;
            return View(datos);
        }

        var resultado = await _serviceReserva.ReprogramarAsync(
            formulario.Reserva,
            sucursalId.Value,
            usuarioId);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            var datos = await _serviceReserva.GetFormularioReprogramacionAsync(
                formulario.ReservaId,
                sucursalId.Value);
            if (datos is null)
                return NotFound();
            datos.Reserva = formulario.Reserva;
            return View(datos);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Reserva reprogramada",
            resultado.Mensaje,
            SweetAlertMessageType.success);
        return RedirectToAction(nameof(Details), new { id = formulario.ReservaId });
    }

    [Authorize(Roles = "Encargado")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var sucursalId = await ObtenerSucursalIdAsync();
        if (!sucursalId.HasValue)
            return Forbid();

        var formulario = await _serviceReserva.GetFormularioAsync(sucursalId.Value);
        formulario.Reserva.SucursalId = sucursalId.Value;
        return View(formulario);
    }

    [Authorize(Roles = "Encargado")]
    [HttpGet]
    public async Task<IActionResult> HorasDisponibles(
        DateOnly fecha,
        int servicioId,
        int? reservaId)
    {
        var sucursalId = await ObtenerSucursalIdAsync();
        if (!sucursalId.HasValue)
            return Forbid();

        if (reservaId.HasValue &&
            await _serviceReserva.FindByIdAsync(reservaId.Value, sucursalId) is null)
            return NotFound();

        var horas = await _serviceReserva.GetHorasDisponiblesAsync(
            sucursalId.Value,
            fecha,
            servicioId,
            reservaId);
        return Json(horas);
    }

    [Authorize(Roles = "Encargado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservaFormularioDTO formulario)
    {
        if (!TryGetUsuarioId(out var usuarioId))
            return Challenge();
        var sucursalId = await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
        if (!sucursalId.HasValue)
            return Forbid();

        formulario.Reserva.SucursalId = sucursalId.Value;
        if (formulario.Reserva.Fecha < DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(
                "Reserva.Fecha",
                "La fecha de la reserva no puede ser anterior a la fecha actual.");
        }

        if (!ModelState.IsValid)
        {
            var datos = await _serviceReserva.GetFormularioAsync(sucursalId.Value);
            formulario.SucursalNombre = datos.SucursalNombre;
            formulario.Clientes = datos.Clientes;
            formulario.Servicios = datos.Servicios;
            return View(formulario);
        }

        var resultado = await _serviceReserva.CreateAsync(
            formulario.Reserva, sucursalId.Value, usuarioId);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            var datos = await _serviceReserva.GetFormularioAsync(sucursalId.Value);
            formulario.SucursalNombre = datos.SucursalNombre;
            formulario.Clientes = datos.Clientes;
            formulario.Servicios = datos.Servicios;
            return View(formulario);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Reserva registrada", resultado.Mensaje, SweetAlertMessageType.success);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Cliente")]
    public async Task<IActionResult> MisReservas(int? page, DateTime? fecha)
    {
        if (!TryGetUsuarioId(out var usuarioId))
            return Challenge();

        if (TempData.ContainsKey("Mensaje"))
            ViewBag.NotificationMessage = TempData["Mensaje"];

        var datosCliente =
            await _serviceReserva.GetFormularioClienteAsync(usuarioId);
        var reservas = await _serviceReserva.ListByClienteAsync(usuarioId, fecha);
        ViewBag.Notificaciones =
            await _serviceNotificacion.ListByClienteAsync(usuarioId);
        ViewBag.ClienteNombre = datosCliente.ClienteNombre;
        ViewBag.Fecha = fecha?.ToString("yyyy-MM-dd");
        return View(reservas.ToPagedList(page ?? 1, 5));
    }

    [Authorize(Roles = "Cliente")]
    public async Task<IActionResult> DetallesCliente(int id)
    {
        if (!TryGetUsuarioId(out var usuarioId))
            return Challenge();

        var reserva = await _serviceReserva.FindByIdForClienteAsync(id, usuarioId);
        if (reserva is null)
            return NotFound();

        if (TempData.ContainsKey("Mensaje"))
            ViewBag.NotificationMessage = TempData["Mensaje"];

        return View("Details", reserva);
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarReservaCliente(int id)
    {
        if (!TryGetUsuarioId(out var usuarioId))
            return Challenge();

        var confirmada =
            await _serviceReserva.ConfirmarReservaClienteAsync(id, usuarioId);

        TempData["ConfirmacionReserva"] = confirmada
            ? "confirmada"
            : "no-confirmable";

        return RedirectToAction(nameof(DetallesCliente), new { id });
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelarReservaCliente(int id)
    {
        if (!TryGetUsuarioId(out var usuarioId))
            return Challenge();

        var resultado = await _serviceReserva.CancelarClienteAsync(id, usuarioId);
        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            resultado.Exito ? "Reserva cancelada" : "No se pudo cancelar",
            resultado.Mensaje,
            resultado.Exito
                ? SweetAlertMessageType.success
                : SweetAlertMessageType.error);
        return RedirectToAction(nameof(DetallesCliente), new { id });
    }

    [Authorize(Roles = "Encargado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelarReservaEncargado(int id)
    {
        var sucursalId = await ObtenerSucursalIdAsync();
        if (!sucursalId.HasValue)
            return Forbid();

        var resultado = await _serviceReserva.CancelarEncargadoAsync(
            id,
            sucursalId.Value);
        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            resultado.Exito ? "Reserva cancelada" : "No se pudo cancelar",
            resultado.Mensaje,
            resultado.Exito
                ? SweetAlertMessageType.success
                : SweetAlertMessageType.error);
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Encargado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, int estadoReservaId)
    {
        var sucursalId = await ObtenerSucursalIdAsync();
        if (!sucursalId.HasValue)
            return Forbid();

        var resultado = await _serviceReserva.CambiarEstadoAsync(
            id,
            sucursalId.Value,
            estadoReservaId);
        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            resultado.Exito ? "Estado actualizado" : "No se pudo actualizar",
            resultado.Mensaje,
            resultado.Exito
                ? SweetAlertMessageType.success
                : SweetAlertMessageType.error);
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Cliente")]
    [HttpGet]
    public async Task<IActionResult> CrearReservaCliente()
    {
        if (!TryGetUsuarioId(out var usuarioId))
            return Challenge();

        var formulario =
            await _serviceReserva.GetFormularioClienteAsync(usuarioId);
        formulario.Reserva.ClienteId = usuarioId;
        return View("CreateCliente", formulario);
    }

    [Authorize(Roles = "Cliente")]
    [HttpGet]
    public async Task<IActionResult> HorasDisponiblesCliente(
        int sucursalId,
        DateOnly fecha,
        int servicioId)
    {
        var horas = await _serviceReserva.GetHorasDisponiblesAsync(
            sucursalId,
            fecha,
            servicioId);
        return Json(horas);
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearReservaCliente(
        ReservaFormularioDTO formulario)
    {
        if (!TryGetUsuarioId(out var usuarioId))
            return Challenge();

        formulario.Reserva.ClienteId = usuarioId;
        ModelState.Remove("Reserva.ClienteId");
        if (formulario.Reserva.Fecha < DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(
                "Reserva.Fecha",
                "La fecha de la reserva no puede ser anterior a la fecha actual.");
        }

        if (!ModelState.IsValid)
        {
            await CompletarFormularioClienteAsync(formulario, usuarioId);
            return View("CreateCliente", formulario);
        }

        var resultado = await _serviceReserva.CreateClienteAsync(
            formulario.Reserva,
            usuarioId);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            await CompletarFormularioClienteAsync(formulario, usuarioId);
            return View("CreateCliente", formulario);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Reserva registrada", resultado.Mensaje, SweetAlertMessageType.success);
        return RedirectToAction(nameof(MisReservas));
    }

    private async Task CompletarFormularioClienteAsync(
        ReservaFormularioDTO formulario,
        int usuarioId)
    {
        var datos =
            await _serviceReserva.GetFormularioClienteAsync(usuarioId);
        formulario.ClienteNombre = datos.ClienteNombre;
        formulario.Sucursales = datos.Sucursales;
        formulario.Servicios = datos.Servicios;
    }

    private bool TryGetUsuarioId(out int usuarioId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId);

    private async Task<int?> ObtenerSucursalIdAsync()
    {
        if (!TryGetUsuarioId(out var usuarioId))
            return null;

        return await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
    }
}
