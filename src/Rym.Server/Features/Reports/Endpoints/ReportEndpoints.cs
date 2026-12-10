using Rym.Server.Features.Reports.Contracts;
using Rym.Server.Features.Reports.Models;
using Rym.Server.Features.Reports.Services;
using Rym.Server.Features.Shared.Contracts;
using Rym.Server.Identity;

namespace Rym.Server.Features.Reports.Endpoints;

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/reportes")
            .RequireAuthorization(AppPermissions.ReportsEventsDownload);

        group.MapGet("/mensual/download", async (
            string? month,
            IReportFileService reportFileService,
            CancellationToken cancellationToken) =>
        {
            if (!YearMonth.TryParse(month, out var yearMonth))
            {
                return Results.BadRequest(new ProblemDetailsResponse("El parametro month debe tener formato YYYY-MM."));
            }

            var report = await reportFileService.CreateMonthlyReportAsync(yearMonth, cancellationToken);
            return Results.File(
                report.Content,
                report.ContentType,
                report.FileName);
        });

        group.MapPost("/pedidos/download", async (
            OrdersReportRequest request,
            IReportFileService reportFileService,
            CancellationToken cancellationToken) =>
        {
            if (request.OrderNumbers is null || request.OrderNumbers.Count == 0)
            {
                return Results.BadRequest(new ProblemDetailsResponse("Debe enviar al menos un numero de pedido."));
            }

            try
            {
                var report = await reportFileService.CreateOrdersReportAsync(request.OrderNumbers, cancellationToken);
                return Results.File(
                    report.Content,
                    report.ContentType,
                    report.FileName);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new ProblemDetailsResponse(ex.Message));
            }
        });

        return endpoints;
    }
}
