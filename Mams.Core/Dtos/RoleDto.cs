// RoleDto.cs

namespace Mams.Core.Dtos;

// Read DTO
public sealed record RoleReadDto
{
    public int Id { get; init; }
    public string RoleName { get; init; } = string.Empty;

    // Navigation: include permissions inside each role
    public IReadOnlyCollection<PermissionReadDto> PermissionsReadDto { get; init; } = [];
}
