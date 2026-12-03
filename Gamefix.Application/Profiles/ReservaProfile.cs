using AutoMapper;
using Gamefix.Application.DTOs;
using Gamefix.Infraestructure.Models;

namespace Gamefix.Application.Profiles;

public class ReservaProfile : Profile
{
    public ReservaProfile()
    {
        CreateMap<Reserva, ReservaDTO>()
            .ForMember(dest => dest.SucursalNombre,
                opt => opt.MapFrom(src => src.Sucursal.Nombre))
            .ForMember(dest => dest.ServicioNombre,
                opt => opt.MapFrom(src => src.Servicio.Nombre))
            .ForMember(dest => dest.ClienteNombre,
                opt => opt.MapFrom(src => src.Cliente.Nombre))
            .ForMember(dest => dest.ClienteCorreo,
                opt => opt.MapFrom(src => src.Cliente.CorreoElectronico))
            .ForMember(dest => dest.ClienteId,
                opt => opt.MapFrom(src => src.ClienteId))
            .ForMember(dest => dest.ServicioId,
                opt => opt.MapFrom(src => src.ServicioId))
            .ForMember(dest => dest.ServicioPrecio,
                opt => opt.MapFrom(src => src.Servicio.Precio))
            .ForMember(dest => dest.DuracionMinutos,
                opt => opt.MapFrom(src => src.Servicio.DuracionMinutos))
            .ForMember(dest => dest.EstadoNombre,
                opt => opt.MapFrom(src => src.EstadoReserva.Nombre))
            .ForMember(dest => dest.EstadoColor,
                opt => opt.MapFrom(src => src.EstadoReserva.ColorHexadecimal))
            .AfterMap((src, dest) =>
            {
                var encargados = src.Sucursal.Usuario
                    .Where(usuario => usuario.Activo && usuario.Rol.Nombre == "Encargado")
                    .Select(usuario => usuario.Nombre);
                dest.EncargadoNombre = string.Join(", ", encargados);

                var factura = src.Factura
                    .OrderByDescending(item => !item.EsProforma)
                    .ThenByDescending(item => item.FechaEmision)
                    .FirstOrDefault();
                if (factura is null)
                    return;

                dest.Subtotal = factura.Subtotal;
                dest.Impuesto = factura.Impuesto;
                dest.Total = factura.Total;
                dest.FacturaId = factura.FacturaId;
                dest.NumeroFactura = factura.NumeroFactura;
                dest.EstadoFactura = factura.EstadoFactura;
                dest.MetodoPago = factura.MetodoPago;
                dest.MontoRecibido = factura.MontoRecibido;
                dest.Vuelto = factura.Vuelto;
                dest.DetallesFactura = factura.DetalleFactura
                    .Select(detalle => new FacturaDetalleDTO
                    {
                        ServicioId = detalle.ServicioId,
                        ProductoId = detalle.ProductoId,
                        Descripcion = detalle.Descripcion,
                        Cantidad = detalle.Cantidad,
                        PrecioUnitario = detalle.PrecioUnitario,
                        Subtotal = detalle.Subtotal ??
                            detalle.Cantidad * detalle.PrecioUnitario
                    })
                    .ToList();
            });
    }
}
