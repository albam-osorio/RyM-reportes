namespace Rym.Server.Features.Shared.Contracts;

public enum FeatureResultStatus
{
    Ok,
    BadRequest,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict
}

public sealed record FeatureResult(FeatureResultStatus Status, object? Value = null)
{
    public static FeatureResult Ok(object? value = null) => new(FeatureResultStatus.Ok, value);

    public static FeatureResult BadRequest(object value) => new(FeatureResultStatus.BadRequest, value);

    public static FeatureResult Unauthorized() => new(FeatureResultStatus.Unauthorized);

    public static FeatureResult Forbidden() => new(FeatureResultStatus.Forbidden);

    public static FeatureResult NotFound() => new(FeatureResultStatus.NotFound);

    public static FeatureResult Conflict(object value) => new(FeatureResultStatus.Conflict, value);
}
