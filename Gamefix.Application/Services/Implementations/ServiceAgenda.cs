using AutoMapper;
using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Interfaces;
using System.Globalization;

namespace Gamefix.Application.Services.Implementations;

public partial class ServiceAgenda : IServiceAgenda
{
    private readonly IRepositoryAgenda _repository;
    private readonly IMapper _mapper;

    public ServiceAgenda(IRepositoryAgenda repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<ICollection<SucursalDTO>> ListSucursalesAsync() =>
        _mapper.Map<ICollection<SucursalDTO>>(await _repository.ListSucursalesAsync());

    public async Task<AgendaSucursalDTO?> GetAgendaAsync(int sucursalId)
    {
        var sucursal = (await _repository.ListSucursalesAsync())
            .FirstOrDefault(item => item.SucursalId == sucursalId);
        if (sucursal is null)
            return null;

        return new AgendaSucursalDTO
        {
            SucursalId = sucursal.SucursalId,
            NombreSucursal = sucursal.Nombre,
            Horarios = _mapper.Map<List<HorarioSucursalDTO>>(
                await _repository.ListHorariosAsync(sucursalId)),
            Repeticiones = (await ListarRepeticionesAsync(sucursalId)).ToList(),
            Bloqueos = _mapper.Map<List<BloqueoHorarioDTO>>(
                await _repository.ListBloqueosAsync(sucursalId))
        };
    }

    public async Task<ICollection<AgendaCalendarioEventoDTO>> GetCalendarioAsync(
        DateOnly inicio,
        DateOnly fin,
        int? sucursalId)
    {
        var inicioFechaHora = inicio.ToDateTime(TimeOnly.MinValue);
        var finFechaHora = fin.ToDateTime(TimeOnly.MinValue);
        var eventos = new List<AgendaCalendarioEventoDTO>();

        var reservas = await _repository.ListReservasCalendarioAsync(
            inicioFechaHora,
            finFechaHora,
            sucursalId);
        eventos.AddRange(reservas.Select(reserva => new AgendaCalendarioEventoDTO
        {
            Id = $"reserva-{reserva.ReservaId}",
            Tipo = "reserva",
            Inicio = reserva.FechaHoraInicio,
            Fin = reserva.FechaHoraFin,
            Color = reserva.EstadoReserva.ColorHexadecimal,
            SucursalNombre = reserva.Sucursal.Nombre,
            ReservaId = reserva.ReservaId,
            CodigoReserva = reserva.CodigoReserva,
            EstadoNombre = reserva.EstadoReserva.Nombre,
            ClienteNombre = reserva.Cliente.Nombre,
            ServicioNombre = reserva.Servicio.Nombre
        }));

        var horarios = await _repository.ListHorariosCalendarioAsync(sucursalId);
        eventos.AddRange(horarios.Select(horario => new AgendaCalendarioEventoDTO
        {
            Id = $"horario-{horario.HorarioSucursalId}",
            Tipo = "horario",
            DiasSemana = [(int)horario.DiaSemana],
            HoraInicio = horario.HoraApertura.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            HoraFin = horario.HoraCierre.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            Presentacion = "background",
            Color = "#D1E7DD",
            SucursalNombre = horario.Sucursal.Nombre
        }));

        await AgregarRepeticionesCalendarioAsync(inicio, fin, sucursalId, eventos);

        var bloqueos = await _repository.ListBloqueosCalendarioAsync(
            inicio,
            fin,
            sucursalId);
        foreach (var bloqueo in bloqueos)
        {
            var primerDiaVisible = bloqueo.FechaInicio < inicio
                ? inicio
                : bloqueo.FechaInicio;
            var ultimoDiaVisible = bloqueo.FechaFin >= fin
                ? fin.AddDays(-1)
                : bloqueo.FechaFin;

            if (bloqueo.HoraInicio is null)
            {
                eventos.Add(new AgendaCalendarioEventoDTO
                {
                    Id = $"bloqueo-{bloqueo.BloqueoHorarioId}",
                    Tipo = "bloqueo",
                    Inicio = primerDiaVisible.ToDateTime(TimeOnly.MinValue),
                    Fin = ultimoDiaVisible.AddDays(1).ToDateTime(TimeOnly.MinValue),
                    TodoElDia = true,
                    Color = "#A93226",
                    SucursalNombre = bloqueo.Sucursal.Nombre,
                    BloqueoHorarioId = bloqueo.BloqueoHorarioId,
                    Motivo = bloqueo.Motivo
                });
                continue;
            }

            for (var fecha = primerDiaVisible; fecha <= ultimoDiaVisible; fecha = fecha.AddDays(1))
            {
                eventos.Add(new AgendaCalendarioEventoDTO
                {
                    Id = $"bloqueo-{bloqueo.BloqueoHorarioId}-{fecha:yyyyMMdd}",
                    Tipo = "bloqueo",
                    Inicio = fecha.ToDateTime(bloqueo.HoraInicio.Value),
                    Fin = fecha.ToDateTime(bloqueo.HoraFin!.Value),
                    Color = "#A93226",
                    SucursalNombre = bloqueo.Sucursal.Nombre,
                    BloqueoHorarioId = bloqueo.BloqueoHorarioId,
                    Motivo = bloqueo.Motivo
                });
            }
        }

        return eventos;
    }

    public async Task<HorarioSucursalDTO?> FindHorarioAsync(int id) =>
        _mapper.Map<HorarioSucursalDTO>(await _repository.FindHorarioAsync(id));

    public async Task<BloqueoHorarioDTO?> FindBloqueoAsync(int id) =>
        _mapper.Map<BloqueoHorarioDTO>(await _repository.FindBloqueoAsync(id));

    public async Task<(bool Exito, string Mensaje)> AddHorarioAsync(HorarioSucursalDTO dto)
    {
        if (dto.HoraCierre <= dto.HoraApertura)
            return (false, "La hora de cierre debe ser posterior a la hora de apertura.");
        if (dto.HoraApertura.Minute != 0 || dto.HoraCierre.Minute != 0)
            return (false, "Los horarios deben utilizar horas completas.");
        if (await _repository.HorarioOverlapsAsync(_mapper.Map<HorarioSucursal>(dto)))
            return (false, "Existe una sobreposición de horarios.");
        if (await _repository.HorarioBloqueoOverlapsAsync(_mapper.Map<HorarioSucursal>(dto)))
            return (false, "Existe una sobreposición de horarios con bloqueos.");

        await _repository.AddHorarioAsync(_mapper.Map<HorarioSucursal>(dto));
        return (true, "Horario creado correctamente.");
    }

    public async Task<(bool Exito, string Mensaje)> AddBloqueoAsync(BloqueoHorarioDTO dto)
    {
        if (dto.FechaInicio < DateOnly.FromDateTime(DateTime.Today))
            return (false, "La fecha no puede ser anterior a la fecha actual.");
        if (dto.FechaFin < dto.FechaInicio)
            return (false, "La fecha final debe ser igual o posterior a la fecha inicial.");
        if ((dto.HoraInicio is null) != (dto.HoraFin is null))
            return (false, "Debe indicar ambas horas o dejar el bloqueo para todo el día.");
        if (dto.HoraInicio is not null &&
            (dto.HoraInicio.Value.Minute != 0 || dto.HoraFin!.Value.Minute != 0 ||
             dto.HoraFin <= dto.HoraInicio))
            return (false, "El bloqueo debe utilizar un rango de horas completas válido.");

        var entity = _mapper.Map<BloqueoHorario>(dto);
        if (await _repository.BloqueoOverlapsAsync(entity))
            return (false, "Existe una sobreposición de bloqueos.");
        if (await _repository.BloqueoHorarioOverlapsAsync(entity))
            return (false, "Existe una sobreposición de horarios con bloqueos.");

        await _repository.AddBloqueoAsync(entity);
        return (true, "Bloqueo creado correctamente.");
    }
}
