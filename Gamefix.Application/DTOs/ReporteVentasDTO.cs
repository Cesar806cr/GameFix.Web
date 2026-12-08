namespace Gamefix.Application.DTOs;

public class ReporteVentasDTO
{
    public int? ClienteId { get; set; }
    public string? ClienteNombre { get; set; }
    public IReadOnlyList<UsuarioOpcionDTO> Clientes { get; set; } = [];
    public IReadOnlyList<VentaReporteDTO> Ventas { get; set; } = [];
    public decimal Total => Ventas.Sum(venta => venta.Total);
}

public record VentaReporteDTO(string NumeroFactura, DateTime FechaEmision, decimal Total);
