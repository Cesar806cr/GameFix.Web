using AutoMapper;
using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Interfaces;

namespace Gamefix.Application.Services.Implementations;

public class ServiceReserva : IServiceReserva
{
    private const string EstadoPendiente = "Pendiente";
    private const string EstadoConfirmada = "Confirmada";
    private const string EstadoReprogramada = "Reprogramada";
    private const string EstadoEnProceso = "En proceso";
    private const string EstadoCompletada = "Completada";
    private const string EstadoCancelada = "Cancelada";
    private const string EstadoNoAsistio = "No asistió";

    private readonly IRepositoryReserva _repository;
    private readonly IMapper _mapper;

    public ServiceReserva(IRepositoryReserva repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<ICollection<ReservaDTO>> ListAsync(
        int? sucursalId,
        int? clienteId = null,
        DateTime? fecha = null,
        int? estadoReservaId = null,
        int? servicioId = null)
    {
        return _mapper.Map<ICollection<ReservaDTO>>(
            await _repository.ListAsync(
                sucursalId,
                clienteId,
                fecha,
                estadoReservaId,
                servicioId));
    }

    public async Task<ICollection<ReservaDTO>> ListByClienteAsync(
        int clienteId,
        DateTime? fecha = null)
    {
        return _mapper.Map<ICollection<ReservaDTO>>(
            await _repository.ListByClienteAsync(clienteId, fecha));
    }

    public async Task<ReservaDTO?> FindByIdAsync(int id, int? sucursalId)
    {
        var reserva = await _repository.FindByIdAsync(id, sucursalId);
        return reserva == null ? null : _mapper.Map<ReservaDTO>(reserva);
    }

    public async Task<ReservaDTO?> FindByIdForClienteAsync(int id, int clienteId)
    {
        var reserva = await _repository.FindByIdForClienteAsync(id, clienteId);
        return reserva == null ? null : _mapper.Map<ReservaDTO>(reserva);
    }

    public Task<bool> ConfirmarReservaClienteAsync(int id, int clienteId) =>
        _repository.ConfirmarReservaClienteAsync(id, clienteId);

    public async Task<ReservaFormularioDTO> GetFormularioAsync(int sucursalId)
    {
        var sucursal = await _repository.FindSucursalAsync(sucursalId)
            ?? throw new KeyNotFoundException("La sucursal del encargado no existe.");

        return new ReservaFormularioDTO
        {
            SucursalNombre = sucursal.Nombre,
            Reserva = new ReservaCrearDTO { SucursalId = sucursalId },
            Clientes = _mapper.Map<ICollection<UsuarioOpcionDTO>>(
                await _repository.ListClientesAsync()),
            Servicios = _mapper.Map<ICollection<ServicioDTO>>(
                await _repository.ListServiciosAsync())
        };
    }

    public async Task<ReservaFormularioDTO> GetFormularioClienteAsync(int clienteId)
    {
        var cliente = await _repository.FindClienteAsync(clienteId)
            ?? throw new KeyNotFoundException("El cliente configurado no existe o está inactivo.");

        return new ReservaFormularioDTO
        {
            ClienteNombre = cliente.Nombre,
            Reserva = new ReservaCrearDTO { ClienteId = clienteId },
            Sucursales = _mapper.Map<ICollection<SucursalDTO>>(
                await _repository.ListSucursalesActivasAsync()),
            Servicios = _mapper.Map<ICollection<ServicioDTO>>(
                await _repository.ListServiciosAsync())
        };
    }

    public async Task<ReservaFiltrosDTO> GetFiltrosAsync()
    {
        var estados = await _repository.ListEstadosAsync();
        return new ReservaFiltrosDTO
        {
            Clientes = _mapper.Map<ICollection<UsuarioOpcionDTO>>(
                await _repository.ListClientesAsync()),
            Servicios = _mapper.Map<ICollection<ServicioDTO>>(
                await _repository.ListServiciosAsync()),
            Estados = estados
                .Select(estado => new EstadoReservaOpcionDTO
                {
                    EstadoReservaId = estado.EstadoReservaId,
                    Nombre = estado.Nombre
                })
                .ToList()
        };
    }

    public async Task<ICollection<string>> GetHorasDisponiblesAsync(
        int sucursalId,
        DateOnly fecha,
        int servicioId,
        int? excluirReservaId = null)
    {
        if (await _repository.FindSucursalAsync(sucursalId) is null)
            return [];

        var servicio = (await _repository.ListServiciosAsync())
            .FirstOrDefault(item => item.ServicioId == servicioId);
        if (servicio is null)
            return [];

        var horas = new List<string>();
        var horasRepetidas = await _repository.ListHorasInicioRepetidasAsync(sucursalId, fecha);
        foreach (var hora in Enumerable.Range(8, 11).Union(horasRepetidas).Order())
        {
            var inicio = fecha.ToDateTime(new TimeOnly(hora, 0));
            var fin = inicio.AddMinutes(servicio.DuracionMinutos);
            if (fecha == DateOnly.FromDateTime(DateTime.Today) &&
                inicio <= DateTime.Now)
                continue;
            if (await _repository.HorarioDisponibleAsync(
                    sucursalId,
                    inicio,
                    fin,
                    excluirReservaId))
                horas.Add(new TimeOnly(hora, 0).ToString("HH:mm"));
        }

        return horas;
    }

    public async Task<(bool Exito, string Mensaje)> CreateAsync(
        ReservaCrearDTO dto, int sucursalId, int usuarioRegistroId)
    {
        if (dto.Fecha < DateOnly.FromDateTime(DateTime.Today))
            return (false, "La fecha de la reserva no puede ser anterior a la fecha actual.");

        if (dto.HoraInicio.Minute != 0)
            return (false, "La hora debe establecerse en horas completas.");

        if (await _repository.FindSucursalAsync(sucursalId) is null)
            return (false, "La sucursal seleccionada no existe o está inactiva.");

        if (await _repository.FindClienteAsync(dto.ClienteId) is null)
            return (false, "El cliente seleccionado no existe o está inactivo.");

        var servicio = (await _repository.ListServiciosAsync())
            .FirstOrDefault(item => item.ServicioId == dto.ServicioId);
        if (servicio is null)
            return (false, "El servicio seleccionado no existe o está inactivo.");

        var inicio = dto.Fecha.ToDateTime(dto.HoraInicio);
        var fin = inicio.AddMinutes(servicio.DuracionMinutos);
        if (inicio <= DateTime.Now)
            return (false, "La hora de la reserva debe ser posterior a la hora actual.");

        if (!await _repository.HorarioDisponibleAsync(sucursalId, inicio, fin))
            return (false, "La hora no está disponible, está fuera del horario o coincide con un bloqueo.");

        // Programar el aviso interno a las 8:00 a. m. del día anterior a la cita.
        var fechaProgramada = inicio.Date.AddDays(-1).AddHours(8);
        var ahora = DateTime.Now;
        // Si ese horario ya pasó, registrar el aviso como publicado al crear la reserva.
        var recordatorioVencido = fechaProgramada <= ahora;

        var reserva = new Reserva
        {
            CodigoReserva = await _repository.GenerateReservaCodigoAsync(),
            ClienteId = dto.ClienteId,
            SucursalId = sucursalId,
            ServicioId = dto.ServicioId,
            EstadoReservaId = 1,
            FechaHoraInicio = inicio,
            FechaHoraFin = fin,
            TipoConsola = dto.TipoConsola.Trim(),
            ProblemaReportado = dto.ProblemaReportado.Trim(),
            EnciendeCorrectamente = dto.EnciendeCorrectamente,
            FueReparadaAnteriormente = dto.FueReparadaAnteriormente,
            HaceRuidoLectora = dto.HaceRuidoLectora,
            ObservacionesCliente = string.IsNullOrWhiteSpace(dto.ObservacionesCliente)
                ? null
                : dto.ObservacionesCliente.Trim(),
            NotificacionEnviada = recordatorioVencido,
            FechaNotificacion = recordatorioVencido ? ahora : null,
            UsuarioRegistroId = usuarioRegistroId,
            FechaRegistro = DateTime.Now
        };

        reserva.Notificacion.Add(new Notificacion
        {
            ClienteId = dto.ClienteId,
            TipoNotificacion = "Recordatorio",
            Medio = "Interno",
            FechaProgramada = fechaProgramada,
            FechaEnviada = recordatorioVencido ? ahora : null,
            Enviada = recordatorioVencido,
            Mensaje = "Notification_AppointmentReminder"
        });

        const decimal porcentajeImpuesto = 13m;
        var subtotal = servicio.Precio;
        var impuesto = Math.Round(subtotal * porcentajeImpuesto / 100m, 2);
        var proforma = new Factura
        {
            NumeroFactura = await _repository.GenerateProformaNumeroAsync(),
            ClienteId = dto.ClienteId,
            SucursalId = sucursalId,
            UsuarioRegistroId = usuarioRegistroId,
            FechaEmision = DateTime.Now,
            EsProforma = true,
            EstadoFactura = "Proforma",
            PorcentajeImpuesto = porcentajeImpuesto,
            Subtotal = subtotal,
            Impuesto = impuesto,
            Total = subtotal + impuesto,
            CorreoEnviado = false,
            Reserva = reserva
        };
        proforma.DetalleFactura.Add(new DetalleFactura
        {
            ServicioId = servicio.ServicioId,
            Descripcion = servicio.Nombre,
            Cantidad = 1,
            PrecioUnitario = servicio.Precio,
            PorcentajeImpuesto = porcentajeImpuesto
        });

        await _repository.AddAsync(reserva, proforma);
        return (true, $"Reserva {reserva.CodigoReserva} y factura proforma creadas correctamente.");
    }

    public async Task<(bool Exito, string Mensaje)> CreateClienteAsync(
        ReservaCrearDTO dto,
        int clienteId)
    {
        dto.ClienteId = clienteId;
        return await CreateAsync(dto, dto.SucursalId, clienteId);
    }

    public async Task<ReservaReprogramarFormularioDTO?> GetFormularioReprogramacionAsync(
        int reservaId,
        int sucursalId)
    {
        var reserva = await _repository.FindByIdAsync(reservaId, sucursalId);
        if (reserva is null ||
            !PuedeReprogramarse(reserva.EstadoReserva.Nombre) ||
            reserva.FechaHoraInicio <= DateTime.Now)
            return null;

        return new ReservaReprogramarFormularioDTO
        {
            ReservaId = reserva.ReservaId,
            CodigoReserva = reserva.CodigoReserva,
            SucursalNombre = reserva.Sucursal.Nombre,
            Reserva = new ReservaReprogramarDTO
            {
                ReservaId = reserva.ReservaId,
                ServicioId = reserva.ServicioId,
                Fecha = DateOnly.FromDateTime(reserva.FechaHoraInicio),
                HoraInicio = TimeOnly.FromDateTime(reserva.FechaHoraInicio)
            },
            Servicios = _mapper.Map<ICollection<ServicioDTO>>(
                await _repository.ListServiciosAsync())
        };
    }

    public Task<(bool Exito, string Mensaje)> CancelarClienteAsync(
        int reservaId,
        int clienteId) =>
        CancelarAsync(reservaId, null, clienteId, TimeSpan.FromHours(24));

    public Task<(bool Exito, string Mensaje)> CancelarEncargadoAsync(
        int reservaId,
        int sucursalId) =>
        CancelarAsync(reservaId, sucursalId, null, TimeSpan.FromHours(1));

    public async Task<(bool Exito, string Mensaje)> CambiarEstadoAsync(
        int reservaId,
        int sucursalId,
        int estadoReservaId)
    {
        var reserva = await _repository.FindByIdAsync(reservaId, sucursalId);
        if (reserva is null)
            return (false, "La reserva no existe en la sucursal asignada.");

        var estados = await _repository.ListEstadosAsync();
        var estadoDestino = estados.FirstOrDefault(
            estado => estado.EstadoReservaId == estadoReservaId);
        if (estadoDestino is null)
            return (false, "El estado seleccionado no existe.");

        var puedeCambiar = (reserva.EstadoReserva.Nombre, estadoDestino.Nombre) switch
        {
            (EstadoPendiente, EstadoConfirmada) => true,
            (EstadoConfirmada, EstadoEnProceso) => true,
            (EstadoReprogramada, EstadoConfirmada) => true,
            (EstadoReprogramada, EstadoEnProceso) => true,
            (EstadoEnProceso, EstadoCompletada) => true,
            (EstadoPendiente or EstadoConfirmada or EstadoReprogramada, EstadoNoAsistio)
                when reserva.FechaHoraInicio <= DateTime.Now => true,
            _ => false
        };
        if (!puedeCambiar)
            return (false, "La reserva no puede cambiar al estado seleccionado.");

        var actualizado = await _repository.CambiarEstadoAsync(
            reservaId,
            sucursalId,
            null,
            estadoDestino.EstadoReservaId);
        return actualizado
            ? (true, $"La reserva cambió al estado {estadoDestino.Nombre}.")
            : (false, "No se pudo actualizar el estado de la reserva.");
    }

    public async Task<(bool Exito, string Mensaje)> ReprogramarAsync(
        ReservaReprogramarDTO dto,
        int sucursalId,
        int usuarioReprogramoId)
    {
        var reserva = await _repository.FindByIdAsync(dto.ReservaId, sucursalId);
        if (reserva is null)
            return (false, "La reserva no existe en la sucursal asignada.");
        if (!PuedeReprogramarse(reserva.EstadoReserva.Nombre) ||
            reserva.FechaHoraInicio <= DateTime.Now)
            return (false, "La reserva ya no se puede reprogramar.");
        if (dto.Fecha < DateOnly.FromDateTime(DateTime.Today))
            return (false, "La nueva fecha no puede ser anterior a la fecha actual.");
        if (dto.HoraInicio.Minute != 0)
            return (false, "La hora debe establecerse en horas completas.");
        if (string.IsNullOrWhiteSpace(dto.Motivo))
            return (false, "Indique el motivo de la reprogramación.");

        var servicio = (await _repository.ListServiciosAsync())
            .FirstOrDefault(item => item.ServicioId == dto.ServicioId);
        if (servicio is null)
            return (false, "El servicio seleccionado no existe o está inactivo.");

        var inicio = dto.Fecha.ToDateTime(dto.HoraInicio);
        if (inicio <= DateTime.Now)
            return (false, "La nueva fecha y hora deben ser posteriores a la fecha y hora actuales.");

        var fin = inicio.AddMinutes(servicio.DuracionMinutos);
        if (!await _repository.HorarioDisponibleAsync(
                sucursalId,
                inicio,
                fin,
                reserva.ReservaId))
            return (false, "La nueva hora no está disponible, está fuera del horario o coincide con un bloqueo.");

        var estadoReprogramado = (await _repository.ListEstadosAsync())
            .FirstOrDefault(estado => estado.Nombre == EstadoReprogramada);
        if (estadoReprogramado is null)
            return (false, "No está configurado el estado de reserva reprogramada.");

        var actualizado = await _repository.ReprogramarAsync(
            reserva.ReservaId,
            sucursalId,
            usuarioReprogramoId,
            servicio,
            inicio,
            fin,
            dto.Motivo.Trim(),
            estadoReprogramado.EstadoReservaId,
            DateTime.Now);

        return actualizado
            ? (true, $"La reserva {reserva.CodigoReserva} fue reprogramada.")
            : (false, "No se pudo reprogramar la reserva. Verifique que siga pendiente de atención.");
    }

    private async Task<(bool Exito, string Mensaje)> CancelarAsync(
        int reservaId,
        int? sucursalId,
        int? clienteId,
        TimeSpan anticipacionMinima)
    {
        var reserva = clienteId.HasValue
            ? await _repository.FindByIdForClienteAsync(reservaId, clienteId.Value)
            : await _repository.FindByIdAsync(reservaId, sucursalId);
        if (reserva is null)
            return (false, "La reserva no existe o no tiene permiso para modificarla.");
        if (!PuedeReprogramarse(reserva.EstadoReserva.Nombre))
            return (false, "La reserva ya no se puede cancelar.");
        if (reserva.FechaHoraInicio - DateTime.Now < anticipacionMinima)
        {
            var mensaje = clienteId.HasValue
                ? "El cliente debe cancelar al menos 24 horas antes de la cita."
                : "El encargado debe cancelar al menos 1 hora antes de la cita.";
            return (false, mensaje);
        }

        var estadoCancelado = (await _repository.ListEstadosAsync())
            .FirstOrDefault(estado => estado.Nombre == EstadoCancelada);
        if (estadoCancelado is null)
            return (false, "No está configurado el estado de reserva cancelada.");

        var actualizado = await _repository.CambiarEstadoAsync(
            reservaId,
            sucursalId,
            clienteId,
            estadoCancelado.EstadoReservaId);
        return actualizado
            ? (true, $"La reserva {reserva.CodigoReserva} fue cancelada.")
            : (false, "La reserva cambió y ya no se puede cancelar.");
    }

    private static bool PuedeReprogramarse(string estado) =>
        estado is EstadoPendiente or EstadoConfirmada or EstadoReprogramada;
}
