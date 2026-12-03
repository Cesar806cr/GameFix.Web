using Gamefix.Infraestructure.Data;
using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Gamefix.Infraestructure.Repository.Implementations;

public class RepositoryUsuario : IRepositoryUsuario
{
    private readonly GameFixContext _context;

    public RepositoryUsuario(GameFixContext context) => _context = context;

    public Task<Usuario?> FindByCorreoElectronicoAsync(string correoElectronico) =>
        _context.Usuario
            .Include(usuario => usuario.Rol)
            .FirstOrDefaultAsync(usuario => usuario.CorreoElectronico == correoElectronico);

    public Task<Usuario?> FindByIdAsync(int usuarioId) =>
        _context.Usuario
            .Include(usuario => usuario.Rol)
            .FirstOrDefaultAsync(usuario => usuario.UsuarioId == usuarioId);

    public Task<bool> ExistsByCorreoElectronicoAsync(string correoElectronico) =>
        _context.Usuario.AnyAsync(usuario => usuario.CorreoElectronico == correoElectronico);

    public Task<Rol?> FindRolByNombreAsync(string nombre) =>
        _context.Rol.FirstOrDefaultAsync(rol => rol.Nombre == nombre);

    public async Task<ICollection<Usuario>> ListAsync() =>
        await _context.Usuario
            .Include(usuario => usuario.Rol)
            .Include(usuario => usuario.Sucursal)
            .OrderBy(usuario => usuario.Nombre)
            .AsNoTracking()
            .ToListAsync();

    public Task<int?> FindSucursalEncargadoAsync(int usuarioId) =>
        _context.Usuario
            .Where(usuario => usuario.UsuarioId == usuarioId &&
                              usuario.Activo &&
                              usuario.Rol.Nombre == "Encargado")
            .Select(usuario => usuario.SucursalId)
            .FirstOrDefaultAsync();

    public async Task AddAsync(Usuario usuario)
    {
        _context.Usuario.Add(usuario);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Usuario usuario)
    {
        await _context.SaveChangesAsync();
    }
}
