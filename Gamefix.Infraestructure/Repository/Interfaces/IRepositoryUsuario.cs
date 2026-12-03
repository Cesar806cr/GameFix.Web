using Gamefix.Infraestructure.Models;

namespace Gamefix.Infraestructure.Repository.Interfaces;

public interface IRepositoryUsuario
{
    Task<Usuario?> FindByCorreoElectronicoAsync(string correoElectronico);
    Task<Usuario?> FindByIdAsync(int usuarioId);
    Task<bool> ExistsByCorreoElectronicoAsync(string correoElectronico);
    Task<Rol?> FindRolByNombreAsync(string nombre);
    Task<ICollection<Usuario>> ListAsync();
    Task<int?> FindSucursalEncargadoAsync(int usuarioId);
    Task AddAsync(Usuario usuario);
    Task UpdateAsync(Usuario usuario);
}
