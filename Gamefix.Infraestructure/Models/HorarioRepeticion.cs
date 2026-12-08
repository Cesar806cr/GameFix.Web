namespace Gamefix.Infraestructure.Models;

public class HorarioRepeticion
{
    public int HorarioRepeticionId { get; set; }
    public int SucursalId { get; set; }
    public byte DiaSemana { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
    public TimeOnly HoraApertura { get; set; }
    public TimeOnly HoraCierre { get; set; }
    public Sucursal Sucursal { get; set; } = null!;

    public static DateOnly? PrimeraFecha(DateOnly inicio, DateOnly fin, byte diaSemana)
    {
        var desplazamiento = (diaSemana - (int)inicio.DayOfWeek + 7) % 7;
        return fin.DayNumber - inicio.DayNumber >= desplazamiento
            ? inicio.AddDays(desplazamiento)
            : null;
    }
}

public enum ResultadoRepeticion
{
    Guardada,
    HorarioSuperpuesto,
    BloqueoSuperpuesto,
    TablaPendiente
}
