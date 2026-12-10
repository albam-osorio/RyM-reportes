using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Rym.Server.Data;
using Rym.Server.Features.Security.Contracts;
using Rym.Server.Features.Shared.Contracts;
using Rym.Server.Identity;

namespace Rym.Server.Features.Security.Services;

public static class PermissionService
{
    public static IReadOnlyList<string> AllPermissions() =>
    [
        AppPermissions.PlatformHomeAccess,
        AppPermissions.UsersManage,
        AppPermissions.ReportsEventsAccess,
        AppPermissions.ReportsEventsDownload,
        AppPermissions.PreferencesManageOwn
    ];

    public static IReadOnlyList<string> NormalizePermissions(IEnumerable<string>? permissions) =>
        (permissions ?? [])
            .Select(permission => permission.Trim())
            .Where(permission => !string.IsNullOrWhiteSpace(permission))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static async Task<FeatureResult?> ValidateRoleRequestAsync(
        ManagedRoleRequest request,
        RoleManager<ApplicationRole> roleManager,
        string? currentRoleId = null)
    {
        var name = request.Name.Trim();
        var displayName = request.DisplayName.Trim();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(displayName))
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Nombre tecnico y nombre visible son obligatorios."));
        }

        if (!name.All(character => char.IsLetterOrDigit(character) || character is '.' or '_' or '-'))
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("El nombre tecnico solo puede contener letras, numeros, punto, guion o guion bajo."));
        }

        var existingRole = await roleManager.FindByNameAsync(name);
        if (existingRole is not null && existingRole.Id != currentRoleId)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("Ya existe un rol con ese nombre tecnico."));
        }

        var knownPermissions = AllPermissions().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unknownPermissions = NormalizePermissions(request.Permissions)
            .Where(permission => !knownPermissions.Contains(permission))
            .ToArray();
        if (unknownPermissions.Length > 0)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse($"Permisos invalidos: {string.Join(", ", unknownPermissions)}."));
        }

        return null;
    }

    public static async Task UpdateRolePermissionsAsync(
        ApplicationRole role,
        IReadOnlyList<string> permissions,
        RoleManager<ApplicationRole> roleManager)
    {
        var currentClaims = await roleManager.GetClaimsAsync(role);
        var currentPermissions = currentClaims
            .Where(claim => claim.Type == AppPermissions.ClaimType)
            .ToArray();
        var requestedPermissions = permissions.ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var claim in currentPermissions.Where(claim => !requestedPermissions.Contains(claim.Value)))
        {
            await roleManager.RemoveClaimAsync(role, claim);
        }

        var existingPermissions = currentPermissions
            .Select(claim => claim.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var permission in permissions.Where(permission => !existingPermissions.Contains(permission)))
        {
            await roleManager.AddClaimAsync(role, new Claim(AppPermissions.ClaimType, permission));
        }
    }

    public static async Task<object> ToRoleResponseAsync(
        ApplicationRole role,
        RoleManager<ApplicationRole> roleManager)
    {
        var permissions = await GetRolePermissionsAsync(role, roleManager);
        return new
        {
            role.Id,
            role.Name,
            DisplayName = string.IsNullOrWhiteSpace(role.DisplayName) ? role.Name : role.DisplayName,
            role.DisplayOrder,
            role.ConcurrencyStamp,
            Permissions = permissions
        };
    }

    public static async Task<IReadOnlyList<string>> GetUserPermissionsAsync(
        ApplicationUser user,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
        var permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var claim in await userManager.GetClaimsAsync(user))
        {
            if (claim.Type == AppPermissions.ClaimType)
            {
                permissions.Add(claim.Value);
            }
        }

        foreach (var roleName in await userManager.GetRolesAsync(user))
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                continue;
            }

            foreach (var claim in await roleManager.GetClaimsAsync(role))
            {
                if (claim.Type == AppPermissions.ClaimType)
                {
                    permissions.Add(claim.Value);
                }
            }
        }

        return permissions.Order(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public static async Task<IReadOnlyList<string>> GetRolePermissionsAsync(
        ApplicationRole role,
        RoleManager<ApplicationRole> roleManager)
    {
        return (await roleManager.GetClaimsAsync(role))
            .Where(claim => claim.Type == AppPermissions.ClaimType)
            .Select(claim => claim.Value)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static async Task<IReadOnlyList<object>> GetUserRolesAsync(
        ApplicationUser user,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
        var roleNames = await userManager.GetRolesAsync(user);
        var roles = await roleManager.Roles
            .Where(role => role.Name != null && roleNames.Contains(role.Name))
            .OrderBy(role => role.DisplayOrder)
            .ThenBy(role => role.DisplayName)
            .ThenBy(role => role.Name)
            .Select(role => new
            {
                role.Id,
                role.Name,
                DisplayName = string.IsNullOrWhiteSpace(role.DisplayName) ? role.Name : role.DisplayName,
                role.DisplayOrder
            })
            .Cast<object>()
            .ToListAsync();

        return roles;
    }
}
