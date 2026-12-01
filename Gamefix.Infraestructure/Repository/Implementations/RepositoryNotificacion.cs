using Gamefix.Infraestructure.Data;
using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Gamefix.Infraestructure.Repository.Implementations;

public class RepositoryNotificacion : IRepositoryNotificacion
{
    private readonly GameFixContext _context;

    public RepositoryNotificacion(GameFixContext context)
    {
        _context = context;
    }

    // El portal muestra recordatorios internos publicados y sin errores.
    public async Task<ICollection<Notificacion>> ListByClienteAsync(int clienteId) =>
        await _context.Notificacion
            .Include(notificacion => notificacion.Reserva)
                .ThenInclude(reserva => reserva.Sucursal)
            .Include(notificacion => notificacion.Reserva)
                .ThenInclude(reserva => reserva.Servicio)
            .Where(notificacion =>
                notificacion.ClienteId == clienteId &&
                notificacion.TipoNotificacion == "Recordatorio" &&
                notificacion.Medio == "Interno" &&
                notificacion.Enviada &&
                notificacion.DetalleError == null)
            .OrderByDescending(notificacion => notificacion.FechaEnviada)
            .AsNoTracking()
            .ToListAsync();

    public async Task<int> PublicarRecordatoriosPendientesAsync(
        DateTime fechaHora,
        CancellationToken cancellationToken)
    {
        // Crear avisos internos para las reservas futuras que todavía no tengan uno.
        var reservasSinRecordatorio = await _context.Reserva
            .Where(reserva =>
                reserva.FechaHoraInicio > fechaHora &&
                reserva.EstadoReservaId != 5 &&
                !reserva.NotificacionEnviada &&
                !reserva.Notificacion.Any(notificacion =>
                    notificacion.TipoNotificacion == "Recordatorio" &&
                    notificacion.Medio == "Interno"))
            .Select(reserva => new
            {
                reserva.ReservaId,
                reserva.ClienteId,
                reserva.FechaHoraInicio
            })
            .ToListAsync(cancellationToken);

        foreach (var reserva in reservasSinRecordatorio)
        {
            _context.Notificacion.Add(new Notificacion
            {
                ReservaId = reserva.ReservaId,
                ClienteId = reserva.ClienteId,
                TipoNotificacion = "Recordatorio",
                Medio = "Interno",
                FechaProgramada = reserva.FechaHoraInicio
                    .Date
                    .AddDays(-1)
                    .AddHours(8),
                Enviada = false,
                Mensaje = "Notification_AppointmentReminder"
            });
        }

        if (reservasSinRecordatorio.Count > 0)
            await _context.SaveChangesAsync(cancellationToken);

        // Publicar los avisos vencidos solo si la cita aún no ha comenzado ni se canceló.
        var pendientes = await _context.Notificacion
            .Include(notificacion => notificacion.Reserva)
            .Where(notificacion =>
                notificacion.TipoNotificacion == "Recordatorio" &&
                notificacion.Medio == "Interno" &&
                !notificacion.Enviada &&
                notificacion.FechaProgramada <= fechaHora &&
                notificacion.Reserva.FechaHoraInicio > fechaHora &&
                notificacion.Reserva.EstadoReservaId != 5)
            .ToListAsync(cancellationToken);

        foreach (var notificacion in pendientes)
        {
            notificacion.Enviada = true;
            notificacion.FechaEnviada = fechaHora;
            notificacion.Reserva.NotificacionEnviada = true;
            notificacion.Reserva.FechaNotificacion = fechaHora;
        }

        if (pendientes.Count == 0)
            return 0;

        await _context.SaveChangesAsync(cancellationToken);
        return pendientes.Count;
    }
}
