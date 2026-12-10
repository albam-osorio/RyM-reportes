namespace Rym.Server.Middleware;

public static class RequestPathConventions
{
    public static bool IsHtmlRequest(HttpRequest request) =>
        request.Headers.Accept.Any(value => value?.Contains("text/html", StringComparison.OrdinalIgnoreCase) == true);

    public static bool IsApiRequest(HttpRequest request) =>
        request.Path.StartsWithSegments("/auth")
        || request.Path.StartsWithSegments("/admin")
        || request.Path.StartsWithSegments("/reportes")
        || !IsHtmlRequest(request);

    public static bool IsPasswordChangeAllowedPath(PathString path) =>
        path.StartsWithSegments("/auth/change-password")
        || path.StartsWithSegments("/auth/logout")
        || path.StartsWithSegments("/auth/me")
        || path.StartsWithSegments("/force-password-change")
        || path.StartsWithSegments("/login")
        || path.StartsWithSegments("/register")
        || path.StartsWithSegments("/forgot-password")
        || path.StartsWithSegments("/reset-password")
        || path.StartsWithSegments("/health");
}
