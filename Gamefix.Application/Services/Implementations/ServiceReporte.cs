using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Infraestructure.Repository.Interfaces;

namespace Gamefix.Application.Services.Implementations;

public partial class ServiceReporte : IServiceReporte
{
    private readonly IRepositoryFactura _repositoryFactura;
    private readonly IRepositoryReserva _repositoryReserva;

    public ServiceReporte(IRepositoryFactura repositoryFactura, IRepositoryReserva repositoryReserva)
    {
        _repositoryFactura = repositoryFactura;
        _repositoryReserva = repositoryReserva;
    }

    public async Task<ReporteVentasDTO> VentasPorClienteAsync(
        int? clienteId = null, int? sucursalId = null)
    {
        var clientes = (await _repositoryFactura.ListClientesAsync(sucursalId))
            .Select(cliente => new UsuarioOpcionDTO
            {
                UsuarioId = cliente.UsuarioId,
                Nombre = cliente.Nombre
            })
            .ToList();
        var reporte = new ReporteVentasDTO
        {
            ClienteId = clienteId,
            Clientes = clientes
        };

        var cliente = clientes.FirstOrDefault(item => item.UsuarioId == clienteId);
        if (cliente is null)
            return reporte;

        reporte.ClienteNombre = cliente.Nombre;
        var facturas = await _repositoryFactura.ListAsync(
            sucursalId, clienteId: cliente.UsuarioId, estadoFactura: "Pagada");
        reporte.Ventas = facturas
            .Where(factura => !factura.EsProforma)
            .OrderBy(factura => factura.FechaEmision)
            .ThenBy(factura => factura.FacturaId)
            .Select(factura => new VentaReporteDTO(
                factura.NumeroFactura, factura.FechaEmision, factura.Total))
            .ToList();

        return reporte;
    }
}
