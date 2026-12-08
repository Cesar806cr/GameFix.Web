using Gamefix.Application.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Gamefix.Application.Services.Implementations;

public partial class ServiceReporte
{
    public async Task<IReadOnlyList<EstadoReporteReservaDTO>> EstadosReservaAsync() =>
        (await _repositoryReserva.ListEstadosAsync())
            .Select(estado => new EstadoReporteReservaDTO(estado.EstadoReservaId, estado.Nombre))
            .ToList();

    public async Task<IReadOnlyList<FilaReporteReservaDTO>> ReservasPorRangoAsync(
        DateOnly desde, DateOnly hasta, int? estadoReservaId, int? sucursalId)
    {
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        DateTime? finExclusivo = hasta == DateOnly.MaxValue
            ? null
            : hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var reservas = await _repositoryReserva.ListPorRangoAsync(
            inicio, finExclusivo, sucursalId, estadoReservaId);

        return reservas.Select(reserva => new FilaReporteReservaDTO(
            reserva.CodigoReserva, reserva.FechaHoraInicio, reserva.Cliente.Nombre,
            reserva.Sucursal.Nombre, reserva.Servicio.Nombre, reserva.EstadoReserva.Nombre))
            .ToList();
    }

    public byte[] GenerarPdfReservas(ReporteReservasDTO reporte, Func<string, string> traducir)
    {
        var estado = reporte.Estados.FirstOrDefault(item => item.Id == reporte.EstadoReservaId);
        var estadoTexto = traducir(estado?.Nombre ?? "Reservation_AllStatuses");
        var alcance = traducir(reporte.SucursalId.HasValue ? "Dashboard_AssignedBranch" : "Dashboard_AllBranches");
        var encabezados = new[]
        {
            "Reservation_Code", "Reservation_DateAndTime", "Common_Customer",
            "Common_Store", "Common_Service", "Common_Status"
        };

        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.Letter.Landscape());
                page.Margin(30);
                page.DefaultTextStyle(style => style.FontSize(10));
                page.Header().Column(header =>
                {
                    header.Item().Text($"GameFix · {traducir("Report_Reservations")}").Bold().FontSize(17);
                    header.Item().Text(
                        $"{traducir("Common_DateRange")}: {reporte.Desde:MM/dd/yyyy} – {reporte.Hasta:MM/dd/yyyy}");
                    header.Item().Text($"{traducir("Common_Status")}: {estadoTexto} · {alcance}");
                    header.Item().Text($"{traducir("Report_ReservationCount")}: {reporte.Reservas.Count}");
                });

                var cuerpo = page.Content().PaddingTop(12);
                if (reporte.Reservas.Count == 0)
                {
                    cuerpo.Text(traducir("Reservation_NoResults"));
                }
                else
                {
                    RenderizarTabla(cuerpo);
                }

                page.Footer().AlignRight().Text(text =>
                {
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();

        void RenderizarTabla(IContainer cuerpo) => cuerpo.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(1.1f);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(2);
                columns.RelativeColumn(1.6f);
                columns.RelativeColumn(2);
                columns.RelativeColumn(1.3f);
            });
            table.Header(header =>
            {
                foreach (var clave in encabezados)
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(traducir(clave)).Bold();
            });

            foreach (var reserva in reporte.Reservas)
            {
                foreach (var texto in new[]
                {
                    reserva.Codigo, reserva.FechaHoraInicio.ToString("MM/dd/yyyy HH:mm"),
                    reserva.Cliente, reserva.Sucursal, reserva.Servicio, traducir(reserva.Estado)
                })
                {
                    table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(texto);
                }
            }
        });
    }
}
