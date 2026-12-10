using Rym.Server.Features.Shared.Contracts;

namespace Rym.Server.Features.Shared.Endpoints;

public static class FeatureResultExtensions
{
    public static IResult ToResult(this FeatureResult result) =>
        result.Status switch
        {
            FeatureResultStatus.Ok => result.Value is null ? Results.Ok() : Results.Ok(result.Value),
            FeatureResultStatus.BadRequest => Results.BadRequest(result.Value),
            FeatureResultStatus.Unauthorized => Results.Unauthorized(),
            FeatureResultStatus.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
            FeatureResultStatus.NotFound => Results.NotFound(),
            FeatureResultStatus.Conflict => Results.Conflict(result.Value),
            _ => Results.StatusCode(StatusCodes.Status500InternalServerError)
        };
}
