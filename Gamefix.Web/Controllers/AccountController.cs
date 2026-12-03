using System.Globalization;
using System.Net.Mail;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Web.Services;
using Gamefix.Web.Util;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Gamefix.Web.Controllers;

public class AccountController : Controller
{
    private readonly IServiceUsuario _serviceUsuario;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<AccountController> _logger;
    private readonly IStringLocalizer<SharedResource> _localizer;
    private readonly SmtpOptions _smtpOptions;

    public AccountController(
        IServiceUsuario serviceUsuario,
        IEmailSender emailSender,
        ILogger<AccountController> logger,
        IStringLocalizer<SharedResource> localizer,
        IOptions<SmtpOptions> smtpOptions)
    {
        _serviceUsuario = serviceUsuario;
        _emailSender = emailSender;
        _logger = logger;
        _localizer = localizer;
        _smtpOptions = smtpOptions.Value;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectByRole(User.FindFirstValue(ClaimTypes.Role));

        ViewData["ReturnUrl"] = returnUrl;
        if (TempData["Mensaje"] is string mensaje)
            ViewBag.NotificationMessage = mensaje;

        return View(new UsuarioLoginDTO());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(UsuarioLoginDTO dto, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(dto);

        var usuario = await _serviceUsuario.AutenticarAsync(
            dto.CorreoElectronico,
            dto.Contrasena);
        if (usuario is null)
        {
            ModelState.AddModelError(string.Empty, "Correo electrónico o contraseña incorrectos.");
            return View(dto);
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.UsuarioId.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nombre),
            new Claim(ClaimTypes.Email, usuario.CorreoElectronico),
            new Claim(ClaimTypes.Role, usuario.RolNombre)
        };
        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        if (Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectByRole(usuario.RolNombre);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectByRole(User.FindFirstValue(ClaimTypes.Role));

        return View(new UsuarioRegistroDTO());
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new SolicitudRestablecimientoDTO());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(SolicitudRestablecimientoDTO dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        var reset = await _serviceUsuario.CrearEnlaceRestablecimientoAsync(
            dto.CorreoElectronico);
        if (reset is not null)
        {
            var resetPath = Url.Action(
                nameof(ResetPassword),
                "Account",
                new { email = reset.CorreoElectronico, token = reset.Token });

            try
            {
                if (resetPath is null ||
                    !resetPath.StartsWith("/", StringComparison.Ordinal) ||
                    resetPath.StartsWith("//", StringComparison.Ordinal) ||
                    !Uri.TryCreate(_smtpOptions.PublicBaseUrl, UriKind.Absolute, out var baseUri) ||
                    baseUri.Scheme != Uri.UriSchemeHttps ||
                    baseUri.AbsolutePath != "/" ||
                    !string.IsNullOrEmpty(baseUri.UserInfo) ||
                    !string.IsNullOrEmpty(baseUri.Query) ||
                    !string.IsNullOrEmpty(baseUri.Fragment))
                {
                    throw new InvalidOperationException(
                        "Configure Smtp__PublicBaseUrl como una URL HTTPS absoluta válida.");
                }

                var resetUrl = new Uri(baseUri, resetPath).AbsoluteUri;
                var body = string.Format(
                    CultureInfo.CurrentCulture,
                    _localizer["Account_ResetEmailBody"].Value,
                    HtmlEncoder.Default.Encode(reset.Nombre),
                    HtmlEncoder.Default.Encode(resetUrl));

                await _emailSender.SendAsync(
                    reset.CorreoElectronico,
                    _localizer["Account_ResetEmailSubject"].Value,
                    body);
            }
            catch (Exception ex) when (
                ex is SmtpException or InvalidOperationException or
                FormatException or ArgumentException)
            {
                _logger.LogError(ex, "No se pudo enviar el correo de restablecimiento.");
            }
        }

        return View("ForgotPasswordConfirmation");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            return RedirectToAction(nameof(ForgotPassword));

        return View(new RestablecerContrasenaDTO
        {
            CorreoElectronico = email,
            Token = token
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(RestablecerContrasenaDTO dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        var actualizado = await _serviceUsuario.RestablecerContrasenaAsync(
            dto.CorreoElectronico,
            dto.Token,
            dto.NuevaContrasena);
        if (!actualizado)
        {
            ModelState.AddModelError(
                string.Empty,
                _localizer["Account_ResetLinkInvalid"].Value);
            return View(dto);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            _localizer["Account_PasswordUpdatedTitle"].Value,
            _localizer["Account_PasswordUpdatedMessage"].Value,
            SweetAlertMessageType.success);
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(UsuarioRegistroDTO dto)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectByRole(User.FindFirstValue(ClaimTypes.Role));

        if (!ModelState.IsValid)
            return View(dto);

        if (!await _serviceUsuario.RegistrarClienteAsync(dto))
        {
            ModelState.AddModelError(
                nameof(dto.CorreoElectronico),
                "Ya existe una cuenta con ese correo electrónico.");
            return View(dto);
        }

        TempData["Mensaje"] = SweetAlertHelper.Mensaje(
            "Cuenta creada",
            "La cuenta se creó correctamente. Inicie sesión para continuar.",
            SweetAlertMessageType.success);
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LogOut()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectByRole(string? rolNombre) =>
        rolNombre switch
        {
            "Administrador" => RedirectToAction("Index", "Dashboard"),
            "Encargado" => RedirectToAction("Index", "Dashboard"),
            "Cliente" => RedirectToAction("MisReservas", "Reserva"),
            _ => RedirectToAction("Index", "Home")
        };
}
