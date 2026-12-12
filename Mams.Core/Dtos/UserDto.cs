// UserDto.cs

namespace Mams.Core.Dtos;

// Read Dto
public sealed record UserReadDto
{
    public int Id { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public bool ActiveState { get; init; }
    public bool UserConfirmed { get; init; }
    public string? Title { get; init; }
    public string? Position { get; init; }
    public int RoleId { get; set; }
    public RoleReadDto? Role { get; set; }
}
