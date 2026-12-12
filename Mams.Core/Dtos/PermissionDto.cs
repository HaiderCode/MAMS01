// PermissionDto.cs

namespace Mams.Core.Dtos;

// Read DTO
public sealed record PermissionReadDto
{
    public int Id { get; init; }
    public string PermissionName { get; init; } = string.Empty;
}
