using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Rym.Server.Data;
using Rym.Server.Features.Security.Contracts;
using Rym.Server.Features.Shared.Contracts;
using Rym.Server.Identity;

namespace Rym.Server.Features.Security.Services;

public sealed class RoleAdministrationService(
    ApplicationDbContext dbContext,
    RoleManager<ApplicationRole> roleManager)
{
    public async Task<FeatureResult> ListRolesAsync()
    {
        var roles = await roleManager.Roles
            .OrderBy(role => role.DisplayOrder)
            .ThenBy(role => role.DisplayName)
            .ThenBy(role => role.Name)
            .ToListAsync();

        var result = new List<object>(roles.Count);
        foreach (var role in roles)
        {
            var permissions = await PermissionService.GetRolePermissionsAsync(role, roleManager);
            result.Add(new
            {
                role.Id,
                role.Name,
                DisplayName = string.IsNullOrWhiteSpace(role.DisplayName) ? role.Name : role.DisplayName,
                role.DisplayOrder,
                role.ConcurrencyStamp,
                Permissions = permissions
            });
        }

        return FeatureResult.Ok(result);
    }

    public async Task<FeatureResult> CreateRoleAsync(ManagedRoleRequest request)
    {
        var validationError = await PermissionService.ValidateRoleRequestAsync(request, roleManager);
        if (validationError is not null)
        {
            return validationError;
        }

        var permissions = PermissionService.NormalizePermissions(request.Permissions);
        var role = new ApplicationRole
        {
            Name = request.Name.Trim(),
            DisplayName = request.DisplayName.Trim(),
            DisplayOrder = request.DisplayOrder
        };

        var createResult = await roleManager.CreateAsync(role);
        if (!createResult.Succeeded)
        {
            return FeatureResult.BadRequest(new { errors = createResult.Errors.Select(error => error.Description) });
        }

        await PermissionService.UpdateRolePermissionsAsync(role, permissions, roleManager);
        return FeatureResult.Ok(await PermissionService.ToRoleResponseAsync(role, roleManager));
    }

    public async Task<FeatureResult> UpdateRoleAsync(string id, ManagedRoleRequest request)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
        {
            return FeatureResult.NotFound();
        }

        if (!string.Equals(role.ConcurrencyStamp, request.ConcurrencyStamp, StringComparison.Ordinal))
        {
            return FeatureResult.Conflict(new ProblemDetailsResponse("El rol fue modificado por otro proceso. Revisa los datos e intenta de nuevo."));
        }

        var validationError = await PermissionService.ValidateRoleRequestAsync(request, roleManager, id);
        if (validationError is not null)
        {
            return validationError;
        }

        if (role.Name is AppRoles.Admin or AppRoles.User
            && !string.Equals(role.Name, request.Name.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("No se puede cambiar el nombre tecnico de los roles base."));
        }

        role.Name = request.Name.Trim();
        role.NormalizedName = roleManager.NormalizeKey(role.Name);
        role.DisplayName = request.DisplayName.Trim();
        role.DisplayOrder = request.DisplayOrder;

        var updateResult = await roleManager.UpdateAsync(role);
        if (!updateResult.Succeeded)
        {
            return FeatureResult.BadRequest(new { errors = updateResult.Errors.Select(error => error.Description) });
        }

        await PermissionService.UpdateRolePermissionsAsync(role, PermissionService.NormalizePermissions(request.Permissions), roleManager);
        return FeatureResult.Ok(await PermissionService.ToRoleResponseAsync(role, roleManager));
    }

    public async Task<FeatureResult> DeleteRoleAsync(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
        {
            return FeatureResult.NotFound();
        }

        if (role.Name is AppRoles.Admin or AppRoles.User)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("No se pueden eliminar los roles base."));
        }

        var usersWithRole = await dbContext.UserRoles.CountAsync(userRole => userRole.RoleId == role.Id);
        if (usersWithRole > 0)
        {
            return FeatureResult.BadRequest(new ProblemDetailsResponse("No se puede eliminar un rol asignado a usuarios. Retira primero el rol de esos usuarios."));
        }

        var deleteResult = await roleManager.DeleteAsync(role);
        return deleteResult.Succeeded
            ? FeatureResult.Ok()
            : FeatureResult.BadRequest(new { errors = deleteResult.Errors.Select(error => error.Description) });
    }
}
