using Rym.Server.Features.Reports.Models;

namespace Rym.Server.Features.Reports.Services;

public interface IReportExcelGenerator
{
    byte[] Generate(IReadOnlyList<EventReportRow> rows, string title);
}
