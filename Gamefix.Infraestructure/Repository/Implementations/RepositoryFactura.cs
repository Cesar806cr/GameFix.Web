using Gamefix.Infraestructure.Data;
using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Interfaces;
using Gamefix.Infraestructure.Repository.Models;
using Microsoft.EntityFrameworkCore;

namespace Gamefix.Infraestructure.Repository.Implementations;

public class RepositoryFactura : IRepositoryFactura
{
    private readonly GameFixContext _context;

    public RepositoryFactura(GameFixContext context)
    {
        _context = context;
    }

    public async Task<ICollection<Factura>> ListAsync(
        int? sucursalId,
        int? clienteId = null,
        DateTime? fecha = null,
        string? reservaCodigo = null,
        int? encargadoId = null,
        string? estadoFactura = null)
    {
        var query = Query();

        if (sucursalId.HasValue)
            query = query.Where(factura => factura.SucursalId == sucursalId.Value);

        if (clienteId.HasValue)
            query = query.Where(factura => factura.ClienteId == clienteId.Value);

        if (fecha.HasValue)
        {
            var siguiente = fecha.Value.Date.AddDays(1);
            query = query.Where(factura =>
                factura.FechaEmision >= fecha.Value.Date &&
                factura.FechaEmision < siguiente);
        }

        if (!string.IsNullOrWhiteSpace(reservaCodigo))
        {
            var codigo = reservaCodigo.Trim();
            query = query.Where(factura =>
                factura.Reserva != null &&
                factura.Reserva.CodigoReserva.Contains(codigo));
        }

        if (encargadoId.HasValue)
        {
            query = query.Where(factura =>
                factura.Sucursal.Usuario.Any(usuario =>
                    usuario.UsuarioId == encargadoId.Value &&
                    usuario.Activo &&
                    usuario.Rol.Nombre == "Encargado"));
        }

        if (!string.IsNullOrWhiteSpace(estadoFactura))
            query = query.Where(factura => factura.EstadoFactura == estadoFactura);

        return await query
            .OrderByDescending(factura => factura.FechaEmision)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<ProductoMasVendidoResultado>> ObtenerProductosMasVendidosAsync(
        int? sucursalId)
    {
        var productos = await _context.DetalleFactura
            .AsNoTracking()
            .Where(detalle =>
                detalle.ProductoId.HasValue &&
                !detalle.Factura.EsProforma &&
                detalle.Factura.EstadoFactura == "Pagada" &&
                (!sucursalId.HasValue || detalle.Factura.SucursalId == sucursalId.Value))
            .GroupBy(detalle => new
            {
                detalle.ProductoId,
                Nombre = detalle.Producto!.Nombre
            })
            .Select(grupo => new
            {
                grupo.Key.Nombre,
                UnidadesVendidas = grupo.Sum(detalle => detalle.Cantidad)
            })
            .OrderByDescending(producto => producto.UnidadesVendidas)
            .ThenBy(producto => producto.Nombre)
            .Take(3)
            .ToListAsync();

        return productos
            .Select(producto => new ProductoMasVendidoResultado(
                producto.Nombre,
                producto.UnidadesVendidas))
            .ToList();
    }

    public async Task<Factura?> FindByIdAsync(
        int id,
        int? sucursalId,
        int? clienteId = null)
    {
        var query = Query().Where(factura => factura.FacturaId == id);

        if (sucursalId.HasValue)
            query = query.Where(factura => factura.SucursalId == sucursalId.Value);

        if (clienteId.HasValue)
            query = query.Where(factura => factura.ClienteId == clienteId.Value);

        return await query.FirstOrDefaultAsync();
    }

    public async Task<ICollection<Usuario>> ListClientesAsync(int? sucursalId = null) =>
        await _context.Usuario
            .Where(usuario => usuario.RolId == 3 && usuario.Activo &&
                (!sucursalId.HasValue ||
                 usuario.FacturaCliente.Any(factura => factura.SucursalId == sucursalId.Value)))
            .OrderBy(usuario => usuario.Nombre)
            .AsNoTracking()
            .ToListAsync();

    public async Task<ICollection<Usuario>> ListEncargadosAsync(int? sucursalId) =>
        await _context.Usuario
            .Where(usuario =>
                usuario.Activo &&
                usuario.Rol.Nombre == "Encargado" &&
                (!sucursalId.HasValue || usuario.SucursalId == sucursalId.Value))
            .OrderBy(usuario => usuario.Nombre)
            .AsNoTracking()
            .ToListAsync();

    public Task<Usuario?> FindUsuarioAsync(int usuarioId) =>
        _context.Usuario
            .AsNoTracking()
            .FirstOrDefaultAsync(usuario => usuario.UsuarioId == usuarioId && usuario.Activo);

    public Task<Sucursal?> FindSucursalAsync(int sucursalId) =>
        _context.Sucursal
            .AsNoTracking()
            .FirstOrDefaultAsync(sucursal => sucursal.SucursalId == sucursalId && sucursal.Activa);

    public async Task<ICollection<Servicio>> ListServiciosAsync() =>
        await _context.Servicio
            .Where(servicio => servicio.Activo)
            .OrderBy(servicio => servicio.Nombre)
            .AsNoTracking()
            .ToListAsync();

    public async Task<ICollection<Producto>> ListProductosAsync() =>
        await _context.Producto
            .Where(producto => producto.Activo && producto.Existencia > 0)
            .OrderBy(producto => producto.Nombre)
            .AsNoTracking()
            .ToListAsync();

    public async Task<string> GenerateNumeroAsync(bool esProforma, int sucursalId)
    {
        var prefijoNumeroFactura = esProforma ? "PRO-" : "FAC-";
        var numeros = await _context.Factura
            .Where(factura => factura.NumeroFactura.StartsWith(prefijoNumeroFactura))
            .Select(factura => factura.NumeroFactura)
            .AsNoTracking()
            .ToListAsync();

        var siguiente = numeros
            .Select(numero => numero.Length > prefijoNumeroFactura.Length &&
                              int.TryParse(numero[prefijoNumeroFactura.Length..], out var valor)
                ? valor
                : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        return $"{prefijoNumeroFactura}{siguiente:0000}";
    }

    public async Task AddAsync(Factura factura)
    {
        _context.Factura.Add(factura);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Factura factura)
    {
        _context.Factura.Attach(factura);
        _context.Entry(factura).Property(item => item.NumeroFactura).IsModified = true;
        _context.Entry(factura).Property(item => item.UsuarioRegistroId).IsModified = true;
        _context.Entry(factura).Property(item => item.FechaEmision).IsModified = true;
        _context.Entry(factura).Property(item => item.EsProforma).IsModified = true;
        _context.Entry(factura).Property(item => item.EstadoFactura).IsModified = true;
        _context.Entry(factura).Property(item => item.FechaPago).IsModified = true;
        _context.Entry(factura).Property(item => item.MetodoPago).IsModified = true;
        _context.Entry(factura).Property(item => item.MontoRecibido).IsModified = true;
        _context.Entry(factura).Property(item => item.Vuelto).IsModified = true;
        await _context.SaveChangesAsync();
    }

    public async Task<bool> TryRegisterPaymentAndDecreaseInventoryAsync(
        Factura factura,
        int sucursalId,
        string expectedState)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var proformaEsperada = expectedState == "Proforma";
        var facturaActualizada = await _context.Factura
            .Where(item =>
                item.FacturaId == factura.FacturaId &&
                item.SucursalId == sucursalId &&
                item.EsProforma == proformaEsperada &&
                item.EstadoFactura == expectedState)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.NumeroFactura, factura.NumeroFactura)
                .SetProperty(item => item.UsuarioRegistroId, factura.UsuarioRegistroId)
                .SetProperty(item => item.FechaEmision, factura.FechaEmision)
                .SetProperty(item => item.EsProforma, factura.EsProforma)
                .SetProperty(item => item.EstadoFactura, factura.EstadoFactura)
                .SetProperty(item => item.FechaPago, factura.FechaPago)
                .SetProperty(item => item.Descuento, factura.Descuento)
                .SetProperty(item => item.Total, factura.Total)
                .SetProperty(item => item.MetodoPago, factura.MetodoPago)
                .SetProperty(item => item.MontoRecibido, factura.MontoRecibido)
                .SetProperty(item => item.Vuelto, factura.Vuelto));

