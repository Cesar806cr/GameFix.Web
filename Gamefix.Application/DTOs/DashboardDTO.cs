namespace Gamefix.Application.DTOs;

public record DashboardDTO
{
    public DateTime Fecha { get; set; }
    public List<ProductoMasVendidoDTO> ProductosMasVendidos { get; set; } = [];
    public List<ReservaPorEstadoDTO> ReservasPorEstado { get; set; } = [];
}

public record ProductoMasVendidoDTO
{
    public string Nombre { get; set; } = string.Empty;
    public decimal UnidadesVendidas { get; set; }
}

public record ReservaPorEstadoDTO
{
    public string NombreEstado { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public int Cantidad { get; set; }
}
