using Gamefix.Application.DTOs;
using Gamefix.Infraestructure.Models;

namespace Gamefix.Application.Services.Implementations;

public partial class ServiceAgenda
{
    public async Task<(bool Exito, string Mensaje)> AddRepeticionAsync(RepeticionHorarioDTO dto)
    {
        if (!dto.FechaInicio.HasValue || dto.FechaInicio.Value < DateOnly.FromDateTime(DateTime.Today))
            return (false, "Calendar_RepetitionPastDate");

        if (!dto.FechaFin.HasValue || dto.FechaFin.Value < dto.FechaInicio.Value)
            return (false, "Report_InvalidDateRange");

        if (dto.DiaSemana is < 1 or > 6)
            return (false, "Calendar_RepetitionDayInvalid");

        if (!HorarioRepeticion.PrimeraFecha(dto.FechaInicio.Value, dto.FechaFin.Value, dto.DiaSemana).HasValue)
            return (false, "Calendar_RepetitionMissingDay");

        if (!dto.HoraApertura.HasValue || !dto.HoraCierre.HasValue ||
            dto.HoraCierre.Value <= dto.HoraApertura.Value)
        {
            return (false, "Calendar_RepetitionHoursOrder");
        }

        if (dto.HoraApertura.Value.Ticks % TimeSpan.TicksPerHour != 0 ||
            dto.HoraCierre.Value.Ticks % TimeSpan.TicksPerHour != 0)
        {
            return (false, "Calendar_RepetitionWholeHours");
        }

        var resultado = await _repository.AddRepeticionAsync(new HorarioRepeticion
        {
            SucursalId = dto.SucursalId,
            DiaSemana = dto.DiaSemana,
            FechaInicio = dto.FechaInicio.Value,
            FechaFin = dto.FechaFin.Value,
            HoraApertura = dto.HoraApertura.Value,
            HoraCierre = dto.HoraCierre.Value
        });

        return resultado switch
        {
            ResultadoRepeticion.Guardada => (true, "Calendar_RepetitionCreated"),
            ResultadoRepeticion.HorarioSuperpuesto => (false, "Calendar_RepetitionScheduleConflict"),
            ResultadoRepeticion.BloqueoSuperpuesto => (false, "Calendar_RepetitionBlockConflict"),
            _ => (false, "Calendar_RepetitionStoragePending")
        };
    }

    private async Task<IEnumerable<RepeticionHorarioDTO>> ListarRepeticionesAsync(int sucursalId) =>
        (await _repository.ListRepeticionesAsync(sucursalId))
            .Select(item => new RepeticionHorarioDTO
            {
                SucursalId = item.SucursalId,
                DiaSemana = item.DiaSemana,
                FechaInicio = item.FechaInicio,
                FechaFin = item.FechaFin,
                HoraApertura = item.HoraApertura,
                HoraCierre = item.HoraCierre
            });

    private async Task AgregarRepeticionesCalendarioAsync(
        DateOnly inicio, DateOnly fin, int? sucursalId, ICollection<AgendaCalendarioEventoDTO> eventos)
    {
        var periodos = await _repository.ListRepeticionesAsync(sucursalId, inicio, fin);
        foreach (var periodo in periodos)
        {
            var desde = periodo.FechaInicio > inicio ? periodo.FechaInicio : inicio;
            var hasta = periodo.FechaFin < fin ? periodo.FechaFin : fin.AddDays(-1);
            var primera = HorarioRepeticion.PrimeraFecha(desde, hasta, periodo.DiaSemana);
            if (!primera.HasValue)
                continue;

            for (var dia = primera.Value.DayNumber; dia <= hasta.DayNumber; dia += 7)
            {
                var fecha = DateOnly.FromDayNumber(dia);
                eventos.Add(new AgendaCalendarioEventoDTO
                {
                    Id = $"repeticion-{periodo.HorarioRepeticionId}-{fecha:yyyyMMdd}",
                    Tipo = "horario",
                    Inicio = fecha.ToDateTime(periodo.HoraApertura),
                    Fin = fecha.ToDateTime(periodo.HoraCierre),
                    Presentacion = "background",
                    Color = "#D1E7DD",
                    SucursalNombre = periodo.Sucursal.Nombre
                });
            }
        }
    }
}
