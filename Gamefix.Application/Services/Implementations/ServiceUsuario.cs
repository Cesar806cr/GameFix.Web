using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace Gamefix.Application.Services.Implementations;

public class ServiceUsuario : IServiceUsuario
{
    private const string RolCliente = "Cliente";
    private const string RolEncargado = "Encargado";
    private static readonly TimeSpan VigenciaTokenRestablecimiento = TimeSpan.FromMinutes(30);

    private readonly IRepositoryUsuario _repository;
    private readonly IPasswordHasher<Usuario> _passwordHasher;
    private readonly IDataProtectionProvider _dataProtectionProvider;

    public ServiceUsuario(
        IRepositoryUsuario repository,
        IPasswordHasher<Usuario> passwordHasher,
        IDataProtectionProvider dataProtectionProvider)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _dataProtectionProvider = dataProtectionProvider;
    }

    public async Task<UsuarioAutenticadoDTO?> AutenticarAsync(
        string correoElectronico,
        string contrasena)
    {
        var usuario = await _repository.FindByCorreoElectronicoAsync(
            NormalizarCorreo(correoElectronico));

        if (usuario is null || !usuario.Activo)
            return null;

        var resultado = _passwordHasher.VerifyHashedPassword(
            usuario,
            usuario.ContrasenaHash,
            contrasena);
        var contrasenaLegadaValida =
            resultado == PasswordVerificationResult.Failed &&
            VerificarContrasenaLegada(usuario.ContrasenaHash, contrasena);

        if (resultado == PasswordVerificationResult.Failed && !contrasenaLegadaValida)
            return null;

        if (contrasenaLegadaValida ||
            resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.ContrasenaHash = _passwordHasher.HashPassword(usuario, contrasena);
        }

        usuario.FechaUltimoAcceso = DateTime.Now;
        await _repository.UpdateAsync(usuario);

        return new UsuarioAutenticadoDTO
        {
            UsuarioId = usuario.UsuarioId,
            Nombre = usuario.Nombre,
            CorreoElectronico = usuario.CorreoElectronico,
            RolNombre = usuario.Rol.Nombre
        };
    }

    public Task<bool> RegistrarClienteAsync(UsuarioRegistroDTO dto) =>
        RegistrarAsync(dto, RolCliente);

    public async Task<ICollection<UsuarioAdministracionDTO>> ListUsuariosAdministracionAsync(
        string? buscarUsuario)
    {
        var usuarios = await _repository.ListAsync(buscarUsuario);
        return usuarios.Select(MapUsuarioAdministracion).ToList();
    }

    public async Task<UsuarioAdministracionDTO?> FindUsuarioAdministracionAsync(int usuarioId)
    {
        var usuario = await _repository.FindByIdAsync(usuarioId);
        return usuario is null ? null : MapUsuarioAdministracion(usuario);
    }

    public async Task<UsuarioEdicionDTO?> FindUsuarioEdicionAsync(int usuarioId)
    {
        var usuario = await _repository.FindByIdForAdministrationAsync(usuarioId);
        return usuario is null
            ? null
            : new UsuarioEdicionDTO
            {
                UsuarioId = usuario.UsuarioId,
                Nombre = usuario.Nombre,
                Identificacion = usuario.Identificacion,
                Telefono = usuario.Telefono,
                CorreoElectronico = usuario.CorreoElectronico,
                DireccionExacta = usuario.DireccionExacta,
                FechaNacimiento = usuario.FechaNacimiento,
                RolNombre = usuario.Rol.Nombre,
                SucursalNombre = usuario.Sucursal?.Nombre
            };
    }

    public async Task<(bool Exito, string Mensaje)> ActualizarUsuarioAsync(
        UsuarioEdicionDTO dto)
    {
        var usuario = await _repository.FindByIdAsync(dto.UsuarioId);
        if (usuario is null)
            return (false, "El usuario ya no existe.");

        var correoElectronico = NormalizarCorreo(dto.CorreoElectronico);
        if (await _repository.ExistsByCorreoElectronicoAsync(
                correoElectronico,
                dto.UsuarioId))
        {
            return (false, "Ya existe una cuenta con ese correo electrónico.");
        }

        usuario.Nombre = dto.Nombre.Trim();
        usuario.Identificacion = string.IsNullOrWhiteSpace(dto.Identificacion)
            ? null
            : dto.Identificacion.Trim();
        usuario.Telefono = dto.Telefono.Trim();
        usuario.CorreoElectronico = correoElectronico;
        usuario.DireccionExacta = dto.DireccionExacta.Trim();
        usuario.FechaNacimiento = dto.FechaNacimiento!.Value;

        await _repository.UpdateAsync(usuario);
        return (true, "La información del usuario se actualizó correctamente.");
    }

    public Task<bool> RegistrarEncargadoAsync(UsuarioRegistroDTO dto) =>
        RegistrarAsync(dto, RolEncargado);

    public Task<int?> ObtenerSucursalEncargadoAsync(int usuarioId) =>
        _repository.FindSucursalEncargadoAsync(usuarioId);

    public async Task<UsuarioRestablecimientoDTO?> CrearEnlaceRestablecimientoAsync(
        string correoElectronico)
    {
        var usuario = await _repository.FindByCorreoElectronicoAsync(
            NormalizarCorreo(correoElectronico));
        if (usuario is null || !usuario.Activo)
            return null;

        var protector = CrearProtectorRestablecimiento(usuario);
        return new UsuarioRestablecimientoDTO
        {
            Nombre = usuario.Nombre,
            CorreoElectronico = usuario.CorreoElectronico,
            Token = protector.Protect(
                NormalizarCorreo(usuario.CorreoElectronico),
                VigenciaTokenRestablecimiento)
        };
    }

    public async Task<bool> RestablecerContrasenaAsync(
        string correoElectronico,
        string token,
        string nuevaContrasena)
    {
        var usuario = await _repository.FindByCorreoElectronicoAsync(
            NormalizarCorreo(correoElectronico));
        if (usuario is null || !usuario.Activo)
            return false;

        string correoDelToken;
        try
        {
            correoDelToken = CrearProtectorRestablecimiento(usuario).Unprotect(token);
        }
        catch (CryptographicException)
        {
            return false;
        }

        if (!string.Equals(
                correoDelToken,
                NormalizarCorreo(usuario.CorreoElectronico),
                StringComparison.Ordinal))
        {
            return false;
        }

        CambiarContrasena(usuario, nuevaContrasena);
        await _repository.UpdateAsync(usuario);
        return true;
    }

    public async Task<bool> RestablecerContrasenaPorAdministradorAsync(
        int usuarioId,
        string nuevaContrasena)
    {
        var usuario = await _repository.FindByIdAsync(usuarioId);
        if (usuario is null || usuario.Rol.Nombre == "Administrador")
            return false;

        CambiarContrasena(usuario, nuevaContrasena);
        await _repository.UpdateAsync(usuario);
        return true;
    }

    private async Task<bool> RegistrarAsync(UsuarioRegistroDTO dto, string rolNombre)
    {
        var correoElectronico = NormalizarCorreo(dto.CorreoElectronico);
        if (await _repository.ExistsByCorreoElectronicoAsync(correoElectronico))
            return false;

        var rol = await _repository.FindRolByNombreAsync(rolNombre)
            ?? throw new InvalidOperationException($"No existe el rol requerido: {rolNombre}.");

        var usuario = new Usuario
        {
            RolId = rol.RolId,
            Nombre = dto.Nombre.Trim(),
            Identificacion = string.IsNullOrWhiteSpace(dto.Identificacion)
                ? null
                : dto.Identificacion.Trim(),
            Telefono = dto.Telefono.Trim(),
            CorreoElectronico = correoElectronico,
            DireccionExacta = dto.DireccionExacta.Trim(),
            FechaNacimiento = dto.FechaNacimiento!.Value,
            Activo = true
        };
        CambiarContrasena(usuario, dto.Contrasena);

        await _repository.AddAsync(usuario);
        return true;
    }

    private ITimeLimitedDataProtector CrearProtectorRestablecimiento(Usuario usuario) =>
        _dataProtectionProvider
            .CreateProtector(
                "GameFix.PasswordReset",
                usuario.UsuarioId.ToString(CultureInfo.InvariantCulture),
                usuario.ContrasenaHash)
            .ToTimeLimitedDataProtector();

    private void CambiarContrasena(Usuario usuario, string nuevaContrasena) =>
        usuario.ContrasenaHash = _passwordHasher.HashPassword(usuario, nuevaContrasena);

    private static UsuarioAdministracionDTO MapUsuarioAdministracion(Usuario usuario) =>
        new()
        {
            UsuarioId = usuario.UsuarioId,
            Nombre = usuario.Nombre,
            CorreoElectronico = usuario.CorreoElectronico,
            RolNombre = usuario.Rol.Nombre,
            SucursalNombre = usuario.Sucursal?.Nombre
        };

    private static string NormalizarCorreo(string correoElectronico) =>
        correoElectronico.Trim().ToLowerInvariant();

    private static bool VerificarContrasenaLegada(string almacenada, string ingresada)
    {
        var almacenadaBytes = Encoding.UTF8.GetBytes(almacenada);
        var ingresadaBytes = Encoding.UTF8.GetBytes(ingresada);
        return almacenadaBytes.Length > 0 &&
               CryptographicOperations.FixedTimeEquals(almacenadaBytes, ingresadaBytes);
    }
}
