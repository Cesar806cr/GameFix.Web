using Gamefix.Infraestructure.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gamefix.Infraestructure.Repository.Interfaces
{
    public interface IRepositoryProducto
    {
        Task<ICollection<Producto>> ListAsync(int? categoriaProductoId = null);
        Task<Producto?> FindByIdAsync(int id);
        Task<ICollection<CategoriaProducto>> ListCategoriasAsync();
        Task AddAsync(Producto entity);
        Task UpdateAsync(Producto entity);
    }
}
