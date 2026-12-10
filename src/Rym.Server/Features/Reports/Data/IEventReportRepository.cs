using Rym.Server.Features.Reports.Models;

namespace Rym.Server.Features.Reports.Data;

public interface IEventReportRepository
{
    Task<IReadOnlyList<EventReportRow>> GetMonthlyReportAsync(
        MonthPeriod period,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<EventReportRow>> GetOrdersReportAsync(
        IReadOnlyList<string> orderNumbers,
        CancellationToken cancellationToken);
}
