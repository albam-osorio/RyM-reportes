using Microsoft.AspNetCore.Identity;
using Rym.Server.Data;
using Rym.Server.Features.Shared.Contracts;

namespace Rym.Server.Middleware;

public sealed class ForcePasswordChangeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated != true
            || RequestPathConventions.IsPasswordChangeAllowedPath(context.Request.Path))
        {
            await next(context);
            return;
        }

        var userManager = context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.GetUserAsync(context.User);
        if (user is not null && user.MustChangePassword)
        {
            if (RequestPathConventions.IsHtmlRequest(context.Request))
            {
                context.Response.Redirect("/force-password-change");
                return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ProblemDetailsResponse("Debe cambiar su contraseña antes de continuar."));
            return;
        }

        await next(context);
    }
}

public static class ForcePasswordChangeMiddlewareExtensions
{
    public static IApplicationBuilder UseForcePasswordChange(this IApplicationBuilder app) =>
        app.UseMiddleware<ForcePasswordChangeMiddleware>();
}
