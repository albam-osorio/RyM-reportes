using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Rym.Server.Data;
using Rym.Server.Features.Auth.Contracts;
using Rym.Server.Features.Security.Services;
using Rym.Server.Features.Shared.Contracts;
using Rym.Server.Infrastructure.Email;

namespace Rym.Server.Features.Auth.Services;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<ApplicationRole> roleManager,
    IEmailSender emailSender)
{
    public async Task<FeatureResult> RegisterAsync(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrWhiteSpace(request.FullName)
            || string.IsNullOrWhiteSpace(request.Password))
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Email, nombre y contraseña son obligatorios."));
        }

        var email = request.Email.Trim();
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Ya existe un usuario con ese email."));
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            IsApproved = false,
            IsActive = true,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, request.Password);
        return result.Succeeded
            ? FeatureResult.Ok(new { status = "pending" })
            : FeatureResult.BadRequest(new { errors = result.Errors.Select(error => error.Description) });
    }

    public async Task<FeatureResult> LoginAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Email y contraseña son obligatorios."));
        }

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Email o contraseña inválidos."));
        }

        var passwordResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!passwordResult.Succeeded)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Email o contraseña inválidos."));
        }

        if (!user.IsApproved || !user.IsActive)
        {
            return FeatureResult.Forbidden();
        }

        await signInManager.SignInAsync(user, isPersistent: request.RememberMe);
        return FeatureResult.Ok(new { mustChangePassword = user.MustChangePassword });
    }

    public async Task<FeatureResult> LogoutAsync()
    {
        await signInManager.SignOutAsync();
        return FeatureResult.Ok();
    }

    public async Task<FeatureResult> GetCurrentUserAsync(ClaimsPrincipal principal)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return FeatureResult.Unauthorized();
        }

        var roles = await userManager.GetRolesAsync(user);
        var permissions = await PermissionService.GetUserPermissionsAsync(user, userManager, roleManager);
        return FeatureResult.Ok(new
        {
            user.Email,
            user.FullName,
            user.MustChangePassword,
            roles,
            permissions
        });
    }

    public async Task<FeatureResult> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        string resetUrl,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return FeatureResult.Ok();
        }

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive || !user.IsApproved)
        {
            return FeatureResult.Ok();
        }

        try
        {
            await emailSender.SendPasswordResetAsync(user.Email!, resetUrl, cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse(ex.Message));
        }

        return FeatureResult.Ok();
    }

    public async Task<string?> GeneratePasswordResetTokenAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        return user is null || !user.IsActive || !user.IsApproved
            ? null
            : await userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<FeatureResult> ResetPasswordAsync(ResetPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrWhiteSpace(request.Token)
            || string.IsNullOrWhiteSpace(request.Password))
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Solicitud invalida."));
        }

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Solicitud invalida."));
        }

        var result = await userManager.ResetPasswordAsync(user, request.Token, request.Password);
        if (!result.Succeeded)
        {
            return FeatureResult.BadRequest(new { errors = result.Errors.Select(error => error.Description) });
        }

        user.MustChangePassword = false;
        await userManager.UpdateAsync(user);
        return FeatureResult.Ok();
    }

    public async Task<FeatureResult> ChangePasswordAsync(ChangePasswordRequest request, ClaimsPrincipal principal)
    {
        if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Contraseña actual y nueva son obligatorias."));
        }

        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return FeatureResult.Unauthorized();
        }

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return FeatureResult.BadRequest(new { errors = result.Errors.Select(error => error.Description) });
        }

        user.MustChangePassword = false;
        await userManager.UpdateAsync(user);
        await signInManager.RefreshSignInAsync(user);
        return FeatureResult.Ok();
    }
}
