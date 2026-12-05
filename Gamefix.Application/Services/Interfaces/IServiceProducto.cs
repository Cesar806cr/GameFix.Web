using Gamefix.Application.DTOs;
using Gamefix.Infraestructure.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gamefix.Application.Services.Interfaces
{
    public interface IServiceProducto
    {
        Task<ICollection<ProductoDTO>> ListAsync(int? categoriaProductoId = null);

        Task<ProductoDTO?> FindByIdAsync(int id);
            Task<ICollection<CategoriaProductoDTO>> ListCategoriasAsync();
            Task AddAsync(ProductoDTO dto);
            Task UpdateAsync(ProductoDTO dto);
    }
}
