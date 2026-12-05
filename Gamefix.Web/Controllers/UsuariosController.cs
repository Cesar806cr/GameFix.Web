using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Web.Util;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using X.PagedList.Extensions;

namespace Gamefix.Web.Controllers;

[Authorize(Roles = "Administrador")]
public class UsuariosController : Controller
{
    private readonly IServiceUsuario _serviceUsuario;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public UsuariosController(
        IServiceUsuario serviceUsuario,
        IStringLocalizer<SharedResource> localizer)
    {
        _serviceUsuario = serviceUsuario;
        _localizer = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? page, string? buscarUsuario)
    {
        if (TempData["Mensaje"] is string mensaje)
            ViewBag.NotificationMessage = mensaje;

        ViewBag.BuscarUsuario = buscarUsuario;
        var usuarios = await _serviceUsuario.ListUsuariosAdministracionAsync(buscarUsuario);
        return View(usuarios.ToPagedList(page ?? 1, 5));
    }

    [HttpGet]
    public async Task<IActionResult> BuscarNombres(string? termino)
    {
        if (string.IsNullOrWhiteSpace(termino))
            return Json(Array.Empty<object>());

        var filtro = termino.Trim();
        var sugerencias = (await _serviceUsuario.ListUsuariosAdministracionAsync(filtro))
            .Where(usuario => usuario.Nombre.Contains(
                filtro,
                StringComparison.OrdinalIgnoreCase))
            .Select(usuario => new { label = usuario.Nombre, value = usuario.Nombre })
            .DistinctBy(sugerencia => sugerencia.value, StringComparer.OrdinalIgnoreCase)
            .Take(8)
            .ToList();

        return Json(sugerencias);
    }

    [HttpGet]
    public IActionResult Create() => View(new UsuarioRegistroDTO());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UsuarioRegistroDTO dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        if (!await _serviceUsuario.RegistrarEncargadoAsync(dto))
        {
            ModelState.AddModelError(
                nameof(dto.CorreoElectronico),
                "Ya existe una cuenta con ese correo electrónico.");
            return View(dto);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Encargado",
            "El encargado se creó correctamente.",
            SweetAlertMessageType.success);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var usuario = await _serviceUsuario.FindUsuarioEdicionAsync(id);
        return usuario is null ? NotFound() : View(usuario);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UsuarioEdicionDTO dto)
    {
        if (id != dto.UsuarioId)
            return BadRequest();

        var usuarioActual = await _serviceUsuario.FindUsuarioEdicionAsync(id);
        if (usuarioActual is null)
            return NotFound();

        dto.RolNombre = usuarioActual.RolNombre;
        dto.SucursalNombre = usuarioActual.SucursalNombre;

        if (!ModelState.IsValid)
            return View(dto);

        var resultado = await _serviceUsuario.ActualizarUsuarioAsync(dto);
        if (!resultado.Exito)
        {
            if (resultado.Mensaje == "El usuario ya no existe.")
                return NotFound();

            ModelState.AddModelError(
                nameof(dto.CorreoElectronico),
                resultado.Mensaje);
            return View(dto);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            _localizer["Account_UserUpdatedTitle"].Value,
            _localizer["Account_UserUpdatedMessage", dto.Nombre].Value,
            SweetAlertMessageType.success);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> RestablecerContrasena(int id)
    {
        var usuario = await _serviceUsuario.FindUsuarioAdministracionAsync(id);
        if (usuario is null)
            return NotFound();
        if (usuario.RolNombre == "Administrador")
            return Forbid();

        return View(new RestablecerContrasenaAdministradorDTO
        {
            UsuarioId = usuario.UsuarioId,
            Nombre = usuario.Nombre,
            CorreoElectronico = usuario.CorreoElectronico,
            RolNombre = usuario.RolNombre
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestablecerContrasena(
        int id,
        RestablecerContrasenaAdministradorDTO dto)
    {
        var usuario = await _serviceUsuario.FindUsuarioAdministracionAsync(id);
        if (usuario is null)
            return NotFound();
        if (usuario.RolNombre == "Administrador")
            return Forbid();

        dto.UsuarioId = usuario.UsuarioId;
        dto.Nombre = usuario.Nombre;
        dto.CorreoElectronico = usuario.CorreoElectronico;
        dto.RolNombre = usuario.RolNombre;

        if (!ModelState.IsValid)
            return View(dto);

        if (!await _serviceUsuario.RestablecerContrasenaPorAdministradorAsync(
                id,
                dto.NuevaContrasena))
        {
            return NotFound();
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Contraseña restablecida",
            $"Se actualizó la contraseña de {usuario.Nombre}.",
            SweetAlertMessageType.success);
        return RedirectToAction(nameof(Index));
    }
}
