namespace Gamefix.Application.DTOs;

public class ReporteReservasDTO
{
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public int? EstadoReservaId { get; set; }
    public int? SucursalId { get; set; }
    public bool Consultado { get; set; }
    public IReadOnlyList<EstadoReporteReservaDTO> Estados { get; set; } = [];
    public IReadOnlyList<FilaReporteReservaDTO> Reservas { get; set; } = [];
}

public sealed record EstadoReporteReservaDTO(int Id, string Nombre);

public sealed record FilaReporteReservaDTO(
    string Codigo, DateTime FechaHoraInicio, string Cliente, string Sucursal,
    string Servicio, string Estado);
