using System.ComponentModel.DataAnnotations;

namespace Rym.Server.Options;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required]
    public string ConnectionString { get; set; } = string.Empty;
}
