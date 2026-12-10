using Rym.Server.Features.Reports.Models;

namespace Rym.Server.Features.Reports.Services;

public interface IReportFileService
{
    Task<GeneratedReportFile> CreateMonthlyReportAsync(
        YearMonth month,
        CancellationToken cancellationToken);

    Task<GeneratedReportFile> CreateOrdersReportAsync(
        IReadOnlyList<string> orderNumbers,
        CancellationToken cancellationToken);
}
