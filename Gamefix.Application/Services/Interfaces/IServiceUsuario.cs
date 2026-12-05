using Gamefix.Application.DTOs;

namespace Gamefix.Application.Services.Interfaces;

public interface IServiceUsuario
{
    Task<UsuarioAutenticadoDTO?> AutenticarAsync(string correoElectronico, string contrasena);
    Task<bool> RegistrarClienteAsync(UsuarioRegistroDTO dto);
    Task<ICollection<UsuarioAdministracionDTO>> ListUsuariosAdministracionAsync(string? buscarUsuario);
    Task<UsuarioAdministracionDTO?> FindUsuarioAdministracionAsync(int usuarioId);
    Task<UsuarioEdicionDTO?> FindUsuarioEdicionAsync(int usuarioId);
    Task<(bool Exito, string Mensaje)> ActualizarUsuarioAsync(UsuarioEdicionDTO dto);
    Task<bool> RegistrarEncargadoAsync(UsuarioRegistroDTO dto);
    Task<int?> ObtenerSucursalEncargadoAsync(int usuarioId);
    Task<UsuarioRestablecimientoDTO?> CrearEnlaceRestablecimientoAsync(string correoElectronico);
    Task<bool> RestablecerContrasenaAsync(string correoElectronico, string token, string nuevaContrasena);
    Task<bool> RestablecerContrasenaPorAdministradorAsync(int usuarioId, string nuevaContrasena);
}
