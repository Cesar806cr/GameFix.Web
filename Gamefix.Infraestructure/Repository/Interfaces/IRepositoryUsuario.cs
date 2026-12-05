using Gamefix.Infraestructure.Models;

namespace Gamefix.Infraestructure.Repository.Interfaces;

public interface IRepositoryUsuario
{
    Task<Usuario?> FindByCorreoElectronicoAsync(string correoElectronico);
    Task<Usuario?> FindByIdAsync(int usuarioId);
    Task<bool> ExistsByCorreoElectronicoAsync(string correoElectronico);
    Task<bool> ExistsByCorreoElectronicoAsync(string correoElectronico, int excluirUsuarioId);
    Task<Rol?> FindRolByNombreAsync(string nombre);
    Task<ICollection<Usuario>> ListAsync(string? buscarCliente);
    Task<Usuario?> FindByIdForAdministrationAsync(int usuarioId);
    Task<int?> FindSucursalEncargadoAsync(int usuarioId);
    Task AddAsync(Usuario usuario);
    Task UpdateAsync(Usuario usuario);
}
