namespace Rym.Server.Features.Shared.Endpoints;

public static class SpaEndpoints
{
    public static IEndpointRouteBuilder MapSpaEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/", (IWebHostEnvironment environment) =>
        {
            var path = Path.Combine(environment.WebRootPath, "index.html");
            return Results.File(path, "text/html; charset=utf-8");
        }).RequireAuthorization();

        endpoints.MapFallbackToFile("index.html");
        return endpoints;
    }
}
