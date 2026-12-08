using System.Data;
using Gamefix.Infraestructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Gamefix.Infraestructure.Repository.Implementations;

public partial class RepositoryAgenda
{
    public async Task<ICollection<HorarioRepeticion>> ListRepeticionesAsync(
        int? sucursalId, DateOnly? inicio = null, DateOnly? finExclusivo = null)
    {
        if (!await _context.TablaRepeticionesDisponibleAsync())
            return [];

        return await _context.HorariosRepetidos
            .AsNoTracking()
            .Include(repeticion => repeticion.Sucursal)
            .Where(repeticion => repeticion.Sucursal.Activa &&
                (!sucursalId.HasValue || repeticion.SucursalId == sucursalId.Value) &&
                (!inicio.HasValue || repeticion.FechaFin >= inicio.Value) &&
                (!finExclusivo.HasValue || repeticion.FechaInicio < finExclusivo.Value))
            .OrderBy(repeticion => repeticion.FechaInicio)
            .ThenBy(repeticion => repeticion.DiaSemana)
            .ThenBy(repeticion => repeticion.HoraApertura)
            .ToListAsync();
    }

    public async Task<ResultadoRepeticion> AddRepeticionAsync(HorarioRepeticion item)
    {
        if (!await _context.TablaRepeticionesDisponibleAsync())
            return ResultadoRepeticion.TablaPendiente;

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var horarioSemanal = await _context.HorarioSucursal.AnyAsync(horario =>
            horario.SucursalId == item.SucursalId && horario.Activo &&
            horario.DiaSemana == item.DiaSemana &&
            horario.HoraApertura < item.HoraCierre && horario.HoraCierre > item.HoraApertura);

        if (horarioSemanal || await RepeticionSuperpuestaAsync(
                item.SucursalId, item.DiaSemana, item.FechaInicio, item.FechaFin,
                item.HoraApertura, item.HoraCierre))
        {
            return ResultadoRepeticion.HorarioSuperpuesto;
        }

        var bloqueos = await _context.BloqueoHorario.AsNoTracking()
            .Where(bloqueo => bloqueo.SucursalId == item.SucursalId && bloqueo.Activo &&
                bloqueo.FechaInicio <= item.FechaFin && bloqueo.FechaFin >= item.FechaInicio)
            .ToListAsync();

        if (bloqueos.Any(bloqueo =>
            RangesOverlap(item.HoraApertura, item.HoraCierre, bloqueo.HoraInicio, bloqueo.HoraFin) &&
            CoincideDia(item.FechaInicio, item.FechaFin, bloqueo.FechaInicio, bloqueo.FechaFin, item.DiaSemana)))
        {
            return ResultadoRepeticion.BloqueoSuperpuesto;
        }

        _context.HorariosRepetidos.Add(item);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return ResultadoRepeticion.Guardada;
    }

    private async Task<bool> RepeticionSuperpuestaAsync(
        int sucursalId, byte? diaSemana, DateOnly inicio, DateOnly fin, TimeOnly? apertura, TimeOnly? cierre)
    {
        if (!await _context.TablaRepeticionesDisponibleAsync())
            return false;

        var repetidos = await _context.HorariosRepetidos
            .AsNoTracking()
            .Where(item => item.SucursalId == sucursalId &&
                (!diaSemana.HasValue || item.DiaSemana == diaSemana.Value) &&
                item.FechaInicio <= fin && item.FechaFin >= inicio)
            .ToListAsync();

        return repetidos.Any(item =>
            RangesOverlap(item.HoraApertura, item.HoraCierre, apertura, cierre) &&
            CoincideDia(item.FechaInicio, item.FechaFin, inicio, fin, item.DiaSemana));
    }

    private static bool CoincideDia(DateOnly inicio, DateOnly fin, DateOnly otroInicio, DateOnly otroFin, byte dia) =>
        HorarioRepeticion.PrimeraFecha(
            inicio > otroInicio ? inicio : otroInicio, fin < otroFin ? fin : otroFin, dia).HasValue;
}
