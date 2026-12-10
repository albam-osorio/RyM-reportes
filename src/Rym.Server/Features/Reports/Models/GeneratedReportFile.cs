namespace Rym.Server.Features.Reports.Models;

public sealed record GeneratedReportFile(
    string FileName,
    string ContentType,
    byte[] Content,
    int RowCount);
