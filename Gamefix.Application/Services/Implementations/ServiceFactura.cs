using AutoMapper;
using Gamefix.Application.DTOs;
using Gamefix.Application.Services.Interfaces;
using Gamefix.Infraestructure.Models;
using Gamefix.Infraestructure.Repository.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace Gamefix.Application.Services.Implementations;

public class ServiceFactura : IServiceFactura
{
    private readonly IRepositoryFactura _repository;
    private readonly IMapper _mapper;

    public ServiceFactura(IRepositoryFactura repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<ICollection<FacturaDTO>> ListAsync(
        int? sucursalId,
        int? clienteId = null,
        DateTime? fecha = null,
        string? reservaCodigo = null,
        int? encargadoId = null,
        string? estadoFactura = null)
    {
        return _mapper.Map<ICollection<FacturaDTO>>(
            await _repository.ListAsync(
                sucursalId,
                clienteId,
                fecha,
                reservaCodigo,
                encargadoId,
                estadoFactura));
    }

    public async Task<FacturaDTO?> FindByIdAsync(
        int id,
        int? sucursalId,
        int? clienteId = null)
    {
        var factura = await _repository.FindByIdAsync(id, sucursalId, clienteId);
        return factura == null ? null : _mapper.Map<FacturaDTO>(factura);
    }

    public async Task<(string NumeroFactura, byte[] Contenido)?> GenerarPdfAsync(
        int id,
        int? sucursalId,
        int? clienteId = null)
    {
        var factura = await _repository.FindByIdAsync(id, sucursalId, clienteId);
        if (factura is null)
            return null;

        var dto = _mapper.Map<FacturaDTO>(factura);
        var fechaGeneracion = DateTime.Now;
        QuestPDF.Settings.License = LicenseType.Community;

        // Genera el comprobante de factura en PDF con QuestPDF.
        var contenido = Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.Letter);
                page.Margin(30);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(style => style.FontSize(10));
                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().Column(column =>
                        {
                            column.Item().AlignLeft().Text("GameFix").Bold().FontSize(14);
                            column.Item().AlignLeft().Text(
                                $"Fecha: {fechaGeneracion.ToString("g", CultureInfo.CurrentCulture)}")
                                .FontSize(9);
                        });
                        row.RelativeItem().AlignRight().Column(column =>
                        {
                            column.Item().Text(dto.NumeroFactura).Bold().FontSize(14);
                            column.Item().Text(
                                $"Fecha de emisión: {dto.FechaEmision.ToString("g", CultureInfo.CurrentCulture)}");
                            column.Item().Text($"Estado: {dto.EstadoFactura}");
                        });
                    });
                    header.Item().PaddingTop(8).LineHorizontal(1f)
                        .LineColor(Colors.Grey.Lighten2);
                });
                page.Content().PaddingVertical(16).Column(content =>
                {
                    content.Spacing(12);
                    content.Item().AlignCenter()
                        .Text(dto.EsProforma ? "Comprobante proforma" : "Factura")
                        .FontSize(14)
                        .Bold();
                    content.Item().LineHorizontal(0.5f).LineColor("#D9D9D9");
                    content.Item().Row(row =>
                    {
                        row.RelativeItem().Column(column =>
                        {
                            column.Item().Text("Cliente").Bold();
                            column.Item().Text(dto.ClienteNombre);
                            column.Item().Text($"Identificación: {dto.ClienteIdentificacion}");
                            column.Item().Text($"Correo: {dto.ClienteCorreo}");
                        });
                        row.RelativeItem().Column(column =>
                        {
                            column.Item().Text("Sucursal").Bold();
                            column.Item().Text(dto.SucursalNombre);
                            column.Item().Text($"Teléfono: {dto.SucursalTelefono}");
                            column.Item().Text($"Dirección: {dto.SucursalDireccion}");
                            column.Item().Text($"Correo: {dto.SucursalCorreo}");
                        });
                    });

                    if (dto.ReservaCodigo is not null)
                    {
                        content.Item().Column(column =>
                        {
                            column.Item().Text("Reservación").Bold();
                            column.Item().Text($"Código: {dto.ReservaCodigo}");
                            if (dto.FechaAtencion.HasValue)
                                column.Item().Text(
                                    $"Fecha y hora de atención: {dto.FechaAtencion.Value.ToString("g", CultureInfo.CurrentCulture)}");
                        });
                    }

                    if (!string.IsNullOrWhiteSpace(dto.Observaciones))
                    {
                        content.Item().Column(column =>
                        {
                            column.Item().Text("Observaciones").Bold();
                            column.Item().Text(dto.Observaciones);
                        });
                    }

                    var encargado = string.IsNullOrWhiteSpace(dto.EncargadoNombre)
                        ? "Sin encargado asignado"
                        : dto.EncargadoNombre;
                    content.Item().Text($"Encargado responsable: {encargado}");
                    content.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(4);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                        });
                        table.Header(header =>
                        {
                            header.Cell().Background("#4666FF").Padding(2)
                                .AlignCenter().Text("Descripción").FontColor("#fff").Bold();
                            header.Cell().Background("#4666FF").Padding(2)
                                .AlignCenter().Text("Foto").FontColor("#fff").Bold();
                            header.Cell().Background("#4666FF").Padding(2)
                                .AlignCenter().Text("Cantidad").FontColor("#fff").Bold();
                            header.Cell().Background("#4666FF").Padding(2)
                                .AlignCenter().Text("Precio").FontColor("#fff").Bold();
                            header.Cell().Background("#4666FF").Padding(2)
                                .AlignCenter().Text("Subtotal").FontColor("#fff").Bold();
                        });

                        foreach (var detalle in factura.DetalleFactura)
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                .Padding(2).Text(detalle.Descripcion).FontSize(10);
                            if (detalle.Producto?.Imagen is { Length: > 0 } imagen)
                            {
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                    .Padding(2).Image(imagen).UseOriginalImage();
                            }
                            else
                            {
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                    .Padding(2).AlignCenter().Text("-");
                            }
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                .Padding(5).AlignRight()
                                .Text(detalle.Cantidad.ToString("#,##0.##", CultureInfo.CurrentCulture))
                                .FontSize(10);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                .Padding(5).AlignRight().Text(FormatearMoneda(detalle.PrecioUnitario))
                                .FontSize(10);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                .Padding(5).AlignRight().Text(FormatearMoneda(
                                    detalle.Subtotal ?? detalle.Cantidad * detalle.PrecioUnitario))
                                .FontSize(10);
                        }
                    });

                    content.Item().AlignRight().Width(220).Column(totales =>
                    {
                        totales.Item().Row(row =>
                        {
                            row.RelativeItem().Text("Subtotal");
                            row.ConstantItem(90).AlignRight().Text(FormatearMoneda(dto.Subtotal));
                        });
                        totales.Item().Row(row =>
                        {
                            row.RelativeItem().Text($"Impuesto ({dto.PorcentajeImpuesto:N0}%)");
                            row.ConstantItem(90).AlignRight().Text(FormatearMoneda(dto.Impuesto));
                        });
                        if (dto.Descuento > 0)
                        {
                            totales.Item().Row(row =>
                            {
                                row.RelativeItem().Text("Descuento por pago en efectivo");
                                row.ConstantItem(90).AlignRight()
                                    .Text($"-{FormatearMoneda(dto.Descuento)}");
                            });
                        }
                        totales.Item().Row(row =>
                        {
                            row.RelativeItem().Text("Total").Bold().FontSize(12);
                            row.ConstantItem(90).AlignRight()
                                .Text(FormatearMoneda(dto.Total)).Bold().FontSize(12);
                        });
                    });

                    if (dto.MetodoPago is not null)
                    {
                        content.Item().Column(column =>
                        {
                            column.Item().Text("Pago").Bold();
                            column.Item().Text($"Método: {dto.MetodoPago}");
                            if (dto.MontoRecibido.HasValue)
                                column.Item().Text(
                                    $"Monto recibido: {FormatearMoneda(dto.MontoRecibido.Value)}");
                            if (dto.Vuelto.HasValue)
                                column.Item().Text($"Vuelto: {FormatearMoneda(dto.Vuelto.Value)}");
                        });
                    }
                });
                page.Footer().AlignRight().Text(text =>
                {
                    text.Span("Página ").FontSize(10);
                    text.CurrentPageNumber().FontSize(10);
                    text.Span(" de ").FontSize(10);
                    text.TotalPages().FontSize(10);
                });
            });
        }).GeneratePdf();

        return (dto.NumeroFactura, contenido);
    }

    public async Task<FacturaFiltrosDTO> GetFiltrosAsync(int? sucursalId)
    {
        return new FacturaFiltrosDTO
        {
            Clientes = _mapper.Map<ICollection<UsuarioOpcionDTO>>(
                await _repository.ListClientesAsync()),
            Encargados = _mapper.Map<ICollection<UsuarioOpcionDTO>>(
                await _repository.ListEncargadosAsync(sucursalId))
        };
    }

    public async Task<FacturaFormularioDTO> GetFormularioAsync(
        int sucursalId, int usuarioRegistroId, int? proformaId = null)
    {
        var sucursal = await _repository.FindSucursalAsync(sucursalId)
            ?? throw new KeyNotFoundException("La sucursal del encargado no existe.");
        var formulario = new FacturaFormularioDTO
        {
            SucursalNombre = sucursal.Nombre,
            EncargadoNombre = (await _repository.FindUsuarioAsync(usuarioRegistroId))?.Nombre
                ?? throw new KeyNotFoundException("El encargado no existe o está inactivo."),
            Clientes = _mapper.Map<ICollection<UsuarioOpcionDTO>>(
                await _repository.ListClientesAsync()),
            Servicios = _mapper.Map<ICollection<ServicioDTO>>(
                await _repository.ListServiciosAsync()),
            Productos = _mapper.Map<ICollection<ProductoDTO>>(
                await _repository.ListProductosAsync())
        };

        if (proformaId.HasValue)
        {
            var proforma = await _repository.FindByIdAsync(proformaId.Value, sucursalId)
                ?? throw new KeyNotFoundException("La factura proforma no existe.");
            if (!proforma.EsProforma)
                throw new InvalidOperationException("La factura seleccionada ya está facturada.");

            formulario.Factura = new FacturaCrearDTO
            {
                FacturaId = proforma.FacturaId,
                ClienteId = proforma.ClienteId,
                ReservaId = proforma.ReservaId,
                EstadoFactura = "Proforma",
                Observaciones = proforma.Observaciones,
                Lineas = proforma.DetalleFactura
                    .Select(detalle => new FacturaLineaDTO
                    {
                        ServicioId = detalle.ServicioId,
                        ProductoId = detalle.ProductoId,
                        Cantidad = detalle.Cantidad
                    })
                    .ToList()
            };
        }

        return formulario;
    }

    public async Task<(bool Exito, string Mensaje)> CreateAsync(
        FacturaCrearDTO dto, int sucursalId, int usuarioRegistroId)
    {
        var errorLineas = ValidarLineas(dto.Lineas);
        if (errorLineas is not null)
            return (false, errorLineas);

        if (dto.EstadoFactura is not ("Proforma" or "Pendiente"))
            return (false, "El estado seleccionado no es válido.");

        var (lineas, errorDetalles) =
            await BuildValidDetailsAsync(dto.Lineas);
        if (errorDetalles is not null)
            return (false, errorDetalles);

        var subtotal = lineas.Sum(linea => linea.Cantidad * linea.PrecioUnitario);
        const decimal porcentajeImpuesto = 13m;
        var impuesto = Math.Round(subtotal * porcentajeImpuesto / 100m, 2);
        var factura = new Factura
        {
            NumeroFactura = await _repository.GenerateNumeroAsync(
                dto.EstadoFactura == "Proforma", sucursalId),
            ReservaId = dto.ReservaId,
            ClienteId = dto.ClienteId,
            SucursalId = sucursalId,
            UsuarioRegistroId = usuarioRegistroId,
            FechaEmision = DateTime.Now,
            EsProforma = dto.EstadoFactura == "Proforma",
            EstadoFactura = dto.EstadoFactura,
            PorcentajeImpuesto = porcentajeImpuesto,
            Subtotal = subtotal,
            Impuesto = impuesto,
            Descuento = 0m,
            Total = subtotal + impuesto,
            Observaciones = dto.Observaciones,
            FechaPago = null,
            MetodoPago = null,
            MontoRecibido = null,
            Vuelto = null,
            CorreoEnviado = false
        };
        factura.DetalleFactura = lineas;

        await _repository.AddAsync(factura);
        return (true, $"La factura {factura.NumeroFactura} fue registrada correctamente.");
    }

    public async Task<(bool Exito, string Mensaje)> UpdateProformaAsync(
        FacturaCrearDTO dto, int sucursalId, int usuarioRegistroId)
    {
        if (!dto.FacturaId.HasValue)
            return (false, "La factura proforma no existe.");

        var proforma = await _repository.FindByIdAsync(
            dto.FacturaId.Value,
            sucursalId);
        if (proforma is null)
            return (false, "La factura proforma no existe.");
        if (!proforma.EsProforma)
            return (false, "Solo se pueden modificar facturas proforma.");

        var errorLineas = ValidarLineas(dto.Lineas);
        if (errorLineas is not null)
            return (false, errorLineas);

        var (detalles, errorDetalles) =
            await BuildValidDetailsAsync(dto.Lineas);
        if (errorDetalles is not null)
            return (false, errorDetalles);

        var subtotal = detalles.Sum(detalle =>
            detalle.Cantidad * detalle.PrecioUnitario);
        var impuesto = Math.Round(
            subtotal * proforma.PorcentajeImpuesto / 100m,
            2);
        var total = subtotal + impuesto;
        var actualizado = await _repository.UpdateProformaAsync(
            proforma.FacturaId,
            sucursalId,
            usuarioRegistroId,
            detalles,
            subtotal,
            impuesto,
            total,
            dto.Observaciones);

        return actualizado
            ? (true, $"La proforma {proforma.NumeroFactura} fue actualizada correctamente.")
            : (false, "La factura ya no es una proforma que se pueda modificar.");
    }

    public async Task<(bool Exito, string Mensaje)> ConvertirProformaAsync(
        int id,
        PagoFacturaDTO pago,
        int sucursalId,
        int usuarioRegistroId)
    {
        var factura = await _repository.FindByIdAsync(id, sucursalId);
        if (factura is null)
            return (false, "La factura proforma no existe.");
        if (!factura.EsProforma || factura.EstadoFactura != "Proforma")
            return (false, "La factura seleccionada ya está facturada.");

        if (!ReservaListaParaFacturar(factura))
            return (false, "La reserva debe estar en proceso o completada antes de registrar el pago.");

        var descuento = CalcularDescuento(factura.Total, pago.MetodoPago);
        var totalAPagar = factura.Total - descuento;
        var resultadoPago = CalcularPago(totalAPagar, pago);
        if (!resultadoPago.Exito)
            return (false, resultadoPago.Mensaje);

        var estadoEsperado = factura.EstadoFactura;
        factura.Descuento = descuento;
        factura.Total = totalAPagar;
        factura.EsProforma = false;
        factura.EstadoFactura = "Pagada";
        factura.FechaEmision = DateTime.Now;
        factura.FechaPago = DateTime.Now;
        factura.UsuarioRegistroId = usuarioRegistroId;
        factura.NumeroFactura = await _repository.GenerateNumeroAsync(false, sucursalId);
        factura.MetodoPago = pago.MetodoPago;
        factura.MontoRecibido = resultadoPago.MontoRecibido;
        factura.Vuelto = resultadoPago.Vuelto;
        var pagoRegistrado =
            await _repository.TryRegisterPaymentAndDecreaseInventoryAsync(
                factura,
                sucursalId,
                estadoEsperado);
        if (!pagoRegistrado)
            return (false, MensajeErrorPagoExistencias);

        return (true, $"La factura {factura.NumeroFactura} fue registrada correctamente.");
    }

    public async Task<(bool Exito, string Mensaje)> RegistrarPagoAsync(
        PagoFacturaDTO pago,
        int sucursalId,
        int usuarioRegistroId)
    {
        var factura = await _repository.FindByIdAsync(pago.FacturaId, sucursalId);
        if (factura is null)
            return (false, "La factura no existe.");
        if (factura.EsProforma || factura.EstadoFactura != "Pendiente")
            return (false, "Solo se puede registrar el pago de una factura pendiente.");
        if (!ReservaListaParaFacturar(factura))
            return (false, "La reserva debe estar en proceso o completada antes de registrar el pago.");

        var descuento = CalcularDescuento(factura.Total, pago.MetodoPago);
        var totalAPagar = factura.Total - descuento;
        var resultadoPago = CalcularPago(totalAPagar, pago);
        if (!resultadoPago.Exito)
            return (false, resultadoPago.Mensaje);

        var estadoEsperado = factura.EstadoFactura;
        factura.Descuento = descuento;
        factura.Total = totalAPagar;
        factura.EstadoFactura = "Pagada";
        factura.FechaPago = DateTime.Now;
        factura.UsuarioRegistroId = usuarioRegistroId;
        factura.MetodoPago = pago.MetodoPago;
        factura.MontoRecibido = resultadoPago.MontoRecibido;
        factura.Vuelto = resultadoPago.Vuelto;
        var pagoRegistrado =
            await _repository.TryRegisterPaymentAndDecreaseInventoryAsync(
                factura,
                sucursalId,
                estadoEsperado);
        if (!pagoRegistrado)
            return (false, MensajeErrorPagoExistencias);

        return (true, $"El pago de la factura {factura.NumeroFactura} fue registrado correctamente.");
    }

    public async Task<(bool Exito, string Mensaje)> UpdateEstadoAsync(
        int id, string estado, int sucursalId)
    {
        var factura = await _repository.FindByIdAsync(id, sucursalId);
        if (factura is null)
            return (false, "La factura no existe.");

        var estadosPermitidos = new[]
        {
            "Proforma", "Pendiente", "Pagada", "Anulada"
        };
        if (!estadosPermitidos.Contains(estado))
            return (false, "El estado seleccionado no es válido.");
        if (estado == "Pagada")
            return (false, "Registre el método de pago y el monto recibido para marcar la factura como pagada.");
        if (factura.EstadoFactura is "Pagada" or "Anulada")
            return (false, "La factura ya tiene un estado final y no se puede modificar.");

        if (!factura.EsProforma && estado == "Proforma")
            return (false, "Una factura registrada no puede volver a Proforma.");

        if (factura.EsProforma && estado != "Proforma")
        {
            factura.NumeroFactura = await _repository.GenerateNumeroAsync(false, sucursalId);
            factura.EsProforma = false;
        }

        factura.EstadoFactura = estado;
        factura.FechaPago = estado == "Pagada" ? DateTime.Now : null;
        await _repository.UpdateAsync(factura);
        return (true, $"El estado se cambió a {estado}.");
    }

    private static bool ReservaListaParaFacturar(Factura factura)
    {
        if (factura.Reserva is null)
            return true;

        return factura.Reserva.EstadoReserva.Nombre is "En proceso" or "Completada";
    }

    private static string FormatearMoneda(decimal monto) =>
        $"₡{monto.ToString("#,##0.00", CultureInfo.CurrentCulture)}";

    private static decimal CalcularDescuento(decimal total, string metodoPago) =>
        metodoPago == "Efectivo"
            ? Math.Round(total * 0.04m, 2, MidpointRounding.AwayFromZero)
            : 0m;

    private const string MensajeErrorPagoExistencias =
        "No se pudo completar el pago: la factura pudo haber sido procesada o uno o más productos ya no tienen existencias suficientes. Actualice la factura e inténtelo de nuevo.";

    private static (bool Exito, string Mensaje, decimal? MontoRecibido, decimal? Vuelto)
        CalcularPago(decimal total, PagoFacturaDTO pago)
    {
        if (pago.MetodoPago == "Tarjeta")
            return (true, string.Empty, total, 0m);

        if (pago.MetodoPago != "Efectivo")
            return (false, "Seleccione un método de pago válido.", null, null);

        if (!pago.MontoRecibido.HasValue || pago.MontoRecibido.Value <= 0)
            return (false, "Indique el monto recibido en efectivo.", null, null);

        if (decimal.Round(pago.MontoRecibido.Value, 2) != pago.MontoRecibido.Value)
            return (false, "El monto recibido no puede tener más de dos decimales.", null, null);

        if (pago.MontoRecibido.Value < total)
            return (false, "El monto recibido no puede ser menor que el total de la factura.", null, null);

        return (
            true,
            string.Empty,
            pago.MontoRecibido.Value,
            pago.MontoRecibido.Value - total);
    }

    private async Task<List<DetalleFactura>> BuildDetailsAsync(
        IEnumerable<FacturaLineaDTO> lineas)
    {
        var servicios = (await _repository.ListServiciosAsync())
            .ToDictionary(item => item.ServicioId);
        var productos = (await _repository.ListProductosAsync())
            .ToDictionary(item => item.ProductoId);
        var detalles = new List<DetalleFactura>();

        foreach (var linea in lineas.Where(item => item.Cantidad > 0))
        {
            if (linea.ServicioId.HasValue && servicios.TryGetValue(linea.ServicioId.Value, out var servicio))
            {
                detalles.Add(new DetalleFactura
                {
                    ServicioId = servicio.ServicioId,
                    Descripcion = servicio.Nombre,
                    Cantidad = linea.Cantidad,
                    PrecioUnitario = servicio.Precio,
                    PorcentajeImpuesto = 13m
                });
            }
            else if (linea.ProductoId.HasValue && productos.TryGetValue(linea.ProductoId.Value, out var producto))
            {
                detalles.Add(new DetalleFactura
                {
                    ProductoId = producto.ProductoId,
                    Descripcion = producto.Nombre,
                    Cantidad = linea.Cantidad,
                    PrecioUnitario = producto.Precio,
                    PorcentajeImpuesto = 13m
                });
            }
        }

        return detalles;
    }

    private static string? ValidarLineas(List<FacturaLineaDTO>? lineas)
    {
        if (lineas is null || lineas.Count == 0 ||
            !lineas.Any(linea =>
                (linea.ServicioId.HasValue || linea.ProductoId.HasValue) &&
                linea.Cantidad >= 1 &&
                linea.Cantidad <= 9999 &&
                linea.Cantidad == decimal.Truncate(linea.Cantidad)))
            return "Seleccione al menos un producto o servicio y coloque una cantidad válida.";

        if (lineas.Any(linea =>
            linea.Cantidad < 1 ||
            linea.Cantidad > 9999 ||
            linea.Cantidad != decimal.Truncate(linea.Cantidad)))
            return "La cantidad debe ser un número entero entre 1 y 9999.";

        return null;
    }

    private async Task<(List<DetalleFactura> Detalles, string? Error)>
        BuildValidDetailsAsync(IEnumerable<FacturaLineaDTO> lineas)
    {
        var productosDisponibles = (await _repository.ListProductosAsync())
            .ToDictionary(item => item.ProductoId);
        var cantidadesProducto = lineas
            .Where(linea => linea.ProductoId.HasValue)
            .GroupBy(linea => linea.ProductoId!.Value)
            .Select(grupo => new
            {
                ProductoId = grupo.Key,
                Cantidad = grupo.Sum(linea => linea.Cantidad)
            });
        var productoSinExistencia = cantidadesProducto.FirstOrDefault(item =>
            !productosDisponibles.TryGetValue(item.ProductoId, out var producto) ||
            item.Cantidad > producto.Existencia);
        if (productoSinExistencia is not null)
            return ([], "La cantidad solicitada supera la existencia disponible del producto.");

        var detalles = await BuildDetailsAsync(lineas);
        return detalles.Count == 0
            ? ([], "Agregue al menos un producto o servicio.")
            : (detalles, null);
    }
}
