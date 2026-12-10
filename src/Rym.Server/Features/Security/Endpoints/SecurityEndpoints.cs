using System.Security.Claims;
using Rym.Server.Features.Security.Contracts;
using Rym.Server.Features.Security.Services;
using Rym.Server.Features.Shared.Endpoints;
using Rym.Server.Identity;

namespace Rym.Server.Features.Security.Endpoints;

public static class SecurityEndpoints
{
    public static IEndpointRouteBuilder MapSecurityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/admin")
            .RequireAuthorization(AppPermissions.UsersManage);

        group.MapGet("/users", async (UserAdministrationService users) =>
            (await users.ListUsersAsync()).ToResult());

        group.MapGet("/roles", async (RoleAdministrationService roles) =>
            (await roles.ListRolesAsync()).ToResult());

        group.MapGet("/permissions", () => Results.Ok(PermissionService.AllPermissions()));

        group.MapPost("/roles", async (
            ManagedRoleRequest request,
            RoleAdministrationService roles) =>
            (await roles.CreateRoleAsync(request)).ToResult());

        group.MapPut("/roles/{id}", async (
            string id,
            ManagedRoleRequest request,
            RoleAdministrationService roles) =>
            (await roles.UpdateRoleAsync(id, request)).ToResult());

        group.MapDelete("/roles/{id}", async (
            string id,
            RoleAdministrationService roles) =>
            (await roles.DeleteRoleAsync(id)).ToResult());

        group.MapPost("/users", async (
            ManagedUserCreateRequest request,
            ClaimsPrincipal principal,
            UserAdministrationService users) =>
            (await users.CreateUserAsync(request, principal)).ToResult());

        group.MapPut("/users/{id}", async (
            string id,
            ManagedUserUpdateRequest request,
            ClaimsPrincipal principal,
            UserAdministrationService users) =>
            (await users.UpdateUserAsync(id, request, principal)).ToResult());

        group.MapPost("/users/{id}/deactivate", async (
            string id,
            ClaimsPrincipal principal,
            UserAdministrationService users) =>
            (await users.DeactivateUserAsync(id, principal)).ToResult());

        group.MapPost("/users/{id}/approve", async (
            string id,
            ClaimsPrincipal principal,
            UserAdministrationService users) =>
            (await users.ApproveUserAsync(id, principal)).ToResult());

        group.MapPost("/users/{id}/active", async (
            string id,
            SetActiveRequest request,
            ClaimsPrincipal principal,
            UserAdministrationService users) =>
            (await users.SetActiveAsync(id, request, principal)).ToResult());

        group.MapPost("/users/{id}/role", async (
            string id,
            SetRoleRequest request,
            ClaimsPrincipal principal,
            UserAdministrationService users) =>
            (await users.SetRoleAsync(id, request, principal)).ToResult());

        group.MapDelete("/users/{id}", async (
            string id,
            ClaimsPrincipal principal,
            UserAdministrationService users) =>
            (await users.DeactivateUserAsync(id, principal)).ToResult());

        return endpoints;
    }
}
