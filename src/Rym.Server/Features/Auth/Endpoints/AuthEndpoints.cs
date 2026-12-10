using System.Net;
using System.Security.Claims;
using Rym.Server.Features.Auth.Contracts;
using Rym.Server.Features.Auth.Services;
using Rym.Server.Features.Shared.Endpoints;

namespace Rym.Server.Features.Auth.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/auth");

        group.MapPost("/register", async (
            RegisterRequest request,
            AuthService authService) =>
            (await authService.RegisterAsync(request)).ToResult());

        group.MapPost("/login", async (
            LoginRequest request,
            AuthService authService) =>
            (await authService.LoginAsync(request)).ToResult());

        group.MapPost("/logout", async (AuthService authService) =>
            (await authService.LogoutAsync()).ToResult())
            .RequireAuthorization();

        group.MapGet("/me", async (
            ClaimsPrincipal principal,
            AuthService authService) =>
            (await authService.GetCurrentUserAsync(principal)).ToResult())
            .RequireAuthorization();

        group.MapPost("/forgot-password", async (
            ForgotPasswordRequest request,
            HttpContext httpContext,
            AuthService authService,
            CancellationToken cancellationToken) =>
        {
            var token = string.IsNullOrWhiteSpace(request.Email)
                ? null
                : await authService.GeneratePasswordResetTokenAsync(request.Email);
            var resetUrl = token is null
                ? string.Empty
                : $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/reset-password?email={WebUtility.UrlEncode(request.Email.Trim())}&token={WebUtility.UrlEncode(token)}";

            return (await authService.ForgotPasswordAsync(request, resetUrl, cancellationToken)).ToResult();
        });

        group.MapPost("/reset-password", async (
            ResetPasswordRequest request,
            AuthService authService) =>
            (await authService.ResetPasswordAsync(request)).ToResult());

        group.MapPost("/change-password", async (
            ChangePasswordRequest request,
            ClaimsPrincipal principal,
            AuthService authService) =>
            (await authService.ChangePasswordAsync(request, principal)).ToResult())
            .RequireAuthorization();

        return endpoints;
    }
}
