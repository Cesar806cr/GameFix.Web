namespace Gamefix.Application.DTOs;

public record NotificacionDTO
{
    public int NotificacionId { get; set; }
    public int ReservaId { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public DateTime FechaEnviada { get; set; }
    public string CodigoReserva { get; set; } = string.Empty;
    public DateTime FechaHoraInicio { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public string ServicioNombre { get; set; } = string.Empty;
}
