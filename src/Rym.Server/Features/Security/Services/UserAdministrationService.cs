using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Rym.Server.Data;
using Rym.Server.Features.Security.Contracts;
using Rym.Server.Features.Shared.Contracts;
using Rym.Server.Identity;

namespace Rym.Server.Features.Security.Services;

public sealed class UserAdministrationService(
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager)
{
    public async Task<FeatureResult> ListUsersAsync()
    {
        var users = await userManager.Users
            .OrderBy(user => user.Email)
            .ToListAsync();

        var result = new List<object>(users.Count);
        foreach (var user in users)
        {
            var roles = await PermissionService.GetUserRolesAsync(user, userManager, roleManager);
            result.Add(new
            {
                user.Id,
                user.Email,
                user.FullName,
                user.IsApproved,
                user.IsActive,
                user.MustChangePassword,
                user.ConcurrencyStamp,
                roles
            });
        }

        return FeatureResult.Ok(result);
    }

    public async Task<FeatureResult> CreateUserAsync(ManagedUserCreateRequest request, ClaimsPrincipal principal)
    {
        var email = request.Email.Trim();
        var fullName = request.FullName.Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(fullName))
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Nombre y email son obligatorios."));
        }

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Ya existe un usuario con ese email."));
        }

        var requestedRoles = await ValidateRequestedRolesAsync(request.RoleNames);
        if (requestedRoles.Error is not null)
        {
            return requestedRoles.Error;
        }

        var temporaryPassword = SecurityPasswordGenerator.GenerateTemporaryPassword();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            IsApproved = request.IsApproved,
            IsActive = request.IsActive,
            MustChangePassword = true,
            ApprovedAt = request.IsApproved ? DateTimeOffset.UtcNow : null,
            ApprovedBy = request.IsApproved ? principal.Identity?.Name : null
        };

        var createResult = await userManager.CreateAsync(user, temporaryPassword);
        if (!createResult.Succeeded)
        {
            return FeatureResult.BadRequest(new { errors = createResult.Errors.Select(error => error.Description) });
        }

        if (requestedRoles.Roles.Length > 0)
        {
            var addResult = await userManager.AddToRolesAsync(user, requestedRoles.Roles);
            if (!addResult.Succeeded)
            {
                return FeatureResult.BadRequest(new { errors = addResult.Errors.Select(error => error.Description) });
            }
        }

        return FeatureResult.Ok(new { user.Id, temporaryPassword });
    }

    public async Task<FeatureResult> UpdateUserAsync(string id, ManagedUserUpdateRequest request, ClaimsPrincipal principal)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return FeatureResult.NotFound();
        }

        if (!string.Equals(user.ConcurrencyStamp, request.ConcurrencyStamp, StringComparison.Ordinal))
        {
            return FeatureResult.Conflict(new ProblemDetailsResponse("El usuario fue modificado por otro proceso. Revisa los datos e intenta de nuevo."));
        }

        var email = request.Email.Trim();
        var fullName = request.FullName.Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(fullName))
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Nombre y email son obligatorios."));
        }

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null && existingUser.Id != user.Id)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Ya existe otro usuario con ese email."));
        }

        var requestedRoles = await ValidateRequestedRolesAsync(request.RoleNames);
        if (requestedRoles.Error is not null)
        {
            return requestedRoles.Error;
        }

        var currentUserId = userManager.GetUserId(principal);
        if (user.Id == currentUserId)
        {
            if (!request.IsActive || !request.IsApproved)
            {
                return FeatureResult.BadRequest(new ProblemDetailsResponse("No puedes quitarte tu propio acceso."));
            }

            if (!requestedRoles.Roles.Contains(AppRoles.Admin, StringComparer.OrdinalIgnoreCase))
            {
                return FeatureResult.BadRequest(new ProblemDetailsResponse("No puedes quitarte el rol administrador."));
            }
        }

        user.FullName = fullName;
        user.Email = email;
        user.UserName = email;
        user.NormalizedEmail = userManager.NormalizeEmail(email);
        user.NormalizedUserName = userManager.NormalizeName(email);
        user.IsApproved = request.IsApproved;
        user.IsActive = request.IsActive;

        if (request.IsApproved && user.ApprovedAt is null)
        {
            user.ApprovedAt = DateTimeOffset.UtcNow;
            user.ApprovedBy = principal.Identity?.Name;
        }

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return FeatureResult.BadRequest(new { errors = updateResult.Errors.Select(error => error.Description) });
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var rolesToRemove = currentRoles.Except(requestedRoles.Roles, StringComparer.OrdinalIgnoreCase).ToArray();
        var rolesToAdd = requestedRoles.Roles.Except(currentRoles, StringComparer.OrdinalIgnoreCase).ToArray();

        if (rolesToRemove.Length > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
            {
                return FeatureResult.BadRequest(new { errors = removeResult.Errors.Select(error => error.Description) });
            }
        }

        if (rolesToAdd.Length > 0)
        {
            var addResult = await userManager.AddToRolesAsync(user, rolesToAdd);
            if (!addResult.Succeeded)
            {
                return FeatureResult.BadRequest(new { errors = addResult.Errors.Select(error => error.Description) });
            }
        }

        var roles = await PermissionService.GetUserRolesAsync(user, userManager, roleManager);
        return FeatureResult.Ok(new
        {
            user.Id,
            user.Email,
            user.FullName,
            user.IsApproved,
            user.IsActive,
            user.MustChangePassword,
            user.ConcurrencyStamp,
            roles
        });
    }

    public async Task<FeatureResult> DeactivateUserAsync(string id, ClaimsPrincipal principal)
    {
        var user = await userManager.FindByIdAsync(id);
        var currentUserId = userManager.GetUserId(principal);
        if (user is null)
        {
            return FeatureResult.NotFound();
        }

        if (user.Id == currentUserId)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("No puedes desactivar tu propio usuario."));
        }

        user.IsActive = false;
        var result = await userManager.UpdateAsync(user);
        return result.Succeeded
            ? FeatureResult.Ok()
            : FeatureResult.BadRequest(new { errors = result.Errors.Select(error => error.Description) });
    }

    public async Task<FeatureResult> ApproveUserAsync(string id, ClaimsPrincipal principal)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return FeatureResult.NotFound();
        }

        user.IsApproved = true;
        user.IsActive = true;
        user.ApprovedAt = DateTimeOffset.UtcNow;
        user.ApprovedBy = principal.Identity?.Name;
        await userManager.UpdateAsync(user);

        if (!await userManager.IsInRoleAsync(user, AppRoles.User))
        {
            await userManager.AddToRoleAsync(user, AppRoles.User);
        }

        return FeatureResult.Ok();
    }

    public async Task<FeatureResult> SetActiveAsync(string id, SetActiveRequest request, ClaimsPrincipal principal)
    {
        var user = await userManager.FindByIdAsync(id);
        var currentUserId = userManager.GetUserId(principal);
        if (user is null)
        {
            return FeatureResult.NotFound();
        }

        if (user.Id == currentUserId && !request.IsActive)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("No puedes desactivar tu propio usuario."));
        }

        user.IsActive = request.IsActive;
        await userManager.UpdateAsync(user);
        return FeatureResult.Ok();
    }

    public async Task<FeatureResult> SetRoleAsync(string id, SetRoleRequest request, ClaimsPrincipal principal)
    {
        if (request.Role is not (AppRoles.Admin or AppRoles.User))
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Rol invalido."));
        }

        var user = await userManager.FindByIdAsync(id);
        var currentUserId = userManager.GetUserId(principal);
        if (user is null)
        {
            return FeatureResult.NotFound();
        }

        if (user.Id == currentUserId && request.Role != AppRoles.Admin)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("No puedes quitarte el rol administrador."));
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var rolesToRemove = currentRoles.Where(role => role is AppRoles.Admin or AppRoles.User).ToArray();
        if (rolesToRemove.Length > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
            {
                return FeatureResult.BadRequest(new { errors = removeResult.Errors.Select(error => error.Description) });
            }
        }

        var addResult = await userManager.AddToRoleAsync(user, request.Role);
        if (!addResult.Succeeded)
        {
            return FeatureResult.BadRequest(new { errors = addResult.Errors.Select(error => error.Description) });
        }

        return FeatureResult.Ok();
    }

    private async Task<(string[] Roles, FeatureResult? Error)> ValidateRequestedRolesAsync(IEnumerable<string> roleNames)
    {
        var requestedRoles = roleNames
            .Select(role => role.Trim())
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var knownRoles = await roleManager.Roles.Select(role => role.Name!).ToListAsync();
        var unknownRoles = requestedRoles
            .Except(knownRoles, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return unknownRoles.Length > 0
            ? ([], FeatureResult.BadRequest(new ProblemDetailsResponse($"Roles invalidos: {string.Join(", ", unknownRoles)}.")))
            : (requestedRoles, null);
    }
}
