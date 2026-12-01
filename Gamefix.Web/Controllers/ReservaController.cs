using Gamefix.Application.Services.Interfaces;
using Gamefix.Application.DTOs;
using Gamefix.Web.Util;
using Microsoft.AspNetCore.Mvc;
using X.PagedList.Extensions;

namespace Gamefix.Web.Controllers;

public class ReservaController : Controller
{
    private const int SucursalEncargadoId = 2;
    private const int UsuarioEncargadoId = 3;
    private const int UsuarioClienteId = 5;


    private readonly IServiceReserva _serviceReserva;
    private readonly IServiceNotificacion _serviceNotificacion;

    public ReservaController(
        IServiceReserva serviceReserva,
        IServiceNotificacion serviceNotificacion)
    {
        _serviceReserva = serviceReserva;
        _serviceNotificacion = serviceNotificacion;
    }

    public async Task<IActionResult> Index(int? page, int? clienteId, DateTime? fecha)
    {
        if (TempData.ContainsKey("Mensaje"))
            ViewBag.NotificationMessage = TempData["Mensaje"];

        var reservas = await _serviceReserva.ListBySucursalAsync(
            SucursalEncargadoId, clienteId, fecha);
        var formulario = await _serviceReserva.GetFormularioAsync(SucursalEncargadoId);
        ViewBag.Clientes = formulario.Clientes;
        ViewBag.ClienteId = clienteId;
        ViewBag.Fecha = fecha?.ToString("yyyy-MM-dd");
        return View(reservas.ToPagedList(page ?? 1, 5));
    }

    public async Task<IActionResult> Details(int id)
    {
        var reserva = await _serviceReserva.FindByIdAsync(id, SucursalEncargadoId);
        return reserva == null ? NotFound() : View(reserva);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var formulario = await _serviceReserva.GetFormularioAsync(SucursalEncargadoId);
        formulario.Reserva.SucursalId = SucursalEncargadoId;
        return View(formulario);
    }

    [HttpGet]
    public async Task<IActionResult> HorasDisponibles(DateOnly fecha, int servicioId)
    {
        var horas = await _serviceReserva.GetHorasDisponiblesAsync(
            SucursalEncargadoId, fecha, servicioId);
        return Json(horas);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservaFormularioDTO formulario)
    {
        if (formulario.Reserva.Fecha < DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(
                "Reserva.Fecha",
                "La fecha de la reserva no puede ser anterior a la fecha actual.");
        }

        if (!ModelState.IsValid)
        {
            var datos = await _serviceReserva.GetFormularioAsync(SucursalEncargadoId);
            formulario.SucursalNombre = datos.SucursalNombre;
            formulario.Reserva.SucursalId = SucursalEncargadoId;
            formulario.Clientes = datos.Clientes;
            formulario.Servicios = datos.Servicios;
            return View(formulario);
        }

        var resultado = await _serviceReserva.CreateAsync(
            formulario.Reserva, SucursalEncargadoId, UsuarioEncargadoId);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            var datos = await _serviceReserva.GetFormularioAsync(SucursalEncargadoId);
            formulario.SucursalNombre = datos.SucursalNombre;
            formulario.Reserva.SucursalId = SucursalEncargadoId;
            formulario.Clientes = datos.Clientes;
            formulario.Servicios = datos.Servicios;
            return View(formulario);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Reserva registrada", resultado.Mensaje, SweetAlertMessageType.success);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> MisReservas(int? page, DateTime? fecha)
    {
        ViewData["EsCliente"] = true;
        if (TempData.ContainsKey("Mensaje"))
            ViewBag.NotificationMessage = TempData["Mensaje"];

        var datosCliente =
            await _serviceReserva.GetFormularioClienteAsync(UsuarioClienteId);
        var reservas = await _serviceReserva.ListByClienteAsync(UsuarioClienteId, fecha);
        ViewBag.Notificaciones =
            await _serviceNotificacion.ListByClienteAsync(UsuarioClienteId);
        ViewBag.ClienteNombre = datosCliente.ClienteNombre;
        ViewBag.Fecha = fecha?.ToString("yyyy-MM-dd");
        return View(reservas.ToPagedList(page ?? 1, 5));
    }

    public async Task<IActionResult> DetallesCliente(int id)
    {
        ViewData["EsCliente"] = true;
        var reserva = await _serviceReserva.FindByIdForClienteAsync(
            id,
            UsuarioClienteId);
        if (reserva is null)
            return NotFound();

        return View("Details", reserva);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarReservaCliente(int id)
    {
        var confirmada =
            await _serviceReserva.ConfirmarReservaClienteAsync(
                id,
                UsuarioClienteId);

        TempData["ConfirmacionReserva"] = confirmada
            ? "confirmada"
            : "no-confirmable";

        return RedirectToAction(nameof(DetallesCliente), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> CrearReservaCliente()
    {
        ViewData["EsCliente"] = true;
        var formulario =
            await _serviceReserva.GetFormularioClienteAsync(UsuarioClienteId);
        formulario.Reserva.ClienteId = UsuarioClienteId;
        return View("CreateCliente", formulario);
    }

    [HttpGet]
    public async Task<IActionResult> HorasDisponiblesCliente(
        int sucursalId,
        DateOnly fecha,
        int servicioId)
    {
        ViewData["EsCliente"] = true;
        var horas = await _serviceReserva.GetHorasDisponiblesAsync(
            sucursalId,
            fecha,
            servicioId);
        return Json(horas);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearReservaCliente(
        ReservaFormularioDTO formulario)
    {
        ViewData["EsCliente"] = true;
        formulario.Reserva.ClienteId = UsuarioClienteId;

        if (formulario.Reserva.Fecha < DateOnly.FromDateTime(DateTime.Today))
        {
            ModelState.AddModelError(
                "Reserva.Fecha",
                "La fecha de la reserva no puede ser anterior a la fecha actual.");
        }

        if (!ModelState.IsValid)
        {
            await CompletarFormularioClienteAsync(formulario);
            return View("CreateCliente", formulario);
        }

        var resultado = await _serviceReserva.CreateClienteAsync(
            formulario.Reserva,
            UsuarioClienteId);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            await CompletarFormularioClienteAsync(formulario);
            return View("CreateCliente", formulario);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Reserva registrada", resultado.Mensaje, SweetAlertMessageType.success);
        return RedirectToAction(nameof(MisReservas));
    }

    private async Task CompletarFormularioClienteAsync(
        ReservaFormularioDTO formulario)
    {
        var datos =
            await _serviceReserva.GetFormularioClienteAsync(UsuarioClienteId);
        formulario.ClienteNombre = datos.ClienteNombre;
        formulario.Sucursales = datos.Sucursales;
        formulario.Servicios = datos.Servicios;
    }
}
