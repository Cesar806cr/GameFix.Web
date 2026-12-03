using System.Security.Claims;
using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Web.Util;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using X.PagedList.Extensions;

namespace Gamefix.Web.Controllers;

[Authorize(Roles = "Administrador,Encargado,Cliente")]
public class FacturaController : Controller
{
    private readonly IServiceFactura _serviceFactura;
    private readonly IServiceUsuario _serviceUsuario;

    public FacturaController(
        IServiceFactura serviceFactura,
        IServiceUsuario serviceUsuario)
    {
        _serviceFactura = serviceFactura;
        _serviceUsuario = serviceUsuario;
    }

    public async Task<IActionResult> Index(
        int? page,
        int? clienteId,
        DateTime? fecha,
        string? reservaCodigo,
        int? encargadoId,
        string? estadoFactura)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            return Challenge();

        int? sucursalId = null;
        if (User.IsInRole("Encargado"))
        {
            sucursalId = await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
            if (!sucursalId.HasValue)
                return Forbid();
        }
        else if (!User.IsInRole("Administrador") && !User.IsInRole("Cliente"))
        {
            return Forbid();
        }

        if (User.IsInRole("Cliente"))
            clienteId = usuarioId;

        if (TempData.ContainsKey("Mensaje"))
            ViewBag.NotificationMessage = TempData["Mensaje"];

        var facturas = await _serviceFactura.ListAsync(
            sucursalId,
            clienteId,
            fecha,
            reservaCodigo,
            encargadoId,
            estadoFactura);

        if (!User.IsInRole("Cliente"))
        {
            var filtros = await _serviceFactura.GetFiltrosAsync(sucursalId);
            ViewBag.Clientes = filtros.Clientes;
            ViewBag.Encargados = filtros.Encargados;
        }

