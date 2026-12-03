using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Web.Util;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gamefix.Web.Controllers;

[Authorize(Roles = "Administrador")]
public class UsuariosController : Controller
{
    private readonly IServiceUsuario _serviceUsuario;

    public UsuariosController(IServiceUsuario serviceUsuario) =>
        _serviceUsuario = serviceUsuario;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (TempData["Mensaje"] is string mensaje)
            ViewBag.NotificationMessage = mensaje;

        return View(await _serviceUsuario.ListUsuariosAdministracionAsync());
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
