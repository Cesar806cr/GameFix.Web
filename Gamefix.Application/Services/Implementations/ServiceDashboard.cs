using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Infraestructure.Repository.Interfaces;

namespace Gamefix.Application.Services.Implementations;

public class ServiceDashboard : IServiceDashboard
{
    private readonly IRepositoryFactura _repositoryFactura;
    private readonly IRepositoryReserva _repositoryReserva;

    public ServiceDashboard(
        IRepositoryFactura repositoryFactura,
        IRepositoryReserva repositoryReserva)
    {
        _repositoryFactura = repositoryFactura;
        _repositoryReserva = repositoryReserva;
    }

    public async Task<DashboardDTO> ObtenerDatosAsync(int? sucursalId)
    {
        var hoy = DateTime.Today;
        var productos = await _repositoryFactura.ObtenerProductosMasVendidosAsync(sucursalId);
        var reservas = await _repositoryReserva.ObtenerReservasPorEstadoAsync(
            hoy,
            hoy.AddDays(1),
            sucursalId);

        return new DashboardDTO
        {
            Fecha = hoy,
            ProductosMasVendidos = productos
                .Select(producto => new ProductoMasVendidoDTO
                {
                    Nombre = producto.Nombre,
                    UnidadesVendidas = producto.UnidadesVendidas
                })
                .ToList(),
            ReservasPorEstado = reservas
                .Select(reserva => new ReservaPorEstadoDTO
                {
                    NombreEstado = reserva.NombreEstado,
                    Color = reserva.Color,
                    Cantidad = reserva.Cantidad
                })
                .ToList()
        };
    }
}
