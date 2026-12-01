using AutoMapper;
using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Interfaces;

namespace Gamefix.Application.Services.Implementations;

public class ServiceReserva : IServiceReserva
{
    private readonly IRepositoryReserva _repository;
    private readonly IMapper _mapper;

    public ServiceReserva(IRepositoryReserva repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<ICollection<ReservaDTO>> ListBySucursalAsync(int sucursalId, int? clienteId = null, DateTime? fecha = null)
    {
        return _mapper.Map<ICollection<ReservaDTO>>(
            await _repository.ListBySucursalAsync(sucursalId, clienteId, fecha));
    }

    public async Task<ICollection<ReservaDTO>> ListByClienteAsync(
        int clienteId,
        DateTime? fecha = null)
    {
        return _mapper.Map<ICollection<ReservaDTO>>(
            await _repository.ListByClienteAsync(clienteId, fecha));
    }

    public async Task<ReservaDTO?> FindByIdAsync(int id, int sucursalId)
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

    public async Task<ICollection<string>> GetHorasDisponiblesAsync(
        int sucursalId, DateOnly fecha, int servicioId)
    {
        if (await _repository.FindSucursalAsync(sucursalId) is null)
            return [];

        var servicio = (await _repository.ListServiciosAsync())
            .FirstOrDefault(item => item.ServicioId == servicioId);
        if (servicio is null)
            return [];

        var horas = new List<string>();
        for (var hora = 8; hora <= 18; hora++)
        {
            var inicio = fecha.ToDateTime(new TimeOnly(hora, 0));
            var fin = inicio.AddMinutes(servicio.DuracionMinutos);
            if (fecha == DateOnly.FromDateTime(DateTime.Today) &&
                inicio <= DateTime.Now)
                continue;
            if (await _repository.HorarioDisponibleAsync(sucursalId, inicio, fin))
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
}
