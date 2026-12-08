using Gamefix.Infraestructure.Data;
using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Interfaces;
using Gamefix.Infraestructure.Repository.Models;
using Microsoft.EntityFrameworkCore;

namespace Gamefix.Infraestructure.Repository.Implementations;

public class RepositoryReserva : IRepositoryReserva
{
    private readonly GameFixContext _context;

    public RepositoryReserva(GameFixContext context)
    {
        _context = context;
    }

    public async Task<ICollection<Reserva>> ListAsync(
        int? sucursalId,
        int? clienteId = null,
        DateTime? fecha = null,
        int? estadoReservaId = null,
        int? servicioId = null)
    {
        var query = Query();

        if (sucursalId.HasValue)
            query = query.Where(reserva => reserva.SucursalId == sucursalId.Value);

        if (clienteId.HasValue)
            query = query.Where(reserva => reserva.ClienteId == clienteId.Value);

        if (estadoReservaId.HasValue)
            query = query.Where(reserva => reserva.EstadoReservaId == estadoReservaId.Value);

        if (servicioId.HasValue)
            query = query.Where(reserva => reserva.ServicioId == servicioId.Value);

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


    public async Task<ICollection<Reserva>> ListPorRangoAsync(
        DateTime desde, DateTime? hastaExclusiva, int? sucursalId, int? estadoReservaId)
    {
        var query = Query().Where(reserva => reserva.FechaHoraInicio >= desde);

        if (hastaExclusiva.HasValue)
            query = query.Where(reserva => reserva.FechaHoraInicio < hastaExclusiva.Value);
        if (sucursalId.HasValue)
            query = query.Where(reserva => reserva.SucursalId == sucursalId.Value);
        if (estadoReservaId.HasValue)
            query = query.Where(reserva => reserva.EstadoReservaId == estadoReservaId.Value);

        return await query
            .OrderBy(reserva => reserva.FechaHoraInicio)
            .ThenBy(reserva => reserva.ReservaId)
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

    public async Task<IReadOnlyList<ReservaPorEstadoResultado>> ObtenerReservasPorEstadoAsync(
        DateTime desde,
        DateTime hasta,
        int? sucursalId)
    {
        var reservasPorEstado = await _context.EstadoReserva
            .AsNoTracking()
            .OrderBy(estado => estado.EstadoReservaId)
            .Select(estado => new
            {
                estado.Nombre,
                estado.ColorHexadecimal,
                Cantidad = estado.Reserva.Count(reserva =>
                    reserva.FechaHoraInicio >= desde &&
                    reserva.FechaHoraInicio < hasta &&
                    (!sucursalId.HasValue || reserva.SucursalId == sucursalId.Value))
            })
            .ToListAsync();

        return reservasPorEstado
            .Select(estado => new ReservaPorEstadoResultado(
                estado.Nombre,
                estado.ColorHexadecimal,
                estado.Cantidad))
            .ToList();
    }

    public async Task<Reserva?> FindByIdAsync(int id, int? sucursalId)
    {
        return await Query()
            .Include(reserva => reserva.Sucursal)
                .ThenInclude(sucursal => sucursal.Usuario)
                    .ThenInclude(usuario => usuario.Rol)
            .Include(reserva => reserva.Factura)
                .ThenInclude(factura => factura.DetalleFactura)
            .FirstOrDefaultAsync(reserva =>
                reserva.ReservaId == id &&
                (!sucursalId.HasValue || reserva.SucursalId == sucursalId.Value));
    }

    public async Task<Reserva?> FindByIdForClienteAsync(int id, int clienteId)
    {
        return await Query()
            .Include(reserva => reserva.Sucursal)
                .ThenInclude(sucursal => sucursal.Usuario)
                    .ThenInclude(usuario => usuario.Rol)
            .Include(reserva => reserva.Factura)
                .ThenInclude(factura => factura.DetalleFactura)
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

    public async Task<ICollection<EstadoReserva>> ListEstadosAsync() =>
        await _context.EstadoReserva
            .OrderBy(estado => estado.EstadoReservaId)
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

    public async Task<IReadOnlyCollection<int>> ListHorasInicioRepetidasAsync(int sucursalId, DateOnly fecha)
    {
        if (!await _context.TablaRepeticionesDisponibleAsync())
            return [];

        var periodos = await RepeticionesEnFecha(sucursalId, fecha)
            .Select(horario => new { horario.HoraApertura, horario.HoraCierre })
            .ToListAsync();

        return periodos.SelectMany(periodo => Enumerable.Range(
            periodo.HoraApertura.Hour, periodo.HoraCierre.Hour - periodo.HoraApertura.Hour))
            .ToList();
    }

    public async Task<bool> HorarioDisponibleAsync(
        int sucursalId,
        DateTime inicio,
        DateTime fin,
        int? excluirReservaId = null)
    {
        if (fin.Date != inicio.Date)
            return false;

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

        if (!horarioValido && await _context.TablaRepeticionesDisponibleAsync())
        {
            horarioValido = await RepeticionesEnFecha(sucursalId, fecha).AnyAsync(horario =>
                horario.HoraApertura <= horaInicio && horario.HoraCierre >= horaFin);
        }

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
            (!excluirReservaId.HasValue ||
             reserva.ReservaId != excluirReservaId.Value) &&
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

    public async Task<bool> CambiarEstadoAsync(
        int reservaId,
        int? sucursalId,
        int? clienteId,
        int estadoReservaId)
    {
        var reserva = await _context.Reserva.FirstOrDefaultAsync(item =>
            item.ReservaId == reservaId &&
            (!sucursalId.HasValue || item.SucursalId == sucursalId.Value) &&
            (!clienteId.HasValue || item.ClienteId == clienteId.Value));
        if (reserva is null)
            return false;

        reserva.EstadoReservaId = estadoReservaId;
        reserva.FechaActualizacion = DateTime.Now;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ReprogramarAsync(
        int reservaId,
        int sucursalId,
        int usuarioReprogramoId,
        Servicio servicio,
        DateTime inicio,
        DateTime fin,
        string motivo,
        int estadoReservaId,
        DateTime fechaCambio)
    {
        var reserva = await _context.Reserva
            .Include(item => item.EstadoReserva)
            .Include(item => item.Factura)
                .ThenInclude(factura => factura.DetalleFactura)
            .Include(item => item.Notificacion)
            .FirstOrDefaultAsync(item =>
                item.ReservaId == reservaId &&
                item.SucursalId == sucursalId);

        if (reserva is null ||
            reserva.FechaHoraInicio <= fechaCambio ||
            reserva.EstadoReserva.Nombre is not ("Pendiente" or "Confirmada" or "Reprogramada") ||
            reserva.Factura.Any(factura => !factura.EsProforma))
            return false;
        if (!await HorarioDisponibleAsync(
                sucursalId,
                inicio,
                fin,
                reservaId))
            return false;

        reserva.FechaHoraAnterior = reserva.FechaHoraInicio;
        reserva.MotivoReprogramacion = motivo;
        reserva.UsuarioReprogramoId = usuarioReprogramoId;
        reserva.FechaHoraInicio = inicio;
        reserva.FechaHoraFin = fin;
        reserva.ServicioId = servicio.ServicioId;
        reserva.EstadoReservaId = estadoReservaId;
        reserva.FechaActualizacion = fechaCambio;

        var proforma = reserva.Factura.FirstOrDefault(factura => factura.EsProforma);
        if (proforma is not null)
        {
            var lineasProducto = proforma.DetalleFactura
                .Where(detalle => detalle.ProductoId.HasValue)
                .ToList();
            var lineasServicioAnteriores = proforma.DetalleFactura
                .Where(detalle => detalle.ServicioId.HasValue)
                .ToList();
            _context.DetalleFactura.RemoveRange(lineasServicioAnteriores);

            var porcentajeImpuesto = proforma.PorcentajeImpuesto;
            var lineaServicio = new DetalleFactura
            {
                ServicioId = servicio.ServicioId,
                Descripcion = servicio.Nombre,
                Cantidad = 1,
                PrecioUnitario = servicio.Precio,
                PorcentajeImpuesto = porcentajeImpuesto,
                Subtotal = servicio.Precio
            };
            proforma.DetalleFactura.Add(lineaServicio);

            foreach (var linea in lineasProducto)
                linea.Subtotal = linea.Cantidad * linea.PrecioUnitario;

            proforma.Subtotal = proforma.DetalleFactura
                .Where(detalle => !lineasServicioAnteriores.Contains(detalle))
                .Sum(detalle => detalle.Cantidad * detalle.PrecioUnitario);
            proforma.Impuesto = Math.Round(
                proforma.Subtotal * porcentajeImpuesto / 100m,
                2);
            proforma.Total = proforma.Subtotal + proforma.Impuesto;
        }

        var recordatorio = reserva.Notificacion
            .Where(item =>
                item.TipoNotificacion == "Recordatorio" &&
                item.Medio == "Interno")
            .OrderByDescending(item => item.NotificacionId)
            .FirstOrDefault();
        var fechaProgramada = inicio.Date.AddDays(-1).AddHours(8);
        var recordatorioPublicado = fechaProgramada <= fechaCambio;
        if (recordatorio is null)
        {
            recordatorio = new Notificacion
            {
                ReservaId = reserva.ReservaId,
                ClienteId = reserva.ClienteId,
                TipoNotificacion = "Recordatorio",
                Medio = "Interno",
                Mensaje = "Notification_AppointmentReminder"
            };
            _context.Notificacion.Add(recordatorio);
        }

        recordatorio.FechaProgramada = fechaProgramada;
        recordatorio.Enviada = recordatorioPublicado;
        recordatorio.FechaEnviada = recordatorioPublicado ? fechaCambio : null;
        recordatorio.DetalleError = null;
        reserva.NotificacionEnviada = recordatorioPublicado;
        reserva.FechaNotificacion = recordatorioPublicado ? fechaCambio : null;

        await _context.SaveChangesAsync();
        return true;
    }

    private IQueryable<HorarioRepeticion> RepeticionesEnFecha(int sucursalId, DateOnly fecha)
    {
        var diaSemana = (byte)fecha.DayOfWeek;
        return _context.HorariosRepetidos.Where(horario =>
            horario.SucursalId == sucursalId && horario.DiaSemana == diaSemana &&
            horario.FechaInicio <= fecha && horario.FechaFin >= fecha);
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
