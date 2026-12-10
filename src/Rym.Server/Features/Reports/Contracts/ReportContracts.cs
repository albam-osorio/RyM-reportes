namespace Rym.Server.Features.Reports.Contracts;

public sealed record OrdersReportRequest(IReadOnlyList<string> OrderNumbers);