        ViewBag.EsCliente = User.IsInRole("Cliente");
        ViewBag.ClienteId = clienteId;
        ViewBag.Fecha = fecha?.ToString("yyyy-MM-dd");
        ViewBag.ReservaCodigo = reservaCodigo;
        ViewBag.EncargadoId = encargadoId;
        ViewBag.EstadoFactura = estadoFactura;
        return View(facturas.ToPagedList(page ?? 1, 5));
    }

    public async Task<IActionResult> Details(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            return Challenge();

        int? sucursalId = null;
        int? clienteId = null;
        if (User.IsInRole("Encargado"))
        {
            sucursalId = await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
            if (!sucursalId.HasValue)
                return Forbid();
        }
        else if (User.IsInRole("Cliente"))
        {
            clienteId = usuarioId;
        }

        if (TempData.ContainsKey("Mensaje"))
            ViewBag.NotificationMessage = TempData["Mensaje"];

        var factura = await _serviceFactura.FindByIdAsync(id, sucursalId, clienteId);
        return factura == null ? NotFound() : View(factura);
    }

    [HttpGet]
    public async Task<IActionResult> DescargarPdf(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            return Challenge();

        int? sucursalId = null;
        int? clienteId = null;
        if (User.IsInRole("Encargado"))
        {
            sucursalId = await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
            if (!sucursalId.HasValue)
                return Forbid();
        }
        else if (User.IsInRole("Cliente"))
        {
            clienteId = usuarioId;
        }

        var pdf = await _serviceFactura.GenerarPdfAsync(id, sucursalId, clienteId);
        return pdf is null
            ? NotFound()
            : File(pdf.Value.Contenido, "application/pdf", $"{pdf.Value.NumeroFactura}.pdf");
    }

    [Authorize(Roles = "Encargado")]
    [HttpGet]
    public async Task<IActionResult> Create(int? proformaId)
    {
        var contexto = await ObtenerContextoEncargadoAsync();
        if (contexto is null)
            return Forbid();
        var (usuarioId, sucursalId) = contexto.Value;

        var formulario = await _serviceFactura.GetFormularioAsync(
            sucursalId, usuarioId, proformaId);
        return View(formulario);
    }

    [Authorize(Roles = "Encargado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FacturaFormularioDTO formulario)
    {
        var contexto = await ObtenerContextoEncargadoAsync();
        if (contexto is null)
            return Forbid();
        var (usuarioId, sucursalId) = contexto.Value;

        if (!ModelState.IsValid)
        {
            var datos = await _serviceFactura.GetFormularioAsync(sucursalId, usuarioId);
            formulario.SucursalNombre = datos.SucursalNombre;
            formulario.EncargadoNombre = datos.EncargadoNombre;
            formulario.Clientes = datos.Clientes;
            formulario.Servicios = datos.Servicios;
            formulario.Productos = datos.Productos;
            return View(formulario);
        }

        var resultado = await _serviceFactura.CreateAsync(
            formulario.Factura, sucursalId, usuarioId);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            var datos = await _serviceFactura.GetFormularioAsync(sucursalId, usuarioId);
            formulario.SucursalNombre = datos.SucursalNombre;
            formulario.EncargadoNombre = datos.EncargadoNombre;
            formulario.Clientes = datos.Clientes;
            formulario.Servicios = datos.Servicios;
            formulario.Productos = datos.Productos;
            return View(formulario);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Factura registrada", resultado.Mensaje, SweetAlertMessageType.success);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Encargado")]
    [HttpGet]
    public async Task<IActionResult> EditarProforma(int id)
    {
        var contexto = await ObtenerContextoEncargadoAsync();
        if (contexto is null)
            return Forbid();
        var (usuarioId, sucursalId) = contexto.Value;

        var proforma = await _serviceFactura.FindByIdAsync(id, sucursalId);
        if (proforma is null || !proforma.EsProforma)
            return NotFound();

        var formulario = await _serviceFactura.GetFormularioAsync(
            sucursalId, usuarioId, id);
        ViewData["EsEdicionProforma"] = true;
        return View("Create", formulario);
    }

    [Authorize(Roles = "Encargado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarProforma(FacturaFormularioDTO formulario)
    {
        var contexto = await ObtenerContextoEncargadoAsync();
        if (contexto is null)
            return Forbid();
        var (usuarioId, sucursalId) = contexto.Value;
        var facturaId = formulario.Factura.FacturaId;
        if (!facturaId.HasValue)
            return NotFound();

        var proforma = await _serviceFactura.FindByIdAsync(facturaId.Value, sucursalId);
        if (proforma is null || !proforma.EsProforma)
            return NotFound();

        if (!ModelState.IsValid)
            return await VolverAEditarProformaAsync(
                formulario, facturaId.Value, sucursalId, usuarioId);

        var resultado = await _serviceFactura.UpdateProformaAsync(
            formulario.Factura, sucursalId, usuarioId);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            return await VolverAEditarProformaAsync(
                formulario, facturaId.Value, sucursalId, usuarioId);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Proforma actualizada",
            resultado.Mensaje,
            SweetAlertMessageType.success);
        return RedirectToAction(nameof(Details), new { id = facturaId.Value });
    }

    [Authorize(Roles = "Encargado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConvertirProforma(PagoFacturaDTO pago)
    {
        var contexto = await ObtenerContextoEncargadoAsync();
        if (contexto is null)
            return Forbid();
        var (usuarioId, sucursalId) = contexto.Value;

        var resultado = await _serviceFactura.ConvertirProformaAsync(
            pago.FacturaId,
            pago,
            sucursalId,
            usuarioId);
        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            resultado.Exito ? "Factura registrada" : "No se pudo registrar",
            resultado.Mensaje,
            resultado.Exito ? SweetAlertMessageType.success : SweetAlertMessageType.error);
        return RedirectToAction(nameof(Details), new { id = pago.FacturaId });
    }

    [Authorize(Roles = "Encargado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarPago(PagoFacturaDTO pago)
    {
        var contexto = await ObtenerContextoEncargadoAsync();
        if (contexto is null)
            return Forbid();
        var (usuarioId, sucursalId) = contexto.Value;

        var resultado = await _serviceFactura.RegistrarPagoAsync(
            pago,
            sucursalId,
            usuarioId);
        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            resultado.Exito ? "Pago registrado" : "No se pudo registrar el pago",
            resultado.Mensaje,
            resultado.Exito ? SweetAlertMessageType.success : SweetAlertMessageType.error);
        return RedirectToAction(nameof(Details), new { id = pago.FacturaId });
    }

    [Authorize(Roles = "Encargado")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateEstado(int id, string estado)
    {
        var contexto = await ObtenerContextoEncargadoAsync();
        if (contexto is null)
            return Forbid();
        var (_, sucursalId) = contexto.Value;

        var resultado = await _serviceFactura.UpdateEstadoAsync(id, estado, sucursalId);
        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            resultado.Exito ? "Estado actualizado" : "No se pudo actualizar",
            resultado.Mensaje,
            resultado.Exito ? SweetAlertMessageType.success : SweetAlertMessageType.error);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> VolverAEditarProformaAsync(
        FacturaFormularioDTO formulario,
        int facturaId,
        int sucursalId,
        int usuarioId)
    {
        var datos = await _serviceFactura.GetFormularioAsync(
            sucursalId, usuarioId, facturaId);
        datos.Factura = formulario.Factura;
        ViewData["EsEdicionProforma"] = true;
        return View("Create", datos);
    }

    private async Task<(int UsuarioId, int SucursalId)?> ObtenerContextoEncargadoAsync()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            return null;

        var sucursalId = await _serviceUsuario.ObtenerSucursalEncargadoAsync(usuarioId);
        return sucursalId.HasValue ? (usuarioId, sucursalId.Value) : null;
    }
}
