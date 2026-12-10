namespace Rym.Server.Features.Security.Contracts;

public sealed record SetActiveRequest(bool IsActive);

public sealed record SetRoleRequest(string Role);

public sealed record ManagedRoleRequest(
    string Name,
    string DisplayName,
    int DisplayOrder,
    string ConcurrencyStamp,
    IReadOnlyList<string> Permissions);

public sealed record ManagedUserCreateRequest(
    string Email,
    string FullName,
    bool IsApproved,
    bool IsActive,
    IReadOnlyList<string> RoleNames);

public sealed record ManagedUserUpdateRequest(
    string Email,
    string FullName,
    bool IsApproved,
    bool IsActive,
    string ConcurrencyStamp,
    IReadOnlyList<string> RoleNames);
