using Gamefix.Infraestructure.Data;
using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Gamefix.Infraestructure.Repository.Implementations;

public class RepositoryReserva : IRepositoryReserva
{
    private readonly GameFixContext _context;

    public RepositoryReserva(GameFixContext context)
    {
        _context = context;
    }

    public async Task<ICollection<Reserva>> ListBySucursalAsync(int sucursalId, int? clienteId = null, DateTime? fecha = null)
    {
        var query = Query()
            .Where(reserva => reserva.SucursalId == sucursalId)
            .AsQueryable();

        if (clienteId.HasValue)
            query = query.Where(reserva => reserva.ClienteId == clienteId.Value);

        if (fecha.HasValue)
        {
            var siguiente = fecha.Value.Date.AddDays(1);
            query = query.Where(reserva =>
                reserva.FechaHoraInicio >= fecha.Value.Date &&
                reserva.FechaHoraInicio < siguiente);
        }

        return await query
            .OrderByDescending(reserva => reserva.FechaHoraInicio)
            .ToListAsync();
    }

    public async Task<ICollection<Reserva>> ListByClienteAsync(
        int clienteId,
        DateTime? fecha = null)
    {
        var query = Query()
            .Where(reserva => reserva.ClienteId == clienteId)
            .AsQueryable();

        if (fecha.HasValue)
        {
            var siguiente = fecha.Value.Date.AddDays(1);
            query = query.Where(reserva =>
                reserva.FechaHoraInicio >= fecha.Value.Date &&
                reserva.FechaHoraInicio < siguiente);
        }

        return await query
            .OrderByDescending(reserva => reserva.FechaHoraInicio)
            .ToListAsync();
    }

    public async Task<Reserva?> FindByIdAsync(int id, int sucursalId)
    {
        return await Query()
            .FirstOrDefaultAsync(reserva =>
                reserva.ReservaId == id && reserva.SucursalId == sucursalId);
    }

    public async Task<Reserva?> FindByIdForClienteAsync(int id, int clienteId)
    {
        return await Query()
            .FirstOrDefaultAsync(reserva =>
                reserva.ReservaId == id && reserva.ClienteId == clienteId);
    }

    public async Task<bool> ConfirmarReservaClienteAsync(int id, int clienteId)
    {
        var reserva = await _context.Reserva
            .FirstOrDefaultAsync(item =>
                item.ReservaId == id &&
                item.ClienteId == clienteId &&
                item.EstadoReservaId == 1 &&
                item.NotificacionEnviada);

        if (reserva is null)
            return false;

        reserva.EstadoReservaId = 2;
        reserva.FechaActualizacion = DateTime.Now;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<ICollection<Usuario>> ListClientesAsync() =>
        await _context.Usuario
            .Where(usuario => usuario.RolId == 3 && usuario.Activo)
            .OrderBy(usuario => usuario.Nombre)
            .AsNoTracking()
            .ToListAsync();

    public Task<Usuario?> FindClienteAsync(int clienteId) =>
        _context.Usuario
            .AsNoTracking()
            .FirstOrDefaultAsync(usuario =>
                usuario.UsuarioId == clienteId &&
                usuario.RolId == 3 &&
                usuario.Activo);

    public async Task<ICollection<Servicio>> ListServiciosAsync() =>
        await _context.Servicio
            .Where(servicio => servicio.Activo)
            .OrderBy(servicio => servicio.Nombre)
            .AsNoTracking()
            .ToListAsync();

    public async Task<ICollection<Sucursal>> ListSucursalesActivasAsync() =>
        await _context.Sucursal
            .Where(sucursal => sucursal.Activa)
            .OrderBy(sucursal => sucursal.Nombre)
            .AsNoTracking()
            .ToListAsync();

    public Task<Sucursal?> FindSucursalAsync(int sucursalId) =>
        _context.Sucursal
            .AsNoTracking()
            .FirstOrDefaultAsync(sucursal => sucursal.SucursalId == sucursalId && sucursal.Activa);

    public async Task<string> GenerateProformaNumeroAsync()
    {
        const string prefijoNumeroProforma = "PRO-";
        var numeros = await _context.Factura
            .Where(factura => factura.NumeroFactura.StartsWith(prefijoNumeroProforma))
            .Select(factura => factura.NumeroFactura)
            .AsNoTracking()
            .ToListAsync();

        var siguiente = numeros
            .Select(numero => numero.Length > prefijoNumeroProforma.Length &&
                              int.TryParse(numero[prefijoNumeroProforma.Length..], out var valor)
                ? valor
                : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        return $"{prefijoNumeroProforma}{siguiente:0000}";
    }

    public async Task<string> GenerateReservaCodigoAsync()
    {
        const string prefijoCodigoReserva = "RES-";
        var codigos = await _context.Reserva
            .Where(reserva => reserva.CodigoReserva.StartsWith(prefijoCodigoReserva))
            .Select(reserva => reserva.CodigoReserva)
            .AsNoTracking()
            .ToListAsync();

        var siguiente = codigos
            .Select(codigo => codigo.Length > prefijoCodigoReserva.Length &&
                              int.TryParse(codigo[prefijoCodigoReserva.Length..], out var valor)
                ? valor
                : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        return $"{prefijoCodigoReserva}{siguiente:0000}";
    }

    public async Task<bool> HorarioDisponibleAsync(int sucursalId, DateTime inicio, DateTime fin)
    {
        var fecha = DateOnly.FromDateTime(inicio);
        var horaInicio = TimeOnly.FromDateTime(inicio);
        var horaFin = TimeOnly.FromDateTime(fin);
        var diaSemana = (byte)fecha.DayOfWeek;

        var horarioValido = await _context.HorarioSucursal.AnyAsync(horario =>
            horario.SucursalId == sucursalId &&
            horario.Activo &&
            horario.DiaSemana == diaSemana &&
            horario.HoraApertura <= horaInicio &&
            horario.HoraCierre >= horaFin);

        if (!horarioValido)
            return false;

        var bloqueo = await _context.BloqueoHorario.AnyAsync(item =>
            item.SucursalId == sucursalId &&
            item.Activo &&
            item.FechaInicio <= fecha &&
            item.FechaFin >= fecha &&
            (item.HoraInicio == null ||
             (item.HoraInicio < horaFin && item.HoraFin > horaInicio)));

        if (bloqueo)
            return false;

        return !await _context.Reserva.AnyAsync(reserva =>
            reserva.SucursalId == sucursalId &&
            reserva.EstadoReservaId != 5 &&
            reserva.FechaHoraInicio < fin &&
            reserva.FechaHoraFin > inicio);
    }

    public async Task AddAsync(Reserva reserva, Factura proforma)
    {
        proforma.Reserva = reserva;
        _context.Reserva.Add(reserva);
        _context.Factura.Add(proforma);
        await _context.SaveChangesAsync();
    }

    private IQueryable<Reserva> Query()
    {
        return _context.Reserva
            .Include(reserva => reserva.Cliente)
            .Include(reserva => reserva.Sucursal)
            .Include(reserva => reserva.Servicio)
            .Include(reserva => reserva.EstadoReserva)
            .AsNoTracking();
    }
}
