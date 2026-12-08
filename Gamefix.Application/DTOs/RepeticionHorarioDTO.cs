using System.ComponentModel.DataAnnotations;

namespace Gamefix.Application.DTOs;

public record RepeticionHorarioDTO
{
    [Range(1, int.MaxValue, ErrorMessage = "Calendar_RepetitionBranchInvalid")]
    public int SucursalId { get; set; }

    [Range(1, 6, ErrorMessage = "Calendar_RepetitionDayInvalid")]
    public byte DiaSemana { get; set; } = 1;

    [Required(ErrorMessage = "Report_StartDateRequired")]
    public DateOnly? FechaInicio { get; set; }

    [Required(ErrorMessage = "Report_EndDateRequired")]
    public DateOnly? FechaFin { get; set; }

    [Required(ErrorMessage = "Calendar_RepetitionOpeningRequired")]
    public TimeOnly? HoraApertura { get; set; }

    [Required(ErrorMessage = "Calendar_RepetitionClosingRequired")]
    public TimeOnly? HoraCierre { get; set; }
}
