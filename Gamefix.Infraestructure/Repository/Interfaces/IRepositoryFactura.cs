using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Models;

namespace Gamefix.Infraestructure.Repository.Interfaces;

public interface IRepositoryFactura
{
    Task<ICollection<Factura>> ListAsync(
        int? sucursalId,
        int? clienteId = null,
        DateTime? fecha = null,
        string? reservaCodigo = null,
        int? encargadoId = null,
        string? estadoFactura = null);
    Task<IReadOnlyList<ProductoMasVendidoResultado>> ObtenerProductosMasVendidosAsync(int? sucursalId);
    Task<Factura?> FindByIdAsync(int id, int? sucursalId, int? clienteId = null);
    Task<ICollection<Usuario>> ListClientesAsync(int? sucursalId = null);
    Task<ICollection<Usuario>> ListEncargadosAsync(int? sucursalId);
    Task<Usuario?> FindUsuarioAsync(int usuarioId);
    Task<Sucursal?> FindSucursalAsync(int sucursalId);
    Task<ICollection<Servicio>> ListServiciosAsync();
    Task<ICollection<Producto>> ListProductosAsync();
    Task<string> GenerateNumeroAsync(bool esProforma, int sucursalId);
    Task AddAsync(Factura factura);
    Task UpdateAsync(Factura factura);
    Task<bool> TryRegisterPaymentAndDecreaseInventoryAsync(
        Factura factura,
        int sucursalId,
        string expectedState);
    Task<bool> UpdateProformaAsync(
        int facturaId,
        int sucursalId,
        int usuarioRegistroId,
        ICollection<DetalleFactura> detalles,
        decimal subtotal,
        decimal impuesto,
        decimal total,
        string? observaciones);
}