        if (facturaActualizada != 1)
        {
            await transaction.RollbackAsync();
            return false;
        }

        var cantidadesProducto = factura.DetalleFactura
            .Where(detalle => detalle.ProductoId.HasValue)
            .GroupBy(detalle => detalle.ProductoId!.Value)
            .Select(grupo => new
            {
                ProductoId = grupo.Key,
                Cantidad = grupo.Sum(detalle => detalle.Cantidad)
            })
            .OrderBy(item => item.ProductoId);

        foreach (var item in cantidadesProducto)
        {
            if (item.Cantidad <= 0 ||
                item.Cantidad != decimal.Truncate(item.Cantidad) ||
                item.Cantidad > int.MaxValue)
            {
                throw new InvalidOperationException(
                    "La cantidad de productos de la factura no es válida para actualizar el inventario.");
            }

            var cantidad = decimal.ToInt32(item.Cantidad);
            var productosActualizados = await _context.Producto
                .Where(producto =>
                    producto.ProductoId == item.ProductoId &&
                    producto.Activo &&
                    producto.Existencia >= cantidad)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        producto => producto.Existencia,
                        producto => producto.Existencia - cantidad));

            if (productosActualizados != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }
        }

        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> UpdateProformaAsync(
        int facturaId,
        int sucursalId,
        int usuarioRegistroId,
        ICollection<DetalleFactura> detalles,
        decimal subtotal,
        decimal impuesto,
        decimal total,
        string? observaciones)
    {
        var proforma = await _context.Factura
            .Include(factura => factura.DetalleFactura)
            .FirstOrDefaultAsync(factura =>
                factura.FacturaId == facturaId &&
                factura.SucursalId == sucursalId &&
                factura.EsProforma);

        if (proforma is null)
            return false;

        _context.DetalleFactura.RemoveRange(proforma.DetalleFactura);
        foreach (var detalle in detalles)
        {
            detalle.FacturaId = proforma.FacturaId;
            _context.DetalleFactura.Add(detalle);
        }

        proforma.UsuarioRegistroId = usuarioRegistroId;
        proforma.Subtotal = subtotal;
        proforma.Impuesto = impuesto;
        proforma.Total = total;
        proforma.Observaciones = observaciones;
        proforma.Descuento = 0m;

        await _context.SaveChangesAsync();
        return true;
    }

    private IQueryable<Factura> Query()
    {
        return _context.Factura
            .Include(factura => factura.Cliente)
            .Include(factura => factura.Sucursal)
                .ThenInclude(sucursal => sucursal.Usuario)
                    .ThenInclude(usuario => usuario.Rol)
            .Include(factura => factura.UsuarioRegistro)
            .Include(factura => factura.Reserva)
                .ThenInclude(reserva => reserva!.EstadoReserva)
            .Include(factura => factura.DetalleFactura)
                .ThenInclude(detalle => detalle.Producto)
            .Include(factura => factura.DetalleFactura)
                .ThenInclude(detalle => detalle.Servicio)
            .AsNoTracking();
    }
}
